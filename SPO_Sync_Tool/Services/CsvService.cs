using System.Globalization;
using System.Text;
using CsvHelper;
using CsvHelper.Configuration;
using SPO_Sync_Tool.Models;

namespace SPO_Sync_Tool.Services;

public sealed class CsvService : ICsvService
{
    private const string CsvDelimiter = ";";

    private static readonly Encoding Windows1250;

    static CsvService()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        Windows1250 = Encoding.GetEncoding(1250);
    }

    private readonly ILogger<CsvService> _logger;

    public CsvService(ILogger<CsvService> logger)
    {
        _logger = logger;
    }

    public IReadOnlyList<Product> ReadProducts(string filePath) =>
        ReadFile<Product, Product.Map>(filePath);

    public IReadOnlyList<Customer> ReadCustomers(string filePath) =>
        ReadFile<Customer, Customer.Map>(filePath);

    public IReadOnlyList<Supplier> ReadSuppliers(string filePath) =>
        ReadFile<Supplier, Supplier.Map>(filePath);

    private IReadOnlyList<T> ReadFile<T, TMap>(string filePath)
        where T : class
        where TMap : ClassMap<T>, new()
    {
        if (!File.Exists(filePath))
        {
            _logger.LogWarning("CSV file not found, skipping: {FilePath}", filePath);
            return [];
        }

        try
        {
            var encoding = DetectEncoding(filePath);
            ValidateDelimiterConsistency(filePath, encoding);

            using var reader = new StreamReader(filePath, encoding);
            using var csv = new CsvReader(reader, new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                Delimiter = CsvDelimiter,
                // Input files often contain literal double quotes in text fields.
                // NoEscape mode treats quotes as normal characters instead of CSV control chars.
                Mode = CsvMode.NoEscape,
                HasHeaderRecord = true,
                MissingFieldFound = null,
                BadDataFound = args =>
                    _logger.LogWarning(
                        "Bad CSV data at row {Row}: {RawRecord}",
                        args.Context?.Parser?.Row,
                        args.RawRecord)
            });

            csv.Context.RegisterClassMap<TMap>();
            return csv.GetRecords<T>().ToList().AsReadOnly();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error reading CSV file: {FilePath}", filePath);
            throw;
        }
    }

    private void ValidateDelimiterConsistency(string filePath, Encoding encoding)
    {
        var delimiter = CsvDelimiter[0];
        const int maxSamples = 5;
        const int maxLineSampleLength = 180;

        using var reader = new StreamReader(filePath, encoding);
        var header = reader.ReadLine();

        if (header is null)
        {
            return;
        }

        var expectedDelimiterCount = CountDelimiter(header, delimiter);
        var mismatches = new List<(int lineNumber, int delimiterCount, string sample)>();

        var lineNumber = 1;
        string? line;
        while ((line = reader.ReadLine()) is not null)
        {
            lineNumber++;
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var actualDelimiterCount = CountDelimiter(line, delimiter);
            if (actualDelimiterCount == expectedDelimiterCount)
            {
                continue;
            }

            mismatches.Add((lineNumber, actualDelimiterCount, TruncateForLog(line, maxLineSampleLength)));
        }

        if (mismatches.Count == 0)
        {
            return;
        }

        var sampleRows = mismatches
            .Take(maxSamples)
            .Select(m => $"line {m.lineNumber} (found {m.delimiterCount}): '{m.sample}'")
            .ToArray();

        _logger.LogError(
            "CSV delimiter validation failed for {FilePath}. Expected delimiter count: {ExpectedDelimiterCount}. Invalid row count: {InvalidRowCount}. First samples: {SampleRows}",
            filePath,
            expectedDelimiterCount,
            mismatches.Count,
            sampleRows);

        throw new InvalidDataException(
            $"CSV structure validation failed for '{filePath}'. Expected {expectedDelimiterCount} delimiter(s) ('{delimiter}') in each non-empty data row, but found {mismatches.Count} invalid row(s). First {Math.Min(maxSamples, mismatches.Count)} shown; additional invalid rows may exist. Samples: {string.Join(" | ", sampleRows)}");
    }

    private static int CountDelimiter(string line, char delimiter)
    {
        var count = 0;
        foreach (var ch in line)
        {
            if (ch == delimiter)
            {
                count++;
            }
        }

        return count;
    }

    private static string TruncateForLog(string line, int maxLength)
    {
        if (line.Length <= maxLength)
        {
            return line;
        }

        return line[..maxLength] + "...";
    }

    private static Encoding DetectEncoding(string filePath)
    {
        using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);

        // BOM ellenőrzés
        Span<byte> bom = stackalloc byte[3];
        int bomRead = fs.Read(bom);

        if (bomRead >= 3 && bom[0] == 0xEF && bom[1] == 0xBB && bom[2] == 0xBF)
            return new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
        if (bomRead >= 2 && bom[0] == 0xFF && bom[1] == 0xFE)
            return Encoding.Unicode;
        if (bomRead >= 2 && bom[0] == 0xFE && bom[1] == 0xFF)
            return Encoding.BigEndianUnicode;

        // BOM nélkül: UTF-8 validáció strict módban
        fs.Seek(0, SeekOrigin.Begin);
        var sample = new byte[Math.Min(4096, (int)fs.Length)];
        int bytesRead = fs.Read(sample, 0, sample.Length);

        var strictUtf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
        try
        {
            strictUtf8.GetString(sample, 0, bytesRead);
            return Encoding.UTF8;
        }
        catch (DecoderFallbackException)
        {
            return Windows1250;
        }
    }
}

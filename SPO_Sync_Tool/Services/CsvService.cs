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

    public CsvReadResult<Product> ReadProducts(string filePath) =>
        ReadFile<Product, Product.Map>(filePath);

    public CsvReadResult<Customer> ReadCustomers(string filePath) =>
        ReadFile<Customer, Customer.Map>(filePath);

    public CsvReadResult<Supplier> ReadSuppliers(string filePath) =>
        ReadFile<Supplier, Supplier.Map>(filePath);

    private CsvReadResult<T> ReadFile<T, TMap>(string filePath)
        where T : class
        where TMap : ClassMap<T>, new()
    {
        if (!File.Exists(filePath))
        {
            _logger.LogWarning("CSV file not found, skipping: {FilePath}", filePath);
            return new CsvReadResult<T>([], 0);
        }

        try
        {
            var encoding = DetectEncoding(filePath);
            var (normalizedCsv, skippedCount) = NormalizeCsvRecords(filePath, encoding);
            if (normalizedCsv is null)
            {
                return new CsvReadResult<T>([], 0);
            }

            using var reader = new StringReader(normalizedCsv);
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
            return new CsvReadResult<T>(csv.GetRecords<T>().ToList().AsReadOnly(), skippedCount);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error reading CSV file: {FilePath}", filePath);
            throw;
        }
    }

    private (string? Csv, int SkippedCount) NormalizeCsvRecords(string filePath, Encoding encoding)
    {
        var delimiter = CsvDelimiter[0];

        using var reader = new StreamReader(filePath, encoding);
        var header = reader.ReadLine();

        if (header is null)
        {
            return (null, 0);
        }

        var expectedDelimiterCount = CountDelimiter(header, delimiter);
        var dataLines = new List<(int lineNumber, string content)>();

        var lineNumber = 1;
        string? line;
        while ((line = reader.ReadLine()) is not null)
        {
            lineNumber++;
            dataLines.Add((lineNumber, line));
        }

        var (normalizedRecords, skippedCount) = ReconstructLogicalRecords(filePath, dataLines, expectedDelimiterCount, delimiter);
        var builder = new StringBuilder();
        builder.AppendLine(header);

        foreach (var record in normalizedRecords)
        {
            builder.AppendLine(record);
        }

        return (builder.ToString(), skippedCount);
    }

    private (List<string> Records, int SkippedCount) ReconstructLogicalRecords(
        string filePath,
        List<(int lineNumber, string content)> dataLines,
        int expectedDelimiterCount,
        char delimiter)
    {
        var records = new List<string>();
        var skippedCount = 0;

        for (var index = 0; index < dataLines.Count; index++)
        {
            var (startLineNumber, content) = dataLines[index];
            if (string.IsNullOrWhiteSpace(content))
            {
                continue;
            }

            var delimiterCount = CountDelimiter(content, delimiter);
            if (delimiterCount == expectedDelimiterCount)
            {
                if (content[0] == delimiter)
                {
                    LogSkippedRecord(filePath, startLineNumber, 1, content, "record starts with a delimiter and cannot be attached to a previous incomplete record");
                    skippedCount++;
                    continue;
                }

                records.Add(content);
                continue;
            }

            if (delimiterCount > expectedDelimiterCount)
            {
                LogSkippedRecord(filePath, startLineNumber, 1, content, $"found {delimiterCount} delimiters instead of {expectedDelimiterCount}");
                skippedCount++;
                continue;
            }

            var mergedRecord = content;
            var consumedLineCount = 1;
            var mergedDelimiterCount = delimiterCount;
            var cursor = index + 1;
            var reconstructed = false;
            var skipReason = "end of file reached before record became complete";

            while (mergedDelimiterCount < expectedDelimiterCount && cursor < dataLines.Count)
            {
                var (_, nextContent) = dataLines[cursor];
                if (string.IsNullOrWhiteSpace(nextContent))
                {
                    mergedRecord = AppendBrokenLine(mergedRecord, nextContent, delimiter);
                    consumedLineCount++;
                    cursor++;
                    continue;
                }

                var nextDelimiterCount = CountDelimiter(nextContent, delimiter);
                if (nextDelimiterCount == expectedDelimiterCount && nextContent[0] != delimiter)
                {
                    skipReason = "next physical line is already a complete record";
                    break;
                }

                if (mergedDelimiterCount + nextDelimiterCount > expectedDelimiterCount)
                {
                    skipReason = $"appending the next physical line would exceed {expectedDelimiterCount} delimiters";
                    break;
                }

                mergedRecord = AppendBrokenLine(mergedRecord, nextContent, delimiter);
                mergedDelimiterCount += nextDelimiterCount;
                consumedLineCount++;
                cursor++;

                if (mergedDelimiterCount == expectedDelimiterCount)
                {
                    reconstructed = true;
                }
            }

            if (reconstructed)
            {
                records.Add(mergedRecord);
                _logger.LogInformation(
                    "Reconstructed CSV record in {FilePath} starting at physical line {LineNumber} using {PhysicalLineCount} physical lines. Sample: {Sample}",
                    filePath,
                    startLineNumber,
                    consumedLineCount,
                    TruncateForLog(mergedRecord, 180));

                index += consumedLineCount - 1;
                continue;
            }

            LogSkippedRecord(filePath, startLineNumber, consumedLineCount, mergedRecord, skipReason);
            skippedCount++;
            index += consumedLineCount - 1;
        }

        return (records, skippedCount);
    }

    private void LogSkippedRecord(string filePath, int startLineNumber, int physicalLineCount, string content, string reason)
    {
        _logger.LogWarning(
            "Skipping malformed CSV record in {FilePath} starting at physical line {LineNumber} after {PhysicalLineCount} physical lines. Reason: {Reason}. Sample: {Sample}",
            filePath,
            startLineNumber,
            physicalLineCount,
            reason,
            TruncateForLog(content, 180));
    }

    private static string AppendBrokenLine(string current, string next, char delimiter)
    {
        if (string.IsNullOrEmpty(next))
        {
            return current + " ";
        }

        if (current.Length == 0)
        {
            return next;
        }

        if (current[^1] == delimiter || next[0] == delimiter)
        {
            return current + next;
        }

        return current + " " + next;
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

using System.Globalization;
using System.Text;
using CsvHelper;
using CsvHelper.Configuration;
using SPO_Sync_Tool.Models;

namespace SPO_Sync_Tool.Services;

public sealed class CsvService : ICsvService
{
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
            using var reader = new StreamReader(filePath, DetectEncoding(filePath));
            using var csv = new CsvReader(reader, new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                Delimiter = ";",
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
            return [];
        }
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

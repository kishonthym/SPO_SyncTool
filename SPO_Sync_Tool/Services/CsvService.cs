using System.Globalization;
using System.Text;
using CsvHelper;
using CsvHelper.Configuration;
using Microsoft.Extensions.Logging;
using SPO_Sync_Tool.Models;

namespace SPO_Sync_Tool.Services;

public sealed class CsvService : ICsvService
{
    private static readonly Encoding Iso88592 = Encoding.GetEncoding("ISO-8859-2");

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
            using var reader = new StreamReader(filePath, Iso88592);
            using var csv = new CsvReader(reader, new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                Delimiter = ";",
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
}

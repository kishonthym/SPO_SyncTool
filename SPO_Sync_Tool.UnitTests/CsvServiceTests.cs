using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using SPO_Sync_Tool.Services;

namespace SPO_Sync_Tool.UnitTests;

public sealed class CsvServiceTests : IDisposable
{
    private readonly CsvService _sut;
    private readonly string _tempDir;

    public CsvServiceTests()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        _sut = new CsvService(NullLogger<CsvService>.Instance);
        _tempDir = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose() => Directory.Delete(_tempDir, recursive: true);

    // ── Products ────────────────────────────────────────────────────────────

    [Fact]
    public void ReadProducts_FileNotFound_ReturnsEmptyList()
    {
        var result = _sut.ReadProducts(Path.Combine(_tempDir, "nonexistent.csv"));

        Assert.Empty(result);
    }

    [Fact]
    public void ReadProducts_ValidCsv_ReturnsParsedProducts()
    {
        var path = WriteTempCsv("products.csv",
            "Cikkszam;PartnerKod;Megnevezes;Me",
            "H-0001;AR-123;Test Product;darab",
            "H-0002;;Another Product;liter");

        var result = _sut.ReadProducts(path);

        Assert.Equal(2, result.Count);
        Assert.Equal("H-0001", result[0].ProductCode);
        Assert.Equal("AR-123", result[0].PartnerProdCode);
        Assert.Equal("Test Product", result[0].Title);
        Assert.Equal("darab", result[0].Me);
        Assert.Equal("H-0002", result[1].ProductCode);
        Assert.Equal("", result[1].PartnerProdCode);
        Assert.Equal("Another Product", result[1].Title);
        Assert.Equal("liter", result[1].Me);
    }

    [Fact]
    public void ReadProducts_EmptyCsvAfterHeader_ReturnsEmptyList()
    {
        var path = WriteTempCsv("products_empty.csv", "Cikkszam;PartnerKod;Megnevezes;Me");

        var result = _sut.ReadProducts(path);

        Assert.Empty(result);
    }

    // ── Customers ───────────────────────────────────────────────────────────

    [Fact]
    public void ReadCustomers_FileNotFound_ReturnsEmptyList()
    {
        var result = _sut.ReadCustomers(Path.Combine(_tempDir, "nonexistent.csv"));

        Assert.Empty(result);
    }

    [Fact]
    public void ReadCustomers_ValidCsv_ReturnsParsedCustomers()
    {
        var path = WriteTempCsv("customers.csv",
            "Kod;Nev;Irsz;Helyseg;Utca",
            "30172;Test Customer;4355;Budapest;Fo utca 1.");

        var result = _sut.ReadCustomers(path);

        Assert.Single(result);
        Assert.Equal("30172", result[0].CustomerCode);
        Assert.Equal("Test Customer", result[0].Title);
        Assert.Equal("4355", result[0].Zip);
        Assert.Equal("Budapest", result[0].Settlement);
        Assert.Equal("Fo utca 1.", result[0].Address);
    }

    [Fact]
    public void ReadCustomers_EmptyCsvAfterHeader_ReturnsEmptyList()
    {
        var path = WriteTempCsv("customers_empty.csv", "Kod;Nev;Irsz;Helyseg;Utca");

        var result = _sut.ReadCustomers(path);

        Assert.Empty(result);
    }

    // ── Suppliers ───────────────────────────────────────────────────────────

    [Fact]
    public void ReadSuppliers_FileNotFound_ReturnsEmptyList()
    {
        var result = _sut.ReadSuppliers(Path.Combine(_tempDir, "nonexistent.csv"));

        Assert.Empty(result);
    }

    [Fact]
    public void ReadSuppliers_ValidCsv_ReturnsParsedSuppliers()
    {
        var path = WriteTempCsv("suppliers.csv",
            "Kod;Nev",
            "1;Test Supplier",
            "2;Another Supplier");

        var result = _sut.ReadSuppliers(path);

        Assert.Equal(2, result.Count);
        Assert.Equal("1", result[0].SupplierCode);
        Assert.Equal("Test Supplier", result[0].Title);
        Assert.Equal("2", result[1].SupplierCode);
        Assert.Equal("Another Supplier", result[1].Title);
    }

    [Fact]
    public void ReadSuppliers_EmptyCsvAfterHeader_ReturnsEmptyList()
    {
        var path = WriteTempCsv("suppliers_empty.csv", "Kod;Nev");

        var result = _sut.ReadSuppliers(path);

        Assert.Empty(result);
    }

    // ── Helpers ─────────────────────────────────────────────────────────────

    private string WriteTempCsv(string fileName, params string[] lines)
    {
        var path = Path.Combine(_tempDir, fileName);
        File.WriteAllText(path, string.Join("\r\n", lines) + "\r\n", Encoding.ASCII);
        return path;
    }
}

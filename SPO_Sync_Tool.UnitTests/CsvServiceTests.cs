using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging;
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

        Assert.Empty(result.Records);
    }

    [Fact]
    public void ReadProducts_ValidCsv_ReturnsParsedProducts()
    {
        var path = WriteTempCsv("products.csv",
            "Cikkszam;PartnerKod;Megnevezes;Me",
            "H-0001;AR-123;Test Product;darab",
            "H-0002;;Another Product;liter");

        var result = _sut.ReadProducts(path);

        Assert.Equal(2, result.Records.Count);
        Assert.Equal("H-0001", result.Records[0].ProductCode);
        Assert.Equal("AR-123", result.Records[0].PartnerProdCode);
        Assert.Equal("Test Product", result.Records[0].Title);
        Assert.Equal("darab", result.Records[0].Me);
        Assert.Equal("H-0002", result.Records[1].ProductCode);
        Assert.Equal("", result.Records[1].PartnerProdCode);
        Assert.Equal("Another Product", result.Records[1].Title);
        Assert.Equal("liter", result.Records[1].Me);
    }

    [Fact]
    public void ReadProducts_EmbeddedDoubleQuote_TreatedAsNormalCharacter()
    {
        var path = WriteTempCsv("products_quotes.csv",
            "Cikkszam;PartnerKod;Megnevezes;Me",
            "UH-797277;S-44609;Stalco Polo, kornyakas, \"L\", feher, BONO, S-44609;darab");

        var result = _sut.ReadProducts(path);

        Assert.Single(result.Records);
        Assert.Equal("Stalco Polo, kornyakas, \"L\", feher, BONO, S-44609", result.Records[0].Title);
    }

    [Fact]
    public void ReadProducts_EmptyCsvAfterHeader_ReturnsEmptyList()
    {
        var path = WriteTempCsv("products_empty.csv", "Cikkszam;PartnerKod;Megnevezes;Me");

        var result = _sut.ReadProducts(path);

        Assert.Empty(result.Records);
    }

    // ── Customers ───────────────────────────────────────────────────────────

    [Fact]
    public void ReadCustomers_FileNotFound_ReturnsEmptyList()
    {
        var result = _sut.ReadCustomers(Path.Combine(_tempDir, "nonexistent.csv"));

        Assert.Empty(result.Records);
    }

    [Fact]
    public void ReadCustomers_ValidCsv_ReturnsParsedCustomers()
    {
        var path = WriteTempCsv("customers.csv",
            "Kod;Nev;Irsz;Helyseg;Utca",
            "30172;Test Customer;4355;Budapest;Fo utca 1.");

        var result = _sut.ReadCustomers(path);

        Assert.Single(result.Records);
        Assert.Equal("30172", result.Records[0].CustomerCode);
        Assert.Equal("Test Customer", result.Records[0].Title);
        Assert.Equal("4355", result.Records[0].Zip);
        Assert.Equal("Budapest", result.Records[0].Settlement);
        Assert.Equal("Fo utca 1.", result.Records[0].Address);
    }

    [Fact]
    public void ReadCustomers_EmptyCsvAfterHeader_ReturnsEmptyList()
    {
        var path = WriteTempCsv("customers_empty.csv", "Kod;Nev;Irsz;Helyseg;Utca");

        var result = _sut.ReadCustomers(path);

        Assert.Empty(result.Records);
    }

    // ── Suppliers ───────────────────────────────────────────────────────────

    [Fact]
    public void ReadSuppliers_FileNotFound_ReturnsEmptyList()
    {
        var result = _sut.ReadSuppliers(Path.Combine(_tempDir, "nonexistent.csv"));

        Assert.Empty(result.Records);
    }

    [Fact]
    public void ReadSuppliers_ValidCsv_ReturnsParsedSuppliers()
    {
        var path = WriteTempCsv("suppliers.csv",
            "Kod;Nev",
            "1;Test Supplier",
            "2;Another Supplier");

        var result = _sut.ReadSuppliers(path);

        Assert.Equal(2, result.Records.Count);
        Assert.Equal("1", result.Records[0].SupplierCode);
        Assert.Equal("Test Supplier", result.Records[0].Title);
        Assert.Equal("2", result.Records[1].SupplierCode);
        Assert.Equal("Another Supplier", result.Records[1].Title);
    }

    [Fact]
    public void ReadSuppliers_EmptyCsvAfterHeader_ReturnsEmptyList()
    {
        var path = WriteTempCsv("suppliers_empty.csv", "Kod;Nev");

        var result = _sut.ReadSuppliers(path);

        Assert.Empty(result.Records);
    }

    // ── Encoding detection ──────────────────────────────────────────────────

    [Fact]
    public void ReadProducts_Utf8NoBom_HandlesHungarianChars()
    {
        var path = WriteTempCsvEncoded("products_utf8.csv", new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            "Cikkszam;PartnerKod;Megnevezes;Me",
            "H-0001;AR-123;Árvíztűrő tükörfúrógép;darab");

        var result = _sut.ReadProducts(path);

        Assert.Single(result.Records);
        Assert.Equal("Árvíztűrő tükörfúrógép", result.Records[0].Title);
    }

    [Fact]
    public void ReadProducts_Utf8WithBom_HandlesHungarianChars()
    {
        var path = WriteTempCsvEncoded("products_utf8bom.csv", new UTF8Encoding(encoderShouldEmitUTF8Identifier: true),
            "Cikkszam;PartnerKod;Megnevezes;Me",
            "H-0002;AR-456;Különleges készülék;m2");

        var result = _sut.ReadProducts(path);

        Assert.Single(result.Records);
        Assert.Equal("Különleges készülék", result.Records[0].Title);
    }

    [Fact]
    public void ReadProducts_Windows1250_HandlesHungarianChars()
    {
        var path = WriteTempCsvEncoded("products_w1250.csv", Encoding.GetEncoding(1250),
            "Cikkszam;PartnerKod;Megnevezes;Me",
            "H-0003;AR-789;Hofstädter Építőanyag;liter");

        var result = _sut.ReadProducts(path);

        Assert.Single(result.Records);
        Assert.Equal("Hofstädter Építőanyag", result.Records[0].Title);
    }

    [Fact]
    public void ReadCustomers_Windows1250_HandlesHungarianChars()
    {
        var path = WriteTempCsvEncoded("customers_w1250.csv", Encoding.GetEncoding(1250),
            "Kod;Nev;Irsz;Helyseg;Utca",
            "57846;Turbák Zoltán;1152;Budapest;Fazekas sor 11/2");

        var result = _sut.ReadCustomers(path);

        Assert.Single(result.Records);
        Assert.Equal("57846", result.Records[0].CustomerCode);
        Assert.Equal("Turbák Zoltán", result.Records[0].Title);
        Assert.Equal("1152", result.Records[0].Zip);
        Assert.Equal("Budapest", result.Records[0].Settlement);
        Assert.Equal("Fazekas sor 11/2", result.Records[0].Address);
    }

    [Fact]
    public void ReadSuppliers_Windows1250_HandlesHungarianChars()
    {
        var path = WriteTempCsvEncoded("suppliers_w1250.csv", Encoding.GetEncoding(1250),
            "Kod;Nev",
            "1;Hofstädter Építőanyag Centrum Kft.");

        var result = _sut.ReadSuppliers(path);

        Assert.Single(result.Records);
        Assert.Equal("1", result.Records[0].SupplierCode);
        Assert.Equal("Hofstädter Építőanyag Centrum Kft.", result.Records[0].Title);
    }

    [Fact]
    public void ReadProducts_Utf8NoBomAndWindows1250_BothReadCorrectly()
    {
        var pathUtf8 = WriteTempCsvEncoded("products_utf8_mix.csv", new UTF8Encoding(false),
            "Cikkszam;PartnerKod;Megnevezes;Me",
            "H-0010;;UTF-8 termék ő ű;darab");

        var pathW1250 = WriteTempCsvEncoded("products_w1250_mix.csv", Encoding.GetEncoding(1250),
            "Cikkszam;PartnerKod;Megnevezes;Me",
            "H-0010;;Windows-1250 termék ő ű;darab");

        var resultUtf8 = _sut.ReadProducts(pathUtf8);
        var resultW1250 = _sut.ReadProducts(pathW1250);

        Assert.Equal("UTF-8 termék ő ű", resultUtf8.Records[0].Title);
        Assert.Equal("Windows-1250 termék ő ű", resultW1250.Records[0].Title);
    }

    // ── Structural validation ──────────────────────────────────────────────

    [Fact]
    public void ReadProducts_MissingDelimiter_ThrowsInvalidDataException()
    {
        var path = WriteTempCsv("products_missing_delimiter.csv",
            "Cikkszam;PartnerKod;Megnevezes;Me",
            "H-0001;AR-123;Broken Row",
            "H-0002;AR-456;Valid;darab");

        var logger = new ListLogger<CsvService>();
        var sut = new CsvService(logger);
        var result = sut.ReadProducts(path);

        Assert.Single(result.Records);
        Assert.Equal("H-0002", result.Records[0].ProductCode);
        Assert.Contains(logger.Entries, entry =>
            entry.LogLevel == LogLevel.Warning &&
            entry.Message.Contains("Skipping malformed CSV record", StringComparison.Ordinal));
    }

    [Fact]
    public void ReadCustomers_ExtraDelimiter_SkipsInvalidRowAndContinues()
    {
        var path = WriteTempCsv("customers_extra_delimiter.csv",
            "Kod;Nev;Irsz;Helyseg;Utca",
            "30172;Test Customer;4355;Budapest;Fo utca 1.;EXTRA",
            "30173;Valid Customer;1111;Gyor;Fo utca 2.");

        var result = _sut.ReadCustomers(path);

        Assert.Single(result.Records);
        Assert.Equal("30173", result.Records[0].CustomerCode);
    }

    [Fact]
    public void ReadSuppliers_BrokenByAccidentalLineBreak_ReconstructsWithoutLosingNextRecord()
    {
        var path = WriteTempCsv("suppliers_broken_line.csv",
            "Kod;Nev",
            "1;Supplier One",
            "2",
            ";Supplier Two",
            "3;Supplier Three");

        var result = _sut.ReadSuppliers(path);

        Assert.Equal(3, result.Records.Count);
        Assert.Equal("1", result.Records[0].SupplierCode);
        Assert.Equal("Supplier One", result.Records[0].Title);
        Assert.Equal("2", result.Records[1].SupplierCode);
        Assert.Equal("Supplier Two", result.Records[1].Title);
        Assert.Equal("3", result.Records[2].SupplierCode);
        Assert.Equal("Supplier Three", result.Records[2].Title);
    }

    [Fact]
    public void ReadProducts_BrokenAcrossMultiplePhysicalLines_ReconstructsWithSingleSpaces()
    {
        var path = WriteTempCsv("products_multiline.csv",
            "Cikkszam;PartnerKod;Megnevezes;Me",
            "H-0001;AR-123;Elso sor",
            "masodik sor",
            ";darab",
            "H-0002;AR-456;Valid;liter");

        var result = _sut.ReadProducts(path);

        Assert.Equal(2, result.Records.Count);
        Assert.Equal("Elso sor masodik sor", result.Records[0].Title);
        Assert.Equal("darab", result.Records[0].Me);
        Assert.Equal("H-0002", result.Records[1].ProductCode);
    }

    [Fact]
    public void ReadProducts_IncompleteRowBeforeCompleteRow_SkipsBrokenRowWithoutConsumingValidOne()
    {
        var path = WriteTempCsv("products_skip_broken_before_valid.csv",
            "Cikkszam;PartnerKod;Megnevezes;Me",
            "H-0001;AR-123;Broken",
            "H-0002;AR-456;Valid;darab",
            "H-0003;AR-789;Also Valid;liter");

        var result = _sut.ReadProducts(path);

        Assert.Equal(2, result.Records.Count);
        Assert.Equal("H-0002", result.Records[0].ProductCode);
        Assert.Equal("H-0003", result.Records[1].ProductCode);
    }

    // ── Helpers ─────────────────────────────────────────────────────────────

    private string WriteTempCsv(string fileName, params string[] lines)
    {
        var path = Path.Combine(_tempDir, fileName);
        File.WriteAllText(path, string.Join("\r\n", lines) + "\r\n", Encoding.ASCII);
        return path;
    }

    private string WriteTempCsvEncoded(string fileName, Encoding encoding, params string[] lines)
    {
        var path = Path.Combine(_tempDir, fileName);
        File.WriteAllText(path, string.Join("\r\n", lines) + "\r\n", encoding);
        return path;
    }

    private sealed class ListLogger<T> : ILogger<T>
    {
        public List<LogEntry> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Entries.Add(new LogEntry(logLevel, formatter(state, exception)));
        }
    }

    private sealed record LogEntry(LogLevel LogLevel, string Message);
}

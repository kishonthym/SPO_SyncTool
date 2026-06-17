using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using SPO_Sync_Tool.Configuration;
using SPO_Sync_Tool.Jobs;
using SPO_Sync_Tool.Models;
using SPO_Sync_Tool.Services;

namespace SPO_Sync_Tool.UnitTests;

public sealed class SyncJobTests : IDisposable
{
    private readonly Mock<ICsvService> _csvService = new();
    private readonly Mock<ISharePointService> _sharePointService = new();
    private readonly string _tempDir;

    public SyncJobTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        Directory.CreateDirectory(_tempDir);

        // Default: all SP sync calls succeed and return empty results
        _sharePointService
            .Setup(x => x.SyncProductsAsync(It.IsAny<IReadOnlyList<Product>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SyncResult { EntityType = "Termékek", CreatedCount = 0, UpdatedCount = 0 });
        _sharePointService
            .Setup(x => x.SyncCustomersAsync(It.IsAny<IReadOnlyList<Customer>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SyncResult { EntityType = "Vevők", CreatedCount = 0, UpdatedCount = 0 });
        _sharePointService
            .Setup(x => x.SyncSuppliersAsync(It.IsAny<IReadOnlyList<Supplier>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SyncResult { EntityType = "Szállítók", CreatedCount = 0, UpdatedCount = 0 });
    }

    public void Dispose() => Directory.Delete(_tempDir, recursive: true);

    // ── File-missing paths ───────────────────────────────────────────────────

    [Fact]
    public async Task ExecuteAsync_ProductsFileMissing_SkipsProductsSync()
    {
        var sut = CreateSut();

        await sut.ExecuteAsync(default!, CancellationToken.None);

        _csvService.Verify(x => x.ReadProducts(It.IsAny<string>()), Times.Never);
        _sharePointService.Verify(
            x => x.SyncProductsAsync(It.IsAny<IReadOnlyList<Product>>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ExecuteAsync_CustomersFileMissing_SkipsCustomersSync()
    {
        var sut = CreateSut();

        await sut.ExecuteAsync(default!, CancellationToken.None);

        _csvService.Verify(x => x.ReadCustomers(It.IsAny<string>()), Times.Never);
        _sharePointService.Verify(
            x => x.SyncCustomersAsync(It.IsAny<IReadOnlyList<Customer>>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ExecuteAsync_SuppliersFileMissing_SkipsSuppliersSync()
    {
        var sut = CreateSut();

        await sut.ExecuteAsync(default!, CancellationToken.None);

        _csvService.Verify(x => x.ReadSuppliers(It.IsAny<string>()), Times.Never);
        _sharePointService.Verify(
            x => x.SyncSuppliersAsync(It.IsAny<IReadOnlyList<Supplier>>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    // ── All files present ────────────────────────────────────────────────────

    [Fact]
    public async Task ExecuteAsync_AllFilesPresent_SyncsAllThreeEntities()
    {
        // Arrange
        var products = new List<Product> { new() { ProductCode = "H-001", Title = "Product" } };
        var customers = new List<Customer> { new() { CustomerCode = "C-001", Title = "Customer" } };
        var suppliers = new List<Supplier> { new() { SupplierCode = "S-001", Title = "Supplier" } };

        File.WriteAllText(Path.Combine(_tempDir, "products.csv"), "data");
        File.WriteAllText(Path.Combine(_tempDir, "customers.csv"), "data");
        File.WriteAllText(Path.Combine(_tempDir, "suppliers.csv"), "data");

        _csvService.Setup(x => x.ReadProducts(It.IsAny<string>())).Returns(new CsvReadResult<Product>(products, 0));
        _csvService.Setup(x => x.ReadCustomers(It.IsAny<string>())).Returns(new CsvReadResult<Customer>(customers, 0));
        _csvService.Setup(x => x.ReadSuppliers(It.IsAny<string>())).Returns(new CsvReadResult<Supplier>(suppliers, 0));

        var sut = CreateSut();

        // Act
        await sut.ExecuteAsync(default!, CancellationToken.None);

        // Assert
        _sharePointService.Verify(
            x => x.SyncProductsAsync(products, It.IsAny<CancellationToken>()),
            Times.Once);
        _sharePointService.Verify(
            x => x.SyncCustomersAsync(customers, It.IsAny<CancellationToken>()),
            Times.Once);
        _sharePointService.Verify(
            x => x.SyncSuppliersAsync(suppliers, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_AllFilesPresent_ArchivesFilesAfterSync()
    {
        File.WriteAllText(Path.Combine(_tempDir, "products.csv"), "data");
        File.WriteAllText(Path.Combine(_tempDir, "customers.csv"), "data");
        File.WriteAllText(Path.Combine(_tempDir, "suppliers.csv"), "data");

        _csvService.Setup(x => x.ReadProducts(It.IsAny<string>())).Returns(new CsvReadResult<Product>([], 0));
        _csvService.Setup(x => x.ReadCustomers(It.IsAny<string>())).Returns(new CsvReadResult<Customer>([], 0));
        _csvService.Setup(x => x.ReadSuppliers(It.IsAny<string>())).Returns(new CsvReadResult<Supplier>([], 0));

        var sut = CreateSut();

        await sut.ExecuteAsync(default!, CancellationToken.None);

        // Original files must have been moved away
        Assert.False(File.Exists(Path.Combine(_tempDir, "products.csv")));
        Assert.False(File.Exists(Path.Combine(_tempDir, "customers.csv")));
        Assert.False(File.Exists(Path.Combine(_tempDir, "suppliers.csv")));
    }

    [Fact]
    public async Task ExecuteAsync_CsvReadFails_ArchivesSourceFile()
    {
        var productsPath = Path.Combine(_tempDir, "products.csv");
        File.WriteAllText(productsPath, "data");

        _csvService
            .Setup(x => x.ReadProducts(It.IsAny<string>()))
            .Throws(new InvalidDataException("CSV parsing failed"));

        var sut = CreateSut();

        await sut.ExecuteAsync(default!, CancellationToken.None);

        Assert.False(File.Exists(productsPath));
    }

    [Fact]
    public async Task ExecuteAsync_SharePointSyncFails_DoesNotArchiveSourceFile()
    {
        var productsPath = Path.Combine(_tempDir, "products.csv");
        File.WriteAllText(productsPath, "data");

        _csvService.Setup(x => x.ReadProducts(It.IsAny<string>())).Returns(new CsvReadResult<Product>([], 0));
        _sharePointService
            .Setup(x => x.SyncProductsAsync(It.IsAny<IReadOnlyList<Product>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("SharePoint write failed"));

        var sut = CreateSut();

        await sut.ExecuteAsync(default!, CancellationToken.None);

        Assert.True(File.Exists(productsPath));
    }

    [Fact]
    public async Task ExecuteAsync_OnlyProductsFilePresent_OnlySyncsProducts()
    {
        File.WriteAllText(Path.Combine(_tempDir, "products.csv"), "data");
        _csvService.Setup(x => x.ReadProducts(It.IsAny<string>())).Returns(new CsvReadResult<Product>([], 0));

        var sut = CreateSut();

        await sut.ExecuteAsync(default!, CancellationToken.None);

        _csvService.Verify(x => x.ReadProducts(It.IsAny<string>()), Times.Once);
        _csvService.Verify(x => x.ReadCustomers(It.IsAny<string>()), Times.Never);
        _csvService.Verify(x => x.ReadSuppliers(It.IsAny<string>()), Times.Never);
    }

    // ── Cancellation ─────────────────────────────────────────────────────────

    [Fact]
    public async Task ExecuteAsync_CancellationRequested_DoesNotThrowUnhandled()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var sut = CreateSut();

        // No unhandled exception expected — the job guards with file-existence checks first
        await sut.ExecuteAsync(default!, cts.Token);
    }

    // ── Factory ──────────────────────────────────────────────────────────────

    private SyncJob CreateSut() =>
        new SyncJob(
            _csvService.Object,
            _sharePointService.Object,
            Options.Create(new SyncSettings
            {
                FilePath = _tempDir,
                ProductsFileName = "products.csv",
                CustomersFileName = "customers.csv",
                SuppliersFileName = "suppliers.csv",
                SpsUrl = "https://example.sharepoint.com/sites/test",
                StartHour = 2
            }),
            NullLogger<SyncJob>.Instance);
}

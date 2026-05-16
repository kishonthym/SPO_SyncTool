using SPO_Sync_Tool.Models;

namespace SPO_Sync_Tool.IntegrationTests.Suppliers;

/// <summary>
/// Integration tests for <see cref="SPO_Sync_Tool.Services.SharePointService.SyncSuppliersAsync"/>.
/// Writes to the real "Szallitok" SharePoint list on the configured test site.
/// </summary>
[Trait("Category", "Integration")]
[Collection("SharePoint")]
public sealed class SuppliersSyncTests : IAsyncLifetime
{
    private const string TestSupplierCode = "INT-TEST-SUPP-001";
    private const string ListName = "Szallitok";
    private const string KeyField = "SzallitoKod";

    private readonly SharePointFixture _fixture;

    public SuppliersSyncTests(SharePointFixture fixture) => _fixture = fixture;

    public async ValueTask InitializeAsync() =>
        await _fixture.DeleteItemsAsync(ListName, KeyField, TestSupplierCode);

    public async ValueTask DisposeAsync() =>
        await _fixture.DeleteItemsAsync(ListName, KeyField, TestSupplierCode);

    // ──────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task SyncSuppliers_NewSupplier_CreatesItemInSharePoint()
    {
        // Arrange
        var suppliers = new List<Supplier>
        {
            new()
            {
                SupplierCode = TestSupplierCode,
                Title        = "Integration Test Supplier Kft."
            }
        };

        // Act
        await _fixture.SharePointService.SyncSuppliersAsync(suppliers, TestContext.Current.CancellationToken);

        // Assert
        var item = await _fixture.GetItemAsync(ListName, KeyField, TestSupplierCode, TestContext.Current.CancellationToken);
        Assert.NotNull(item);
        Assert.Equal("Integration Test Supplier Kft.", item["Title"]?.ToString());
    }

    [Fact]
    public async Task SyncSuppliers_ExistingSupplier_UpdatesItemInSharePoint()
    {
        // Arrange – create the item first
        await _fixture.SharePointService.SyncSuppliersAsync(
            [new() { SupplierCode = TestSupplierCode, Title = "Original Supplier" }],
            TestContext.Current.CancellationToken);

        var updatedSuppliers = new List<Supplier>
        {
            new()
            {
                SupplierCode = TestSupplierCode,
                Title        = "Updated Supplier Zrt."
            }
        };

        // Act
        await _fixture.SharePointService.SyncSuppliersAsync(updatedSuppliers, TestContext.Current.CancellationToken);

        // Assert
        var item = await _fixture.GetItemAsync(ListName, KeyField, TestSupplierCode, TestContext.Current.CancellationToken);
        Assert.NotNull(item);
        Assert.Equal("Updated Supplier Zrt.", item["Title"]?.ToString());
    }

    [Fact]
    public async Task SyncSuppliers_EmptyList_DoesNotThrow()
    {
        await _fixture.SharePointService.SyncSuppliersAsync([], TestContext.Current.CancellationToken);
    }
}

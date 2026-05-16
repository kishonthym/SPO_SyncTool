using SPO_Sync_Tool.Models;

namespace SPO_Sync_Tool.IntegrationTests.Products;

/// <summary>
/// Integration tests for <see cref="SPO_Sync_Tool.Services.SharePointService.SyncProductsAsync"/>.
/// Writes to the real "Cikkek" SharePoint list on the configured test site.
/// </summary>
[Trait("Category", "Integration")]
[Collection("SharePoint")]
public sealed class ProductsSyncTests : IAsyncLifetime
{
    // Fixed key used exclusively by integration tests – never present in production data.
    private const string TestProductCode = "INT-TEST-PROD-001";
    private const string ListName = "Cikkek";
    private const string KeyField = "ProductCode";

    private readonly SharePointFixture _fixture;

    public ProductsSyncTests(SharePointFixture fixture) => _fixture = fixture;

    public async ValueTask InitializeAsync() =>
        await _fixture.DeleteItemsAsync(ListName, KeyField, TestProductCode);

    public async ValueTask DisposeAsync() =>
        await _fixture.DeleteItemsAsync(ListName, KeyField, TestProductCode);

    // ──────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task SyncProducts_NewProduct_CreatesItemInSharePoint()
    {
        // Arrange
        var products = new List<Product>
        {
            new()
            {
                ProductCode    = TestProductCode,
                PartnerProdCode = "EXT-001",
                Title          = "Integration Test Product",
                Me             = "db"
            }
        };

        // Act
        await _fixture.SharePointService.SyncProductsAsync(products, TestContext.Current.CancellationToken);

        // Assert
        var item = await _fixture.GetItemAsync(ListName, KeyField, TestProductCode, TestContext.Current.CancellationToken);
        Assert.NotNull(item);
        Assert.Equal("Integration Test Product", item["Title"]?.ToString());
        Assert.Equal("db", item["Me"]?.ToString());
        Assert.Equal("EXT-001", item["PartnerProdCode"]?.ToString());
    }

    [Fact]
    public async Task SyncProducts_ExistingProduct_UpdatesItemInSharePoint()
    {
        // Arrange – create the item first with original values
        await _fixture.SharePointService.SyncProductsAsync(
            [new() { ProductCode = TestProductCode, PartnerProdCode = "EXT-001", Title = "Original Title", Me = "kg" }],
            TestContext.Current.CancellationToken);

        var updatedProducts = new List<Product>
        {
            new()
            {
                ProductCode    = TestProductCode,
                PartnerProdCode = "EXT-001",
                Title          = "Updated Title",
                Me             = "m2"
            }
        };

        // Act
        await _fixture.SharePointService.SyncProductsAsync(updatedProducts, TestContext.Current.CancellationToken);

        // Assert – only one item should exist and it must reflect updated values
        var item = await _fixture.GetItemAsync(ListName, KeyField, TestProductCode, TestContext.Current.CancellationToken);
        Assert.NotNull(item);
        Assert.Equal("Updated Title", item["Title"]?.ToString());
        Assert.Equal("m2", item["Me"]?.ToString());
    }

    [Fact]
    public async Task SyncProducts_EmptyList_DoesNotThrow()
    {
        // Act & Assert – empty input must be a no-op, not an exception
        await _fixture.SharePointService.SyncProductsAsync([], TestContext.Current.CancellationToken);
    }
}

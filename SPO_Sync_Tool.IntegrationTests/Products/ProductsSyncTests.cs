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
    // Fixed keys used exclusively by integration tests – never present in production data.
    private const string TestProductCode  = "INT-TEST-PROD-001";
    private const string TestProductCode2 = "INT-TEST-PROD-002";
    private const string TestProductCode3 = "INT-TEST-PROD-003";
    private const string ListName = "Cikkek";
    private const string KeyField = "ProductCode";

    private readonly SharePointFixture _fixture;

    public ProductsSyncTests(SharePointFixture fixture) => _fixture = fixture;

    public async ValueTask InitializeAsync()
    {
        await _fixture.DeleteItemsAsync(ListName, KeyField, TestProductCode);
        await _fixture.DeleteItemsAsync(ListName, KeyField, TestProductCode2);
        await _fixture.DeleteItemsAsync(ListName, KeyField, TestProductCode3);
    }

    public async ValueTask DisposeAsync()
    {
        await _fixture.DeleteItemsAsync(ListName, KeyField, TestProductCode);
        await _fixture.DeleteItemsAsync(ListName, KeyField, TestProductCode2);
        await _fixture.DeleteItemsAsync(ListName, KeyField, TestProductCode3);
    }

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

    [Fact]
    public async Task SyncProducts_ThreeProducts_OnlyMiddleOneIsUpdated()
    {
        var ct = TestContext.Current.CancellationToken;

        // Arrange – upload 3 new products
        var original = new List<Product>
        {
            new() { ProductCode = TestProductCode,  PartnerProdCode = "EXT-001", Title = "Product One",   Me = "db" },
            new() { ProductCode = TestProductCode2, PartnerProdCode = "EXT-002", Title = "Product Two",   Me = "kg" },
            new() { ProductCode = TestProductCode3, PartnerProdCode = "EXT-003", Title = "Product Three", Me = "m2" },
        };
        await _fixture.SharePointService.SyncProductsAsync(original, ct);

        // Act – sync again with only the middle product changed
        var updated = new List<Product>
        {
            new() { ProductCode = TestProductCode,  PartnerProdCode = "EXT-001", Title = "Product One",           Me = "db" },
            new() { ProductCode = TestProductCode2, PartnerProdCode = "EXT-002", Title = "Product Two – MODIFIED", Me = "t"  },
            new() { ProductCode = TestProductCode3, PartnerProdCode = "EXT-003", Title = "Product Three",         Me = "m2" },
        };
        await _fixture.SharePointService.SyncProductsAsync(updated, ct);

        // Assert – fetch all three items and verify only the middle one changed
        var item1 = await _fixture.GetItemAsync(ListName, KeyField, TestProductCode,  ct);
        var item2 = await _fixture.GetItemAsync(ListName, KeyField, TestProductCode2, ct);
        var item3 = await _fixture.GetItemAsync(ListName, KeyField, TestProductCode3, ct);

        Assert.NotNull(item1);
        Assert.NotNull(item2);
        Assert.NotNull(item3);

        // First product – unchanged
        Assert.Equal("Product One", item1["Title"]?.ToString());
        Assert.Equal("db",          item1["Me"]?.ToString());

        // Middle product – must reflect the update
        Assert.Equal("Product Two – MODIFIED", item2["Title"]?.ToString());
        Assert.Equal("t",                       item2["Me"]?.ToString());

        // Third product – unchanged
        Assert.Equal("Product Three", item3["Title"]?.ToString());
        Assert.Equal("m2",            item3["Me"]?.ToString());
    }
}

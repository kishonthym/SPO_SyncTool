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
    private const string TestSupplierCode    = "INT-TEST-SUPP-001";
    private const string TestSupplierCode2   = "INT-TEST-SUPP-002";
    private const string TestSupplierCode3   = "INT-TEST-SUPP-003";
    private const string TestPagedKeyPrefix  = "INT-TEST-SUPP-PAGE-";
    private const int    TestPagedSupplierCount = 1100;
    private const string ListName = "Szallitok";
    private const string KeyField = "SzallitoKod";

    private readonly SharePointFixture _fixture;

    public SuppliersSyncTests(SharePointFixture fixture) => _fixture = fixture;

    public async ValueTask InitializeAsync()
    {
        //await _fixture.DeleteItemsAsync(ListName, KeyField, TestSupplierCode, TestSupplierCode2, TestSupplierCode3);
        //await _fixture.DeleteItemsByPrefixAsync(ListName, KeyField, TestPagedKeyPrefix);
    }

    public async ValueTask DisposeAsync()
    {
        await _fixture.DeleteItemsAsync(ListName, KeyField, TestSupplierCode, TestSupplierCode2, TestSupplierCode3);
        await _fixture.DeleteItemsByPrefixAsync(ListName, KeyField, TestPagedKeyPrefix);
    }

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

    /// <summary>
    /// Verifies that the preload correctly pages through all results when the list contains
    /// more items than a single page (400). With 1100 items the preload must issue 3 pages;
    /// if paging is broken, some existing items are missed and the second sync would
    /// attempt to CREATE them, hitting the unique-value constraint on SzallitoKod.
    /// </summary>
    [Fact]
    public async Task SyncSuppliers_LargePagedList_LoadsAllItemsAcrossPages()
    {
        var ct = TestContext.Current.CancellationToken;

        // Arrange – create 1100 suppliers so the preload spans 3 pages (page size = 400)
        var suppliers = Enumerable.Range(1, TestPagedSupplierCount)
            .Select(i => new Supplier
            {
                SupplierCode = $"{TestPagedKeyPrefix}{i:D4}",
                Title        = $"Paged Test Supplier {i:D4}"
            })
            .ToList();

        var createResult = await _fixture.SharePointService.SyncSuppliersAsync(suppliers, ct);

        Assert.Equal(TestPagedSupplierCount, createResult.CreatedCount);
        Assert.Equal(0, createResult.UpdatedCount);

        // Act – modify the first 10 items and re-sync
        // If the preload only loaded the first page, items beyond row 400 would be
        // treated as new and hit the unique-value constraint on SzallitoKod.
        var modified = suppliers
            .Select((s, i) => i < 10
                ? new Supplier
                  {
                      SupplierCode = s.SupplierCode,
                      Title        = $"{s.Title} – MODIFIED"
                  }
                : s)
            .ToList();

        var updateResult = await _fixture.SharePointService.SyncSuppliersAsync(modified, ct);

        // Assert – zero creates proves every page was loaded; no existing item was missed
        Assert.Equal(0, updateResult.CreatedCount);
        Assert.Equal(10, updateResult.UpdatedCount);
    }

    [Fact]
    public async Task SyncSuppliers_EmptyList_DoesNotThrow()
    {
        await _fixture.SharePointService.SyncSuppliersAsync([], TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task SyncSuppliers_ThreeSuppliers_OnlyMiddleOneIsUpdated()
    {
        var ct = TestContext.Current.CancellationToken;

        // Arrange – upload 3 new suppliers
        var original = new List<Supplier>
        {
            new() { SupplierCode = TestSupplierCode,  Title = "Supplier One"   },
            new() { SupplierCode = TestSupplierCode2, Title = "Supplier Two"   },
            new() { SupplierCode = TestSupplierCode3, Title = "Supplier Three" },
        };
        await _fixture.SharePointService.SyncSuppliersAsync(original, ct);

        // Act – sync again with only the middle supplier changed
        var updated = new List<Supplier>
        {
            new() { SupplierCode = TestSupplierCode,  Title = "Supplier One"            },
            new() { SupplierCode = TestSupplierCode2, Title = "Supplier Two – MODIFIED" },
            new() { SupplierCode = TestSupplierCode3, Title = "Supplier Three"          },
        };
        await _fixture.SharePointService.SyncSuppliersAsync(updated, ct);

        // Assert – fetch all three and verify only the middle one changed
        var item1 = await _fixture.GetItemAsync(ListName, KeyField, TestSupplierCode,  ct);
        var item2 = await _fixture.GetItemAsync(ListName, KeyField, TestSupplierCode2, ct);
        var item3 = await _fixture.GetItemAsync(ListName, KeyField, TestSupplierCode3, ct);

        Assert.NotNull(item1);
        Assert.NotNull(item2);
        Assert.NotNull(item3);

        Assert.Equal("Supplier One",            item1["Title"]?.ToString());
        Assert.Equal("Supplier Two – MODIFIED", item2["Title"]?.ToString());
        Assert.Equal("Supplier Three",          item3["Title"]?.ToString());
    }
}

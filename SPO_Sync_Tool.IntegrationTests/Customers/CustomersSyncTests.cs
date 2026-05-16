using SPO_Sync_Tool.Models;

namespace SPO_Sync_Tool.IntegrationTests.Customers;

/// <summary>
/// Integration tests for <see cref="SPO_Sync_Tool.Services.SharePointService.SyncCustomersAsync"/>.
/// Writes to the real "Vevok" SharePoint list on the configured test site.
/// </summary>
[Trait("Category", "Integration")]
[Collection("SharePoint")]
public sealed class CustomersSyncTests : IAsyncLifetime
{
    // SP field "VevoKod" stores the customer code as text/number.
    private const string TestCustomerCode = "9999999";
    private const string ListName = "Vevok";
    private const string KeyField = "VevoKod";

    private readonly SharePointFixture _fixture;

    public CustomersSyncTests(SharePointFixture fixture) => _fixture = fixture;

    public async ValueTask InitializeAsync() =>
        await _fixture.DeleteItemsAsync(ListName, KeyField, TestCustomerCode);

    public async ValueTask DisposeAsync() =>
        await _fixture.DeleteItemsAsync(ListName, KeyField, TestCustomerCode);

    // ──────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task SyncCustomers_NewCustomer_CreatesItemInSharePoint()
    {
        // Arrange
        var customers = new List<Customer>
        {
            new()
            {
                CustomerCode = TestCustomerCode,
                Title        = "Integration Test Kft.",
                Zip          = "1234",
                Settlement   = "Budapest",
                Address      = "Teszt utca 1."
            }
        };

        // Act
        await _fixture.SharePointService.SyncCustomersAsync(customers, TestContext.Current.CancellationToken);

        // Assert
        var item = await _fixture.GetItemAsync(ListName, KeyField, TestCustomerCode, TestContext.Current.CancellationToken);
        Assert.NotNull(item);
        Assert.Equal("Integration Test Kft.", item["Title"]?.ToString());
        Assert.Equal("1234", item["Zip"]?.ToString());
        Assert.Equal("Budapest", item["Settlement"]?.ToString());
        Assert.Equal("Teszt utca 1.", item["Address"]?.ToString());
    }

    [Fact]
    public async Task SyncCustomers_ExistingCustomer_UpdatesItemInSharePoint()
    {
        // Arrange – create the item first
        await _fixture.SharePointService.SyncCustomersAsync(
            [new()
            {
                CustomerCode = TestCustomerCode,
                Title        = "Original Kft.",
                Zip          = "0000",
                Settlement   = "Miskolc",
                Address      = "Régi utca 99."
            }],
            TestContext.Current.CancellationToken);

        var updatedCustomers = new List<Customer>
        {
            new()
            {
                CustomerCode = TestCustomerCode,
                Title        = "Updated Kft.",
                Zip          = "4444",
                Settlement   = "Pécs",
                Address      = "Új utca 7."
            }
        };

        // Act
        await _fixture.SharePointService.SyncCustomersAsync(updatedCustomers, TestContext.Current.CancellationToken);

        // Assert
        var item = await _fixture.GetItemAsync(ListName, KeyField, TestCustomerCode, TestContext.Current.CancellationToken);
        Assert.NotNull(item);
        Assert.Equal("Updated Kft.", item["Title"]?.ToString());
        Assert.Equal("4444", item["Zip"]?.ToString());
        Assert.Equal("Pécs", item["Settlement"]?.ToString());
        Assert.Equal("Új utca 7.", item["Address"]?.ToString());
    }

    [Fact]
    public async Task SyncCustomers_EmptyList_DoesNotThrow()
    {
        await _fixture.SharePointService.SyncCustomersAsync([], TestContext.Current.CancellationToken);
    }
}

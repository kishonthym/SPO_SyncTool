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
    private const string TestCustomerCode  = "9999999";
    private const string TestCustomerCode2 = "9999998";
    private const string TestCustomerCode3 = "9999997";
    private const string ListName = "Vevok";
    private const string KeyField = "VevoKod";

    private readonly SharePointFixture _fixture;

    public CustomersSyncTests(SharePointFixture fixture) => _fixture = fixture;

    public async ValueTask InitializeAsync()
    {
        await _fixture.DeleteItemsAsync(ListName, KeyField, TestCustomerCode);
        await _fixture.DeleteItemsAsync(ListName, KeyField, TestCustomerCode2);
        await _fixture.DeleteItemsAsync(ListName, KeyField, TestCustomerCode3);
    }

    public async ValueTask DisposeAsync()
    {
        await _fixture.DeleteItemsAsync(ListName, KeyField, TestCustomerCode);
        await _fixture.DeleteItemsAsync(ListName, KeyField, TestCustomerCode2);
        await _fixture.DeleteItemsAsync(ListName, KeyField, TestCustomerCode3);
    }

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

    [Fact]
    public async Task SyncCustomers_ThreeCustomers_OnlyMiddleOneIsUpdated()
    {
        var ct = TestContext.Current.CancellationToken;

        // Arrange – upload 3 new customers
        var original = new List<Customer>
        {
            new() { CustomerCode = TestCustomerCode,  Title = "Customer One",   Zip = "1111", Settlement = "Budapest",  Address = "Fő utca 1." },
            new() { CustomerCode = TestCustomerCode2, Title = "Customer Two",   Zip = "2222", Settlement = "Debrecen",  Address = "Fő utca 2." },
            new() { CustomerCode = TestCustomerCode3, Title = "Customer Three", Zip = "3333", Settlement = "Miskolc",   Address = "Fő utca 3." },
        };
        await _fixture.SharePointService.SyncCustomersAsync(original, ct);

        // Act – sync again with only the middle customer changed
        var updated = new List<Customer>
        {
            new() { CustomerCode = TestCustomerCode,  Title = "Customer One",           Zip = "1111", Settlement = "Budapest", Address = "Fő utca 1." },
            new() { CustomerCode = TestCustomerCode2, Title = "Customer Two – MODIFIED", Zip = "9999", Settlement = "Győr",    Address = "Módosított utca 9." },
            new() { CustomerCode = TestCustomerCode3, Title = "Customer Three",         Zip = "3333", Settlement = "Miskolc",  Address = "Fő utca 3." },
        };
        await _fixture.SharePointService.SyncCustomersAsync(updated, ct);

        // Assert – fetch all three and verify only the middle one changed
        var item1 = await _fixture.GetItemAsync(ListName, KeyField, TestCustomerCode,  ct);
        var item2 = await _fixture.GetItemAsync(ListName, KeyField, TestCustomerCode2, ct);
        var item3 = await _fixture.GetItemAsync(ListName, KeyField, TestCustomerCode3, ct);

        Assert.NotNull(item1);
        Assert.NotNull(item2);
        Assert.NotNull(item3);

        // First customer – unchanged
        Assert.Equal("Customer One", item1["Title"]?.ToString());
        Assert.Equal("1111",         item1["Zip"]?.ToString());
        Assert.Equal("Budapest",     item1["Settlement"]?.ToString());

        // Middle customer – must reflect the update
        Assert.Equal("Customer Two – MODIFIED", item2["Title"]?.ToString());
        Assert.Equal("9999",                    item2["Zip"]?.ToString());
        Assert.Equal("Győr",                    item2["Settlement"]?.ToString());
        Assert.Equal("Módosított utca 9.",       item2["Address"]?.ToString());

        // Third customer – unchanged
        Assert.Equal("Customer Three", item3["Title"]?.ToString());
        Assert.Equal("3333",           item3["Zip"]?.ToString());
        Assert.Equal("Miskolc",        item3["Settlement"]?.ToString());
    }
}

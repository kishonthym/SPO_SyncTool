using System.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PnP.Core.Model.SharePoint;
using PnP.Core.Services;
using SPO_Sync_Tool.Configuration;
using SPO_Sync_Tool.Models;

namespace SPO_Sync_Tool.Services;

public sealed class SharePointService : ISharePointService
{
    private readonly IPnPContextFactory _contextFactory;
    private readonly IAuthenticationProvider _authProvider;
    private readonly string _siteUrl;
    private readonly ILogger<SharePointService> _logger;

    public SharePointService(
        IPnPContextFactory contextFactory,
        IAuthenticationProvider authProvider,
        IOptions<SyncSettings> settings,
        ILogger<SharePointService> logger)
    {
        _contextFactory = contextFactory;
        _authProvider = authProvider;
        _siteUrl = settings.Value.SpsUrl;
        _logger = logger;
    }

    public async Task SyncProductsAsync(IReadOnlyList<Product> products, CancellationToken cancellationToken)
    {
        if (products.Count == 0) return;

        try
        {
            using var context = await _contextFactory.CreateAsync(new Uri(_siteUrl), _authProvider, cancellationToken);
            var list = await context.Web.Lists.GetByTitleAsync("Cikkek");

            int created = 0, updated = 0;

            // Load all existing items once before the loop to avoid PnP.Core
            // list.Items accumulation issues with per-item CAML queries.
            const string productsViewXml =
                """
                <View>
                  <ViewFields>
                    <FieldRef Name='ID'/>
                    <FieldRef Name='ProductCode'/>
                    <FieldRef Name='PartnerProdCode'/>
                    <FieldRef Name='Title'/>
                    <FieldRef Name='Me'/>
                    <FieldRef Name='Deleted'/>
                  </ViewFields>
                </View>
                """;
            await list.LoadItemsByCamlQueryAsync(new CamlQueryOptions { ViewXml = productsViewXml });
            var existingProducts = list.Items.AsEnumerable()
                .ToDictionary(i => i["ProductCode"]?.ToString() ?? string.Empty);

            foreach (var product in products)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (!existingProducts.TryGetValue(product.ProductCode, out var existing))
                {
                    var added = await list.Items.AddAsync(new Dictionary<string, object>
                    {
                        ["ProductCode"]    = product.ProductCode,
                        ["PartnerProdCode"] = product.PartnerProdCode,
                        ["Title"]          = product.Title,
                        ["Me"]             = product.Me,
                        ["Deleted"]        = false
                    });
                    existingProducts[product.ProductCode] = added;
                    _logger.LogInformation("Created product: {ProductCode}", product.ProductCode);
                    created++;
                }
                else
                {
                    existing["Title"]   = product.Title;
                    existing["Me"]      = product.Me;
                    existing["Deleted"] = false;
                    await existing.UpdateAsync();
                    _logger.LogInformation("Updated product: {ProductCode}", product.ProductCode);
                    updated++;
                }
            }

            _logger.LogInformation(
                "Products sync complete — Created: {Created}, Updated: {Updated}",
                created, updated);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error syncing products to SharePoint.");
        }
    }

    public async Task SyncCustomersAsync(IReadOnlyList<Customer> customers, CancellationToken cancellationToken)
    {
        if (customers.Count == 0) return;

        try
        {
            using var context = await _contextFactory.CreateAsync(new Uri(_siteUrl), _authProvider, cancellationToken);
            var list = await context.Web.Lists.GetByTitleAsync("Vevok");

            int created = 0, updated = 0;

            // Load all existing items once before the loop.
            const string customersViewXml =
                """
                <View>
                  <ViewFields>
                    <FieldRef Name='ID'/>
                    <FieldRef Name='VevoKod'/>
                    <FieldRef Name='Title'/>
                    <FieldRef Name='Zip'/>
                    <FieldRef Name='Settlement'/>
                    <FieldRef Name='Address'/>
                    <FieldRef Name='Deleted'/>
                  </ViewFields>
                </View>
                """;
            await list.LoadItemsByCamlQueryAsync(new CamlQueryOptions { ViewXml = customersViewXml });
            var existingCustomers = list.Items.AsEnumerable()
                .ToDictionary(i => i["VevoKod"]?.ToString() ?? string.Empty);

            foreach (var customer in customers)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (!existingCustomers.TryGetValue(customer.CustomerCode, out var existing))
                {
                    var added = await list.Items.AddAsync(new Dictionary<string, object>
                    {
                        ["VevoKod"]    = customer.CustomerCode,
                        ["Title"]      = customer.Title,
                        ["Zip"]        = customer.Zip,
                        ["Settlement"] = customer.Settlement,
                        ["Address"]    = customer.Address,
                        ["Deleted"]    = false
                    });
                    existingCustomers[customer.CustomerCode] = added;
                    _logger.LogInformation("Created customer: {CustomerCode}", customer.CustomerCode);
                    created++;
                }
                else
                {
                    existing["Title"]      = customer.Title;
                    existing["Zip"]        = customer.Zip;
                    existing["Settlement"] = customer.Settlement;
                    existing["Address"]    = customer.Address;
                    existing["Deleted"]    = false;
                    await existing.UpdateAsync();
                    _logger.LogInformation("Updated customer: {CustomerCode}", customer.CustomerCode);
                    updated++;
                }
            }

            _logger.LogInformation(
                "Customers sync complete — Created: {Created}, Updated: {Updated}",
                created, updated);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error syncing customers to SharePoint.");
        }
    }

    public async Task SyncSuppliersAsync(IReadOnlyList<Supplier> suppliers, CancellationToken cancellationToken)
    {
        if (suppliers.Count == 0) return;

        try
        {
            using var context = await _contextFactory.CreateAsync(new Uri(_siteUrl), _authProvider, cancellationToken);
            var list = await context.Web.Lists.GetByTitleAsync("Szallitok");

            int created = 0, updated = 0;

            // Load all existing items once before the loop.
            const string suppliersViewXml =
                """
                <View>
                  <ViewFields>
                    <FieldRef Name='ID'/>
                    <FieldRef Name='SzallitoKod'/>
                    <FieldRef Name='Title'/>
                    <FieldRef Name='Deleted'/>
                  </ViewFields>
                </View>
                """;
            await list.LoadItemsByCamlQueryAsync(new CamlQueryOptions { ViewXml = suppliersViewXml });
            var existingSuppliers = list.Items.AsEnumerable()
                .ToDictionary(i => i["SzallitoKod"]?.ToString() ?? string.Empty);

            foreach (var supplier in suppliers)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (!existingSuppliers.TryGetValue(supplier.SupplierCode, out var existing))
                {
                    var added = await list.Items.AddAsync(new Dictionary<string, object>
                    {
                        ["SzallitoKod"] = supplier.SupplierCode,
                        ["Title"]       = supplier.Title,
                        ["Deleted"]     = false
                    });
                    existingSuppliers[supplier.SupplierCode] = added;
                    _logger.LogInformation("Created supplier: {SupplierCode}", supplier.SupplierCode);
                    created++;
                }
                else
                {
                    existing["Title"]   = supplier.Title;
                    existing["Deleted"] = false;
                    await existing.UpdateAsync();
                    _logger.LogInformation("Updated supplier: {SupplierCode}", supplier.SupplierCode);
                    updated++;
                }
            }

            _logger.LogInformation(
                "Suppliers sync complete — Created: {Created}, Updated: {Updated}",
                created, updated);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error syncing suppliers to SharePoint.");
        }
    }

    private static string Escape(string value) =>
        SecurityElement.Escape(value) ?? string.Empty;
}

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

            foreach (var product in products)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var viewXml = $"""
                    <View><Query><Where>
                      <Eq><FieldRef Name='ProductCode'/><Value Type='Text'>{Escape(product.ProductCode)}</Value></Eq>
                    </Where></Query></View>
                    """;

                await list.LoadItemsByCamlQueryAsync(new CamlQueryOptions { ViewXml = viewXml });

                if (!list.Items.AsEnumerable().Any())
                {
                    await list.Items.AddAsync(new Dictionary<string, object>
                    {
                        ["ProductCode"] = product.ProductCode,
                        ["PartnerProdCode"] = product.PartnerProdCode,
                        ["Title"] = product.Title,
                        ["Me"] = product.Me,
                        ["Deleted"] = false
                    });
                    _logger.LogInformation("Created product: {ProductCode}", product.ProductCode);
                    created++;
                }
                else
                {
                    var item = list.Items.AsEnumerable().First();
                    item["Title"] = product.Title;
                    item["Me"] = product.Me;
                    item["Deleted"] = false;
                    await item.UpdateAsync();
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

            foreach (var customer in customers)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var viewXml = $"""
                    <View><Query><Where>
                      <Eq><FieldRef Name='VevoKod'/><Value Type='Number'>{Escape(customer.CustomerCode)}</Value></Eq>
                    </Where></Query></View>
                    """;

                await list.LoadItemsByCamlQueryAsync(new CamlQueryOptions { ViewXml = viewXml });

                if (!list.Items.AsEnumerable().Any())
                {
                    await list.Items.AddAsync(new Dictionary<string, object>
                    {
                        ["VevoKod"] = customer.CustomerCode,
                        ["Title"] = customer.Title,
                        ["Zip"] = customer.Zip,
                        ["Settlement"] = customer.Settlement,
                        ["Address"] = customer.Address,
                        ["Deleted"] = false
                    });
                    _logger.LogInformation("Created customer: {CustomerCode}", customer.CustomerCode);
                    created++;
                }
                else
                {
                    var item = list.Items.AsEnumerable().First();
                    item["Title"] = customer.Title;
                    item["Zip"] = customer.Zip;
                    item["Settlement"] = customer.Settlement;
                    item["Address"] = customer.Address;
                    item["Deleted"] = false;
                    await item.UpdateAsync();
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

            foreach (var supplier in suppliers)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var viewXml = $"""
                    <View><Query><Where>
                      <Eq><FieldRef Name='SzallitoKod'/><Value Type='Number'>{Escape(supplier.SupplierCode)}</Value></Eq>
                    </Where></Query></View>
                    """;

                await list.LoadItemsByCamlQueryAsync(new CamlQueryOptions { ViewXml = viewXml });

                if (!list.Items.AsEnumerable().Any())
                {
                    await list.Items.AddAsync(new Dictionary<string, object>
                    {
                        ["SzallitoKod"] = supplier.SupplierCode,
                        ["Title"] = supplier.Title,
                        ["Deleted"] = false
                    });
                    _logger.LogInformation("Created supplier: {SupplierCode}", supplier.SupplierCode);
                    created++;
                }
                else
                {
                    var item = list.Items.AsEnumerable().First();
                    item["Title"] = supplier.Title;
                    item["Deleted"] = false;
                    await item.UpdateAsync();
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

// ──────────────────────────────────────────────────────────────────────────────
// Integration test fixture – shared across the whole "SharePoint" collection.
//
// CONFIGURATION (choose any one method, all are merged at runtime):
//   A) User Secrets  (recommended for local dev)
//      dotnet user-secrets --project SPO_Sync_Tool.IntegrationTests set "SharePoint:TenantId" "<value>"
//      dotnet user-secrets --project SPO_Sync_Tool.IntegrationTests set "SharePoint:ClientId"  "<value>"
//      dotnet user-secrets --project SPO_Sync_Tool.IntegrationTests set "SharePoint:CertificateThumbprint" "<value>"
//      dotnet user-secrets --project SPO_Sync_Tool.IntegrationTests set "SyncSettings:SpsUrl" "https://..."
//
//   B) Environment Variables
//      SharePoint__TenantId, SharePoint__ClientId, SharePoint__CertificateThumbprint
//      SyncSettings__SpsUrl
//
//   C) appsettings.json  (placeholder file – do NOT put real secrets here)
// ──────────────────────────────────────────────────────────────────────────────

using System.Security.Cryptography.X509Certificates;
using Azure.Core;
using Azure.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PnP.Core.Auth;
using PnP.Core.Model.SharePoint;
using PnP.Core.QueryModel;
using PnP.Core.Services;
using SPO_Sync_Tool.Configuration;
using SPO_Sync_Tool.Services;

namespace SPO_Sync_Tool.IntegrationTests;

public sealed class SharePointFixture : IAsyncLifetime
{
    private ServiceProvider? _serviceProvider;
    private IAuthenticationProvider? _authProvider;
    private IPnPContextFactory? _contextFactory;
    private int _queryPageSize = 400;

    public ISharePointService SharePointService { get; private set; } = null!;
    public string SiteUrl { get; private set; } = string.Empty;

    public async ValueTask InitializeAsync()
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile("appsettings.json", optional: false)
            .AddUserSecrets<SharePointFixture>(optional: true)
            .AddEnvironmentVariables()
            .Build();

        var spSettings = configuration.GetSection("SharePoint").Get<SharePointSettings>()
            ?? throw new InvalidOperationException("'SharePoint' configuration section is missing.");

        if (string.IsNullOrWhiteSpace(spSettings.TenantId) ||
            string.IsNullOrWhiteSpace(spSettings.ClientId) ||
            string.IsNullOrWhiteSpace(spSettings.CertificateThumbprint))
        {
            throw new InvalidOperationException(
                "SharePoint credentials are not configured. " +
                "Set SharePoint:TenantId, SharePoint:ClientId, and SharePoint:CertificateThumbprint " +
                "via user secrets or environment variables.");
        }

        SiteUrl = configuration["SyncSettings:SpsUrl"]
            ?? throw new InvalidOperationException("'SyncSettings:SpsUrl' is missing from configuration.");

        var services = new ServiceCollection();

        services.AddLogging(lb => lb
            .AddConsole()
            .SetMinimumLevel(LogLevel.Debug));

        services.Configure<SyncSettings>(configuration.GetSection("SyncSettings"));
        services.Configure<SharePointSettings>(configuration.GetSection("SharePoint"));

        services.AddPnPCore(options =>
        {
            options.PnPContext.GraphFirst = false;

            // Növeld az alapértelmezett 100s-os HttpClient timeoutot
    options.HttpRequests.Timeout = 300;   
        });

        using var store = new X509Store(StoreName.My, StoreLocation.CurrentUser);
        store.Open(OpenFlags.ReadOnly);
        var cert = store.Certificates
            .Find(X509FindType.FindByThumbprint, spSettings.CertificateThumbprint, validOnly: false)
            .OfType<X509Certificate2>()
            .FirstOrDefault()
            ?? throw new InvalidOperationException(
                $"Certificate with thumbprint '{spSettings.CertificateThumbprint}' not found in CurrentUser\\My.");

        var credential = new ClientCertificateCredential(
            spSettings.TenantId,
            spSettings.ClientId,
            cert);

        var authProvider = new ExternalAuthenticationProvider(async (Uri resource, string[] _) =>
        {
            var scopes = new string[] { $"{resource.Scheme}://{resource.Host}/.default" };
            var tokenRequestContext = new TokenRequestContext(scopes);
            var token = await credential.GetTokenAsync(tokenRequestContext, CancellationToken.None);
            return token.Token;
        });

        _authProvider = authProvider;
        services.AddSingleton<IAuthenticationProvider>(authProvider);
        services.AddSingleton<ISharePointService, SharePointService>();

        _serviceProvider = services.BuildServiceProvider();
        _contextFactory = _serviceProvider.GetRequiredService<IPnPContextFactory>();
        SharePointService = _serviceProvider.GetRequiredService<ISharePointService>();
        _queryPageSize = Math.Max(1, configuration.GetSection("SyncSettings").Get<SyncSettings>()?.SharePointQueryPageSize ?? 400);
    }

    /// <summary>
    /// Deletes all items in <paramref name="listTitle"/> where <paramref name="fieldName"/>
    /// matches any of the provided <paramref name="values"/>.
    /// Loads all items once paged (client-side filter) to avoid the 5 000-item list view threshold.
    /// </summary>
    public async Task DeleteItemsAsync(
        string listTitle,
        string fieldName,
        params string[] values)
    {
        if (values.Length == 0) return;

        using var context = await _contextFactory!.CreateAsync(new Uri(SiteUrl), _authProvider!);
        var list = await context.Web.Lists.GetByTitleAsync(listTitle);

        await LoadAllItemsPagedAsync(list, fieldName, CancellationToken.None);

        var valueSet = new HashSet<string>(values, StringComparer.Ordinal);

        foreach (var item in list.Items.AsRequested()
            .Where(i => valueSet.Contains(i[fieldName]?.ToString() ?? string.Empty))
            .ToList())
        {
            await item.DeleteAsync();
        }
    }

    /// <summary>
    /// Deletes all items in <paramref name="listTitle"/> where
    /// <paramref name="fieldName"/> starts with <paramref name="prefix"/>.
    /// Loads all items paged (client-side filter) to avoid the 5 000-item list view threshold.
    /// </summary>
    public async Task DeleteItemsByPrefixAsync(
        string listTitle,
        string fieldName,
        string prefix,
        CancellationToken ct = default)
    {
        using var context = await _contextFactory!.CreateAsync(new Uri(SiteUrl), _authProvider!, ct);
        var list = await context.Web.Lists.GetByTitleAsync(listTitle);

        await LoadAllItemsPagedAsync(list, fieldName, ct);

        foreach (var item in list.Items.AsRequested()
            .Where(i => i[fieldName]?.ToString()?.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) == true)
            .ToList())
        {
            ct.ThrowIfCancellationRequested();
            await item.DeleteAsync();
        }
    }

    /// <summary>
    /// Queries a single item from a list by key field/value.
    /// Returns <c>null</c> if not found.
    /// Loads items paged with early exit once the match is found.
    /// </summary>
    public async Task<IListItem?> GetItemAsync(
        string listTitle,
        string fieldName,
        string value,
        CancellationToken ct = default)
    {
        using var context = await _contextFactory!.CreateAsync(new Uri(SiteUrl), _authProvider!, ct);
        var list = await context.Web.Lists.GetByTitleAsync(listTitle);

        var viewXml =
            $"""
            <View>
              <ViewFields>
                <FieldRef Name='ID'/>
                <FieldRef Name='{fieldName}'/>
              </ViewFields>
              <RowLimit Paged='TRUE'>{_queryPageSize}</RowLimit>
            </View>
            """;

        string? nextPage = null;
        int pages = 0;

        while (true)
        {
            ct.ThrowIfCancellationRequested();

            await list.LoadItemsByCamlQueryAsync(new CamlQueryOptions
            {
                ViewXml = viewXml,
                DatesInUtc = true,
                PagingInfo = nextPage
            });

            pages++;

            // Check only the current page's items (AsRequested accumulates across pages)
            var match = list.Items.AsRequested()
                .Skip((pages - 1) * _queryPageSize)
                .FirstOrDefault(i => i[fieldName]?.ToString() == value);

            if (match is not null)
            {
                await match.LoadAsync();
                return match;
            }

            if (list.Items.Length == pages * _queryPageSize)
                nextPage = $"Paged=TRUE&p_ID={list.Items.AsRequested().Last().Id}";
            else
                break;
        }

        return null;
    }

    /// <summary>
    /// Deletes every item in <paramref name="listTitle"/>.
    /// Loads all items paged to avoid the 5 000-item list view threshold.
    /// </summary>
    public async Task DeleteAllItemsAsync(string listTitle, CancellationToken ct = default)
    {
        using var context = await _contextFactory!.CreateAsync(new Uri(SiteUrl), _authProvider!, ct);
        var list = await context.Web.Lists.GetByTitleAsync(listTitle);

        var viewXml =
            $"""
            <View>
              <ViewFields>
                <FieldRef Name='ID'/>
              </ViewFields>
              <RowLimit Paged='TRUE'>{_queryPageSize}</RowLimit>
            </View>
            """;

        string? nextPage = null;

        while (true)
        {
            ct.ThrowIfCancellationRequested();

            await list.LoadItemsByCamlQueryAsync(new CamlQueryOptions
            {
                ViewXml = viewXml,
                DatesInUtc = true,
                PagingInfo = nextPage
            });

            var page = list.Items.AsRequested().ToList();
            if (page.Count == 0) break;

            // Capture paging token before deleting – deleted instances throw on property access.
            var hasMorePages = page.Count == _queryPageSize;
            var lastId = hasMorePages ? page.Last().Id : 0;

            foreach (var item in page)
            {
                ct.ThrowIfCancellationRequested();
                await item.DeleteAsync();
            }

            if (!hasMorePages) break;

            nextPage = $"Paged=TRUE&p_ID={lastId}";
        }
    }

    // Loads every item in the list paged, accumulating into list.Items.
    // No server-side filter – avoids the SharePoint 5 000-item list view threshold.
    private async Task LoadAllItemsPagedAsync(IList list, string fieldName, CancellationToken ct)
    {
        var viewXml =
            $"""
            <View>
              <ViewFields>
                <FieldRef Name='ID'/>
                <FieldRef Name='{fieldName}'/>
              </ViewFields>
              <RowLimit Paged='TRUE'>{_queryPageSize}</RowLimit>
            </View>
            """;

        string? nextPage = null;
        int pages = 0;

        while (true)
        {
            ct.ThrowIfCancellationRequested();

            await list.LoadItemsByCamlQueryAsync(new CamlQueryOptions
            {
                ViewXml = viewXml,
                DatesInUtc = true,
                PagingInfo = nextPage
            });

            pages++;

            if (list.Items.Length == pages * _queryPageSize)
                nextPage = $"Paged=TRUE&p_ID={list.Items.AsRequested().Last().Id}";
            else
                break;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_serviceProvider is not null)
            await _serviceProvider.DisposeAsync();
    }
}

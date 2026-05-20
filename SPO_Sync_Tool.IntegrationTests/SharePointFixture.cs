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
using PnP.Core.Services;
using SPO_Sync_Tool.Configuration;
using SPO_Sync_Tool.Services;

namespace SPO_Sync_Tool.IntegrationTests;

public sealed class SharePointFixture : IAsyncLifetime
{
    private ServiceProvider? _serviceProvider;
    private IAuthenticationProvider? _authProvider;
    private IPnPContextFactory? _contextFactory;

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
    }

    /// <summary>
    /// Deletes all items in <paramref name="listTitle"/> where
    /// <paramref name="fieldName"/> equals <paramref name="value"/>.
    /// </summary>
    public async Task DeleteItemsAsync(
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
              <RowLimit>5000</RowLimit>
            </View>
            """;

        await list.LoadItemsByCamlQueryAsync(new CamlQueryOptions
        {
            ViewXml = viewXml,
            AllowIncrementalResults = true
        });

        var itemsToDelete = new List<IListItem>();

        await foreach (var item in list.Items)
        {
            ct.ThrowIfCancellationRequested();

            if (item[fieldName]?.ToString() == value)
            {
                itemsToDelete.Add(item);
            }
        }

        foreach (var item in itemsToDelete)
            await item.DeleteAsync();
    }

    /// <summary>
    /// Queries a single item from a list by key field/value.
    /// Returns <c>null</c> if not found.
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
              <RowLimit>5000</RowLimit>
            </View>
            """;

        await list.LoadItemsByCamlQueryAsync(new CamlQueryOptions
        {
            ViewXml = viewXml,
            AllowIncrementalResults = true
        });

        await foreach (var item in list.Items)
        {
            ct.ThrowIfCancellationRequested();

            if (item[fieldName]?.ToString() == value)
            {
                await item.LoadAsync();
                return item;
            }
        }

        return null;
    }

    public async ValueTask DisposeAsync()
    {
        if (_serviceProvider is not null)
            await _serviceProvider.DisposeAsync();
    }
}

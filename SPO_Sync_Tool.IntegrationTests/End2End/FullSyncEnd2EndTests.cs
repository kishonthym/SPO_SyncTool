using System.Security.Cryptography.X509Certificates;
using Azure.Core;
using Azure.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PnP.Core.Auth;
using PnP.Core.Services;
using SPO_Sync_Tool.Configuration;
using SPO_Sync_Tool.Jobs;
using SPO_Sync_Tool.Services;

namespace SPO_Sync_Tool.IntegrationTests.End2End;

/// <summary>
/// End-to-end test that runs the full sync pipeline exactly as the Windows Service would:
/// reads real CSV files from <c>SyncSettings:FilePath</c>, syncs all three lists to
/// the real SharePoint site, then archives the CSV files.
///
/// <para>
/// PREREQUISITES:
/// <list type="bullet">
///   <item><description>
///     <c>appsettings.json</c> / user secrets / environment variables must be fully configured
///     (TenantId, ClientId, CertificateThumbprint, SpsUrl, FilePath, *FileName).
///   </description></item>
///   <item><description>
///     CSV files must be present at <c>SyncSettings:FilePath</c> with the configured names.
///   </description></item>
///   <item><description>
///     <strong>WARNING:</strong> CSV files will be moved to an <c>Archive\yyyyMMddHHmm\</c>
///     subfolder after the test, exactly as the service would do.
///   </description></item>
/// </list>
/// </para>
/// </summary>
[Trait("Category", "End2End")]
public sealed class FullSyncEnd2EndTests
{
    //[Fact]
    [Fact(Skip = "End-to-end test requires real SharePoint and CSV files.")]
    public async Task FullSync_RunsAllThreeSteps_WithRealCsvAndSharePoint()
    {
        // ── Configuration ───────────────────────────────────────────────────
        var configuration = new ConfigurationBuilder()
            .AddJsonFile("appsettings.json", optional: false)
            .AddUserSecrets<FullSyncEnd2EndTests>(optional: true)
            .AddEnvironmentVariables()
            .Build();

        var spSettings = configuration.GetSection("SharePoint").Get<SharePointSettings>()
            ?? throw new InvalidOperationException("'SharePoint' configuration section is missing.");

        if (string.IsNullOrWhiteSpace(spSettings.TenantId)       ||
            string.IsNullOrWhiteSpace(spSettings.ClientId)        ||
            string.IsNullOrWhiteSpace(spSettings.CertificateThumbprint))
        {
            throw new InvalidOperationException(
                "SharePoint credentials are not configured. " +
                "Set SharePoint:TenantId, SharePoint:ClientId and SharePoint:CertificateThumbprint " +
                "via user secrets or environment variables.");
        }

        // ── Certificate (CurrentUser\\My, same as the integration test fixture) ──
        using var store = new X509Store(StoreName.My, StoreLocation.CurrentUser);
        store.Open(OpenFlags.ReadOnly);
        var cert = store.Certificates
            .Find(X509FindType.FindByThumbprint, spSettings.CertificateThumbprint, validOnly: false)
            .OfType<X509Certificate2>()
            .FirstOrDefault()
            ?? throw new InvalidOperationException(
                $"Certificate with thumbprint '{spSettings.CertificateThumbprint}' " +
                "not found in CurrentUser\\My.");

        var credential = new ClientCertificateCredential(
            spSettings.TenantId,
            spSettings.ClientId,
            cert);

        var authProvider = new ExternalAuthenticationProvider(async (resource, _) =>
        {
            var scopes = new[] { $"{resource.Scheme}://{resource.Host}/.default" };
            var token = await credential.GetTokenAsync(new TokenRequestContext(scopes), CancellationToken.None);
            return token.Token;
        });

        // ── DI container ────────────────────────────────────────────────────
        var services = new ServiceCollection();

        services.AddLogging(lb => lb
            .AddConsole()
            .SetMinimumLevel(LogLevel.Information));

        services.Configure<SyncSettings>(configuration.GetSection("SyncSettings"));
        services.Configure<SharePointSettings>(configuration.GetSection("SharePoint"));

        services.AddPnPCore(options =>
        {
            options.PnPContext.GraphFirst = false;
        });

        services.AddSingleton<IAuthenticationProvider>(authProvider);
        services.AddSingleton<ICsvService, CsvService>();
        services.AddScoped<ISharePointService, SharePointService>();
        services.AddScoped<SyncJob>();

        await using var serviceProvider = services.BuildServiceProvider();

        // ── Act ─────────────────────────────────────────────────────────────
        // Resolve inside a scope so scoped ISharePointService is handled correctly.
        await using var scope = serviceProvider.CreateAsyncScope();
        var syncJob = scope.ServiceProvider.GetRequiredService<SyncJob>();

        // TickerFunctionContext is not used inside ExecuteAsync; default is safe.
        await syncJob.ExecuteAsync(default!, TestContext.Current.CancellationToken);

        // ── Assert ──────────────────────────────────────────────────────────
        // Reaching this line means the full sync completed without an unhandled exception.
        Assert.True(true, "Full sync pipeline completed successfully.");
    }
}

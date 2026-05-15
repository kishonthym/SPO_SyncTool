using Azure.Core;
using Azure.Identity;
using PnP.Core.Auth;
using PnP.Core.Services;
using Serilog;
using SPO_Sync_Tool.Configuration;
using SPO_Sync_Tool.Jobs;
using SPO_Sync_Tool.Services;
using TickerQ.DependencyInjection;

var builder = Host.CreateApplicationBuilder(args);

// Windows Service support
builder.Services.AddWindowsService(options =>
{
    options.ServiceName = "SPO Sync Tool";
});

// Serilog — reads WriteTo and MinimumLevel from appsettings.json
builder.Services.AddSerilog(lc => lc
    .ReadFrom.Configuration(builder.Configuration));

// Typed configuration
builder.Services.Configure<SyncSettings>(builder.Configuration.GetSection("SyncSettings"));
builder.Services.Configure<SharePointSettings>(builder.Configuration.GetSection("SharePoint"));

// SharePoint (PnP.Core with Entra App Registration / client credentials)
var spSettings = builder.Configuration.GetSection("SharePoint").Get<SharePointSettings>()
    ?? throw new InvalidOperationException("'SharePoint' configuration section is missing.");

builder.Services.AddPnPCore(options =>
{
    options.PnPContext.GraphFirst = false;
});

// Client-credentials (app-only) auth via Azure.Identity
var credential = new ClientSecretCredential(
    spSettings.TenantId,
    spSettings.ClientId,
    spSettings.ClientSecret);

builder.Services.AddSingleton<IAuthenticationProvider>(
    new ExternalAuthenticationProvider(async (resource, _) =>
    {
        var tokenRequestContext = new TokenRequestContext(
            new[] { $"{resource.Scheme}://{resource.Host}/.default" });
        var token = await credential.GetTokenAsync(tokenRequestContext, CancellationToken.None);
        return token.Token;
    }));

// Application services
builder.Services.AddSingleton<ICsvService, CsvService>();
builder.Services.AddScoped<ISharePointService, SharePointService>();

// TickerQ — cron built from StartHour setting (e.g. StartHour=2 → "0 2 * * *")
var startHour = builder.Configuration.GetValue<int>("SyncSettings:StartHour", 2);
builder.Services.AddTickerQ();
builder.Services.MapTicker<SyncJob>().WithCron($"0 {startHour} * * *");

var host = builder.Build();
await host.RunAsync();

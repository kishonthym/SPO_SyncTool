using Microsoft.Extensions.Options;
using SPO_Sync_Tool.Configuration;

namespace SPO_Sync_Tool;

// Worker logs the next scheduled run at startup. Scheduling is handled by TickerQ (see Jobs/SyncJob.cs).
public sealed class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private readonly SyncSettings _settings;

    public Worker(ILogger<Worker> logger, IOptions<SyncSettings> settings)
    {
        _logger = logger;
        _settings = settings.Value;
    }

    public override Task StartAsync(CancellationToken cancellationToken)
    {
        var now = DateTime.Now;
        var nextRun = new DateTime(now.Year, now.Month, now.Day, _settings.StartHour, _settings.StartMinute, 0);
        if (nextRun <= now)
            nextRun = nextRun.AddDays(1);

        _logger.LogInformation("SPO Sync Tool elindult.");
        _logger.LogInformation("  SharePoint site : {SiteUrl}", _settings.SpsUrl);
        _logger.LogInformation("  Következő futás : {NextRun:yyyy-MM-dd HH:mm}", nextRun);

        return base.StartAsync(cancellationToken);
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken) => Task.CompletedTask;
}

namespace SPO_Sync_Tool;

// Worker is kept as a stub. Scheduling is handled by TickerQ (see Jobs/SyncJob.cs).
public sealed class Worker : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        Task.CompletedTask;
}

using Microsoft.Extensions.Options;
using SPO_Sync_Tool.Configuration;
using SPO_Sync_Tool.Services;
using TickerQ.Utilities.Base;
using TickerQ.Utilities.Interfaces;

namespace SPO_Sync_Tool.Jobs;

public sealed class SyncJob : ITickerFunction
{
    private readonly ICsvService _csvService;
    private readonly ISharePointService _sharePointService;
    private readonly IOptions<SyncSettings> _settings;
    private readonly ILogger<SyncJob> _logger;

    public SyncJob(
        ICsvService csvService,
        ISharePointService sharePointService,
        IOptions<SyncSettings> settings,
        ILogger<SyncJob> logger)
    {
        _csvService = csvService;
        _sharePointService = sharePointService;
        _settings = settings;
        _logger = logger;
    }

    public async Task ExecuteAsync(TickerFunctionContext context, CancellationToken cancellationToken)
    {
        var settings = _settings.Value;
        var archiveStamp = DateTime.Now.ToString("yyyyMMddHHmm");
        var archiveFolder = Path.Combine(settings.FilePath, "Archive", archiveStamp);

        _logger.LogInformation("Daily sync started.");

        await SyncProductsAsync(settings, archiveFolder, cancellationToken);
        await SyncCustomersAsync(settings, archiveFolder, cancellationToken);
        await SyncSuppliersAsync(settings, archiveFolder, cancellationToken);

        _logger.LogInformation("Daily sync completed.");
    }

    private async Task SyncProductsAsync(SyncSettings settings, string archiveFolder, CancellationToken ct)
    {
        var filePath = Path.Combine(settings.FilePath, settings.ProductsFileName);
        if (!File.Exists(filePath))
        {
            _logger.LogWarning("Products file not found, skipping: {FilePath}", filePath);
            return;
        }

        try
        {
            _logger.LogInformation("Updating product code table items started.");
            var products = _csvService.ReadProducts(filePath);
            await _sharePointService.SyncProductsAsync(products, ct);
            MoveToArchive(filePath, archiveFolder, settings.ProductsFileName);
            _logger.LogInformation("Updating product code table items finished. Items processed: {Count}", products.Count);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Products sync failed for file {FilePath}. File will not be archived.", filePath);
        }
    }

    private async Task SyncCustomersAsync(SyncSettings settings, string archiveFolder, CancellationToken ct)
    {
        var filePath = Path.Combine(settings.FilePath, settings.CustomersFileName);
        if (!File.Exists(filePath))
        {
            _logger.LogWarning("Customers file not found, skipping: {FilePath}", filePath);
            return;
        }

        try
        {
            _logger.LogInformation("Updating customer code table items started.");
            var customers = _csvService.ReadCustomers(filePath);
            await _sharePointService.SyncCustomersAsync(customers, ct);
            MoveToArchive(filePath, archiveFolder, settings.CustomersFileName);
            _logger.LogInformation("Updating customer code table items finished. Items processed: {Count}", customers.Count);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Customers sync failed for file {FilePath}. File will not be archived.", filePath);
        }
    }

    private async Task SyncSuppliersAsync(SyncSettings settings, string archiveFolder, CancellationToken ct)
    {
        var filePath = Path.Combine(settings.FilePath, settings.SuppliersFileName);
        if (!File.Exists(filePath))
        {
            _logger.LogWarning("Suppliers file not found, skipping: {FilePath}", filePath);
            return;
        }

        try
        {
            _logger.LogInformation("Updating supplier code table items started.");
            var suppliers = _csvService.ReadSuppliers(filePath);
            await _sharePointService.SyncSuppliersAsync(suppliers, ct);
            MoveToArchive(filePath, archiveFolder, settings.SuppliersFileName);
            _logger.LogInformation("Updating supplier code table items finished. Items processed: {Count}", suppliers.Count);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Suppliers sync failed for file {FilePath}. File will not be archived.", filePath);
        }
    }

    private void MoveToArchive(string sourcePath, string archiveFolder, string fileName)
    {
        try
        {
            Directory.CreateDirectory(archiveFolder);
            var destPath = Path.Combine(archiveFolder, fileName);
            File.Move(sourcePath, destPath, overwrite: true);
            _logger.LogInformation("Archived: {Source} → {Dest}", sourcePath, destPath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to archive file: {Source}", sourcePath);
        }
    }
}

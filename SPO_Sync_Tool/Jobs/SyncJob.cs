using System.Text;
using Microsoft.Extensions.Options;
using SPO_Sync_Tool.Configuration;
using SPO_Sync_Tool.Models;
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

        var results = new List<SyncResult>();
        results.Add(await SyncProductsAsync(settings, archiveFolder, cancellationToken));
        results.Add(await SyncCustomersAsync(settings, archiveFolder, cancellationToken));
        results.Add(await SyncSuppliersAsync(settings, archiveFolder, cancellationToken));

        LogSyncSummary(results);

        _logger.LogInformation("Daily sync completed.");
    }

    private async Task<SyncResult> SyncProductsAsync(SyncSettings settings, string archiveFolder, CancellationToken ct)
    {
        var filePath = Path.Combine(settings.FilePath, settings.ProductsFileName);
        if (!File.Exists(filePath))
        {
            _logger.LogWarning("Products file not found, skipping: {FilePath}", filePath);
            return new SyncResult { EntityType = "Termékek", CreatedCount = 0, UpdatedCount = 0, CsvRowCount = 0 };
        }

        var skippedCsvRowCount = 0;
        IReadOnlyList<Product> products;
        try
        {
            var csvResult = _csvService.ReadProducts(filePath);
            products = csvResult.Records;
            skippedCsvRowCount = csvResult.SkippedCount;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Products CSV read failed for file {FilePath}.", filePath);
            MoveToArchive(filePath, archiveFolder, settings.ProductsFileName);
            return new SyncResult
            {
                EntityType = "Termékek",
                CreatedCount = 0,
                UpdatedCount = 0,
                CsvRowCount = 0,
                HasCsvError = true,
                CsvErrorMessage = ex.Message
            };
        }

        try
        {
            _logger.LogInformation("Updating product code table items started.");
            var result = await _sharePointService.SyncProductsAsync(products, ct);
            result.CsvRowCount = products.Count;
            result.SkippedCsvRowCount = skippedCsvRowCount;
            MoveToArchive(filePath, archiveFolder, settings.ProductsFileName);
            _logger.LogInformation("Updating product code table items finished. Items processed: {Count}", products.Count);
            return result;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Products sync failed for file {FilePath}. File will not be archived.", filePath);
            return new SyncResult { EntityType = "Termékek", CreatedCount = 0, UpdatedCount = 0, CsvRowCount = 0 };
        }
    }

    private async Task<SyncResult> SyncCustomersAsync(SyncSettings settings, string archiveFolder, CancellationToken ct)
    {
        var filePath = Path.Combine(settings.FilePath, settings.CustomersFileName);
        if (!File.Exists(filePath))
        {
            _logger.LogWarning("Customers file not found, skipping: {FilePath}", filePath);
            return new SyncResult { EntityType = "Vevők", CreatedCount = 0, UpdatedCount = 0, CsvRowCount = 0 };
        }

        var skippedCsvRowCount = 0;
        IReadOnlyList<Customer> customers;
        try
        {
            var csvResult = _csvService.ReadCustomers(filePath);
            customers = csvResult.Records;
            skippedCsvRowCount = csvResult.SkippedCount;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Customers CSV read failed for file {FilePath}.", filePath);
            MoveToArchive(filePath, archiveFolder, settings.CustomersFileName);
            return new SyncResult
            {
                EntityType = "Vevők",
                CreatedCount = 0,
                UpdatedCount = 0,
                CsvRowCount = 0,
                HasCsvError = true,
                CsvErrorMessage = ex.Message
            };
        }

        try
        {
            _logger.LogInformation("Updating customer code table items started.");
            var result = await _sharePointService.SyncCustomersAsync(customers, ct);
            result.CsvRowCount = customers.Count;
            result.SkippedCsvRowCount = skippedCsvRowCount;
            MoveToArchive(filePath, archiveFolder, settings.CustomersFileName);
            _logger.LogInformation("Updating customer code table items finished. Items processed: {Count}", customers.Count);
            return result;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Customers sync failed for file {FilePath}. File will not be archived.", filePath);
            return new SyncResult { EntityType = "Vevők", CreatedCount = 0, UpdatedCount = 0, CsvRowCount = 0 };
        }
    }

    private async Task<SyncResult> SyncSuppliersAsync(SyncSettings settings, string archiveFolder, CancellationToken ct)
    {
        var filePath = Path.Combine(settings.FilePath, settings.SuppliersFileName);
        if (!File.Exists(filePath))
        {
            _logger.LogWarning("Suppliers file not found, skipping: {FilePath}", filePath);
            return new SyncResult { EntityType = "Szállítók", CreatedCount = 0, UpdatedCount = 0, CsvRowCount = 0 };
        }

        var skippedCsvRowCount = 0;
        IReadOnlyList<Supplier> suppliers;
        try
        {
            var csvResult = _csvService.ReadSuppliers(filePath);
            suppliers = csvResult.Records;
            skippedCsvRowCount = csvResult.SkippedCount;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Suppliers CSV read failed for file {FilePath}.", filePath);
            MoveToArchive(filePath, archiveFolder, settings.SuppliersFileName);
            return new SyncResult
            {
                EntityType = "Szállítók",
                CreatedCount = 0,
                UpdatedCount = 0,
                CsvRowCount = 0,
                HasCsvError = true,
                CsvErrorMessage = ex.Message
            };
        }

        try
        {
            _logger.LogInformation("Updating supplier code table items started.");
            var result = await _sharePointService.SyncSuppliersAsync(suppliers, ct);
            result.CsvRowCount = suppliers.Count;
            result.SkippedCsvRowCount = skippedCsvRowCount;
            MoveToArchive(filePath, archiveFolder, settings.SuppliersFileName);
            _logger.LogInformation("Updating supplier code table items finished. Items processed: {Count}", suppliers.Count);
            return result;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Suppliers sync failed for file {FilePath}. File will not be archived.", filePath);
            return new SyncResult { EntityType = "Szállítók", CreatedCount = 0, UpdatedCount = 0, CsvRowCount = 0 };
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

    private void LogSyncSummary(List<SyncResult> results)
    {
        var totalCreated = results.Sum(r => r.CreatedCount);
        var totalUpdated = results.Sum(r => r.UpdatedCount);
        var totalProcessed = results.Sum(r => r.TotalCount);
        var totalCsvRows = results.Sum(r => r.CsvRowCount);
        var totalSkipped = results.Sum(r => r.SkippedCsvRowCount);
        var csvErrorCount = results.Count(r => r.HasCsvError);

        var summary = new StringBuilder();
        summary.AppendLine();
        summary.AppendLine("╔═══════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════╗");
        summary.AppendLine("║                                   NAPI SZINKRONIZÁCIÓ ÖSSZEFOGLALÁSA                                                      ║");
        summary.AppendLine("╠═══════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════╣");

        foreach (var result in results)
        {
            var status = result.HasCsvError ? "CSV HIBA" : "OK";
            summary.AppendLine($"║ {result.EntityType,-20} │ Új: {result.CreatedCount,5} │ Módosított: {result.UpdatedCount,5} │ Össz: {result.TotalCount,5} │ CSV sor: {result.CsvRowCount,5} │ Kihagyott: {result.SkippedCsvRowCount,5} │ Állapot: {status,-8} ║");
        }

        summary.AppendLine("╠═══════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════╣");
        summary.AppendLine($"║ {"ÖSSZESEN",-20} │ Új: {totalCreated,5} │ Módosított: {totalUpdated,5} │ Össz: {totalProcessed,5} │ CSV sor: {totalCsvRows,5} │ Kihagyott: {totalSkipped,5} │ CSV hiba: {csvErrorCount,4}   ║");
        summary.AppendLine("╚═══════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════╝");

        var csvErrors = results.Where(r => r.HasCsvError).ToList();
        if (csvErrors.Count > 0)
        {
            summary.AppendLine("CSV hiba részletek:");
            foreach (var error in csvErrors)
            {
                summary.AppendLine($"- {error.EntityType}: {error.CsvErrorMessage}");
            }
        }

        _logger.LogInformation(summary.ToString());
    }
}

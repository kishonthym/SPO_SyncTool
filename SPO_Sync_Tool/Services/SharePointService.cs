using System.Security;
using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PnP.Core.Model.SharePoint;
using PnP.Core.QueryModel;
using PnP.Core.Services;
using SPO_Sync_Tool.Configuration;
using SPO_Sync_Tool.Models;
using static SPO_Sync_Tool.Configuration.SharePointConstants;

namespace SPO_Sync_Tool.Services;

public sealed class SharePointService : ISharePointService
{
    private readonly IPnPContextFactory _contextFactory;
    private readonly IAuthenticationProvider _authProvider;
    private readonly string _siteUrl;
    private readonly ILogger<SharePointService> _logger;
    private readonly int _batchSize;
    private readonly int _queryPageSize;
    private readonly int _progressLogInterval;
    private readonly int _maxRetryAttempts;
    private readonly int _retryBaseDelayMs;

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
        _batchSize = Math.Max(1, settings.Value.SharePointBatchSize);
        _queryPageSize = Math.Max(1, settings.Value.SharePointQueryPageSize);
        _progressLogInterval = Math.Max(1, settings.Value.ProgressLogInterval);
        _maxRetryAttempts = Math.Max(1, settings.Value.MaxRetryAttempts);
        _retryBaseDelayMs = Math.Max(100, settings.Value.RetryBaseDelayMs);
    }

    public async Task<SyncResult> SyncProductsAsync(IReadOnlyList<Product> products, CancellationToken cancellationToken)
    {
        if (products.Count == 0) return new SyncResult { EntityType = "Termékek", CreatedCount = 0, UpdatedCount = 0 };

        try
        {
            using var context = await _contextFactory.CreateAsync(new Uri(_siteUrl), _authProvider, cancellationToken);
            var list = await context.Web.Lists.GetByTitleAsync(Products.ListName);

            int created = 0, updated = 0;

            // Load all existing items once before the loop to avoid PnP.Core
            // list.Items accumulation issues with per-item CAML queries.
                        string productsViewXml = $"""
                                <View>
                                    <ViewFields>
                                        <FieldRef Name='{Products.Fields.Id}'/>
                                        <FieldRef Name='{Products.Fields.ProductCode}'/>
                                        <FieldRef Name='{Products.Fields.PartnerProdCode}'/>
                                        <FieldRef Name='{Products.Fields.Title}'/>
                                        <FieldRef Name='{Products.Fields.Me}'/>
                                        <FieldRef Name='{Products.Fields.Deleted}'/>
                                    </ViewFields>
                                    <RowLimit Paged='TRUE'>{_queryPageSize}</RowLimit>
                                </View>
                                """;
            var existingProducts = (await LoadAllItemsByCamlQueryPagedAsync(list, productsViewXml, "Products", cancellationToken))
                .ToDictionary(i => i[Products.Fields.ProductCode]?.ToString() ?? string.Empty);
            var batch = context.NewBatch();
            var pendingOperations = 0;
            var processed = 0;
            var total = products.Count;
            var processedProductKeys = new HashSet<string>(StringComparer.Ordinal);

            foreach (var product in products)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (string.IsNullOrWhiteSpace(product.ProductCode))
                {
                    _logger.LogWarning(
                        "Product record skipped: ProductCode is empty. Title: '{Title}'",
                        product.Title[..Math.Min(80, product.Title.Length)]);
                    processed++;
                    continue;
                }

                if (!processedProductKeys.Add(product.ProductCode))
                {
                    _logger.LogWarning(
                        "Product record skipped: duplicate ProductCode '{ProductCode}' in CSV source.",
                        product.ProductCode);
                    processed++;
                    continue;
                }

                if (HasOversizedFields("Product", product.ProductCode,
                    [
                        (Products.Fields.ProductCode,     product.ProductCode),
                        (Products.Fields.PartnerProdCode, product.PartnerProdCode),
                        (Products.Fields.Title,           product.Title),
                        (Products.Fields.Me,              product.Me)
                    ]))
                {
                    processed++;
                    continue;
                }

                if (!existingProducts.TryGetValue(product.ProductCode, out var existing))
                {
                    var added = await list.Items.AddBatchAsync(batch, new Dictionary<string, object>
                    {
                        [Products.Fields.ProductCode]    = product.ProductCode,
                        [Products.Fields.PartnerProdCode] = product.PartnerProdCode,
                        [Products.Fields.Title]          = product.Title,
                        [Products.Fields.Me]             = product.Me,
                        [Products.Fields.Deleted]        = false
                    });
                    existingProducts[product.ProductCode] = added;
                    created++;
                    pendingOperations++;
                }
                else
                {
                    var changed = SetIfChanged(existing, Products.Fields.PartnerProdCode, product.PartnerProdCode);
                    changed |= SetIfChanged(existing, Products.Fields.Title, product.Title);
                    changed |= SetIfChanged(existing, Products.Fields.Me, product.Me);
                    changed |= SetIfChanged(existing, Products.Fields.Deleted, false);

                    if (changed)
                    {
                        await existing.UpdateBatchAsync(batch);
                        updated++;
                        pendingOperations++;
                    }
                }

                if (pendingOperations >= _batchSize)
                {
                    await ExecuteBatchWithRetryAsync(context, batch, cancellationToken);
                    batch = context.NewBatch();
                    pendingOperations = 0;
                }

                processed++;

                if (processed % _progressLogInterval == 0 || processed == total)
                {
                    _logger.LogInformation(
                        "Products sync progress - Processed: {Processed}/{Total}, Created: {Created}, Updated: {Updated}",
                        processed,
                        total,
                        created,
                        updated);
                }
            }

            if (pendingOperations > 0)
            {
                await ExecuteBatchWithRetryAsync(context, batch, cancellationToken);
            }

            _logger.LogInformation(
                "Products sync complete — Created: {Created}, Updated: {Updated}",
                created, updated);
            
            return new SyncResult { EntityType = "Termékek", CreatedCount = created, UpdatedCount = updated };
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            LogSyncError(ex, "Products");
            throw;
        }
    }

    public async Task<SyncResult> SyncCustomersAsync(IReadOnlyList<Customer> customers, CancellationToken cancellationToken)
    {
        if (customers.Count == 0) return new SyncResult { EntityType = "Vevők", CreatedCount = 0, UpdatedCount = 0 };

        try
        {
            using var context = await _contextFactory.CreateAsync(new Uri(_siteUrl), _authProvider, cancellationToken);
            var list = await context.Web.Lists.GetByTitleAsync(Customers.ListName);

            int created = 0, updated = 0;

            // Load all existing items once before the loop.
                        string customersViewXml = $"""
                                <View>
                                    <ViewFields>
                                        <FieldRef Name='{Customers.Fields.Id}'/>
                                        <FieldRef Name='{Customers.Fields.CustomerCode}'/>
                                        <FieldRef Name='{Customers.Fields.Title}'/>
                                        <FieldRef Name='{Customers.Fields.Zip}'/>
                                        <FieldRef Name='{Customers.Fields.Settlement}'/>
                                        <FieldRef Name='{Customers.Fields.Address}'/>
                                        <FieldRef Name='{Customers.Fields.Deleted}'/>
                                    </ViewFields>
                                    <RowLimit Paged='TRUE'>{_queryPageSize}</RowLimit>
                                </View>
                                """;
            var existingCustomers = (await LoadAllItemsByCamlQueryPagedAsync(list, customersViewXml, "Customers", cancellationToken))
                .ToDictionary(i => i[Customers.Fields.CustomerCode]?.ToString() ?? string.Empty);
            var batch = context.NewBatch();
            var pendingOperations = 0;
            var processed = 0;
            var total = customers.Count;
            var processedCustomerKeys = new HashSet<string>(StringComparer.Ordinal);

            foreach (var customer in customers)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (string.IsNullOrWhiteSpace(customer.CustomerCode))
                {
                    _logger.LogWarning(
                        "Customer record skipped: CustomerCode is empty. Title: '{Title}'",
                        customer.Title[..Math.Min(80, customer.Title.Length)]);
                    processed++;
                    continue;
                }

                if (!processedCustomerKeys.Add(customer.CustomerCode))
                {
                    _logger.LogWarning(
                        "Customer record skipped: duplicate CustomerCode '{CustomerCode}' in CSV source.",
                        customer.CustomerCode);
                    processed++;
                    continue;
                }

                if (HasOversizedFields("Customer", customer.CustomerCode,
                    [
                        (Customers.Fields.CustomerCode, customer.CustomerCode),
                        (Customers.Fields.Title,        customer.Title),
                        (Customers.Fields.Zip,          customer.Zip),
                        (Customers.Fields.Settlement,   customer.Settlement),
                        (Customers.Fields.Address,      customer.Address)
                    ]))
                {
                    processed++;
                    continue;
                }

                if (!existingCustomers.TryGetValue(customer.CustomerCode, out var existing))
                {
                    var added = await list.Items.AddBatchAsync(batch, new Dictionary<string, object>
                    {
                        [Customers.Fields.CustomerCode] = customer.CustomerCode,
                        [Customers.Fields.Title]      = customer.Title,
                        [Customers.Fields.Zip]        = customer.Zip,
                        [Customers.Fields.Settlement] = customer.Settlement,
                        [Customers.Fields.Address]    = customer.Address,
                        [Customers.Fields.Deleted]    = false
                    });
                    existingCustomers[customer.CustomerCode] = added;
                    created++;
                    pendingOperations++;
                }
                else
                {
                    var changed = SetIfChanged(existing, Customers.Fields.Title, customer.Title);
                    changed |= SetIfChanged(existing, Customers.Fields.Zip, customer.Zip);
                    changed |= SetIfChanged(existing, Customers.Fields.Settlement, customer.Settlement);
                    changed |= SetIfChanged(existing, Customers.Fields.Address, customer.Address);
                    changed |= SetIfChanged(existing, Customers.Fields.Deleted, false);

                    if (changed)
                    {
                        await existing.UpdateBatchAsync(batch);
                        updated++;
                        pendingOperations++;
                    }
                }

                if (pendingOperations >= _batchSize)
                {
                    await ExecuteBatchWithRetryAsync(context, batch, cancellationToken);
                    batch = context.NewBatch();
                    pendingOperations = 0;
                }

                processed++;

                if (processed % _progressLogInterval == 0 || processed == total)
                {
                    _logger.LogInformation(
                        "Customers sync progress - Processed: {Processed}/{Total}, Created: {Created}, Updated: {Updated}",
                        processed,
                        total,
                        created,
                        updated);
                }
            }

            if (pendingOperations > 0)
            {
                await ExecuteBatchWithRetryAsync(context, batch, cancellationToken);
            }

            _logger.LogInformation(
                "Customers sync complete — Created: {Created}, Updated: {Updated}",
                created, updated);
            
            return new SyncResult { EntityType = "Vevők", CreatedCount = created, UpdatedCount = updated };
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            LogSyncError(ex, "Customers");
            throw;
        }
    }

    public async Task<SyncResult> SyncSuppliersAsync(IReadOnlyList<Supplier> suppliers, CancellationToken cancellationToken)
    {
        if (suppliers.Count == 0) return new SyncResult { EntityType = "Szállítók", CreatedCount = 0, UpdatedCount = 0 };

        try
        {
            using var context = await _contextFactory.CreateAsync(new Uri(_siteUrl), _authProvider, cancellationToken);
            var list = await context.Web.Lists.GetByTitleAsync(Suppliers.ListName);

            int created = 0, updated = 0;

            // Load all existing items once before the loop.
                        string suppliersViewXml = $"""
                                <View>
                                    <ViewFields>
                                        <FieldRef Name='{Suppliers.Fields.Id}'/>
                                        <FieldRef Name='{Suppliers.Fields.SupplierCode}'/>
                                        <FieldRef Name='{Suppliers.Fields.Title}'/>
                                        <FieldRef Name='{Suppliers.Fields.Deleted}'/>
                                    </ViewFields>
                                    <RowLimit Paged='TRUE'>{_queryPageSize}</RowLimit>
                                </View>
                                """;
            var existingSuppliers = (await LoadAllItemsByCamlQueryPagedAsync(list, suppliersViewXml, "Suppliers", cancellationToken))
                .ToDictionary(i => i[Suppliers.Fields.SupplierCode]?.ToString() ?? string.Empty);
            var batch = context.NewBatch();
            var pendingOperations = 0;
            var processed = 0;
            var total = suppliers.Count;
            var processedSupplierKeys = new HashSet<string>(StringComparer.Ordinal);

            foreach (var supplier in suppliers)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (string.IsNullOrWhiteSpace(supplier.SupplierCode))
                {
                    _logger.LogWarning(
                        "Supplier record skipped: SupplierCode is empty. Title: '{Title}'",
                        supplier.Title[..Math.Min(80, supplier.Title.Length)]);
                    processed++;
                    continue;
                }

                if (!processedSupplierKeys.Add(supplier.SupplierCode))
                {
                    _logger.LogWarning(
                        "Supplier record skipped: duplicate SupplierCode '{SupplierCode}' in CSV source.",
                        supplier.SupplierCode);
                    processed++;
                    continue;
                }

                if (HasOversizedFields("Supplier", supplier.SupplierCode,
                    [
                        (Suppliers.Fields.SupplierCode, supplier.SupplierCode),
                        (Suppliers.Fields.Title,        supplier.Title)
                    ]))
                {
                    processed++;
                    continue;
                }

                if (!existingSuppliers.TryGetValue(supplier.SupplierCode, out var existing))
                {
                    var added = await list.Items.AddBatchAsync(batch, new Dictionary<string, object>
                    {
                        [Suppliers.Fields.SupplierCode] = supplier.SupplierCode,
                        [Suppliers.Fields.Title]       = supplier.Title,
                        [Suppliers.Fields.Deleted]     = false
                    });
                    existingSuppliers[supplier.SupplierCode] = added;
                    created++;
                    pendingOperations++;
                }
                else
                {
                    var changed = SetIfChanged(existing, Suppliers.Fields.Title, supplier.Title);
                    changed |= SetIfChanged(existing, Suppliers.Fields.Deleted, false);

                    if (changed)
                    {
                        await existing.UpdateBatchAsync(batch);
                        updated++;
                        pendingOperations++;
                    }
                }

                if (pendingOperations >= _batchSize)
                {
                    await ExecuteBatchWithRetryAsync(context, batch, cancellationToken);
                    batch = context.NewBatch();
                    pendingOperations = 0;
                }

                processed++;

                if (processed % _progressLogInterval == 0 || processed == total)
                {
                    _logger.LogInformation(
                        "Suppliers sync progress - Processed: {Processed}/{Total}, Created: {Created}, Updated: {Updated}",
                        processed,
                        total,
                        created,
                        updated);
                }
            }

            if (pendingOperations > 0)
            {
                await ExecuteBatchWithRetryAsync(context, batch, cancellationToken);
            }

            _logger.LogInformation(
                "Suppliers sync complete — Created: {Created}, Updated: {Updated}",
                created, updated);
            
            return new SyncResult { EntityType = "Szállítók", CreatedCount = created, UpdatedCount = updated };
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            LogSyncError(ex, "Suppliers");
            throw;
        }
    }

    private static string Escape(string value) =>
        SecurityElement.Escape(value) ?? string.Empty;

    private async Task<List<IListItem>> LoadAllItemsByCamlQueryPagedAsync(
        IList list,
        string viewXml,
        string entity,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "{Entity} preload started with page size {PageSize}.",
            entity,
            _queryPageSize);

        var allItems = new List<IListItem>();
        string? nextPage = null;
        var pages = 0;

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            await list.LoadItemsByCamlQueryAsync(new CamlQueryOptions
            {
                ViewXml = viewXml,
                DatesInUtc = true,
                PagingInfo = nextPage
            });

            pages++;

            _logger.LogDebug(
                "{Entity} preload page {Page} loaded (total: {TotalLoaded}).",
                entity,
                pages,
                list.Items.Length);

            if (list.Items.Length == pages * _queryPageSize)
            {
                nextPage = $"Paged=TRUE&p_ID={list.Items.AsRequested().Last().Id}";
            }
            else
            {
                break;
            }
        }

        _logger.LogInformation(
            "{Entity} preload finished. Loaded {TotalLoaded} existing SharePoint item(s) in {Pages} page(s).",
            entity,
            list.Items.Length,
            pages);

        return list.Items.AsRequested().ToList();
    }

    private bool HasOversizedFields(
        string entityType,
        string entityKey,
        IEnumerable<(string FieldName, string? Value)> fields,
        int maxLength = 255)
    {
        var hasViolation = false;
        foreach (var (fieldName, value) in fields)
        {
            if (value is not null && value.Length > maxLength)
            {
                _logger.LogWarning(
                    "{EntityType} record '{Key}' skipped: field '{FieldName}' is {ActualLength} characters (max: {MaxLength}). Value prefix: '{ValuePrefix}'",
                    entityType,
                    entityKey,
                    fieldName,
                    value.Length,
                    maxLength,
                    value[..Math.Min(100, value.Length)]);
                hasViolation = true;
            }
        }
        return hasViolation;
    }

    private static bool SetIfChanged(IListItem item, string fieldName, object? newValue)
    {
        var currentValue = item.Values.TryGetValue(fieldName, out var value) ? value : null;

        if (Equals(currentValue, newValue))
        {
            return false;
        }

        item[fieldName] = newValue;
        return true;
    }

    private async Task ExecuteBatchWithRetryAsync(IPnPContext context, Batch batch, CancellationToken cancellationToken)
    {
        var attempt = 0;

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                await context.ExecuteAsync(batch, throwOnError: false);

                var failed = batch.Requests.Values
                    .Where(r => (int)r.ResponseHttpStatusCode >= 400)
                    .ToList();

                if (failed.Count == 0)
                    return;

                foreach (var req in failed)
                {
                    _logger.LogError(
                        "Batch item failed. HTTP {StatusCode} (SPRequestGuid: {RequestGuid}): {ResponseJson}",
                        (int)req.ResponseHttpStatusCode,
                        req.SPRequestGuid,
                        req.ResponseJson);
                }

                var firstStatus = failed[0].ResponseHttpStatusCode;
                var firstMessage = failed[0].ResponseJson ?? string.Empty;
                throw new HttpRequestException(
                    $"{failed.Count} batch item(s) failed. First error ({(int)firstStatus}): {firstMessage}",
                    inner: null,
                    statusCode: firstStatus);
            }
            catch (Exception ex) when (attempt < _maxRetryAttempts - 1 && IsTransient(ex))
            {
                attempt++;
                var jitterMs = Random.Shared.Next(0, 250);
                var delay = TimeSpan.FromMilliseconds((_retryBaseDelayMs * Math.Pow(2, attempt - 1)) + jitterMs);

                _logger.LogWarning(
                    ex,
                    "Transient SharePoint batch error. Retrying attempt {Attempt}/{MaxAttempts} after {DelayMs}ms.",
                    attempt + 1,
                    _maxRetryAttempts,
                    delay.TotalMilliseconds);

                await Task.Delay(delay, cancellationToken);
            }
        }
    }

    private static bool IsTransient(Exception ex)
    {
        if (ex is HttpRequestException httpEx)
        {
            if (httpEx.StatusCode is HttpStatusCode.TooManyRequests or HttpStatusCode.ServiceUnavailable or HttpStatusCode.GatewayTimeout)
                return true;

            // Network-level errors wrapped in HttpRequestException (e.g. connection reset)
            if (httpEx.InnerException is SocketException socketEx)
                return IsTransientSocketError(socketEx.SocketErrorCode);
        }

        if (ex is SocketException se)
            return IsTransientSocketError(se.SocketErrorCode);

        var message = ex.Message;
        return message.Contains("429", StringComparison.OrdinalIgnoreCase)
            || message.Contains("503", StringComparison.OrdinalIgnoreCase)
            || message.Contains("throttl", StringComparison.OrdinalIgnoreCase)
            || message.Contains("timeout", StringComparison.OrdinalIgnoreCase)
            || message.Contains("temporar", StringComparison.OrdinalIgnoreCase);
    }

    // Transient socket errors worth retrying; DNS failure (HostNotFound) is NOT retried.
    private static bool IsTransientSocketError(SocketError code) =>
        code is SocketError.ConnectionReset
            or SocketError.ConnectionAborted
            or SocketError.TimedOut
            or SocketError.NetworkDown
            or SocketError.NetworkUnreachable
            or SocketError.NetworkReset;

    private void LogSyncError(Exception ex, string entity)
    {
        if (IsNetworkError(ex))
        {
            _logger.LogError(
                ex,
                "{Entity} sync failed: SharePoint is not reachable. Check network connectivity and that the site URL is correct. ({Message})",
                entity,
                ex.InnerException?.Message ?? ex.Message);
        }
        else
        {
            _logger.LogError(ex, "{Entity} sync failed: unexpected error.", entity);
        }
    }

    private static bool IsNetworkError(Exception ex)
    {
        var inner = ex is HttpRequestException ? ex.InnerException : ex;
        if (inner is SocketException socketEx)
        {
            return socketEx.SocketErrorCode is
                SocketError.HostNotFound or
                SocketError.NoData or
                SocketError.HostUnreachable or
                SocketError.NetworkUnreachable or
                SocketError.NetworkDown or
                SocketError.ConnectionRefused or
                SocketError.ConnectionReset or
                SocketError.ConnectionAborted or
                SocketError.TimedOut;
        }

        if (ex is HttpRequestException httpEx)
        {
            var msg = httpEx.Message;
            return msg.Contains("No such host", StringComparison.OrdinalIgnoreCase)
                || msg.Contains("Connection refused", StringComparison.OrdinalIgnoreCase)
                || msg.Contains("forcibly closed", StringComparison.OrdinalIgnoreCase)
                || msg.Contains("actively refused", StringComparison.OrdinalIgnoreCase);
        }

        return false;
    }
}

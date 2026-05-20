using SPO_Sync_Tool.Models;

namespace SPO_Sync_Tool.Services;

public interface ISharePointService
{
    Task<SyncResult> SyncProductsAsync(IReadOnlyList<Product> products, CancellationToken cancellationToken);
    Task<SyncResult> SyncCustomersAsync(IReadOnlyList<Customer> customers, CancellationToken cancellationToken);
    Task<SyncResult> SyncSuppliersAsync(IReadOnlyList<Supplier> suppliers, CancellationToken cancellationToken);
}

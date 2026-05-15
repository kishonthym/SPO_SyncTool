using SPO_Sync_Tool.Models;

namespace SPO_Sync_Tool.Services;

public interface ISharePointService
{
    Task SyncProductsAsync(IReadOnlyList<Product> products, CancellationToken cancellationToken);
    Task SyncCustomersAsync(IReadOnlyList<Customer> customers, CancellationToken cancellationToken);
    Task SyncSuppliersAsync(IReadOnlyList<Supplier> suppliers, CancellationToken cancellationToken);
}

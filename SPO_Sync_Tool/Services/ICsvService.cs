using SPO_Sync_Tool.Models;

namespace SPO_Sync_Tool.Services;

public interface ICsvService
{
    IReadOnlyList<Product> ReadProducts(string filePath);
    IReadOnlyList<Customer> ReadCustomers(string filePath);
    IReadOnlyList<Supplier> ReadSuppliers(string filePath);
}

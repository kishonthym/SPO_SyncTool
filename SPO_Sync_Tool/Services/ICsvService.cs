using SPO_Sync_Tool.Models;

namespace SPO_Sync_Tool.Services;

public interface ICsvService
{
    CsvReadResult<Product> ReadProducts(string filePath);
    CsvReadResult<Customer> ReadCustomers(string filePath);
    CsvReadResult<Supplier> ReadSuppliers(string filePath);
}

using CsvHelper.Configuration;

namespace SPO_Sync_Tool.Models;

// SupplierCode maps to SP field "SzallitoKod"
public sealed class Supplier
{
    public string SupplierCode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;

    public sealed class Map : ClassMap<Supplier>
    {
        public Map()
        {
            Map(m => m.SupplierCode).Index(0);
            Map(m => m.Title).Index(1);
        }
    }
}

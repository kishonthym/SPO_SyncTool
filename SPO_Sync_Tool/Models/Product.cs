using CsvHelper.Configuration;

namespace SPO_Sync_Tool.Models;

public sealed class Product
{
    public string ProductCode { get; set; } = string.Empty;
    public string PartnerProdCode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Me { get; set; } = string.Empty;

    public sealed class Map : ClassMap<Product>
    {
        public Map()
        {
            Map(m => m.ProductCode).Index(0);
            Map(m => m.PartnerProdCode).Index(1);
            Map(m => m.Title).Index(2);
            Map(m => m.Me).Index(3);
        }
    }
}

using CsvHelper.Configuration;

namespace SPO_Sync_Tool.Models;

// CustomerCode maps to SP field "VevoKod" (legacy naming inconsistency preserved)
public sealed class Customer
{
    public string CustomerCode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Zip { get; set; } = string.Empty;
    public string Settlement { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;

    public sealed class Map : ClassMap<Customer>
    {
        public Map()
        {
            Map(m => m.CustomerCode).Index(0);
            Map(m => m.Title).Index(1);
            Map(m => m.Zip).Index(2);
            Map(m => m.Settlement).Index(3);
            Map(m => m.Address).Index(4);
        }
    }
}

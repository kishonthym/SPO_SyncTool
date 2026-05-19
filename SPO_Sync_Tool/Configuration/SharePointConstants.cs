namespace SPO_Sync_Tool.Configuration;

/// <summary>
/// SharePoint list names and field names constants.
/// </summary>
public static class SharePointConstants
{
    /// <summary>
    /// Products list ("Cikkek") constants.
    /// </summary>
    public static class Products
    {
        public const string ListName = "Cikkek";

        public static class Fields
        {
            public const string Id = "ID";
            public const string ProductCode = "ProductCode";
            public const string PartnerProdCode = "PartnerProdCode";
            public const string Title = "Title";
            public const string Me = "Me";
            public const string Deleted = "Deleted";
        }
    }

    /// <summary>
    /// Customers list ("Vevok") constants.
    /// </summary>
    public static class Customers
    {
        public const string ListName = "Vevok";

        public static class Fields
        {
            public const string Id = "ID";
            public const string CustomerCode = "VevoKod";
            public const string Title = "Title";
            public const string Zip = "Zip";
            public const string Settlement = "Settlement";
            public const string Address = "Address";
            public const string Deleted = "Deleted";
        }
    }

    /// <summary>
    /// Suppliers list ("Szallitok") constants.
    /// </summary>
    public static class Suppliers
    {
        public const string ListName = "Szallitok";

        public static class Fields
        {
            public const string Id = "ID";
            public const string SupplierCode = "SzallitoKod";
            public const string Title = "Title";
            public const string Deleted = "Deleted";
        }
    }
}

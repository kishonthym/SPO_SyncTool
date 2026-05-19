namespace SPO_Sync_Tool.Configuration;

public sealed class SyncSettings
{
    public string SpsUrl { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public string ProductsFileName { get; set; } = string.Empty;
    public string CustomersFileName { get; set; } = string.Empty;
    public string SuppliersFileName { get; set; } = string.Empty;
    public int StartHour { get; set; } = 2;
    public int StartMinute { get; set; } = 0;
}

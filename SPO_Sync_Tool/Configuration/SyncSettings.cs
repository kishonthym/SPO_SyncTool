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
    public int SharePointBatchSize { get; set; } = 100;
    public int SharePointQueryPageSize { get; set; } = 1999;
    public int ProgressLogInterval { get; set; } = 100;
    public int MaxRetryAttempts { get; set; } = 3;
    public int RetryBaseDelayMs { get; set; } = 500;
}

namespace SPO_Sync_Tool.Models;

public sealed class SyncResult
{
    public string EntityType { get; set; } = string.Empty;
    public int CreatedCount { get; set; }
    public int UpdatedCount { get; set; }
    public int CsvRowCount { get; set; }
    public int SkippedCsvRowCount { get; set; }
    public bool HasCsvError { get; set; }
    public string CsvErrorMessage { get; set; } = string.Empty;
    public int TotalCount => CreatedCount + UpdatedCount;
}

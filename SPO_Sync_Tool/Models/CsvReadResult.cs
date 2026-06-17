namespace SPO_Sync_Tool.Models;

public sealed record CsvReadResult<T>(IReadOnlyList<T> Records, int SkippedCount);

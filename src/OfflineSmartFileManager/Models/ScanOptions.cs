namespace OfflineSmartFileManager.Models;

public sealed class ScanOptions
{
    public List<string> Roots { get; init; } = [];
    public List<string> ExcludedPaths { get; init; } = [];
    public List<string> ExcludedExtensions { get; init; } = [];
    public long LargeFileThresholdBytes { get; init; } = 500L * 1024 * 1024;
    public TimeSpan OldFileAge { get; init; } = TimeSpan.FromDays(365);
    public bool IncludeDownloadsAnalysis { get; init; } = true;
    public bool IncludeTempFiles { get; init; } = true;
}

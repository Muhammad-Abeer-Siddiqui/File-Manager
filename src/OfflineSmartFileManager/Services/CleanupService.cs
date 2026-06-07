using Microsoft.VisualBasic.FileIO;
using OfflineSmartFileManager.Data;
using OfflineSmartFileManager.Models;

namespace OfflineSmartFileManager.Services;

public sealed class CleanupService
{
    private readonly FileSystemSafety _safety = new();

    public async Task<CleanupResult> DeleteApprovedAsync(IEnumerable<ScanItem> selectedItems, bool permanentDelete, CancellationToken token)
    {
        var result = new CleanupResult();
        foreach (var item in selectedItems)
        {
            token.ThrowIfCancellationRequested();
            if (_safety.IsProtectedPath(item.FullPath))
            {
                result.Errors.Add($"Protected path skipped: {item.FullPath}");
                continue;
            }

            try
            {
                if (item.IsFolder)
                {
                    if (permanentDelete)
                    {
                        Directory.Delete(item.FullPath, recursive: true);
                    }
                    else
                    {
                        FileSystem.DeleteDirectory(item.FullPath, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
                    }
                    result.FoldersDeleted++;
                }
                else
                {
                    if (permanentDelete)
                    {
                        File.Delete(item.FullPath);
                    }
                    else
                    {
                        FileSystem.DeleteFile(item.FullPath, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
                    }
                    result.FilesDeleted++;
                    result.BytesRecovered += item.SizeBytes;
                }

                await CleanupHistoryRepository.AddAsync(item, permanentDelete);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                result.Errors.Add($"{item.FullPath}: {ex.Message}");
            }
        }

        return result;
    }
}

public sealed class CleanupResult
{
    public int FilesDeleted { get; set; }
    public int FoldersDeleted { get; set; }
    public long BytesRecovered { get; set; }
    public List<string> Errors { get; } = [];
}

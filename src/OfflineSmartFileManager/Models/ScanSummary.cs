using System.Collections.ObjectModel;

namespace OfflineSmartFileManager.Models;

public sealed class ScanSummary
{
    public ObservableCollection<ScanItem> Items { get; } = [];
    public int EmptyFolderCount => Items.Count(i => i.HasCategory(ScanCategory.EmptyFolder));
    public int DuplicateFileCount => Items.Count(i => i.HasCategory(ScanCategory.DuplicateFile));
    public int OldFileCount => Items.Count(i => i.HasCategory(ScanCategory.OldFile));
    public int TemporaryFileCount => Items.Count(i => i.HasCategory(ScanCategory.TemporaryFile));
    public long PotentialRecoveryBytes => Items.Where(i => i.IsSelected).Sum(i => i.SizeBytes);
}

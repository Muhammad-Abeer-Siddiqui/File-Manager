using System.Collections.ObjectModel;

namespace OfflineSmartFileManager.Models;

public sealed class ScanSummary
{
    public ObservableCollection<ScanItem> Items { get; } = [];
    public int EmptyFolderCount => Items.Count(i => i.Category == ScanCategory.EmptyFolder);
    public int DuplicateFileCount => Items.Count(i => i.Category == ScanCategory.DuplicateFile);
    public int OldFileCount => Items.Count(i => i.Category == ScanCategory.OldFile);
    public int TemporaryFileCount => Items.Count(i => i.Category == ScanCategory.TemporaryFile);
    public long PotentialRecoveryBytes => Items.Where(i => i.IsSelected).Sum(i => i.SizeBytes);
}

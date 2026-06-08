using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace OfflineSmartFileManager.Models;

public enum ScanCategory
{
    EmptyFolder,
    DuplicateFile,
    LargeFile,
    OldFile,
    TemporaryFile,
    DownloadClutter
}

public sealed class ScanItem : INotifyPropertyChanged
{
    private bool _isSelected;
    private bool _isIgnored;
    private readonly HashSet<ScanCategory> _categories = [];
    private readonly List<string> _reasons = [];

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value)
            {
                return;
            }
            _isSelected = value;
            OnPropertyChanged();
        }
    }

    public bool IsIgnored
    {
        get => _isIgnored;
        set
        {
            if (_isIgnored == value)
            {
                return;
            }

            _isIgnored = value;
            if (_isIgnored)
            {
                IsSelected = false;
            }
            OnPropertyChanged();
        }
    }

    public string Name { get; init; } = "";
    public string FullPath { get; init; } = "";
    public long SizeBytes { get; init; }
    public DateTime CreatedUtc { get; init; }
    public DateTime ModifiedUtc { get; init; }
    public DateTime AccessedUtc { get; init; }
    public string? DuplicateGroupId { get; private set; }
    public bool IsFolder { get; init; }
    public string DisplaySize => SizeBytes == 0 ? "-" : StorageFormatter.FormatBytes(SizeBytes);
    public string Category => CategorySummary;
    public string Reason => ReasonSummary;
    public string CategorySummary => string.Join(", ", _categories.Select(FormatCategory));
    public string ReasonSummary => string.Join(" | ", _reasons);

    public void AddMatch(ScanCategory category, string reason, string? duplicateGroupId = null)
    {
        if (_categories.Add(category))
        {
            OnPropertyChanged(nameof(CategorySummary));
        }

        if (!_reasons.Contains(reason, StringComparer.Ordinal))
        {
            _reasons.Add(reason);
            OnPropertyChanged(nameof(ReasonSummary));
        }

        if (!string.IsNullOrWhiteSpace(duplicateGroupId))
        {
            DuplicateGroupId = duplicateGroupId;
            OnPropertyChanged(nameof(DuplicateGroupId));
        }
    }

    public bool HasCategory(ScanCategory category) => _categories.Contains(category);

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    private static string FormatCategory(ScanCategory category)
    {
        return category switch
        {
            ScanCategory.EmptyFolder => "Empty Folder",
            ScanCategory.DuplicateFile => "Duplicate File",
            ScanCategory.LargeFile => "Large File",
            ScanCategory.OldFile => "Old File",
            ScanCategory.TemporaryFile => "Temporary File",
            ScanCategory.DownloadClutter => "Download Clutter",
            _ => category.ToString()
        };
    }
}

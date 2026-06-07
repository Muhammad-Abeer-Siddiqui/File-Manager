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
    public ScanCategory Category { get; init; }
    public string Name { get; init; } = "";
    public string FullPath { get; init; } = "";
    public long SizeBytes { get; init; }
    public DateTime CreatedUtc { get; init; }
    public DateTime ModifiedUtc { get; init; }
    public DateTime AccessedUtc { get; init; }
    public string Reason { get; init; } = "";
    public string? DuplicateGroupId { get; init; }
    public bool IsFolder { get; init; }
    public string DisplaySize => SizeBytes == 0 ? "-" : StorageFormatter.FormatBytes(SizeBytes);

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}

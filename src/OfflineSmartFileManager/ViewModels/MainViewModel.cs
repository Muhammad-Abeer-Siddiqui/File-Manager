using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using OfflineSmartFileManager.Models;
using OfflineSmartFileManager.Services;

namespace OfflineSmartFileManager.ViewModels;

public sealed class MainViewModel : INotifyPropertyChanged
{
    private readonly ScannerService _scanner = new();
    private readonly CleanupService _cleanup = new();
    private readonly RelayCommand _startSimulationCommand;
    private readonly RelayCommand _cancelScanCommand;
    private readonly RelayCommand _proceedCleanupCommand;
    private CancellationTokenSource? _scanCts;
    private bool _refreshVisibleItemsQueued;
    private double _progress;
    private string _status = "Simulate Cleanup mode is ready. Nothing will be changed during scans.";
    private bool _isScanning;
    private string _rootPath = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    private string _searchText = "";

    public MainViewModel()
    {
        _startSimulationCommand = new RelayCommand(_ => StartSimulationAsync(), _ => !IsScanning);
        _cancelScanCommand = new RelayCommand(_ => CancelScanAsync(), _ => IsScanning);
        _proceedCleanupCommand = new RelayCommand(_ => ProceedCleanupAsync(), _ => !IsScanning && Items.Any(i => i.IsSelected));

        StartSimulationCommand = _startSimulationCommand;
        CancelScanCommand = _cancelScanCommand;
        ProceedCleanupCommand = _proceedCleanupCommand;
        OpenLocationCommand = new RelayCommand(p => OpenLocationAsync(p as ScanItem));
        SelectAllCommand = new RelayCommand(_ => SetSelectionAsync(true));
        DeselectAllCommand = new RelayCommand(_ => SetSelectionAsync(false));
        ExportCsvCommand = new RelayCommand(_ => ReportExporter.ExportCsvAsync(Items, "simulation-report.csv"));
        ExportTxtCommand = new RelayCommand(_ => ReportExporter.ExportTxtAsync(Items, "simulation-report.txt"));
        ExportPdfCommand = new RelayCommand(_ => ReportExporter.ExportPdfPlaceholderAsync(Items, "simulation-report.pdf"));
    }

    public ObservableCollection<ScanItem> Items { get; } = [];
    public ObservableCollection<ScanItem> VisibleItems { get; } = [];
    public ICommand StartSimulationCommand { get; }
    public ICommand CancelScanCommand { get; }
    public ICommand ProceedCleanupCommand { get; }
    public ICommand OpenLocationCommand { get; }
    public ICommand SelectAllCommand { get; }
    public ICommand DeselectAllCommand { get; }
    public ICommand ExportCsvCommand { get; }
    public ICommand ExportTxtCommand { get; }
    public ICommand ExportPdfCommand { get; }

    public string RootPath { get => _rootPath; set => SetField(ref _rootPath, value); }
    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetField(ref _searchText, value))
            {
                RefreshVisibleItems();
            }
        }
    }
    public bool IsScanning
    {
        get => _isScanning;
        set
        {
            if (SetField(ref _isScanning, value))
            {
                RefreshCommandStates();
            }
        }
    }
    public double Progress { get => _progress; set => SetField(ref _progress, value); }
    public string Status { get => _status; set => SetField(ref _status, value); }
    public string PotentialRecovery => StorageFormatter.FormatBytes(Items.Where(i => i.IsSelected && !i.IsIgnored).Sum(i => i.SizeBytes));
    public int EmptyFolderCount => Items.Count(i => i.HasCategory(ScanCategory.EmptyFolder));
    public int DuplicateFileCount => Items.Count(i => i.HasCategory(ScanCategory.DuplicateFile));
    public int OldFileCount => Items.Count(i => i.HasCategory(ScanCategory.OldFile));
    public int TemporaryFileCount => Items.Count(i => i.HasCategory(ScanCategory.TemporaryFile));

    private async Task StartSimulationAsync()
    {
        _scanCts = new CancellationTokenSource();
        IsScanning = true;
        Items.Clear();
        VisibleItems.Clear();
        Progress = 0;
        Status = "Scanning in read-only Simulate Cleanup mode...";
        var options = new ScanOptions { Roots = [RootPath] };
        var progress = new Progress<double>(p => Progress = p * 100);

        try
        {
            var summary = await _scanner.SimulateCleanupAsync(options, progress, _scanCts.Token);
            foreach (var item in OrderItems(summary.Items))
            {
                item.PropertyChanged += ScanItemPropertyChanged;
                Items.Add(item);
            }
            RefreshVisibleItems();
            RefreshSummary();
            Status = $"Simulation complete. {Items.Count} reviewable items found.";
        }
        catch (OperationCanceledException)
        {
            Status = "Scan canceled. No files were changed.";
        }
        finally
        {
            IsScanning = false;
            _scanCts.Dispose();
            _scanCts = null;
        }
    }

    private Task CancelScanAsync()
    {
        _scanCts?.Cancel();
        return Task.CompletedTask;
    }

    private async Task ProceedCleanupAsync()
    {
        var selected = Items.Where(i => i.IsSelected && !i.IsIgnored).ToList();
        var files = selected.Count(i => !i.IsFolder);
        var folders = selected.Count(i => i.IsFolder);
        var size = StorageFormatter.FormatBytes(selected.Sum(i => i.SizeBytes));
        var message = $"Selected files: {files}\nSelected folders: {folders}\nSpace to recover: {size}\n\nChanges will be made. Continue?";
        if (MessageBox.Show(message, "Final cleanup confirmation", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
        {
            return;
        }

        var result = await _cleanup.DeleteApprovedAsync(selected, CancellationToken.None);
        foreach (var item in selected.Where(WasRemoved))
        {
            item.PropertyChanged -= ScanItemPropertyChanged;
            Items.Remove(item);
        }
        RefreshVisibleItems();
        RefreshSummary();
        Status = $"Cleanup finished. Files: {result.FilesDeleted}, folders: {result.FoldersDeleted}, recovered: {StorageFormatter.FormatBytes(result.BytesRecovered)}.";
        if (result.Errors.Count > 0)
        {
            MessageBox.Show(string.Join(Environment.NewLine, result.Errors.Take(20)), "Cleanup warnings", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private static Task OpenLocationAsync(ScanItem? item)
    {
        if (item is null)
        {
            return Task.CompletedTask;
        }

        var path = item.IsFolder ? item.FullPath : Path.GetDirectoryName(item.FullPath);
        if (!string.IsNullOrWhiteSpace(path) && Directory.Exists(path))
        {
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{path}\"") { UseShellExecute = true });
        }
        return Task.CompletedTask;
    }

    private Task SetSelectionAsync(bool selected)
    {
        foreach (var item in Items)
        {
            if (!item.IsIgnored)
            {
                item.IsSelected = selected;
            }
        }
        RefreshSummary();
        return Task.CompletedTask;
    }

    private void RefreshSummary()
    {
        OnPropertyChanged(nameof(PotentialRecovery));
        OnPropertyChanged(nameof(EmptyFolderCount));
        OnPropertyChanged(nameof(DuplicateFileCount));
        OnPropertyChanged(nameof(OldFileCount));
        OnPropertyChanged(nameof(TemporaryFileCount));
        RefreshCommandStates();
    }

    private void ScanItemPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(ScanItem.IsSelected) or nameof(ScanItem.IsIgnored))
        {
            RefreshSummary();
            if (e.PropertyName == nameof(ScanItem.IsIgnored))
            {
                QueueVisibleItemsRefresh();
            }
        }
    }

    private static bool WasRemoved(ScanItem item)
    {
        return item.IsFolder ? !Directory.Exists(item.FullPath) : !File.Exists(item.FullPath);
    }

    private static IEnumerable<ScanItem> OrderItems(IEnumerable<ScanItem> items)
    {
        return items
            .OrderBy(i => i.IsIgnored)
            .ThenByDescending(i => i.SizeBytes)
            .ThenBy(i => i.FullPath, StringComparer.OrdinalIgnoreCase);
    }

    private IEnumerable<ScanItem> FilterItems()
    {
        if (string.IsNullOrWhiteSpace(SearchText))
        {
            return Items;
        }

        return Items.Where(i =>
            i.FullPath.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
            i.CategorySummary.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
            i.ReasonSummary.Contains(SearchText, StringComparison.OrdinalIgnoreCase));
    }

    private void RefreshVisibleItems()
    {
        var ordered = OrderItems(FilterItems()).ToList();
        VisibleItems.Clear();
        foreach (var item in ordered)
        {
            VisibleItems.Add(item);
        }
    }

    private void QueueVisibleItemsRefresh()
    {
        if (_refreshVisibleItemsQueued)
        {
            return;
        }

        _refreshVisibleItemsQueued = true;
        Application.Current.Dispatcher.BeginInvoke(() =>
        {
            _refreshVisibleItemsQueued = false;
            RefreshVisibleItems();
        }, DispatcherPriority.Background);
    }

    private void RefreshCommandStates()
    {
        _startSimulationCommand.RaiseCanExecuteChanged();
        _cancelScanCommand.RaiseCanExecuteChanged();
        _proceedCleanupCommand.RaiseCanExecuteChanged();
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    private bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }
        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }
}

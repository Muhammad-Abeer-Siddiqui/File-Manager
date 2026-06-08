using System.Collections.Concurrent;
using System.IO;
using System.Security.Cryptography;
using OfflineSmartFileManager.Models;

namespace OfflineSmartFileManager.Services;

public sealed class ScannerService
{
    private readonly FileSystemSafety _safety = new();

    public async Task<ScanSummary> SimulateCleanupAsync(
        ScanOptions options,
        IProgress<double> progress,
        CancellationToken cancellationToken)
    {
        var summary = new ScanSummary();
        var index = new Dictionary<string, ScanItem>(StringComparer.OrdinalIgnoreCase);
        var files = new ConcurrentBag<FileInfo>();
        var folders = new ConcurrentBag<DirectoryInfo>();
        var roots = options.Roots.Count == 0
            ? DriveInfo.GetDrives().Where(d => d.IsReady).Select(d => d.RootDirectory.FullName).ToList()
            : options.Roots;

        await Task.Run(() =>
        {
            var completed = 0;
            Parallel.ForEach(roots, new ParallelOptions { CancellationToken = cancellationToken }, root =>
            {
                Walk(root, options, files, folders, cancellationToken);
                progress.Report((double)Interlocked.Increment(ref completed) / roots.Count * 0.35);
            });
        }, cancellationToken);

        foreach (var folder in folders.Where(IsEmptyFolder))
        {
            cancellationToken.ThrowIfCancellationRequested();
            AddOrMergeItem(summary, index, new ScanItem
            {
                IsSelected = true,
                Name = folder.Name,
                FullPath = folder.FullName,
                CreatedUtc = folder.CreationTimeUtc,
                ModifiedUtc = folder.LastWriteTimeUtc,
                AccessedUtc = folder.LastAccessTimeUtc,
                IsFolder = true
            }, ScanCategory.EmptyFolder, "Folder contains no files or subfolders.");
        }

        AddLargeOldTempAndDownloadItems(summary, index, files, options);
        await AddDuplicateItemsAsync(summary, index, files, progress, cancellationToken);
        progress.Report(1);
        return summary;
    }

    private void Walk(string root, ScanOptions options, ConcurrentBag<FileInfo> files, ConcurrentBag<DirectoryInfo> folders, CancellationToken token)
    {
        if (_safety.IsProtectedPath(root) || _safety.IsExcluded(root, options.ExcludedPaths, options.ExcludedExtensions))
        {
            return;
        }

        var pending = new Stack<DirectoryInfo>();
        pending.Push(new DirectoryInfo(root));

        while (pending.Count > 0)
        {
            token.ThrowIfCancellationRequested();
            var current = pending.Pop();
            try
            {
                folders.Add(current);
                foreach (var file in current.EnumerateFiles())
                {
                    if (!_safety.IsExcluded(file.FullName, options.ExcludedPaths, options.ExcludedExtensions))
                    {
                        files.Add(file);
                    }
                }

                foreach (var directory in current.EnumerateDirectories())
                {
                    if (!_safety.IsProtectedPath(directory.FullName) &&
                        !_safety.IsExcluded(directory.FullName, options.ExcludedPaths, options.ExcludedExtensions))
                    {
                        pending.Push(directory);
                    }
                }
            }
            catch (UnauthorizedAccessException) { }
            catch (IOException) { }
        }
    }

    private static bool IsEmptyFolder(DirectoryInfo folder)
    {
        try
        {
            return !folder.EnumerateFileSystemInfos().Any();
        }
        catch
        {
            return false;
        }
    }

    private static void AddLargeOldTempAndDownloadItems(ScanSummary summary, Dictionary<string, ScanItem> index, IEnumerable<FileInfo> files, ScanOptions options)
    {
        var now = DateTime.UtcNow;
        var downloads = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        downloads = Path.Combine(downloads, "Downloads");
        string[] installerExtensions = [".msi", ".exe", ".zip", ".rar", ".7z"];
        string[] tempExtensions = [".tmp", ".temp", ".bak", ".old", ".log"];

        foreach (var file in files)
        {
            if (!file.Exists)
            {
                continue;
            }

            if (file.Length >= options.LargeFileThresholdBytes)
            {
                AddOrMergeItem(summary, index, ToItem(file), ScanCategory.LargeFile, $"File is larger than {StorageFormatter.FormatBytes(options.LargeFileThresholdBytes)}.");
            }

            if (now - file.LastAccessTimeUtc >= options.OldFileAge)
            {
                AddOrMergeItem(summary, index, ToItem(file), ScanCategory.OldFile, $"File has not been opened in at least {options.OldFileAge.TotalDays:0} days.");
            }

            if (options.IncludeTempFiles && tempExtensions.Contains(file.Extension, StringComparer.OrdinalIgnoreCase))
            {
                AddOrMergeItem(summary, index, ToItem(file), ScanCategory.TemporaryFile, "File extension indicates temporary or backup data.");
            }

            if (options.IncludeDownloadsAnalysis &&
                file.FullName.StartsWith(downloads, StringComparison.OrdinalIgnoreCase) &&
                installerExtensions.Contains(file.Extension, StringComparer.OrdinalIgnoreCase))
            {
                AddOrMergeItem(summary, index, ToItem(file), ScanCategory.DownloadClutter, "Installer or archive found in Downloads.");
            }
        }
    }

    private static async Task AddDuplicateItemsAsync(ScanSummary summary, Dictionary<string, ScanItem> index, IEnumerable<FileInfo> files, IProgress<double> progress, CancellationToken token)
    {
        var candidates = files.GroupBy(f => f.Length).Where(g => g.Count() > 1).SelectMany(g => g).ToList();
        var hashes = new ConcurrentDictionary<string, List<FileInfo>>();
        var done = 0;

        await Parallel.ForEachAsync(candidates, token, async (file, ct) =>
        {
            try
            {
                await using var stream = file.OpenRead();
                var hash = Convert.ToHexString(await SHA256.HashDataAsync(stream, ct));
                var list = hashes.GetOrAdd(hash, _ => []);
                lock (list)
                {
                    list.Add(file);
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            finally
            {
                progress.Report(0.35 + ((double)Interlocked.Increment(ref done) / Math.Max(1, candidates.Count) * 0.55));
            }
        });

        foreach (var group in hashes.Where(g => g.Value.Count > 1))
        {
            var ordered = group.Value.OrderByDescending(f => f.LastWriteTimeUtc).ToList();
            foreach (var duplicate in ordered.Skip(1))
            {
                AddOrMergeItem(summary, index, ToItem(duplicate), ScanCategory.DuplicateFile, "SHA-256 hash matches another file.", group.Key);
            }
        }
    }

    private static ScanItem ToItem(FileInfo file)
    {
        return new ScanItem
        {
            IsSelected = true,
            Name = file.Name,
            FullPath = file.FullName,
            SizeBytes = file.Length,
            CreatedUtc = file.CreationTimeUtc,
            ModifiedUtc = file.LastWriteTimeUtc,
            AccessedUtc = file.LastAccessTimeUtc
        };
    }

    private static void AddOrMergeItem(ScanSummary summary, Dictionary<string, ScanItem> index, ScanItem candidate, ScanCategory category, string reason, string? duplicateGroupId = null)
    {
        var key = candidate.FullPath;
        if (!index.TryGetValue(key, out var existing))
        {
            candidate.AddMatch(category, reason, duplicateGroupId);
            summary.Items.Add(candidate);
            index[key] = candidate;
            return;
        }

        existing.AddMatch(category, reason, duplicateGroupId);
    }
}

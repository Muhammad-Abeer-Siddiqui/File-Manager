namespace OfflineSmartFileManager.Services;

public sealed class FileSystemSafety
{
    private readonly string[] _protectedRoots =
    [
        Environment.GetFolderPath(Environment.SpecialFolder.Windows),
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        Environment.GetFolderPath(Environment.SpecialFolder.System),
        Environment.GetFolderPath(Environment.SpecialFolder.SystemX86)
    ];

    public bool IsProtectedPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return true;
        }

        var full = Normalize(path);
        return _protectedRoots
            .Where(p => !string.IsNullOrWhiteSpace(p))
            .Select(Normalize)
            .Any(root => full.Equals(root, StringComparison.OrdinalIgnoreCase) ||
                         full.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase));
    }

    public bool IsExcluded(string path, IReadOnlyCollection<string> excludedPaths, IReadOnlyCollection<string> excludedExtensions)
    {
        var full = Normalize(path);
        if (excludedPaths.Any(ex => full.StartsWith(Normalize(ex), StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }

        var extension = Path.GetExtension(path);
        return !string.IsNullOrWhiteSpace(extension) &&
               excludedExtensions.Any(ex => extension.Equals(ex.StartsWith('.') ? ex : "." + ex, StringComparison.OrdinalIgnoreCase));
    }

    private static string Normalize(string path)
    {
        return Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
    }
}

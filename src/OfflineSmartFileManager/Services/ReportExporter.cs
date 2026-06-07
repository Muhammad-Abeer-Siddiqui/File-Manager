using System.Text;
using OfflineSmartFileManager.Models;

namespace OfflineSmartFileManager.Services;

public static class ReportExporter
{
    public static async Task ExportCsvAsync(IEnumerable<ScanItem> items, string path)
    {
        var lines = new List<string> { "Selected,Category,Name,Path,SizeBytes,ModifiedUtc,Reason" };
        lines.AddRange(items.Select(i => string.Join(",", Escape(i.IsSelected.ToString()), Escape(i.Category.ToString()), Escape(i.Name), Escape(i.FullPath), i.SizeBytes, i.ModifiedUtc.ToString("O"), Escape(i.Reason))));
        await File.WriteAllLinesAsync(path, lines, Encoding.UTF8);
    }

    public static async Task ExportTxtAsync(IEnumerable<ScanItem> items, string path)
    {
        var builder = new StringBuilder();
        builder.AppendLine("Offline Smart File Manager - Simulation Report");
        builder.AppendLine($"Generated: {DateTime.Now:F}");
        builder.AppendLine();
        foreach (var item in items)
        {
            builder.AppendLine($"[{item.Category}] {item.FullPath}");
            builder.AppendLine($"  Size: {item.DisplaySize}");
            builder.AppendLine($"  Modified: {item.ModifiedUtc:u}");
            builder.AppendLine($"  Reason: {item.Reason}");
        }
        await File.WriteAllTextAsync(path, builder.ToString(), Encoding.UTF8);
    }

    public static async Task ExportPdfPlaceholderAsync(IEnumerable<ScanItem> items, string path)
    {
        var txtPath = Path.ChangeExtension(path, ".txt");
        await ExportTxtAsync(items, txtPath);
        await File.WriteAllTextAsync(path, "PDF export placeholder. Use the TXT report beside this file for the full offline report.", Encoding.UTF8);
    }

    private static string Escape(string value)
    {
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}

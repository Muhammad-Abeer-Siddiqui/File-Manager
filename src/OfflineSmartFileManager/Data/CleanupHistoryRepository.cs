using Microsoft.Data.Sqlite;
using OfflineSmartFileManager.Models;

namespace OfflineSmartFileManager.Data;

public static class CleanupHistoryRepository
{
    public static async Task AddAsync(ScanItem item, bool permanentDelete)
    {
        await using var connection = LocalDatabase.CreateConnection();
        await connection.OpenAsync();
        var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO cleanup_history (item_path, item_name, category, size_bytes, deleted_utc, permanent_delete)
            VALUES ($path, $name, $category, $size, $deleted, $permanent);
            """;
        command.Parameters.AddWithValue("$path", item.FullPath);
        command.Parameters.AddWithValue("$name", item.Name);
        command.Parameters.AddWithValue("$category", item.Category.ToString());
        command.Parameters.AddWithValue("$size", item.SizeBytes);
        command.Parameters.AddWithValue("$deleted", DateTime.UtcNow.ToString("O"));
        command.Parameters.AddWithValue("$permanent", permanentDelete ? 1 : 0);
        await command.ExecuteNonQueryAsync();
    }
}

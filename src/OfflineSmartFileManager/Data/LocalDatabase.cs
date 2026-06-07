using Microsoft.Data.Sqlite;

namespace OfflineSmartFileManager.Data;

public static class LocalDatabase
{
    public static string DatabasePath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "OfflineSmartFileManager",
        "storage-cleanup.db");

    public static async Task InitializeAsync()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(DatabasePath)!);
        await using var connection = CreateConnection();
        await connection.OpenAsync();
        var command = connection.CreateCommand();
        command.CommandText = Schema.Sql;
        await command.ExecuteNonQueryAsync();
    }

    public static SqliteConnection CreateConnection()
    {
        return new SqliteConnection($"Data Source={DatabasePath}");
    }
}

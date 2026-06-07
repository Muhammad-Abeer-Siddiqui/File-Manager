namespace OfflineSmartFileManager.Data;

public static class Schema
{
    public const string Sql = """
    CREATE TABLE IF NOT EXISTS settings (
        key TEXT PRIMARY KEY NOT NULL,
        value TEXT NOT NULL
    );

    CREATE TABLE IF NOT EXISTS exclusions (
        id INTEGER PRIMARY KEY AUTOINCREMENT,
        kind TEXT NOT NULL,
        value TEXT NOT NULL UNIQUE,
        created_utc TEXT NOT NULL
    );

    CREATE TABLE IF NOT EXISTS cleanup_history (
        id INTEGER PRIMARY KEY AUTOINCREMENT,
        item_path TEXT NOT NULL,
        item_name TEXT NOT NULL,
        category TEXT NOT NULL,
        size_bytes INTEGER NOT NULL,
        deleted_utc TEXT NOT NULL,
        permanent_delete INTEGER NOT NULL
    );

    CREATE TABLE IF NOT EXISTS scan_history (
        id INTEGER PRIMARY KEY AUTOINCREMENT,
        started_utc TEXT NOT NULL,
        completed_utc TEXT,
        root_paths TEXT NOT NULL,
        items_found INTEGER NOT NULL,
        potential_recovery_bytes INTEGER NOT NULL,
        mode TEXT NOT NULL
    );
    """;
}

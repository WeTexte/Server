using Microsoft.Data.Sqlite;
using WeText.utils;

namespace WeText.Database;

/// <summary>
/// Handles SQLite database file creation, PRAGMA configuration, schema migration, and initial seeding.
/// </summary>
public static class DatabaseInitializer
{
    private static readonly ContextLogger Log = Logger.For("database");

    /// <summary>
    /// Resolves the database file path from <c>WETEXT_DATA_DIR</c> or defaults to <c>./data/wetext.db</c>.
    /// </summary>
    public static string GetDatabasePath()
    {
        string dataDir = Environment.GetEnvironmentVariable("WETEXT_DATA_DIR") ?? "./data";
        Directory.CreateDirectory(dataDir);
        return Path.Combine(dataDir, "wetext.db");
    }

    /// <summary>
    /// Initializes the SQLite database schema and seeds default data on first run.
    /// </summary>
    /// <returns>The resolved file path to the SQLite database.</returns>
    public static string Initialize()
    {
        string dbPath = GetDatabasePath();
        bool isFirstRun = !File.Exists(dbPath);

        try
        {
            using var connection = new SqliteConnection($"Data Source={dbPath}");
            connection.Open();

            ConfigurePragmas(connection);
            CreateSchema(connection);

            if (isFirstRun)
            {
                Log.Info($"First startup detected. Initializing database at {dbPath}...");
                SeedDefaultData(connection);
                Log.Info("Default database seed completed.");
            }
            else
            {
                Log.Info($"Database loaded from {dbPath}.");
            }

            return dbPath;
        }
        catch (SqliteException ex)
        {
            Log.Error($"Critical failure while initializing database at {dbPath}.", ex);
            throw;
        }
    }

    private static void ConfigurePragmas(SqliteConnection connection)
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            PRAGMA journal_mode = WAL;
            PRAGMA synchronous = NORMAL;
            PRAGMA foreign_keys = ON;
            """;
        cmd.ExecuteNonQuery();
    }

    private static void CreateSchema(SqliteConnection connection)
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS user (
                user_uuid TEXT PRIMARY KEY NOT NULL,
                userName TEXT NOT NULL,
                pseudo TEXT,
                profilePicturePath TEXT,
                is_banned INTEGER NOT NULL DEFAULT 0
            ) WITHOUT ROWID, STRICT;

            CREATE TABLE IF NOT EXISTS tag (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                name TEXT NOT NULL UNIQUE,
                canEditMessage INTEGER NOT NULL DEFAULT 0,
                canEditChannel INTEGER NOT NULL DEFAULT 0,
                canEditServer INTEGER NOT NULL DEFAULT 0
            ) STRICT;

            CREATE TABLE IF NOT EXISTS channel (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                name TEXT NOT NULL
            ) STRICT;

            CREATE TABLE IF NOT EXISTS user_tag (
                user_uuid TEXT NOT NULL REFERENCES user(user_uuid) ON DELETE CASCADE,
                tag_id INTEGER NOT NULL REFERENCES tag(id) ON DELETE CASCADE,
                PRIMARY KEY (user_uuid, tag_id)
            ) WITHOUT ROWID, STRICT;

            CREATE TABLE IF NOT EXISTS channel_tag (
                channel_id INTEGER NOT NULL REFERENCES channel(id) ON DELETE CASCADE,
                tag_id INTEGER NOT NULL REFERENCES tag(id) ON DELETE CASCADE,
                PRIMARY KEY (channel_id, tag_id)
            ) WITHOUT ROWID, STRICT;
            """;
        cmd.ExecuteNonQuery();
    }

    private static void SeedDefaultData(SqliteConnection connection)
    {
        using var transaction = connection.BeginTransaction();
        using var cmd = connection.CreateCommand();
        cmd.Transaction = transaction;

        cmd.CommandText = "INSERT INTO channel (name) VALUES ('General') RETURNING id;";
        int channelId = Convert.ToInt32(cmd.ExecuteScalar());

        string tableName = $"message_{channelId}";

        cmd.CommandText = $"""
                           CREATE TABLE IF NOT EXISTS {tableName} (
                               id INTEGER PRIMARY KEY AUTOINCREMENT,
                               channel_id INTEGER NOT NULL REFERENCES channel(id) ON DELETE CASCADE,
                               content TEXT NOT NULL,
                               user_uuid TEXT NOT NULL REFERENCES user(user_uuid),
                               creation_date TEXT NOT NULL DEFAULT (datetime('now', 'localtime'))
                           ) STRICT;
                           """;
        cmd.ExecuteNonQuery();

        transaction.Commit();
    }
}
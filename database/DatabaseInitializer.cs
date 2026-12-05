using Microsoft.Data.Sqlite;
using WeText.utils;

namespace WeText.database;

public static class DatabaseInitializer
{
    private static readonly ContextLogger Log = Logger.For("database");
    public static string GetDatabasePath()
    {
        string dataDir = Environment.GetEnvironmentVariable("WETEXT_DATA_DIR") ?? "./data";
        Directory.CreateDirectory(dataDir);
        return Path.Combine(dataDir, "wetext.db");
    }
    
    public static SqliteConnection Initialize()
    {
        string dbPath = GetDatabasePath();
        bool isFirstRun = !File.Exists(dbPath);

        var connexion = new SqliteConnection($"Data Source={dbPath}");
        connexion.Open();

        ConfigurePragmas(connexion);
        CreateSchema(connexion);

        if (isFirstRun)
        {
            Log.Info($"First starting. Initializing {dbPath}...");
            SeedDefaultData(connexion);
            Log.Info("Default data created.");
        }
        else
        {
            Log.Info($"Database loaded ({dbPath}).");
        }

        return connexion;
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
                                  isBanned INT DEFAULT 0
                              ) WITHOUT ROWID, STRICT;

                              CREATE TABLE IF NOT EXISTS tag (
                                  id INTEGER PRIMARY KEY AUTOINCREMENT,
                                  name TEXT NOT NULL UNIQUE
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

                              CREATE TABLE IF NOT EXISTS message (
                                  id INTEGER PRIMARY KEY AUTOINCREMENT,
                                  channel_id INTEGER NOT NULL REFERENCES channel(id) ON DELETE CASCADE,
                                  content TEXT NOT NULL,
                                  user_uuid TEXT NOT NULL REFERENCES user(user_uuid),
                                  creation_date TEXT NOT NULL DEFAULT (datetime('now', 'localtime')),
                                  channel_message_id INTEGER NOT NULL,
                                  UNIQUE(channel_id, channel_message_id)
                              ) STRICT;

                              CREATE INDEX IF NOT EXISTS idx_message_channel_id 
                                  ON message(channel_id, channel_message_id DESC);
                          """;
        cmd.ExecuteNonQuery();
    }
    
    private static void SeedDefaultData(SqliteConnection connection)
    {
        using var transaction = connection.BeginTransaction();
        using var cmd = connection.CreateCommand();
        cmd.Transaction = transaction;
        
        cmd.CommandText = "INSERT INTO channel (name) VALUES ('General');";
        
        cmd.ExecuteNonQuery();
        transaction.Commit();
    }
}
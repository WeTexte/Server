using Microsoft.Data.Sqlite;
using WeText.utils;

namespace WeText.database;

public static class DatabaseInitializer
{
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
            Logger.Info($"[Database] First starting. Initializing {dbPath}...");
            SeedDefaultData(connexion);
            Logger.Info("[Database] Default data created.");
        }
        else
        {
            Logger.Info($"[Database] database loaded ({dbPath}).");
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
                                  user_uuid TEXT PRIMARY KEY
                              );

                              CREATE TABLE IF NOT EXISTS tag (
                                  id INTEGER PRIMARY KEY AUTOINCREMENT,
                                  name TEXT NOT NULL UNIQUE
                              );

                              CREATE TABLE IF NOT EXISTS channel (
                                  id INTEGER PRIMARY KEY AUTOINCREMENT,
                                  name TEXT NOT NULL
                              );

                              CREATE TABLE IF NOT EXISTS user_tag (
                                  user_uuid TEXT NOT NULL REFERENCES user(user_uuid) ON DELETE CASCADE,
                                  tag_id INTEGER NOT NULL REFERENCES tag(id) ON DELETE CASCADE,
                                  PRIMARY KEY (user_uuid, tag_id)
                              );

                              CREATE TABLE IF NOT EXISTS channel_tag (
                                  channel_id INTEGER NOT NULL REFERENCES channel(id) ON DELETE CASCADE,
                                  tag_id INTEGER NOT NULL REFERENCES tag(id) ON DELETE CASCADE,
                                  PRIMARY KEY (channel_id, tag_id)
                              );

                              CREATE TABLE IF NOT EXISTS message (
                                  id INTEGER PRIMARY KEY AUTOINCREMENT,
                                  channel_id INTEGER NOT NULL REFERENCES channel(id) ON DELETE CASCADE,
                                  user_uuid TEXT NOT NULL REFERENCES user(user_uuid),
                                  content TEXT NOT NULL,
                                  creation_date TEXT NOT NULL DEFAULT (datetime('now', 'localtime')),
                                  channel_message_id INTEGER NOT NULL,
                                  UNIQUE(channel_id, channel_message_id)
                              );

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

        string adminTagId = Guid.CreateVersion7().ToString();
        string memberTagId = Guid.CreateVersion7().ToString();
        string generalChannelId = Guid.CreateVersion7().ToString();

        cmd.CommandText = "INSERT INTO channel (id, name) VALUES (@generalId, 'général');";

        cmd.Parameters.AddWithValue("@adminTagId", adminTagId);
        cmd.Parameters.AddWithValue("@memberTagId", memberTagId);
        cmd.Parameters.AddWithValue("@generalId", generalChannelId);

        cmd.ExecuteNonQuery();
        transaction.Commit();
    }
}
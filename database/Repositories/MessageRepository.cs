using Microsoft.Data.Sqlite;
using WeText.Database.Models;
using WeText.utils;

namespace WeText.Database.Repositories;

/// <summary>
/// Persistence repository for <see cref="Message"/> entities stored in per-channel <c>message_{channelId}</c> tables.
/// </summary>
public sealed class MessageRepository(SqliteConnectionFactory factory)
{
    private static readonly ContextLogger Log = Logger.For<MessageRepository>();

    private static string GetTableName(int channelId)
    {
        if (channelId <= 0)
            throw new ArgumentOutOfRangeException(nameof(channelId), "Channel ID must be positive.");

        return $"message_{channelId}";
    }

    /// <summary>
    /// Creates the dedicated <c>message_{channelId}</c> table for a channel.
    /// </summary>
    public static void CreateMessageTable(
        SqliteConnection conn,
        int channelId,
        SqliteTransaction? transaction = null)
    {
        string tableName = GetTableName(channelId);

        using var cmd = conn.CreateCommand();
        cmd.Transaction = transaction;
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
    }

    public Message Create(int channelId, string userUuid, string content)
    {
        string tableName = GetTableName(channelId);

        try
        {
            using var conn = factory.CreateOpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = $"""
                INSERT INTO {tableName} (channel_id, user_uuid, content)
                VALUES (@channelId, @userUuid, @content)
                RETURNING id, channel_id, content, user_uuid, creation_date;
                """;

            cmd.Parameters.AddWithValue("@channelId", channelId);
            cmd.Parameters.AddWithValue("@userUuid", userUuid);
            cmd.Parameters.AddWithValue("@content", content);

            using var reader = cmd.ExecuteReader();
            if (!reader.Read())
                throw new InvalidOperationException("Failed to insert message.");

            var message = MapToEntity(reader);
            Log.Info($"Message ID {message.Id} posted in channel {channelId} by '{userUuid}'.");
            return message;
        }
        catch (SqliteException ex)
        {
            Log.Error($"Failed to create message in channel {channelId} by '{userUuid}'.", ex);
            throw;
        }
    }

    public Message? GetById(int channelId, int id)
    {
        string tableName = GetTableName(channelId);

        try
        {
            using var conn = factory.CreateOpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = $"""
                SELECT id, channel_id, content, user_uuid, creation_date
                FROM {tableName}
                WHERE id = @id;
                """;
            cmd.Parameters.AddWithValue("@id", id);

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapToEntity(reader) : null;
        }
        catch (SqliteException ex)
        {
            Log.Error($"Failed to retrieve message ID {id} in channel {channelId}.", ex);
            throw;
        }
    }

    public List<Message> GetLastMessages(int channelId, int max = 50, int? start = null)
    {
        string tableName = GetTableName(channelId);

        try
        {
            using var conn = factory.CreateOpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = $"""
                SELECT id, channel_id, content, user_uuid, creation_date
                FROM {tableName}
                WHERE (@start IS NULL OR id < @start)
                ORDER BY id DESC
                LIMIT @max;
                """;

            cmd.Parameters.AddWithValue("@max", max);
            cmd.Parameters.AddWithValue("@start", (object?)start ?? DBNull.Value);

            var messages = new List<Message>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                messages.Add(MapToEntity(reader));
            }
            return messages;
        }
        catch (SqliteException ex)
        {
            Log.Error($"Failed to retrieve message history for channel {channelId}.", ex);
            throw;
        }
    }

    public bool Save(Message message)
    {
        string tableName = GetTableName(message.ChannelId);

        try
        {
            using var conn = factory.CreateOpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = $"UPDATE {tableName} SET content = @content WHERE id = @id;";
            cmd.Parameters.AddWithValue("@id", message.Id);
            cmd.Parameters.AddWithValue("@content", message.Content);

            bool updated = cmd.ExecuteNonQuery() > 0;
            if (updated)
                Log.Info($"Message ID {message.Id} in channel {message.ChannelId} updated.");
            else
                Log.Warning($"Message ID {message.Id} in channel {message.ChannelId} not found for update.");

            return updated;
        }
        catch (SqliteException ex)
        {
            Log.Error($"Failed to update message ID {message.Id} in channel {message.ChannelId}.", ex);
            throw;
        }
    }

    public bool DeleteById(int channelId, int messageId)
    {
        string tableName = GetTableName(channelId);

        try
        {
            using var conn = factory.CreateOpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = $"DELETE FROM {tableName} WHERE id = @id;";
            cmd.Parameters.AddWithValue("@id", messageId);

            bool deleted = cmd.ExecuteNonQuery() > 0;
            if (deleted)
                Log.Info($"Message ID {messageId} in channel {channelId} deleted.");
            else
                Log.Warning($"Message ID {messageId} in channel {channelId} not found for deletion.");

            return deleted;
        }
        catch (SqliteException ex)
        {
            Log.Error($"Failed to delete message ID {messageId} in channel {channelId}.", ex);
            throw;
        }
    }

    private static Message MapToEntity(SqliteDataReader reader) =>
        new(
            id: reader.GetInt32(0),
            channelId: reader.GetInt32(1),
            content: reader.GetString(2),
            userUuid: reader.GetString(3),
            creationDate: reader.GetDateTime(4)
        );
}
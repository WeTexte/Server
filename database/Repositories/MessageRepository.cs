using Microsoft.Data.Sqlite;
using WeText.Database.Models;
using WeText.utils;

namespace WeText.Database.Repositories;

/// <summary>
/// Persistence repository for <see cref="Message"/> entities.
/// </summary>
public sealed class MessageRepository(SqliteConnectionFactory factory)
{
    private static readonly ContextLogger Log = Logger.For<MessageRepository>();

    public Message Create(int channelId, string userUuid, string content)
    {
        try
        {
            using var conn = factory.CreateOpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                INSERT INTO message (channel_id, user_uuid, content, channel_message_id)
                VALUES (
                    @channelId,
                    @userUuid,
                    @content,
                    COALESCE((SELECT MAX(channel_message_id) FROM message WHERE channel_id = @channelId), 0) + 1
                )
                RETURNING id, channel_id, content, user_uuid, creation_date, channel_message_id;
                """;

            cmd.Parameters.AddWithValue("@channelId", channelId);
            cmd.Parameters.AddWithValue("@userUuid", userUuid);
            cmd.Parameters.AddWithValue("@content", content);

            using var reader = cmd.ExecuteReader();
            if (!reader.Read())
                throw new InvalidOperationException("Failed to insert message.");

            var message = MapToEntity(reader);
            Log.Info($"Message ID {message.Id} (#{message.ChannelMessageId}) posted in channel {channelId} by '{userUuid}'.");
            return message;
        }
        catch (SqliteException ex)
        {
            Log.Error($"Failed to create message in channel {channelId} by '{userUuid}'.", ex);
            throw;
        }
    }

    public Message? GetById(int id)
    {
        try
        {
            using var conn = factory.CreateOpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                SELECT id, channel_id, content, user_uuid, creation_date, channel_message_id
                FROM message
                WHERE id = @id;
                """;
            cmd.Parameters.AddWithValue("@id", id);

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapToEntity(reader) : null;
        }
        catch (SqliteException ex)
        {
            Log.Error($"Failed to retrieve message ID {id}.", ex);
            throw;
        }
    }

    public List<Message> GetLastMessages(int channelId, int max = 50, int? start = null)
    {
        try
        {
            using var conn = factory.CreateOpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                SELECT id, channel_id, content, user_uuid, creation_date, channel_message_id
                FROM message
                WHERE channel_id = @channelId
                  AND (@start IS NULL OR channel_message_id < @start)
                ORDER BY channel_message_id DESC
                LIMIT @max;
                """;

            cmd.Parameters.AddWithValue("@channelId", channelId);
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
        try
        {
            using var conn = factory.CreateOpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE message SET content = @content WHERE id = @id;";
            cmd.Parameters.AddWithValue("@id", message.Id);
            cmd.Parameters.AddWithValue("@content", message.Content);

            bool updated = cmd.ExecuteNonQuery() > 0;
            if (updated)
                Log.Info($"Message ID {message.Id} updated.");
            else
                Log.Warning($"Message ID {message.Id} not found for update.");

            return updated;
        }
        catch (SqliteException ex)
        {
            Log.Error($"Failed to update message ID {message.Id}.", ex);
            throw;
        }
    }

    public bool DeleteById(int messageId)
    {
        try
        {
            using var conn = factory.CreateOpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM message WHERE id = @id;";
            cmd.Parameters.AddWithValue("@id", messageId);

            bool deleted = cmd.ExecuteNonQuery() > 0;
            if (deleted)
                Log.Info($"Message ID {messageId} deleted.");
            else
                Log.Warning($"Message ID {messageId} not found for deletion.");

            return deleted;
        }
        catch (SqliteException ex)
        {
            Log.Error($"Failed to delete message ID {messageId}.", ex);
            throw;
        }
    }

    public bool DeleteByChannelMessageId(int channelId, int channelMessageId)
    {
        try
        {
            using var conn = factory.CreateOpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                DELETE FROM message
                WHERE channel_id = @channelId AND channel_message_id = @channelMessageId;
                """;
            cmd.Parameters.AddWithValue("@channelId", channelId);
            cmd.Parameters.AddWithValue("@channelMessageId", channelMessageId);

            bool deleted = cmd.ExecuteNonQuery() > 0;
            if (deleted)
                Log.Info($"Message #{channelMessageId} in channel {channelId} deleted.");
            else
                Log.Warning($"Message #{channelMessageId} in channel {channelId} not found for deletion.");

            return deleted;
        }
        catch (SqliteException ex)
        {
            Log.Error($"Failed to delete message #{channelMessageId} in channel {channelId}.", ex);
            throw;
        }
    }

    private static Message MapToEntity(SqliteDataReader reader) =>
        new(
            id: reader.GetInt32(0),
            channelId: reader.GetInt32(1),
            content: reader.GetString(2),
            userUuid: reader.GetString(3),
            creationDate: reader.GetDateTime(4),
            channelMessageId: reader.GetInt32(5)
        );
}
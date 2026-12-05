using Microsoft.Data.Sqlite;

namespace WeText.database.tables;

/// <summary>
/// Data transfer object representing a message.
/// </summary>
/// <param name="Id">The unique identifier of the message.</param>
/// <param name="ChannelId">The identifier of the channel.</param>
/// <param name="Content">The content of the message.</param>
/// <param name="UserUuid">The user ID.</param>
/// <param name="CreationDate">The created date of the message.</param>
/// <param name="ChannelMessageId">The sequential message number within the channel.</param>
public record MessageDto(
    int Id, 
    int ChannelId, 
    string Content, 
    string UserUuid, 
    DateTime CreationDate, 
    int ChannelMessageId
);

/// <summary>
/// GRUD for the Message table.
/// </summary>
public class MessageTable
{
    private readonly string _connectionString;
    
    public MessageTable(string dbPath)
    {
        _connectionString = $"Data Source={dbPath}";
    }
    
    /// <summary>
    /// CREATE a new message.
    /// </summary>
    /// <param name="channelId">The channel ID of the message.</param>
    /// <param name="userUuid">the user UUID of the message.</param>
    /// <param name="content">The content of the message.</param>
    /// <returns>A <see cref="MessageDto"/> object</returns>
    /// <exception cref="InvalidOperationException"></exception>
    public MessageDto Create(int channelId, string userUuid, string content)
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();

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
        {
            throw new InvalidOperationException("Insert failed");
        }

        return MapToDto(reader);
    }

    /// <summary>
    /// READ a message by his ID.
    /// </summary>
    /// <param name="id">the ID of a message.</param>
    /// <returns>A <see cref="MessageDto"/> object</returns>
    /// <exception cref="InvalidOperationException"></exception>
    public MessageDto GetById(int id)
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();

        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
                              SELECT channel_id, user_uuid, content, channel_message_id
                              FROM message
                              WHERE id = @id;
                          """;

        cmd.Parameters.AddWithValue("@id", id);

        using var reader = cmd.ExecuteReader();
        if (!reader.Read())
        {
            throw new InvalidOperationException("Message id not found");
        }

        return MapToDto(reader);
    }

    /// <summary>
    /// READ the last messages of a channel, optionally starting before a specific channel_message_id.
    /// </summary>
    /// <param name="channelId">The channel ID.</param>
    /// <param name="max">The maximum number of messages to retrieve.</param>
    /// <param name="start">Optional starting channel_message_id (returns messages strictly older than this ID).</param>
    /// <returns>A <see cref="List{T}"/> of <see cref="MessageDto"/> objects.</returns>
    public List<MessageDto> GetLastMessages(int channelId, int max, int? start = null)
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();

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

        var messages = new List<MessageDto>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            messages.Add(MapToDto(reader));
        }

        return messages;
    }

    /// <summary>
    /// UPDATE a message by his ID.
    /// </summary>
    /// <param name="messageId">The message ID.</param>
    /// <param name="content">The new content.</param>
    /// <returns>A <see cref="MessageDto"/> object</returns>
    /// <exception cref="InvalidOperationException"></exception>
    public MessageDto UpdateMessageById(int messageId, string content)
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();

        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
                              UPDATE message
                              SET content = @content
                              WHERE id = @id
                              RETURNING id, channel_id, content, user_uuid, creation_date, channel_message_id;
                          """;
        cmd.Parameters.AddWithValue("@id", messageId);
        cmd.Parameters.AddWithValue("@content", content);

        using var reader = cmd.ExecuteReader();
        if (!reader.Read())
        {
            throw new InvalidOperationException("[database] -> [Message]: Message id not found for update");
        }

        return MapToDto(reader);
    }

    /// <summary>
    /// DELETE a message by his ID. 
    /// </summary>
    /// <param name="messageId">The message ID.</param>
    /// <returns>A <see cref="bool"/> if the delete is a success.</returns>
    public bool DeleteMessageById(int messageId)
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();

        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
                              DELETE FROM message
                              WHERE id = @id;
                          """;
        cmd.Parameters.AddWithValue("@id", messageId);

        return cmd.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// DELETE a message by his channel ID.
    /// </summary>
    /// <param name="channelId">The channel ID.</param>
    /// <param name="channelMessageId">The message channel ID.</param>
    /// <returns>A <see cref="bool"/> if the delete is a success.</returns>
    public bool DeleteMessageByChanel(int channelId, int channelMessageId)
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();

        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
                              DELETE FROM message
                              WHERE channel_id = @channel_id AND channel_message_id = @channel_message_id;
                          """;
        cmd.Parameters.AddWithValue("@channel_id", channelId);
        cmd.Parameters.AddWithValue("@channel_message_id", channelMessageId);

        return cmd.ExecuteNonQuery() > 0;
    }
    
    private MessageDto MapToDto(SqliteDataReader reader)
    {
        return new MessageDto(
            Id: reader.GetInt32(0),
            ChannelId: reader.GetInt32(1),
            Content: reader.GetString(2),
            UserUuid: reader.GetString(3),
            CreationDate: reader.GetDateTime(4),
            ChannelMessageId: reader.GetInt32(5)
        );
    }
}
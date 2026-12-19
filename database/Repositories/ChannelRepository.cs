using Microsoft.Data.Sqlite;
using WeText.Database.Models;
using WeText.utils;

namespace WeText.Database.Repositories;

/// <summary>
/// Persistence repository for <see cref="Channel"/> entities and <c>channel_tag</c> associations.
/// </summary>
public sealed class ChannelRepository(SqliteConnectionFactory factory)
{
    private static readonly ContextLogger Log = Logger.For<ChannelRepository>();

    /// <summary>
    /// Create a new channel with is Message table.
    /// </summary>
    /// <summary>
    /// Creates a new channel along with its dedicated <c>message_{id}</c> table atomically.
    /// </summary>
    public Channel Create(string name)
    {
        try
        {
            using var conn = factory.CreateOpenConnection();
            using var transaction = conn.BeginTransaction();

            using var cmd = conn.CreateCommand();
            cmd.Transaction = transaction;
            cmd.CommandText = "INSERT INTO channel (name) VALUES (@name) RETURNING id, name;";
            cmd.Parameters.AddWithValue("@name", name.Trim());

            Channel channel;
            using (var reader = cmd.ExecuteReader())
            {
                if (!reader.Read())
                    throw new InvalidOperationException("Failed to insert channel.");

                channel = new Channel(reader.GetInt32(0), reader.GetString(1));
            }

            CreateMessageTable(conn, transaction, channel.Id);
            transaction.Commit();

            Log.Info($"Channel created: '{channel.Name}' (ID: {channel.Id}) with table 'message_{channel.Id}'.");
            return channel;
        }
        catch (SqliteException ex)
        {
            Log.Error($"Failed to create channel '{name}'.", ex);
            throw;
        }
    }

    private static void CreateMessageTable(SqliteConnection conn, SqliteTransaction transaction, int tableId) =>
        MessageRepository.CreateMessageTable(conn, tableId, transaction);

    public List<Channel> GetAll()
    {
        try
        {
            using var conn = factory.CreateOpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT id, name FROM channel ORDER BY id ASC;";

            var channels = new List<Channel>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                int id = reader.GetInt32(0);
                channels.Add(new Channel(id, reader.GetString(1), GetTagsForChannel(conn, id)));
            }
            return channels;
        }
        catch (SqliteException ex)
        {
            Log.Error("Failed to retrieve channels.", ex);
            throw;
        }
    }

    public Channel? GetById(int id)
    {
        try
        {
            using var conn = factory.CreateOpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT id, name FROM channel WHERE id = @id;";
            cmd.Parameters.AddWithValue("@id", id);

            using var reader = cmd.ExecuteReader();
            if (!reader.Read()) return null;

            return new Channel(id, reader.GetString(1), GetTagsForChannel(conn, id));
        }
        catch (SqliteException ex)
        {
            Log.Error($"Failed to retrieve channel ID {id}.", ex);
            throw;
        }
    }

    /// <summary>
    /// Returns all channels accessible to the given user based on their assigned tags.
    /// </summary>
    public List<Channel> GetAccessibleForUser(User user) =>
        GetAll().Where(user.CanAccessChannel).ToList();

    public bool Save(Channel channel)
    {
        try
        {
            using var conn = factory.CreateOpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE channel SET name = @name WHERE id = @id;";
            cmd.Parameters.AddWithValue("@id", channel.Id);
            cmd.Parameters.AddWithValue("@name", channel.Name);

            bool updated = cmd.ExecuteNonQuery() > 0;
            if (updated)
                Log.Info($"Channel ID {channel.Id} renamed to '{channel.Name}'.");
            else
                Log.Warning($"Channel ID {channel.Id} not found for update.");

            return updated;
        }
        catch (SqliteException ex)
        {
            Log.Error($"Failed to update channel ID {channel.Id}.", ex);
            throw;
        }
    }

    public bool Delete(int id)
    {
        try
        {
            using var conn = factory.CreateOpenConnection();
            using var transaction = conn.BeginTransaction();

            using var deleteCmd = conn.CreateCommand();
            deleteCmd.Transaction = transaction;
            deleteCmd.CommandText = "DELETE FROM channel WHERE id = @id;";
            deleteCmd.Parameters.AddWithValue("@id", id);

            bool deleted = deleteCmd.ExecuteNonQuery() > 0;
            if (deleted)
            {
                using var dropCmd = conn.CreateCommand();
                dropCmd.Transaction = transaction;
                dropCmd.CommandText = $"DROP TABLE IF EXISTS message_{id};";
                dropCmd.ExecuteNonQuery();

                Log.Info($"Channel ID {id} and table 'message_{id}' deleted.");
            }
            else
            {
                Log.Warning($"Channel ID {id} not found for deletion.");
            }

            transaction.Commit();
            return deleted;
        }
        catch (SqliteException ex)
        {
            Log.Error($"Failed to delete channel ID {id}.", ex);
            throw;
        }
    }

    // --- CHANNEL_TAG Operations ---

    public bool AddTag(int channelId, int tagId)
    {
        try
        {
            using var conn = factory.CreateOpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "INSERT OR IGNORE INTO channel_tag (channel_id, tag_id) VALUES (@channelId, @tagId);";
            cmd.Parameters.AddWithValue("@channelId", channelId);
            cmd.Parameters.AddWithValue("@tagId", tagId);

            bool added = cmd.ExecuteNonQuery() > 0;
            if (added)
                Log.Info($"Assigned tag ID {tagId} to channel ID {channelId}.");

            return added;
        }
        catch (SqliteException ex)
        {
            Log.Error($"Failed to assign tag ID {tagId} to channel ID {channelId}.", ex);
            throw;
        }
    }

    public bool ReplaceTag(int channelId, int oldTagId, int newTagId)
    {
        try
        {
            using var conn = factory.CreateOpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                UPDATE channel_tag
                SET tag_id = @newTagId
                WHERE channel_id = @channelId AND tag_id = @oldTagId;
                """;
            cmd.Parameters.AddWithValue("@channelId", channelId);
            cmd.Parameters.AddWithValue("@oldTagId", oldTagId);
            cmd.Parameters.AddWithValue("@newTagId", newTagId);

            bool replaced = cmd.ExecuteNonQuery() > 0;
            if (replaced)
                Log.Info($"Replaced tag ID {oldTagId} with {newTagId} on channel ID {channelId}.");
            else
                Log.Warning($"Association (channel ID {channelId}, tag ID {oldTagId}) not found for update.");

            return replaced;
        }
        catch (SqliteException ex)
        {
            Log.Error($"Failed to replace tag ID {oldTagId} with {newTagId} on channel ID {channelId}.", ex);
            throw;
        }
    }

    public bool RemoveTag(int channelId, int tagId)
    {
        try
        {
            using var conn = factory.CreateOpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM channel_tag WHERE channel_id = @channelId AND tag_id = @tagId;";
            cmd.Parameters.AddWithValue("@channelId", channelId);
            cmd.Parameters.AddWithValue("@tagId", tagId);

            bool removed = cmd.ExecuteNonQuery() > 0;
            if (removed)
                Log.Info($"Removed tag ID {tagId} from channel ID {channelId}.");
            else
                Log.Warning($"Association (channel ID {channelId}, tag ID {tagId}) not found for removal.");

            return removed;
        }
        catch (SqliteException ex)
        {
            Log.Error($"Failed to remove tag ID {tagId} from channel ID {channelId}.", ex);
            throw;
        }
    }

    public List<Tag> GetTagsForChannel(int channelId)
    {
        try
        {
            using var conn = factory.CreateOpenConnection();
            return GetTagsForChannel(conn, channelId);
        }
        catch (SqliteException ex)
        {
            Log.Error($"Failed to retrieve tags for channel ID {channelId}.", ex);
            throw;
        }
    }

    public List<Channel> GetChannelsByTag(int tagId)
    {
        try
        {
            using var conn = factory.CreateOpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                SELECT c.id, c.name
                FROM channel_tag ct
                INNER JOIN channel c ON c.id = ct.channel_id
                WHERE ct.tag_id = @tagId;
                """;
            cmd.Parameters.AddWithValue("@tagId", tagId);

            var channels = new List<Channel>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                int id = reader.GetInt32(0);
                channels.Add(new Channel(id, reader.GetString(1), GetTagsForChannel(conn, id)));
            }
            return channels;
        }
        catch (SqliteException ex)
        {
            Log.Error($"Failed to retrieve channels for tag ID {tagId}.", ex);
            throw;
        }
    }

    private static List<Tag> GetTagsForChannel(SqliteConnection conn, int channelId)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT t.id, t.name, t.canEditMessage, t.canEditChannel, t.canEditServer
            FROM channel_tag ct
            INNER JOIN tag t ON t.id = ct.tag_id
            WHERE ct.channel_id = @channelId;
            """;
        cmd.Parameters.AddWithValue("@channelId", channelId);

        var tags = new List<Tag>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            tags.Add(TagRepository.MapToEntity(reader));
        }
        return tags;
    }
}
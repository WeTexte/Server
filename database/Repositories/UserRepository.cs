using Microsoft.Data.Sqlite;
using WeText.Database.Models;
using WeText.utils;

namespace WeText.Database.Repositories;

/// <summary>
/// Persistence repository for <see cref="User"/> entities and <c>user_tag</c> associations.
/// </summary>
public sealed class UserRepository(SqliteConnectionFactory factory)
{
    private static readonly ContextLogger Log = Logger.For<UserRepository>();

    /// <summary>
    /// Inserts a new user on first connection or updates their local profile from JWT claims.
    /// </summary>
    public User UpsertFromJwt(string uuid, string userName, string? pseudo, string? profilePicturePath)
    {
        try
        {
            using var conn = factory.CreateOpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                INSERT INTO user (user_uuid, userName, pseudo, profilePicturePath, is_banned)
                VALUES (@userUuid, @userName, @pseudo, @profilePicturePath, 0)
                ON CONFLICT(user_uuid) DO UPDATE SET
                    userName = excluded.userName,
                    pseudo = excluded.pseudo,
                    profilePicturePath = excluded.profilePicturePath
                RETURNING user_uuid, userName, pseudo, profilePicturePath, is_banned;
                """;

            cmd.Parameters.AddWithValue("@userUuid", uuid);
            cmd.Parameters.AddWithValue("@userName", userName);
            cmd.Parameters.AddWithValue("@pseudo", (object?)pseudo ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@profilePicturePath", (object?)profilePicturePath ?? DBNull.Value);

            using var reader = cmd.ExecuteReader();
            if (!reader.Read())
                throw new InvalidOperationException("Failed to upsert user.");

            var user = MapToEntity(reader, GetTagsForUser(conn, uuid));
            Log.Info($"User synchronized: '{user.UserName}' ({user.Uuid}).");
            return user;
        }
        catch (SqliteException ex)
        {
            Log.Error($"Failed to upsert user '{userName}' ({uuid}).", ex);
            throw;
        }
    }

    public List<User> GetAll()
    {
        try
        {
            using var conn = factory.CreateOpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT user_uuid, userName, pseudo, profilePicturePath, is_banned FROM user;";

            var users = new List<User>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                string uuid = reader.GetString(0);
                users.Add(MapToEntity(reader, GetTagsForUser(conn, uuid)));
            }
            return users;
        }
        catch (SqliteException ex)
        {
            Log.Error("Failed to retrieve users.", ex);
            throw;
        }
    }

    public User? GetByUuid(string uuid)
    {
        try
        {
            using var conn = factory.CreateOpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                SELECT user_uuid, userName, pseudo, profilePicturePath, is_banned
                FROM user
                WHERE user_uuid = @userUuid;
                """;
            cmd.Parameters.AddWithValue("@userUuid", uuid);

            using var reader = cmd.ExecuteReader();
            if (!reader.Read()) return null;

            return MapToEntity(reader, GetTagsForUser(conn, uuid));
        }
        catch (SqliteException ex)
        {
            Log.Error($"Failed to retrieve user '{uuid}'.", ex);
            throw;
        }
    }

    public User? GetByUserName(string userName)
    {
        try
        {
            using var conn = factory.CreateOpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                SELECT user_uuid, userName, pseudo, profilePicturePath, is_banned
                FROM user
                WHERE userName = @userName;
                """;
            cmd.Parameters.AddWithValue("@userName", userName);

            using var reader = cmd.ExecuteReader();
            if (!reader.Read()) return null;

            string uuid = reader.GetString(0);
            return MapToEntity(reader, GetTagsForUser(conn, uuid));
        }
        catch (SqliteException ex)
        {
            Log.Error($"Failed to retrieve user by userName '{userName}'.", ex);
            throw;
        }
    }

    public bool Save(User user)
    {
        try
        {
            using var conn = factory.CreateOpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                UPDATE user
                SET userName = @userName,
                    pseudo = @pseudo,
                    profilePicturePath = @profilePicturePath,
                    is_banned = @isBanned
                WHERE user_uuid = @userUuid;
                """;
            cmd.Parameters.AddWithValue("@userUuid", user.Uuid);
            cmd.Parameters.AddWithValue("@userName", user.UserName);
            cmd.Parameters.AddWithValue("@pseudo", (object?)user.Pseudo ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@profilePicturePath", (object?)user.ProfilePicturePath ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@isBanned", user.IsBanned ? 1 : 0);

            bool updated = cmd.ExecuteNonQuery() > 0;
            if (updated)
                Log.Info($"User '{user.UserName}' ({user.Uuid}) saved (IsBanned={user.IsBanned}).");
            else
                Log.Warning($"User '{user.Uuid}' not found for update.");

            return updated;
        }
        catch (SqliteException ex)
        {
            Log.Error($"Failed to save user '{user.Uuid}'.", ex);
            throw;
        }
    }

    public bool Delete(string userUuid)
    {
        try
        {
            using var conn = factory.CreateOpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM user WHERE user_uuid = @userUuid;";
            cmd.Parameters.AddWithValue("@userUuid", userUuid);

            bool deleted = cmd.ExecuteNonQuery() > 0;
            if (deleted)
                Log.Info($"User '{userUuid}' deleted.");
            else
                Log.Warning($"User '{userUuid}' not found for deletion.");

            return deleted;
        }
        catch (SqliteException ex)
        {
            Log.Error($"Failed to delete user '{userUuid}'.", ex);
            throw;
        }
    }

    // --- USER_TAG Operations ---

    public bool AddTag(string userUuid, int tagId)
    {
        try
        {
            using var conn = factory.CreateOpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "INSERT OR IGNORE INTO user_tag (user_uuid, tag_id) VALUES (@userUuid, @tagId);";
            cmd.Parameters.AddWithValue("@userUuid", userUuid);
            cmd.Parameters.AddWithValue("@tagId", tagId);

            bool added = cmd.ExecuteNonQuery() > 0;
            if (added)
                Log.Info($"Assigned tag ID {tagId} to user '{userUuid}'.");

            return added;
        }
        catch (SqliteException ex)
        {
            Log.Error($"Failed to assign tag ID {tagId} to user '{userUuid}'.", ex);
            throw;
        }
    }

    public bool ReplaceTag(string userUuid, int oldTagId, int newTagId)
    {
        try
        {
            using var conn = factory.CreateOpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                UPDATE user_tag
                SET tag_id = @newTagId
                WHERE user_uuid = @userUuid AND tag_id = @oldTagId;
                """;
            cmd.Parameters.AddWithValue("@userUuid", userUuid);
            cmd.Parameters.AddWithValue("@oldTagId", oldTagId);
            cmd.Parameters.AddWithValue("@newTagId", newTagId);

            bool replaced = cmd.ExecuteNonQuery() > 0;
            if (replaced)
                Log.Info($"Replaced tag ID {oldTagId} with {newTagId} for user '{userUuid}'.");
            else
                Log.Warning($"Association (user '{userUuid}', tag ID {oldTagId}) not found for update.");

            return replaced;
        }
        catch (SqliteException ex)
        {
            Log.Error($"Failed to replace tag ID {oldTagId} with {newTagId} for user '{userUuid}'.", ex);
            throw;
        }
    }

    public bool RemoveTag(string userUuid, int tagId)
    {
        try
        {
            using var conn = factory.CreateOpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM user_tag WHERE user_uuid = @userUuid AND tag_id = @tagId;";
            cmd.Parameters.AddWithValue("@userUuid", userUuid);
            cmd.Parameters.AddWithValue("@tagId", tagId);

            bool removed = cmd.ExecuteNonQuery() > 0;
            if (removed)
                Log.Info($"Removed tag ID {tagId} from user '{userUuid}'.");
            else
                Log.Warning($"Association (user '{userUuid}', tag ID {tagId}) not found for removal.");

            return removed;
        }
        catch (SqliteException ex)
        {
            Log.Error($"Failed to remove tag ID {tagId} from user '{userUuid}'.", ex);
            throw;
        }
    }

    public List<Tag> GetTagsForUser(string userUuid)
    {
        try
        {
            using var conn = factory.CreateOpenConnection();
            return GetTagsForUser(conn, userUuid);
        }
        catch (SqliteException ex)
        {
            Log.Error($"Failed to retrieve tags for user '{userUuid}'.", ex);
            throw;
        }
    }

    public List<User> GetUsersByTag(int tagId)
    {
        try
        {
            using var conn = factory.CreateOpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                SELECT u.user_uuid, u.userName, u.pseudo, u.profilePicturePath, u.is_banned
                FROM user_tag ut
                INNER JOIN user u ON u.user_uuid = ut.user_uuid
                WHERE ut.tag_id = @tagId;
                """;
            cmd.Parameters.AddWithValue("@tagId", tagId);

            var users = new List<User>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                string uuid = reader.GetString(0);
                users.Add(MapToEntity(reader, GetTagsForUser(conn, uuid)));
            }
            return users;
        }
        catch (SqliteException ex)
        {
            Log.Error($"Failed to retrieve users for tag ID {tagId}.", ex);
            throw;
        }
    }

    private static List<Tag> GetTagsForUser(SqliteConnection conn, string userUuid)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT t.id, t.name, t.canEditMessage, t.canEditChannel, t.canEditServer
            FROM user_tag ut
            INNER JOIN tag t ON t.id = ut.tag_id
            WHERE ut.user_uuid = @userUuid;
            """;
        cmd.Parameters.AddWithValue("@userUuid", userUuid);

        var tags = new List<Tag>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            tags.Add(TagRepository.MapToEntity(reader));
        }
        return tags;
    }

    private static User MapToEntity(SqliteDataReader reader, List<Tag> tags) =>
        new(
            uuid: reader.GetString(0),
            userName: reader.GetString(1),
            pseudo: reader.IsDBNull(2) ? null : reader.GetString(2),
            profilePicturePath: reader.IsDBNull(3) ? null : reader.GetString(3),
            isBanned: reader.GetInt32(4) != 0,
            tags: tags
        );
}
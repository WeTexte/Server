using Microsoft.Data.Sqlite;

namespace WeText.database.tables;

/// <summary>
/// Data transfer object representing a tag.
/// </summary>
/// <param name="Id"><see cref="int"/></param>
/// <param name="Content"><see cref="string"/></param>
/// <param name="CreationDate"><see cref="DateTime"/></param>
/// <param name="UserUuid"><see cref="string"/></param>
/// <param name="ChannelId"><see cref="int"/></param>
/// <param name="ChannelMessageId"><see cref="int"/></param>
public record UserDto(
    int Id,
    string Content,
    DateTime CreationDate,
    string UserUuid,
    int ChannelId,
    int ChannelMessageId
);

public class UserTable
{
    private readonly string _connectionString;
    
    public UserTable(string dbPath)
    {
        _connectionString = $"Data Source={dbPath}";
    }

    public UserDto GetAll()
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();

        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
                              SELECT user_uuid, userName, pseudo, profilePicturePath, is_banned
                              FROM user;
                          """;
        
        using var reader = cmd.ExecuteReader();

        return MapToDto(reader);
    }

    public UserDto GetByUuid(string uuid)
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();

        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
                              SELECT user_uuid, userName, pseudo, profilePicturePath, is_banned
                              FROM user
                              WHERE user_uuid = @userUuid;
                          """;
        cmd.Parameters.AddWithValue("@userUuid", uuid);
        
        using var reader = cmd.ExecuteReader();

        return MapToDto(reader);
    }

    public UserDto GetByUserName(string userName)
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();

        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
                              SELECT user_uuid, userName, pseudo, profilePicturePath, is_banned
                              FROM user
                              WHERE userName = @userName;
                          """;
        cmd.Parameters.AddWithValue("@userName", userName);
        
        using var reader = cmd.ExecuteReader();

        return MapToDto(reader);
    }

    public bool UpdateUser(string userUuid, string userName, string pseudo, string profilePicturePath)
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();

        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
                          UPDATE user
                          SET
                              userName = @userName,
                              pseudo = @pseudo,
                              profilePicturePath = @profilePicturePath
                          WHERE user_uuid = @userUuid;
                          """;
        cmd.Parameters.AddWithValue("@user_uuid", userUuid);
        cmd.Parameters.AddWithValue("@userName", userName);
        cmd.Parameters.AddWithValue("@pseudo", pseudo);
        cmd.Parameters.AddWithValue("@profilePicturePath", profilePicturePath);
        
        using var reader = cmd.ExecuteReader();

        return cmd.ExecuteNonQuery() > 0;
    }

    public bool UpdateBanUser(string userUuid, bool bannded)
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();

        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
                          UPDATE user
                          SET is_banned = @isBanned
                          WHERE user_uuid = @userUuid;
                          """;
        cmd.Parameters.AddWithValue("@user_uuid", userUuid);
        cmd.Parameters.AddWithValue("@profilePicturePath", bannded ? 1 : 0);
        
        using var reader = cmd.ExecuteReader();

        return cmd.ExecuteNonQuery() > 0;
    }

    public bool Deleteuser(string userUuid)
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();

        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
                          DELETE FROM user
                          WHERE user_uuid = @userUuid;
                          """;
        cmd.Parameters.AddWithValue("@user_uuid", userUuid);
        
        using var reader = cmd.ExecuteReader();

        return cmd.ExecuteNonQuery() > 0;
    }

    private UserDto MapToDto(SqliteDataReader reader)
    {
        return new UserDto(
            Id: reader.GetInt32(0),
            Content: reader.GetString(1),
            CreationDate: reader.GetDateTime(2),
            UserUuid: reader.GetString(3),
            ChannelId: reader.GetInt32(4),
            ChannelMessageId: reader.GetInt32(5)
        );
    }
}
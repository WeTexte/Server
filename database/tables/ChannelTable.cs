using Microsoft.Data.Sqlite;

namespace WeText.database.tables;

/// <summary>
/// Data transfer object representing a channel.
/// </summary>
/// <param name="Id">The unique identifier of the channel.</param>
/// <param name="Name">The display name of the channel.</param>
public record ChannelDto(int Id, string Name);

/// <summary>
/// GRUD for the Channel table
/// </summary>
public class ChannelTable
{
    private readonly string _connectionString;
    
    public ChannelTable(string dbPath)
    {
        _connectionString = $"Data Source={dbPath}";
    }
    
    /// <summary>
    /// CREATE a new channel
    /// </summary>
    /// <param name="name">The name of the new channel</param>
    /// <returns>
    /// An object <see cref="ChannelDto"/> with the ID and the Channel name of the new channel. 
    /// </returns>
    public ChannelDto Create(string name)
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();

        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
                              INSERT INTO channel (name) 
                              VALUES (@name) 
                              RETURNING id, name;
                          """;
        cmd.Parameters.AddWithValue("@name", name);

        using var reader = cmd.ExecuteReader();
        reader.Read();
        return new ChannelDto(reader.GetInt32(0), reader.GetString(1));
    }
    
    /// <summary>
    /// READ all the channel 
    /// </summary>
    /// <returns>
    /// A <see cref="List{T}"/> of <see cref="ChannelDto"/> object.
    /// </returns>
    public List<ChannelDto> GetAll()
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();

        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT id, name FROM channel ORDER BY id ASC;";

        var channels = new List<ChannelDto>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            channels.Add(new ChannelDto(reader.GetInt32(0), reader.GetString(1)));
        }
        return channels;
    }
    
    /// <summary>
    /// READ one channel by the ID.
    /// </summary>
    /// <param name="id">The ID of the requested channel</param>
    /// <returns>
    /// An object <see cref="ChannelDto"/> with the ID and the Channel name of the new channel.
    /// Or <see langword="null"/> if no channel exist with the requested ID.
    /// </returns>
    public ChannelDto? GetById(int id)
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();

        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT id, name FROM channel WHERE id = @id;";
        cmd.Parameters.AddWithValue("@id", id);

        using var reader = cmd.ExecuteReader();
        return reader.Read() 
            ? new ChannelDto(reader.GetInt32(0), reader.GetString(1)) 
            : null;
    }
    
    /// <summary>
    /// UPDATE a channel name
    /// </summary>
    /// <param name="id">the ID of the channel.</param>
    /// <param name="newName">The new name of the requested channel.</param>
    /// <returns>
    /// A <see cref="bool"/> if the update is a success.
    /// </returns>
    public bool UpdateName(int id, string newName)
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();

        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE channel SET name = @name WHERE id = @id;";
        cmd.Parameters.AddWithValue("@id", id);
        cmd.Parameters.AddWithValue("@name", newName);

        return cmd.ExecuteNonQuery() > 0;
    }
    
    /// <summary>
    /// DELETE a channel.
    /// </summary>
    /// <param name="id">The ID of the channel.</param>
    /// <returns>
    /// A <see cref="bool"/> if the delete is a success.
    /// </returns>
    public bool Delete(int id)
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();

        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM channel WHERE id = @id;";
        cmd.Parameters.AddWithValue("@id", id);

        return cmd.ExecuteNonQuery() > 0;
    }
}
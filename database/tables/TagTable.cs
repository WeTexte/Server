using Microsoft.Data.Sqlite;

namespace WeText.database.tables;

/// <summary>
/// Data transfer object representing a tag.
/// </summary>
/// <param name="Id">The ID of the tag.</param>
/// <param name="Name">The Name of the tag.</param>
public record TagDto(
    int Id, 
    string Name
);

/// <summary>
/// GRUD for the tag table.
/// </summary>
public class TagTable
{
    private readonly string _connectionString;
    
    public TagTable(string dbPath)
    {
        _connectionString = $"Data Source={dbPath}";
    }

    /// <summary>
    /// CREATE a new tag.
    /// </summary>
    /// <param name="name">The name of the new tag.</param>
    /// <returns>A <see cref="TagDto"/> object</returns>
    /// <exception cref="InvalidOperationException"></exception>
    public TagDto Create(string name)
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();

        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
                              INSERT INTO tag (name)
                              VALUES (@name)
                              RETURNING id, name;
                          """;

        cmd.Parameters.AddWithValue("@name", name);

        using var reader = cmd.ExecuteReader();
        if (!reader.Read())
        {
            throw new InvalidOperationException("Insert failed");
        }

        return MapToDto(reader);
    }

    /// <summary>
    /// READ all the tag.
    /// </summary>
    /// <returns>A <see cref="TagDto"/> object</returns>
    public TagDto GetAll()
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();

        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
                              SELECT * 
                              FROM tag;
                          """;
        
        using var reader = cmd.ExecuteReader();

        return MapToDto(reader);
    }

    /// <summary>
    /// READ a tag by his ID.
    /// </summary>
    /// <param name="id">The ID of the tag.</param>
    /// <returns>A <see cref="TagDto"/> object</returns>
    public TagDto GetById(int id)
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();

        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
                              SELECT * 
                              FROM tag
                              WHERE id = @id;
                          """;
        cmd.Parameters.AddWithValue("@id", id);

        using var reader = cmd.ExecuteReader();

        return MapToDto(reader);
    }

    /// <summary>
    /// UPDATE a tag by his ID.
    /// </summary>
    /// <param name="id">The ID of the tag.</param>
    /// <param name="name">The new Name of the tag.</param>
    /// <returns>A <see cref="TagDto"/> object</returns>
    public TagDto UpdateById(int id, string name)
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();

        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
                              UPDATE tag
                              SET name = @name
                              WHERE id = @id
                              RETURNING id, name;
                          """;
        cmd.Parameters.AddWithValue("@name", name);
        cmd.Parameters.AddWithValue("@id", id);

        using var reader = cmd.ExecuteReader();

        return MapToDto(reader);
    }

    /// <summary>
    /// DELETE a tag by his ID.
    /// </summary>
    /// <param name="id">The ID of the tag.</param>
    /// <returns>A <see cref="TagDto"/> object</returns>
    public TagDto DeleteById(int id)
    {
        using var conn = new SqliteConnection(_connectionString);
        conn.Open();

        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
                              DELETE FROM tag
                              WHERE id = @id;
                          """;
        cmd.Parameters.AddWithValue("@id", id);

        using var reader = cmd.ExecuteReader();

        return MapToDto(reader);
    }
    
    private TagDto MapToDto(SqliteDataReader reader)
    {
        return new TagDto(
            Id: reader.GetInt32(0),
            Name: reader.GetString(1)
        );
    }
}
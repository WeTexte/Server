using Microsoft.Data.Sqlite;
using WeText.Database.Models;
using WeText.utils;

namespace WeText.Database.Repositories;

/// <summary>
/// Persistence repository for <see cref="Tag"/> entities.
/// </summary>
public sealed class TagRepository(SqliteConnectionFactory factory)
{
    private static readonly ContextLogger Log = Logger.For<TagRepository>();

    public Tag Create(string name)
    {
        try
        {
            using var conn = factory.CreateOpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "INSERT INTO tag (name) VALUES (@name) RETURNING id, name;";
            cmd.Parameters.AddWithValue("@name", name.Trim());

            using var reader = cmd.ExecuteReader();
            if (!reader.Read())
                throw new InvalidOperationException("Failed to insert tag.");

            var tag = MapToEntity(reader);
            Log.Info($"Tag created: '{tag.Name}' (ID: {tag.Id}).");
            return tag;
        }
        catch (SqliteException ex)
        {
            Log.Error($"Failed to create tag '{name}'.", ex);
            throw;
        }
    }

    public List<Tag> GetAll()
    {
        try
        {
            using var conn = factory.CreateOpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT id, name FROM tag ORDER BY id ASC;";

            var tags = new List<Tag>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                tags.Add(MapToEntity(reader));
            }
            return tags;
        }
        catch (SqliteException ex)
        {
            Log.Error("Failed to retrieve tags.", ex);
            throw;
        }
    }

    public Tag? GetById(int id)
    {
        try
        {
            using var conn = factory.CreateOpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT id, name FROM tag WHERE id = @id;";
            cmd.Parameters.AddWithValue("@id", id);

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapToEntity(reader) : null;
        }
        catch (SqliteException ex)
        {
            Log.Error($"Failed to retrieve tag ID {id}.", ex);
            throw;
        }
    }

    public bool Save(Tag tag)
    {
        try
        {
            using var conn = factory.CreateOpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE tag SET name = @name WHERE id = @id;";
            cmd.Parameters.AddWithValue("@id", tag.Id);
            cmd.Parameters.AddWithValue("@name", tag.Name);

            bool updated = cmd.ExecuteNonQuery() > 0;
            if (updated)
                Log.Info($"Tag ID {tag.Id} renamed to '{tag.Name}'.");
            else
                Log.Warning($"Tag ID {tag.Id} not found for update.");

            return updated;
        }
        catch (SqliteException ex)
        {
            Log.Error($"Failed to update tag ID {tag.Id}.", ex);
            throw;
        }
    }

    public bool Delete(int id)
    {
        try
        {
            using var conn = factory.CreateOpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM tag WHERE id = @id;";
            cmd.Parameters.AddWithValue("@id", id);

            bool deleted = cmd.ExecuteNonQuery() > 0;
            if (deleted)
                Log.Info($"Tag ID {id} deleted.");
            else
                Log.Warning($"Tag ID {id} not found for deletion.");

            return deleted;
        }
        catch (SqliteException ex)
        {
            Log.Error($"Failed to delete tag ID {id}.", ex);
            throw;
        }
    }

    internal static Tag MapToEntity(SqliteDataReader reader) =>
        new(reader.GetInt32(0), reader.GetString(1));
}
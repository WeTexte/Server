using Microsoft.Data.Sqlite;

namespace WeText.Database;

/// <summary>
/// Creates open SQLite connections with foreign key constraints enforced.
/// </summary>
public sealed class SqliteConnectionFactory(string dbPath)
{
    private readonly string _connectionString = new SqliteConnectionStringBuilder
    {
        DataSource = dbPath,
        ForeignKeys = true
    }.ToString();

    /// <summary>
    /// Opens and returns a new <see cref="SqliteConnection"/>.
    /// </summary>
    public SqliteConnection CreateOpenConnection()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        return connection;
    }
}
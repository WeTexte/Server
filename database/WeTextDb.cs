using WeText.Database.Repositories;

namespace WeText.Database;

/// <summary>
/// Unified entry point exposing all WeText database repositories.
/// </summary>
public sealed class WeTextDb
{
    public UserRepository Users { get; }
    public ChannelRepository Channels { get; }
    public MessageRepository Messages { get; }
    public TagRepository Tags { get; }

    public WeTextDb(string dbPath)
    {
        var factory = new SqliteConnectionFactory(dbPath);
        Users = new UserRepository(factory);
        Channels = new ChannelRepository(factory);
        Messages = new MessageRepository(factory);
        Tags = new TagRepository(factory);
    }
}
namespace WeText.Database.Models;

/// <summary>
/// Represents a local member registered on the messaging node.
/// </summary>
public sealed class User
{
    private readonly List<Tag> _tags;

    public string Uuid { get; }
    public string UserName { get; private set; }
    public string? Pseudo { get; private set; }
    public string? ProfilePicturePath { get; private set; }
    public bool IsBanned { get; private set; }
    public IReadOnlyList<Tag> Tags => _tags.AsReadOnly();

    public User(
        string uuid,
        string userName,
        string? pseudo,
        string? profilePicturePath,
        bool isBanned = false,
        IEnumerable<Tag>? tags = null)
    {
        Uuid = uuid;
        UserName = userName;
        Pseudo = pseudo;
        ProfilePicturePath = profilePicturePath;
        IsBanned = isBanned;
        _tags = tags?.ToList() ?? [];
    }

    /// <summary>
    /// Returns the user's nickname if set, otherwise falls back to their account username.
    /// </summary>
    public string DisplayName => string.IsNullOrWhiteSpace(Pseudo) ? UserName : Pseudo;

    /// <summary>
    /// Checks whether the user holds a specific tag.
    /// </summary>
    public bool HasTag(int tagId) => _tags.Any(t => t.Id == tagId);

    /// <summary>
    /// Evaluates whether the user is allowed to view and post in the given channel.
    /// </summary>
    public bool CanAccessChannel(Channel channel)
    {
        if (IsBanned) return false;
        if (!channel.IsRestricted) return true;
        return channel.Tags.Any(required => HasTag(required.Id));
    }

    /// <summary>
    /// Synchronizes local profile attributes from JWT claims.
    /// </summary>
    public void UpdateProfile(string userName, string? pseudo, string? profilePicturePath)
    {
        UserName = userName;
        Pseudo = pseudo;
        ProfilePicturePath = profilePicturePath;
    }

    /// <summary>
    /// Marks the user as banned on this node.
    /// </summary>
    public void Ban() => IsBanned = true;

    /// <summary>
    /// Lifts an active ban on this node.
    /// </summary>
    public void Unban() => IsBanned = false;
}
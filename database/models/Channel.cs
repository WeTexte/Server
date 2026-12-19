namespace WeText.Database.Models;

/// <summary>
/// Represents a text channel on the messaging node.
/// </summary>
public sealed class Channel
{
    private readonly List<Tag> _tags;

    public int Id { get; }
    public string Name { get; private set; }
    public IReadOnlyList<Tag> Tags => _tags.AsReadOnly();
    public bool IsRestricted => _tags.Count > 0;

    public Channel(int id, string name, IEnumerable<Tag>? tags = null)
    {
        Id = id;
        Name = ValidateName(name);
        _tags = tags?.ToList() ?? [];
    }

    /// <summary>
    /// Renames the channel.
    /// </summary>
    public void Rename(string newName) => Name = ValidateName(newName);

    private static string ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Channel name cannot be empty.", nameof(name));

        return name.Trim();
    }
}
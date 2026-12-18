namespace WeText.Database.Models;

/// <summary>
/// Represents an access-control tag assignable to users and channels.
/// </summary>
public sealed class Tag
{
    public int Id { get; }
    public string Name { get; private set; }
    public bool CanEditMessage { get; private set; }
    public bool CanEditChannel { get; private set; }
    public bool CanEditServer { get; private set; }

    public Tag(
        int id,
        string name,
        bool canEditMessage = false,
        bool canEditChannel = false,
        bool canEditServer = false)
    {
        Id = id;
        Name = ValidateName(name);
        CanEditMessage = canEditMessage;
        CanEditChannel = canEditChannel;
        CanEditServer = canEditServer;
    }

    /// <summary>
    /// Updates the display name of the tag.
    /// </summary>
    public void Rename(string newName) => Name = ValidateName(newName);

    private static string ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Tag name cannot be empty.", nameof(name));

        return name.Trim();
    }
}
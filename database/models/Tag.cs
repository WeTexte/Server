namespace WeText.Database.Models;

/// <summary>
/// Represents an access-control tag assignable to users and channels.
/// </summary>
public sealed class Tag(int id, string name)
{
    public int Id { get; } = id;
    public string Name { get; private set; } = ValidateName(name);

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
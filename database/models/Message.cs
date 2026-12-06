namespace WeText.Database.Models;

/// <summary>
/// Represents a text message posted inside a channel.
/// </summary>
public sealed class Message
{
    public int Id { get; }
    public int ChannelId { get; }
    public string Content { get; private set; }
    public string UserUuid { get; }
    public DateTime CreationDate { get; }
    public int ChannelMessageId { get; }

    public Message(
        int id,
        int channelId,
        string content,
        string userUuid,
        DateTime creationDate,
        int channelMessageId)
    {
        Id = id;
        ChannelId = channelId;
        Content = ValidateContent(content);
        UserUuid = userUuid;
        CreationDate = creationDate;
        ChannelMessageId = channelMessageId;
    }

    /// <summary>
    /// Determines whether the specified user authored this message.
    /// </summary>
    public bool IsOwnedBy(string userUuid) => UserUuid == userUuid;

    /// <summary>
    /// Updates the message content after verifying ownership.
    /// </summary>
    public void EditContent(string newContent, string requesterUuid)
    {
        if (!IsOwnedBy(requesterUuid))
            throw new UnauthorizedAccessException("Users can only edit their own messages.");

        Content = ValidateContent(newContent);
    }

    private static string ValidateContent(string content)
    {
        if (string.IsNullOrWhiteSpace(content))
            throw new ArgumentException("Message content cannot be empty.", nameof(content));

        return content;
    }
}
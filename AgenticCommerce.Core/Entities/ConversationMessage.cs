namespace AgenticCommerce.Core.Entities;

public sealed class ConversationMessage : Entity<long>
{
    private ConversationMessage()
    {
    }

    internal ConversationMessage(Guid conversationId, int sequenceNumber, string role, string content)
    {
        if (conversationId == Guid.Empty)
        {
            throw new ArgumentException(
                "A conversation ID is required.", nameof(conversationId));
        }

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sequenceNumber);
        ArgumentException.ThrowIfNullOrWhiteSpace(content);

        if (role is not ("user" or "assistant"))
        {
            throw new ArgumentException(
                "A saved message must have the user or assistant role.", nameof(role));
        }

        ConversationId = conversationId;
        SequenceNumber = sequenceNumber;
        Role = role;
        Content = content;
    }

    public Guid ConversationId { get; private set; }
    public int SequenceNumber { get; private set; }
    public string Role { get; private set; } = string.Empty;
    public string Content { get; private set; } = string.Empty;
}

namespace AgenticCommerce.Core.Entities;

public sealed class ConversationMessage : Entity<long>
{
    private ConversationMessage()
    {
    }

    internal ConversationMessage(
        Guid conversationId, int sequenceNumber, string role, string content,
        string? toolCallsJson = null, string? toolName = null, string? thinking = null)
    {
        if (conversationId == Guid.Empty)
        {
            throw new ArgumentException(
                "A conversation ID is required.", nameof(conversationId));
        }

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sequenceNumber);
        ArgumentNullException.ThrowIfNull(content);
        if (string.IsNullOrWhiteSpace(content) && string.IsNullOrWhiteSpace(toolCallsJson))
        {
            throw new ArgumentException("A message must contain text or tool calls.", nameof(content));
        }

        if (role is not ("user" or "assistant" or "tool"))
        {
            throw new ArgumentException(
                "A saved message must have the user, assistant, or tool role.", nameof(role));
        }

        if (role == "tool")
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(toolName);
        }

        ConversationId = conversationId;
        SequenceNumber = sequenceNumber;
        Role = role;
        Content = content;
        ToolCallsJson = toolCallsJson;
        ToolName = toolName;
        Thinking = thinking;
    }

    public Guid ConversationId { get; private set; }
    public int SequenceNumber { get; private set; }
    public string Role { get; private set; } = string.Empty;
    public string Content { get; private set; } = string.Empty;
    public string? ToolCallsJson { get; private set; }
    public string? ToolName { get; private set; }
    public string? Thinking { get; private set; }
}

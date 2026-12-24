using AgenticCommerce.Core.Contracts;

namespace AgenticCommerce.Core.Entities;

public sealed class Conversation : Entity<Guid>, IAggregateRoot
{
    private readonly List<ConversationMessage> _messages = [];

    public Conversation()
    {
        Id = Guid.NewGuid();
        CreatedAtUtc = DateTime.UtcNow;
    }

    public DateTime CreatedAtUtc { get; private set; }
    public IReadOnlyCollection<ConversationMessage> Messages => _messages.AsReadOnly();

    public void AppendExchange(string prompt, string answer)
    {
        AppendExchange([
            new ConversationMessageContent("user", prompt),
            new ConversationMessageContent("assistant", answer)
        ]);
    }

    public void AppendExchange(IReadOnlyList<ConversationMessageContent> exchange)
    {
        ArgumentNullException.ThrowIfNull(exchange);
        if (exchange.Count < 2 || exchange[0].Role != "user" || exchange[^1].Role != "assistant")
        {
            throw new ArgumentException("An exchange must begin with a user and end with an assistant.", nameof(exchange));
        }

        var sequence = _messages.Max(message => (int?)message.SequenceNumber) ?? 0;
        var messages = new List<ConversationMessage>();
        foreach (var message in exchange)
        {
            sequence = checked(sequence + 1);
            messages.Add(new ConversationMessage(
                Id, sequence, message.Role, message.Content,
                message.ToolCallsJson, message.ToolName, message.Thinking));
        }

        _messages.AddRange(messages);
    }
}

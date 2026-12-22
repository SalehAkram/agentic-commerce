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
        var lastSequenceNumber = _messages.Max(message => (int?)message.SequenceNumber) ?? 0;
        var userSequenceNumber = checked(lastSequenceNumber + 1);
        var assistantSequenceNumber = checked(userSequenceNumber + 1);

        var userMessage = new ConversationMessage(
            Id, userSequenceNumber, "user", prompt);

        var assistantMessage = new ConversationMessage(
            Id, assistantSequenceNumber, "assistant", answer);

        _messages.Add(userMessage);
        _messages.Add(assistantMessage);
    }
}

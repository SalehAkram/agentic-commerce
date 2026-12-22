namespace AgenticCommerce.Core.Exceptions;

public sealed class ConversationNotFoundException(Guid conversationId)
    : Exception($"Conversation with ID {conversationId} was not found.");

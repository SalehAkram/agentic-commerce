using AgenticCommerce.Core.Contracts.AI;

namespace AgenticCommerce.Core.AI;

public sealed class ConversationHandlerResolver(IEnumerable<IConversationHandler> handlers)
{
    private readonly Dictionary<ChatIntent, IConversationHandler> _handlers =
        handlers.ToDictionary(handler => handler.Intent);

    public IConversationHandler Get(ChatIntent intent)
    {
        if (!_handlers.TryGetValue(intent, out var handler))
        {
            throw new InvalidOperationException($"No conversation handler is registered for intent '{intent}'.");
        }

        return handler;
    }
}

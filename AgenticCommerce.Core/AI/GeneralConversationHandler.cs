using AgenticCommerce.Core.Contracts.AI;
using AgenticCommerce.Core.Dtos;
using AgenticCommerce.Core.Exceptions;

namespace AgenticCommerce.Core.AI;

public sealed class GeneralConversationHandler(
    ILanguageModelClient languageModelClient) : IConversationHandler
{
    public ChatIntent Intent => ChatIntent.GeneralConversation;

    public async Task<(ModelReply Reply, BasketResult? Basket)> HandleAsync(
        List<ModelMessage> messages,
        ToolExecutionContext context,
        CancellationToken cancellationToken)
    {
        var conversationalMessages = new List<ModelMessage>
        {
            new("system",
                "You are the AgenticCommerce shopping assistant. Respond naturally to the latest message. You have no tools for this reply. Do not claim to have looked up current catalogue data or changed a basket.")
        };
        conversationalMessages.AddRange(messages.Where(message => message.Role != "system"));
        var conversationalReply = await languageModelClient.InferAsync(
            conversationalMessages, [], cancellationToken);
        if (conversationalReply.ToolCalls.Count > 0)
        {
            throw new ModelServiceException(false);
        }

        return (conversationalReply, null);
    }
}

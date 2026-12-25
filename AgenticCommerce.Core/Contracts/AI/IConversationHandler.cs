using AgenticCommerce.Core.Dtos;

namespace AgenticCommerce.Core.Contracts.AI;

public interface IConversationHandler
{
    ChatIntent Intent { get; }

    Task<(ModelReply Reply, BasketResult? Basket)> HandleAsync(
        List<ModelMessage> messages,
        ToolExecutionContext context,
        CancellationToken cancellationToken);
}

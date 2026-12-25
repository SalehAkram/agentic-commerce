using AgenticCommerce.Core.Dtos;

namespace AgenticCommerce.Core.Contracts.AI;

public interface IChatIntentClassifier
{
    Task<ChatIntent> ClassifyAsync(
        IReadOnlyList<ModelMessage> history,
        CancellationToken cancellationToken);
}

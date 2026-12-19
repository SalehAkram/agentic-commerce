using AgenticCommerce.Core.Dtos;

namespace AgenticCommerce.Core.Contracts.AI;

public interface ILanguageModelClient
{
    Task<ModelReply> InferAsync(
        IReadOnlyList<ModelMessage> messages,
        IReadOnlyList<ToolDefinition> tools,
        CancellationToken cancellationToken = default);
}

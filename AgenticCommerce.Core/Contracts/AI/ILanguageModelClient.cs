using AgenticCommerce.Core.Dtos;

namespace AgenticCommerce.Core.Contracts.AI;

public interface ILanguageModelClient
{
    Task<ModelReply> InferAsync(string prompt, CancellationToken cancellationToken = default);
}

using AgenticCommerce.Core.Contracts;
using AgenticCommerce.Core.Dtos;

namespace AgenticCommerce.Infra.AI;

public class OllamaLanguageModelClient : ILanguageModelClient
{
    private readonly HttpClient _httpClient;
    private readonly OllamaOptions _options;

    public OllamaLanguageModelClient(HttpClient httpClient, OllamaOptions options)
    {
        _httpClient = httpClient;
        _options = options;
    }

    public Task<ModelReply> InferAsync(string prompt, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}

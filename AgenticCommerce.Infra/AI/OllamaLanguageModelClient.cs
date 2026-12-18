using AgenticCommerce.Core.Exceptions;
using System.Text.Json;
using AgenticCommerce.Core.Contracts.AI;
using AgenticCommerce.Core.Dtos;
using System.Net.Http.Json;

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

    public async Task<ModelReply> InferAsync(string prompt, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(prompt);

        var request = new OllamaChatRequest
        {
            Model = _options.Model,
            Messages = [new OllamaMessage { Role = "user", Content = prompt }],
            Stream = false,
            Think = true
        };

        try
        {
            using var response = await _httpClient.PostAsJsonAsync("api/chat", request, cancellationToken);
            response.EnsureSuccessStatusCode();

            var result = await response.Content.ReadFromJsonAsync<OllamaChatResponse>(cancellationToken);
            if (result is null || !result.Done || result.Message?.Role != "assistant" ||
                string.IsNullOrWhiteSpace(result.Message.Content))
            {
                throw new ModelServiceException(false);
            }

            return new ModelReply(result.Message.Content);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new ModelServiceException(true, exception);
        }
        catch (HttpRequestException exception)
        {
            throw new ModelServiceException(false, exception);
        }
        catch (JsonException exception)
        {
            throw new ModelServiceException(false, exception);
        }
    }
}

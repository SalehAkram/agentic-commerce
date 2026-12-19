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

    public async Task<ModelReply> InferAsync(
        IReadOnlyList<ModelMessage> messages,
        IReadOnlyList<ToolDefinition> tools,
        CancellationToken cancellationToken = default)
    {
        var request = new OllamaChatRequest
        {
            Model = _options.Model,
            Messages = messages.Select(MapMessage).ToArray(),
            Tools = tools.Select(tool => new OllamaTool(tool)).ToArray(),
            Stream = false,
            Think = true
        };

        try
        {
            using var response = await _httpClient.PostAsJsonAsync("api/chat", request, cancellationToken);
            response.EnsureSuccessStatusCode();

            var result = await response.Content.ReadFromJsonAsync<OllamaChatResponse>(cancellationToken);
            if (result is null || !result.Done || result.Message?.Role != "assistant" ||
                (string.IsNullOrWhiteSpace(result.Message.Content) &&
                    (tools.Count == 0 || result.Message.ToolCalls is not { Length: > 0 })))
            {
                throw new ModelServiceException(false);
            }

            return new ModelReply(result.Message.Content ?? string.Empty)
            {
                ToolCalls = result.Message.ToolCalls?.Select(MapToolCall).ToArray() ?? [],
                Thinking = result.Message.Thinking
            };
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

    private static OllamaMessage MapMessage(ModelMessage message)
    {
        return new OllamaMessage
        {
            Role = message.Role,
            Content = message.Content,
            ToolName = message.ToolName,
            Thinking = message.Thinking,
            ToolCalls = message.ToolCalls.Count == 0
                ? null
                : message.ToolCalls.Select(call => JsonSerializer.SerializeToElement(new
                {
                    type = "function",
                    function = new { name = call.Name, arguments = call.Arguments }
                })).ToArray()
        };
    }

    private static ModelToolCall MapToolCall(JsonElement toolCall)
    {
        if (toolCall.ValueKind != JsonValueKind.Object ||
            !toolCall.TryGetProperty("function", out var function) ||
            function.ValueKind != JsonValueKind.Object ||
            !function.TryGetProperty("name", out var name) ||
            name.ValueKind != JsonValueKind.String ||
            !function.TryGetProperty("arguments", out var arguments) ||
            arguments.ValueKind != JsonValueKind.Object)
        {
            throw new JsonException("Ollama returned an invalid tool call.");
        }

        var toolName = name.GetString();
        if (string.IsNullOrWhiteSpace(toolName))
        {
            throw new JsonException("Ollama returned a tool call without a name.");
        }

        return new ModelToolCall(toolName, arguments);
    }
}

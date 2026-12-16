using System.Text.Json.Serialization;

namespace AgenticCommerce.Infra.AI;

public sealed class OllamaChatResponse
{
    [JsonPropertyName("message")]
    public OllamaMessage? Message { get; init; }

    [JsonPropertyName("done")]
    public bool Done { get; init; }
}

using System.Text.Json.Serialization;
using AgenticCommerce.Core.Contracts.AI;

namespace AgenticCommerce.Infra.AI;

public sealed record OllamaTool(
    [property: JsonPropertyName("function")] ToolDefinition Function)
{
    [JsonPropertyName("type")]
    public string Type => "function";
}

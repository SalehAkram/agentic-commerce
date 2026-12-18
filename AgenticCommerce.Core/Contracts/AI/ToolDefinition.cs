using System.Text.Json;

namespace AgenticCommerce.Core.Contracts.AI;

public sealed record ToolDefinition(string Name, string Description, JsonElement Parameters);

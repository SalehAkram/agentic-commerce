using System.Text.Json;

namespace AgenticCommerce.Core.Dtos;

public sealed record ModelToolCall(string Name, JsonElement Arguments);

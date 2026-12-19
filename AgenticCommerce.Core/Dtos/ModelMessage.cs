namespace AgenticCommerce.Core.Dtos;

public sealed record ModelMessage(string Role, string Content)
{
    public IReadOnlyList<ModelToolCall> ToolCalls { get; init; } = [];
    public string? ToolName { get; init; }
    public string? Thinking { get; init; }
}

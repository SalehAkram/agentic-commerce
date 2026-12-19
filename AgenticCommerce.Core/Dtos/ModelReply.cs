namespace AgenticCommerce.Core.Dtos;

public sealed record ModelReply(string Content)
{
    public IReadOnlyList<ModelToolCall> ToolCalls { get; init; } = [];
    public string? Thinking { get; init; }
}


namespace AgenticCommerce.Core.Entities;

public sealed record ConversationMessageContent(
    string Role,
    string Content,
    string? ToolCallsJson = null,
    string? ToolName = null,
    string? Thinking = null);

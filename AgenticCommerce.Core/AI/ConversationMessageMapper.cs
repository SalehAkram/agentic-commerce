using System.Text.Json;
using AgenticCommerce.Core.Dtos;
using AgenticCommerce.Core.Entities;

namespace AgenticCommerce.Core.AI;

public sealed class ConversationMessageMapper
{
    public List<ModelMessage> ToModelMessages(
        IEnumerable<ConversationMessage> messages)
    {
        return messages
            .OrderBy(message => message.SequenceNumber)
            .Select(message => new ModelMessage(message.Role, message.Content)
            {
                ToolCalls = message.ToolCallsJson is null
                    ? []
                    : JsonSerializer.Deserialize<ModelToolCall[]>(message.ToolCallsJson)!,
                ToolName = message.ToolName,
                Thinking = message.Thinking
            })
            .ToList();
    }

    public ConversationMessageContent[] ToConversationMessages(
        IEnumerable<ModelMessage> messages)
    {
        return messages
            .Where(message => message.Role != "system")
            .Select(message => new ConversationMessageContent(
                message.Role,
                message.Content,
                message.ToolCalls.Count == 0
                    ? null
                    : JsonSerializer.Serialize(message.ToolCalls),
                message.ToolName,
                message.Thinking))
            .ToArray();
    }
}

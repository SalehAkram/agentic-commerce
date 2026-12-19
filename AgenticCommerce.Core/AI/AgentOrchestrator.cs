using AgenticCommerce.Core.AI.Tools;
using AgenticCommerce.Core.Contracts.AI;
using AgenticCommerce.Core.Dtos;
using System.Text.Json;

namespace AgenticCommerce.Core.AI;

public sealed class AgentOrchestrator(ILanguageModelClient languageModelClient, ToolRegistry toolRegistry)
{
    public async Task<ModelReply> RunAsync(string prompt, CancellationToken cancellationToken)
    {
        var tools = toolRegistry.GetDefinitions();
        var messages = new List<ModelMessage> { new("user", prompt) };
        var reply = await languageModelClient.InferAsync(messages, tools, cancellationToken);

        if (reply.ToolCalls.Count == 0)
        {
            return reply;
        }

        messages.Add(new ModelMessage("assistant", reply.Content)
        {
            ToolCalls = reply.ToolCalls,
            Thinking = reply.Thinking
        });

        foreach (var call in reply.ToolCalls)
        {
            if (!toolRegistry.TryGet(call.Name, out var adapter))
            {
                throw new InvalidOperationException(
                    $"The model requested an unregistered tool '{call.Name}'.");
            }

            var toolResult = await adapter.ExecuteAsync(call.Arguments, cancellationToken);
            messages.Add(new ModelMessage("tool", JsonSerializer.Serialize(toolResult))
            {
                ToolName = call.Name
            });
        }

        return await languageModelClient.InferAsync(messages, [], cancellationToken);
    }
}

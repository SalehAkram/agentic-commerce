using AgenticCommerce.Core.AI.Tools;
using AgenticCommerce.Core.Contracts;
using AgenticCommerce.Core.Contracts.AI;
using AgenticCommerce.Core.Dtos;
using AgenticCommerce.Core.Entities;
using AgenticCommerce.Core.Exceptions;
using System.Text.Json;

namespace AgenticCommerce.Core.AI;

public sealed class AgentOrchestrator(ILanguageModelClient languageModelClient,ToolRegistry toolRegistry,IUnitOfWork unitOfWork)
{
    private const string ShoppingInstructions = """
        You are the AgenticCommerce shopping assistant.
        Use structured tool calls for catalogue lookups.
        Answer in plain language using the tool results. Show catalogue prices in £.
        """;

    public async Task<ChatResult> RunAsync(string prompt, Guid? conversationId, CancellationToken cancellationToken)
    {
        var repository = unitOfWork.ConversationRepository;
        var conversation = conversationId is Guid id
            ? await repository.GetByIdAsync(id, cancellationToken)
                ?? throw new ConversationNotFoundException(id)
            : new Conversation();

        var messages = conversation.Messages
            .OrderBy(message => message.SequenceNumber)
            .Select(message => new ModelMessage(message.Role, message.Content))
            .ToList();
        messages.Insert(0, new ModelMessage("system", ShoppingInstructions));
        messages.Add(new ModelMessage("user", prompt));

        var reply = await GetAnswerAsync(messages, cancellationToken);
        conversation.AppendExchange(prompt, reply.Content);

        if (conversationId is null)
        {
            repository.Add(conversation);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new ChatResult(conversation.Id, reply.Content);
    }

    private async Task<ModelReply> GetAnswerAsync(List<ModelMessage> messages, CancellationToken cancellationToken)
    {
        var tools = toolRegistry.GetDefinitions();
        var reply = await languageModelClient.InferAsync(messages, tools, cancellationToken);

        if (reply.ToolCalls.Count == 0)
        {
            if (IsToolCallJson(reply.Content))
            {
                throw new ModelServiceException(false);
            }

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

        var answer = await languageModelClient.InferAsync(messages, [], cancellationToken);
        if (answer.ToolCalls.Count != 0 || IsToolCallJson(answer.Content))
        {
            throw new ModelServiceException(false);
        }

        return answer;
    }

    private static bool IsToolCallJson(string content)
    {
        if (!content.AsSpan().TrimStart().StartsWith("{", StringComparison.Ordinal))
        {
            return false;
        }

        try
        {
            using var document = JsonDocument.Parse(content);
            var root = document.RootElement;
            return root.TryGetProperty("name", out var name) && name.ValueKind == JsonValueKind.String &&
                root.TryGetProperty("arguments", out var arguments) && arguments.ValueKind == JsonValueKind.Object;
        }
        catch (JsonException)
        {
            return false;
        }
    }
}

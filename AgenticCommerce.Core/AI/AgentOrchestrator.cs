using AgenticCommerce.Core.Contracts;
using AgenticCommerce.Core.Contracts.AI;
using AgenticCommerce.Core.Dtos;
using AgenticCommerce.Core.Entities;
using AgenticCommerce.Core.Exceptions;

namespace AgenticCommerce.Core.AI;

public sealed class AgentOrchestrator(
    IUnitOfWork unitOfWork,
    ConversationMessageMapper messageMapper,
    IChatIntentClassifier intentClassifier,
    ConversationHandlerResolver handlerResolver)
{
    private const string ShoppingInstructions = """
        You are the AgenticCommerce shopping assistant.
        Use structured tool calls for catalogue lookups.
        Answer in plain language using the tool results. Show catalogue prices in £.
        To add a product, first obtain its real ID from a search result in this conversation.
        Use add_basket_item to change the basket. Never invent product IDs or claim a change without a successful tool result.
        If several products could match the customer's choice, ask which one they want.
        Only one basket addition is supported per request.
        """;

    public async Task<ChatResult> RunAsync(string prompt, Guid? conversationId, ToolExecutionContext context, CancellationToken cancellationToken)
    {
        var repository = unitOfWork.ConversationRepository;
        var conversation = conversationId is Guid id
            ? await repository.GetByIdAsync(id, cancellationToken)
                ?? throw new ConversationNotFoundException(id)
            : new Conversation();

        var messages = messageMapper.ToModelMessages(conversation.Messages);
        messages.Insert(0, new ModelMessage("system", ShoppingInstructions));
        var exchangeStart = messages.Count;
        messages.Add(new ModelMessage("user", prompt));

        var intent = await intentClassifier.ClassifyAsync(messages, cancellationToken);
        var handler = handlerResolver.Get(intent);
        var (reply, basket) = await handler.HandleAsync(messages, context, cancellationToken);
        messages.Add(new ModelMessage("assistant", reply.Content));
        var exchange = messageMapper.ToConversationMessages(messages.Skip(exchangeStart));
        conversation.AppendExchange(exchange);

        if (conversationId is null)
        {
            repository.Add(conversation);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new ChatResult(conversation.Id, reply.Content) { Basket = basket };
    }
}

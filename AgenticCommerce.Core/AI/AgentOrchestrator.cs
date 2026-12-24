using AgenticCommerce.Core.AI.Tools;
using AgenticCommerce.Core.Contracts;
using AgenticCommerce.Core.Contracts.AI;
using AgenticCommerce.Core.Dtos;
using AgenticCommerce.Core.Entities;
using AgenticCommerce.Core.Exceptions;
using System.Text.Json;
using System.Globalization;

namespace AgenticCommerce.Core.AI;

public sealed class AgentOrchestrator(ILanguageModelClient languageModelClient,ToolRegistry toolRegistry,IUnitOfWork unitOfWork)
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

    public async Task<ChatResult> RunAsync(
        string prompt,
        Guid? conversationId,
        ToolExecutionContext context,
        CancellationToken cancellationToken)
    {
        var repository = unitOfWork.ConversationRepository;
        var conversation = conversationId is Guid id
            ? await repository.GetByIdAsync(id, cancellationToken)
                ?? throw new ConversationNotFoundException(id)
            : new Conversation();

        var messages = conversation.Messages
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
        messages.Insert(0, new ModelMessage("system", ShoppingInstructions));
        var exchangeStart = messages.Count;
        messages.Add(new ModelMessage("user", prompt));

        var (reply, basket) = await GetAnswerAsync(messages, context, cancellationToken);
        messages.Add(new ModelMessage("assistant", reply.Content));
        conversation.AppendExchange(messages
            .Skip(exchangeStart)
            .Where(message => message.Role != "system")
            .Select(message => new ConversationMessageContent(
                message.Role, message.Content,
                message.ToolCalls.Count == 0 ? null : JsonSerializer.Serialize(message.ToolCalls),
                message.ToolName, message.Thinking))
            .ToArray());

        if (conversationId is null)
        {
            repository.Add(conversation);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new ChatResult(conversation.Id, reply.Content) { Basket = basket };
    }

    private async Task<(ModelReply Reply, BasketResult? Basket)> GetAnswerAsync(
        List<ModelMessage> messages,
        ToolExecutionContext context,
        CancellationToken cancellationToken)
    {
        const int maxModelCalls = 4;
        var tools = toolRegistry.GetDefinitions();
        var writesExecuted = 0;
        var productIds = new HashSet<int>();
        foreach (var message in messages.Where(message => message.Role == "tool" && message.ToolName == "search_products"))
        {
            var previousResult = JsonSerializer.Deserialize<GetProductsResult>(message.Content);
            if (previousResult is not null)
            {
                productIds.UnionWith(previousResult.Items.Select(product => product.Id));
            }
        }
        GetProductsResult? latestSearch = null;

        for (var iteration = 0; iteration < maxModelCalls; iteration++)
        {
            var finalCall = iteration == maxModelCalls - 1;
            var availableTools = tools
                .Where(tool => productIds.Count > 0 || !toolRegistry.Get(tool.Name).IsWriteOperation)
                .ToArray();
            var reply = await languageModelClient.InferAsync(
                messages, finalCall ? [] : availableTools, cancellationToken);

            if (reply.ToolCalls.Count == 0)
            {
                if (latestSearch is not null)
                {
                    return (new ModelReply(FormatSearchResult(latestSearch)), null);
                }

                if (iteration == 0 && !finalCall)
                {
                    messages.Add(new ModelMessage("system",
                        "No tool has executed for this message. Use structured tools to look up products or perform the requested addition. If the choice is ambiguous, ask the customer to identify the product."));
                    continue;
                }

                return (new ModelReply(
                    "I haven't changed your basket. Please name the product you want, or ask me to search for it."), null);
            }

            if (finalCall)
            {
                throw new ModelServiceException(false);
            }

            var batch = new List<(ModelToolCall Call, IToolAdapter Adapter)>();
            foreach (var call in reply.ToolCalls)
            {
                if (!toolRegistry.TryGet(call.Name, out var adapter) ||
                    !availableTools.Any(tool => tool.Name == call.Name))
                {
                    throw new ModelServiceException(false);
                }

                batch.Add((call, adapter));
            }

            var writesInBatch = batch.Count(item => item.Adapter.IsWriteOperation);
            if (writesExecuted + writesInBatch > 1)
            {
                throw new RequestValidationException(
                    new Dictionary<string, string[]>
                    {
                        ["ToolCalls"] =
                            ["Only one basket update is supported per chat request."]
                    });
            }

            messages.Add(new ModelMessage("assistant", reply.Content)
            {
                ToolCalls = reply.ToolCalls,
                Thinking = reply.Thinking
            });

            BasketResult? completedBasket = null;
            foreach (var item in batch)
            {
                object result;
                try
                {
                    result = await item.Adapter.ExecuteAsync(
                        item.Call.Arguments,
                        context with { CatalogueProductIds = productIds },
                        cancellationToken);
                }
                catch (RequestValidationException exception)
                {
                    result = new { Error = "Invalid tool arguments. Correct them using catalogue results.", exception.Errors };
                }
                catch (JsonException)
                {
                    result = new { Error = "Tool arguments must match the advertised JSON schema." };
                }

                if (result is GetProductsResult search)
                {
                    latestSearch = search;
                    productIds.UnionWith(search.Items.Select(product => product.Id));
                }
                if (item.Adapter.IsWriteOperation && result is BasketResult basket)
                {
                    writesExecuted++;
                    completedBasket = basket;
                }

                messages.Add(new ModelMessage("tool", JsonSerializer.Serialize(result))
                {
                    ToolName = item.Call.Name
                });
            }

            if (completedBasket is not null)
            {
                return (new ModelReply(FormatBasketResult(completedBasket)), completedBasket);
            }
        }

        throw new ModelServiceException(false);
    }

    private static string FormatSearchResult(GetProductsResult result)
    {
        if (result.Items.Count == 0)
        {
            return "I found no matching products. Your basket hasn't been changed.";
        }

        var products = result.Items.Select(product =>
            $"- **{product.Name}** (ID: {product.Id}) — {product.Price.ToString("C", CultureInfo.GetCultureInfo("en-GB"))}, {product.StockQuantity} in stock");
        var productLabel = result.TotalCount == 1 ? "product" : "products";
        return $"I found {result.TotalCount} matching {productLabel} (page {result.PageNumber}):\n\n" +
            string.Join("\n", products) + "\n\nYour basket hasn't been changed. Tell me which product to add.";
    }

    private static string FormatBasketResult(BasketResult basket)
    {
        var items = basket.Items.Select(item =>
            $"- **{item.Name}** — quantity {item.Quantity}");
        return "Basket update confirmed. Basket quantities recorded for this operation:\n\n" + string.Join("\n", items);
    }
}

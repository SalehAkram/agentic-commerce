using System.Text.Json;
using AgenticCommerce.Core.AI.Tools;
using AgenticCommerce.Core.Contracts.AI;
using AgenticCommerce.Core.Dtos;
using AgenticCommerce.Core.Exceptions;

namespace AgenticCommerce.Core.AI;

public sealed class ShoppingConversationHandler(
    ILanguageModelClient languageModelClient,
    ToolRegistry toolRegistry,
    ShoppingResponseFormatter responseFormatter) : IConversationHandler
{
    public ChatIntent Intent => ChatIntent.Shopping;

    public async Task<(ModelReply Reply, BasketResult? Basket)> HandleAsync(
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
                    return (new ModelReply(responseFormatter.FormatSearchResult(latestSearch)), null);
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
                return (new ModelReply(responseFormatter.FormatBasketResult(completedBasket)), completedBasket);
            }
        }

        throw new ModelServiceException(false);
    }
}

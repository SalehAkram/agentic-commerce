using AgenticCommerce.Core.Commands;
using AgenticCommerce.Core.Contracts.AI;
using AgenticCommerce.Core.Exceptions;
using MediatR;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AgenticCommerce.Core.AI.Tools;

public class AddBasketItemAdapter(ISender sender) : IToolAdapter
{
    private static readonly JsonSerializerOptions ArgumentOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };
    private static readonly ToolDefinition AddItemDefinition = new(
        "add_basket_item",
        """
        Add a quantity of one product to the customer's basket.
        If the product is already in the basket, increase its quantity by this amount.
        Use only when the customer asks to add the product.
        Obtain the product ID from catalogue results. Ask for clarification if the product is ambiguous.
        """,
        JsonSerializer.Deserialize<JsonElement>(
            """
            {
              "type": "object",
              "properties": {
                "productId": {
                  "type": "integer",
                  "description": "The ID of the product to add, taken from catalogue results.",
                  "minimum": 1
                },
                "quantity": {
                  "type": "integer",
                  "description": "The number of additional units to add.",
                  "minimum": 1
                }
              },
              "required": ["productId", "quantity"],
              "additionalProperties": false
            }
            """));
    public ToolDefinition Definition => AddItemDefinition;

    public bool IsWriteOperation => true;

    public async Task<object> ExecuteAsync(JsonElement arguments, ToolExecutionContext context, CancellationToken cancellationToken = default)
    {
        if (arguments.ValueKind != JsonValueKind.Object)
        {
            throw new JsonException("add_basket_item arguments must be a JSON object.");
        }

        var input = arguments.Deserialize<AddBasketItemArguments>(ArgumentOptions)!;
        if (!context.CatalogueProductIds.Contains(input.ProductId))
        {
            throw new RequestValidationException(new Dictionary<string, string[]>
            {
                ["ProductId"] = ["Use a product ID returned by search_products. Search again if needed."]
            });
        }

        var command = new AddBasketItemCommand(context.CustomerId, input.ProductId, input.Quantity, context.IdempotencyKey);
        return await sender.Send(command, cancellationToken);
    }

    private sealed record AddBasketItemArguments(int ProductId, int Quantity);
}


       

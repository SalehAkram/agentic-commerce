using AgenticCommerce.Core.Contracts.AI;
using AgenticCommerce.Core.Queries;
using MediatR;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AgenticCommerce.Core.AI.Tools;

public class SearchProductsAdapter(ISender sender) : IToolAdapter
{
    private static readonly JsonSerializerOptions ArgumentOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    private static readonly ToolDefinition SearchDefinition = new(
        "search_products",
        "Search the product catalogue by keyword, price range, and stock availability.",
        JsonSerializer.Deserialize<JsonElement>(
            """
            {
              "type": "object",
              "properties": {
                "searchTerm": {
                  "type": "string",
                  "description": "Optional keyword matched against product names and descriptions. Omit it to browse all products or filter only by price or stock.",
                  "maxLength": 200
                },
                "minPrice": {
                  "type": "number",
                  "description": "Minimum product price.",
                  "minimum": 0
                },
                "maxPrice": {
                  "type": "number",
                  "description": "Maximum product price.",
                  "minimum": 0
                },
                "inStockOnly": {
                  "type": "boolean",
                  "description": "Whether to return only products in stock.",
                  "default": false
                },
                "pageNumber": {
                  "type": "integer",
                  "description": "Page number to return.",
                  "minimum": 1,
                  "default": 1
                },
                "pageSize": {
                  "type": "integer",
                  "description": "Maximum number of products to return per page.",
                  "minimum": 1,
                  "maximum": 100,
                  "default": 20
                }
              },
              "additionalProperties": false
            }
            """));

    public ToolDefinition Definition { get; } = SearchDefinition;

    public bool IsWriteOperation => false;

    public async Task<object> ExecuteAsync(JsonElement arguments, ToolExecutionContext context, CancellationToken cancellationToken = default)
    {
        if (arguments.ValueKind != JsonValueKind.Object)
        {
            throw new JsonException("search_products arguments must be a JSON object.");
        }

        var input = arguments.Deserialize<SearchProductsArguments>(ArgumentOptions)!;

        var query = new GetProductsQuery(
            PageNumber: input.PageNumber,
            PageSize: input.PageSize,
            SearchTerm: input.SearchTerm,
            MinPrice: input.MinPrice,
            MaxPrice: input.MaxPrice,
            InStockOnly: input.InStockOnly);

        return await sender.Send(query, cancellationToken);
    }

    private sealed record SearchProductsArguments(
        int PageNumber = 1,
        int PageSize = 20,
        string? SearchTerm = null,
        decimal? MinPrice = null,
        decimal? MaxPrice = null,
        bool InStockOnly = false);
}

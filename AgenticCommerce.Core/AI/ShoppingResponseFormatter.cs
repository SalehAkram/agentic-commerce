using System.Globalization;
using AgenticCommerce.Core.Dtos;

namespace AgenticCommerce.Core.AI;

public sealed class ShoppingResponseFormatter
{
    public string FormatSearchResult(GetProductsResult result)
    {
        if (result.Items.Count == 0)
        {
            return "I found no matching products. Your basket hasn't been changed.";
        }

        var products = result.Items.Select(product =>
            $"- **{product.Name}** (ID: {product.Id}) — " +
            $"{product.Price.ToString("C", CultureInfo.GetCultureInfo("en-GB"))}, " +
            $"{product.StockQuantity} in stock");
        var productLabel = result.TotalCount == 1 ? "product" : "products";

        return $"I found {result.TotalCount} matching {productLabel} (page {result.PageNumber}):\n\n" +
            string.Join("\n", products) +
            "\n\nYour basket hasn't been changed. Tell me which product to add.";
    }

    public string FormatBasketResult(BasketResult basket)
    {
        var items = basket.Items.Select(item =>
            $"- **{item.Name}** — quantity {item.Quantity}");

        return "Basket update confirmed. Basket quantities recorded for this operation:\n\n" +
            string.Join("\n", items);
    }
}

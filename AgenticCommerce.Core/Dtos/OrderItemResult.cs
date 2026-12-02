namespace AgenticCommerce.Core.Dtos;

public sealed record OrderItemResult(int ProductId, string ProductName, int Quantity, decimal UnitPrice)
{
    public decimal LineTotal => UnitPrice * Quantity;
}

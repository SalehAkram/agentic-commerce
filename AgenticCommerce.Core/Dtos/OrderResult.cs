namespace AgenticCommerce.Core.Dtos;

public sealed record OrderResult(Guid Id, Guid CustomerId, int BasketId, DateTime CreatedAtUtc,
    string Currency, IReadOnlyList<OrderItemResult> Items)
{
    public decimal TotalPrice => Items.Sum(item => item.LineTotal);
}

namespace AgenticCommerce.Core.Dtos;

public sealed record ChatResult(Guid ConversationId, string Content)
{
    public BasketResult? Basket { get; init; }
}

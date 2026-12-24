using AgenticCommerce.Core.Dtos;

namespace AgenticCommerce.Api.Dtos.v1.Responses;

public sealed record ChatResponse(Guid ConversationId, string Content)
{
    public BasketResult? Basket { get; init; }
}

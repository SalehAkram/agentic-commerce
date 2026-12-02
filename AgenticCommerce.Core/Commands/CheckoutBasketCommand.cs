using AgenticCommerce.Core.Dtos;
using MediatR;

namespace AgenticCommerce.Core.Commands;

public sealed record CheckoutBasketCommand(Guid CustomerId, int BasketId, Guid IdempotencyKey)
    : IRequest<OrderResult>;

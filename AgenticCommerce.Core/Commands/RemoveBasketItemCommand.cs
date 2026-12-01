using AgenticCommerce.Core.Dtos;
using MediatR;

namespace AgenticCommerce.Core.Commands;

public sealed record RemoveBasketItemCommand(Guid CustomerId, int ProductId) : IRequest<BasketResult>;


using AgenticCommerce.Core.Commands;
using AgenticCommerce.Core.Contracts;
using AgenticCommerce.Core.Dtos;
using AgenticCommerce.Core.Entities;
using AgenticCommerce.Core.Services;
using MediatR;

namespace AgenticCommerce.Core.CommandHandlers;

public sealed class RemoveBasketItemCommandHandler(IUnitOfWork unitOfWork, BasketResultMapper basketResultMapper) : IRequestHandler<RemoveBasketItemCommand, BasketResult>
{
    public async Task<BasketResult> Handle(RemoveBasketItemCommand request, CancellationToken cancellationToken)
    {
        var basket = await unitOfWork.BasketRepository.GetActiveByCustomerIdAsync(request.CustomerId, cancellationToken);
        if (basket is null)
        {
            return basketResultMapper.Map(request.CustomerId, null, Array.Empty<Product>());
        }
        basket.RemoveItem(request.ProductId);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        var productIds = basket.Items.Select(item => item.ProductId).Distinct().ToArray();

        var products = await unitOfWork.ProductRepository
            .GetByIdsAsync(productIds, cancellationToken);

        return basketResultMapper.Map(request.CustomerId, basket, products);

    }
}

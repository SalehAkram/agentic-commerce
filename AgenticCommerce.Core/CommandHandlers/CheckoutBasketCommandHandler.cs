using AgenticCommerce.Core.Commands;
using AgenticCommerce.Core.Contracts;
using AgenticCommerce.Core.Dtos;
using AgenticCommerce.Core.Entities;
using AgenticCommerce.Core.Exceptions;
using AgenticCommerce.Core.Helpers;
using MediatR;
using System.Security.Cryptography;
using System.Text.Json;

namespace AgenticCommerce.Core.CommandHandlers;

public class CheckoutBasketCommandHandler (IUnitOfWork unitOfWork) : IRequestHandler<CheckoutBasketCommand, OrderResult>
{
    public async Task<OrderResult> Handle(CheckoutBasketCommand request, CancellationToken cancellationToken)
    {
        const string operation = Operations.CheckoutBasket;
        var requestBytes = JsonSerializer.SerializeToUtf8Bytes(new { request.BasketId});
        var requestHash = Convert.ToHexString(SHA256.HashData(requestBytes));

        var existingRecord = await unitOfWork.IdempotencyRepository.GetByKeyAsync(request.CustomerId, operation, request.IdempotencyKey, cancellationToken);
        if (existingRecord is not null)
        {
            if (!string.Equals(existingRecord.RequestHash, requestHash, StringComparison.Ordinal))
            {
                throw new IdempotencyConflictException("This idempotency key was already used with different inputs. Use a new key for a new operation.");
            }

            return JsonSerializer.Deserialize<OrderResult>(existingRecord.ResultJson)
                ?? throw new InvalidOperationException("The saved idempotency result could not be read.");
        }
        var basket = await unitOfWork.BasketRepository.GetByIdAsync(request.BasketId, cancellationToken);
        if (basket is null || basket.CustomerId != request.CustomerId)
        {
            throw new ResourceNotFoundException("Basket", request.BasketId);
        }
        basket.MarkCheckedOut();

        var productIds = basket.Items.Select(item => item.ProductId).Distinct().ToArray();

        var products = await unitOfWork.ProductRepository.GetByIdsForUpdateAsync(productIds, cancellationToken);

        var productsById = products.ToDictionary(product => product.Id);

        foreach (var item in basket.Items)
        {
            if (!productsById.TryGetValue(item.ProductId, out var product))
            {
                throw new ResourceNotFoundException("Product", item.ProductId);
            }

            product.ReduceStock(item.Quantity);
        }

        var orderItems = basket.Items.Select(item =>
        {
            var product = productsById[item.ProductId];

            return (
                ProductId: product.Id,
                ProductName: product.Name,
                Quantity: item.Quantity,
                UnitPrice: product.Price);
        });

        var order = new Order(request.CustomerId, basket.Id, orderItems);

        unitOfWork.OrderRepository.Add(order);

        var resultItems = order.Items
            .Select(item => new OrderItemResult(
                item.ProductId, item.ProductName, item.Quantity, item.UnitPrice))
            .ToArray();

        var result = new OrderResult(order.Id, order.CustomerId, order.BasketId,
            order.CreatedAtUtc, order.Currency, resultItems);

        var record = new IdempotencyRecord(request.CustomerId, operation,
            request.IdempotencyKey, requestHash, JsonSerializer.Serialize(result));
        unitOfWork.IdempotencyRepository.Add(record);

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return result;

    }
}

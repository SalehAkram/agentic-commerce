using System.Security.Cryptography;
using System.Text.Json;
using AgenticCommerce.Core.Commands;
using AgenticCommerce.Core.Contracts;
using AgenticCommerce.Core.Dtos;
using AgenticCommerce.Core.Entities;
using AgenticCommerce.Core.Exceptions;
using AgenticCommerce.Core.Helpers;
using AgenticCommerce.Core.Services;
using MediatR;

namespace AgenticCommerce.Core.CommandHandlers;

public class AddBasketItemCommandHandler(IUnitOfWork unitOfWork, BasketResultMapper mapper) : IRequestHandler<AddBasketItemCommand, BasketResult>
{
    public async Task<BasketResult> Handle(AddBasketItemCommand request, CancellationToken cancellationToken)
    {
        const string operation = Operations.AddBasketItem;
        // An explicit, stable JSON shape avoids culture-dependent fingerprints.
        var requestBytes = JsonSerializer.SerializeToUtf8Bytes(new { request.ProductId, request.Quantity });
        var requestHash = Convert.ToHexString(SHA256.HashData(requestBytes));
        var existingRecord = await unitOfWork.IdempotencyRepository.GetByKeyAsync(
            request.CustomerId, operation, request.IdempotencyKey, cancellationToken);

        if (existingRecord is not null)
        {
            if (!string.Equals(existingRecord.RequestHash, requestHash, StringComparison.Ordinal))
            {
                throw new IdempotencyConflictException("This idempotency key was already used with different inputs. Use a new key for a new operation.");
            }

            return JsonSerializer.Deserialize<BasketResult>(existingRecord.ResultJson)
                ?? throw new InvalidOperationException("The saved idempotency result could not be read.");
        }

        var customer = await unitOfWork.CustomerRepository.GetByIdAsync(request.CustomerId, cancellationToken);
        if (customer is null)
            throw new RequestValidationException(new Dictionary<string, string[]>
            {
                [nameof(request.CustomerId)] = ["Customer does not exist."]
            });

        var product = await unitOfWork.ProductRepository.GetByIdAsync(request.ProductId, cancellationToken);
        if (product is null)
            throw new ResourceNotFoundException("Product", request.ProductId);

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);

        var basket = await unitOfWork.BasketRepository.GetActiveByCustomerIdAsync(request.CustomerId, cancellationToken);
        if (basket is null)
        {
            basket = new Basket(request.CustomerId);
            unitOfWork.BasketRepository.Add(basket);
        }

        basket.AddItem(request.ProductId, request.Quantity);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        var productIds = basket.Items.Select(item => item.ProductId).Distinct().ToArray();
        var products = await unitOfWork.ProductRepository.GetByIdsAsync(productIds, cancellationToken);
        var result = mapper.Map(request.CustomerId, basket, products);
        var record = new IdempotencyRecord(request.CustomerId, operation, request.IdempotencyKey,
            requestHash, JsonSerializer.Serialize(result));
        unitOfWork.IdempotencyRepository.Add(record);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }
}

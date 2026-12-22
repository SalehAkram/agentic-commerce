using AgenticCommerce.Core.Contracts;
using AgenticCommerce.Core.Entities;
using AgenticCommerce.Core.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

namespace AgenticCommerce.Infra;

public sealed class UnitOfWork(AgenticCommerceDbContext context,
    IProductRepository productRepository, IBasketRepository basketRepository,
    ICustomerRepository customerRepository, IIdempotencyRepository idempotencyRepository,
    IOrderRepository orderRepository, IConversationRepository conversationRepository) : IUnitOfWork
{
    public IProductRepository ProductRepository { get; } = productRepository;
    public IBasketRepository BasketRepository { get; } = basketRepository;
    public ICustomerRepository CustomerRepository { get; } = customerRepository;
    public IOrderRepository OrderRepository { get; } = orderRepository;
    public IIdempotencyRepository IdempotencyRepository { get; } = idempotencyRepository;
    public IConversationRepository ConversationRepository { get; } = conversationRepository;

    public async Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        return new UnitOfWorkTransaction(transaction);
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is SqlException { Number: 2601 or 2627 } sqlException &&
            sqlException.Message.Contains("IX_IdempotencyRecords_CustomerId_Operation_IdempotencyKey", StringComparison.Ordinal))
        {
            throw new IdempotencyConflictException(
                "Another request completed with this key. Retry the same request with the same key to retrieve its result.", exception);
        }
        catch (DbUpdateConcurrencyException exception)

        {
            throw new ConcurrencyConflictException(exception);
        }
    }
}

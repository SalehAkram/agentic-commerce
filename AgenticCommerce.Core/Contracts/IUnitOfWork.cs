namespace AgenticCommerce.Core.Contracts;

public interface IUnitOfWork
{
    IProductRepository ProductRepository { get; }
    IBasketRepository BasketRepository { get; }
    ICustomerRepository CustomerRepository { get; }
    IOrderRepository OrderRepository { get; }
    IIdempotencyRepository IdempotencyRepository { get; }
    IConversationRepository ConversationRepository { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);
}

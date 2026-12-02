using AgenticCommerce.Core.Entities;

namespace AgenticCommerce.Core.Contracts;

public interface IOrderRepository : IRepository<Order, Guid>
{
    Task<Order?> GetByBasketIdAsync(int basketId, CancellationToken cancellationToken = default);
}

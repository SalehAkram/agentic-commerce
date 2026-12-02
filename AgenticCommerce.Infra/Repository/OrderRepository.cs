using System.Linq.Expressions;
using AgenticCommerce.Core.Contracts;
using AgenticCommerce.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace AgenticCommerce.Infra.Repository;

public sealed class OrderRepository(AgenticCommerceDbContext context) : IOrderRepository
{
    public void Add(Order entity)
    {
        context.Orders.Add(entity);
    }

    public void Remove(Order entity)
    {
        context.Orders.Remove(entity);
    }

    public Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return context.Orders.Include(order => order.Items)
            .SingleOrDefaultAsync(order => order.Id == id, cancellationToken);
    }

    public Task<Order?> FindByAsync(Expression<Func<Order, bool>> predicate,
        CancellationToken cancellationToken = default)
    {
        return context.Orders.Include(order => order.Items)
            .SingleOrDefaultAsync(predicate, cancellationToken);
    }

    public Task<Order?> GetByBasketIdAsync(int basketId, CancellationToken cancellationToken = default)
    {
        return context.Orders.Include(order => order.Items)
            .SingleOrDefaultAsync(order => order.BasketId == basketId, cancellationToken);
    }
}

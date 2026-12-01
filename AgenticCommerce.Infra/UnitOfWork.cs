using AgenticCommerce.Core.Contracts;
using AgenticCommerce.Core.Entities;
using AgenticCommerce.Core.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace AgenticCommerce.Infra;

public sealed class UnitOfWork(AgenticCommerceDbContext context,
    IProductRepository productRepository, IBasketRepository basketRepository, ICustomerRepository customerRepository) : IUnitOfWork
{
    public IProductRepository ProductRepository { get; } = productRepository;
    public IBasketRepository BasketRepository { get; } = basketRepository;
    public ICustomerRepository CustomerRepository { get; } = customerRepository;

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
            when (exception.Entries.Any(entry => entry.Entity is Basket))
        {
            throw new BasketConcurrencyException(exception);
        }
    }
}

using System.Linq.Expressions;
using AgenticCommerce.Core.Contracts;
using AgenticCommerce.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace AgenticCommerce.Infra.Repository;

public sealed class IdempotencyRepository(AgenticCommerceDbContext context) : IIdempotencyRepository
{
    public void Add(IdempotencyRecord entity)
    {
        context.IdempotencyRecords.Add(entity);
    }

    public void Remove(IdempotencyRecord entity)
    {
        context.IdempotencyRecords.Remove(entity);
    }

    public Task<IdempotencyRecord?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return context.IdempotencyRecords.AsNoTracking()
            .SingleOrDefaultAsync(record => record.Id == id, cancellationToken);
    }

    public Task<IdempotencyRecord?> FindByAsync(Expression<Func<IdempotencyRecord, bool>> predicate,
        CancellationToken cancellationToken = default)
    {
        return context.IdempotencyRecords.AsNoTracking().SingleOrDefaultAsync(predicate, cancellationToken);
    }

    public Task<IdempotencyRecord?> GetByKeyAsync(Guid customerId, string operation,
        Guid idempotencyKey, CancellationToken cancellationToken = default)
    {
        return context.IdempotencyRecords.AsNoTracking().SingleOrDefaultAsync(record =>
            record.CustomerId == customerId && record.Operation == operation &&
            record.IdempotencyKey == idempotencyKey, cancellationToken);
    }
}

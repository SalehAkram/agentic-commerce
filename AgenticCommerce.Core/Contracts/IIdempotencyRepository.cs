using AgenticCommerce.Core.Entities;

namespace AgenticCommerce.Core.Contracts;

public interface IIdempotencyRepository : IRepository<IdempotencyRecord, Guid>
{
    Task<IdempotencyRecord?> GetByKeyAsync(Guid customerId, string operation,
        Guid idempotencyKey, CancellationToken cancellationToken = default);
}

using AgenticCommerce.Core.Contracts;

namespace AgenticCommerce.Core.Entities;

public class IdempotencyRecord : Entity<Guid>, IAggregateRoot
{
    public Guid CustomerId { get; private set; }
    public string Operation { get; private set; }
    public Guid IdempotencyKey { get; private set; }
    public string RequestHash { get; private set; }
    public string ResultJson { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    public IdempotencyRecord(Guid customerId, string operation, Guid idempotencyKey,
        string requestHash, string resultJson)
    {
        if (customerId == Guid.Empty)
            throw new ArgumentException("Customer ID is required.", nameof(customerId));
        if (idempotencyKey == Guid.Empty)
            throw new ArgumentException("Idempotency key is required.", nameof(idempotencyKey));
        ArgumentException.ThrowIfNullOrWhiteSpace(operation);
        ArgumentException.ThrowIfNullOrWhiteSpace(requestHash);
        ArgumentException.ThrowIfNullOrWhiteSpace(resultJson);
        if (operation.Length > 100)
            throw new ArgumentException("Operation must be at most 100 characters.", nameof(operation));
        if (requestHash.Length != 64 || requestHash.Any(character => !Uri.IsHexDigit(character)))
            throw new ArgumentException("Request hash must be a SHA-256 hexadecimal digest.", nameof(requestHash));

        Id = Guid.NewGuid();
        CustomerId = customerId;
        Operation = operation;
        IdempotencyKey = idempotencyKey;
        RequestHash = requestHash.ToUpperInvariant();
        ResultJson = resultJson;
        CreatedAtUtc = DateTime.UtcNow;
    }
}

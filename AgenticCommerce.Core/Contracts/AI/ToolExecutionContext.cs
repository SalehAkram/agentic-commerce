
namespace AgenticCommerce.Core.Contracts.AI;

public sealed record ToolExecutionContext(Guid CustomerId, Guid IdempotencyKey)
{
    public IReadOnlySet<int> CatalogueProductIds { get; init; } = new HashSet<int>();
}

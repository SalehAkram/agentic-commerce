using AgenticCommerce.Core.Contracts;

namespace AgenticCommerce.Core.Entities;

public class Order : Entity<Guid>, IAggregateRoot
{
    private readonly List<OrderItem> _items = [];

    public Guid CustomerId { get; private set; }
    public int BasketId { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public string Currency { get; private set; } = "GBP";
    public byte[] Version { get; private set; } = [];
    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();
    public decimal TotalPrice => _items.Sum(item => item.LineTotal);

    // EF will populate the persisted properties and collection during materialization.
    private Order()
    {
    }

    public Order(Guid customerId, int basketId,
        IEnumerable<(int ProductId, string ProductName, int Quantity, decimal UnitPrice)> items)
    {
        if (customerId == Guid.Empty)
        {
            throw new ArgumentException("Customer ID is required.", nameof(customerId));
        }

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(basketId);
        ArgumentNullException.ThrowIfNull(items);

        Id = Guid.NewGuid();
        CustomerId = customerId;
        BasketId = basketId;
        CreatedAtUtc = DateTime.UtcNow;

        foreach (var item in items)
        {
            if (_items.Any(existing => existing.ProductId == item.ProductId))
            {
                throw new ArgumentException("An order cannot contain duplicate product lines.", nameof(items));
            }

            _items.Add(new OrderItem(Id, item.ProductId, item.ProductName, item.Quantity, item.UnitPrice));
        }

        if (_items.Count == 0)
        {
            throw new ArgumentException("An order must contain at least one item.", nameof(items));
        }
    }
}

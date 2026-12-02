using AgenticCommerce.Core.Entities;

using AgenticCommerce.Core.Contracts;

namespace AgenticCommerce.Core.Entities;

public class Product : Entity<int>, IAggregateRoot
{
    public string Name { get; private set; }
    public string Description { get; private set; }
    public decimal Price { get; private set; }
    public int StockQuantity { get; private set; }
    public byte[] Version { get; private set; } = [];

    public void ReduceStock(int quantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);

        if (quantity > StockQuantity)
        {
            throw new AgenticCommerce.Core.Exceptions.DomainRuleException(
                $"Insufficient stock for product {Id}. Available: {StockQuantity}; requested: {quantity}.",
                nameof(StockQuantity));
        }

        StockQuantity -= quantity;
    }

    public Product(string name, string description, decimal price, int stockQuantity)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(description);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(price);
        ArgumentOutOfRangeException.ThrowIfNegative(stockQuantity);

        Name = name.Trim();
        Description = description.Trim();
        Price = price;
        StockQuantity = stockQuantity;
    }
}

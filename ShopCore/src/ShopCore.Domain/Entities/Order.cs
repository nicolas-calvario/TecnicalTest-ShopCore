using ShopCore.Domain.Constants;

namespace ShopCore.Domain.Entities;

public sealed class Order
{
    private Order()
    {
    }

    public Order(Guid customerId, IEnumerable<OrderItem> items, DateTime? createdAt = null)
    {
        if (customerId == Guid.Empty)
            throw new ArgumentException("Customer ID is required.", nameof(customerId));
        ArgumentNullException.ThrowIfNull(items);

        var orderItems = items.ToList();
        if (orderItems.Count == 0)
            throw new ArgumentException("An order must contain at least one item.", nameof(items));
        if (orderItems.Select(item => item.ProductId).Distinct().Count() != orderItems.Count)
            throw new ArgumentException("An order cannot contain duplicate products.", nameof(items));

        Id = Guid.NewGuid();
        CustomerId = customerId;
        Status = OrderStatuses.Confirmed;
        CreatedAt = createdAt ?? DateTime.UtcNow;
        Items = orderItems;
        Total = orderItems.Sum(item => item.Subtotal);
    }

    public Guid Id { get; private set; }
    public Guid CustomerId { get; private set; }
    public string Status { get; private set; } = string.Empty;
    public decimal Total { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public User Customer { get; private set; } = null!;
    public ICollection<OrderItem> Items { get; private set; } = [];
    public IdempotencyRequest? IdempotencyRequest { get; private set; }
    public StockReservation? StockReservation { get; private set; }
}

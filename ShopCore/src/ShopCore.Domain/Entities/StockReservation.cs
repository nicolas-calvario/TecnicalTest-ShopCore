using ShopCore.Domain.Constants;

namespace ShopCore.Domain.Entities;

public sealed class StockReservation
{
    private StockReservation() { }

    public StockReservation(Guid customerId, string idempotencyKey, string requestHash, IEnumerable<StockReservationItem> items, DateTime createdAt, DateTime expiresAt)
    {
        if (customerId == Guid.Empty)
            throw new ArgumentException("Customer ID is required.", nameof(customerId));
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            throw new ArgumentException("Idempotency key is required.", nameof(idempotencyKey));
        if (string.IsNullOrWhiteSpace(requestHash))
            throw new ArgumentException("Request hash is required.", nameof(requestHash));
        ArgumentNullException.ThrowIfNull(items);

        var reservationItems = items.ToList();
        if (reservationItems.Count == 0)
            throw new ArgumentException("A reservation must contain at least one item.", nameof(items));
        if (reservationItems.Select(item => item.ProductId).Distinct().Count() != reservationItems.Count)
            throw new ArgumentException("A reservation cannot contain duplicate products.", nameof(items));
        if (expiresAt <= createdAt)
            throw new ArgumentOutOfRangeException(nameof(expiresAt), "Expiration must be after creation.");

        Id = Guid.NewGuid();
        CustomerId = customerId;
        IdempotencyKey = idempotencyKey.Trim();
        RequestHash = requestHash;
        Status = StockReservationStatuses.Active;
        CreatedAt = createdAt;
        ExpiresAt = expiresAt;
        Items = reservationItems;
        Total = reservationItems.Sum(item => item.Subtotal);
    }

    public Guid Id { get; private set; }
    public Guid CustomerId { get; private set; }
    public string IdempotencyKey { get; private set; } = string.Empty;
    public string RequestHash { get; private set; } = string.Empty;
    public string Status { get; private set; } = string.Empty;
    public decimal Total { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public Guid? ConfirmedOrderId { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public User Customer { get; private set; } = null!;
    public Order? ConfirmedOrder { get; private set; }
    public ICollection<StockReservationItem> Items { get; private set; } = [];

    public void Confirm(Guid orderId)
    {
        if (Status != StockReservationStatuses.Active)
            throw new InvalidOperationException("Only an active reservation can be confirmed.");
        Status = StockReservationStatuses.Confirmed;
        ConfirmedOrderId = orderId;
    }

    public void Expire()
    {
        if (Status != StockReservationStatuses.Active)
            throw new InvalidOperationException("Only an active reservation can expire.");
        Status = StockReservationStatuses.Expired;
    }

    public void Cancel()
    {
        if (Status != StockReservationStatuses.Active)
            throw new InvalidOperationException("Only an active reservation can be cancelled.");
        Status = StockReservationStatuses.Cancelled;
    }
}

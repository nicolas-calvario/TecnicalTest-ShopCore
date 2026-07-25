namespace ShopCore.Application.Reservations;

public sealed record ReservationResult(
    Guid ReservationId,
    string Status,
    decimal Total,
    DateTime ExpiresAt,
    IReadOnlyCollection<ReservationItemResult> Items);

public sealed record ReservationItemResult(Guid ProductId, int Quantity, decimal UnitPrice);

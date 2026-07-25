namespace ShopCore.Application.Reservations;

public sealed record ReservationResult(
    Guid ReservationId,
    string Status,
    decimal Total,
    DateTime ExpiresAt,
    IReadOnlyCollection<ReservationItemResult> Items);

public sealed record ReservationItemResult(Guid ProductId, int Quantity, decimal UnitPrice);

public sealed record ReservationSummaryResult(
    Guid ReservationId,
    string Status,
    decimal Total,
    DateTime CreatedAt,
    DateTime ExpiresAt);

namespace ShopCore.Api.Contracts.Reservations;

public sealed record ReservationResponse(
    Guid ReservationId,
    string Status,
    decimal Total,
    DateTime ExpiresAt,
    IReadOnlyCollection<ReservationItemResponse> Items);

public sealed record ReservationItemResponse(Guid ProductId, int Quantity, decimal UnitPrice);

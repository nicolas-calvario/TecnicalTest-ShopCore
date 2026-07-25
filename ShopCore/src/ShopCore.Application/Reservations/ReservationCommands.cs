namespace ShopCore.Application.Reservations;

public sealed record CreateReservationCommand(
    Guid CustomerId,
    string IdempotencyKey,
    IReadOnlyCollection<CreateReservationItemCommand> Items);

public sealed record CreateReservationItemCommand(Guid ProductId, int Quantity);

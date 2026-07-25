namespace ShopCore.Application.Orders;

public sealed record CreateOrderCommand(Guid CustomerId, string IdempotencyKey, IReadOnlyCollection<CreateOrderItemCommand> Items);

public sealed record CreateOrderItemCommand(Guid ProductId, int Quantity);

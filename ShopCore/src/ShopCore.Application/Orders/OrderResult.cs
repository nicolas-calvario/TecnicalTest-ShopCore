namespace ShopCore.Application.Orders;

public sealed record OrderResult(Guid OrderId, string Status, decimal Total, IReadOnlyCollection<OrderItemResult> Items, bool IsReplay);

public sealed record OrderItemResult(Guid ProductId, int Quantity, decimal UnitPrice);

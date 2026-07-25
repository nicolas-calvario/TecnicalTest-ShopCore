namespace ShopCore.Application.Orders;

public sealed record OrderDetailsResult(Guid OrderId, string Status, decimal Total, IReadOnlyCollection<OrderItemResult> Items);

public sealed record OrderSummaryResult(Guid OrderId, string Status, decimal Total);

namespace ShopCore.Api.Contracts.Orders;

/// <summary>Detalle de una orden confirmada.</summary>
/// <param name="OrderId">Identificador de la orden.</param>
/// <param name="Status">Estado de la orden.</param>
/// <param name="Total">Total calculado por el servidor.</param>
/// <param name="Items">Líneas confirmadas.</param>
public sealed record OrderResponse(Guid OrderId, string Status, decimal Total, IReadOnlyCollection<OrderItemResponse> Items);

/// <summary>Línea confirmada con el precio capturado al crear la orden.</summary>
/// <param name="ProductId">Identificador del producto.</param>
/// <param name="Quantity">Cantidad comprada.</param>
/// <param name="UnitPrice">Precio unitario aplicado.</param>
public sealed record OrderItemResponse(Guid ProductId, int Quantity, decimal UnitPrice);

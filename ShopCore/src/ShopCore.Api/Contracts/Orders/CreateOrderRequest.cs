using System.ComponentModel.DataAnnotations;

namespace ShopCore.Api.Contracts.Orders;

/// <summary>Productos y cantidades solicitados para una nueva orden.</summary>
/// <param name="Items">Colección no vacía de productos.</param>
public sealed record CreateOrderRequest([Required, MinLength(1)] IReadOnlyCollection<CreateOrderItemRequest> Items);

/// <summary>Línea solicitada de una orden.</summary>
/// <param name="ProductId">Identificador del producto.</param>
/// <param name="Quantity">Cantidad positiva.</param>
public sealed record CreateOrderItemRequest([Required] Guid ProductId, [Range(1, int.MaxValue)] int Quantity);

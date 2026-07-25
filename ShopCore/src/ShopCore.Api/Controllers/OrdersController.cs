using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShopCore.Api.Contracts.Orders;
using ShopCore.Application.Common;
using ShopCore.Application.Orders;
using ShopCore.Application.Orders.Exceptions;
using Swashbuckle.AspNetCore.Annotations;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace ShopCore.Api.Controllers;

/// <summary>Expone creación idempotente y consultas autorizadas de órdenes.</summary>
/// <param name="orderService">Servicio de órdenes.</param>
[ApiController]
[Route("api/orders")]
[Authorize]
[SwaggerTag("Creación transaccional y consulta autorizada de órdenes.")]
public sealed class OrdersController(IOrderService orderService) : ControllerBase
{
    /// <summary>Crea y confirma una orden de forma transaccional.</summary>
    /// <param name="request">Productos y cantidades.</param>
    /// <param name="idempotencyKey">Clave que evita órdenes duplicadas.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Orden confirmada.</returns>
    [HttpPost]
    [Authorize(Policy = "Customer")]
    [SwaggerOperation(Summary = "Crear orden", Description = "Crea una orden de forma transaccional, calcula precios y total en el servidor y descuenta stock atómicamente. Requiere rol Customer y el header Idempotency-Key.")]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status428PreconditionRequired)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<OrderResponse>> Create(CreateOrderRequest request, [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            throw new IdempotencyKeyRequiredException();

        var items = request.Items.Select(item => new CreateOrderItemCommand(item.ProductId, item.Quantity)).ToArray();
        var command = new CreateOrderCommand(GetUserId(), idempotencyKey, items);
        var result = await orderService.CreateAsync(command, cancellationToken);
        var response = new OrderResponse(result.OrderId, result.Status, result.Total, result.Items.Select(MapItem).ToArray());
        return CreatedAtAction(nameof(GetById), new { id = result.OrderId }, response);
    }

    /// <summary>Consulta una orden autorizada.</summary>
    /// <param name="id">Identificador de la orden.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Detalle de la orden.</returns>
    [HttpGet("{id:guid}")]
    [SwaggerOperation(Summary = "Consultar orden por ID", Description = "Devuelve el detalle de una orden. Customer solo puede consultar sus propias órdenes; Admin puede consultar cualquier orden.")]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<OrderResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await orderService.GetByIdAsync(id, GetUserId(), User.IsInRole("Admin"), cancellationToken);
        return Ok(new OrderResponse(result.OrderId, result.Status, result.Total, result.Items.Select(MapItem).ToArray()));
    }

    /// <summary>Consulta órdenes visibles para el usuario.</summary>
    /// <param name="status">Estado opcional.</param>
    /// <param name="cursor">Cursor opaco de la página anterior.</param>
    /// <param name="limit">Elementos por página.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Órdenes y metadatos de paginación.</returns>
    [HttpGet]
    [SwaggerOperation(Summary = "Consultar órdenes", Description = "Devuelve órdenes paginadas y permite filtrar por estado. Customer recibe únicamente sus órdenes; Admin recibe todas.")]
    [ProducesResponseType<CursorPage<OrderSummaryResult>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CursorPage<OrderSummaryResult>>> GetOrders([FromQuery] string? status = null, [FromQuery] string? cursor = null, [FromQuery, Range(1, 100)] int limit = 20, CancellationToken cancellationToken = default)
    {
        return Ok(await orderService.GetOrdersAsync(GetUserId(), User.IsInRole("Admin"), status, cursor, limit, cancellationToken));
    }

    private Guid GetUserId()
    {
        return Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }

    private static OrderItemResponse MapItem(OrderItemResult item)
    {
        return new OrderItemResponse(item.ProductId, item.Quantity, item.UnitPrice);
    }
}

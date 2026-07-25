using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShopCore.Api.Contracts.Orders;
using ShopCore.Api.Contracts.Reservations;
using ShopCore.Application.Common;
using ShopCore.Application.Orders.Exceptions;
using ShopCore.Application.Reservations;
using Swashbuckle.AspNetCore.Annotations;
using System.Security.Claims;

namespace ShopCore.Api.Controllers;

[ApiController]
[Route("api/order-reservations")]
[Authorize(Policy = "Customer")]
[SwaggerTag("Reservas temporales de inventario para clientes.")]
public sealed class StockReservationsController(IStockReservationService reservationService) : ControllerBase
{
    [HttpGet]
    [SwaggerOperation(Summary = "Consultar reservaciones", Description = "Devuelve únicamente las reservaciones del Customer autenticado, con filtro opcional por estado y paginación por cursor.")]
    [ProducesResponseType<CursorPage<ReservationSummaryResult>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CursorPage<ReservationSummaryResult>>> GetReservations(
        [FromQuery] string? status = null,
        [FromQuery] string? cursor = null,
        [FromQuery, System.ComponentModel.DataAnnotations.Range(1, 100)] int limit = 20,
        CancellationToken cancellationToken = default)
        => Ok(await reservationService.GetByCustomerAsync(GetUserId(), status, cursor, limit, cancellationToken));

    [HttpPost]
    [SwaggerOperation(Summary = "Reservar stock", Description = "Reserva inventario durante 15 minutos. Requiere Idempotency-Key.")]
    [ProducesResponseType<ReservationResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status428PreconditionRequired)]
    public async Task<ActionResult<ReservationResponse>> Create(
        CreateReservationRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            throw new IdempotencyKeyRequiredException();
        var command = new CreateReservationCommand(GetUserId(), idempotencyKey,
            request.Items.Select(item => new CreateReservationItemCommand(item.ProductId, item.Quantity)).ToArray());
        var result = await reservationService.CreateAsync(command, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = result.ReservationId }, Map(result));
    }

    [HttpGet("{id:guid}")]
    [SwaggerOperation(Summary = "Consultar reserva")]
    public async Task<ActionResult<ReservationResponse>> GetById(Guid id, CancellationToken cancellationToken)
        => Ok(Map(await reservationService.GetAsync(id, GetUserId(), cancellationToken)));

    [HttpPost("{id:guid}/confirm")]
    [SwaggerOperation(Summary = "Confirmar reserva", Description = "Convierte una reserva activa en una orden sin descontar stock nuevamente. Requiere Idempotency-Key.")]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<OrderResponse>> Confirm(
        Guid id,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            throw new IdempotencyKeyRequiredException();
        var result = await reservationService.ConfirmAsync(id, GetUserId(), idempotencyKey, cancellationToken);
        var response = new OrderResponse(result.OrderId, result.Status, result.Total,
            result.Items.Select(item => new OrderItemResponse(item.ProductId, item.Quantity, item.UnitPrice)).ToArray());
        return StatusCode(StatusCodes.Status201Created, response);
    }

    [HttpDelete("{id:guid}")]
    [SwaggerOperation(Summary = "Cancelar reserva", Description = "Cancela una reserva activa y devuelve el inventario.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        await reservationService.CancelAsync(id, GetUserId(), cancellationToken);
        return NoContent();
    }

    private Guid GetUserId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private static ReservationResponse Map(ReservationResult result)
        => new(result.ReservationId, result.Status, result.Total, result.ExpiresAt,
            result.Items.Select(item => new ReservationItemResponse(item.ProductId, item.Quantity, item.UnitPrice)).ToArray());
}

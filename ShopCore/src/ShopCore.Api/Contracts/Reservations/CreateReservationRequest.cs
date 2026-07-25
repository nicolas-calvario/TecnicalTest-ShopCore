using System.ComponentModel.DataAnnotations;

namespace ShopCore.Api.Contracts.Reservations;

public sealed record CreateReservationRequest(
    [Required, MinLength(1)] IReadOnlyCollection<CreateReservationItemRequest> Items);

public sealed record CreateReservationItemRequest(
    [Required] Guid ProductId,
    [Range(1, int.MaxValue)] int Quantity);

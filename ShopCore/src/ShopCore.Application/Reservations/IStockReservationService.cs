using ShopCore.Application.Orders;

namespace ShopCore.Application.Reservations;

public interface IStockReservationService
{
    Task<ReservationResult> CreateAsync(CreateReservationCommand command, CancellationToken cancellationToken = default);
    Task<ReservationResult> GetAsync(Guid reservationId, Guid customerId, CancellationToken cancellationToken = default);
    Task<OrderResult> ConfirmAsync(Guid reservationId, Guid customerId, string idempotencyKey, CancellationToken cancellationToken = default);
    Task CancelAsync(Guid reservationId, Guid customerId, CancellationToken cancellationToken = default);
    Task<int> ExpireDueAsync(int batchSize, CancellationToken cancellationToken = default);
}

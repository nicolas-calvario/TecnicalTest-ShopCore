using ShopCore.Application.Common;

namespace ShopCore.Application.Orders;

public interface IOrderService
{
    Task<OrderResult> CreateAsync(CreateOrderCommand command, CancellationToken cancellationToken = default);
    Task<OrderDetailsResult> GetByIdAsync(Guid orderId, Guid requesterId, bool isAdmin, CancellationToken cancellationToken = default);
    Task<CursorPage<OrderSummaryResult>> GetOrdersAsync(Guid requesterId, bool isAdmin, string? status, string? cursor, int limit, CancellationToken cancellationToken = default);
}

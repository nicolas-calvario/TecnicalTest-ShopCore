using ShopCore.Domain.Entities;
using System.Text.Json;

namespace ShopCore.Infrastructure.Orders;

internal static class OrderConfirmedEventFactory
{
    public static OutboxMessage Create(Order order)
    {
        var eventId = Guid.NewGuid();
        var payload = JsonSerializer.Serialize(new
        {
            eventId,
            eventType = "order.confirmed",
            occurredAt = order.CreatedAt,
            orderId = order.Id,
            customerId = order.CustomerId,
            status = order.Status,
            total = order.Total,
            items = order.Items.Select(item => new { item.ProductId, item.Quantity, item.UnitPrice })
        });
        return new OutboxMessage(eventId, "order.confirmed", order.Id, payload, order.CreatedAt);
    }
}

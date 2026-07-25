namespace ShopCore.Application.Orders.Exceptions;

public sealed class InsufficientStockException(Guid productId, int available) : Exception("Insufficient stock.")
{
    public Guid ProductId { get; } = productId;
    public int Available { get; } = available;
}

namespace ShopCore.Application.Orders.Exceptions;

public sealed class IdempotencyRequestInProgressException() : Exception("A request with the same idempotency key is currently being processed.");

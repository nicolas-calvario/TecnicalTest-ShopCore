namespace ShopCore.Application.Orders.Exceptions;

public sealed class IdempotencyKeyRequiredException() : Exception("The Idempotency-Key header is required.");

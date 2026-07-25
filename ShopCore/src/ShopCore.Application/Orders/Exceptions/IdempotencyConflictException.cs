namespace ShopCore.Application.Orders.Exceptions;

public sealed class IdempotencyConflictException() : Exception("The idempotency key was already used with a different request.");

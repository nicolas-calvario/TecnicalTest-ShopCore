namespace ShopCore.Application.Orders.Exceptions;

public sealed class OrderValidationException(string message) : Exception(message);

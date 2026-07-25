namespace ShopCore.Application.Orders.Exceptions;

public sealed class OrderAccessDeniedException() : Exception("The customer cannot access this order.");

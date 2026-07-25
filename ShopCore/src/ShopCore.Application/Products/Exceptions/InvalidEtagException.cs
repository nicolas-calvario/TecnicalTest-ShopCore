namespace ShopCore.Application.Products.Exceptions;

public sealed class InvalidEtagException() : Exception("The If-Match header is not a valid ETag.");

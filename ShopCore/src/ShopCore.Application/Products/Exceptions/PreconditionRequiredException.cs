namespace ShopCore.Application.Products.Exceptions;

public sealed class PreconditionRequiredException() : Exception("The If-Match header is required.");

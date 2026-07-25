namespace ShopCore.Application.Products.Exceptions;

public sealed class PreconditionFailedException() : Exception("The product was modified by another request.");

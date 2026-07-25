namespace ShopCore.Application.Products.Exceptions;

public sealed class ProductInUseException() : Exception("The product cannot be deleted because it is referenced by an order.");

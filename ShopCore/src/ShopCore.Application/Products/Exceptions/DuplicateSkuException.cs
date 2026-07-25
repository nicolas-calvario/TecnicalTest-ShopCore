namespace ShopCore.Application.Products.Exceptions;

public sealed class DuplicateSkuException() : Exception("The SKU is already registered.");

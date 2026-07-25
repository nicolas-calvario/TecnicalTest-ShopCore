namespace ShopCore.Application.Products;

public sealed record ProductResult(Guid Id, string Sku, string Name, decimal Price, int Stock, string Category, string Etag);

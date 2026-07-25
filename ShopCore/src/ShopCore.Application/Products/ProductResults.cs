namespace ShopCore.Application.Products;

public sealed record ProductCatalogItem(Guid Id, string Sku, string Name, decimal Price, int Stock, string Category);

public sealed record CreatedProductResult(Guid Id, string Sku, int Stock, string Etag);

public sealed record StockResult(Guid Id, int Stock);

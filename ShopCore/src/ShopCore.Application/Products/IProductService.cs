using ShopCore.Application.Common;

namespace ShopCore.Application.Products;

public interface IProductService
{
    Task<CursorPage<ProductCatalogItem>> GetCatalogAsync(string? category, string? cursor, int limit, CancellationToken cancellationToken = default);
    Task<CreatedProductResult> CreateAsync(string sku, string name, decimal price, int stock, string category, CancellationToken cancellationToken = default);
    Task<ProductResult> GetAsync(Guid productId, CancellationToken cancellationToken = default);
    Task<ProductResult> UpdateAsync(Guid productId, decimal price, int stock, string? ifMatch, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid productId, CancellationToken cancellationToken = default);
    Task<StockResult> AdjustStockAsync(Guid productId, int stock, CancellationToken cancellationToken = default);
}

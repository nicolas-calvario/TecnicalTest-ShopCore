using ShopCore.Application.Common;

namespace ShopCore.Application.Products;

public interface IProductService : IProductConcurrencyService
{
    Task<PagedResult<ProductCatalogItem>> GetCatalogAsync(string? category, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<CreatedProductResult> CreateAsync(string sku, string name, decimal price, int stock, string category, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid productId, CancellationToken cancellationToken = default);
    Task<StockResult> AdjustStockAsync(Guid productId, int stock, CancellationToken cancellationToken = default);
}

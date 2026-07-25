namespace ShopCore.Application.Products;

public interface IProductConcurrencyService
{
    Task<ProductResult> GetAsync(Guid productId, CancellationToken cancellationToken = default);
    Task<ProductResult> UpdateAsync(Guid productId, decimal price, int stock, string? ifMatch, CancellationToken cancellationToken = default);
}

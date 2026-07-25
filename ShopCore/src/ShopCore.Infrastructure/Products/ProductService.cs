using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using ShopCore.Application.Common;
using ShopCore.Application.Products;
using ShopCore.Application.Products.Exceptions;
using ShopCore.Domain.Entities;
using ShopCore.Infrastructure.Persistence;

namespace ShopCore.Infrastructure.Products;

internal sealed class ProductService(ShopCoreDbContext dbContext) : IProductService
{
    public async Task<PagedResult<ProductCatalogItem>> GetCatalogAsync(string? category, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = dbContext.Products.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(product => product.Category == category.Trim());

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query.OrderBy(product => product.Name).ThenBy(product => product.Id).Skip((page - 1) * pageSize).Take(pageSize).Select(product => new ProductCatalogItem(product.Id, product.Sku, product.Name, product.Price, product.Stock, product.Category)).ToArrayAsync(cancellationToken);
        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);
        return new PagedResult<ProductCatalogItem>(items, page, pageSize, totalCount, totalPages);
    }

    public async Task<CreatedProductResult> CreateAsync(string sku, string name, decimal price, int stock, string category, CancellationToken cancellationToken = default)
    {
        var product = new Product(sku, name, price, stock, category);
        dbContext.Products.Add(product);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw new DuplicateSkuException();
        }

        return new CreatedProductResult(product.Id, product.Sku, product.Stock, ProductEtag.Format(product.RowVersion));
    }

    public async Task<ProductResult> GetAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        var product = await dbContext.Products.AsNoTracking().SingleOrDefaultAsync(item => item.Id == productId, cancellationToken);
        if (product is null)
            throw new ProductNotFoundException(productId);

        return Map(product);
    }

    public async Task<ProductResult> UpdateAsync(Guid productId, decimal price, int stock, string? ifMatch, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(ifMatch))
            throw new PreconditionRequiredException();

        var expectedRowVersion = ProductEtag.Parse(ifMatch);
        var product = await dbContext.Products.SingleOrDefaultAsync(item => item.Id == productId, cancellationToken);
        if (product is null)
            throw new ProductNotFoundException(productId);
        if (!product.RowVersion.SequenceEqual(expectedRowVersion))
            throw new PreconditionFailedException();

        product.Update(price, stock);
        dbContext.Entry(product).Property(item => item.RowVersion).OriginalValue = expectedRowVersion;

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new PreconditionFailedException();
        }

        return Map(product);
    }

    public async Task DeleteAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        var product = await dbContext.Products.SingleOrDefaultAsync(item => item.Id == productId, cancellationToken);
        if (product is null)
            throw new ProductNotFoundException(productId);

        dbContext.Products.Remove(product);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 })
        {
            throw new ProductInUseException();
        }
    }

    public async Task<StockResult> AdjustStockAsync(Guid productId, int stock, CancellationToken cancellationToken = default)
    {
        var product = await dbContext.Products.SingleOrDefaultAsync(item => item.Id == productId, cancellationToken);
        if (product is null)
            throw new ProductNotFoundException(productId);

        product.AdjustStock(stock);
        await dbContext.SaveChangesAsync(cancellationToken);
        return new StockResult(product.Id, product.Stock);
    }

    private static ProductResult Map(Product product)
    {
        return new ProductResult(product.Id, product.Sku, product.Name, product.Price, product.Stock, product.Category, ProductEtag.Format(product.RowVersion));
    }
}

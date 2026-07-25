using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using ShopCore.Application.Common;
using ShopCore.Application.Products;
using ShopCore.Application.Products.Exceptions;
using ShopCore.Domain.Entities;
using ShopCore.Infrastructure.Pagination;
using ShopCore.Infrastructure.Persistence;

namespace ShopCore.Infrastructure.Products;

internal sealed class ProductService(ShopCoreDbContext dbContext) : IProductService
{
    public async Task<CursorPage<ProductCatalogItem>> GetCatalogAsync(string? category, string? cursor, int limit, CancellationToken cancellationToken = default)
    {
        var normalizedCategory = string.IsNullOrWhiteSpace(category) ? null : category.Trim();
        var query = dbContext.Products.AsNoTracking();
        if (normalizedCategory is not null)
            query = query.Where(product => product.Category == normalizedCategory);

        if (!string.IsNullOrWhiteSpace(cursor))
        {
            var decoded = CursorCodec.Decode<ProductCursor>(cursor);
            if (!string.Equals(decoded.Category, normalizedCategory, StringComparison.Ordinal))
                throw new InvalidCursorException();
            query = query.Where(product => string.Compare(product.Name, decoded.Name) > 0 || product.Name == decoded.Name && product.Id.CompareTo(decoded.Id) > 0);
        }

        var rows = await query.OrderBy(product => product.Name).ThenBy(product => product.Id).Take(limit + 1)
            .Select(product => new ProductCatalogItem(product.Id, product.Sku, product.Name, product.Price, product.Stock, product.Category))
            .ToArrayAsync(cancellationToken);
        var hasMore = rows.Length > limit;
        var items = rows.Take(limit).ToArray();
        var last = items.LastOrDefault();
        var nextCursor = hasMore && last is not null ? CursorCodec.Encode(new ProductCursor(last.Name, last.Id, normalizedCategory)) : null;
        return new CursorPage<ProductCatalogItem>(items, nextCursor, hasMore);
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

    private sealed record ProductCursor(string Name, Guid Id, string? Category);
}

using Microsoft.EntityFrameworkCore;
using ShopCore.Application.Common;
using ShopCore.Application.Orders;
using ShopCore.Application.Orders.Exceptions;
using ShopCore.Domain.Constants;
using ShopCore.Domain.Entities;
using ShopCore.Infrastructure.Pagination;
using ShopCore.Infrastructure.Persistence;
using System.Data;
using System.Text.Json;

namespace ShopCore.Infrastructure.Orders;

internal sealed class OrderService(ShopCoreDbContext dbContext) : IOrderService
{
    public async Task<OrderResult> CreateAsync(CreateOrderCommand command, CancellationToken cancellationToken = default)
    {
        Validate(command);
        var requestHash = OrderRequestHasher.Compute(command.Items);

        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var existingRequest = await FindAndLockIdempotencyRequestAsync(command.CustomerId, command.IdempotencyKey, cancellationToken);

        if (existingRequest is not null)
        {
            var replay = ResolveExistingRequest(existingRequest, requestHash);
            await transaction.CommitAsync(cancellationToken);
            return replay;
        }

        var idempotencyRequest = new IdempotencyRequest(command.CustomerId, command.IdempotencyKey, requestHash);
        dbContext.IdempotencyRequests.Add(idempotencyRequest);

        var productIds = command.Items.Select(item => item.ProductId).ToArray();
        var products = await dbContext.Products.AsNoTracking().Where(product => productIds.Contains(product.Id)).ToDictionaryAsync(product => product.Id, cancellationToken);

        foreach (var productId in productIds.Where(productId => !products.ContainsKey(productId)))
            throw new ProductNotFoundException(productId);

        foreach (var item in command.Items.OrderBy(item => item.ProductId))
            await DecreaseStockAsync(item.ProductId, item.Quantity, cancellationToken);

        var orderItems = command.Items.Select(item => new OrderItem(item.ProductId, item.Quantity, products[item.ProductId].Price)).ToArray();
        var order = new Order(command.CustomerId, orderItems);
        var result = Map(order, false);
        var responseBody = JsonSerializer.Serialize(result);

        dbContext.Orders.Add(order);
        dbContext.OutboxMessages.Add(OrderConfirmedEventFactory.Create(order));
        idempotencyRequest.Complete(order.Id, responseBody);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return result;
    }

    public async Task<OrderDetailsResult> GetByIdAsync(Guid orderId, Guid requesterId, bool isAdmin, CancellationToken cancellationToken = default)
    {
        var order = await dbContext.Orders.AsNoTracking().Include(item => item.Items).SingleOrDefaultAsync(item => item.Id == orderId, cancellationToken);
        if (order is null)
            throw new OrderNotFoundException(orderId);
        if (!isAdmin && order.CustomerId != requesterId)
            throw new OrderAccessDeniedException();

        var items = order.Items.Select(item => new OrderItemResult(item.ProductId, item.Quantity, item.UnitPrice)).ToArray();
        return new OrderDetailsResult(order.Id, order.Status, order.Total, items);
    }

    public async Task<CursorPage<OrderSummaryResult>> GetOrdersAsync(Guid requesterId, bool isAdmin, string? status, string? cursor, int limit, CancellationToken cancellationToken = default)
    {
        var normalizedStatus = string.IsNullOrWhiteSpace(status) ? null : status.Trim();
        var query = dbContext.Orders.AsNoTracking();
        if (!isAdmin)
            query = query.Where(order => order.CustomerId == requesterId);
        if (normalizedStatus is not null)
            query = query.Where(order => order.Status == normalizedStatus);

        if (!string.IsNullOrWhiteSpace(cursor))
        {
            var decoded = CursorCodec.Decode<OrderCursor>(cursor);
            if (decoded.RequesterId != requesterId || decoded.IsAdmin != isAdmin || !string.Equals(decoded.Status, normalizedStatus, StringComparison.Ordinal))
                throw new InvalidCursorException();
            query = query.Where(order => order.CreatedAt < decoded.CreatedAt || order.CreatedAt == decoded.CreatedAt && order.Id.CompareTo(decoded.Id) < 0);
        }

        var rows = await query.OrderByDescending(order => order.CreatedAt).ThenByDescending(order => order.Id).Take(limit + 1)
            .Select(order => new OrderCursorRow(order.Id, order.Status, order.Total, order.CreatedAt))
            .ToArrayAsync(cancellationToken);
        var hasMore = rows.Length > limit;
        var selected = rows.Take(limit).ToArray();
        var items = selected.Select(order => new OrderSummaryResult(order.Id, order.Status, order.Total)).ToArray();
        var last = selected.LastOrDefault();
        var nextCursor = hasMore && last is not null
            ? CursorCodec.Encode(new OrderCursor(last.CreatedAt, last.Id, normalizedStatus, requesterId, isAdmin))
            : null;
        return new CursorPage<OrderSummaryResult>(items, nextCursor, hasMore);
    }

    private async Task<IdempotencyRequest?> FindAndLockIdempotencyRequestAsync(Guid userId, string idempotencyKey, CancellationToken cancellationToken)
    {
        return await dbContext.IdempotencyRequests.FromSqlInterpolated($"SELECT * FROM dbo.IdempotencyRequests WITH (UPDLOCK, HOLDLOCK) WHERE UserId = {userId} AND IdempotencyKey = {idempotencyKey}").SingleOrDefaultAsync(cancellationToken);
    }

    private async Task DecreaseStockAsync(Guid productId, int quantity, CancellationToken cancellationToken)
    {
        var affectedRows = await dbContext.Database.ExecuteSqlInterpolatedAsync($"UPDATE dbo.Products SET Stock = Stock - {quantity} WHERE Id = {productId} AND Stock >= {quantity}", cancellationToken);
        if (affectedRows == 1)
            return;

        var available = await dbContext.Products.AsNoTracking().Where(product => product.Id == productId).Select(product => product.Stock).SingleAsync(cancellationToken);
        throw new InsufficientStockException(productId, available);
    }

    private static OrderResult ResolveExistingRequest(IdempotencyRequest request, string requestHash)
    {
        if (!string.Equals(request.RequestHash, requestHash, StringComparison.Ordinal))
            throw new IdempotencyConflictException();
        if (request.Status != IdempotencyStatuses.Completed || string.IsNullOrWhiteSpace(request.ResponseBody))
            throw new IdempotencyRequestInProgressException();

        var result = JsonSerializer.Deserialize<OrderResult>(request.ResponseBody) ?? throw new InvalidOperationException("The stored idempotent response is invalid.");
        return result with { IsReplay = true };
    }

    private static OrderResult Map(Order order, bool isReplay)
    {
        var items = order.Items.Select(item => new OrderItemResult(item.ProductId, item.Quantity, item.UnitPrice)).ToArray();
        return new OrderResult(order.Id, order.Status, order.Total, items, isReplay);
    }

    private static void Validate(CreateOrderCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (command.CustomerId == Guid.Empty)
            throw new OrderValidationException("Customer ID is required.");
        if (string.IsNullOrWhiteSpace(command.IdempotencyKey))
            throw new OrderValidationException("Idempotency-Key is required.");
        if (command.IdempotencyKey.Length > 100)
            throw new OrderValidationException("Idempotency-Key cannot exceed 100 characters.");
        if (command.Items is null || command.Items.Count == 0)
            throw new OrderValidationException("An order must contain at least one item.");
        if (command.Items.Any(item => item.ProductId == Guid.Empty))
            throw new OrderValidationException("Product ID is required.");
        if (command.Items.Any(item => item.Quantity <= 0))
            throw new OrderValidationException("Quantity must be greater than zero.");
        if (command.Items.Select(item => item.ProductId).Distinct().Count() != command.Items.Count)
            throw new OrderValidationException("An order cannot contain duplicate products.");
    }

    private sealed record OrderCursor(DateTime CreatedAt, Guid Id, string? Status, Guid RequesterId, bool IsAdmin);
    private sealed record OrderCursorRow(Guid Id, string Status, decimal Total, DateTime CreatedAt);
}

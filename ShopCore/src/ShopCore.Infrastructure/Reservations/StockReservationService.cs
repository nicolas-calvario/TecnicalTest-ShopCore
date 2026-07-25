using Microsoft.EntityFrameworkCore;
using ShopCore.Application.Common;
using ShopCore.Application.Orders;
using ShopCore.Application.Orders.Exceptions;
using ShopCore.Application.Reservations;
using ShopCore.Application.Reservations.Exceptions;
using ShopCore.Domain.Constants;
using ShopCore.Domain.Entities;
using ShopCore.Infrastructure.Orders;
using ShopCore.Infrastructure.Pagination;
using ShopCore.Infrastructure.Persistence;
using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace ShopCore.Infrastructure.Reservations;

internal sealed class StockReservationService(ShopCoreDbContext dbContext) : IStockReservationService
{
    private static readonly TimeSpan ReservationLifetime = TimeSpan.FromMinutes(15);

    public async Task<ReservationResult> CreateAsync(CreateReservationCommand command, CancellationToken cancellationToken = default)
    {
        Validate(command);
        var requestHash = ComputeHash(command.Items);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var existing = await dbContext.StockReservations
            .FromSqlInterpolated($"SELECT * FROM dbo.StockReservations WITH (UPDLOCK, HOLDLOCK) WHERE CustomerId = {command.CustomerId} AND IdempotencyKey = {command.IdempotencyKey}")
            .SingleOrDefaultAsync(cancellationToken);
        if (existing is not null)
        {
            if (!string.Equals(existing.RequestHash, requestHash, StringComparison.Ordinal))
                throw new ReservationConflictException("The idempotency key was already used with a different reservation.");
            await dbContext.Entry(existing).Collection(item => item.Items).LoadAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Map(existing);
        }

        var productIds = command.Items.Select(item => item.ProductId).ToArray();
        var products = await dbContext.Products.AsNoTracking().Where(product => productIds.Contains(product.Id))
            .ToDictionaryAsync(product => product.Id, cancellationToken);
        foreach (var productId in productIds.Where(productId => !products.ContainsKey(productId)))
            throw new ProductNotFoundException(productId);
        foreach (var item in command.Items.OrderBy(item => item.ProductId))
            await DecreaseStockAsync(item.ProductId, item.Quantity, cancellationToken);

        var now = DateTime.UtcNow;
        var items = command.Items.Select(item => new StockReservationItem(item.ProductId, item.Quantity, products[item.ProductId].Price)).ToArray();
        var reservation = new StockReservation(command.CustomerId, command.IdempotencyKey, requestHash, items, now, now.Add(ReservationLifetime));
        dbContext.StockReservations.Add(reservation);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Map(reservation);
    }

    public async Task<ReservationResult> GetAsync(Guid reservationId, Guid customerId, CancellationToken cancellationToken = default)
    {
        var reservation = await dbContext.StockReservations.AsNoTracking().Include(item => item.Items)
            .SingleOrDefaultAsync(item => item.Id == reservationId, cancellationToken)
            ?? throw new ReservationNotFoundException(reservationId);
        EnsureOwner(reservation, customerId);
        return Map(reservation);
    }

    public async Task<CursorPage<ReservationSummaryResult>> GetByCustomerAsync(
        Guid customerId,
        string? status,
        string? cursor,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var normalizedStatus = string.IsNullOrWhiteSpace(status) ? null : status.Trim();
        var query = dbContext.StockReservations.AsNoTracking()
            .Where(reservation => reservation.CustomerId == customerId);
        if (normalizedStatus is not null)
            query = query.Where(reservation => reservation.Status == normalizedStatus);

        if (!string.IsNullOrWhiteSpace(cursor))
        {
            var decoded = CursorCodec.Decode<ReservationCursor>(cursor);
            if (decoded.CustomerId != customerId || !string.Equals(decoded.Status, normalizedStatus, StringComparison.Ordinal))
                throw new InvalidCursorException();
            query = query.Where(reservation =>
                reservation.CreatedAt < decoded.CreatedAt ||
                reservation.CreatedAt == decoded.CreatedAt && reservation.Id.CompareTo(decoded.Id) < 0);
        }

        var rows = await query.OrderByDescending(reservation => reservation.CreatedAt)
            .ThenByDescending(reservation => reservation.Id)
            .Take(limit + 1)
            .Select(reservation => new ReservationSummaryResult(
                reservation.Id,
                reservation.Status,
                reservation.Total,
                reservation.CreatedAt,
                reservation.ExpiresAt))
            .ToArrayAsync(cancellationToken);
        var hasMore = rows.Length > limit;
        var items = rows.Take(limit).ToArray();
        var last = items.LastOrDefault();
        var nextCursor = hasMore && last is not null
            ? CursorCodec.Encode(new ReservationCursor(last.CreatedAt, last.ReservationId, customerId, normalizedStatus))
            : null;
        return new CursorPage<ReservationSummaryResult>(items, nextCursor, hasMore);
    }

    public async Task<OrderResult> ConfirmAsync(Guid reservationId, Guid customerId, string idempotencyKey, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            throw new IdempotencyKeyRequiredException();
        if (idempotencyKey.Length > 100)
            throw new ReservationValidationException("Idempotency-Key cannot exceed 100 characters.");

        var requestHash = Convert.ToHexString(SHA256.HashData(reservationId.ToByteArray()));
        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var existingRequest = await dbContext.IdempotencyRequests
            .FromSqlInterpolated($"SELECT * FROM dbo.IdempotencyRequests WITH (UPDLOCK, HOLDLOCK) WHERE UserId = {customerId} AND IdempotencyKey = {idempotencyKey}")
            .SingleOrDefaultAsync(cancellationToken);
        if (existingRequest is not null)
        {
            if (!string.Equals(existingRequest.RequestHash, requestHash, StringComparison.Ordinal))
                throw new IdempotencyConflictException();
            if (existingRequest.Status != IdempotencyStatuses.Completed || string.IsNullOrWhiteSpace(existingRequest.ResponseBody))
                throw new IdempotencyRequestInProgressException();
            var replay = JsonSerializer.Deserialize<OrderResult>(existingRequest.ResponseBody)
                ?? throw new InvalidOperationException("The stored idempotent response is invalid.");
            await transaction.CommitAsync(cancellationToken);
            return replay with { IsReplay = true };
        }

        var reservation = await dbContext.StockReservations
            .FromSqlInterpolated($"SELECT * FROM dbo.StockReservations WITH (UPDLOCK, HOLDLOCK) WHERE Id = {reservationId}")
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new ReservationNotFoundException(reservationId);
        EnsureOwner(reservation, customerId);
        await dbContext.Entry(reservation).Collection(item => item.Items).LoadAsync(cancellationToken);

        if (reservation.Status == StockReservationStatuses.Confirmed && reservation.ConfirmedOrderId is Guid confirmedOrderId)
        {
            var confirmed = await dbContext.Orders.AsNoTracking().Include(item => item.Items)
                .SingleAsync(item => item.Id == confirmedOrderId, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return MapOrder(confirmed, true);
        }
        if (reservation.Status != StockReservationStatuses.Active)
            throw new ReservationConflictException($"Reservation is {reservation.Status}.");
        if (reservation.ExpiresAt <= DateTime.UtcNow)
        {
            await ReleaseStockAsync(reservation.Items, cancellationToken);
            reservation.Expire();
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            throw new ReservationExpiredException();
        }

        var orderItems = reservation.Items.Select(item => new OrderItem(item.ProductId, item.Quantity, item.UnitPrice)).ToArray();
        var order = new Order(customerId, orderItems);
        var result = MapOrder(order, false);
        var idempotencyRequest = new IdempotencyRequest(customerId, idempotencyKey, requestHash);
        idempotencyRequest.Complete(order.Id, JsonSerializer.Serialize(result));
        reservation.Confirm(order.Id);
        dbContext.Orders.Add(order);
        dbContext.IdempotencyRequests.Add(idempotencyRequest);
        dbContext.OutboxMessages.Add(OrderConfirmedEventFactory.Create(order));
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public async Task CancelAsync(Guid reservationId, Guid customerId, CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var reservation = await dbContext.StockReservations
            .FromSqlInterpolated($"SELECT * FROM dbo.StockReservations WITH (UPDLOCK, HOLDLOCK) WHERE Id = {reservationId}")
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new ReservationNotFoundException(reservationId);
        EnsureOwner(reservation, customerId);
        await dbContext.Entry(reservation).Collection(item => item.Items).LoadAsync(cancellationToken);
        if (reservation.Status != StockReservationStatuses.Active)
            throw new ReservationConflictException($"Reservation is {reservation.Status}.");
        await ReleaseStockAsync(reservation.Items, cancellationToken);
        reservation.Cancel();
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<int> ExpireDueAsync(int batchSize, CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
        var now = DateTime.UtcNow;
        var reservations = await dbContext.StockReservations
            .FromSqlInterpolated($"SELECT TOP ({batchSize}) * FROM dbo.StockReservations WITH (UPDLOCK, READPAST, ROWLOCK) WHERE Status = N'Active' AND ExpiresAt <= {now} ORDER BY ExpiresAt")
            .ToArrayAsync(cancellationToken);
        foreach (var reservation in reservations)
        {
            await dbContext.Entry(reservation).Collection(item => item.Items).LoadAsync(cancellationToken);
            await ReleaseStockAsync(reservation.Items, cancellationToken);
            reservation.Expire();
        }
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return reservations.Length;
    }

    private async Task DecreaseStockAsync(Guid productId, int quantity, CancellationToken cancellationToken)
    {
        var affected = await dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE dbo.Products SET Stock = Stock - {quantity} WHERE Id = {productId} AND Stock >= {quantity}", cancellationToken);
        if (affected == 1)
            return;
        var available = await dbContext.Products.AsNoTracking().Where(item => item.Id == productId)
            .Select(item => item.Stock).SingleAsync(cancellationToken);
        throw new InsufficientStockException(productId, available);
    }

    private async Task ReleaseStockAsync(IEnumerable<StockReservationItem> items, CancellationToken cancellationToken)
    {
        foreach (var item in items.OrderBy(item => item.ProductId))
            await dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE dbo.Products SET Stock = Stock + {item.Quantity} WHERE Id = {item.ProductId}", cancellationToken);
    }

    private static void EnsureOwner(StockReservation reservation, Guid customerId)
    {
        if (reservation.CustomerId != customerId)
            throw new ReservationAccessDeniedException();
    }

    private static ReservationResult Map(StockReservation reservation)
        => new(reservation.Id, reservation.Status, reservation.Total, reservation.ExpiresAt,
            reservation.Items.Select(item => new ReservationItemResult(item.ProductId, item.Quantity, item.UnitPrice)).ToArray());

    private static OrderResult MapOrder(Order order, bool replay)
        => new(order.Id, order.Status, order.Total,
            order.Items.Select(item => new OrderItemResult(item.ProductId, item.Quantity, item.UnitPrice)).ToArray(), replay);

    private static string ComputeHash(IEnumerable<CreateReservationItemCommand> items)
    {
        var canonical = string.Join('|', items.OrderBy(item => item.ProductId).Select(item => $"{item.ProductId:N}:{item.Quantity}"));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
    }

    private static void Validate(CreateReservationCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (command.CustomerId == Guid.Empty)
            throw new ReservationValidationException("Customer ID is required.");
        if (string.IsNullOrWhiteSpace(command.IdempotencyKey))
            throw new IdempotencyKeyRequiredException();
        if (command.IdempotencyKey.Length > 100)
            throw new ReservationValidationException("Idempotency-Key cannot exceed 100 characters.");
        if (command.Items is null || command.Items.Count == 0)
            throw new ReservationValidationException("A reservation must contain at least one item.");
        if (command.Items.Any(item => item.ProductId == Guid.Empty || item.Quantity <= 0))
            throw new ReservationValidationException("Every item needs a product ID and a positive quantity.");
        if (command.Items.Select(item => item.ProductId).Distinct().Count() != command.Items.Count)
            throw new ReservationValidationException("A reservation cannot contain duplicate products.");
    }

    private sealed record ReservationCursor(DateTime CreatedAt, Guid Id, Guid CustomerId, string? Status);
}

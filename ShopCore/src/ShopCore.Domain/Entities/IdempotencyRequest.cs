using ShopCore.Domain.Constants;

namespace ShopCore.Domain.Entities;

public sealed class IdempotencyRequest
{
    private IdempotencyRequest()
    {
    }

    public IdempotencyRequest(Guid userId, string idempotencyKey, string requestHash)
    {
        if (userId == Guid.Empty)
            throw new ArgumentException("User ID is required.", nameof(userId));
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            throw new ArgumentException("Idempotency key is required.", nameof(idempotencyKey));
        if (string.IsNullOrWhiteSpace(requestHash))
            throw new ArgumentException("Request hash is required.", nameof(requestHash));

        Id = Guid.NewGuid();
        UserId = userId;
        IdempotencyKey = idempotencyKey.Trim();
        RequestHash = requestHash;
        Status = IdempotencyStatuses.Processing;
    }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string IdempotencyKey { get; private set; } = string.Empty;
    public string RequestHash { get; private set; } = string.Empty;
    public Guid? OrderId { get; private set; }
    public string? ResponseBody { get; private set; }
    public string Status { get; private set; } = string.Empty;

    public User User { get; private set; } = null!;
    public Order? Order { get; private set; }

    public void Complete(Guid orderId, string responseBody)
    {
        if (orderId == Guid.Empty)
            throw new ArgumentException("Order ID is required.", nameof(orderId));
        if (string.IsNullOrWhiteSpace(responseBody))
            throw new ArgumentException("Response body is required.", nameof(responseBody));

        OrderId = orderId;
        ResponseBody = responseBody;
        Status = IdempotencyStatuses.Completed;
    }

    public void Fail()
    {
        Status = IdempotencyStatuses.Failed;
    }
}

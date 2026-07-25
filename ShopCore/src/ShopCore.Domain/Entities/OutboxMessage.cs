namespace ShopCore.Domain.Entities;

public sealed class OutboxMessage
{
    private OutboxMessage() { }

    public OutboxMessage(Guid id, string eventType, Guid aggregateId, string payload, DateTime occurredAt)
    {
        if (string.IsNullOrWhiteSpace(eventType))
            throw new ArgumentException("Event type is required.", nameof(eventType));
        if (aggregateId == Guid.Empty)
            throw new ArgumentException("Aggregate ID is required.", nameof(aggregateId));
        if (string.IsNullOrWhiteSpace(payload))
            throw new ArgumentException("Payload is required.", nameof(payload));

        if (id == Guid.Empty)
            throw new ArgumentException("Event ID is required.", nameof(id));
        Id = id;
        EventType = eventType;
        AggregateId = aggregateId;
        Payload = payload;
        OccurredAt = occurredAt;
    }

    public Guid Id { get; private set; }
    public string EventType { get; private set; } = string.Empty;
    public Guid AggregateId { get; private set; }
    public string Payload { get; private set; } = string.Empty;
    public DateTime OccurredAt { get; private set; }
    public DateTime? ProcessedAt { get; private set; }
    public int Attempts { get; private set; }
    public DateTime? NextAttemptAt { get; private set; }
    public DateTime? LockedUntil { get; private set; }
    public string? LastError { get; private set; }

    public void Claim(DateTime lockedUntil)
    {
        Attempts++;
        LockedUntil = lockedUntil;
    }

    public void Complete(DateTime processedAt)
    {
        ProcessedAt = processedAt;
        LockedUntil = null;
        NextAttemptAt = null;
        LastError = null;
    }

    public void Fail(DateTime nextAttemptAt, string error)
    {
        NextAttemptAt = nextAttemptAt;
        LockedUntil = null;
        LastError = error.Length <= 1000 ? error : error[..1000];
    }
}

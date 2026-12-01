namespace Code101.Kit;

// Plain classes that mirror the tables every service database has. The database owns the schema; EF Core only maps to it.

public interface ICreated
{
    Guid Id { get; }
    DateTimeOffset CreatedAt { get; }
}

// An event written in the same transaction as the change that caused it. A relay publishes it later (chapter 5).
public sealed class OutboxMessage
{
    public long Id { get; set; }
    public Guid MessageId { get; set; }
    public string Type { get; set; } = "";
    public string Payload { get; set; } = "{}";
    public string? TraceParent { get; set; }
    public string? CorrelationId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? PublishedAt { get; set; }
}

// "This consumer already handled this message": the primary key (Consumer, MessageId) makes a second delivery a no-op.
public sealed class InboxMessage
{
    public string Consumer { get; set; } = "";
    public Guid MessageId { get; set; }
    public DateTimeOffset ReceivedAt { get; set; }
}

public sealed class IdempotencyKey
{
    public Guid UserId { get; set; }
    public string Key { get; set; } = "";
    public string RequestHash { get; set; } = "";
    public int? StatusCode { get; set; }
    public string? ResponseBody { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
}

public sealed class AuditEntry
{
    public long Id { get; set; }
    public DateTimeOffset OccurredAt { get; set; }
    public Guid? ActorId { get; set; }
    public string Action { get; set; } = "";
    public string EntityType { get; set; } = "";
    public Guid EntityId { get; set; }
    public string Details { get; set; } = "{}";
}

using System.Text.Json;

namespace TasksTeams.SharedKernel;

public static class AuditActions
{
    public const string Create = "create";
    public const string Update = "update";
    public const string Delete = "delete";
}

// The one generic audit event (ADR-12). Every module that changes data publishes it; the Notifications module stores it.
[IntegrationEvent("audit.entity-changed.v1")]
public sealed record EntityChanged(string EntityType, Guid EntityId, string Action, Guid? ActorId, JsonElement Details)
    : IIntegrationEvent
{
    public static EntityChanged Create(string entityType, Guid entityId, string action, Guid? actorId, object? details = null) =>
        new(entityType, entityId, action, actorId, JsonSerializer.SerializeToElement(details ?? new { }, JsonSerializerOptions.Web));
}

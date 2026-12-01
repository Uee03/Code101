using TasksTeams.BuildingBlocks.Messaging;
using TasksTeams.Notifications.Data;
using TasksTeams.SharedKernel;

namespace TasksTeams.Notifications.Handlers;

// Stores every EntityChanged event as one audit row. The time is the time of the change (the outbox row), not of the delivery.
internal sealed class EntityChangedHandler(NotificationsDbContext db) : InboxHandler<EntityChanged, NotificationsDbContext>(db)
{
    protected override Task HandleCoreAsync(EntityChanged integrationEvent, MessageContext message, CancellationToken ct)
    {
        Db.AuditLog.Add(new AuditEntry
        {
            OccurredAt = message.OccurredAt,
            ActorId = integrationEvent.ActorId,
            Action = integrationEvent.Action,
            EntityType = integrationEvent.EntityType,
            EntityId = integrationEvent.EntityId,
            Details = integrationEvent.Details.GetRawText(),
        });
        return Task.CompletedTask;
    }
}

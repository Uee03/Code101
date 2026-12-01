using System.Reflection;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TasksTeams.SharedKernel;

namespace TasksTeams.BuildingBlocks.Messaging;

// One row of a module's outbox table. The module writes it in the same transaction as its own data (chapter 5 delivers it).
public sealed class OutboxMessage
{
    public Guid Id { get; set; }
    public string Type { get; set; } = "";
    public string Payload { get; set; } = "{}";
    public DateTimeOffset OccurredAt { get; set; }
    public DateTimeOffset AvailableAt { get; set; }
    public int Attempts { get; set; }
    public string? LastError { get; set; }
    public DateTimeOffset? ProcessedAt { get; set; }
    public DateTimeOffset? DeadAt { get; set; }

    public static OutboxMessage From(IIntegrationEvent integrationEvent)
    {
        var type = integrationEvent.GetType();
        var name = type.GetCustomAttribute<IntegrationEventAttribute>()?.Name
                   ?? throw new InvalidOperationException($"{type.Name} has no [IntegrationEvent] name.");
        var now = DateTimeOffset.UtcNow;
        return new OutboxMessage
        {
            Id = Guid.CreateVersion7(),
            Type = name,
            Payload = JsonSerializer.Serialize(integrationEvent, type, JsonSerializerOptions.Web),
            OccurredAt = now,
            AvailableAt = now,
        };
    }
}

public static class OutboxExtensions
{
    // Adds the event to the module's own outbox. The same SaveChangesAsync that saves the entities saves the event,
    // in one transaction: either both exist or neither does.
    public static void Publish(this DbContext db, IIntegrationEvent integrationEvent) =>
        db.Set<OutboxMessage>().Add(OutboxMessage.From(integrationEvent));

    // True when the entity has changes that SaveChangesAsync would write, so no-op updates publish nothing.
    public static bool HasChanges(this DbContext db, object entity)
    {
        db.ChangeTracker.DetectChanges();
        return db.Entry(entity).State == EntityState.Modified;
    }

    // Maps the outbox table of this DbContext's schema (see V001_init.sql of Teams and Tasks).
    public static ModelBuilder MapOutbox(this ModelBuilder model)
    {
        var outbox = model.Entity<OutboxMessage>();
        outbox.ToTable("outbox_messages").HasKey(m => m.Id);
        outbox.Property(m => m.Payload).HasColumnType("jsonb");
        return model;
    }
}

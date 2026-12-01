using System.Reflection;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TasksTeams.SharedKernel;

namespace TasksTeams.BuildingBlocks.Messaging;

// What a handler learns about the message besides the event itself.
public sealed record MessageContext(Guid MessageId, DateTimeOffset OccurredAt);

public interface IEventHandler<in TEvent> where TEvent : IIntegrationEvent
{
    Task HandleAsync(TEvent integrationEvent, MessageContext message, CancellationToken ct);
}

// One subscription: "when an event with this name arrives, run this handler". The dispatcher finds routes by event name.
public sealed record EventRoute(string EventName, string HandlerName,
    Func<IServiceProvider, string, MessageContext, CancellationToken, Task> Invoke);

// A row of the consuming module's processed_messages table: this handler has already handled this message.
public sealed class ProcessedMessage
{
    public Guid MessageId { get; set; }
    public string Handler { get; set; } = "";
    public DateTimeOffset ProcessedAt { get; set; }
}

// Base class of every handler. Delivery is at least once, so the same message may arrive twice. The inbox row and the
// handler's own changes are saved in ONE transaction: a second delivery finds the row, hits the primary key and does nothing.
public abstract class InboxHandler<TEvent, TDb>(TDb db) : IEventHandler<TEvent>
    where TEvent : IIntegrationEvent
    where TDb : DbContext
{
    protected TDb Db { get; } = db;

    public async Task HandleAsync(TEvent integrationEvent, MessageContext message, CancellationToken ct)
    {
        await using var transaction = await Db.Database.BeginTransactionAsync(ct);
        Db.Set<ProcessedMessage>().Add(new ProcessedMessage { MessageId = message.MessageId, Handler = GetType().Name });
        try
        {
            await Db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return; // already handled: the transaction is rolled back when it is disposed
        }
        await HandleCoreAsync(integrationEvent, message, ct);
        await Db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    protected abstract Task HandleCoreAsync(TEvent integrationEvent, MessageContext message, CancellationToken ct);
}

public static class EventHandlingExtensions
{
    // Maps the inbox table of this DbContext's schema (see V001 or V002 of the consuming modules).
    public static ModelBuilder MapInbox(this ModelBuilder model)
    {
        var inbox = model.Entity<ProcessedMessage>();
        inbox.ToTable("processed_messages").HasKey(m => new { m.MessageId, m.Handler });
        inbox.Property(m => m.ProcessedAt).ValueGeneratedOnAdd();
        return model;
    }

    // Subscribes THandler to the event TEvent. The event name comes from the [IntegrationEvent] attribute.
    public static IServiceCollection AddEventHandler<TEvent, THandler>(this IServiceCollection services)
        where TEvent : class, IIntegrationEvent
        where THandler : class, IEventHandler<TEvent>
    {
        var name = typeof(TEvent).GetCustomAttribute<IntegrationEventAttribute>()?.Name
                   ?? throw new InvalidOperationException($"{typeof(TEvent).Name} has no [IntegrationEvent] name.");
        services.AddScoped<THandler>();
        services.AddSingleton(new EventRoute(name, typeof(THandler).Name, (provider, payload, message, ct) =>
        {
            var integrationEvent = JsonSerializer.Deserialize<TEvent>(payload, JsonSerializerOptions.Web)!;
            return provider.GetRequiredService<THandler>().HandleAsync(integrationEvent, message, ct);
        }));
        return services;
    }
}

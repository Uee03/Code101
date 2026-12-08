---
track: capstone
level: 301
phase: 5
phase_name: events
lesson: 05
title: "Events, the outbox and the Notifications module"
time: 150 min
prerequisites: [capstone-backend-monolith-04]
versions: { dotnet_sdk: "11.0.100", ef_core: "11.0.0", npgsql: "11.0.0", postgres: "17" }
verified: 2026-12-07 on Windows 11
source: capstones/backend-monolith/source/phase-5-events/05-events-and-notifications/
assets: []
---

# 05. Events, the outbox and the Notifications module


## What you will be able to do
By the end of this lesson you will be able to:
- **explain** the transactional outbox, at-least-once delivery and the inbox, and why together they behave like "exactly once" for the data;
- **write** a dispatcher that delivers module events in-process with retries, backoff and a dead-letter state;
- **write** idempotent handlers and a Notifications module that stores the audit trail and notifications behind a pluggable sender;
- **predict** what happens when a handler fails, when the process dies after a handler committed, and when two dispatchers run.

## Recap
1. Why does `Publish` not send anything? <details><summary>Answer</summary>It adds a row to the module's own outbox through the change tracker; `SaveChangesAsync` writes it in the same transaction as the data.</details>
2. How many outbox rows does creating a team write, and why? <details><summary>Answer</summary>Two `EntityChanged` events: one for the team and one for the first lead's membership.</details>
3. What do the conformance checks `403 for member on admin route` and `audit log` need that does not exist yet? <details><summary>Answer</summary>`GET /v1/audit-log`, served by the Notifications module.</details>

## Why it matters
When you post a letter you do not stand at the receiver's door until it is read. You drop it in the postbox (the **outbox**), and the postal service delivers it, possibly twice if a van breaks down, so the receiver keeps a list of letters already opened (the **inbox**). The shop that posts the letter and the shop that receives it never need to be open at the same time. That is the whole idea, and it is also the seam along which a microservice would later be cut: replace the postal van (the in-process dispatcher) by a real mail truck (a broker) and nothing else in the modules changes. This chapter builds the postbox, the van and the receiving shop.

## What you will build
- In **BuildingBlocks**: `InboxHandler` (idempotent handlers by construction), the event subscription registry, and the `OutboxDispatcher` (a `BackgroundService`, plus an on-demand drain).
- In **Tasks**: the inbox table and `TeamDeletedHandler` (the cascade that the missing foreign key used to do).
- In **Notifications**: its schema, `EntityChangedHandler` (audit trail), `TaskAssignedHandler` and `TaskCompletedHandler` (notifications), the sender abstraction with a log sender, and `GET /v1/audit-log`.
- In the **Host**: the registration order and settings.

Expected final state: the conformance script prints `18 passed, 0 failed`, running the Host on your machine.

## Before you start
- **Previous work:** chapter 04 finished, so `monolith` builds, `dotnet test` passes and the conformance script printed `16 passed, 2 failed`. If you skipped it, copy the finished chapter 04 project into `monolith` (PowerShell; replace `<repo>` with your clone of https://github.com/Uee03/Code101, for example `C:\code\Code101`; see the [README, section 2](../../README.md#2-get-the-code)):
  ```powershell
  New-Item -ItemType Directory -Force monolith | Out-Null
  Copy-Item -Recurse -Force "<repo>\capstones\backend-monolith\source\phase-4-identity\04-identity-and-authorization\code\*" monolith\
  ```
  macOS and Linux: `mkdir -p monolith && cp -R "<repo>/capstones/backend-monolith/source/phase-4-identity/04-identity-and-authorization/code/." monolith/`. Then, in `monolith`, create `.env` (`Copy-Item .env.example .env`; macOS and Linux `cp .env.example .env`).
- **Where you work:** the folder `monolith`. Shell: PowerShell on Windows; macOS and Linux use the same commands with `curl` instead of `curl.exe` and `python3` instead of `python`.
- **Tools** ([README, section 1](../../README.md#1-what-to-install)): .NET SDK 11.0.x (`dotnet --version` starts with `11.0`), Docker Desktop with the engine running (`docker info` prints a `Server:` section), Python 3.10 or newer (`python --version`; macOS and Linux `python3 --version`).
- **Ports:** 5432, 8180 and 8000 free apart from your own stack.
- **Time:** about 150 minutes; break after Step 3 (the dispatcher compiles), resume at Step 4.
- **Source pack (optional):** every new or changed file is shown in full; unchanged ones are not repeated. The finished code, the exercise starter and the solution are in the repository under `capstones/backend-monolith/source/phase-5-events/05-events-and-notifications/`.
- **Recommended reading, not required:** [C# 301 background services, outbox and sagas](../../../../tutorials/csharp/301-super-hero-to-legendary/phase-3-resilience-and-messaging/07-background-services-outbox-and-sagas.md) and [Design 301 events, outbox and saga](../../../../tutorials/design/301-super-hero-to-legendary/phase-4-scale/13-events-outbox-saga.md).

New terms (see the [glossary](../../GLOSSARY.md)): **at-least-once delivery**, **inbox**, **idempotent handler**, **dead letter**, **backoff**, **eventual consistency**, **read your writes**, **background service**.

## Steps
In `monolith`, create the new folders of this chapter (the others, such as `src/Tasks/Data` and `src/Teams`, exist already). Windows PowerShell:
```powershell
New-Item -ItemType Directory -Force src/Notifications/Data, src/Notifications/Endpoints, src/Notifications/Handlers, src/Notifications/Migrations, src/Notifications/Sending, src/Tasks/Handlers | Out-Null
```
macOS and Linux: `mkdir -p src/Notifications/Data src/Notifications/Endpoints src/Notifications/Handlers src/Notifications/Migrations src/Notifications/Sending src/Tasks/Handlers`. Expected: no output.

### Step 1. Handlers that can be run twice
**File: `src/BuildingBlocks/Messaging/EventHandling.cs`**
```csharp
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
```
**At-least-once delivery** means "every message arrives, and may arrive more than once". Exactly-once between two processes is not something a database and a loop can promise; making the *handler* safe to repeat is. The pattern, called the **inbox**: before doing its work the handler inserts `(message id, handler name)` into `processed_messages` **in the same transaction** as its work. The second delivery tries the same insert, hits the primary key (PostgreSQL error `23505`, a unique violation) and returns without doing anything. If the work fails, the whole transaction, including the inbox row, rolls back, so the next delivery tries again. The base class is where this lives so that **a new handler cannot forget it** (an architecture test below enforces that every handler derives from it). `AddEventHandler` registers a *route*: a small lambda that deserializes the JSON payload to the event type and calls the handler, found by the event's stable name.

### Step 2. The dispatcher
**File: `src/BuildingBlocks/Messaging/OutboxDispatcher.cs`**
```csharp
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using Npgsql;

namespace TasksTeams.BuildingBlocks.Messaging;

public sealed class OutboxOptions
{
    public int PollMilliseconds { get; init; } = 500;
    public int BatchSize { get; init; } = 20;
    public int MaxAttempts { get; init; } = 5;
}

// A module that has an outbox table registers its schema here, so the dispatcher knows where to look.
public sealed record OutboxSource(string Schema);

// Delivers pending messages now. Used by reads that must see the effect of the caller's own writes (the audit log).
public interface IOutboxDrain
{
    Task<int> DrainAsync(CancellationToken ct);
}

// Delivers the messages of every module's outbox to the handlers, in this process.
// At least once: a message is marked processed only after all its handlers succeeded. A failure counts an attempt, waits
// with exponential backoff, and after MaxAttempts the message is dead-lettered (dead_at is set) so it stops blocking.
// FOR UPDATE SKIP LOCKED lets several dispatchers (the loop, a drain, a second instance) work without taking the same row.
public sealed partial class OutboxDispatcher(NpgsqlDataSource dataSource, IEnumerable<OutboxSource> sources,
    IEnumerable<EventRoute> routes, IServiceScopeFactory scopes, IOptions<OutboxOptions> options,
    ILogger<OutboxDispatcher> logger) : BackgroundService, IOutboxDrain
{
    private const int MaxPassesPerDrain = 10;

    private readonly ILookup<string, EventRoute> _routes = routes.ToLookup(route => route.EventName);
    private readonly SemaphoreSlim _gate = new(1, 1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(options.Value.PollMilliseconds));
        try
        {
            do
            {
                await DrainAsync(stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // the host is stopping
        }
    }

    public async Task<int> DrainAsync(CancellationToken ct)
    {
        // One pass at a time inside this process: a drain waits for the loop's pass to finish instead of skipping its rows.
        await _gate.WaitAsync(ct);
        var total = 0;
        try
        {
            for (var pass = 0; pass < MaxPassesPerDrain; pass++)
            {
                var delivered = 0;
                foreach (var source in sources)
                {
                    delivered += await DrainSchemaAsync(source.Schema, ct);
                }
                total += delivered;
                if (delivered == 0)
                {
                    break;
                }
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "The outbox pass failed; it will be tried again");
        }
        finally
        {
            _gate.Release();
        }
        return total;
    }

    private async Task<int> DrainSchemaAsync(string schema, CancellationToken ct)
    {
        // The schema name is registered by our own modules, but it ends up in SQL text, so it is checked anyway.
        if (!SchemaName().IsMatch(schema))
        {
            throw new InvalidOperationException($"'{schema}' is not a valid schema name.");
        }
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);
        var batch = new List<(Guid Id, string Type, string Payload, DateTimeOffset OccurredAt)>();
        await using (var select = new NpgsqlCommand(
            $"""
             SELECT id, type, payload::text, occurred_at FROM {schema}.outbox_messages
              WHERE processed_at IS NULL AND dead_at IS NULL AND available_at <= now()
              ORDER BY seq LIMIT @batch FOR UPDATE SKIP LOCKED
             """, connection, transaction))
        {
            select.Parameters.AddWithValue("batch", options.Value.BatchSize);
            await using var reader = await select.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                batch.Add((reader.GetGuid(0), reader.GetString(1), reader.GetString(2), reader.GetFieldValue<DateTimeOffset>(3)));
            }
        }
        foreach (var message in batch)
        {
            var error = await DeliverAsync(message.Id, message.Type, message.Payload, message.OccurredAt, ct);
            await using var update = error is null
                ? new NpgsqlCommand(
                    $"UPDATE {schema}.outbox_messages SET processed_at = now(), attempts = attempts + 1 WHERE id = @id",
                    connection, transaction)
                : new NpgsqlCommand(
                    $"""
                     UPDATE {schema}.outbox_messages
                        SET attempts = attempts + 1, last_error = @error,
                            available_at = now() + make_interval(secs => 5 * power(2, attempts)),
                            dead_at = CASE WHEN attempts + 1 >= @max THEN now() END
                      WHERE id = @id
                     """, connection, transaction);
            update.Parameters.AddWithValue("id", message.Id);
            if (error is not null)
            {
                update.Parameters.AddWithValue("error", error);
                update.Parameters.AddWithValue("max", options.Value.MaxAttempts);
            }
            await update.ExecuteNonQueryAsync(ct);
        }
        await transaction.CommitAsync(ct);
        return batch.Count;
    }

    // Returns null when every handler succeeded, otherwise a short description of the failure.
    private async Task<string?> DeliverAsync(Guid id, string type, string payload, DateTimeOffset occurredAt, CancellationToken ct)
    {
        try
        {
            var matching = _routes[type].ToList();
            if (matching.Count == 0)
            {
                logger.LogInformation("No handler subscribes to {Event}; message {MessageId} is marked processed", type, id);
                return null;
            }
            await using var scope = scopes.CreateAsyncScope();
            foreach (var route in matching)
            {
                await route.Invoke(scope.ServiceProvider, payload, new MessageContext(id, occurredAt), ct);
                logger.LogInformation("Delivered {Event} {MessageId} to {Handler}", type, id, route.HandlerName);
            }
            return null;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Handler failed for {Event} {MessageId}", type, id);
            var text = $"{ex.GetType().Name}: {ex.Message}";
            return text.Length <= 500 ? text : text[..500];
        }
    }

    [GeneratedRegex("^[a-z][a-z_]{0,30}$")]
    private static partial Regex SchemaName();
}

public static class OutboxDispatcherExtensions
{
    // Call it after the modules are registered: hosted services start in registration order, so the migrator runs first.
    public static IServiceCollection AddOutboxDispatcher(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<OutboxOptions>(configuration.GetSection("Outbox"));
        services.AddSingleton<OutboxDispatcher>();
        services.AddSingleton<IOutboxDrain>(provider => provider.GetRequiredService<OutboxDispatcher>());
        services.AddHostedService(provider => provider.GetRequiredService<OutboxDispatcher>());
        return services;
    }
}
```
Read it as a story. A **`BackgroundService`** runs for the life of the application; here a `PeriodicTimer` wakes it every 500 ms. A *pass* visits each module's outbox. `SELECT ... FOR UPDATE SKIP LOCKED` selects up to 20 undelivered rows **and locks them**; another dispatcher selecting at the same moment skips locked rows instead of waiting, so no message is taken twice at once. For each row the dispatcher finds the routes for the event name, opens a **new DI scope** (so each message gets fresh `DbContext`s), and runs each handler. If all handlers succeed the row is marked processed. If any handler throws, the row records the error, `attempts` goes up, and `available_at` moves into the future by **5 × 2^attempts seconds**: after the first failure 5 s, then 10, 20, 40; after the fifth failure (`MaxAttempts`) `dead_at` is set and the message is **dead-lettered**: it stops being retried and waits for a human (a query on `dead_at IS NOT NULL`). A **poison message** can therefore delay only itself, never the queue.

**Two details to notice.** First, the semaphore `_gate` makes the loop and a *drain* take turns inside this process. `DrainAsync` is public through `IOutboxDrain`: it delivers pending messages **now**, for a read that must see the caller's own writes. Without the gate a drain could skip rows the loop was holding in an open transaction and return too early. Second, the dispatcher keeps the outbox transaction open while handlers run on **other** connections; if a handler succeeded but the process died before the commit, the row stays pending and the message is delivered again, which is why handlers must be idempotent (Step 1).

### Step 3. The Teams and Tasks side
**File: `src/Teams/TeamsModule.cs`** (replaces the chapter 2 file)
```csharp
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TasksTeams.BuildingBlocks.Data;
using TasksTeams.BuildingBlocks.Messaging;
using TasksTeams.Teams.Contracts;
using TasksTeams.Teams.Data;

namespace TasksTeams.Teams;

internal static class ModuleInfo
{
    public const string Name = "Teams";
    public const string Schema = "teams";
}

public static class TeamsModule
{
    public static Assembly Assembly => typeof(TeamsModule).Assembly;

    public static IServiceCollection AddTeamsModule(this IServiceCollection services)
    {
        services.AddDbContext<TeamsDbContext>((provider, options) =>
            options.UseNpgsql(provider.GetRequiredService<NpgsqlDataSource>()));
        services.AddScoped<ITeamsApi, TeamsApi>();
        services.AddScoped<TeamGuard>();
        services.AddSingleton(new ModuleMigrations(ModuleInfo.Schema, Assembly));
        services.AddSingleton(new OutboxSource(ModuleInfo.Schema));
        return services;
    }
}
```
Teams only **publishes**, so it registers an `OutboxSource` and no handler.

**File: `src/Tasks/Migrations/V002_inbox.sql`**
```sql
-- The inbox of this module: which messages each handler has already handled (see InboxHandler in BuildingBlocks).
CREATE TABLE tasks.processed_messages (
    message_id   uuid        NOT NULL,
    handler      text        NOT NULL,
    processed_at timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (message_id, handler)
);

GRANT SELECT, INSERT ON tasks.processed_messages TO tasks_app;
```
A **new numbered migration**, not an edit of `V001_init.sql`: released migrations never change. The runtime role may insert and read inbox rows; it has no `UPDATE` or `DELETE` on them.

**File: `src/Tasks/Data/TasksDbContext.cs`** (replaces the chapter 3 file; one added line)
```csharp
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Data;
using TasksTeams.BuildingBlocks.Messaging;

namespace TasksTeams.Tasks.Data;

internal sealed class TasksDbContext(DbContextOptions<TasksDbContext> options) : DbContext(options)
{
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<TaskItem> Tasks => Set<TaskItem>();
    public DbSet<Comment> Comments => Set<Comment>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        // Every table of this context lives in the schema "tasks". No other module's context may name it.
        model.HasDefaultSchema(ModuleInfo.Schema);
        model.Entity<Project>().ToTable("projects");
        model.Entity<TaskItem>().ToTable("tasks");
        model.Entity<TaskItem>().HasOne(t => t.Project).WithMany().HasForeignKey(t => t.ProjectId);
        model.Entity<Comment>().ToTable("comments");
        model.Entity<Comment>().HasOne(c => c.TaskItem).WithMany().HasForeignKey(c => c.TaskId);
        model.UseVersioned<Project>();
        model.UseVersioned<TaskItem>();
        model.Entity<TaskItem>().Property(t => t.CompletedAt).ValueGeneratedOnAddOrUpdate();
        model.Entity<Comment>().Property(c => c.CreatedAt).ValueGeneratedOnAdd();
        model.MapOutbox();
        model.MapInbox();
        model.MapIdempotency();
        model.UseSnakeCaseColumns();
    }
}
```

**File: `src/Tasks/Handlers/TeamDeletedHandler.cs`**
```csharp
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Messaging;
using TasksTeams.SharedKernel;
using TasksTeams.Tasks.Data;
using TasksTeams.Teams.Contracts;

namespace TasksTeams.Tasks.Handlers;

// Reacts to TeamDeleted: the team's projects (and, by the database cascade inside this schema, their tasks and comments) go away.
// This is what the platform's foreign key (projects.team_id ON DELETE CASCADE) did for free. Now it is eventual and idempotent:
// handling the event twice finds no projects the second time.
internal sealed class TeamDeletedHandler(TasksDbContext db) : InboxHandler<TeamDeleted, TasksDbContext>(db)
{
    protected override async Task HandleCoreAsync(TeamDeleted integrationEvent, MessageContext message, CancellationToken ct)
    {
        var projects = await Db.Projects.Where(p => p.TeamId == integrationEvent.TeamId).ToListAsync(ct);
        foreach (var project in projects)
        {
            Db.Projects.Remove(project);
            Db.Publish(EntityChanged.Create("project", project.Id, AuditActions.Delete, integrationEvent.ActorId,
                new { teamId = project.TeamId, key = project.Key, name = project.Name, reason = "team deleted" }));
        }
    }
}
```
This handler **publishes too**: deleting a project writes its own audit event into the Tasks outbox, in the handler's transaction. A chain of events is just handlers that publish.

**File: `src/Tasks/TasksModule.cs`** (replaces the chapter 3 file)
```csharp
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TasksTeams.BuildingBlocks.Data;
using TasksTeams.BuildingBlocks.Messaging;
using TasksTeams.Tasks.Data;
using TasksTeams.Tasks.Handlers;
using TasksTeams.Teams.Contracts;

namespace TasksTeams.Tasks;

internal static class ModuleInfo
{
    public const string Name = "Tasks";
    public const string Schema = "tasks";
}

public static class TasksModule
{
    public static Assembly Assembly => typeof(TasksModule).Assembly;

    public static IServiceCollection AddTasksModule(this IServiceCollection services)
    {
        services.AddDbContext<TasksDbContext>((provider, options) =>
            options.UseNpgsql(provider.GetRequiredService<NpgsqlDataSource>()));
        services.AddScoped<TaskAccess>();
        services.AddSingleton(new ModuleMigrations(ModuleInfo.Schema, Assembly));
        services.AddSingleton(new OutboxSource(ModuleInfo.Schema));
        services.AddEventHandler<TeamDeleted, TeamDeletedHandler>();
        return services;
    }
}
```
Tasks both publishes (an outbox source) and consumes (`TeamDeleted`). Notice the `using TasksTeams.Teams.Contracts`: it knows the **event type** from the Teams contract and nothing else of Teams.

### Step 4. The Notifications module
Create `src/Notifications/Data`, `Handlers`, `Sending`, `Endpoints` and `Migrations`.

**File: `src/Notifications/Migrations/V001_init.sql`**
```sql
CREATE TABLE notifications.notifications (
    id         uuid PRIMARY KEY,
    user_id    uuid        NOT NULL,
    kind       text        NOT NULL,
    task_id    uuid        NOT NULL,
    message    text        NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    read_at    timestamptz
);
CREATE INDEX notifications_user_created_idx ON notifications.notifications (user_id, created_at DESC);

-- The audit trail. The ids are plain values: the entities they describe belong to other modules and may be gone.
CREATE TABLE notifications.audit_log (
    id          bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    occurred_at timestamptz NOT NULL,
    actor_id    uuid,
    action      text        NOT NULL CHECK (action IN ('create', 'update', 'delete')),
    entity_type text        NOT NULL CHECK (entity_type IN ('team', 'member', 'project', 'task', 'comment')),
    entity_id   uuid        NOT NULL,
    details     jsonb       NOT NULL DEFAULT '{}'
);
CREATE INDEX audit_occurred_idx ON notifications.audit_log (occurred_at DESC, id DESC);
CREATE INDEX audit_entity_idx ON notifications.audit_log (entity_type, entity_id);
CREATE INDEX audit_actor_idx ON notifications.audit_log (actor_id) WHERE actor_id IS NOT NULL;

CREATE TABLE notifications.processed_messages (
    message_id   uuid        NOT NULL,
    handler      text        NOT NULL,
    processed_at timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (message_id, handler)
);

-- The application may add notifications and mark them read, and it may only append to the audit trail: no UPDATE, no DELETE.
GRANT USAGE ON SCHEMA notifications TO tasks_app;
GRANT SELECT, INSERT, UPDATE, DELETE ON notifications.notifications TO tasks_app;
GRANT SELECT, INSERT ON notifications.audit_log, notifications.processed_messages TO tasks_app;
```
The platform promised that the API's database role "cannot edit or delete audit entries". That promise is now enforced here: the grants give `tasks_app` `SELECT` and `INSERT` on `audit_log` and nothing else. The `occurred_at` column has **no default**: it holds the time of the *change*, taken from the event, not the time of delivery.

**File: `src/Notifications/Data/Entities.cs`**
```csharp
namespace TasksTeams.Notifications.Data;

// Plain classes that mirror the tables of the schema "notifications" (V001_init.sql).

internal sealed class Notification
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Kind { get; set; } = "";
    public Guid TaskId { get; set; }
    public string Message { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ReadAt { get; set; }
}

internal sealed class AuditEntry
{
    public long Id { get; set; }
    public DateTimeOffset OccurredAt { get; set; }
    public Guid? ActorId { get; set; }
    public string Action { get; set; } = "";
    public string EntityType { get; set; } = "";
    public Guid EntityId { get; set; }
    public string Details { get; set; } = "{}";
}
```

**File: `src/Notifications/Data/NotificationsDbContext.cs`**
```csharp
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Data;
using TasksTeams.BuildingBlocks.Messaging;

namespace TasksTeams.Notifications.Data;

internal sealed class NotificationsDbContext(DbContextOptions<NotificationsDbContext> options) : DbContext(options)
{
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<AuditEntry> AuditLog => Set<AuditEntry>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        // Every table of this context lives in the schema "notifications". No other module's context may name it.
        model.HasDefaultSchema(ModuleInfo.Schema);
        model.Entity<Notification>().ToTable("notifications");
        model.Entity<Notification>().Property(n => n.CreatedAt).ValueGeneratedOnAdd();
        model.Entity<AuditEntry>().ToTable("audit_log").Property(a => a.Details).HasColumnType("jsonb");
        model.MapInbox();
        model.UseSnakeCaseColumns();
    }
}
```

**File: `src/Notifications/Sending/NotificationSenders.cs`**
```csharp
using TasksTeams.Notifications.Data;

namespace TasksTeams.Notifications.Sending;

// Where a notification goes after it is stored. The handlers only know this interface; which implementation runs is
// a setting (Notifications:Sender). Only "Log" ships in the code; the exercise adds a webhook.
internal interface INotificationSender
{
    Task SendAsync(Notification notification, CancellationToken ct);
}

// Writes a line to the log: kind and ids only. The message text may contain a task title, so it stays out of the log.
internal sealed class LogNotificationSender(ILogger<LogNotificationSender> logger) : INotificationSender
{
    public Task SendAsync(Notification notification, CancellationToken ct)
    {
        logger.LogInformation("Notification {Kind} for user {UserId} about task {TaskId}",
            notification.Kind, notification.UserId, notification.TaskId);
        return Task.CompletedTask;
    }
}
```
A **pluggable** sender is an interface plus a configuration switch (see the module below). Email, SMS or a webhook would be more implementations. **Be honest about the limits:** the sender is called *inside* the handler, before its transaction commits. For a log line that is harmless; for a real email it means "sent but not stored" if the commit fails and "stored but resent" on retry. A production design stores a `pending` delivery row and sends in a second step (the outbox pattern again, for the outgoing side).

**File: `src/Notifications/Handlers/EntityChangedHandler.cs`**
```csharp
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
```

**File: `src/Notifications/Handlers/TaskAssignedHandler.cs`**
```csharp
using TasksTeams.BuildingBlocks.Messaging;
using TasksTeams.Notifications.Data;
using TasksTeams.Notifications.Sending;
using TasksTeams.Tasks.Contracts;

namespace TasksTeams.Notifications.Handlers;

// Tells the new assignee. Nobody needs a notification for assigning a task to themselves.
internal sealed class TaskAssignedHandler(NotificationsDbContext db, INotificationSender sender)
    : InboxHandler<TaskAssigned, NotificationsDbContext>(db)
{
    protected override async Task HandleCoreAsync(TaskAssigned integrationEvent, MessageContext message, CancellationToken ct)
    {
        if (integrationEvent.AssigneeId == integrationEvent.ActorId)
        {
            return;
        }
        var notification = new Notification
        {
            Id = Guid.CreateVersion7(),
            UserId = integrationEvent.AssigneeId,
            Kind = "task-assigned",
            TaskId = integrationEvent.TaskId,
            Message = $"You were assigned to \"{integrationEvent.Title}\".",
        };
        Db.Notifications.Add(notification);
        await sender.SendAsync(notification, ct);
    }
}
```

**File: `src/Notifications/Handlers/TaskCompletedHandler.cs`**
```csharp
using TasksTeams.BuildingBlocks.Messaging;
using TasksTeams.Notifications.Data;
using TasksTeams.Notifications.Sending;
using TasksTeams.Tasks.Contracts;

namespace TasksTeams.Notifications.Handlers;

// Tells the person who created the task that someone else completed it.
internal sealed class TaskCompletedHandler(NotificationsDbContext db, INotificationSender sender)
    : InboxHandler<TaskCompleted, NotificationsDbContext>(db)
{
    protected override async Task HandleCoreAsync(TaskCompleted integrationEvent, MessageContext message, CancellationToken ct)
    {
        if (integrationEvent.CreatedBy == integrationEvent.CompletedBy)
        {
            return;
        }
        var notification = new Notification
        {
            Id = Guid.CreateVersion7(),
            UserId = integrationEvent.CreatedBy,
            Kind = "task-completed",
            TaskId = integrationEvent.TaskId,
            Message = $"\"{integrationEvent.Title}\" was completed.",
        };
        Db.Notifications.Add(notification);
        await sender.SendAsync(notification, ct);
    }
}
```
A handler **returns without writing** for the "do nothing" cases (assigned to yourself, completed your own task). That is still a successful handling: the inbox row is saved by the base class, so the message is not retried.

**File: `src/Notifications/Endpoints/ListAuditEndpoint.cs`**
```csharp
using System.Text.Json;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Http;
using TasksTeams.BuildingBlocks.Messaging;
using TasksTeams.BuildingBlocks.Problems;
using TasksTeams.Identity.Contracts;
using TasksTeams.Notifications.Data;

namespace TasksTeams.Notifications.Endpoints;

internal sealed record AuditEntryDto(
    long Id,
    DateTimeOffset OccurredAt,
    Guid? ActorId,
    string Action,
    string EntityType,
    Guid EntityId,
    JsonElement Details);

internal sealed class ListAuditRequest
{
    public string? EntityType { get; set; }
    public Guid? EntityId { get; set; }
    public Guid? ActorId { get; set; }
    public DateTimeOffset? From { get; set; }
    public DateTimeOffset? To { get; set; }
    public int? Limit { get; set; }
    public string? Cursor { get; set; }
}

// GET /v1/audit-log (admin): newest first. The rows were written by EntityChangedHandler from events of the other modules.
// Delivery is eventual, so before reading we deliver what is pending (read your writes). In a separate service this call
// disappears and the log is simply a little behind: that is the price of the boundary, and clients should expect it.
internal sealed class ListAuditEndpoint(NotificationsDbContext db, IOutboxDrain drain) : Endpoint<ListAuditRequest, Paged<AuditEntryDto>>
{
    private static readonly string[] EntityTypes = ["team", "member", "project", "task", "comment"];

    public override void Configure()
    {
        Get("/v1/audit-log");
        Policies(AccessPolicies.AdminOnly);
    }

    public override async Task HandleAsync(ListAuditRequest req, CancellationToken ct)
    {
        var limit = Paging.CheckLimit(req.Limit);
        if (req.EntityType is not null && !EntityTypes.Contains(req.EntityType))
        {
            throw ProblemException.BadRequest("entityType is not one of the allowed values.");
        }
        await drain.DrainAsync(ct);
        var query = db.AuditLog.AsNoTracking().AsQueryable();
        if (req.EntityType is not null)
        {
            query = query.Where(a => a.EntityType == req.EntityType);
        }
        if (req.EntityId is { } entityId)
        {
            query = query.Where(a => a.EntityId == entityId);
        }
        if (req.ActorId is { } actorId)
        {
            query = query.Where(a => a.ActorId == actorId);
        }
        if (req.From is { } from)
        {
            query = query.Where(a => a.OccurredAt >= from);
        }
        if (req.To is { } to)
        {
            query = query.Where(a => a.OccurredAt < to);
        }
        if (req.Cursor is not null)
        {
            if (!long.TryParse(Paging.Decode(req.Cursor).Id, out var before))
            {
                throw ProblemException.BadRequest("The cursor is not valid.");
            }
            query = query.Where(a => a.Id < before);
        }
        var page = await Paging.ToPageAsync(query.OrderByDescending(a => a.Id), limit, a => Paging.Encode(null, a.Id.ToString()),
            a => new AuditEntryDto(a.Id, a.OccurredAt, a.ActorId, a.Action, a.EntityType, a.EntityId,
                JsonDocument.Parse(a.Details).RootElement.Clone()), ct);
        await Send.OkAsync(page, ct);
    }
}
```
**Eventual consistency** means "the other module's copy is correct *soon*, not instantly". The audit trail is now eventually consistent with the writes. The conformance script reads the audit log a few requests after a write and demands the entry, so this endpoint first calls `drain.DrainAsync`: it delivers pending messages in this request (**read your writes**). It is a workaround for one rare, admin-only read; it works because everything runs in one process. Write that down as a *cost*: when Notifications becomes a separate service there is no drain, the log lags by the delivery time, and the contract (or the clients' expectations) must say so.

**File: `src/Notifications/NotificationsModule.cs`** (replaces the chapter 1 file)
```csharp
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TasksTeams.BuildingBlocks.Data;
using TasksTeams.BuildingBlocks.Messaging;
using TasksTeams.Notifications.Data;
using TasksTeams.Notifications.Handlers;
using TasksTeams.Notifications.Sending;
using TasksTeams.SharedKernel;
using TasksTeams.Tasks.Contracts;

namespace TasksTeams.Notifications;

internal static class ModuleInfo
{
    public const string Name = "Notifications";
    public const string Schema = "notifications";
}

public static class NotificationsModule
{
    public static Assembly Assembly => typeof(NotificationsModule).Assembly;

    public static IServiceCollection AddNotificationsModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<NotificationsDbContext>((provider, options) =>
            options.UseNpgsql(provider.GetRequiredService<NpgsqlDataSource>()));
        services.AddSingleton(new ModuleMigrations(ModuleInfo.Schema, Assembly));

        // Which sender runs is a setting. A wrong value stops start-up instead of silently dropping notifications.
        switch (configuration["Notifications:Sender"] ?? "Log")
        {
            case "Log":
                services.AddScoped<INotificationSender, LogNotificationSender>();
                break;
            default:
                throw new InvalidOperationException("Notifications:Sender must be Log.");
        }

        // The module consumes three events and publishes none.
        services.AddEventHandler<EntityChanged, EntityChangedHandler>();
        services.AddEventHandler<TaskAssigned, TaskAssignedHandler>();
        services.AddEventHandler<TaskCompleted, TaskCompletedHandler>();
        return services;
    }
}
```
The project file from chapter 1 already references `Tasks.Contracts` (for the two task events) and **not** `Teams.Contracts`: Notifications cannot even name a team event, which is correct, because it does not consume one.

### Step 5. The Host and the messaging tests
**File: `src/Host/Program.cs`** (replaces the chapter 4 file)
```csharp
using System.Text.Json.Serialization;
using FastEndpoints;
using TasksTeams.BuildingBlocks.Data;
using TasksTeams.BuildingBlocks.Messaging;
using TasksTeams.BuildingBlocks.Problems;
using TasksTeams.Host.Middleware;
using TasksTeams.Host.Problems;
using TasksTeams.Identity;
using TasksTeams.Notifications;
using TasksTeams.Tasks;
using TasksTeams.Teams;

var builder = WebApplication.CreateBuilder(args);

// Logs as one JSON object per line, easy for a log collector to read.
builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole();

// Limits that stop one client from using all the server's memory or connections (OWASP API4).
builder.WebHost.ConfigureKestrel(kestrel =>
{
    kestrel.AddServerHeader = false;
    kestrel.Limits.MaxRequestBodySize = 1_048_576;
    kestrel.Limits.MaxRequestHeadersTotalSize = 32 * 1024;
    kestrel.Limits.RequestHeadersTimeout = TimeSpan.FromSeconds(15);
});

// Shared services first: the database and the migrator, which must finish before anything else starts.
builder.Services.AddBuildingBlocks(builder.Configuration);

// Each module registers itself with one call. The Host never reaches into a module's internals.
builder.Services.AddIdentityModule(builder.Configuration, builder.Environment)
    .AddTeamsModule()
    .AddTasksModule()
    .AddNotificationsModule(builder.Configuration);

// The dispatcher comes after the modules (it needs their outbox sources and handler routes) and after the migrator.
builder.Services.AddOutboxDispatcher(builder.Configuration);

builder.Services.Configure<RateLimitOptions>(builder.Configuration.GetSection("RateLimit"));
builder.Services.AddSingleton(TimeProvider.System);

// Only the two local web clients may call the API from a browser.
builder.Services.AddCors(cors => cors.AddDefaultPolicy(policy => policy
    .WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? [])
    .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE")
    .WithHeaders("Authorization", "Content-Type", "If-Match", "If-None-Match", "Idempotency-Key")
    .WithExposedHeaders("ETag", "Location", "RateLimit-Limit", "RateLimit-Remaining", "RateLimit-Reset", "Retry-After",
        "Idempotent-Replayed")));

// FastEndpoints scans these assemblies for endpoint classes: the Host's own and one per module.
builder.Services.AddFastEndpoints(options => options.Assemblies =
[
    typeof(Program).Assembly,
    IdentityModule.Assembly,
    TeamsModule.Assembly,
    TasksModule.Assembly,
    NotificationsModule.Assembly,
]);
builder.Services.AddExceptionHandler<ProblemExceptionHandler>();
builder.Services.AddProblemDetails();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages(ProblemResponses.WriteStatusCodeAsync);
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseCors();
app.UseAuthentication();
app.UseMiddleware<RateLimitMiddleware>();
app.UseAuthorization();
app.UseUserProvisioning();
app.UseFastEndpoints(config =>
{
    config.Errors.StatusCode = StatusCodes.Status422UnprocessableEntity;
    config.Errors.ContentType = "application/problem+json";
    config.Errors.ResponseBuilder = ValidationProblems.Build;
    config.Serializer.Options.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
});

app.Run();
```
The order of `AddBuildingBlocks` (migrator first), the modules, and `AddOutboxDispatcher` (dispatcher last) is the start-up order: the schema exists before anything delivers into it.

**File: `src/Host/appsettings.json`** (replaces the chapter 4 file)
```json
{
  "Urls": "http://127.0.0.1:8000",
  "ConnectionStrings": {
    "App": "Host=127.0.0.1;Port=5432;Database=tasksteams;Username=tasks_app;Password=tasks_app_local_only;Timeout=5",
    "Migrations": "Host=127.0.0.1;Port=5432;Database=tasksteams;Username=tasks_admin;Password=tasks_admin_local_only;Timeout=5"
  },
  "Database": {
    "RunMigrations": true,
    "Seed": true
  },
  "Auth": {
    "Mode": "Jwt",
    "Issuer": "http://localhost:8180/realms/tasksteams",
    "MetadataAddress": "http://127.0.0.1:8180/realms/tasksteams/.well-known/openid-configuration",
    "Audience": "tasks-api",
    "RequireHttpsMetadata": false
  },
  "Outbox": {
    "PollMilliseconds": 500,
    "BatchSize": 20,
    "MaxAttempts": 5
  },
  "Notifications": {
    "Sender": "Log"
  },
  "RateLimit": {
    "AuthenticatedLimit": 100,
    "AnonymousLimit": 30,
    "WindowSeconds": 60
  },
  "Cors": {
    "Origins": [ "http://localhost:4200", "http://localhost:5173" ]
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning",
      "Microsoft.AspNetCore.DataProtection": "Error",
      "Microsoft.EntityFrameworkCore": "Warning"
    }
  },
  "AllowedHosts": "localhost;127.0.0.1"
}
```

**File: `tests/ArchitectureTests/MessagingRulesTests.cs`**
```csharp
using System.Reflection;
using TasksTeams.BuildingBlocks.Messaging;
using TasksTeams.Identity;
using TasksTeams.Notifications;
using TasksTeams.SharedKernel;
using TasksTeams.Tasks;
using TasksTeams.Tasks.Contracts;
using TasksTeams.Teams;
using TasksTeams.Teams.Contracts;

namespace TasksTeams.ArchitectureTests;

// Messaging rules as tests: handlers are idempotent by construction, and nothing is published into the void.
public sealed class MessagingRulesTests
{
    private static readonly Assembly[] ModuleAssemblies =
    [
        IdentityModule.Assembly,
        TeamsModule.Assembly,
        TasksModule.Assembly,
        NotificationsModule.Assembly,
    ];

    [Fact]
    public void Every_handler_derives_from_InboxHandler()
    {
        var offenders = HandlerTypes().Where(type => !DerivesFromInbox(type)).Select(type => type.FullName).ToArray();
        Assert.True(offenders.Length == 0, $"Handlers without the inbox: {string.Join(", ", offenders)}");
    }

    [Fact]
    public void Every_event_has_at_least_one_handler()
    {
        var handled = HandlerTypes().Where(DerivesFromInbox).Select(type => EventTypeOf(type)).ToHashSet();
        var events = new[] { typeof(EntityChanged).Assembly, typeof(ITeamsApi).Assembly, typeof(TaskAssigned).Assembly }
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => type.IsClass && typeof(IIntegrationEvent).IsAssignableFrom(type))
            .ToArray();
        var unhandled = events.Where(type => !handled.Contains(type)).Select(type => type.Name).ToArray();
        Assert.True(unhandled.Length == 0, $"Events nobody handles: {string.Join(", ", unhandled)}");
    }

    private static IEnumerable<Type> HandlerTypes() =>
        ModuleAssemblies.SelectMany(assembly => assembly.GetTypes())
            .Where(type => type.Namespace is not null && type.Namespace.EndsWith(".Handlers", StringComparison.Ordinal) && !type.IsAbstract && !type.IsNested);

    private static bool DerivesFromInbox(Type type) =>
        type.BaseType is { IsGenericType: true } baseType && baseType.GetGenericTypeDefinition() == typeof(InboxHandler<,>);

    private static Type EventTypeOf(Type handler) => handler.BaseType!.GetGenericArguments()[0];
}
```
The second test is a cheap guard against a classic production bug: publishing an event that nobody consumes, so a feature silently does nothing. `!type.IsNested` leaves out the types the C# compiler generates inside every `async` handler (its state machine and closures live in the same namespace and would otherwise be reported as "handlers without the inbox").

## Run it
Folder: `monolith`. Shell: PowerShell on Windows (macOS and Linux: `curl` instead of `curl.exe`, `python3` instead of `python`).

1. Start from a fresh database, so the demo task `7a500000-0000-4000-8000-000000000004` is at version 1 again (chapter 3 completed it) and the outbox holds no old messages. Stop the Host if it runs (Ctrl+C). The first command below removes the containers and the data, the second starts Postgres and Keycloak again, then the tests run and the Host starts. The Host keeps running and uses this terminal; leave it open. Watch its log for `Applied notifications Migrations.V001_init.sql` and `Applied tasks Migrations.V002_inbox.sql`:
   ```powershell
   docker compose -p monolith down -v --remove-orphans
   docker compose -p monolith up -d --wait
   dotnet test
   dotnet run --project src/Host
   ```
2. Open a **second** terminal, `cd` into `monolith`, and run the calls one after the other:
   ```powershell
   curl.exe -s http://127.0.0.1:8000/health
   python scripts/call.py --as alice POST /v1/tasks/7a500000-0000-4000-8000-000000000004/reassign assigneeId=b0b00000-0000-4000-8000-000000000002 --if-match 1
   docker compose -p monolith exec -T db psql -U tasks_admin -d tasksteams -tA -c "SELECT kind, message FROM notifications.notifications"
   python scripts/call.py --as alice GET "/v1/audit-log?entityType=task&limit=5"
   docker compose -p monolith exec -T db psql -U tasks_admin -d tasksteams -tA -c "SELECT type, attempts, processed_at IS NOT NULL FROM tasks.outbox_messages ORDER BY seq"
   python scripts/conformance.py
   docker compose -p monolith exec -T db psql -U tasks_app -d tasksteams -c "DELETE FROM notifications.audit_log"
   ```
3. Stop the Host with Ctrl+C. Keep the containers for chapter 6, or remove everything (this deletes the data): `docker compose -p monolith down -v --remove-orphans`. Chapter 6 starts from a clean stack.

**Predict before you run.** (1) What does bob get after alice assigns him the task, and when? (2) What is in the outbox table afterwards, and what does `attempts` say? (3) What would happen if the Host were stopped between the reassign and the delivery? (4) What does the last command answer?

Expected output (typical): (1) Within about half a second the Host log shows `Delivered tasks.task-assigned.v1 ... to TaskAssignedHandler` and `Notification task-assigned for user b0b00000-... about task 7a500000-...`, and the first `psql` prints `task-assigned|You were assigned to "Run the conformance script".` (2) The reassign call prints `HTTP 200 OK`, `ETag: "2"`; the audit call shows one `update` entry for the task with `actorId` of alice and `details` `{"assigneeId":"b0b00000-0000-4000-8000-000000000002"}`; the outbox query shows two rows, `audit.entity-changed.v1|1|t` and `tasks.task-assigned.v1|1|t`, each delivered on the first attempt. (3) The message stays in the outbox with `processed_at` null; at the next start the dispatcher delivers it: nothing is lost, and nothing is duplicated because of the inbox. (4) The conformance script ends with `18 passed, 0 failed`, and the last command prints `ERROR:  permission denied for table audit_log`.

Expected output (typical), the tail of `dotnet build` and `dotnet test`, the health call and the conformance lines that are new in this chapter (the other lines pass as before):
```text
    0 Error(s)
Passed!  - Failed: 0, Passed: <total>, Skipped: 0, Total: <total>
{"status":"ok","version":"1.0.0","database":"up"}
PASS  403 for member on admin route (bob (member) gets 403 on the audit log and on creating a team)
PASS  audit log (task create and update are in the audit trail)
PASS  cleanup (team deleted, then 404)
18 passed, 0 failed
```

**Failure drill (optional).** In a scratch copy make `TaskAssignedHandler` throw `new InvalidOperationException("boom")` at the top, run the reassign again and watch the log: `Handler failed for tasks.task-assigned.v1`, then retries 5, 10, 20 and 40 seconds later, then the row gets a `dead_at`. The other messages, including the audit entry, keep flowing.

## How it works
1. **Write.** The endpoint changes its data and `Publish`es events; one `SaveChangesAsync` commits both.
2. **Pickup.** The loop (or a drain) locks pending rows with `SKIP LOCKED`, finds the handlers by event name and runs them in a fresh scope.
3. **Handle.** `InboxHandler` inserts the inbox row, the handler adds its changes, one commit. A repeat hits the primary key and returns.
4. **Mark.** After all handlers succeeded the outbox row gets `processed_at`. A failure schedules a retry with backoff; the fifth failure dead-letters it.
5. **What is guaranteed.** Every committed event is eventually delivered at least once (if the process keeps running or restarts); the effects are applied at most once per handler. What is **not** guaranteed: delivery order across modules (each outbox is ordered by `seq`, the modules are drained one after the other), and delivery *time*.
6. **Why the single process helps and hurts.** It lets the dispatcher call handlers directly and lets us offer a drain. It also hides failure modes: no network, no broker outage, no timeout. Chapter 6 lists what you would add when the handler call becomes a message on a bus.
7. **Misconception to drop:** "the outbox makes events exactly-once". It makes *publishing* atomic with the data change. Delivery stays at-least-once; exactly-once effects come from idempotent handlers.

## Try it
Starter in `exercise/starter`, solution in `exercise/solution`: a webhook sender.

1. **Guided.** Copy `exercise/starter/src/Notifications/Sending/WebhookNotificationSender.cs` into `src/Notifications/Sending/`. Fill `TODO 1` and `TODO 2`: post `{ kind, userId, taskId }` as JSON to the configured address and fail loudly on a non-success status. The message text must **not** be sent.
2. **Change.** Do `TODO 3`: add a `"Webhook"` case to `NotificationsModule`. It must refuse to start unless `Notifications:Webhook:Url` is an absolute **https** address, and use an `HttpClient` with a five second timeout. Why https only, and why must the address come from configuration and never from an event?
3. **Stretch (no single answer).** The outbox tables only grow. Design the clean-up: which rows may be deleted, how old, by whom (the dispatcher? a scheduled SQL job? a retention setting), and what you would keep for an investigation. What privilege does `tasks_app` need, and is that acceptable?

<details><summary>Solution</summary>

**File: `src/Notifications/Sending/WebhookNotificationSender.cs`**
```csharp
using System.Net.Http.Json;
using Microsoft.Extensions.Options;
using TasksTeams.Notifications.Data;

namespace TasksTeams.Notifications.Sending;

internal sealed class WebhookOptions
{
    public string Url { get; init; } = "";
}

// Posts a small JSON document to the webhook address from the settings. The message text is not sent: it contains a task title.
internal sealed class WebhookNotificationSender(HttpClient http, IOptions<WebhookOptions> options) : INotificationSender
{
    public async Task SendAsync(Notification notification, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync(options.Value.Url,
            new { kind = notification.Kind, userId = notification.UserId, taskId = notification.TaskId }, ct);
        response.EnsureSuccessStatusCode();
    }
}
```
**File: `src/Notifications/NotificationsModule.cs`** (the only change is the new `case "Webhook"` and the default message)
```csharp
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TasksTeams.BuildingBlocks.Data;
using TasksTeams.BuildingBlocks.Messaging;
using TasksTeams.Notifications.Data;
using TasksTeams.Notifications.Handlers;
using TasksTeams.Notifications.Sending;
using TasksTeams.SharedKernel;
using TasksTeams.Tasks.Contracts;

namespace TasksTeams.Notifications;

internal static class ModuleInfo
{
    public const string Name = "Notifications";
    public const string Schema = "notifications";
}

public static class NotificationsModule
{
    public static Assembly Assembly => typeof(NotificationsModule).Assembly;

    public static IServiceCollection AddNotificationsModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<NotificationsDbContext>((provider, options) =>
            options.UseNpgsql(provider.GetRequiredService<NpgsqlDataSource>()));
        services.AddSingleton(new ModuleMigrations(ModuleInfo.Schema, Assembly));

        // Which sender runs is a setting. A wrong value stops start-up instead of silently dropping notifications.
        switch (configuration["Notifications:Sender"] ?? "Log")
        {
            case "Log":
                services.AddScoped<INotificationSender, LogNotificationSender>();
                break;
            case "Webhook":
                // The address comes from configuration only, never from a request or an event (OWASP API7).
                var url = configuration["Notifications:Webhook:Url"];
                if (!Uri.TryCreate(url, UriKind.Absolute, out var address) || address.Scheme != Uri.UriSchemeHttps)
                {
                    throw new InvalidOperationException("Notifications:Webhook:Url must be an absolute https address.");
                }
                services.Configure<WebhookOptions>(configuration.GetSection("Notifications:Webhook"));
                services.AddHttpClient<INotificationSender, WebhookNotificationSender>(client => client.Timeout = TimeSpan.FromSeconds(5));
                break;
            default:
                throw new InvalidOperationException("Notifications:Sender must be Log or Webhook.");
        }

        // The module consumes three events and publishes none.
        services.AddEventHandler<EntityChanged, EntityChangedHandler>();
        services.AddEventHandler<TaskAssigned, TaskAssignedHandler>();
        services.AddEventHandler<TaskCompleted, TaskCompletedHandler>();
        return services;
    }
}
```
Https only because the call leaves the machine and carries user ids; from configuration only because an address taken from data would let an attacker who can create a task make the server call any URL (server-side request forgery, OWASP API7). For the stretch: delete rows with `processed_at` older than a retention period in a scheduled SQL job run by the admin role (`DELETE FROM tasks.outbox_messages WHERE processed_at < now() - interval '...'`), keep dead letters until a human decides, and never give `tasks_app` extra privileges for it.

</details>

## Check yourself
1. A handler commits its work and the process crashes before the dispatcher marks the outbox row processed. What happens at the next start? <details><summary>Answer</summary>The row is still pending and is delivered again; the handler's inbox insert hits the primary key and returns, so the effect is not applied twice.</details>
2. Why is `available_at` moved by `5 * power(2, attempts)` seconds? <details><summary>Answer</summary>Exponential backoff gives a failing dependency time to recover without hammering it: 5, 10, 20, 40 seconds, then dead letter.</details>
3. **Predict:** alice completes a task that she created herself. How many outbox rows and notifications result? <details><summary>Answer</summary>Two outbox rows (`EntityChanged` and `TaskCompleted`); one audit row; no notification, because `CreatedBy == CompletedBy` makes `TaskCompletedHandler` return early.</details>
4. Why does `ListAuditEndpoint` call `drain.DrainAsync` and what happens to that line in a microservice? <details><summary>Answer</summary>It makes the audit log show the caller's own recent writes. In a separate service the call cannot exist; the log lags by the delivery time and that must be documented.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| `No handler subscribes to ...` in the log | A module did not call `AddEventHandler`, or the event name differs | Check the `[IntegrationEvent("...")]` name and the registration |
| `relation "tasks.processed_messages" does not exist` (typical message) | `V002_inbox.sql` was not applied (migrations off, or an old volume) | Run with `Database__RunMigrations=true`, or `down -v` and start again |
| Notifications table stays empty | The dispatcher is not registered (forgot `AddOutboxDispatcher`) or the event name does not match | Registration order in `Program.cs`; look for `Delivered` lines |
| The audit check fails by a hair | The drain was skipped (the endpoint changed) or a handler keeps failing | Read the `Handler failed` lines; query `last_error` in `outbox_messages` |
| `permission denied for table audit_log` when the app writes in a handler | You granted the wrong privilege; `INSERT` is needed, `UPDATE` is deliberately missing | Fix the `GRANT` in a **new** migration |
| A message never gets delivered and `dead_at` is set | It failed `MaxAttempts` times | Fix the cause, then `UPDATE ... SET dead_at = NULL, attempts = 0, available_at = now()` as the admin role |
| The same notification twice | The handler does not derive from `InboxHandler` (the test `Every_handler_derives_from_InboxHandler` fails first) | Derive from it |

## Best practice
Make the publish atomic with the data change, make the consumer idempotent, and treat the broker (here a loop) as unreliable by design. Source: Microservices.io, "Transactional outbox" https://microservices.io/patterns/data/transactional-outbox.html and PostgreSQL `SELECT ... FOR UPDATE SKIP LOCKED` https://www.postgresql.org/docs/17/sql-select.html#SQL-FOR-UPDATE-SHARE.

## Going further
- [Design 301 domain events, outbox and saga](../../../../tutorials/design/301-super-hero-to-legendary/phase-1-application-patterns/05-domain-events-outbox-and-saga.md): when an event chain needs compensation (a saga), this design is where you would add it.
- Read the official guide to hosted services https://learn.microsoft.com/aspnet/core/fundamentals/host/hosted-services for the lifetime rules of `BackgroundService`.
- Notice what is *missing*: a notifications read API. The contract has none; adding `GET /v1/notifications` would be an additive v1 change that every backend and client would have to agree on.

## Summary
- You wrote the idempotent inbox handler base and the registry that routes events by stable name.
- You wrote a dispatcher with locking, retries, exponential backoff and a dead-letter state, and a drain for read-your-writes.
- You built the Notifications module: audit trail with append-only privileges, notifications, a pluggable sender.
- You replaced the cascade across modules with an event handler and reached `18 passed, 0 failed` on the host.
- You named the costs: eventual consistency, no cross-module ordering, and a drain that cannot survive extraction.

## Next lesson
06. Observability, Docker and the path to microservices: logs with correlation ids, OpenTelemetry, health endpoints, a non-root image, Compose, and the extraction guide.

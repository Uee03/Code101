---
track: capstone
level: 301
phase: 6
phase_name: ship
lesson: 06
title: "Observability, Docker, conformance and the path to microservices"
time: 120 min
prerequisites: [capstone-backend-monolith-05]
versions: { dotnet_sdk: "11.0.100", docker: "29.9.3", compose: "5.7.0", opentelemetry: "1.21.0", jaeger: "2.23.0", postgres: "17", keycloak: "26.8.2" }
verified: 2026-12-07 on Windows 11
source: capstones/backend-monolith/source/phase-6-ship/06-observability-and-ship/
assets: []
---

# 06. Observability, Docker, conformance and the path to microservices


## What you will be able to do
By the end of this lesson you will be able to:
- **add** structured logs with a correlation id, OpenTelemetry traces and metrics, and liveness and readiness endpoints;
- **ship** the monolith as a non-root, multi-stage image with a one-off migration job, and **run** the conformance script against the container;
- **explain**, for each module, the seam, the data to move, the events that become messages and the first extraction step;
- **decide** between staying a monolith and extracting a service, with a measurement plan instead of opinions.

## Recap
1. Why does the API container no longer need the admin database password? <details><summary>Answer</summary>This chapter moves migrations into a one-off job (`--migrate-only`), so only that job holds the admin connection string.</details>
2. What does `GET /v1/audit-log` do before it reads, and why? <details><summary>Answer</summary>It drains the outbox so that the caller's own recent writes are visible (read your writes).</details>
3. What state did chapter 05 end in? <details><summary>Answer</summary>`18 passed, 0 failed` with the Host running on your machine.</details>

## Why it matters
A monolith that you cannot see inside is a black box with one door. When a request is slow you need to know **which module, which query, which contract call**: the one place where "it is all one process" hurts. And a project you cannot ship in a small, locked container is a lab experiment. This chapter makes the process observable and shippable, then uses what you can now see to answer the question every monolith meets sooner or later: *should this module be its own service?*

## What you will build
- **Logs:** `RequestLoggingMiddleware` with a correlation id that follows the request into every log line.
- **Telemetry:** `TelemetrySetup` (OpenTelemetry traces and metrics; exporter off, console or OTLP) and `OutboxMetrics` (delivered, failed, dead-lettered, pending).
- **Health:** `/health`, `/health/ready` (database) and `/health/live` (process only).
- **Shipping:** a two-stage `Dockerfile`, a `.dockerignore`, the `migrate` job, the `api` service, and a Jaeger profile in `docker-compose.yml`.
- **Reading:** the path to microservices, a decision guide and a measurement plan (text, no code).

Expected final state: `docker compose -p monolith up -d --build --wait` then `python scripts/conformance.py` prints `18 passed, 0 failed` against the container on port 8000.

## Before you start
- **Previous work:** chapter 05 finished, so `monolith` builds, `dotnet test` passes and the conformance script printed `18 passed, 0 failed` with the Host on your machine. If you skipped it, copy the finished chapter 05 project into `monolith` (PowerShell; replace `<repo>` with your clone of https://github.com/Uee03/Code101, for example `C:\code\Code101`; see the [README, section 2](../../README.md#2-get-the-code)):
  ```powershell
  New-Item -ItemType Directory -Force monolith | Out-Null
  Copy-Item -Recurse -Force "<repo>\capstones\backend-monolith\source\phase-5-events\05-events-and-notifications\code\*" monolith\
  ```
  macOS and Linux: `mkdir -p monolith && cp -R "<repo>/capstones/backend-monolith/source/phase-5-events/05-events-and-notifications/code/." monolith/`.
- **Where you work:** the folder `monolith`, which holds `docker-compose.yml`. Shell: PowerShell on Windows; macOS and Linux use the same commands with `curl` instead of `curl.exe` and `python3` instead of `python`.
- **Tools** ([README, section 1](../../README.md#1-what-to-install)): Docker Desktop with the engine running (`docker info` prints a `Server:` section; `docker compose version` prints `Docker Compose version v` and a number), Python 3.10 or newer (`python --version`; macOS and Linux `python3 --version`), .NET SDK 11.0.x only for the exercise (`dotnet --version` starts with `11.0`).
- **Ports:** 5432, 8180 and 8000 free: stop the Host of the earlier chapters (Ctrl+C) and remove the old stack (`docker compose -p monolith down -v --remove-orphans`); this chapter starts the API in Docker. Port 16686 is needed only for Jaeger.
- **Time:** about 120 minutes; break after Step 4 (everything runs), resume with the reading section.
- **Source pack (optional):** every new or changed file is shown in full; unchanged ones are not repeated. The finished code, the exercise starter and the solution are in the repository under `capstones/backend-monolith/source/phase-6-ship/06-observability-and-ship/`.
- **Recommended reading, not required:** [C# 301 observability with OpenTelemetry](../../../../tutorials/csharp/301-super-hero-to-legendary/phase-3-resilience-and-messaging/08-observability-with-opentelemetry.md), [Design 301 monolith to microservices](../../../../tutorials/design/301-super-hero-to-legendary/phase-6-evolution/17-monolith-to-microservices.md) and [C# 301 modular monolith to microservices](../../../../tutorials/csharp/301-super-hero-to-legendary/phase-4-production/09-modular-monolith-to-microservices.md).

New terms (see the [glossary](../../GLOSSARY.md)): **correlation id**, **trace and span**, **metric**, **OpenTelemetry**, **OTLP**, **liveness and readiness**, **multi-stage build**, **strangler**.

## Steps
In `monolith`, create the one new folder of this chapter. Windows PowerShell: `New-Item -ItemType Directory -Force src/Host/Observability | Out-Null`; macOS and Linux: `mkdir -p src/Host/Observability`. Expected: no output.

### Step 1. Logs with a correlation id
**File: `src/Host/Middleware/RequestLoggingMiddleware.cs`**
```csharp
using System.Diagnostics;
using System.Security.Claims;

namespace TasksTeams.Host.Middleware;

// One log line per request, as structured fields: method, path, status, time, user id and trace id; the correlation id is
// attached to every log line written while the request runs (a logging scope). It logs the path but never the query string,
// headers or body, so tokens, search terms and personal data stay out of the logs.
public sealed class RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
{
    public const string HeaderName = "X-Correlation-Id";

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = ReadOrCreate(context);
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = correlationId;
            return Task.CompletedTask;
        });
        Activity.Current?.SetTag("correlation.id", correlationId);
        using (logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = correlationId }))
        {
            var started = Stopwatch.GetTimestamp();
            try
            {
                await next(context);
            }
            finally
            {
                // Probes call /health every few seconds: keep them out of the information level.
                var level = context.Request.Path.StartsWithSegments("/health") ? LogLevel.Debug : LogLevel.Information;
                logger.Log(level, "{Method} {Path} {Status} {ElapsedMs}ms user={UserId} trace={TraceId}",
                    context.Request.Method, context.Request.Path.Value, context.Response.StatusCode,
                    (long)Stopwatch.GetElapsedTime(started).TotalMilliseconds,
                    context.User.FindFirstValue("sub") ?? "-", Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier);
            }
        }
    }

    // A caller may bring its own correlation id so that one id follows a request through several systems.
    // It is accepted only when it is short and made of safe characters; anything else could forge log lines.
    private static string ReadOrCreate(HttpContext context)
    {
        var supplied = context.Request.Headers[HeaderName].FirstOrDefault();
        return supplied is { Length: >= 8 and <= 64 } && supplied.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.')
            ? supplied
            : Guid.NewGuid().ToString("N");
    }
}
```
A **correlation id** is one label on every log line of one request, and optionally across systems. A **logging scope** (`BeginScope`) attaches it automatically to every line written inside the `using` block, in any class (the outbox handlers run later, in another scope, so they do not carry it: chapter 6 does not pretend otherwise). The middleware accepts a caller's id only if it is 8 to 64 safe characters: a header with a newline could otherwise forge extra log lines. It logs the **path without the query**: search text is user data.

### Step 2. Traces and metrics
**File: `src/BuildingBlocks/Messaging/OutboxMetrics.cs`**
```csharp
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace TasksTeams.BuildingBlocks.Messaging;

// The numbers and spans of the outbox. Names are constants so the Host can subscribe to them without a reference to a type.
public static class OutboxMetrics
{
    public const string MeterName = "TasksTeams.Outbox";
    public const string ActivitySourceName = "TasksTeams.Outbox";

    public static readonly ActivitySource Source = new(ActivitySourceName);

    private static readonly Meter Meter = new(MeterName);
    private static readonly ConcurrentDictionary<string, long> Pending = new();

    public static readonly Counter<long> Delivered =
        Meter.CreateCounter<long>("outbox.delivered", description: "Messages delivered to all their handlers");

    public static readonly Counter<long> Failed =
        Meter.CreateCounter<long>("outbox.failed", description: "Delivery attempts that failed and will be retried or dead-lettered");

    public static readonly Counter<long> DeadLettered =
        Meter.CreateCounter<long>("outbox.dead_lettered", description: "Messages that used all their attempts");

    static OutboxMetrics()
    {
        Meter.CreateObservableGauge("outbox.pending",
            () => Pending.Select(entry => new Measurement<long>(entry.Value, new KeyValuePair<string, object?>("schema", entry.Key))),
            description: "Messages waiting for delivery, per module schema");
    }

    public static void SetPending(string schema, long count) => Pending[schema] = count;
}
```
.NET has the instruments built in (`System.Diagnostics.Metrics` and `ActivitySource`); **OpenTelemetry** is the standard that collects them and exports them (OTLP, the OpenTelemetry protocol). A **counter** only goes up; a **gauge** reports a current value (here: how many messages wait). `outbox.pending` is the early warning of a stuck handler. Its value is the answer to "is delivery keeping up?".

**File: `src/BuildingBlocks/Messaging/OutboxDispatcher.cs`** (replaces the chapter 5 file)
```csharp
using System.Diagnostics;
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
        var batch = new List<(Guid Id, string Type, string Payload, DateTimeOffset OccurredAt, int Attempts)>();
        await using (var select = new NpgsqlCommand(
            $"""
             SELECT id, type, payload::text, occurred_at, attempts FROM {schema}.outbox_messages
              WHERE processed_at IS NULL AND dead_at IS NULL AND available_at <= now()
              ORDER BY seq LIMIT @batch FOR UPDATE SKIP LOCKED
             """, connection, transaction))
        {
            select.Parameters.AddWithValue("batch", options.Value.BatchSize);
            await using var reader = await select.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                batch.Add((reader.GetGuid(0), reader.GetString(1), reader.GetString(2), reader.GetFieldValue<DateTimeOffset>(3),
                    reader.GetInt32(4)));
            }
        }
        foreach (var message in batch)
        {
            var error = await DeliverAsync(message.Id, message.Type, message.Payload, message.OccurredAt, ct);
            var tag = new KeyValuePair<string, object?>("event", message.Type);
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
            if (error is null)
            {
                OutboxMetrics.Delivered.Add(1, tag);
            }
            else
            {
                update.Parameters.AddWithValue("error", error);
                update.Parameters.AddWithValue("max", options.Value.MaxAttempts);
                OutboxMetrics.Failed.Add(1, tag);
                if (message.Attempts + 1 >= options.Value.MaxAttempts)
                {
                    OutboxMetrics.DeadLettered.Add(1, tag);
                    logger.LogError("Message {MessageId} of {Event} is dead-lettered after {Attempts} attempts: {Error}",
                        message.Id, message.Type, message.Attempts + 1, error);
                }
            }
            await update.ExecuteNonQueryAsync(ct);
        }
        await using (var pending = new NpgsqlCommand(
            $"SELECT count(*) FROM {schema}.outbox_messages WHERE processed_at IS NULL AND dead_at IS NULL", connection, transaction))
        {
            OutboxMetrics.SetPending(schema, (long)(await pending.ExecuteScalarAsync(ct))!);
        }
        await transaction.CommitAsync(ct);
        return batch.Count;
    }

    // Returns null when every handler succeeded, otherwise a short description of the failure.
    private async Task<string?> DeliverAsync(Guid id, string type, string payload, DateTimeOffset occurredAt, CancellationToken ct)
    {
        using var activity = OutboxMetrics.Source.StartActivity($"outbox deliver {type}");
        activity?.SetTag("messaging.message.id", id);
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
            activity?.SetStatus(ActivityStatusCode.Error);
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
The dispatcher from chapter 5 gains four things: it reads `attempts` so it knows when a failure is the **last** one (and logs it at error level), it counts delivered, failed and dead-lettered messages with the event name as a **tag** (a label that lets a dashboard split the counter), it sets the `outbox.pending` gauge from a count taken in the same transaction, and every delivery runs inside a span `outbox deliver <event>` that marks itself as failed on an exception.

**File: `src/Host/TasksTeams.Host.csproj`** (replaces the chapter 1 file)
```xml
<Project Sdk="Microsoft.NET.Sdk.Web">

  <ItemGroup>
    <PackageReference Include="FastEndpoints" />
    <PackageReference Include="Npgsql.OpenTelemetry" />
    <PackageReference Include="OpenTelemetry.Exporter.Console" />
    <PackageReference Include="OpenTelemetry.Exporter.OpenTelemetryProtocol" />
    <PackageReference Include="OpenTelemetry.Extensions.Hosting" />
    <PackageReference Include="OpenTelemetry.Instrumentation.AspNetCore" />
    <PackageReference Include="OpenTelemetry.Instrumentation.Http" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\BuildingBlocks\TasksTeams.BuildingBlocks.csproj" />
    <ProjectReference Include="..\Identity.Contracts\TasksTeams.Identity.Contracts.csproj" />
    <ProjectReference Include="..\Teams.Contracts\TasksTeams.Teams.Contracts.csproj" />
    <ProjectReference Include="..\Identity\TasksTeams.Identity.csproj" />
    <ProjectReference Include="..\Teams\TasksTeams.Teams.csproj" />
    <ProjectReference Include="..\Tasks\TasksTeams.Tasks.csproj" />
    <ProjectReference Include="..\Notifications\TasksTeams.Notifications.csproj" />
  </ItemGroup>

</Project>
```
Only the **Host** takes the OpenTelemetry packages: modules emit through the .NET built-ins and know nothing of exporters.

**File: `src/Host/Observability/TelemetrySetup.cs`**
```csharp
using Npgsql;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using TasksTeams.BuildingBlocks.Messaging;

namespace TasksTeams.Host.Observability;

public static class TelemetrySetup
{
    // Traces and metrics with OpenTelemetry. Telemetry:Exporter is "none" (default), "console" (prints spans and metrics, good for
    // learning) or "otlp" (sends them to the collector at Telemetry:OtlpEndpoint, for example Jaeger in the Compose profile).
    public static IServiceCollection AddTelemetry(this IServiceCollection services, IConfiguration configuration)
    {
        var exporter = configuration["Telemetry:Exporter"] ?? "none";
        var endpoint = configuration["Telemetry:OtlpEndpoint"];
        if (exporter is not ("none" or "console" or "otlp"))
        {
            throw new InvalidOperationException("Telemetry:Exporter must be none, console or otlp.");
        }
        if (exporter == "otlp" && !Uri.TryCreate(endpoint, UriKind.Absolute, out _))
        {
            throw new InvalidOperationException("Telemetry:OtlpEndpoint must be an absolute address when the exporter is otlp.");
        }

        services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService("tasksteams-monolith", serviceVersion: "1.0.0"))
            .WithTracing(tracing =>
            {
                tracing
                    .AddAspNetCoreInstrumentation(options =>
                        options.Filter = context => !context.Request.Path.StartsWithSegments("/health"))
                    .AddHttpClientInstrumentation()
                    .AddNpgsql()
                    .AddSource(OutboxMetrics.ActivitySourceName);
                if (exporter == "console")
                {
                    tracing.AddConsoleExporter();
                }
                else if (exporter == "otlp")
                {
                    tracing.AddOtlpExporter(options => options.Endpoint = new Uri(endpoint!));
                }
            })
            .WithMetrics(metrics =>
            {
                metrics
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddMeter(OutboxMetrics.MeterName, "Npgsql");
                if (exporter == "console")
                {
                    metrics.AddConsoleExporter();
                }
                else if (exporter == "otlp")
                {
                    metrics.AddOtlpExporter(options => options.Endpoint = new Uri(endpoint!));
                }
            });
        return services;
    }
}
```
A **trace** is the story of one request: a tree of **spans** (the HTTP request, then each SQL command, then the outbox delivery). Three instrumentations produce spans for free: ASP.NET Core (the request), HttpClient (outgoing calls: none yet, but the webhook sender would appear) and Npgsql (every SQL command, from the Npgsql package). `AddSource` and `AddMeter` subscribe to our own outbox names. Health probes are filtered out of the traces. The exporter is a setting that is validated at start-up: a typo or a missing endpoint stops the process instead of silently dropping telemetry. **Where would the monolith make a call chain visible?** A reassign request shows one trace with the ASP.NET Core span and a handful of Npgsql spans: the calls to `ITeamsApi` appear as SQL spans of the `teams` schema inside the same trace. In a microservice they would be HTTP spans to another service.

### Step 3. Health, start-up and settings
**File: `src/Host/Endpoints/HealthEndpoint.cs`** (replaces the chapter 2 file)
```csharp
using FastEndpoints;
using Npgsql;

namespace TasksTeams.Host.Endpoints;

public sealed record HealthResponse(string Status, string Version, string Database);

// GET /health (the contract's) and GET /health/ready (the same answer, for orchestrators): liveness plus a database check.
// Public, so Docker and load balancers can call it without a token. Migrations have finished before the first request
// is accepted (the migrator is the first hosted service), so "database up" also means "schema ready".
public sealed class HealthEndpoint(NpgsqlDataSource dataSource) : EndpointWithoutRequest<HealthResponse>
{
    public override void Configure()
    {
        Get("/health", "/health/ready");
        AllowAnonymous();
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var up = true;
        try
        {
            await using var command = dataSource.CreateCommand("SELECT 1");
            await command.ExecuteScalarAsync(ct);
        }
        catch (Exception) when (!ct.IsCancellationRequested)
        {
            up = false;
        }
        await Send.ResponseAsync(new HealthResponse(up ? "ok" : "degraded", "1.0.0", up ? "up" : "down"),
            up ? StatusCodes.Status200OK : StatusCodes.Status503ServiceUnavailable, ct);
    }
}
```

**File: `src/Host/Endpoints/LiveEndpoint.cs`**
```csharp
using FastEndpoints;

namespace TasksTeams.Host.Endpoints;

public sealed record LiveResponse(string Status);

// GET /health/live: the process is running and can answer. No database: if the database is down, restarting this process
// would not help, so a liveness probe must not depend on it.
public sealed class LiveEndpoint : EndpointWithoutRequest<LiveResponse>
{
    public override void Configure()
    {
        Get("/health/live");
        AllowAnonymous();
    }

    public override Task HandleAsync(CancellationToken ct) => Send.OkAsync(new LiveResponse("ok"), ct);
}
```
**Liveness** asks "should I restart this process?"; **readiness** asks "should traffic be sent to it?". Mixing them is a classic outage: a liveness probe that checks the database restarts every healthy API pod when the database blips.

**File: `src/Host/Program.cs`** (replaces the chapter 5 file)
```csharp
using System.Text.Json.Serialization;
using FastEndpoints;
using TasksTeams.BuildingBlocks.Data;
using TasksTeams.BuildingBlocks.Messaging;
using TasksTeams.BuildingBlocks.Problems;
using TasksTeams.Host.Middleware;
using TasksTeams.Host.Observability;
using TasksTeams.Host.Problems;
using TasksTeams.Identity;
using TasksTeams.Notifications;
using TasksTeams.Tasks;
using TasksTeams.Teams;

var builder = WebApplication.CreateBuilder(args);

// Logs as one JSON object per line, easy for a log collector to read. Scopes carry the correlation id into every line.
builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole(options => options.IncludeScopes = true);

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
builder.Services.AddTelemetry(builder.Configuration);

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

// "TasksTeams.Host.dll --migrate-only" applies the migrations and exits: a one-off job that holds the admin credentials,
// so that the API containers can run without them.
if (args.Contains("--migrate-only"))
{
    var migrator = app.Services.GetServices<IHostedService>().OfType<SqlMigrator>().Single();
    await migrator.StartAsync(CancellationToken.None);
    return;
}

app.UseMiddleware<RequestLoggingMiddleware>();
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
Three changes: scopes switched on in the JSON logger (that is what prints `CorrelationId`), `AddTelemetry`, and the `--migrate-only` branch. The request logger is the **first** middleware so its timing includes everything below it, including error handling. The migration branch builds the host (so all settings and modules are registered), runs only the migrator and returns before any request is served.

**File: `src/Host/appsettings.json`** (replaces the chapter 5 file)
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
  "Telemetry": {
    "Exporter": "none",
    "OtlpEndpoint": ""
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

### Step 4. The image, the job and Compose
**File: `Dockerfile`**
```dockerfile
# syntax=docker/dockerfile:1

# Stage 1: build with the SDK image (compiler, NuGet, about 1 GB). Nothing from this stage ships except the published output.
FROM mcr.microsoft.com/dotnet/sdk:11.0.100-alpine3.24 AS build
WORKDIR /src

# The three files at the solution root decide the SDK, the language settings and the package versions of every project.
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/ src/

# Restore and publish the Host: the other nine projects come along as project references.
RUN dotnet restore src/Host/TasksTeams.Host.csproj
RUN dotnet publish src/Host/TasksTeams.Host.csproj -c Release --no-restore -o /app/publish /p:UseAppHost=false

# Stage 2: run on the small ASP.NET runtime image (no SDK, no compiler, no shell tools beyond Alpine's busybox).
FROM mcr.microsoft.com/dotnet/aspnet:11.0.0-alpine3.24 AS runtime
WORKDIR /app
COPY --from=build /app/publish ./

# Listen on all interfaces inside the container; Compose decides what the host can reach (127.0.0.1:8000 only).
# The key is Urls, the same key appsettings.json uses: a setting in appsettings.json beats ASPNETCORE_URLS.
ENV Urls=http://0.0.0.0:8000 \
    DOTNET_EnableDiagnostics=0
EXPOSE 8000

# The base image defines the unprivileged user "app" and sets APP_UID; never run the service as root.
USER $APP_UID
ENTRYPOINT ["dotnet", "TasksTeams.Host.dll"]
```
A **multi-stage build** uses a big image to compile and a small one to run: the SDK and the compiler never reach production. `USER $APP_UID` drops root (the aspnet base image defines the unprivileged user `app`). **Trade-off, stated:** `COPY src/ src/` before `restore` means any source change repeats the restore; copying each `.csproj` first would cache it, at the price of ten extra `COPY` lines that must be kept in step with the solution. For a lab, simple wins; for CI at scale, measure the build time and decide.

**File: `.dockerignore`**
```text
.git
.gitignore
.env
*.md
Dockerfile
docker-compose*.yml
db/
keycloak/
scripts/
requests/
tests/
openapi.yaml
**/bin/
**/obj/
```
Keeps secrets (`.env`), build output and everything the image does not need out of the build context.

**File: `.env.example`**
```text
# Disposable local practice only. Never reuse these values for a real system.
POSTGRES_DB=tasksteams
POSTGRES_USER=tasks_admin
POSTGRES_PASSWORD=tasks_admin_local_only
POSTGRES_PORT=5432
KEYCLOAK_ADMIN=kcadmin
KEYCLOAK_ADMIN_PASSWORD=kcadmin_local_only
KEYCLOAK_PORT=8180
TASKS_NETWORK=tasksteams-net
API_PORT=8000
TASKS_APP_PASSWORD=tasks_app_local_only
# none, console or otlp. Use otlp together with: docker compose --profile observability up
TELEMETRY_EXPORTER=none
```

**File: `docker-compose.yml`** (replaces the chapter 2 file)
```yaml
services:
  db:
    image: postgres:17-alpine
    environment:
      POSTGRES_DB: ${POSTGRES_DB}
      POSTGRES_USER: ${POSTGRES_USER}
      POSTGRES_PASSWORD: ${POSTGRES_PASSWORD}
    ports:
      - "127.0.0.1:${POSTGRES_PORT:-5432}:5432"
    volumes:
      - pg_data:/var/lib/postgresql/data
      - ./db/init:/docker-entrypoint-initdb.d:ro
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -h 127.0.0.1 -U $$POSTGRES_USER -d $$POSTGRES_DB"]
      interval: 3s
      timeout: 3s
      retries: 30
      start_period: 5s
    networks:
      - tasksteams
  keycloak:
    image: quay.io/keycloak/keycloak:26.8.2
    command: ["start-dev", "--import-realm"]
    environment:
      KC_BOOTSTRAP_ADMIN_USERNAME: ${KEYCLOAK_ADMIN}
      KC_BOOTSTRAP_ADMIN_PASSWORD: ${KEYCLOAK_ADMIN_PASSWORD}
      KC_HOSTNAME: http://localhost:${KEYCLOAK_PORT:-8180}
      KC_HOSTNAME_BACKCHANNEL_DYNAMIC: "true"
      KC_HEALTH_ENABLED: "true"
    ports:
      - "127.0.0.1:${KEYCLOAK_PORT:-8180}:8080"
    volumes:
      - ./keycloak/realm-tasksteams.json:/opt/keycloak/data/import/realm-tasksteams.json:ro
    healthcheck:
      test: ["CMD", "bash", "-c", "exec 3<>/dev/tcp/127.0.0.1/9000 && printf 'GET /health/ready HTTP/1.1\\r\\nHost: localhost\\r\\nConnection: close\\r\\n\\r\\n' >&3 && grep -q UP <&3"]
      interval: 5s
      timeout: 5s
      retries: 60
      start_period: 30s
    networks:
      - tasksteams
  migrate:
    build:
      context: .
    image: code101/tasksteams-backend-monolith:1.0
    command: ["--migrate-only"]
    environment:
      ConnectionStrings__App: "Host=db;Port=5432;Database=${POSTGRES_DB};Username=tasks_app;Password=${TASKS_APP_PASSWORD};Timeout=5"
      ConnectionStrings__Migrations: "Host=db;Port=5432;Database=${POSTGRES_DB};Username=${POSTGRES_USER};Password=${POSTGRES_PASSWORD};Timeout=5"
      Database__RunMigrations: "true"
      Database__Seed: "true"
      Auth__Issuer: "http://localhost:${KEYCLOAK_PORT:-8180}/realms/tasksteams"
      Auth__MetadataAddress: "http://keycloak:8080/realms/tasksteams/.well-known/openid-configuration"
    depends_on:
      db:
        condition: service_healthy
    read_only: true
    tmpfs:
      - /tmp
    cap_drop:
      - ALL
    security_opt:
      - no-new-privileges:true
    restart: "no"
    networks:
      - tasksteams
  api:
    image: code101/tasksteams-backend-monolith:1.0
    environment:
      ConnectionStrings__App: "Host=db;Port=5432;Database=${POSTGRES_DB};Username=tasks_app;Password=${TASKS_APP_PASSWORD};Timeout=5"
      Database__RunMigrations: "false"
      Auth__Mode: "Jwt"
      Auth__Issuer: "http://localhost:${KEYCLOAK_PORT:-8180}/realms/tasksteams"
      Auth__MetadataAddress: "http://keycloak:8080/realms/tasksteams/.well-known/openid-configuration"
      Auth__RequireHttpsMetadata: "false"
      Telemetry__Exporter: "${TELEMETRY_EXPORTER:-none}"
      Telemetry__OtlpEndpoint: "http://jaeger:4317"
    ports:
      - "127.0.0.1:${API_PORT:-8000}:8000"
    depends_on:
      db:
        condition: service_healthy
      keycloak:
        condition: service_healthy
      migrate:
        condition: service_completed_successfully
    healthcheck:
      test: ["CMD", "wget", "-q", "-O", "/dev/null", "http://127.0.0.1:8000/health/live"]
      interval: 5s
      timeout: 3s
      retries: 12
      start_period: 5s
    read_only: true
    tmpfs:
      - /tmp
    cap_drop:
      - ALL
    security_opt:
      - no-new-privileges:true
    restart: unless-stopped
    networks:
      - tasksteams
  jaeger:
    image: jaegertracing/jaeger:2.23.0
    profiles: ["observability"]
    ports:
      - "127.0.0.1:16686:16686"
    networks:
      - tasksteams
networks:
  tasksteams:
    name: ${TASKS_NETWORK:-tasksteams-net}
volumes:
  pg_data:
```
Line by line, only what is new. `migrate` builds the image (`build: context: .`) and runs it with the argument `--migrate-only`: it gets the **admin** connection string and the seed switch, applies the migrations and **exits**; `restart: "no"` keeps it from restarting. `api` uses the same image, has **no admin credentials** and `Database__RunMigrations=false`, and starts only after `migrate` ended successfully (`service_completed_successfully`). Both are `read_only` with a small `tmpfs` for `/tmp`, drop **all** Linux capabilities (`cap_drop: ALL`) and forbid gaining privileges (`no-new-privileges`). The published port is loopback only. The environment names are the ones of the other backends; `Telemetry__OtlpEndpoint` points to the `jaeger` service **by name on the Compose network**, so no OTLP port is published to your machine. `jaeger` has `profiles: ["observability"]`: it starts only when you ask for that profile (Jaeger's UI listens on `127.0.0.1:16686`).

## Run it
Folder: `monolith` (it holds `docker-compose.yml`). Shell: PowerShell on Windows (macOS and Linux: `curl` instead of `curl.exe`, `python3` instead of `python`). Stop the Host of the earlier chapters and its Compose stack first (`docker compose -p monolith down -v --remove-orphans`), because this chapter starts the API in Docker on the same ports.

1. Create `.env` from the new example (it adds `TELEMETRY_EXPORTER` and replaces the `.env` of the earlier chapters; nothing is printed). Windows PowerShell below; macOS and Linux use `cp .env.example .env`:
   ```powershell
   Copy-Item .env.example .env
   ```
2. Build the image and start Postgres, Keycloak, the migration job and the API. The first build downloads the base images and compiles the solution, so it takes several minutes. Expected (typical): `Healthy` for `monolith-db-1`, `monolith-keycloak-1` and `monolith-api-1`, and `monolith-migrate-1` finished:
   ```powershell
   docker compose -p monolith up -d --build --wait
   ```
3. Call the API, read the log of the migration job and of the API, run the conformance script and inspect the container. The logs are JSON lines; the sentence you look for is the `Message` member:
   ```powershell
   curl.exe -s http://127.0.0.1:8000/health
   curl.exe -s http://127.0.0.1:8000/health/live http://127.0.0.1:8000/health/ready
   curl.exe -s -i -H "X-Correlation-Id: abcdef-123456" http://127.0.0.1:8000/v1/me
   docker compose -p monolith logs migrate --no-log-prefix
   docker compose -p monolith logs api --no-log-prefix --tail 40
   python scripts/conformance.py
   docker compose -p monolith exec -T api id
   docker compose -p monolith exec -T api printenv ConnectionStrings__Migrations
   ```
4. To watch traces, restart with the OTLP exporter on and the Jaeger profile. Windows PowerShell:
   ```powershell
   $env:TELEMETRY_EXPORTER = "otlp"
   docker compose -p monolith --profile observability up -d --build --wait
   ```
   macOS and Linux: `TELEMETRY_EXPORTER=otlp docker compose -p monolith --profile observability up -d --build --wait`. Make one request that writes (for example `python scripts/call.py --as alice POST /v1/tasks/7a500000-0000-4000-8000-000000000004/reassign assigneeId=b0b00000-0000-4000-8000-000000000002 --if-match 1`), then open `http://127.0.0.1:16686` in a browser, choose the service `tasksteams-monolith`, press **Find Traces** and open the trace of `POST /v1/tasks/.../reassign`. (Jaeger's page layout is the product's; the labels may differ slightly between versions.) Close the PowerShell variable afterwards with `Remove-Item Env:TELEMETRY_EXPORTER`.
5. Clean up when done (Windows PowerShell; this removes the containers, the network, the database volume and the image):
   ```powershell
   docker compose -p monolith --profile observability down -v --remove-orphans
   docker image rm code101/tasksteams-backend-monolith:1.0
   ```


**Predict before you run.** (1) In which order do `db`, `keycloak`, `migrate` and `api` finish? (2) What does the second `curl` print, and does the log contain the token or the query string? (3) Which user does `id` show? (4) What does `printenv ConnectionStrings__Migrations` print?

Expected output (typical): (1) `db` and `keycloak` become healthy; `migrate` runs, prints `Applied identity Migrations.V001_init.sql` and so on (`teams`, `tasks` V001 and V002, `notifications`, and the seed files) and exits with code 0; then `api` starts and becomes healthy. `docker compose ps -a` lists `migrate` as `exited (0)`. (2) The first `curl` prints `{"status":"ok","version":"1.0.0","database":"up"}`. The second prints `HTTP/1.1 401 Unauthorized`, the header `X-Correlation-Id: abcdef-123456` and the problem body; the log contains a JSON line with `"CorrelationId":"abcdef-123456"` (in the scope part) and the message `GET /v1/me 401 ...ms user=- trace=...`. No token, no query string. (3) `uid=1654(app) gid=1654(app) groups=1654(app)`. (4) Nothing, and the command exits with status 1: the variable does not exist in the API container. The conformance script ends with `18 passed, 0 failed`.

Expected output (typical), the health calls, the first and last conformance lines and, for the exercise solution after you copy it over a copy of the project, the end of `dotnet test` in that folder (ids and times vary):
```text
{"status":"ok","version":"1.0.0","database":"up"}
{"status":"ok"}{"status":"ok","version":"1.0.0","database":"up"}
PASS  health (200, status ok, no token needed)
PASS  me (alice is admin, RateLimit headers present)
PASS  audit log (task create and update are in the audit trail)
PASS  cleanup (team deleted, then 404)
18 passed, 0 failed
Passed!  - Failed: 0, Passed: <total>, Skipped: 0, Total: <total>
```
The two `curl` answers of the second call follow each other without a newline, which is why they appear on one line.

## How it works
1. **Start order** (Compose): database healthy, Keycloak healthy, then the migration job runs to completion, then the API starts with a read-only filesystem and no admin credentials.
2. **One request, three signals.** The log line has the correlation id and the trace id; the trace shows ASP.NET Core and Npgsql spans; the metrics count requests and outbox messages. Join them with the ids.
3. **What the monolith hides.** In a trace of `reassign` you see one process and one set of SQL spans; the two `ITeamsApi` calls are just queries. That is the cost advantage (no network) and the observability trap (no boundary shown). Tag or name the spans around contract calls if you want to count them before extraction.
4. **What you could not see before.** `outbox.pending` growing means a handler is failing or slow; `outbox.dead_lettered` above zero means a human must look. These two metrics are your *service level indicators* for the event path.
5. **Misconception to drop:** "a green `/health` means the system works". It means the process can reach the database. Only a conformance or synthetic check proves the behaviour.

## The path to microservices (a reading section)
This is a reading section. The sibling capstone [backend-microservices](../../../backend-microservices/README.md) implements the same contract as separate services; treat what follows as the map from this code to that one. The `Host` also routes `GET /v1/audit-log` to `Notifications` (omitted from the left frame to keep it readable), and `Teams` also sends `TeamDeleted` to `Tasks`; both appear in the table below.

**Diagram 5: Extraction before and after.** Open [diagrams/05-extraction-before-after.drawio](../../diagrams/05-extraction-before-after.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it:
- Left frame, "Before": one process and one database. The `Host` calls `Identity`, `Teams` and `Tasks`; `Tasks` asks `Teams` through `ITeamsApi` in process; `Teams` and `Tasks` send events (dashed) to `Notifications` through the outbox and the in-process dispatcher.
- Right frame, "After extracting Teams and Notifications": a gateway or BFF (the old `Host`) routes to the monolith core (`Identity` and `Tasks`) and to the Teams service; the core calls the Teams service over HTTP in place of `ITeamsApi`; events (dashed) travel through a broker to the Notifications service. Green boxes are the extracted services, each with its own database.

| Module | Seam today | Data to move | Events that become messages | First extraction step | Main risk |
|--------|-----------|--------------|-----------------------------|-----------------------|-----------|
| Notifications | no inbound calls; only `GET /v1/audit-log` over HTTP | schema `notifications` (dump and restore: it references nothing) | consumes `EntityChanged`, `TaskAssigned`, `TaskCompleted` | Put a broker publisher beside the dispatcher (same outbox rows), run the module as a consumer in its own process, route `/v1/audit-log` to it, delete the drain | The audit log becomes eventually consistent for clients: write it into the contract notes |
| Identity | `IIdentityApi` (3 batched queries) | schema `identity`; or nothing: Keycloak is the real owner | none today | Replace the in-process `IIdentityApi` by an HTTP client with a cache (profiles change rarely) | A cache is a stale view: a renamed user shows the old name until it expires |
| Teams | `ITeamsApi` (2 queries) used by Tasks on **most** requests and by `/v1/me` | schema `teams` | publishes `TeamDeleted`, `EntityChanged` | Implement `ITeamsApi` as a client with a short-lived cache, timeouts and a circuit breaker; point `Teams` events at the broker | Every request now depends on Teams over a network. A cached `GetAccessAsync` keeps a removed member in the team until the cache expires: choose the lifetime on purpose |
| Tasks | consumer of `TeamDeleted`; many callers of `ITeamsApi` | schema `tasks` | publishes `TaskAssigned`, `TaskCompleted`, `EntityChanged` | **Last**: it is the busiest module and calls Teams the most | Two-service transactions are gone: "assignee is in the team" can race with a membership change |

Why the order is Notifications, Identity, Teams, Tasks: extract first the modules with **fewest synchronous callers**. The contract interface is the extraction point: `ITeamsApi` has two methods, so an `HttpTeamsApi : ITeamsApi` class can replace `TeamsApi` without touching a single endpoint. That is the payoff of chapter 1's discipline. Events are already named, versioned and idempotent, so changing the transport from "a loop reading the outbox" to "a publisher sending to a broker" does not change the handlers.

**The first extraction, in steps (Notifications).** (1) Add the broker (a container) and a publisher that reads the same outbox rows and sends them; keep the in-process dispatcher off for those event names. (2) Copy the module into its own host with its own connection string; restore the `notifications` schema into its own database. (3) Keep the old module for one release behind a setting, compare the audit rows of both for a day. (4) Route `GET /v1/audit-log` to the new service in the gateway; remove the drain call. (5) Delete the old module and the `Notifications` reference from the Host. Each step can be rolled back by a setting, and no step changes a contract used by clients.

**What you gain and what you pay.** Gain: independent deploys and scaling, isolated failures, a team per service. Pay: network failure modes (timeouts, partial failure, retries that duplicate), eventual consistency in places that were transactions, data you can no longer join, contract versioning between services, per-service build, deploy and monitoring, and a distributed tracing habit.

### When is the monolith the right answer?
Choose to **stay** a monolith when one team owns the product; when releases are not blocked by other teams; when the domain is still moving (module boundaries are guesses, and moving a boundary inside a repository is cheap, moving one between services is a migration); when you cannot yet afford the operations load of many services; and when a single database transaction per module is worth more than independent scaling. Consider **extracting** a module when it has a different scaling profile, a different release cadence or owner, a different failure-isolation need (it must stay up when others fail), a different technology need, or when the build, test or deploy time of the whole solution measurably slows the team. **Never** extract because the monolith "feels old" or because microservices are fashionable.

### What to measure before you decide (no numbers are given: none were measured)
| Question | Measure | Where to read it |
|----------|---------|------------------|
| Is the build or test time hurting? | clean build time, incremental build time, test time, per project, trend per month | CI logs; `dotnet build` timing output |
| Do modules block each other's releases? | deployment frequency, lead time for changes, change failure rate, time to restore (the four DORA measures); number of releases that contain changes of two or more modules | CI and git tags |
| Is coupling creeping in? | project references per module; contract methods per module; commits that touch two modules' folders (change coupling); architecture test failures per month | `git log --name-only`, test reports |
| Which calls would become network calls? | contract calls per request (count the SQL spans of other schemas in a trace), p95 latency of each contract method | OpenTelemetry traces |
| Is event delivery healthy? | `outbox.pending`, `outbox.failed`, `outbox.dead_lettered`, the age of the oldest pending row | metrics, `outbox_messages` |
| Does one module need its own scaling? | CPU, memory and request rate per endpoint group; database time per schema | metrics, `pg_stat_statements` |
| Is the team structure the bottleneck? | number of people touching each module per quarter | git history |
Set your own thresholds after one month of baseline and write the decision and the numbers in an ADR (architecture decision record). A decision without a measured trigger is an opinion.

## Try it
Starter in `exercise/starter`, solution in `exercise/solution`: a delivery-time histogram.

1. **Guided.** Copy `exercise/starter/src/BuildingBlocks/Messaging/OutboxMetrics.cs` over yours. Fill `TODO 1`: a `Histogram<double>` named `DeliveryDuration` created with `Meter.CreateHistogram<double>("outbox.delivery.duration", unit: "ms", description: ...)`.
2. **Change.** `TODO 2`: in `OutboxDispatcher.DeliverAsync` measure each delivery with a `Stopwatch` and `Record` it with the event name as a tag, **also when the handler fails** (hint: `finally`). Then run the Host on your machine with the console exporter (Windows PowerShell, in `monolith`; macOS and Linux: `Telemetry__Exporter=console dotnet run --project src/Host` on the second line):
   ```powershell
   docker compose -p monolith up -d --wait db keycloak
   $env:Telemetry__Exporter = "console"
   dotnet run --project src/Host
   ```
   Make a request that writes (`python scripts/call.py --as alice POST /v1/tasks/7a500000-0000-4000-8000-000000000004/reassign assigneeId=b0b00000-0000-4000-8000-000000000002 --if-match 1`, in a second terminal) and find the metric `outbox.delivery.duration` in the Host's console output (metrics are printed in batches, so wait a little). Stop the Host with Ctrl+C and clear the variable with `Remove-Item Env:Telemetry__Exporter`. The API container of this chapter must not run at the same time (port 8000): run `docker compose -p monolith stop api` first.
3. **Stretch (no single answer).** Propose two service level objectives for the event path (for example "99 percent of messages delivered within N seconds") and the alert you would attach. What would you measure for a month before choosing N, and what does `outbox.pending` not tell you?

After the guided and change steps, run `dotnet test` in the project folder: the architecture tests must still pass (`Passed!`).

<details><summary>Solution</summary>

**File: `src/BuildingBlocks/Messaging/OutboxMetrics.cs`** (the new lines are the `DeliveryDuration` histogram)
```csharp
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace TasksTeams.BuildingBlocks.Messaging;

// The numbers and spans of the outbox. Names are constants so the Host can subscribe to them without a reference to a type.
public static class OutboxMetrics
{
    public const string MeterName = "TasksTeams.Outbox";
    public const string ActivitySourceName = "TasksTeams.Outbox";

    public static readonly ActivitySource Source = new(ActivitySourceName);

    private static readonly Meter Meter = new(MeterName);
    private static readonly ConcurrentDictionary<string, long> Pending = new();

    public static readonly Counter<long> Delivered =
        Meter.CreateCounter<long>("outbox.delivered", description: "Messages delivered to all their handlers");

    public static readonly Counter<long> Failed =
        Meter.CreateCounter<long>("outbox.failed", description: "Delivery attempts that failed and will be retried or dead-lettered");

    public static readonly Counter<long> DeadLettered =
        Meter.CreateCounter<long>("outbox.dead_lettered", description: "Messages that used all their attempts");

    public static readonly Histogram<double> DeliveryDuration =
        Meter.CreateHistogram<double>("outbox.delivery.duration", unit: "ms", description: "Time to run all handlers of one message");

    static OutboxMetrics()
    {
        Meter.CreateObservableGauge("outbox.pending",
            () => Pending.Select(entry => new Measurement<long>(entry.Value, new KeyValuePair<string, object?>("schema", entry.Key))),
            description: "Messages waiting for delivery, per module schema");
    }

    public static void SetPending(string schema, long count) => Pending[schema] = count;
}
```
In `OutboxDispatcher.cs` add `using System.Diagnostics;` at the top, and in `DeliverAsync` take `var started = Stopwatch.GetTimestamp();` right after `activity?.SetTag(...)`, then add after the `catch` block:
```csharp
        finally
        {
            OutboxMetrics.DeliveryDuration.Record(Stopwatch.GetElapsedTime(started).TotalMilliseconds,
                new KeyValuePair<string, object?>("event", type));
        }
```
A histogram keeps a distribution (counts per time bucket), so a dashboard can show the median and the 95th percentile, which a counter or an average cannot. Recording in `finally` includes failed deliveries: a handler that fails slowly is the one you most want to see. For the stretch: `outbox.pending` shows the *size* of the queue, not its *age*; an old message in a short queue is invisible, so also track the age of the oldest pending row.

</details>

## Check yourself
1. Why does the API container not need `ConnectionStrings__Migrations`, and where is that credential used? <details><summary>Answer</summary>Migrations run in the `migrate` job (`--migrate-only`), so the long-running API has only the limited `tasks_app` credential; a compromised API cannot alter the schema.</details>
2. Which probe must **not** check the database, and what goes wrong if it does? <details><summary>Answer</summary>Liveness. A database blip would make the orchestrator restart every healthy API instance, turning a small outage into a big one.</details>
3. **Predict:** you extract Teams and cache `GetAccessAsync` for 60 seconds. A lead removes a member; what can that member still do, and for how long? <details><summary>Answer</summary>For up to 60 seconds the cached answer still says "member", so the removed person can read and change the team's objects. The cache lifetime is a security decision, not a performance detail.</details>
4. Give two reasons to stay a monolith and two measurable triggers to extract a module. <details><summary>Answer</summary>Stay: one team, a moving domain, low operations capacity. Trigger: a module with a distinct scaling profile in CPU or request-rate data; whole-solution build or release lead time that slows the team in your DORA measures.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| `Bind for 127.0.0.1:8000 failed: port is already allocated` (or 8180, 5432, 16686) | Another program or another capstone stack holds the port | Find and stop it ([README, section 3](../../README.md#3-configure)) |
| `error during connect` ... `dockerDesktopLinuxEngine` (typical message) | Docker Desktop is not running | Start Docker Desktop, wait for the engine, run `docker info` |
| `service "migrate" didn't complete successfully: exit 1` (typical message) | A migration failed (see `docker compose logs migrate`), often a stale volume | `docker compose -p monolith down -v` and start again |
| `api` stays `Waiting` for `migrate` | The migration job is still running or its image is building | Wait; read `docker compose logs migrate` |
| `curl: (52) Empty reply` or connection refused on port 8000 | The API listens on `127.0.0.1` inside the container because `appsettings.json` wins over `ASPNETCORE_URLS` | Keep the image's `Urls` variable (the same key as in `appsettings.json`), as in the Dockerfile |
| `403` or `401` for every call in Docker | `Auth__Issuer` does not equal the token's `iss` (host `localhost:8180`) | Keep issuer `http://localhost:8180/...` and metadata `http://keycloak:8080/...` |
| No traces in Jaeger | The profile or exporter is off (`TELEMETRY_EXPORTER`), or Jaeger's OTLP receiver listens only on localhost inside its container (typical for some versions) | Start with `--profile observability` and `TELEMETRY_EXPORTER=otlp`; check the Jaeger version's default OTLP receiver address |
| `Telemetry:OtlpEndpoint must be an absolute address when the exporter is otlp.` (our own message) | The exporter is `otlp` and the endpoint is empty | Set `Telemetry__OtlpEndpoint` |
| `read-only file system` errors in the container log (typical message) | Something writes outside `/tmp` | Write to `/tmp` or add a volume; do not remove `read_only` |
| The old Host still answers on port 8000 | A host process from chapter 5 is still running | Stop it (Ctrl+C); one backend at a time |

## Best practice
Ship a small, unprivileged image, keep powerful credentials in one-off jobs, and instrument the system *before* you need the data. Source: Docker, multi-stage builds https://docs.docker.com/build/building/multi-stage/ and OpenTelemetry for .NET https://opentelemetry.io/docs/languages/dotnet/.

## Going further
- [CONTRACT-NOTES.md](../../CONTRACT-NOTES.md) lists every place where this backend differs from the other four (the audit trail, the cascade, the stored functions) for the platform maintainers.
- Compare with [backend-dotnet chapter 4](../../../backend-dotnet/tutorials/phase-4-run-and-ship/04-run-and-ship.md): what in the image and Compose file is the same, and why is there a migration job here?
- Pair this backend with any client: [Angular](../../../web-angular/README.md), [React](../../../web-react/README.md), [Flutter](../../../mobile-flutter/README.md). They only need `API_BASE_URL=http://localhost:8000`.

## Summary
- You added correlation-id logs, OpenTelemetry traces and metrics, and separate liveness and readiness endpoints.
- You shipped the monolith as a two-stage, non-root, read-only image with a one-off migration job that keeps admin credentials out of the API.
- You ran the conformance script against the container (`18 passed, 0 failed`).
- You mapped, module by module, how each seam would be cut, and wrote a decision guide and a measurement plan with no invented numbers.

## Next
Walk through the whole capstone once more from [the README](../../README.md), then read the microservices capstone ([backend-microservices](../../../backend-microservices/README.md)) and compare it with this one.

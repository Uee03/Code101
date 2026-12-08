---
track: capstone
level: 301
phase: 5
phase_name: events
lesson: 05
title: "Events: broker, outbox, inbox and the notifications-service"
time: 150 min
prerequisites: [capstone-backend-microservices-04, csharp-301-07, design-301-13]
versions: { dotnet_sdk: "11.0.100", rabbitmq: "4.4.1", rabbitmq_client: "7.3.0", opentelemetry: "1.21.0" }
verified: not yet run
source: capstones/backend-microservices/source/phase-5-events/05-events-and-notifications/
assets: []
---

# 05. Events: broker, outbox, inbox and the notifications-service

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
By the end of this chapter you will be able to:
- Publish the outbox rows written in chapters 2 and 3 to RabbitMQ with publisher confirms, and say exactly when a row may be marked as published.
- Consume safely: an inbox table, manual acknowledgements, bounded retries and a dead-letter queue.
- Predict what happens when the broker is down, when a consumer crashes, when a message arrives twice and when a message can never be processed.
- Build a third service (`notifications-service`) that only listens.

## Recap
1. (Chapter 2) Why was the event written in the same transaction as the change? <details><summary>Answer</summary>So the change and its event exist together or not at all (no dual write).</details>
2. (Chapter 3) Who reads `team_refs` and `member_refs`, and what keeps them fresh so far? <details><summary>Answer</summary>tasks-service's `TeamDirectory`; the seed and the read-through. From now on also the team events.</details>
3. (Chapter 4) Do messages carry the user's token? <details><summary>Answer</summary>No: consumers act on their own behalf; the events must therefore contain everything needed and no secrets.</details>

## Why it matters
If you save to the database and then publish to a broker, a crash between the two loses the event, and the service that waits for it never learns. The other order publishes events for changes that were rolled back. The **transactional outbox** removes the gap: you write the event into the same database transaction as the change and let a separate relay publish it, as many times as it takes. That gives **at least once** delivery. Receivers must therefore tolerate a duplicate, which is the job of the **inbox**. Together they give an *effectively once* result, without a distributed transaction.

## What you will build
RabbitMQ in the stack (management UI on `127.0.0.1:15672`); in `Kit`: a connection, a publisher with confirms, the outbox relay, a consumer host with an inbox and a dead-letter queue, and the messaging metrics; consumers in tasks-service (team events keep the local copy fresh) and in the new `notifications-service` (task and membership events become notifications, readable through `GET /v1/notifications`). Plus a small script to look at and poke the broker.

**Diagram 2: event topology.** Open [diagrams/02-event-topology.drawio](../../diagrams/02-event-topology.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it:
- Left: the two services that publish. `teams-service` publishes `team.created`, `member.upserted`, `member.removed` (this chapter) and three saga events (chapter 6); `tasks-service` publishes `task.assigned` and `task.completed` (this chapter) and `team.content-held` (chapter 6). Each arrow into the exchange `tasksteams.events` (topic) is "publish with confirm", done by the outbox relay.
- Middle: one durable queue per consumer, `tasks-service.events` (team events keep its copy fresh), `notifications-service.events` (member and task events), and, from chapter 6, `teams-service.events`.
- Right: the dead-letter queue of each consumer. A dashed arrow means "rejected after 3 attempts".
- In this chapter the queues `teams-service.events` and its dead-letter queue do not exist yet.

Conformance: still expected `18 passed, 0 failed` (not yet run); the events change nothing the 18 checks read.

## Before you start
- **Chapter 4 finished** in the folder `microservices` (or start here from `phase-4-identity/04-identity/code` in the clone `code101/Code101/capstones/backend-microservices/source/` or in `packs/backend-microservices.zip`; copy it to `code101/microservices` first).
- **Tools** (README, [section 2](../../README.md#2-what-to-install)): Docker Desktop running (`docker version`), Python 3.10 or newer (`python --version`; `python3` on macOS and Linux) for the scripts, the .NET SDK 11.0.100 or newer 11.0.x only for the exercise build check (`dotnet --version`). Host ports 8000, 8180, 5432 and 15672 free.
- **Folder:** every command runs in `microservices`. On macOS and Linux write `mkdir -p a b c` (spaces, no commas) where this chapter shows `mkdir a, b, c`.
- **Time:** 150 minutes in two sittings; break after Step 4.
- **Files:** every file is shown in full. The finished code, the exercise starter and the solution are in `code101/Code101/capstones/backend-microservices/source/phase-5-events/05-events-and-notifications/`.
- Unchanged from chapter 4 (keep): everything under `src/TeamsService` except `Program.cs`, everything under `src/TasksService` except `Program.cs`, all `Kit` files except `Kit.csproj` and the new `Messaging` folder, the gateway files except `Program.cs`, `db/teams*.sql`, `db/tasks*.sql`, `db/init`, `requests/` (except the new file), `keycloak/`, `contract/`, `scripts/call.py`, `scripts/conformance.py`, build files.

New terms (see the [glossary](../../GLOSSARY.md)): **topic exchange**, **routing key**, **queue and binding**, **publisher confirm**, **acknowledgement (ack/nack)**, **prefetch**, **dead-letter queue**, **inbox**, **at-least-once delivery**, **poison message**.

## Steps
### Step 1. Predict
Three questions before reading further. (a) The broker is down when a task is assigned: does the `PATCH` fail? (b) A `task.assigned` message is delivered twice: how many notifications? (c) A message with a body that is not JSON arrives: what happens to the queue behind it? Write your answers; Step 8 tests all three.

### Step 2. RabbitMQ in the stack
Folder `microservices`. New in the environment file: the broker user and the management port.

**File: `.env.example`**
```text
# Disposable local practice only. Never reuse these values for a real system.
GATEWAY_PORT=8000
TASKS_NETWORK=tasksteams-net
POSTGRES_USER=tasks_admin
POSTGRES_PASSWORD=tasks_admin_local_only
POSTGRES_PORT=5432
TEAMS_DB_PASSWORD=teams_app_local_only
TASKS_DB_PASSWORD=tasks_app_local_only
NOTIFICATIONS_DB_PASSWORD=notifications_app_local_only
KEYCLOAK_ADMIN=kcadmin
KEYCLOAK_ADMIN_PASSWORD=kcadmin_local_only
KEYCLOAK_PORT=8180
RABBITMQ_USER=tasksteams
RABBITMQ_PASSWORD=tasksteams_mq_local_only
RABBITMQ_MANAGEMENT_PORT=15672
```
**File: `docker-compose.yml`**: what is new: the block `x-rabbit` (host and login shared by every service that talks to the broker); the `rabbitmq` service (the management image, a fixed `hostname` because RabbitMQ names its data directory after it, a volume, `rabbitmq-diagnostics -q ping` as health check; **the broker's port 5672 is not published**, only the management UI on loopback); each service's own `Rabbit__Queue` and `Rabbit__ClientName` (the name shown in the management UI); the new `notifications-service`; and `depends_on: rabbitmq` so no service starts publishing into a void. The default broker login `guest` only works from the broker's own host, so we create our own user with `RABBITMQ_DEFAULT_USER` and `RABBITMQ_DEFAULT_PASS`.
```yaml
name: code101-ms

# Settings every service container shares (a YAML anchor): read-only file system, no capabilities, no new privileges.
x-service: &service
  restart: unless-stopped
  read_only: true
  tmpfs:
    - /tmp
  cap_drop:
    - ALL
  security_opt:
    - no-new-privileges:true
  networks:
    - tasksteams

# Token validation settings shared by the gateway and every service. The issuer is the address the CLIENT uses (localhost:8180);
# the metadata address is where the containers fetch the signing keys (the Keycloak container, port 8080).
x-auth: &auth
  Auth__Issuer: "http://localhost:${KEYCLOAK_PORT:-8180}/realms/tasksteams"
  Auth__MetadataAddress: "http://keycloak:8080/realms/tasksteams/.well-known/openid-configuration"
  Auth__RequireHttpsMetadata: "false"

# Broker settings shared by the services that publish or consume. Each service adds its own queue name and client name.
x-rabbit: &rabbit
  Rabbit__Host: "rabbitmq"
  Rabbit__User: ${RABBITMQ_USER}
  Rabbit__Password: ${RABBITMQ_PASSWORD}

services:
  db:
    image: postgres:17-alpine
    environment:
      POSTGRES_USER: ${POSTGRES_USER}
      POSTGRES_PASSWORD: ${POSTGRES_PASSWORD}
      TEAMS_DB_PASSWORD: ${TEAMS_DB_PASSWORD}
      TASKS_DB_PASSWORD: ${TASKS_DB_PASSWORD}
      NOTIFICATIONS_DB_PASSWORD: ${NOTIFICATIONS_DB_PASSWORD}
    ports:
      - "127.0.0.1:${POSTGRES_PORT:-5432}:5432"
    volumes:
      - pg_data:/var/lib/postgresql/data
      - ./db/init:/docker-entrypoint-initdb.d:ro
      - ./db:/schemas:ro
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -h 127.0.0.1 -U $$POSTGRES_USER -d postgres"]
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

  rabbitmq:
    image: rabbitmq:4.4.1-management-alpine
    hostname: rabbitmq
    environment:
      RABBITMQ_DEFAULT_USER: ${RABBITMQ_USER}
      RABBITMQ_DEFAULT_PASS: ${RABBITMQ_PASSWORD}
    ports:
      - "127.0.0.1:${RABBITMQ_MANAGEMENT_PORT:-15672}:15672"
    volumes:
      - rabbit_data:/var/lib/rabbitmq
    healthcheck:
      test: ["CMD", "rabbitmq-diagnostics", "-q", "ping"]
      interval: 5s
      timeout: 10s
      retries: 30
      start_period: 15s
    networks:
      - tasksteams

  teams-service:
    <<: *service
    build:
      context: .
      args:
        SERVICE: TeamsService
    image: code101/ms-teams-service:1.0
    environment:
      <<: [*auth, *rabbit]
      ConnectionStrings__Default: "Host=db;Port=5432;Database=teams;Username=teams_app;Password=${TEAMS_DB_PASSWORD};Timeout=5"
      Rabbit__ClientName: "teams-service"
    depends_on:
      db:
        condition: service_healthy
      keycloak:
        condition: service_healthy
      rabbitmq:
        condition: service_healthy
    healthcheck:
      test: ["CMD", "wget", "-q", "-O", "/dev/null", "http://127.0.0.1:8080/health/ready"]
      interval: 5s
      timeout: 3s
      retries: 12
      start_period: 5s

  tasks-service:
    <<: *service
    build:
      context: .
      args:
        SERVICE: TasksService
    image: code101/ms-tasks-service:1.0
    environment:
      <<: [*auth, *rabbit]
      ConnectionStrings__Default: "Host=db;Port=5432;Database=tasks;Username=tasks_app;Password=${TASKS_DB_PASSWORD};Timeout=5"
      Services__Teams__BaseUrl: "http://teams-service:8080"
      Rabbit__ClientName: "tasks-service"
      Rabbit__Queue: "tasks-service.events"
    depends_on:
      db:
        condition: service_healthy
      keycloak:
        condition: service_healthy
      rabbitmq:
        condition: service_healthy
      teams-service:
        condition: service_healthy
    healthcheck:
      test: ["CMD", "wget", "-q", "-O", "/dev/null", "http://127.0.0.1:8080/health/ready"]
      interval: 5s
      timeout: 3s
      retries: 12
      start_period: 5s

  notifications-service:
    <<: *service
    build:
      context: .
      args:
        SERVICE: NotificationsService
    image: code101/ms-notifications-service:1.0
    environment:
      <<: [*auth, *rabbit]
      ConnectionStrings__Default: "Host=db;Port=5432;Database=notifications;Username=notifications_app;Password=${NOTIFICATIONS_DB_PASSWORD};Timeout=5"
      Rabbit__ClientName: "notifications-service"
      Rabbit__Queue: "notifications-service.events"
    depends_on:
      db:
        condition: service_healthy
      keycloak:
        condition: service_healthy
      rabbitmq:
        condition: service_healthy
    healthcheck:
      test: ["CMD", "wget", "-q", "-O", "/dev/null", "http://127.0.0.1:8080/health/ready"]
      interval: 5s
      timeout: 3s
      retries: 12
      start_period: 5s

  gateway:
    <<: *service
    build:
      context: .
      args:
        SERVICE: Gateway
    image: code101/ms-gateway:1.0
    environment:
      <<: *auth
      Urls: "http://0.0.0.0:8000"
    ports:
      - "127.0.0.1:${GATEWAY_PORT:-8000}:8000"
    depends_on:
      keycloak:
        condition: service_healthy
      teams-service:
        condition: service_healthy
      tasks-service:
        condition: service_healthy
      notifications-service:
        condition: service_healthy
    healthcheck:
      test: ["CMD", "wget", "-q", "-O", "/dev/null", "http://127.0.0.1:8000/health/live"]
      interval: 5s
      timeout: 3s
      retries: 12
      start_period: 5s

networks:
  tasksteams:
    name: ${TASKS_NETWORK:-tasksteams-net}

volumes:
  pg_data:
  rabbit_data:
```

### Step 3. The third database
**File: `db/notifications.sql`**: one table of notifications (with a unique key as a second guard against duplicates) and the inbox. No outbox: this service publishes nothing. The init script of chapter 2 creates the database and role as soon as this file exists.
```sql
-- notifications-service database. Run once, by db/init/00-init.sh, on an empty database named "notifications".
-- It holds what notifications-service owns: one row per notification, built from events, and the inbox table.
-- It publishes nothing, so it has no outbox table.

CREATE TABLE notifications (
    id                uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id           uuid        NOT NULL,
    kind              text        NOT NULL CHECK (kind IN ('member-added', 'task-assigned', 'task-completed', 'team-deleted', 'team-deletion-cancelled')),
    title             text        NOT NULL CHECK (length(title) BETWEEN 1 AND 200),
    body              text        NOT NULL DEFAULT '',
    source_message_id uuid        NOT NULL,
    created_at        timestamptz NOT NULL DEFAULT now(),
    read_at           timestamptz,
    -- A second line of defence next to the inbox: one message makes at most one notification of a kind for a user.
    UNIQUE (source_message_id, user_id, kind)
);
CREATE INDEX notifications_user_idx ON notifications (user_id, created_at DESC, id DESC);

-- Messages this service has already handled: the primary key makes a second delivery a no-op.
CREATE TABLE inbox_messages (
    consumer    text        NOT NULL,
    message_id  uuid        NOT NULL,
    received_at timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (consumer, message_id)
);

-- Privileges: the service role can read and write rows, but cannot change the schema.
-- It cannot even connect to the other databases.

GRANT USAGE ON SCHEMA public TO notifications_app;
GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA public TO notifications_app;
```

### Step 4. `Kit`: the messaging building blocks
Folder `microservices`: `mkdir src/Kit/Messaging`. First the package.

**File: `src/Kit/Kit.csproj`** (adds `RabbitMQ.Client`)
```xml
<Project Sdk="Microsoft.NET.Sdk">

  <ItemGroup>
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
  </ItemGroup>

  <ItemGroup>
    <Using Include="Microsoft.AspNetCore.Builder" />
    <Using Include="Microsoft.AspNetCore.Hosting" />
    <Using Include="Microsoft.AspNetCore.Http" />
    <Using Include="Microsoft.AspNetCore.Routing" />
    <Using Include="Microsoft.Extensions.Configuration" />
    <Using Include="Microsoft.Extensions.DependencyInjection" />
    <Using Include="Microsoft.Extensions.Hosting" />
    <Using Include="Microsoft.Extensions.Logging" />
  </ItemGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.AspNetCore.Authentication.JwtBearer" />
    <PackageReference Include="Microsoft.EntityFrameworkCore" />
    <PackageReference Include="Npgsql.EntityFrameworkCore.PostgreSQL" />
    <PackageReference Include="Npgsql.OpenTelemetry" />
    <PackageReference Include="RabbitMQ.Client" />
    <PackageReference Include="OpenTelemetry.Extensions.Hosting" />
    <PackageReference Include="OpenTelemetry.Exporter.OpenTelemetryProtocol" />
    <PackageReference Include="OpenTelemetry.Instrumentation.AspNetCore" />
    <PackageReference Include="OpenTelemetry.Instrumentation.Http" />
    <PackageReference Include="OpenTelemetry.Instrumentation.Runtime" />
  </ItemGroup>

</Project>
```
**File: `src/Kit/Messaging/MessagingTelemetry.cs`**: the numbers the messaging code reports. Their names start with `Code101.`, so the wildcard of chapter 1's `Telemetry.cs` already listens: nothing to register. `outbox.pending` is the one to alert on.
```csharp
using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Code101.Kit;

// Everything the messaging code reports about itself. The names start with "Code101." so Telemetry.cs picks them up without a registration.
public static class MessagingTelemetry
{
    public static readonly ActivitySource Source = new("Code101.Messaging");

    private static readonly Meter Meter = new("Code101.Messaging");
    private static long _pending;

    public static readonly Counter<long> Published = Meter.CreateCounter<long>("outbox.published");
    public static readonly Histogram<double> PublishLag = Meter.CreateHistogram<double>("outbox.publish.lag", unit: "s");
    public static readonly Counter<long> Consumed = Meter.CreateCounter<long>("inbox.messages");

    // Outbox rows not yet confirmed by the broker: the number to alert on (a growing value means the broker or the relay is down).
    public static readonly ObservableGauge<long> PendingGauge = Meter.CreateObservableGauge("outbox.pending", () => Interlocked.Read(ref _pending));

    public static void SetPending(long value) => Interlocked.Exchange(ref _pending, value);
}
```
**File: `src/Kit/Messaging/RabbitConnection.cs`**: one long-lived connection per process (connections are expensive, channels cheap). **Automatic recovery** is on: after a broker restart the client reconnects and restores channels, queues, bindings and consumers by itself. The options come from `Rabbit__...` environment variables.
```csharp
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace Code101.Kit;

public sealed class RabbitOptions
{
    public string Host { get; init; } = "rabbitmq";
    public int Port { get; init; } = 5672;
    public string User { get; init; } = "";
    public string Password { get; init; } = "";
    public string Exchange { get; init; } = "tasksteams.events";
    public string DeadLetterExchange { get; init; } = "tasksteams.dlx";

    // The queue this service consumes from, for example "tasks-service.events". Empty for a service that only publishes.
    public string Queue { get; init; } = "";
    public string ClientName { get; init; } = "service";
    public ushort Prefetch { get; init; } = 10;
    public int MaxAttempts { get; init; } = 3;
}

// One long-lived connection per process (connections are expensive, channels are cheap). Automatic recovery is on:
// after a broker restart the client reconnects and restores its channels, queues and consumers by itself.
public sealed class RabbitConnection(IOptions<RabbitOptions> options, ILogger<RabbitConnection> logger) : IAsyncDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private IConnection? _connection;

    public RabbitOptions Options => options.Value;

    public async Task<IConnection> GetAsync(CancellationToken ct)
    {
        if (_connection is not null)
        {
            return _connection;
        }
        await _gate.WaitAsync(ct);
        try
        {
            if (_connection is null)
            {
                var o = options.Value;
                var factory = new ConnectionFactory
                {
                    HostName = o.Host,
                    Port = o.Port,
                    UserName = o.User,
                    Password = o.Password,
                    ClientProvidedName = o.ClientName,
                    AutomaticRecoveryEnabled = true,
                    NetworkRecoveryInterval = TimeSpan.FromSeconds(5),
                };
                _connection = await factory.CreateConnectionAsync(ct);
                logger.LogInformation("Connected to the broker at {Host}:{Port} as {Client}", o.Host, o.Port, o.ClientName);
            }
            return _connection;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
        {
            await _connection.DisposeAsync();
        }
        _gate.Dispose();
    }
}
```
**File: `src/Kit/Messaging/RabbitPublisher.cs`**: the channel is created with `publisherConfirmationsEnabled` and `publisherConfirmationTrackingEnabled`: `BasicPublishAsync` then **waits for the broker's confirm** and throws if the broker nacks or cannot take the message. Messages are `Persistent` (written to disk). The message id (the idempotency key for the receiver), the type, the correlation id and the `traceparent` travel as message properties. A channel that failed is thrown away and recreated.
```csharp
using System.Text;
using RabbitMQ.Client;

namespace Code101.Kit;

// Publishes outbox rows to the topic exchange. The channel has publisher confirms with tracking on: BasicPublishAsync does not
// return until the broker has taken responsibility for the message, and throws when it nacks or returns it. Only then does the
// relay mark the row as published. That is the "at least once" half of the guarantee.
public sealed class RabbitPublisher(RabbitConnection rabbit) : IAsyncDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private IChannel? _channel;

    public async Task PublishAsync(OutboxMessage message, CancellationToken ct)
    {
        await _gate.WaitAsync(ct);
        try
        {
            var channel = await ChannelAsync(ct);
            var headers = new Dictionary<string, object?> { ["schema"] = 1 };
            if (message.TraceParent is not null)
            {
                headers["traceparent"] = message.TraceParent;
            }
            var properties = new BasicProperties
            {
                Persistent = true,
                MessageId = message.MessageId.ToString(),
                Type = message.Type,
                ContentType = "application/json",
                CorrelationId = message.CorrelationId,
                Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds()),
                Headers = headers,
            };
            await channel.BasicPublishAsync(
                exchange: rabbit.Options.Exchange,
                routingKey: message.Type,
                mandatory: false,
                basicProperties: properties,
                body: Encoding.UTF8.GetBytes(message.Payload),
                cancellationToken: ct);
        }
        catch
        {
            // A channel that failed is not trusted again: the next attempt opens a new one.
            if (_channel is not null)
            {
                await _channel.DisposeAsync();
                _channel = null;
            }
            throw;
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<IChannel> ChannelAsync(CancellationToken ct)
    {
        if (_channel is not null)
        {
            return _channel;
        }
        var connection = await rabbit.GetAsync(ct);
        var options = new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true);
        var channel = await connection.CreateChannelAsync(options, ct);
        await channel.ExchangeDeclareAsync(exchange: rabbit.Options.Exchange, type: ExchangeType.Topic, durable: true, cancellationToken: ct);
        _channel = channel;
        return channel;
    }

    public async ValueTask DisposeAsync()
    {
        if (_channel is not null)
        {
            await _channel.DisposeAsync();
        }
        _gate.Dispose();
    }
}
```
`mandatory: false` means a message nobody is bound to is dropped by the broker silently (still confirmed). A topic exchange keeps no history: a queue that does not exist yet receives nothing. That is why new consumers start from a snapshot (the seed) and why services wait for the broker and their queue before they are "ready".

**File: `src/Kit/Messaging/OutboxRelay.cs`**: the relay is a hosted background service. **Read `PublishBatchAsync` in order.** One transaction; select up to `BatchSize` unpublished rows oldest first with `FOR UPDATE SKIP LOCKED` (another instance would skip rows this one holds instead of waiting); for each row start a *producer span* that continues the trace of the request that wrote it, publish and wait for the confirm; **only then** set `PublishedAt`; on the first failure stop the batch (order matters); save and commit. If the process dies after a confirm and before the commit, the row is published again on the next run: at least once.
```csharp
using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Code101.Kit;

public sealed class OutboxOptions
{
    public int PollMilliseconds { get; init; } = 500;
    public int BatchSize { get; init; } = 50;
    public int RetentionHours { get; init; } = 24;
}

// The relay: reads the outbox rows that were written with the business changes and publishes them, oldest first.
// FOR UPDATE SKIP LOCKED lets two instances of a service share the work without publishing a row twice at the same time.
// A row is marked published only after the broker confirmed it. If the process dies between the confirm and the commit the
// row is published again: delivery is at least once, and the consumers' inbox tables make the second copy harmless.
public sealed class OutboxRelay<TDb>(IServiceScopeFactory scopes, RabbitPublisher publisher, IOptions<OutboxOptions> options,
    ILogger<OutboxRelay<TDb>> logger) : BackgroundService where TDb : ServiceDbContext
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var lastCleanup = DateTimeOffset.MinValue;
        while (!stoppingToken.IsCancellationRequested)
        {
            var published = 0;
            try
            {
                published = await PublishBatchAsync(stoppingToken);
                if (DateTimeOffset.UtcNow - lastCleanup > TimeSpan.FromMinutes(1))
                {
                    await CleanupAsync(stoppingToken);
                    lastCleanup = DateTimeOffset.UtcNow;
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "The outbox relay failed; it will try again");
            }
            if (published == 0)
            {
                try
                {
                    await Task.Delay(TimeSpan.FromMilliseconds(options.Value.PollMilliseconds), stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }

    private async Task<int> PublishBatchAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TDb>();
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var batch = await db.Outbox
            .FromSql($"SELECT * FROM outbox_messages WHERE published_at IS NULL ORDER BY id LIMIT {options.Value.BatchSize} FOR UPDATE SKIP LOCKED")
            .ToListAsync(ct);
        var published = 0;
        foreach (var message in batch)
        {
            // The publish span continues the trace of the request that wrote the row.
            ActivityContext.TryParse(message.TraceParent, null, true, out var parent);
            using var activity = MessagingTelemetry.Source.StartActivity($"{message.Type} publish", ActivityKind.Producer, parent);
            activity?.SetTag("messaging.system", "rabbitmq");
            activity?.SetTag("messaging.message.id", message.MessageId.ToString());
            try
            {
                await publisher.PublishAsync(message, ct);
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                logger.LogWarning(ex, "Publishing {Type} failed; the rest of the batch waits", message.Type);
                break;
            }
            var now = DateTimeOffset.UtcNow;
            message.PublishedAt = now;
            MessagingTelemetry.Published.Add(1, new KeyValuePair<string, object?>("type", message.Type));
            MessagingTelemetry.PublishLag.Record((now - message.CreatedAt).TotalSeconds);
            published++;
        }
        await db.SaveChangesAsync(ct);
        MessagingTelemetry.SetPending(await db.Outbox.CountAsync(m => m.PublishedAt == null, ct));
        await transaction.CommitAsync(ct);
        return published;
    }

    // Published rows are only kept for a while (they are a log of what was sent, not an archive).
    private async Task CleanupAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TDb>();
        var cutoff = DateTimeOffset.UtcNow.AddHours(-options.Value.RetentionHours);
        await db.Outbox.Where(m => m.PublishedAt < cutoff).ExecuteDeleteAsync(ct);
    }
}
```
**File: `src/Kit/Messaging/ConsumerHost.cs`**: the other half. `IMessageHandler<TDb>` is the small interface a service implements (which event types it wants, and what to do). The host declares **the dead-letter exchange and queue first, then the main queue pointing at it** (`x-dead-letter-exchange`), binds the queue to every wanted routing key, limits **prefetch** (how many unacknowledged messages the broker sends at once), consumes with **manual acknowledgements** and, per message, runs `ProcessOnceAsync`: one transaction that inserts the **inbox row** (`ON CONFLICT DO NOTHING`: zero rows means "seen before", stop) and runs the handlers. A failure is retried up to `MaxAttempts` times with a doubling, jittered pause; after that the message is rejected with `requeue: false`, which makes the broker move it to the dead-letter queue. The consumer span continues the publisher's trace through the `traceparent` header. `ConsumerReadinessProbe` makes `/health/ready` say "down" until the queue is being consumed.
```csharp
using System.Diagnostics;
using System.Text;
using Microsoft.EntityFrameworkCore;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Code101.Kit;

public sealed record Incoming(Guid MessageId, string Type, string Payload);

// A service writes one or more handlers; the consumer host calls them. A handler changes its own database through the
// context it receives and never saves or commits: the host does that in the same transaction as the inbox row.
public interface IMessageHandler<TDb> where TDb : ServiceDbContext
{
    // The event types (routing keys) this handler wants. The queue is bound to the union over all handlers.
    IReadOnlyCollection<string> Types { get; }

    Task HandleAsync(TDb db, Incoming message, CancellationToken ct);
}

public sealed class ConsumerStatus
{
    public bool Ready { get; set; }
}

// Ready means: connected, queue declared, consuming. A service that cannot receive is not ready.
public sealed class ConsumerReadinessProbe(ConsumerStatus status) : IReadinessProbe
{
    public string Name => "consumer";

    public Task<bool> CheckAsync(CancellationToken ct) => Task.FromResult(status.Ready);
}

// Declares the queue and its dead-letter queue, then consumes with manual acknowledgements.
// For each message: one transaction inserts the inbox row (a duplicate stops here), runs the handlers, commits; only then the ack.
// A handler that keeps failing is retried a few times with a growing, jittered pause; then the message is rejected without requeue,
// and the broker moves it to the dead-letter queue for a human to look at.
public sealed class ConsumerHost<TDb>(IServiceScopeFactory scopes, RabbitConnection rabbit, ConsumerStatus status,
    ILogger<ConsumerHost<TDb>> logger) : BackgroundService where TDb : ServiceDbContext
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                status.Ready = false;
                logger.LogWarning(ex, "The consumer could not start; it will try again in 5 seconds");
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }

    private async Task RunAsync(CancellationToken ct)
    {
        var o = rabbit.Options;
        string[] types;
        await using (var scope = scopes.CreateAsyncScope())
        {
            types = scope.ServiceProvider.GetServices<IMessageHandler<TDb>>().SelectMany(h => h.Types).Distinct().ToArray();
        }

        var connection = await rabbit.GetAsync(ct);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: ct);
        await channel.ExchangeDeclareAsync(exchange: o.Exchange, type: ExchangeType.Topic, durable: true, cancellationToken: ct);
        await channel.ExchangeDeclareAsync(exchange: o.DeadLetterExchange, type: ExchangeType.Direct, durable: true, cancellationToken: ct);
        await channel.QueueDeclareAsync(queue: o.Queue + ".dlq", durable: true, exclusive: false, autoDelete: false, cancellationToken: ct);
        await channel.QueueBindAsync(queue: o.Queue + ".dlq", exchange: o.DeadLetterExchange, routingKey: o.Queue, cancellationToken: ct);
        await channel.QueueDeclareAsync(queue: o.Queue, durable: true, exclusive: false, autoDelete: false,
            arguments: new Dictionary<string, object?>
            {
                ["x-dead-letter-exchange"] = o.DeadLetterExchange,
                ["x-dead-letter-routing-key"] = o.Queue,
            }, cancellationToken: ct);
        foreach (var type in types)
        {
            await channel.QueueBindAsync(queue: o.Queue, exchange: o.Exchange, routingKey: type, cancellationToken: ct);
        }
        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: o.Prefetch, global: false, cancellationToken: ct);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += (_, delivery) => OnMessageAsync(channel, delivery, ct);
        await channel.BasicConsumeAsync(queue: o.Queue, autoAck: false, consumer: consumer, cancellationToken: ct);
        status.Ready = true;
        logger.LogInformation("Consuming {Queue}, bound to {Types}", o.Queue, string.Join(", ", types));

        // Automatic recovery restores the channel and the consumer after a broker restart; this task only keeps them alive.
        await Task.Delay(Timeout.Infinite, ct);
    }

    private async Task OnMessageAsync(IChannel channel, BasicDeliverEventArgs delivery, CancellationToken ct)
    {
        var properties = delivery.BasicProperties;
        var message = new Incoming(
            Guid.TryParse(properties.MessageId, out var id) ? id : Guid.Empty,
            properties.Type ?? delivery.RoutingKey,
            Encoding.UTF8.GetString(delivery.Body.Span));

        // The consume span continues the trace of the publisher: the traceparent travelled as a message header.
        ActivityContext.TryParse(HeaderText(properties, "traceparent"), null, true, out var parent);
        using var activity = MessagingTelemetry.Source.StartActivity($"{message.Type} process", ActivityKind.Consumer, parent);
        activity?.SetTag("messaging.system", "rabbitmq");
        activity?.SetTag("messaging.message.id", message.MessageId.ToString());
        CorrelationContext.Current = properties.CorrelationId;
        using var logScope = logger.BeginScope(new Dictionary<string, object>
        {
            ["correlationId"] = properties.CorrelationId ?? "-",
            ["messageId"] = message.MessageId,
        });

        try
        {
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    await ProcessOnceAsync(message, ct);
                    break;
                }
                catch (Exception ex) when (attempt < rabbit.Options.MaxAttempts && !ct.IsCancellationRequested)
                {
                    logger.LogWarning(ex, "Handling {Type} failed (attempt {Attempt}); retrying", message.Type, attempt);
                    var pause = 200 * Math.Pow(2, attempt - 1) + Random.Shared.Next(0, 100);
                    await Task.Delay(TimeSpan.FromMilliseconds(pause), ct);
                }
            }
            await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, cancellationToken: ct);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogError(ex, "Giving up on {Type} {MessageId}: it goes to the dead-letter queue", message.Type, message.MessageId);
            MessagingTelemetry.Consumed.Add(1, new KeyValuePair<string, object?>("result", "failed"));
            await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false, cancellationToken: ct);
        }
    }

    private async Task ProcessOnceAsync(Incoming message, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TDb>();
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var queue = rabbit.Options.Queue;
        var fresh = await db.Database.ExecuteSqlAsync(
            $"INSERT INTO inbox_messages (consumer, message_id) VALUES ({queue}, {message.MessageId}) ON CONFLICT DO NOTHING", ct);
        if (fresh == 0)
        {
            MessagingTelemetry.Consumed.Add(1, new KeyValuePair<string, object?>("result", "duplicate"));
            return;
        }
        foreach (var handler in scope.ServiceProvider.GetServices<IMessageHandler<TDb>>().Where(h => h.Types.Contains(message.Type)))
        {
            await handler.HandleAsync(db, message, ct);
        }
        if (db.ChangeTracker.HasChanges())
        {
            await db.SaveChangesAsync(ct);
        }
        await transaction.CommitAsync(ct);
        MessagingTelemetry.Consumed.Add(1, new KeyValuePair<string, object?>("result", "processed"));
    }

    // AMQP delivers string header values as bytes.
    private static string? HeaderText(IReadOnlyBasicProperties properties, string name) =>
        properties.Headers is { } headers && headers.TryGetValue(name, out var value)
            ? value switch { byte[] bytes => Encoding.UTF8.GetString(bytes), string text => text, _ => null }
            : null;
}
```
**File: `src/Kit/Messaging/MessagingSetup.cs`**: two registration methods a service calls: `AddKitPublisher<TDb>` (the relay) and `AddKitConsumer<TDb>` (the consumer host and its readiness probe).
```csharp
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Code101.Kit;

public static class MessagingSetup
{
    private static IServiceCollection AddRabbit(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<RabbitOptions>(configuration.GetSection("Rabbit"));
        services.TryAddSingleton<RabbitConnection>();
        return services;
    }

    // Turns on the relay: this service publishes the events it writes to its outbox table.
    public static IServiceCollection AddKitPublisher<TDb>(this IServiceCollection services, IConfiguration configuration)
        where TDb : ServiceDbContext
    {
        services.AddRabbit(configuration);
        services.Configure<OutboxOptions>(configuration.GetSection("Outbox"));
        services.TryAddSingleton<RabbitPublisher>();
        services.AddHostedService<OutboxRelay<TDb>>();
        return services;
    }

    // Turns on the consumer: this service reads its queue and calls the registered IMessageHandler<TDb> classes.
    public static IServiceCollection AddKitConsumer<TDb>(this IServiceCollection services, IConfiguration configuration)
        where TDb : ServiceDbContext
    {
        services.AddRabbit(configuration);
        services.TryAddSingleton<ConsumerStatus>();
        services.AddSingleton<IReadinessProbe, ConsumerReadinessProbe>();
        services.AddHostedService<ConsumerHost<TDb>>();
        return services;
    }
}
```

### Step 5. teams-service and tasks-service join the conversation
**File: `src/TeamsService/Program.cs`** (one new line: it only publishes; chapter 6 adds a consumer)
```csharp
using Code101.Kit;
using Code101.TeamsService.Access;
using Code101.TeamsService.Data;
using Code101.TeamsService.Endpoints;

var builder = WebApplication.CreateBuilder(args);
builder.AddKitDefaults("teams-service");
builder.Services.AddKitData<TeamsDbContext>(builder.Configuration);
// Publishes the events that the endpoints record in the outbox table (chapter 5).
builder.Services.AddKitPublisher<TeamsDbContext>(builder.Configuration);
// Tokens are validated here again, even though the gateway did it: a request that bypasses the gateway is still checked (ADR-10).
builder.Services.AddKeycloakJwt(builder.Configuration);
builder.Services.AddKitAuthorization();
builder.Services.AddScoped<TeamAccess>();

var app = builder.Build();

app.UseKitDefaults();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<UserProvisioningMiddleware>();

app.MapKitHealth();
app.MapPlatform();
app.MapTeams();
app.MapMembers();
app.MapInternal();
app.MapKitAudit<TeamsDbContext>();

app.Run();
```
**File: `src/TasksService/Messaging/TeamEventHandlers.cs`**: tasks-service **consumes** the team events to keep its copy fresh. The records are its **own** (only the fields it needs); a field teams-service adds later is ignored (a *tolerant reader*). Every statement is an upsert or a delete, so even a repeated message would change nothing: idempotent twice over.
```csharp
using System.Text.Json;
using Code101.Kit;
using Code101.TasksService.Data;
using Microsoft.EntityFrameworkCore;

namespace Code101.TasksService.Messaging;

// What tasks-service reads from the team events. These are tasks-service's OWN records: only the fields it needs.
// Fields the producer adds later are ignored (a tolerant reader), which is what lets the producer grow without a lockstep release.
public sealed record TeamCreatedEvent(Guid TeamId);

public sealed record MemberUpsertedEvent(Guid TeamId, Guid UserId, string Role);

public sealed record MemberRemovedEvent(Guid TeamId, Guid UserId);

// Keeps team_refs and member_refs (the local copy of what teams-service owns) up to date. Every statement is idempotent
// (an upsert or a delete), so even without the inbox a repeated message would change nothing.
public sealed class TeamEventHandlers : IMessageHandler<TasksDbContext>
{
    public IReadOnlyCollection<string> Types { get; } = ["team.created", "member.upserted", "member.removed"];

    public async Task HandleAsync(TasksDbContext db, Incoming message, CancellationToken ct)
    {
        switch (message.Type)
        {
            case "team.created":
                var created = Read<TeamCreatedEvent>(message);
                await db.Database.ExecuteSqlAsync($"INSERT INTO team_refs (team_id) VALUES ({created.TeamId}) ON CONFLICT DO NOTHING", ct);
                break;
            case "member.upserted":
                var upserted = Read<MemberUpsertedEvent>(message);
                await db.Database.ExecuteSqlAsync($"INSERT INTO team_refs (team_id) VALUES ({upserted.TeamId}) ON CONFLICT DO NOTHING", ct);
                await db.Database.ExecuteSqlAsync(
                    $"""
                     INSERT INTO member_refs (team_id, user_id, role) VALUES ({upserted.TeamId}, {upserted.UserId}, {upserted.Role})
                     ON CONFLICT (team_id, user_id) DO UPDATE SET role = EXCLUDED.role
                     """, ct);
                break;
            case "member.removed":
                var removed = Read<MemberRemovedEvent>(message);
                await db.Database.ExecuteSqlAsync(
                    $"DELETE FROM member_refs WHERE team_id = {removed.TeamId} AND user_id = {removed.UserId}", ct);
                break;
        }
    }

    private static T Read<T>(Incoming message) =>
        JsonSerializer.Deserialize<T>(message.Payload, JsonSerializerOptions.Web)
        ?? throw new InvalidOperationException($"The {message.Type} message has no body.");
}
```
**File: `src/TasksService/Program.cs`**: publisher, consumer and the handler registered. The queue name comes from `Rabbit__Queue`.
```csharp
using Code101.Kit;
using Code101.TasksService.Access;
using Code101.TasksService.Data;
using Code101.TasksService.Endpoints;
using Code101.TasksService.Messaging;

var builder = WebApplication.CreateBuilder(args);
builder.AddKitDefaults("tasks-service");
builder.Services.AddKitData<TasksDbContext>(builder.Configuration);
// Publishes the events that the endpoints record in the outbox table, and consumes the team events that keep the local copy fresh.
builder.Services.AddKitPublisher<TasksDbContext>(builder.Configuration);
builder.Services.AddKitConsumer<TasksDbContext>(builder.Configuration);
builder.Services.AddScoped<IMessageHandler<TasksDbContext>, TeamEventHandlers>();
// Tokens are validated here again, even though the gateway did it: a request that bypasses the gateway is still checked (ADR-10).
builder.Services.AddKeycloakJwt(builder.Configuration);
builder.Services.AddKitAuthorization();

// The one synchronous call to another service. Chapter 6 adds the resilience handler here.
builder.Services.AddHttpClient<TeamsClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Services:Teams:BaseUrl"] ?? "http://teams-service:8080");
    client.Timeout = TimeSpan.FromSeconds(5);
});
builder.Services.AddScoped<TeamDirectory>();
builder.Services.AddScoped<TeamAccess>();

var app = builder.Build();

app.UseKitDefaults();
app.UseAuthentication();
app.UseAuthorization();

app.MapKitHealth();
app.MapProjects();
app.MapTasks();
app.MapComments();
app.MapKitAudit<TasksDbContext>();

app.Run();
```

### Step 6. The notifications-service
Folder `microservices`: `mkdir src/NotificationsService, src/NotificationsService/Data, src/NotificationsService/Endpoints, src/NotificationsService/Messaging`.

**File: `src/NotificationsService/NotificationsService.csproj`**
```xml
<Project Sdk="Microsoft.NET.Sdk.Web">

  <ItemGroup>
    <ProjectReference Include="..\Kit\Kit.csproj" />
  </ItemGroup>

</Project>
```
**File: `src/NotificationsService/Data/Notifications.cs`**: the entity, its DTO and the `DbContext` in one small file.
```csharp
using Code101.Kit;
using Microsoft.EntityFrameworkCore;

namespace Code101.NotificationsService.Data;

public sealed class Notification : ICreated
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Kind { get; set; } = "";
    public string Title { get; set; } = "";
    public string Body { get; set; } = "";
    public Guid SourceMessageId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ReadAt { get; set; }
}

public sealed record NotificationDto(Guid Id, string Kind, string Title, string Body, DateTimeOffset CreatedAt, DateTimeOffset? ReadAt);

public sealed class NotificationsDbContext(DbContextOptions<NotificationsDbContext> options) : ServiceDbContext(options)
{
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        base.OnModelCreating(model);
        model.Entity<Notification>().ToTable("notifications");
        model.Entity<Notification>().Property(n => n.CreatedAt).ValueGeneratedOnAdd();
        model.UseSnakeCaseColumns();
    }
}
```
**File: `src/NotificationsService/Endpoints/NotificationEndpoints.cs`**: two additive operations. The user id **always comes from the token**, never from the URL or body, so there is no way to ask for someone else's notifications (OWASP API1). Marking as read is idempotent and answers 404 for another user's id.
```csharp
using Code101.Kit;
using Code101.NotificationsService.Data;
using Microsoft.EntityFrameworkCore;

namespace Code101.NotificationsService.Endpoints;

public sealed record ListNotificationsQuery(bool? Unread, int? Limit, string? Cursor);

// An additive part of the API (new paths inside /v1 are allowed by the contract's versioning rules): the caller's own notifications.
// There is no way to read someone else's: the user id always comes from the token, never from the request.
public static class NotificationEndpoints
{
    public static IEndpointRouteBuilder MapNotifications(this IEndpointRouteBuilder app)
    {
        var notifications = app.MapGroup("/v1/notifications");
        notifications.MapGet("", ListAsync).RequireAuthorization(AccessPolicies.Read);
        notifications.MapPost("/{notificationId}/read", ReadAsync).RequireAuthorization(AccessPolicies.Write);
        return app;
    }

    // GET /v1/notifications?unread=true: newest first, paged by cursor like every list.
    private static async Task<IResult> ListAsync([AsParameters] ListNotificationsQuery q, NotificationsDbContext db,
        CurrentUser user, CancellationToken ct)
    {
        var limit = Paging.CheckLimit(q.Limit);
        var query = db.Notifications.AsNoTracking().Where(n => n.UserId == user.Id);
        if (q.Unread == true)
        {
            query = query.Where(n => n.ReadAt == null);
        }
        var ordered = query.AfterCreatedCursor(q.Cursor, descending: true).OrderByCreated(descending: true);
        var page = await Paging.ToPageAsync(
            ordered.Select(n => new NotificationDto(n.Id, n.Kind, n.Title, n.Body, n.CreatedAt, n.ReadAt)), limit,
            n => Paging.CreatedCursor(n.CreatedAt, n.Id), ct);
        return Results.Ok(page);
    }

    // POST /v1/notifications/{id}/read: idempotent (a second call keeps the first read time). Someone else's notification is a 404.
    private static async Task<IResult> ReadAsync(Guid notificationId, NotificationsDbContext db, CurrentUser user, CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        var changed = await db.Notifications
            .Where(n => n.Id == notificationId && n.UserId == user.Id && n.ReadAt == null)
            .ExecuteUpdateAsync(set => set.SetProperty(n => n.ReadAt, now), ct);
        if (changed == 0 && !await db.Notifications.AnyAsync(n => n.Id == notificationId && n.UserId == user.Id, ct))
        {
            throw ProblemException.NotFound("Notification");
        }
        var dto = await db.Notifications.AsNoTracking()
            .Where(n => n.Id == notificationId)
            .Select(n => new NotificationDto(n.Id, n.Kind, n.Title, n.Body, n.CreatedAt, n.ReadAt))
            .SingleAsync(ct);
        return Results.Ok(dto);
    }
}
```
**File: `src/NotificationsService/Messaging/NotificationHandlers.cs`**: the whole "business logic" of the service: three event types, three rules (nobody is told about their own action). The handler only adds rows; the consumer host saves and commits them **together with the inbox row**.
```csharp
using System.Text.Json;
using Code101.Kit;
using Code101.NotificationsService.Data;

namespace Code101.NotificationsService.Messaging;

// What notifications-service reads: its OWN records, only the fields it needs.
public sealed record MemberUpsertedEvent(Guid TeamId, string TeamName, Guid UserId, string Role, Guid AddedBy);

public sealed record TaskAssignedEvent(Guid TaskId, string Title, Guid AssigneeId, Guid AssignedBy);

public sealed record TaskCompletedEvent(Guid TaskId, string Title, Guid CompletedBy, Guid CreatedBy);

// Turns events into notifications. Nobody is told about their own action. The inbox row (written by the consumer host in the
// same transaction) stops a duplicate delivery before it gets here; the unique key of the table is a second guard.
public sealed class NotificationHandlers : IMessageHandler<NotificationsDbContext>
{
    public IReadOnlyCollection<string> Types { get; } = ["member.upserted", "task.assigned", "task.completed"];

    public Task HandleAsync(NotificationsDbContext db, Incoming message, CancellationToken ct)
    {
        switch (message.Type)
        {
            case "member.upserted":
                var member = Read<MemberUpsertedEvent>(message);
                if (member.UserId != member.AddedBy)
                {
                    db.Notifications.Add(Make(member.UserId, "member-added", $"You are now in {member.TeamName}",
                        $"Your role: {member.Role}.", message));
                }
                break;
            case "task.assigned":
                var assigned = Read<TaskAssignedEvent>(message);
                if (assigned.AssigneeId != assigned.AssignedBy)
                {
                    db.Notifications.Add(Make(assigned.AssigneeId, "task-assigned", $"Assigned to you: {assigned.Title}", "", message));
                }
                break;
            case "task.completed":
                var completed = Read<TaskCompletedEvent>(message);
                if (completed.CreatedBy != completed.CompletedBy)
                {
                    db.Notifications.Add(Make(completed.CreatedBy, "task-completed", $"Completed: {completed.Title}", "", message));
                }
                break;
        }
        return Task.CompletedTask;
    }

    private static Notification Make(Guid userId, string kind, string title, string body, Incoming message) =>
        new() { UserId = userId, Kind = kind, Title = Trim(title, 200), Body = body, SourceMessageId = message.MessageId };

    private static string Trim(string text, int max) => text.Length <= max ? text : text[..max];

    private static T Read<T>(Incoming message) =>
        JsonSerializer.Deserialize<T>(message.Payload, JsonSerializerOptions.Web)
        ?? throw new InvalidOperationException($"The {message.Type} message has no body.");
}
```
**File: `src/NotificationsService/Program.cs`**
```csharp
using Code101.Kit;
using Code101.NotificationsService.Data;
using Code101.NotificationsService.Endpoints;
using Code101.NotificationsService.Messaging;

var builder = WebApplication.CreateBuilder(args);
builder.AddKitDefaults("notifications-service");
builder.Services.AddKitData<NotificationsDbContext>(builder.Configuration);
builder.Services.AddKeycloakJwt(builder.Configuration);
builder.Services.AddKitAuthorization();

// This service only consumes: it has no outbox and no relay.
builder.Services.AddKitConsumer<NotificationsDbContext>(builder.Configuration);
builder.Services.AddScoped<IMessageHandler<NotificationsDbContext>, NotificationHandlers>();

var app = builder.Build();

app.UseKitDefaults();
app.UseAuthentication();
app.UseAuthorization();

app.MapKitHealth();
app.MapNotifications();

app.Run();
```
**File: `src/NotificationsService/appsettings.json`**
```json
{
  "ConnectionStrings": {
    "Default": "Host=127.0.0.1;Port=5432;Database=notifications;Username=notifications_app;Password=notifications_app_local_only;Timeout=5"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning",
      "Microsoft.EntityFrameworkCore": "Warning"
    }
  },
  "AllowedHosts": "*"
}
```

### Step 7. Gateway, solution file, and a tool for the broker
**File: `src/Gateway/routes.notifications.json`** (not critical: if notifications is down, `GET /health` says `degraded` but stays 200)
```json
{
  "ReverseProxy": {
    "Routes": {
      "notifications": {
        "ClusterId": "notifications",
        "AuthorizationPolicy": "authenticated",
        "Match": { "Path": "/v1/notifications/{**rest}" }
      },
      "notifications-list": {
        "ClusterId": "notifications",
        "AuthorizationPolicy": "authenticated",
        "Match": { "Path": "/v1/notifications" }
      }
    },
    "Clusters": {
      "notifications": {
        "Destinations": {
          "notifications-service": { "Address": "http://notifications-service:8080/" }
        },
        "HttpRequest": { "ActivityTimeout": "00:00:30" }
      }
    }
  },
  "Health": {
    "Services": {
      "notifications": { "Url": "http://notifications-service:8080/health/ready", "Critical": false }
    }
  }
}
```
**File: `src/Gateway/Program.cs`** (one new line)
```csharp
using Code101.Gateway;
using Code101.Kit;

var builder = WebApplication.CreateBuilder(args);

// One routes file per service: a chapter that adds a service adds a file and one line here.
builder.Configuration.AddJsonFile("routes.teams.json", optional: false, reloadOnChange: false);
builder.Configuration.AddJsonFile("routes.tasks.json", optional: false, reloadOnChange: false);
builder.Configuration.AddJsonFile("routes.notifications.json", optional: false, reloadOnChange: false);

builder.AddKitDefaults("gateway");
builder.Services.AddGatewayHealth();

// The edge checks that the token is a valid one (signature, issuer, audience, expiry). What the caller may do is decided
// by the service that owns the data: the gateway does not know teams or tasks.
builder.Services.AddKeycloakJwt(builder.Configuration);
builder.Services.AddAuthorization(options => options.AddPolicy("authenticated", policy => policy.RequireAuthenticatedUser()));
builder.Services.Configure<RateLimitOptions>(builder.Configuration.GetSection("RateLimit"));
builder.Services.AddSingleton(TimeProvider.System);

// Only the two local web clients may call the API from a browser.
builder.Services.AddCors(cors => cors.AddDefaultPolicy(policy => policy
    .WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? [])
    .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE")
    .WithHeaders("Authorization", "Content-Type", "If-Match", "If-None-Match", "Idempotency-Key", "X-Correlation-Id")
    .WithExposedHeaders("ETag", "Location", "RateLimit-Limit", "RateLimit-Remaining", "RateLimit-Reset", "Retry-After",
        "Idempotent-Replayed", "X-Correlation-Id", "X-Saga-Id")));

builder.Services.AddReverseProxy().LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

var app = builder.Build();

app.UseKitDefaults();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseCors();
app.UseAuthentication();
app.UseMiddleware<RateLimitMiddleware>();
app.UseAuthorization();
app.UseMiddleware<UpstreamErrorMiddleware>();
app.MapKitHealth();
app.MapGatewayHealth();
app.MapReverseProxy();

app.Run();
```
**File: `Microservices.slnx`**
```xml
<Solution>
  <Folder Name="/src/">
    <Project Path="src/Kit/Kit.csproj" />
    <Project Path="src/Gateway/Gateway.csproj" />
    <Project Path="src/TeamsService/TeamsService.csproj" />
    <Project Path="src/TasksService/TasksService.csproj" />
    <Project Path="src/NotificationsService/NotificationsService.csproj" />
  </Folder>
</Solution>
```
**File: `scripts/mq.py`**: talks to the broker's **management HTTP API** (standard library only) so you can see queues, peek into the dead-letter queue, publish a message by hand (with a message id you choose, to simulate a duplicate) and move dead-lettered messages back for a replay.
```python
#!/usr/bin/env python3
"""Look at and poke the message broker through its management HTTP API. Standard library only.

  python scripts/mq.py queues                                   queues with ready and unacknowledged message counts
  python scripts/mq.py peek notifications-service.events.dlq    show messages without removing them
  python scripts/mq.py publish task.assigned --body-file requests/task-assigned.json [--id <uuid>]
  python scripts/mq.py replay notifications-service.events.dlq  move every dead-lettered message back to the exchange

Login: RABBITMQ_USER and RABBITMQ_PASSWORD from the environment (the defaults match .env.example).
Management port: RABBITMQ_MANAGEMENT_PORT (default 15672). The vhost is the default one, "/".
"""
import argparse
import base64
import json
import os
import sys
import urllib.error
import urllib.parse
import urllib.request
import uuid

BASE = f"http://127.0.0.1:{os.environ.get('RABBITMQ_MANAGEMENT_PORT', '15672')}/api"
USER = os.environ.get("RABBITMQ_USER", "tasksteams")
PASSWORD = os.environ.get("RABBITMQ_PASSWORD", "tasksteams_mq_local_only")
EXCHANGE = "tasksteams.events"
VHOST = urllib.parse.quote("/", safe="")


def call(method, path, body=None):
    data = None if body is None else json.dumps(body).encode()
    request = urllib.request.Request(BASE + path, data=data, method=method)
    request.add_header("Authorization", "Basic " + base64.b64encode(f"{USER}:{PASSWORD}".encode()).decode())
    request.add_header("Content-Type", "application/json")
    try:
        with urllib.request.urlopen(request, timeout=15) as response:
            return json.load(response)
    except urllib.error.HTTPError as err:
        sys.exit(f"The broker answered {err.code}: {err.read().decode(errors='replace')[:300]}")
    except urllib.error.URLError as err:
        sys.exit(f"Cannot reach the management API at {BASE}: {err.reason}")


def get_messages(queue, count, requeue):
    body = {"count": count, "ackmode": "ack_requeue_true" if requeue else "ack_requeue_false", "encoding": "auto"}
    return call("POST", f"/queues/{VHOST}/{urllib.parse.quote(queue, safe='')}/get", body)


def publish(routing_key, payload, properties):
    body = {"properties": properties, "routing_key": routing_key, "payload": payload, "payload_encoding": "string"}
    return call("POST", f"/exchanges/{VHOST}/{EXCHANGE}/publish", body)


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = parser.add_subparsers(dest="command", required=True)
    sub.add_parser("queues")
    peek = sub.add_parser("peek")
    peek.add_argument("queue")
    peek.add_argument("--count", type=int, default=5)
    pub = sub.add_parser("publish")
    pub.add_argument("type", help="the event type, which is also the routing key, for example task.assigned")
    pub.add_argument("--body", help="payload as a JSON string")
    pub.add_argument("--body-file", help="payload from a file")
    pub.add_argument("--id", default=None, help="message id (a uuid); reuse one to simulate a duplicate delivery")
    replay = sub.add_parser("replay")
    replay.add_argument("queue", help="a dead-letter queue, for example notifications-service.events.dlq")
    args = parser.parse_args()

    if args.command == "queues":
        for queue in sorted(call("GET", f"/queues/{VHOST}"), key=lambda q: q["name"]):
            print(f"{queue['name']:<45} ready={queue.get('messages_ready', 0):<4} unacked={queue.get('messages_unacknowledged', 0):<4} consumers={queue.get('consumers', 0)}")
    elif args.command == "peek":
        messages = get_messages(args.queue, args.count, requeue=True)
        for message in messages:
            props = message.get("properties", {})
            print(f"{props.get('type')}  id={props.get('message_id')}  {message['payload']}")
        print(f"{len(messages)} message(s) shown; nothing was removed")
    elif args.command == "publish":
        text = args.body
        if args.body_file:
            with open(args.body_file, encoding="utf-8") as handle:
                text = handle.read()
        if text is None:
            sys.exit("Give --body or --body-file")
        properties = {
            "message_id": args.id or str(uuid.uuid4()),
            "type": args.type,
            "delivery_mode": 2,
            "content_type": "application/json",
            "headers": {"schema": 1},
        }
        result = publish(args.type, text, properties)
        print(f"message {properties['message_id']} routed: {result.get('routed')}")
    elif args.command == "replay":
        moved = 0
        for message in get_messages(args.queue, 1000, requeue=False):
            props = message.get("properties", {})
            if publish(props.get("type") or message["routing_key"], message["payload"], props).get("routed"):
                moved += 1
        print(f"{moved} message(s) moved back to {EXCHANGE}")


if __name__ == "__main__":
    main()
```
**File: `requests/task-assigned.json`** (a hand-made `task.assigned` payload for the duplicate drill)
```json
{"taskId":"7a500000-0000-4000-8000-000000000004","projectId":"9a000000-0000-4000-8000-000000000001","teamId":"7ea00000-0000-4000-8000-000000000001","title":"Replayed assignment","assigneeId":"b0b00000-0000-4000-8000-000000000002","assignedBy":"a11ce000-0000-4000-8000-000000000001"}
```

### Step 8. Run it and test your three predictions
Folder `microservices`. Start from scratch (a third database and a broker volume are new):
```powershell
docker compose -p code101-ms down -v --remove-orphans
Copy-Item .env.example .env -Force
docker compose -p code101-ms up -d --build --wait
python scripts/mq.py queues
```
Expected (not yet run): one line per queue, including `tasks-service.events`, `tasks-service.events.dlq`, `notifications-service.events`, `notifications-service.events.dlq`, each with `ready=0` and `consumers=1` for the main queues. Open `http://127.0.0.1:15672` and sign in with `tasksteams` / `tasksteams_mq_local_only` (the values of `RABBITMQ_USER` and `RABBITMQ_PASSWORD` in `.env`): the **Exchanges** tab shows `tasksteams.events` (topic) and `tasksteams.dlx` (direct).

**The happy path.** Assign a task to bob and read his notifications:
```powershell
python scripts/call.py --as alice PATCH /v1/tasks/7a500000-0000-4000-8000-000000000004 --body-file requests/update-task.json --if-match 1
python scripts/call.py --as bob GET "/v1/notifications?unread=true"
```
Expected: `200` with `ETag: "2"`; then, within about a second (the relay polls every 500 ms), one notification `Assigned to you: Run the conformance script`. Look at what happened on the way: `docker compose -p code101-ms logs tasks-service --no-log-prefix --tail 5` shows no error; the table `outbox_messages` in the tasks database has `published_at` filled.

**(b) Duplicate.** Deliver the same message twice (a message id you choose is the idempotency key):
```powershell
python scripts/mq.py publish task.assigned --body-file requests/task-assigned.json --id 11111111-1111-4111-8111-111111111111
python scripts/mq.py publish task.assigned --body-file requests/task-assigned.json --id 11111111-1111-4111-8111-111111111111
docker compose -p code101-ms exec -T -e PGPASSWORD=notifications_app_local_only db psql -h 127.0.0.1 -U notifications_app -d notifications -t -A -c "SELECT count(*) FROM notifications WHERE title = 'Assigned to you: Replayed assignment'"
```
Expected: `routed: True` twice, then `1`. The second delivery found its inbox row and did nothing (the metric `inbox.messages{result="duplicate"}` counts it; chapter 7 shows it).

**(c) Poison message.** A body that is not JSON:
```powershell
python scripts/mq.py publish task.assigned --body "this is not json"
python scripts/mq.py peek notifications-service.events.dlq
```
Expected: after about a second (three attempts: 200 ms, 400 ms, plus jitter) the peek shows the message `task.assigned ... this is not json` and `1 message(s) shown; nothing was removed`. The queue behind it kept flowing: publish a valid message with a new id, `python scripts/mq.py publish task.assigned --body-file requests/task-assigned.json --id 22222222-2222-4222-8222-222222222222`, and read bob's notifications with `python scripts/call.py --as bob GET "/v1/notifications?unread=true"`: the list now also holds `Assigned to you: Replayed assignment`. In the notifications log (`docker compose -p code101-ms logs notifications-service --no-log-prefix`) you see two warnings `Handling task.assigned failed (attempt N); retrying` and one error `Giving up on ...`.

**(a) Broker down.** The most important drill:
```powershell
docker compose -p code101-ms stop rabbitmq
python scripts/call.py --as carol POST /v1/tasks/7a500000-0000-4000-8000-000000000006/complete --if-match 1
docker compose -p code101-ms exec -T -e PGPASSWORD=tasks_app_local_only db psql -h 127.0.0.1 -U tasks_app -d tasks -t -A -c "SELECT count(*) FROM outbox_messages WHERE published_at IS NULL"
docker compose -p code101-ms start rabbitmq
python scripts/call.py --as alice GET "/v1/notifications?unread=true"
```
Expected: the `POST` answers `200` with `"status": "done"` (**the broker's absence does not fail the request**: the event is in the outbox); the count is `1`; after the broker is back (and the relay's next poll, several seconds because of the automatic recovery interval of 5 seconds) alice has a notification `Completed: Write the getting started guide`. `docker compose -p code101-ms logs tasks-service` shows the relay's warnings while the broker was away.

**Expected output of the checks in detail (not yet run).** Right after the first start, `python scripts/mq.py queues` prints one line per queue:
```text
notifications-service.events                  ready=0    unacked=0    consumers=1
notifications-service.events.dlq              ready=0    unacked=0    consumers=0
tasks-service.events                          ready=0    unacked=0    consumers=1
tasks-service.events.dlq                      ready=0    unacked=0    consumers=0
```
The assignment, the broker-down `POST` and bob's and alice's notification reads each print `HTTP 200 OK` (the `PATCH` with `ETag: "2"`, the completion with `"status": "done"`). After you copy the solution of the exercise over the project, `dotnet build src/NotificationsService/NotificationsService.csproj --nologo` ends with `0 Error(s)`.

**Clean up** when you stop: `docker compose -p code101-ms down -v --remove-orphans`. The next chapter starts with `up` again.

## How it works
1. **Where each guarantee comes from.** *No lost event:* outbox row in the business transaction + a relay that retries until the broker's confirm. *No lost message after the broker confirmed it:* persistent messages in a durable queue. *No lost message while a consumer is down:* the queue holds it. *No double effect:* the inbox row, in the same transaction as the handler's changes, plus idempotent statements. *No blocked queue:* bounded retries then the dead-letter queue.
2. **What is *not* guaranteed.** Order across different event types or after a retry (a `member.removed` can overtake nothing here because one relay publishes in id order, but two relays or a retry could reorder): handlers are written to be correct whatever the order (upserts, deletes). Delivery *time*: seconds, not milliseconds. **Exactly-once delivery**: nobody can promise it; you get at-least-once plus idempotency.
3. **Why the queue binds to routing keys it computes from the handlers.** The consumer states what it wants; the producer needs no knowledge of its consumers. Adding a consumer changes no producer.
4. **Why a copy needs a seed.** A topic exchange forwards to queues that exist now. `tasks-service.events` did not exist when the seed teams were created, so the seed holds a snapshot. A log-based broker (Kafka, NATS JetStream) could replay history instead: ADR-04 names the trade.
5. **Misconception to correct.** "A message broker makes the system consistent." It moves the inconsistency window from *forever* (lost event) to *seconds*. The system is **eventually** consistent, and every reader must be designed for the window.

## Try it
Starter: `exercise/starter/src/NotificationsService/Messaging/NotificationHandlers.cs`; solution: `exercise/solution/src/NotificationsService/Messaging/NotificationHandlers.cs`. The starter is your `src/NotificationsService/Messaging/NotificationHandlers.cs` plus `TODO` comments, so edit your own file (folder `microservices`). After editing, rebuild: `docker compose -p code101-ms up -d --build --wait notifications-service`.
1. **Guided.** When a member is added with the role `lead`, the notification title must be `You now lead {team name}` and the body `You can add members and projects.` (TODO 1).
2. **Change.** A `member.upserted` message with an empty team name is useless to a person: skip it quietly instead of failing (TODO 2). Then explain why *skipping* is right here and *failing* (dead-letter) would be right for an unreadable body.
3. **Stretch (design).** `member.upserted` is published both when a member is added and when a role changes. Is "You are now in X" correct for a role change? Propose two ways to tell them apart (a new field, a new event type), and state which one needs a schema version bump and which keeps old consumers working.

<details><summary>Solution for rungs 1 and 2</summary>

**File: `exercise/solution/src/NotificationsService/Messaging/NotificationHandlers.cs`**
```csharp
using System.Text.Json;
using Code101.Kit;
using Code101.NotificationsService.Data;

namespace Code101.NotificationsService.Messaging;

// What notifications-service reads: its OWN records, only the fields it needs.
public sealed record MemberUpsertedEvent(Guid TeamId, string TeamName, Guid UserId, string Role, Guid AddedBy);

public sealed record TaskAssignedEvent(Guid TaskId, string Title, Guid AssigneeId, Guid AssignedBy);

public sealed record TaskCompletedEvent(Guid TaskId, string Title, Guid CompletedBy, Guid CreatedBy);

// Turns events into notifications. Nobody is told about their own action. The inbox row (written by the consumer host in the
// same transaction) stops a duplicate delivery before it gets here; the unique key of the table is a second guard.
public sealed class NotificationHandlers : IMessageHandler<NotificationsDbContext>
{
    public IReadOnlyCollection<string> Types { get; } = ["member.upserted", "task.assigned", "task.completed"];

    public Task HandleAsync(NotificationsDbContext db, Incoming message, CancellationToken ct)
    {
        switch (message.Type)
        {
            case "member.upserted":
                var member = Read<MemberUpsertedEvent>(message);
                if (string.IsNullOrWhiteSpace(member.TeamName))
                {
                    return Task.CompletedTask;
                }
                if (member.UserId != member.AddedBy)
                {
                    var isLead = member.Role == "lead";
                    db.Notifications.Add(Make(member.UserId, "member-added",
                        isLead ? $"You now lead {member.TeamName}" : $"You are now in {member.TeamName}",
                        isLead ? "You can add members and projects." : $"Your role: {member.Role}.", message));
                }
                break;
            case "task.assigned":
                var assigned = Read<TaskAssignedEvent>(message);
                if (assigned.AssigneeId != assigned.AssignedBy)
                {
                    db.Notifications.Add(Make(assigned.AssigneeId, "task-assigned", $"Assigned to you: {assigned.Title}", "", message));
                }
                break;
            case "task.completed":
                var completed = Read<TaskCompletedEvent>(message);
                if (completed.CreatedBy != completed.CompletedBy)
                {
                    db.Notifications.Add(Make(completed.CreatedBy, "task-completed", $"Completed: {completed.Title}", "", message));
                }
                break;
        }
        return Task.CompletedTask;
    }

    private static Notification Make(Guid userId, string kind, string title, string body, Incoming message) =>
        new() { UserId = userId, Kind = kind, Title = Trim(title, 200), Body = body, SourceMessageId = message.MessageId };

    private static string Trim(string text, int max) => text.Length <= max ? text : text[..max];

    private static T Read<T>(Incoming message) =>
        JsonSerializer.Deserialize<T>(message.Payload, JsonSerializerOptions.Web)
        ?? throw new InvalidOperationException($"The {message.Type} message has no body.");
}
```
Skipping is right when the message is understood but carries nothing worth showing: retrying cannot make a team name appear, and a dead letter would need a human for nothing. Failing is right when the message cannot be understood at all: a person (or a fixed producer plus a replay) must decide.
</details>

## Check yourself
1. **Predict:** the relay publishes a message, the broker confirms, the process is killed before the commit. What happens after the restart, and what protects the consumer? <details><summary>Answer</summary>The row is still unpublished, so it is published again; the consumer's inbox row (same message id) makes the second delivery a no-op.</details>
2. Why is `BasicNack` called with `requeue: false`? <details><summary>Answer</summary>Requeueing a message that always fails would loop forever and block the queue; without requeue the dead-letter exchange takes it.</details>
3. Why does the handler never call `SaveChanges` or `Commit`? <details><summary>Answer</summary>The host must save the handler's changes and the inbox row in one transaction; a handler that committed early could leave the inbox row missing and break idempotency.</details>
4. What does `FOR UPDATE SKIP LOCKED` buy? <details><summary>Answer</summary>Two relay instances can run at once; each takes rows the other did not lock instead of waiting or publishing the same row.</details>
5. Why are the consumer's records its own copy and not shared with the producer? <details><summary>Answer</summary>Sharing the type would couple the release of both; with own records plus a contract test (chapter 7) a producer may add fields without a lockstep change.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| `ACCESS_REFUSED - Login was refused using authentication mechanism PLAIN` (typical) | The broker volume was created with another user or password | `docker compose -p code101-ms down -v` and start again with the `.env` you want |
| `PRECONDITION_FAILED - inequivalent arg 'x-dead-letter-exchange' for queue ...` (typical) | A queue with the same name exists with other arguments (you changed the queue declaration) | Delete the queue in the management UI or `down -v` |
| A task is assigned and no notification arrives | The relay or the consumer is not connected: look at `/health/ready` of both services and at the logs | `docker compose -p code101-ms logs tasks-service notifications-service` |
| `/health/ready` of a service stays 503 with `"consumer":"down"` | The broker was not ready, the consumer retries every 5 seconds | Wait; check the broker's health and the credentials |
| The same notification appears twice | Two *different* message ids carried the same fact (for example a retried `PATCH` that was not idempotent) | Idempotency of the producer's command, not the consumer's inbox |
| `python scripts/mq.py queues` says `Cannot reach the management API` | The port 15672 is mapped to another host port in `.env` or the broker is down | Set `RABBITMQ_MANAGEMENT_PORT` for the script too |
| After editing `db/notifications.sql` nothing changes | The init scripts only run on an empty volume | `down -v` |
| The poison message is not in the DLQ after a minute | The handler did not throw (it deserialized to defaults) | Use a body that is not JSON at all |

## Best practice
Treat delivery as **at least once** and make the *receiver* decide what "again" means: an inbox keyed by message id, handlers that are idempotent by construction, bounded retries and a dead-letter queue someone is responsible for. Source: Microservices.io, "Transactional outbox" and "Idempotent consumer" <https://microservices.io/patterns/communication-style/idempotent-consumer.html>; RabbitMQ documentation, "Consumer Acknowledgements and Publisher Confirms" <https://www.rabbitmq.com/docs/confirms> and "Dead Letter Exchanges" <https://www.rabbitmq.com/docs/dlx>; RabbitMQ .NET client API guide <https://www.rabbitmq.com/client-libraries/dotnet-api-guide>.

## Going further
- Quorum queues, the production choice for replicated, durable queues: <https://www.rabbitmq.com/docs/quorum-queues> (ADR-04 explains why this lab uses classic queues).
- OpenTelemetry messaging conventions, used for the tags in the relay and the host: <https://opentelemetry.io/docs/specs/semconv/messaging/>.
- C# 301 lesson 07 builds the same outbox against SQLite in a single process; here it crosses a network.

## Summary
- You added RabbitMQ with a durable topic exchange, per-consumer queues and dead-letter queues.
- You wrote a relay with publisher confirms and `SKIP LOCKED`, and a consumer host with an inbox, manual acks, retries with jitter and rejection to a DLQ.
- You gave tasks-service a fresh copy of team facts through events, and built a third service that only listens.
- You tested the broker-down, duplicate and poison-message cases with a script and read the results.

## Next lesson
[06. The saga and resilience](../phase-6-saga-and-resilience/06-saga-and-resilience.md): deleting a team across two services with compensation and a deadline, and a resilience pipeline around the one synchronous call, with failure-injection drills.

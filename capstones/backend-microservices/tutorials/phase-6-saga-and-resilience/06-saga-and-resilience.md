---
track: capstone
level: 301
phase: 6
phase_name: saga-and-resilience
lesson: 06
title: "The saga and resilience: deleting a team across services, and surviving a dead dependency"
time: 120 min
prerequisites: [capstone-backend-microservices-05, csharp-301-06, csharp-301-07, design-301-14]
versions: { dotnet_sdk: "11.0.100", http_resilience: "11.0.0", rabbitmq: "4.4.1", rabbitmq_client: "7.3.0" }
verified: not yet run
source: capstones/backend-microservices/source/phase-6-saga-and-resilience/06-saga-and-resilience/
assets: []
---

# 06. The saga and resilience: deleting a team across services, and surviving a dead dependency

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
By the end of this chapter you will be able to:
- Explain why one `DELETE /v1/teams/{id}` can no longer be one database transaction, and design the sequence of local transactions (a **saga**) that replaces it.
- Name the **pivot** of a saga, write the **compensation** for the steps before it, and show the state of the saga to the people who operate the system.
- Wrap the one synchronous call in a resilience pipeline (timeout per attempt, retries with jitter, bulkhead, circuit breaker) and say what each part protects.
- Run failure-injection drills (stop a service, hang a service, restart it in time) and compare the result with your prediction.

## Recap
1. (Chapter 5) A service saves a change and its event in one local transaction; what makes the event reach the broker? <details><summary>Answer</summary>The outbox relay, which publishes the row and marks it published only after the broker's confirm.</details>
2. (Chapter 5) What stops a duplicate message from having its effect twice? <details><summary>Answer</summary>The inbox row, in the same transaction as the handler's changes.</details>
3. (Chapter 3) What is the one synchronous call tasks-service makes to another service, and when? <details><summary>Answer</summary>`GET /internal/teams/{teamId}/members/{userId}` to teams-service, only when its local copy cannot answer.</details>

## Why it matters
In the monolith, deleting a team and everything it owns is one transaction: either all of it happens or none. Here the team lives in the `teams` database and its projects and tasks live in the `tasks` database. No transaction spans both (a distributed transaction such as two-phase commit would couple the two services' availability, which is the thing we tried to avoid). So the deletion becomes a **saga**: a sequence of local transactions, each followed by an event that triggers the next one, and a **compensation** for every step that can still be undone. A saga gives up isolation: for a moment the system is in an in-between state, and you must decide what every reader sees during it.

The second half of the chapter is about the opposite problem: the synchronous call. A call to a dead or slow service must not block the caller for ever, must not be repeated without limit, and must stop being sent when it clearly does not work.

## What you will build
- In **teams-service**: the saga state (`holding`, `completed`, `compensated`), a new `DELETE /v1/teams/{id}` that starts it, a handler for the answer of tasks-service, a worker that compensates after the deadline, and two admin endpoints to look at the saga.
- In **tasks-service**: the handlers that hold, purge and release a team's projects, and the resilience pipeline around `TeamsClient`.
- In **notifications-service**: two more notifications (`team-deleted`, `team-deletion-cancelled`).
- A script, `scripts/saga.py`, that runs the whole scenario and the failure drill.

```mermaid
stateDiagram-v2
    [*] --> holding: DELETE /v1/teams/{id}<br/>team hidden, deadline set
    holding --> completed: team.content-held received<br/>PIVOT: team deleted for good
    holding --> compensated: deadline passed<br/>team visible again
    completed --> [*]
    compensated --> [*]
```

```mermaid
sequenceDiagram
    autonumber
    participant A as Admin (through the gateway)
    participant TE as teams-service
    participant B as RabbitMQ
    participant TA as tasks-service
    participant NO as notifications-service
    A->>TE: DELETE /v1/teams/{id}
    TE->>TE: one transaction: deleting_since, saga "holding", outbox team.deletion-requested
    TE-->>A: 204 and X-Saga-Id
    TE->>B: team.deletion-requested
    B->>TA: team.deletion-requested
    TA->>TA: one transaction: hold the projects, count them, outbox team.content-held
    TA->>B: team.content-held
    B->>TE: team.content-held
    TE->>TE: one transaction: delete the team (PIVOT), saga "completed", outbox team.deleted
    TE->>B: team.deleted
    B->>TA: team.deleted: purge the projects
    B->>NO: team.deleted: notify every member
    Note over TE,TA: If team.content-held never arrives, after the deadline:<br/>teams-service restores the team, saga "compensated", team.deletion-cancelled<br/>tasks-service releases the hold, notifications-service tells the admin
```

What each part protects you from:

| Failure | Protection | What the caller sees |
|---|---|---|
| tasks-service is down during a team deletion | The saga deadline and the compensation | The team is gone for a short time, then it is back and the admin is told |
| tasks-service is slow to answer an internal call | Timeout per attempt (2 s) and a total timeout (6 s) | A `503` after at most about 6 seconds, never a hang |
| A short network error | Up to 2 retries with exponential delay and jitter (only for a `GET`) | Nothing: the call works on the second try |
| teams-service is dead and every call fails | Circuit breaker (opens at 50% failures, at least 5 calls in 10 s, for 15 s) | A `503` at once instead of waiting for the timeout |
| One slow dependency uses all the threads | Bulkhead: at most 20 calls at the same time | The 21st concurrent call gets a `503` at once |

Conformance: still expected `18 passed, 0 failed` (not yet run). The 18 checks create and delete their own data; the deleted team is invisible from the first moment (`deleting_since`), which is what the delete check reads.

## Before you start
- **Chapter 5 finished** in the folder `microservices` (or start here from `phase-5-events/05-events-and-notifications/code` in the clone `code101/Code101/capstones/backend-microservices/source/` or in `packs/backend-microservices.zip`; copy it to `code101/microservices` first).
- **Tools** (README, [section 2](../../README.md#2-what-to-install)): Docker Desktop running (`docker version`), Python 3.10 or newer (`python --version`; `python3` on macOS and Linux) for the scripts, the .NET SDK 11.0.100 or newer 11.0.x only for the exercise build check (`dotnet --version`). Host ports 8000, 8180, 5432 and 15672 free.
- **Folder:** every command runs in `microservices`.
- **Time:** 120 minutes; break after Step 5.
- **Files:** every file that changes in this chapter is shown in full. The finished code, the exercise starter and the solution are in `code101/Code101/capstones/backend-microservices/source/phase-6-saga-and-resilience/06-saga-and-resilience/`.
- Unchanged from chapter 5 (keep): the gateway (all files except `routes.teams.json`), `Dockerfile`, `.dockerignore`, `Directory.*`, `global.json`, `Microservices.slnx`, `contract/`, `keycloak/`, `db/` (all of it: the saga table and the `held_at` and `deleting_since` columns have existed since chapters 2 and 3), `requests/`, `scripts/call.py`, `scripts/conformance.py`, `scripts/mq.py`; in `Kit` everything except `Kit.csproj` and the new `Resilience` folder; in teams-service the `Access`, the `Data` files `Dtos.cs` and `Entities.cs`, and the endpoint files except `DeleteTeamEndpoint.cs`; in tasks-service everything except what is listed below; in notifications-service everything except `NotificationHandlers.cs`.

New terms (see the [glossary](../../GLOSSARY.md)): **saga**, **compensation**, **pivot**, **orchestration**, **timeout**, **retry with jitter**, **circuit breaker**, **bulkhead**, **failure injection**.

## Steps
### Step 1. Predict
Write down three answers before reading on; Step 8 tests them.
- (a) tasks-service is stopped, then an admin deletes a team. What does `GET /v1/teams/{id}` answer a second later? And 30 seconds later (the deadline of the drill is 20 seconds)?
- (b) Same, but tasks-service is started again 2 seconds after the `DELETE`. Does the saga end `completed` or `compensated`?
- (c) teams-service is stopped and tasks-service needs it (its local copy does not know the team). How long does the first request take, what is the status, and what changes by the third request?

### Step 2. Settings
Two settings are new: how long a saga may wait (`SAGA_DEADLINE_SECONDS`) and the queue that teams-service now reads (`teams-service.events`; it receives `team.content-held`).

**File: `.env.example`**
```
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
SAGA_DEADLINE_SECONDS=120
```

**File: `docker-compose.yml`** (changed: in `teams-service`, the two lines `Rabbit__Queue` and `Saga__DeadlineSeconds`)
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
      Rabbit__Queue: "teams-service.events"
      Saga__DeadlineSeconds: ${SAGA_DEADLINE_SECONDS:-120}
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

The numbers of the resilience pipeline are configuration too: they live in `appsettings.json` of the service that makes the call, so an operator can change them with an environment variable such as `Resilience__Teams__AttemptTimeoutSeconds` without a new build.

**File: `src/TeamsService/appsettings.json`** (changed: the `Saga` section)
```json
{
  "ConnectionStrings": {
    "Default": "Host=127.0.0.1;Port=5432;Database=teams;Username=teams_app;Password=teams_app_local_only;Timeout=5"
  },
  "Saga": {
    "DeadlineSeconds": 120,
    "SweepSeconds": 5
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

**File: `src/TasksService/appsettings.json`** (changed: the `Resilience` section)
```json
{
  "ConnectionStrings": {
    "Default": "Host=127.0.0.1;Port=5432;Database=tasks;Username=tasks_app;Password=tasks_app_local_only;Timeout=5"
  },
  "Services": {
    "Teams": { "BaseUrl": "http://teams-service:8080" }
  },
  "Resilience": {
    "Teams": {
      "AttemptTimeoutSeconds": 2,
      "TotalTimeoutSeconds": 6,
      "MaxRetries": 2,
      "RetryDelayMilliseconds": 200,
      "BreakerFailureRatio": 0.5,
      "BreakerMinimumThroughput": 5,
      "BreakerSamplingSeconds": 10,
      "BreakerBreakSeconds": 15,
      "MaxConcurrent": 20
    }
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

### Step 3. `Kit`: the resilience pipeline
`Microsoft.Extensions.Http.Resilience` provides `AddStandardResilienceHandler`: five strategies in a fixed order around every request of one `HttpClient`. From the outside in: a **total request timeout** (one budget for the whole call, retries included), a **retry** strategy, a **rate limiter** that works as a bulkhead (a concurrency limit), a **circuit breaker**, and a **timeout per attempt**. We only set the numbers, and we check them before the service starts.

**File: `src/Kit/Kit.csproj`** (changed: one package)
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
    <PackageReference Include="Microsoft.Extensions.Http.Resilience" />
    <PackageReference Include="RabbitMQ.Client" />
    <PackageReference Include="OpenTelemetry.Extensions.Hosting" />
    <PackageReference Include="OpenTelemetry.Exporter.OpenTelemetryProtocol" />
    <PackageReference Include="OpenTelemetry.Instrumentation.AspNetCore" />
    <PackageReference Include="OpenTelemetry.Instrumentation.Http" />
    <PackageReference Include="OpenTelemetry.Instrumentation.Runtime" />
  </ItemGroup>

</Project>
```

**File: `src/Kit/Resilience/ResilienceSetup.cs`** (new)
```csharp
using Microsoft.Extensions.Http.Resilience;
using Polly;

namespace Code101.Kit;

// The numbers behind one HTTP dependency. They come from configuration (section Resilience:<name>), so an operator can change them
// without a new build, and Validate refuses combinations that cannot work: better a failed start than a breaker that never opens.
public sealed class ResilienceSettings
{
    public int AttemptTimeoutSeconds { get; init; } = 2;
    public int TotalTimeoutSeconds { get; init; } = 6;
    public int MaxRetries { get; init; } = 2;
    public int RetryDelayMilliseconds { get; init; } = 200;
    public double BreakerFailureRatio { get; init; } = 0.5;
    public int BreakerMinimumThroughput { get; init; } = 5;
    public int BreakerSamplingSeconds { get; init; } = 10;
    public int BreakerBreakSeconds { get; init; } = 15;
    public int MaxConcurrent { get; init; } = 20;

    public void Validate(string name)
    {
        void Require(bool ok, string message)
        {
            if (!ok)
            {
                throw new InvalidOperationException($"Resilience:{name} is not valid: {message}");
            }
        }

        Require(AttemptTimeoutSeconds >= 1, "AttemptTimeoutSeconds must be at least 1.");
        Require(TotalTimeoutSeconds > AttemptTimeoutSeconds, "TotalTimeoutSeconds must be greater than AttemptTimeoutSeconds.");
        Require(MaxRetries is >= 0 and <= 5, "MaxRetries must be between 0 and 5.");
        Require(RetryDelayMilliseconds >= 1, "RetryDelayMilliseconds must be at least 1.");
        Require(BreakerFailureRatio is > 0 and <= 1, "BreakerFailureRatio must be above 0 and at most 1.");
        Require(BreakerMinimumThroughput >= 2, "BreakerMinimumThroughput must be at least 2.");
        Require(BreakerSamplingSeconds >= 2 * AttemptTimeoutSeconds, "BreakerSamplingSeconds must be at least twice AttemptTimeoutSeconds.");
        Require(BreakerBreakSeconds >= 1, "BreakerBreakSeconds must be at least 1.");
        Require(MaxConcurrent >= 1, "MaxConcurrent must be at least 1.");
    }
}

public static class ResilienceSetup
{
    // Wraps every call of one HttpClient in the standard pipeline, from the outside in:
    //   total timeout -> retry (with jitter) -> bulkhead (concurrency limit) -> circuit breaker -> timeout per attempt.
    // A failed call is retried up to MaxRetries times; when too many calls fail the breaker opens and the next calls fail at once.
    public static IHttpClientBuilder AddKitResilience(this IHttpClientBuilder client, IConfiguration configuration, string name)
    {
        var settings = configuration.GetSection($"Resilience:{name}").Get<ResilienceSettings>() ?? new ResilienceSettings();
        settings.Validate(name);

        client.AddStandardResilienceHandler(options =>
        {
            options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(settings.AttemptTimeoutSeconds);
            options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(settings.TotalTimeoutSeconds);

            options.Retry.MaxRetryAttempts = settings.MaxRetries;
            options.Retry.Delay = TimeSpan.FromMilliseconds(settings.RetryDelayMilliseconds);
            options.Retry.BackoffType = DelayBackoffType.Exponential;
            options.Retry.UseJitter = true;
            // Only a safe request is repeated: POST, PUT, PATCH and DELETE are never retried by this pipeline.
            options.Retry.DisableForUnsafeHttpMethods();

            options.CircuitBreaker.FailureRatio = settings.BreakerFailureRatio;
            options.CircuitBreaker.MinimumThroughput = settings.BreakerMinimumThroughput;
            options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(settings.BreakerSamplingSeconds);
            options.CircuitBreaker.BreakDuration = TimeSpan.FromSeconds(settings.BreakerBreakSeconds);

            // The bulkhead: at most MaxConcurrent calls to this dependency at the same time, and no waiting line.
            options.RateLimiter.DefaultRateLimiterOptions.PermitLimit = settings.MaxConcurrent;
            options.RateLimiter.DefaultRateLimiterOptions.QueueLimit = 0;
        });
        return client;
    }
}
```
Three rules the validation enforces, and why: the **total timeout must exceed one attempt** (or no retry could ever happen); the **sampling window must be at least twice the attempt timeout** (the standard handler itself requires it: a breaker that sees fewer than two attempts in its window cannot compute a ratio); and **a retry only makes sense for a call that is safe to repeat**. The pipeline therefore calls `DisableForUnsafeHttpMethods()`: `POST`, `PUT`, `PATCH` and `DELETE` are never retried. The membership call is a `GET`, so a retry changes nothing on the server. A `POST` would need an idempotency key first (chapter 3).

With the defaults, three attempts of 2 seconds plus the delays (0.2 s and 0.4 s, with jitter) are more than the 6 seconds of the total budget, so against a **hung** dependency the third attempt is cut short. That is on purpose: the total timeout is the promise you make to your own caller.

### Step 4. teams-service: the saga
**The state of the saga.** The table `team_deletion_sagas` exists since chapter 2 (`db/teams.sql`). We map it now. There is no foreign key to `teams`: when the saga is completed the team row is gone, and the saga row stays as the record.

**File: `src/TeamsService/Sagas/TeamDeletionSaga.cs`** (new)
```csharp
using System.Diagnostics.Metrics;

namespace Code101.TeamsService.Sagas;

public static class SagaStates
{
    public const string Holding = "holding";
    public const string Completed = "completed";
    public const string Compensated = "compensated";
}

// One row per team deletion: the visible state of the saga. It mirrors team_deletion_sagas in db/teams.sql.
// There is no foreign key to teams: once the saga is completed the team row is gone, and the saga row stays as the record.
public sealed class TeamDeletionSaga
{
    public Guid Id { get; set; }
    public Guid TeamId { get; set; }
    public string TeamName { get; set; } = "";
    public Guid RequestedBy { get; set; }
    public string State { get; set; } = SagaStates.Holding;
    public string? Reason { get; set; }
    public int? ProjectCount { get; set; }
    public int? TaskCount { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset DeadlineAt { get; set; }
    public DateTimeOffset? FinishedAt { get; set; }
}

public sealed record SagaDto(Guid Id, Guid TeamId, string TeamName, Guid RequestedBy, string State, string? Reason,
    int? ProjectCount, int? TaskCount, DateTimeOffset StartedAt, DateTimeOffset DeadlineAt, DateTimeOffset? FinishedAt);

public static class SagaProjections
{
    public static readonly System.Linq.Expressions.Expression<Func<TeamDeletionSaga, SagaDto>> ToSaga = s => new SagaDto(
        s.Id, s.TeamId, s.TeamName, s.RequestedBy, s.State, s.Reason, s.ProjectCount, s.TaskCount, s.StartedAt, s.DeadlineAt, s.FinishedAt);
}

// Saga:DeadlineSeconds is how long tasks-service has to answer before the saga is compensated. Saga:SweepSeconds is how often
// the worker looks for sagas that ran out of time.
public sealed class SagaOptions
{
    public int DeadlineSeconds { get; init; } = 120;
    public int SweepSeconds { get; init; } = 5;
}

public static class SagaTelemetry
{
    private static readonly Meter Meter = new("Code101.Teams");

    // result is "completed" or "compensated": a rising "compensated" count means a downstream service is failing.
    public static readonly Counter<long> Finished = Meter.CreateCounter<long>("saga.finished");
}
```

**File: `src/TeamsService/Data/TeamsDbContext.cs`** (changed: the `Sagas` set and its table)
```csharp
using Code101.Kit;
using Code101.TeamsService.Sagas;
using Microsoft.EntityFrameworkCore;

namespace Code101.TeamsService.Data;

public sealed class TeamsDbContext(DbContextOptions<TeamsDbContext> options) : ServiceDbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<TeamMember> TeamMembers => Set<TeamMember>();
    public DbSet<TeamDeletionSaga> Sagas => Set<TeamDeletionSaga>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        base.OnModelCreating(model);

        model.Entity<User>().ToTable("users");
        model.Entity<Team>().ToTable("teams");
        model.Entity<TeamMember>().ToTable("team_members").HasKey(m => new { m.TeamId, m.UserId });
        model.Entity<TeamDeletionSaga>().ToTable("team_deletion_sagas");

        // Columns the database fills in (defaults and triggers). EF Core leaves them out of INSERT and UPDATE and reads the result back.
        // Version is also the concurrency token: UPDATE ... WHERE version = <the version the client saw>.
        model.Entity<Team>().Property(t => t.Version).IsConcurrencyToken().ValueGeneratedOnAddOrUpdate();
        model.Entity<Team>().Property(t => t.CreatedAt).ValueGeneratedOnAdd();
        model.Entity<Team>().Property(t => t.UpdatedAt).ValueGeneratedOnAddOrUpdate();
        model.Entity<TeamMember>().Property(m => m.JoinedAt).ValueGeneratedOnAdd();

        model.UseSnakeCaseColumns();
    }
}
```

**The three new events** (the payloads of the catalog in the TDD, section 6.1).

**File: `src/TeamsService/Messaging/Events.cs`** (changed: three records)
```csharp
namespace Code101.TeamsService.Messaging;

// What teams-service tells the rest of the system. The records are the payload of the event of the same name (TDD section 6.1).
// Chapter 2 only records them in the outbox table; chapter 5 publishes them.
public sealed record TeamCreated(Guid TeamId, string Name, Guid CreatedBy);

public sealed record MemberUpserted(Guid TeamId, string TeamName, Guid UserId, string Role, Guid AddedBy);

public sealed record MemberRemoved(Guid TeamId, Guid UserId);

// The team deletion saga (chapter 6).
public sealed record TeamDeletionRequested(Guid SagaId, Guid TeamId, Guid RequestedBy);

public sealed record TeamDeleted(Guid SagaId, Guid TeamId, string Name, Guid RequestedBy, IReadOnlyList<Guid> MemberUserIds);

public sealed record TeamDeletionCancelled(Guid SagaId, Guid TeamId, string Name, Guid RequestedBy, string Reason);
```

**Step 1 of the saga: the request.** One local transaction does three things: it hides the team (`deleting_since`; every read in teams-service already ignores such a team, see `Visible()`), it records the saga as `holding` with a deadline, and it puts `team.deletion-requested` in the outbox. The caller gets `204` as the contract says, plus an `X-Saga-Id` header. This replaces the file of chapter 2.

**File: `src/TeamsService/Endpoints/DeleteTeamEndpoint.cs`** (replaced)
```csharp
using Code101.Kit;
using Code101.TeamsService.Access;
using Code101.TeamsService.Data;
using Code101.TeamsService.Messaging;
using Code101.TeamsService.Sagas;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Code101.TeamsService.Endpoints;

// DELETE /v1/teams/{teamId} (lead or admin): starts the deletion saga (chapter 6).
// Other services hold data about the team (its projects and tasks), so it cannot be deleted in one transaction any more.
// This request only does the first step in one local transaction: the team disappears for every reader (deleting_since),
// the saga row records "holding" with a deadline, and team.deletion-requested goes to the outbox. The answer is 204 as the contract
// says; the X-Saga-Id header tells the caller where to look (GET /v1/admin/sagas/{id}).
public static class DeleteTeamEndpoint
{
    public static async Task<IResult> HandleAsync(Guid teamId, HttpContext http, TeamsDbContext db, CurrentUser user, TeamAccess access,
        IOptions<SagaOptions> options, CancellationToken ct)
    {
        await access.RequireTeamAsync(teamId, TeamLevel.Lead, ct);
        var sagaId = await db.WriteAsync(user.Id, async () =>
        {
            var team = await db.Teams.SingleAsync(t => t.Id == teamId, ct);
            var now = DateTimeOffset.UtcNow;
            team.DeletingSince = now;
            var saga = new TeamDeletionSaga
            {
                Id = Guid.NewGuid(),
                TeamId = teamId,
                TeamName = team.Name,
                RequestedBy = user.Id,
                StartedAt = now,
                DeadlineAt = now.AddSeconds(options.Value.DeadlineSeconds),
            };
            db.Sagas.Add(saga);
            db.Emit("team.deletion-requested", new TeamDeletionRequested(saga.Id, teamId, user.Id));
            return saga.Id;
        }, ct);
        http.Response.Headers["X-Saga-Id"] = sagaId.ToString();
        return Results.NoContent();
    }
}
```
Notice what a second `DELETE` of the same team does: `RequireTeamAsync` uses the visible teams only, so it answers `404`. A repeated request cannot start a second saga.

**Step 3 of the saga: the pivot.** When tasks-service says "I hold the content", teams-service deletes the team for good. This is the **pivot**: the one step after which the saga can no longer be undone. Everything that could fail (tasks-service being up and able to hold the data) is done *before* it; everything after it (purge, notify) can only be retried until it works, because the messages are durable and the handlers idempotent.

Two things in the handler matter. `FOR UPDATE` locks the saga row, because the timeout worker below may decide at the same moment that the deadline has passed. Whoever gets the lock first decides; the other one reads the finished state and does nothing. And a late `team.content-held` for a saga that was already compensated is ignored, not retried.

**File: `src/TeamsService/Sagas/ContentHeldHandler.cs`** (new)
```csharp
using System.Text.Json;
using Code101.Kit;
using Code101.TeamsService.Data;
using Code101.TeamsService.Messaging;
using Microsoft.EntityFrameworkCore;

namespace Code101.TeamsService.Sagas;

// What teams-service reads from tasks-service: its OWN record, only the fields it needs.
public sealed record ContentHeldEvent(Guid SagaId, Guid TeamId, int ProjectCount, int TaskCount);

// The pivot of the saga. "tasks-service holds the team's content" means every step that could still fail is done, so the team
// can be deleted for good. From here on nothing is compensated any more: the remaining steps (purge, notify) only move forward.
public sealed class ContentHeldHandler(ILogger<ContentHeldHandler> logger) : IMessageHandler<TeamsDbContext>
{
    public IReadOnlyCollection<string> Types { get; } = ["team.content-held"];

    public async Task HandleAsync(TeamsDbContext db, Incoming message, CancellationToken ct)
    {
        var held = JsonSerializer.Deserialize<ContentHeldEvent>(message.Payload, JsonSerializerOptions.Web)
                   ?? throw new InvalidOperationException("The team.content-held message has no body.");

        // FOR UPDATE: the timeout worker locks the same row. Whoever gets the lock first decides; the other one then sees a finished saga.
        var saga = (await db.Sagas
            .FromSql($"SELECT * FROM team_deletion_sagas WHERE id = {held.SagaId} FOR UPDATE")
            .ToListAsync(ct)).FirstOrDefault();
        if (saga is null || saga.State != SagaStates.Holding)
        {
            logger.LogWarning("Ignoring a late team.content-held for saga {SagaId}: the saga is {State}", held.SagaId, saga?.State ?? "unknown");
            return;
        }

        var memberIds = await db.TeamMembers.Where(m => m.TeamId == saga.TeamId).Select(m => m.UserId).ToListAsync(ct);
        // The audit trigger records who asked for the deletion. The database cascades the delete to team_members.
        await db.Database.ExecuteSqlAsync($"SELECT set_config('app.current_user_id', {saga.RequestedBy.ToString()}, true)", ct);
        await db.Teams.Where(t => t.Id == saga.TeamId).ExecuteDeleteAsync(ct);

        saga.State = SagaStates.Completed;
        saga.ProjectCount = held.ProjectCount;
        saga.TaskCount = held.TaskCount;
        saga.FinishedAt = DateTimeOffset.UtcNow;
        db.Emit("team.deleted", new TeamDeleted(saga.Id, saga.TeamId, saga.TeamName, saga.RequestedBy, memberIds));
        SagaTelemetry.Finished.Add(1, new KeyValuePair<string, object?>("result", SagaStates.Completed));
    }
}
```
The handler never calls `SaveChanges`: the consumer host from chapter 5 saves the saga change, the outbox row and the inbox row in one transaction, and `ExecuteDeleteAsync` already ran inside that transaction.

**The compensation.** If the saga is still `holding` after its deadline, a background worker undoes it. Without it a service that is down would leave a team invisible for ever. `SKIP LOCKED` means a saga that the handler above is finishing right now is not touched.

**File: `src/TeamsService/Sagas/SagaTimeoutWorker.cs`** (new)
```csharp
using Code101.Kit;
using Code101.TeamsService.Data;
using Code101.TeamsService.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Code101.TeamsService.Sagas;

// The compensation. A saga that is still "holding" after its deadline is undone: the team becomes visible again, the saga is
// marked "compensated", and team.deletion-cancelled tells tasks-service to release its hold and notifications-service to tell the admin.
// Without this worker, a service that is down would leave a team invisible forever.
public sealed class SagaTimeoutWorker(IServiceScopeFactory scopes, IOptions<SagaOptions> options, ILogger<SagaTimeoutWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CompensateExpiredAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "The saga timeout worker failed; it will try again");
            }
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(options.Value.SweepSeconds), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private async Task CompensateExpiredAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TeamsDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        // SKIP LOCKED: a saga that the content-held handler is finishing right now is not touched. The locks last until the commit.
        var expired = await db.Sagas
            .FromSql($"""
                      SELECT * FROM team_deletion_sagas
                      WHERE state = 'holding' AND deadline_at <= now()
                      ORDER BY deadline_at LIMIT 20 FOR UPDATE SKIP LOCKED
                      """)
            .ToListAsync(ct);
        foreach (var saga in expired)
        {
            await db.Database.ExecuteSqlAsync($"SELECT set_config('app.current_user_id', {saga.RequestedBy.ToString()}, true)", ct);
            var team = await db.Teams.SingleOrDefaultAsync(t => t.Id == saga.TeamId, ct);
            if (team is not null)
            {
                team.DeletingSince = null;
            }
            saga.State = SagaStates.Compensated;
            saga.Reason = "tasks-service did not confirm before the deadline";
            saga.FinishedAt = DateTimeOffset.UtcNow;
            db.Emit("team.deletion-cancelled",
                new TeamDeletionCancelled(saga.Id, saga.TeamId, saga.TeamName, saga.RequestedBy, saga.Reason));
            SagaTelemetry.Finished.Add(1, new KeyValuePair<string, object?>("result", SagaStates.Compensated));
            logger.LogWarning("Saga {SagaId} for team {TeamId} timed out and was compensated", saga.Id, saga.TeamId);
        }
        if (expired.Count > 0)
        {
            await db.SaveChangesAsync(ct);
        }
        await transaction.CommitAsync(ct);
    }
}
```

**Making the saga visible.** A saga whose state nobody can see is a guess. Two additive endpoints (not in the platform contract, admin only) answer "where is my deletion?".

**File: `src/TeamsService/Sagas/SagaEndpoints.cs`** (new)
```csharp
using Code101.Kit;
using Code101.TeamsService.Data;
using Microsoft.EntityFrameworkCore;

namespace Code101.TeamsService.Sagas;

public static class SagaEndpoints
{
    // Additive endpoints (not in the platform contract): the saga state is visible to admins, so "where is my deletion?" has an answer.
    public static IEndpointRouteBuilder MapSagas(this IEndpointRouteBuilder app)
    {
        var sagas = app.MapGroup("/v1/admin/sagas");
        sagas.MapGet("", ListAsync).RequireAuthorization(AccessPolicies.AdminOnly);
        sagas.MapGet("/{sagaId}", GetAsync).RequireAuthorization(AccessPolicies.AdminOnly);
        return app;
    }

    // GET /v1/admin/sagas?state=holding&limit=20: the newest sagas first (no cursor: this is an operator's view, not a data feed).
    private static async Task<IResult> ListAsync(string? state, int? limit, TeamsDbContext db, CancellationToken ct)
    {
        var size = Paging.CheckLimit(limit);
        if (state is not null && state is not (SagaStates.Holding or SagaStates.Completed or SagaStates.Compensated))
        {
            throw ProblemException.BadRequest("state must be holding, completed or compensated.");
        }
        var query = db.Sagas.AsNoTracking();
        if (state is not null)
        {
            query = query.Where(s => s.State == state);
        }
        var items = await query.OrderByDescending(s => s.StartedAt).Take(size).Select(SagaProjections.ToSaga).ToListAsync(ct);
        return Results.Ok(new Paged<SagaDto>(items, new PageInfo(size, null)));
    }

    // GET /v1/admin/sagas/{sagaId}: the id comes from the X-Saga-Id header of the DELETE that started it.
    private static async Task<IResult> GetAsync(Guid sagaId, TeamsDbContext db, CancellationToken ct)
    {
        var saga = await db.Sagas.AsNoTracking().Where(s => s.Id == sagaId).Select(SagaProjections.ToSaga).SingleOrDefaultAsync(ct)
                   ?? throw ProblemException.NotFound("Saga");
        return Results.Ok(saga);
    }
}
```

**Wiring.** teams-service now consumes (its queue is `teams-service.events`, bound to the types of its handlers: `team.content-held`), registers the handler and the worker, and maps the saga endpoints.

**File: `src/TeamsService/Program.cs`** (replaced)
```csharp
using Code101.Kit;
using Code101.TeamsService.Access;
using Code101.TeamsService.Data;
using Code101.TeamsService.Endpoints;
using Code101.TeamsService.Sagas;

var builder = WebApplication.CreateBuilder(args);
builder.AddKitDefaults("teams-service");
builder.Services.AddKitData<TeamsDbContext>(builder.Configuration);
// Publishes the events that the endpoints record in the outbox table (chapter 5).
builder.Services.AddKitPublisher<TeamsDbContext>(builder.Configuration);
// The deletion saga (chapter 6): teams-service listens for the answer of tasks-service and compensates when it does not come.
builder.Services.Configure<SagaOptions>(builder.Configuration.GetSection("Saga"));
builder.Services.AddKitConsumer<TeamsDbContext>(builder.Configuration);
builder.Services.AddScoped<IMessageHandler<TeamsDbContext>, ContentHeldHandler>();
builder.Services.AddHostedService<SagaTimeoutWorker>();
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
app.MapSagas();
app.MapKitAudit<TeamsDbContext>();

app.Run();
```

### Step 5. tasks-service: hold, purge, release, and the pipeline
**The three handlers.** On `team.deletion-requested` the service counts what it holds and sets `held_at` on the team's projects. Every project read already filters `HeldAt == null` (chapter 3), so from this moment the projects, and through them the tasks and comments, do not exist for any caller. Then it answers with `team.content-held`. On `team.deleted` it deletes the projects (the database cascades to tasks and comments) and forgets the team. On `team.deletion-cancelled` it clears the hold: nothing was lost.

Every statement is safe to run twice (`WHERE held_at IS NULL`, a delete that finds nothing), and the inbox stops a duplicate before it gets here.

**File: `src/TasksService/Messaging/TeamDeletionHandlers.cs`** (new)
```csharp
using System.Text.Json;
using Code101.Kit;
using Code101.TasksService.Data;
using Microsoft.EntityFrameworkCore;

namespace Code101.TasksService.Messaging;

// What tasks-service reads from the three team-deletion events (tasks-service's OWN records, only the fields it needs).
public sealed record DeletionRequestedEvent(Guid SagaId, Guid TeamId);

public sealed record TeamDeletedEvent(Guid SagaId, Guid TeamId, Guid RequestedBy);

public sealed record DeletionCancelledEvent(Guid SagaId, Guid TeamId);

// tasks-service's part of the team deletion saga:
//   team.deletion-requested -> hold the team's projects (they vanish from every read) and answer team.content-held
//   team.deleted            -> the point of no return has passed: purge the projects and forget the team
//   team.deletion-cancelled -> compensation: release the hold, nothing was lost
// Every statement is safe to run twice, and the consumer host's inbox stops a duplicate message before it gets here.
public sealed class TeamDeletionHandlers : IMessageHandler<TasksDbContext>
{
    public IReadOnlyCollection<string> Types { get; } = ["team.deletion-requested", "team.deleted", "team.deletion-cancelled"];

    public async Task HandleAsync(TasksDbContext db, Incoming message, CancellationToken ct)
    {
        switch (message.Type)
        {
            case "team.deletion-requested":
                var requested = Read<DeletionRequestedEvent>(message);
                var projects = await db.Projects.CountAsync(p => p.TeamId == requested.TeamId, ct);
                var tasks = await db.Tasks.CountAsync(t => db.Projects.Any(p => p.Id == t.ProjectId && p.TeamId == requested.TeamId), ct);
                await db.Database.ExecuteSqlAsync(
                    $"UPDATE projects SET held_at = now() WHERE team_id = {requested.TeamId} AND held_at IS NULL", ct);
                db.Emit("team.content-held", new TeamContentHeld(requested.SagaId, requested.TeamId, projects, tasks));
                break;
            case "team.deleted":
                var deleted = Read<TeamDeletedEvent>(message);
                // The audit trigger records who asked for the deletion, not "nobody".
                await db.Database.ExecuteSqlAsync($"SELECT set_config('app.current_user_id', {deleted.RequestedBy.ToString()}, true)", ct);
                await db.Database.ExecuteSqlAsync($"DELETE FROM projects WHERE team_id = {deleted.TeamId}", ct);
                await db.Database.ExecuteSqlAsync($"DELETE FROM member_refs WHERE team_id = {deleted.TeamId}", ct);
                await db.Database.ExecuteSqlAsync($"DELETE FROM team_refs WHERE team_id = {deleted.TeamId}", ct);
                break;
            case "team.deletion-cancelled":
                var cancelled = Read<DeletionCancelledEvent>(message);
                await db.Database.ExecuteSqlAsync(
                    $"UPDATE projects SET held_at = NULL WHERE team_id = {cancelled.TeamId} AND held_at IS NOT NULL", ct);
                break;
        }
    }

    private static T Read<T>(Incoming message) =>
        JsonSerializer.Deserialize<T>(message.Payload, JsonSerializerOptions.Web)
        ?? throw new InvalidOperationException($"The {message.Type} message has no body.");
}
```

**File: `src/TasksService/Messaging/Events.cs`** (changed: one record)
```csharp
namespace Code101.TasksService.Messaging;

// What tasks-service tells the rest of the system. The records are the payload of the event of the same name (TDD section 6.1).
// Chapter 3 only records them in the outbox table; chapter 5 publishes them.
public sealed record TaskAssigned(Guid TaskId, Guid ProjectId, Guid TeamId, string Title, Guid AssigneeId, Guid AssignedBy);

public sealed record TaskCompleted(Guid TaskId, Guid ProjectId, Guid TeamId, string Title, Guid CompletedBy, Guid CreatedBy);

// The answer in the team deletion saga: "I hold this team's projects; there are this many" (chapter 6).
public sealed record TeamContentHeld(Guid SagaId, Guid TeamId, int ProjectCount, int TaskCount);
```

**The client.** The client itself changes in two small ways: it logs *which* protection acted (the exception type), and it treats the exceptions of the pipeline like any other "the other service is not available" error: a `503` with `Retry-After`. The request is a `GET`, so the pipeline may repeat it.

**File: `src/TasksService/Access/TeamsClient.cs`** (replaced)
```csharp
using System.Net;
using Code101.Kit;
using Polly.CircuitBreaker;
using Polly.RateLimiting;
using Polly.Timeout;

namespace Code101.TasksService.Access;

// The answer of teams-service's internal membership call. This is tasks-service's OWN copy of the shape (the consumer owns it);
// the contract test in chapter 7 checks that teams-service still produces it.
public sealed record MembershipReply(Guid TeamId, string TeamName, Guid UserId, string? Role);

// The only synchronous call tasks-service makes to another service (ADR-09). Program.cs wraps this client in the resilience pipeline
// (chapter 6): a timeout per attempt, retries with jitter, a bulkhead and a circuit breaker. The call is a GET, so a retry is safe.
public sealed class TeamsClient(HttpClient http, IHttpContextAccessor accessor, ILogger<TeamsClient> logger)
{
    // Null when the team does not exist (or is being deleted). Otherwise the user's role in it, null when not a member.
    public async Task<MembershipReply?> GetMembershipAsync(Guid teamId, Guid userId, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/internal/teams/{teamId}/members/{userId}");
        // Relay the caller's own token, so the callee authorizes the same user (ADR-10). No second credential exists to leak.
        if (accessor.HttpContext?.Request.Headers.Authorization.ToString() is { Length: > 0 } authorization)
        {
            request.Headers.TryAddWithoutValidation("Authorization", authorization);
        }
        try
        {
            using var response = await http.SendAsync(request, ct);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<MembershipReply>(ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or TimeoutRejectedException
                                       or BrokenCircuitException or RateLimiterRejectedException
                                   && !ct.IsCancellationRequested)
        {
            // The type tells the operator which protection acted: a timeout, an open breaker, a full bulkhead, or the call itself.
            logger.LogWarning("The call to teams-service failed: {Reason}", ex.GetType().Name);
            throw ProblemException.Unavailable("teams-service is not available right now. Try again in a few seconds.");
        }
    }
}
```
`ProblemException.Unavailable` becomes a `503` with `Retry-After: 5` (the exception handler of `Kit` adds the header, chapter 1).

**File: `src/TasksService/Program.cs`** (changed: the second handler and the client with its pipeline; the `client.Timeout` of chapter 3 is gone)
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
builder.Services.AddScoped<IMessageHandler<TasksDbContext>, TeamDeletionHandlers>();
// Tokens are validated here again, even though the gateway did it: a request that bypasses the gateway is still checked (ADR-10).
builder.Services.AddKeycloakJwt(builder.Configuration);
builder.Services.AddKitAuthorization();

// The one synchronous call to another service, inside the resilience pipeline. The pipeline owns the timeouts
// (a timeout per attempt and one for the whole call), so the plain HttpClient.Timeout of chapter 3 is gone.
builder.Services.AddHttpClient<TeamsClient>(client =>
    client.BaseAddress = new Uri(builder.Configuration["Services:Teams:BaseUrl"] ?? "http://teams-service:8080"))
    .AddKitResilience(builder.Configuration, "Teams");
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

### Step 6. notifications-service and the gateway
**Two more notifications.** Members of a deleted team learn about it (except the admin who did it); the admin learns when a deletion was cancelled. The kinds `team-deleted` and `team-deletion-cancelled` have been allowed by the `CHECK` constraint of `db/notifications.sql` since chapter 5.

**File: `src/NotificationsService/Messaging/NotificationHandlers.cs`** (changed: two records and two cases)
```csharp
using System.Text.Json;
using Code101.Kit;
using Code101.NotificationsService.Data;

namespace Code101.NotificationsService.Messaging;

// What notifications-service reads: its OWN records, only the fields it needs.
public sealed record MemberUpsertedEvent(Guid TeamId, string TeamName, Guid UserId, string Role, Guid AddedBy);

public sealed record TaskAssignedEvent(Guid TaskId, string Title, Guid AssigneeId, Guid AssignedBy);

public sealed record TaskCompletedEvent(Guid TaskId, string Title, Guid CompletedBy, Guid CreatedBy);

public sealed record TeamDeletedEvent(Guid TeamId, string Name, Guid RequestedBy, IReadOnlyList<Guid> MemberUserIds);

public sealed record TeamDeletionCancelledEvent(Guid TeamId, string Name, Guid RequestedBy, string Reason);

// Turns events into notifications. Nobody is told about their own action. The inbox row (written by the consumer host in the
// same transaction) stops a duplicate delivery before it gets here; the unique key of the table is a second guard.
public sealed class NotificationHandlers : IMessageHandler<NotificationsDbContext>
{
    public IReadOnlyCollection<string> Types { get; } =
        ["member.upserted", "task.assigned", "task.completed", "team.deleted", "team.deletion-cancelled"];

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
            case "team.deleted":
                var deleted = Read<TeamDeletedEvent>(message);
                foreach (var userId in deleted.MemberUserIds.Where(id => id != deleted.RequestedBy).Distinct())
                {
                    db.Notifications.Add(Make(userId, "team-deleted", $"Team deleted: {deleted.Name}",
                        "The team and its projects were removed.", message));
                }
                break;
            case "team.deletion-cancelled":
                var cancelled = Read<TeamDeletionCancelledEvent>(message);
                db.Notifications.Add(Make(cancelled.RequestedBy, "team-deletion-cancelled",
                    $"Deleting {cancelled.Name} was cancelled", $"Nothing was deleted. Reason: {cancelled.Reason}.", message));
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

**The gateway route.** `routes.teams.json` already had `teams-sagas` (`/v1/admin/sagas/{**rest}`) since chapter 1. To be independent of how the router treats an empty catch-all, we add an explicit route for the list itself, as we did for `/v1/teams`.

**File: `src/Gateway/routes.teams.json`** (changed: one route)
```json
{
  "ReverseProxy": {
    "Routes": {
      "teams-me": {
        "ClusterId": "teams",
        "AuthorizationPolicy": "authenticated",
        "Match": { "Path": "/v1/me" }
      },
      "teams-users": {
        "ClusterId": "teams",
        "AuthorizationPolicy": "authenticated",
        "Match": { "Path": "/v1/users" }
      },
      "teams-teams": {
        "ClusterId": "teams",
        "AuthorizationPolicy": "authenticated",
        "Order": 20,
        "Match": { "Path": "/v1/teams" }
      },
      "teams-teams-sub": {
        "ClusterId": "teams",
        "AuthorizationPolicy": "authenticated",
        "Order": 20,
        "Match": { "Path": "/v1/teams/{**rest}" }
      },
      "teams-sagas": {
        "ClusterId": "teams",
        "AuthorizationPolicy": "authenticated",
        "Match": { "Path": "/v1/admin/sagas/{**rest}" }
      },
      "teams-sagas-list": {
        "ClusterId": "teams",
        "AuthorizationPolicy": "authenticated",
        "Match": { "Path": "/v1/admin/sagas" }
      },
      "audit-teams": {
        "ClusterId": "teams",
        "AuthorizationPolicy": "authenticated",
        "Order": 5,
        "Match": {
          "Path": "/v1/audit-log",
          "QueryParameters": [
            { "Name": "entityType", "Values": [ "team", "member" ], "Mode": "Exact" }
          ]
        }
      },
      "audit-default": {
        "ClusterId": "teams",
        "AuthorizationPolicy": "authenticated",
        "Order": 90,
        "Match": { "Path": "/v1/audit-log" }
      }
    },
    "Clusters": {
      "teams": {
        "Destinations": {
          "teams-service": { "Address": "http://teams-service:8080/" }
        },
        "HttpRequest": { "ActivityTimeout": "00:00:30" }
      }
    }
  },
  "Health": {
    "Services": {
      "teams": { "Url": "http://teams-service:8080/health/ready", "Critical": true }
    }
  }
}
```

### Step 7. A script that runs the scenario and the drill
One script does what you would otherwise type by hand: create a team with a member and a project, delete it, follow the saga, then look at what a caller sees. With `--stop` it stops a service before the `DELETE`: that is the failure injection.

**File: `scripts/saga.py`** (new)
```python
#!/usr/bin/env python3
"""Look at and drive the team deletion saga through the gateway, as alice (admin). Standard library only.

  python scripts/saga.py list [--state holding]            the newest sagas
  python scripts/saga.py wait <sagaId> [--timeout 180]     print each state change until the saga ends
  python scripts/saga.py demo [--stop tasks-service] [--restart-after 5] [--compose-project code101-ms]

demo creates a team with a project, deletes the team, follows the saga and then checks what the callers can see.
With --stop it stops one service before the DELETE and starts it again when the saga ended (or after --restart-after seconds):
that is the failure drill of chapter 6.

The saga id is in the X-Saga-Id header of the DELETE /v1/teams/{id} answer.
Exit code of wait and demo: 0 completed, 2 compensated, 1 anything else.
"""
import argparse
import json
import os
import subprocess
import sys
import time
import urllib.error
import urllib.request
import uuid

from call import BASE_URL, token_for

FINAL = {"completed": 0, "compensated": 2}
BOB = "b0b00000-0000-4000-8000-000000000002"


def send(method, path, body=None, extra=None):
    headers = {"Authorization": f"Bearer {token_for('alice')}", "Accept": "application/json", **(extra or {})}
    data = None
    if body is not None:
        data = json.dumps(body).encode()
        headers["Content-Type"] = "application/json"
    request = urllib.request.Request(BASE_URL + path, data=data, headers=headers, method=method)
    try:
        with urllib.request.urlopen(request, timeout=30) as response:
            status, received, raw = response.status, response.headers, response.read()
    except urllib.error.HTTPError as err:
        status, received, raw = err.code, err.headers, err.read()
    return status, received, (json.loads(raw) if raw else None)


def describe(saga):
    return (f"{saga['id']}  team={saga['teamName']!r}  state={saga['state']}  "
            f"projects={saga['projectCount']}  tasks={saga['taskCount']}  reason={saga['reason']}")


def watch(saga_id, timeout, on_tick=None):
    started = time.monotonic()
    last = None
    while True:
        elapsed = time.monotonic() - started
        saga = send("GET", f"/v1/admin/sagas/{saga_id}")[2]
        if saga["state"] != last:
            print(f"{elapsed:6.1f}s  {describe(saga)}")
            last = saga["state"]
        if saga["state"] in FINAL:
            return saga["state"]
        if elapsed >= timeout:
            print("The saga is still running.")
            return None
        if on_tick:
            on_tick(elapsed)
        time.sleep(2)


def require(ok, message):
    if not ok:
        sys.exit(message)


def compose(project, *args):
    subprocess.call(["docker", "compose", "-p", project, *args])


def demo(args):
    suffix = uuid.uuid4().hex[:6]
    status, _, team = send("POST", "/v1/teams", {"name": f"Saga demo {suffix}"}, {"Idempotency-Key": f"saga-demo-{suffix}-team"})
    require(status == 201, f"Creating the team answered {status}")
    team_id = team["id"]
    status, _, _ = send("PUT", f"/v1/teams/{team_id}/members/{BOB}", {"role": "member"})
    require(status in (200, 201), f"Adding bob answered {status}")
    status, _, project = send("POST", f"/v1/teams/{team_id}/projects", {"key": "SAGA", "name": "Saga demo project"},
                              {"Idempotency-Key": f"saga-demo-{suffix}-project"})
    require(status == 201, f"Creating the project answered {status}")
    project_id = project["id"]
    print(f"team {team_id}, project {project_id}")

    if args.stop:
        compose(args.compose_project, "stop", args.stop)
        print(f"stopped {args.stop}")
    status, headers, _ = send("DELETE", f"/v1/teams/{team_id}")
    require(status == 204, f"The DELETE answered {status}")
    saga_id = headers["X-Saga-Id"]
    print(f"DELETE answered {status}, saga {saga_id}")
    print(f"team right after the DELETE: {send('GET', f'/v1/teams/{team_id}')[0]}")

    stopped = bool(args.stop)

    def tick(elapsed):
        nonlocal stopped
        if stopped and args.restart_after is not None and elapsed >= args.restart_after:
            compose(args.compose_project, "start", args.stop)
            stopped = False

    state = watch(saga_id, args.timeout, tick)
    print(f"saga ended: {state}")
    if stopped:
        compose(args.compose_project, "start", args.stop)

    print(f"team after the saga: {send('GET', f'/v1/teams/{team_id}')[0]}")
    expected = 404 if state == "completed" else 200
    until = time.monotonic() + 90
    code = None
    while time.monotonic() < until:
        code = send("GET", f"/v1/projects/{project_id}")[0]
        if code == expected:
            break
        time.sleep(2)
    print(f"project after the saga: {code}")
    return FINAL.get(state, 1)


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = parser.add_subparsers(dest="command", required=True)
    listing = sub.add_parser("list")
    listing.add_argument("--state", choices=["holding", "completed", "compensated"])
    waiting = sub.add_parser("wait")
    waiting.add_argument("saga_id")
    waiting.add_argument("--timeout", type=int, default=180)
    demonstration = sub.add_parser("demo")
    demonstration.add_argument("--stop", help="a compose service to stop before the DELETE, for example tasks-service")
    demonstration.add_argument("--restart-after", type=int, help="seconds after the DELETE to start the stopped service again")
    demonstration.add_argument("--timeout", type=int, default=180)
    demonstration.add_argument("--compose-project", default=os.environ.get("COMPOSE_PROJECT_NAME", "code101-ms"))
    args = parser.parse_args()

    if args.command == "list":
        query = f"?state={args.state}" if args.state else ""
        for saga in send("GET", f"/v1/admin/sagas{query}")[2]["items"]:
            print(describe(saga))
        return 0
    if args.command == "wait":
        return FINAL.get(watch(args.saga_id, args.timeout), 1)
    return demo(args)


if __name__ == "__main__":
    sys.exit(main())
```

### Step 8. Run it and test your three predictions
Folder `microservices`. For the drills the saga deadline is 20 seconds instead of 120. No schema changed, so `down -v` is not needed, but the images must be rebuilt. Create `.env` from the example and change the one line `SAGA_DEADLINE_SECONDS=120` to `SAGA_DEADLINE_SECONDS=20` (open `.env` in an editor, or run the command for your system):
```powershell
Copy-Item .env.example .env -Force
(Get-Content .env) -replace 'SAGA_DEADLINE_SECONDS=120', 'SAGA_DEADLINE_SECONDS=20' | Set-Content .env
docker compose -p code101-ms up -d --build --wait
python scripts/conformance.py
```
On macOS and Linux the first two lines are `cp .env.example .env` and `sed -i.bak 's/SAGA_DEADLINE_SECONDS=120/SAGA_DEADLINE_SECONDS=20/' .env`. Check: `docker compose -p code101-ms config` prints `Saga__DeadlineSeconds: "20"` under `teams-service`.
Expected (not yet run): all services healthy; the last line of the conformance script `18 passed, 0 failed`.

**The happy saga.**
```powershell
python scripts/saga.py demo
```
Expected (not yet run; ids and the name suffix differ):
```
team 3f0c...-..., project 9b1d...-...
DELETE answered 204, saga 6e4a...-...
team right after the DELETE: 404
   0.1s  6e4a...-...  team='Saga demo a1b2c3'  state=holding  projects=None  tasks=None  reason=None
   2.2s  6e4a...-...  team='Saga demo a1b2c3'  state=completed  projects=1  tasks=0  reason=None
saga ended: completed
team after the saga: 404
project after the saga: 404
```
Read it as a story. The team is invisible the moment the `DELETE` answers (`404`), long before the saga ends. `holding` lasts about two seconds: the relay polls every 500 ms and three hops (request, held, deleted) each cost a poll. `projects=1` is the number tasks-service reported when it held the content. Then bob, a member of the deleted team, has a notification:
```powershell
python scripts/call.py --as bob GET "/v1/notifications?unread=true"
python scripts/saga.py list --state completed
```
Expected: `HTTP 200 OK` with an item titled `Team deleted: Saga demo a1b2c3`; the list shows the saga with `state=completed` and `projects=1`. Alice is not notified of her own action.

**(a) tasks-service is down: the compensation.**
```powershell
python scripts/saga.py demo --stop tasks-service
```
Expected (not yet run): after `stopped tasks-service` and the `DELETE`, the saga stays `holding`; about 20 to 25 seconds later (the deadline plus up to one sweep of 5 seconds):
```
stopped tasks-service
DELETE answered 204, saga 0b77...-...
team right after the DELETE: 404
   0.1s  0b77...-...  team='Saga demo d4e5f6'  state=holding  projects=None  tasks=None  reason=None
  24.3s  0b77...-...  team='Saga demo d4e5f6'  state=compensated  projects=None  tasks=None  reason=tasks-service did not confirm before the deadline
saga ended: compensated
team after the saga: 200
project after the saga: 200
```
The team was gone for the length of the deadline and is back, with its projects, and the script exits with code 2. What happened to the messages? `team.deletion-requested` waited in the durable queue `tasks-service.events` while the service was down. The script then started the service: it processed the request (a hold and a `team.content-held` that teams-service ignored: the saga was already compensated, look for `Ignoring a late team.content-held` in the teams-service log) and then `team.deletion-cancelled`, which released the hold. The end state is right, because every handler is idempotent and the messages are ordered in one queue. Alice, who asked for the deletion, has the notification `Deleting Saga demo d4e5f6 was cancelled`:
```powershell
python scripts/call.py --as alice GET "/v1/notifications?unread=true"
```

**(b) tasks-service comes back in time.**
```powershell
python scripts/saga.py demo --stop tasks-service --restart-after 2
```
Expected (not yet run): `saga ended: completed` and `project after the saga: 404`. The service needs a few seconds to start; the deadline (20 s) is far enough away. The same failure, a different outcome: the **deadline** decides, not the failure. That is why the deadline is a design decision: too short and a slow restart cancels deletions that would have worked; too long and a team stays invisible while someone waits.

**(c) teams-service is dead, tasks-service needs it.** Make tasks-service forget the Mobile Team (so that its local copy cannot answer), stop teams-service, and ask three times:
```powershell
docker compose -p code101-ms exec -T -e PGPASSWORD=tasks_app_local_only db psql -h 127.0.0.1 -U tasks_app -d tasks -c "DELETE FROM member_refs WHERE team_id = '7ea00000-0000-4000-8000-000000000002'; DELETE FROM team_refs WHERE team_id = '7ea00000-0000-4000-8000-000000000002'"
docker compose -p code101-ms stop teams-service
python scripts/call.py --as alice GET /v1/teams/7ea00000-0000-4000-8000-000000000002/projects
python scripts/call.py --as alice GET /v1/teams/7ea00000-0000-4000-8000-000000000002/projects
python scripts/call.py --as alice GET /v1/teams/7ea00000-0000-4000-8000-000000000002/projects
docker compose -p code101-ms logs tasks-service --no-log-prefix
```
Expected (run on Docker Desktop for Windows): each call answers `HTTP 503`, with `Retry-After: 5` and a problem body whose `detail` is `teams-service is not available right now. Try again in a few seconds.` The first call takes about 7 seconds and the second about 5: the name `teams-service` no longer resolves, but the lookup does not fail at once, it hangs until the 2-second attempt timeout, so every attempt is a timeout and the 6-second total timeout ends the first request. The third call answers at once (a fraction of a second). The log explains why:
```
The call to teams-service failed: TimeoutRejectedException
The call to teams-service failed: BrokenCircuitException
The call to teams-service failed: BrokenCircuitException
```
The failed attempts of the first two requests are above the 50% and above the minimum of 5 in ten seconds: the breaker opened during the second request and the third request did not even try. Depending on your Docker network the lookup can fail at once instead; the log then starts with `HttpRequestException`. Start teams-service again and repeat the call until it works:
```powershell
docker compose -p code101-ms start teams-service
python scripts/call.py --as alice GET /v1/teams/7ea00000-0000-4000-8000-000000000002/projects
```
Expected: `503` for up to 15 seconds (the break duration; the breaker then lets one call through, finds it working and closes), then `HTTP 200 OK` with the project `Mobile App`.

**(d) A hung dependency (not automated).** A stopped service usually fails fast (on Docker Desktop the name lookup can hang for the attempt timeout, as in (c)). The nastier failure is a service that accepts the connection and never answers. Docker can freeze one:
```powershell
docker compose -p code101-ms pause teams-service
python scripts/call.py --as alice GET /v1/teams/7ea00000-0000-4000-8000-000000000002/projects
docker compose -p code101-ms unpause teams-service
```
Expected (not yet run): (if the local copy was wiped as in (c) and the breaker is closed) a `503` after about **6 seconds**: attempts of 2 seconds each, cut off by the total timeout. Without the pipeline the caller would wait for the default 100 seconds of an `HttpClient`. A breaker only opens against a hung service when enough calls arrive in parallel (several terminals): a single caller makes at most five slow attempts in ten seconds, which is the minimum, so measure it before you trust it.

**Clean up.** Set the deadline back in `.env` (`SAGA_DEADLINE_SECONDS=120`, or delete `.env` and copy `.env.example` again), then `docker compose -p code101-ms down -v --remove-orphans`. The next chapter starts with `up` again.

## How it works
1. **Why an orchestrated saga.** teams-service knows the whole story: it starts the saga, waits for the answer, decides the pivot, applies the deadline. The alternative, **choreography**, has each service react to the previous one's event with nobody in charge. For two services that would be fine; as the steps grow, the flow becomes impossible to read from any single place. The price of orchestration: the orchestrator is a coordination point (it must be correct and observable, which is why the saga row and the admin endpoints exist).
2. **Why "hide, then delete".** The team has to disappear for readers at once (the contract says a deleted team is a `404`), but must not be deleted until we know the rest of the system agrees. `deleting_since` and `held_at` are *semantic locks*: the data exists but nobody can see it. That is a saga's lack of isolation made explicit.
3. **Why a pivot.** A compensation must be possible for every step before it. Deleting the team is the one step that cannot be undone, so it goes after the one step that could fail. After it, only steps that can be retried until they succeed remain.
4. **What this saga does not guarantee.** (i) *Isolation*: between `holding` and the end, a lead of the team with a valid token who talks to tasks-service can still create a project: the team is still known to its local copy. The purge deletes every project of the team, so nothing is left behind, but the request succeeded at a moment when the team was already being deleted. (ii) *No version drift*: holding and releasing a project is an `UPDATE`, so its ETag changes twice; a client with the old ETag gets `412` and must reload. (iii) *Ordering across redelivery*: if `team.deletion-requested` ended in the dead-letter queue and was replayed after the cancellation, it would hold the projects again. A production saga stores the saga id on the hold and ignores a request for a saga that is already finished. (iv) *Contract*: a `204` promises a finished deletion, and the saga can still be compensated; the platform contract would be better served by `202 Accepted` with a status resource. This is recorded in ADR-16 and in `CONTRACT-NOTES.md` as a proposal for contract v1.1.
5. **How the resilience pieces fit, and what each one costs.** *Timeouts* are the foundation: every other part needs a call that ends. *Retries* multiply load on a service that is already struggling (three attempts is three times the traffic), which is why they use jitter (so clients do not retry in step) and why a **breaker** sits inside the retry. *The breaker* trades a few wrongly refused calls for the dependency's chance to recover. *The bulkhead* limits the damage of one slow dependency to one pool. None of this replaces the **local copy**: the best way to survive the death of teams-service is to not need it, which is why the call only happens on a miss.
6. **When not to use a saga.** If the data can live in one database, use a transaction. If a late cleanup is acceptable (nobody can see the data and it is deleted by a job within the hour), a soft delete and a janitor are simpler than a saga. If the steps need strict isolation (money moving between accounts), a saga's in-between state is a defect you must design out, or you keep the data together. If you cannot afford to operate the compensation path (alerts, runbooks, tests of the failure), the saga's failure branch is code that has never run.
7. **Misconception to correct.** "Resilience makes the failures go away." It decides *how* the failure looks to the caller: fast and explicit instead of slow and mysterious. The caller still has no answer.

## Try it
Starter: `exercise/starter/src/TeamsService/Sagas/SagaEndpoints.cs`; solution: `exercise/solution/src/TeamsService/Sagas/SagaEndpoints.cs`. The starter is your `src/TeamsService/Sagas/SagaEndpoints.cs` plus two `TODO` comments, so edit your own file (folder `microservices`) and rebuild: `docker compose -p code101-ms up -d --build --wait teams-service`.
1. **Guided (configuration).** Run drill (a) with `SAGA_DEADLINE_SECONDS=60` and then with `10`. Before you run: when does the compensation happen, and what is the lowest deadline that still lets drill (b) complete? Write the numbers, run, and explain any difference (hint: the sweep interval and the time tasks-service needs to start).
2. **Change (code).** Add two filters to `GET /v1/admin/sagas`: `teamId` (only the sagas of one team) and `overdue=true` (sagas that are still `holding` after their deadline: the ones an operator should look at). The starter has two TODO comments.
3. **Stretch (design).** An operator wants to cancel a `holding` saga by hand (`POST /v1/admin/sagas/{id}/cancel`). Sketch the handler without writing it: which row must it lock, what must it check, which event does it emit, and what happens when `team.content-held` arrives a moment later? Then say which existing method it should share code with.

<details><summary>Solution for rungs 2 and 3</summary>

**File: `exercise/solution/src/TeamsService/Sagas/SagaEndpoints.cs`**
```csharp
using Code101.Kit;
using Code101.TeamsService.Data;
using Microsoft.EntityFrameworkCore;

namespace Code101.TeamsService.Sagas;

public static class SagaEndpoints
{
    // Additive endpoints (not in the platform contract): the saga state is visible to admins, so "where is my deletion?" has an answer.
    public static IEndpointRouteBuilder MapSagas(this IEndpointRouteBuilder app)
    {
        var sagas = app.MapGroup("/v1/admin/sagas");
        sagas.MapGet("", ListAsync).RequireAuthorization(AccessPolicies.AdminOnly);
        sagas.MapGet("/{sagaId}", GetAsync).RequireAuthorization(AccessPolicies.AdminOnly);
        return app;
    }

    // GET /v1/admin/sagas?state=holding&teamId=...&overdue=true&limit=20: the newest sagas first (no cursor: an operator's view, not a data feed).
    private static async Task<IResult> ListAsync(string? state, Guid? teamId, bool? overdue, int? limit, TeamsDbContext db, CancellationToken ct)
    {
        var size = Paging.CheckLimit(limit);
        if (state is not null && state is not (SagaStates.Holding or SagaStates.Completed or SagaStates.Compensated))
        {
            throw ProblemException.BadRequest("state must be holding, completed or compensated.");
        }
        var query = db.Sagas.AsNoTracking();
        if (state is not null)
        {
            query = query.Where(s => s.State == state);
        }
        if (teamId is not null)
        {
            query = query.Where(s => s.TeamId == teamId);
        }
        if (overdue == true)
        {
            var now = DateTimeOffset.UtcNow;
            query = query.Where(s => s.State == SagaStates.Holding && s.DeadlineAt < now);
        }
        var items = await query.OrderByDescending(s => s.StartedAt).Take(size).Select(SagaProjections.ToSaga).ToListAsync(ct);
        return Results.Ok(new Paged<SagaDto>(items, new PageInfo(size, null)));
    }

    // GET /v1/admin/sagas/{sagaId}: the id comes from the X-Saga-Id header of the DELETE that started it.
    private static async Task<IResult> GetAsync(Guid sagaId, TeamsDbContext db, CancellationToken ct)
    {
        var saga = await db.Sagas.AsNoTracking().Where(s => s.Id == sagaId).Select(SagaProjections.ToSaga).SingleOrDefaultAsync(ct)
                   ?? throw ProblemException.NotFound("Saga");
        return Results.Ok(saga);
    }
}
```
Check: `python scripts/call.py --as alice GET "/v1/admin/sagas?overdue=true"` answers `200` with an empty `items` list when no saga is late, and `python scripts/call.py --as alice GET "/v1/admin/sagas?teamId=not-a-guid"` answers `400` (the binder cannot read the Guid). To build the solution: replace your `src/TeamsService/Sagas/SagaEndpoints.cs` with the solution file above, rebuild with `docker compose -p code101-ms up -d --build --wait teams-service`, and run the two checks; or only compile it with `dotnet build src/TeamsService/TeamsService.csproj --nologo`, which ends with `0 Error(s)`.

Rung 3 (no code): the handler locks the saga row with `SELECT ... FOR UPDATE`, exactly like `ContentHeldHandler` and the timeout worker (a third party in the same decision, so it uses the same lock). It checks that the state is still `holding` (otherwise `409`: the saga already ended). It does what the worker does for one saga: `deleting_since = NULL`, state `compensated`, `reason = "cancelled by <admin>"`, and the event `team.deletion-cancelled`. If `team.content-held` arrives a moment later, `ContentHeldHandler` finds the state `compensated` and ignores it, so no extra code is needed. It should share the body of the loop in `SagaTimeoutWorker` (extract a method `CompensateAsync(db, saga, reason)`), so the two ways to cancel cannot drift apart.
</details>

## Check yourself
1. **Predict:** `team.content-held` and the deadline sweep happen in the same millisecond. What decides the outcome, and can the saga end both `completed` and `compensated`? <details><summary>Answer</summary>The row lock on the saga: the first transaction to lock it decides, the second reads the new state (`FOR UPDATE` waits; `SKIP LOCKED` skips) and does nothing. It cannot end in both states.</details>
2. Why is the team deleted *after* tasks-service holds its content, and not before? <details><summary>Answer</summary>Deleting is the step that cannot be undone (the pivot). It must come after every step that could fail.</details>
3. Why does the retry sit *outside* the circuit breaker in the pipeline? <details><summary>Answer</summary>Each attempt passes the breaker, so an open breaker stops the next attempt at once instead of the retry hammering a dead service.</details>
4. Why must `BreakerSamplingSeconds` be at least twice `AttemptTimeoutSeconds`? <details><summary>Answer</summary>A window shorter than two attempts cannot hold enough samples to compute a failure ratio (the standard handler also rejects such options at startup).</details>
5. A client got `204` for a team deletion and an hour later the team is back. Is that a bug? <details><summary>Answer</summary>It is the designed behaviour of a compensated saga, and a weakness of the contract: `204` promised more than the system could keep. `202` with a status resource would be honest (see the notes in `CONTRACT-NOTES.md`).</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| `Resilience:Teams is not valid: BreakerSamplingSeconds must be at least twice AttemptTimeoutSeconds.` (typical) | The numbers contradict each other, the validation refused to start the service | Raise the sampling window or lower the attempt timeout |
| A deleted team never comes back and the saga stays `holding` | The worker did not run (look for the warning `The saga timeout worker failed`) or the deadline is very long | `docker compose logs teams-service`; check `SAGA_DEADLINE_SECONDS` in `.env` |
| A queue named `.dlq` appears in the broker UI (typical) | `Rabbit__Queue` is not set for teams-service, so the consumer declared a queue without a name | Set `Rabbit__Queue: "teams-service.events"` in `docker-compose.yml` |
| `GET /v1/admin/sagas` answers `404` from the gateway | The gateway image was not rebuilt after `routes.teams.json` changed | `docker compose up -d --build gateway` |
| `403 The 'admin' role is required.` on the saga endpoints | Bob or Carol called an admin endpoint | Use `--as alice` |
| The saga ends `completed` but the projects are still there | tasks-service did not receive `team.deleted` (queue binding missing after an old queue survived) | `python scripts/mq.py queues`; check the bindings of `tasks-service.events` in the management UI |
| Every request to tasks-service fails for a while after teams-service came back | The breaker is open for its 15 seconds | Wait `BreakerBreakSeconds`, or set a shorter break in a test environment |
| `TimeoutRejectedException` in the log of tasks-service | The total or attempt timeout was reached: teams-service is slow or hung | Look at teams-service (database, CPU); do not raise the timeout first |
| A client gets `412 Precondition Failed` right after a deletion was cancelled | Holding and releasing a project changes its version | Reload the project; see "What this saga does not guarantee" |

## Best practice
Make every failure of a cross-service workflow **visible and bounded**: a saga row with a state and a deadline, a compensation for every step before the pivot, idempotent handlers, and a timeout, a retry budget and a breaker on every synchronous call. Test the failure branch as often as the happy path; the failure branch is the part nobody has run. Source: Microservices.io, "Saga" <https://microservices.io/patterns/data/saga.html>; Microsoft Learn, "Build resilient HTTP apps: key development patterns" <https://learn.microsoft.com/dotnet/core/resilience/http-resilience>; Polly documentation, "Resilience strategies" <https://www.pollydocs.org/strategies/index.html>; Amazon Builders' Library, "Timeouts, retries, and backoff with jitter" <https://aws.amazon.com/builders-library/timeouts-retries-and-backoff-with-jitter/>.

## Going further
- Compare with the saga and outbox lessons of C# 301 (single process, SQLite) and with the `design` 301 lesson 14 on resilience: here the same ideas cross a network, and the failure modes are real.
- ADR-08 (the orchestrated saga), ADR-11 (the resilience handler) and ADR-16 (why `204` is kept although the saga can compensate) of the [TDD](../../TDD.md) give the alternatives and the costs.
- A workflow engine (Temporal, Elsa, a durable-task framework) stores the saga state and the timers for you; the trade-off is one more system to run. Read the "when not to use microservices" notes before adding it.

## Summary
- You replaced one transaction by a saga with three states, a pivot, a deadline and a compensation, and made its state visible to admins.
- You wrote handlers that hold, purge and release a team's projects, and made every statement safe to run twice.
- You wrapped the one synchronous call in a validated pipeline (timeouts, jittered retries, bulkhead, circuit breaker) and made the failure explicit: a `503` with `Retry-After`.
- You injected failures (a stopped service, a service that restarts in time, a dead dependency, a hung one) and compared the results with your predictions.

## Next lesson
[07. Observability, contract tests and operating it](../phase-7-observability-and-operations/07-observability-and-operations.md): traces across HTTP and messages, metrics, contract tests between services, the conformance run, a runbook and a measurement plan.

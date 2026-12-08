---
track: capstone
level: 301
phase: 7
phase_name: observability-and-operations
lesson: 07
title: "Observability, contract tests, conformance and operating it"
time: 120 min
prerequisites: [capstone-backend-microservices-06, csharp-301-08, csharp-301-09, design-301-15, design-301-17, docker-301-07]
versions: { dotnet_sdk: "11.0.100", opentelemetry: "1.21.0", otel_collector: "0.166.0", jaeger: "2.23.0", prometheus: "3.16.0", xunit: "2.9.3" }
verified: not yet run
source: capstones/backend-microservices/source/phase-7-observability-and-operations/07-observability-and-operations/
assets: []
---

# 07. Observability, contract tests, conformance and operating it

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
By the end of this chapter you will be able to:
- Switch on traces and metrics for all four processes with one setting, and follow one request across HTTP **and** message hops in Jaeger.
- Read the numbers that tell you whether the system is healthy: the outbox backlog, the publish lag, duplicate deliveries, finished sagas, retries and circuit-breaker events.
- Write **consumer-driven contract tests** that fail in the producer's build when a payload field is renamed, and say what they cannot catch.
- Explain why the platform's 18 conformance checks still pass although the data now lives in three databases.
- Operate the stack: a runbook for the five failures you will meet, and a plan to measure the footprint on your own machine (no invented numbers).

## Recap
1. (Chapter 5) Which two guarantees together give an effectively-once result? <details><summary>Answer</summary>At-least-once delivery (outbox plus relay with confirms) and an idempotent receiver (the inbox).</details>
2. (Chapter 6) What does a saga give up that a transaction has? <details><summary>Answer</summary>Isolation: there is an in-between state (`holding`) that readers can observe, so you design what they see.</details>
3. (Chapter 1) Why does every outgoing HTTP call carry `X-Correlation-Id` and the trace context? <details><summary>Answer</summary>So log lines and spans of different services can be joined to the one client request that caused them.</details>

## Why it matters
A monolith that misbehaves has one log and one stack trace. Four processes, a broker and three databases have none of that for free: a slow request can be slow in the gateway, in a service, in a database call, in the broker or in a consumer that runs seconds later. Without a **trace** you guess; without **metrics** you learn about the backlog from a customer; without **contract tests** a harmless-looking rename in one service breaks another one at 2 a.m. This chapter adds the three and then asks the honest question: what does it cost to run all this?

## What you will build
- An **observability profile** in Compose: an OpenTelemetry Collector, Jaeger (traces) and Prometheus (metrics). The services only know the collector's address.
- Metrics from the pieces you built: outbox, inbox, saga, resilience pipeline (the `Polly` meter).
- A **contract test project**: 13 consumer-owned contract files, tests against the producers' real payload types, and a test of the checker itself.
- Two scripts: `scripts/observe.py` (ask Jaeger and Prometheus) and `scripts/footprint.py` (measure the stack on your machine).
- A runbook and a measurement plan.

**Diagram 7: telemetry flow.** Open [../../diagrams/07-telemetry-flow.drawio](../../diagrams/07-telemetry-flow.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it:
- Left: the four processes (`gateway`, `teams-service`, `tasks-service`, `notifications-service`). Each arrow labelled "OTLP" is an export to `otel-collector` on port 4317, inside the Compose network.
- Middle: the collector (dashed yellow: it exists only with the profile `observability`). It sends traces to `jaeger` (UI on `127.0.0.1:16686`) and offers metrics on port 8889, which `prometheus` (UI on `127.0.0.1:9090`) scrapes.
- Right: `scripts/observe.py` (grey dashed, on your computer) asks Jaeger and Prometheus questions through their HTTP APIs.

What each signal answers:

| Signal | Tool | Question it answers | Example |
|---|---|---|---|
| Trace | Jaeger | Where did this one request spend its time, across services and messages? | The `DELETE` of a team, through the gateway, teams-service, the relay, tasks-service and notifications-service |
| Metric | Prometheus | Is the system draining? Is something getting worse? | `outbox_pending` stays above 0 |
| Log | `docker compose logs` | What did one process decide, and why? | `Giving up on task.assigned ...` |
| Contract test | `dotnet test` | Does what one service sends still match what another one reads? | `the field 'memberUserIds' is missing` |

Conformance: expected `18 passed, 0 failed` (not yet run), with the telemetry switched on.

## Before you start
- **Chapter 6 finished** in the folder `microservices` (or start here from `phase-6-saga-and-resilience/06-saga-and-resilience/code` in the clone `code101/Code101/capstones/backend-microservices/source/` or in `packs/backend-microservices.zip`; copy it to `code101/microservices` first).
- **Tools** (README, [section 2](../../README.md#2-what-to-install)): Docker Desktop running (`docker version`), Python 3.10 or newer (`python --version`; `python3` on macOS and Linux) for the scripts, and the **.NET SDK 11.0.100 or newer 11.0.x** (`dotnet --version`) for the contract tests, which run on your machine and not in a container. Host ports 8000, 8180, 5432, 15672, 16686 and 9090 free.
- **Folder:** every command runs in `microservices`.
- **Time:** 120 minutes; break after Step 5.
- **Files:** every file that changes in this chapter is shown in full. The finished code, the exercise starter and the solution are in `code101/Code101/capstones/backend-microservices/source/phase-7-observability-and-operations/07-observability-and-operations/`.
- Unchanged from chapter 6 (keep): the gateway, all of `src/` except `src/Kit/Observability/Telemetry.cs`, `db/`, `contract/`, `keycloak/`, `requests/`, `Dockerfile`, `.dockerignore` (it already excludes `tests/`, `contracts/` and `observability/` from the image build), `Directory.*`, `global.json`, and the scripts `call.py`, `conformance.py`, `mq.py`, `saga.py`.

New terms (see the [glossary](../../GLOSSARY.md)): **trace and span**, **trace context (`traceparent`)**, **OTLP**, **collector**, **metric (counter, gauge, histogram)**, **cardinality**, **consumer-driven contract**, **tolerant reader**, **runbook**, **eventual consistency window**.

## Steps
### Step 1. Predict
Write down your answers; Step 8 tests the first two and Step 9 the third.
- (a) You delete a team and look at the trace of that one request in Jaeger. Which services appear in it? Does the trace end when the `204` is sent?
- (b) A developer renames `MemberUserIds` to `Members` in teams-service's `TeamDeleted` record. Compiling teams-service works. What fails, where, and when: the build, a unit test, the first production message?
- (c) The 18 conformance checks create a team and, a moment later, a project in it, which is a call to tasks-service about a team that only teams-service created. Why does that not fail, and which mechanism from chapter 3 saves it?

### Step 2. Settings and Compose
Telemetry is **off** unless `.env` says otherwise: an empty `OTEL_EXPORTER_OTLP_ENDPOINT` means "export nothing" (`Telemetry.cs` checks it). That keeps the default stack small. Two lines switch everything on: the Compose profile and the endpoint.

**File: `.env.example`** (changed: the observability block)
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

# Observability (chapter 7). To turn it on, set the next two lines as shown here and run "docker compose -p code101-ms up -d --build --wait":
#   COMPOSE_PROFILES=observability
#   OTEL_EXPORTER_OTLP_ENDPOINT=http://otel-collector:4317
# Left empty, nothing is exported and the collector, Jaeger and Prometheus containers are not started.
COMPOSE_PROFILES=
OTEL_EXPORTER_OTLP_ENDPOINT=
JAEGER_PORT=16686
PROMETHEUS_PORT=9090
```

**File: `docker-compose.yml`** (changed: the `x-otel` anchor, `*otel` in the four process environments, three profile services)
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

# Telemetry settings shared by every process. The endpoint is empty unless .env sets it (see the observability block there):
# an empty endpoint means "export nothing", so the stack runs without the collector.
x-otel: &otel
  OTEL_EXPORTER_OTLP_ENDPOINT: ${OTEL_EXPORTER_OTLP_ENDPOINT:-}
  OTEL_EXPORTER_OTLP_PROTOCOL: "grpc"
  OTEL_METRIC_EXPORT_INTERVAL: "10000"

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
      <<: [*auth, *rabbit, *otel]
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
      <<: [*auth, *rabbit, *otel]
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
      <<: [*auth, *rabbit, *otel]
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
      <<: [*auth, *otel]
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

  # The observability profile: three extra containers, started only with COMPOSE_PROFILES=observability (see .env.example).
  # They publish no host port except the two web UIs, on the loopback address.
  otel-collector:
    profiles: ["observability"]
    image: otel/opentelemetry-collector-contrib:0.166.0
    command: ["--config=/etc/otelcol-contrib/config.yaml"]
    volumes:
      - ./observability/otel-collector.yaml:/etc/otelcol-contrib/config.yaml:ro
    depends_on:
      - jaeger
    networks:
      - tasksteams

  jaeger:
    profiles: ["observability"]
    image: cr.jaegertracing.io/jaegertracing/jaeger:2.23.0
    ports:
      - "127.0.0.1:${JAEGER_PORT:-16686}:16686"
    networks:
      - tasksteams

  prometheus:
    profiles: ["observability"]
    image: prom/prometheus:v3.16.0
    command: ["--config.file=/etc/prometheus/prometheus.yml"]
    volumes:
      - ./observability/prometheus.yml:/etc/prometheus/prometheus.yml:ro
    ports:
      - "127.0.0.1:${PROMETHEUS_PORT:-9090}:9090"
    depends_on:
      - otel-collector
    networks:
      - tasksteams

networks:
  tasksteams:
    name: ${TASKS_NETWORK:-tasksteams-net}

volumes:
  pg_data:
  rabbit_data:
```
Note what is **not** published: the collector's ports (4317 and 8889) stay on the Compose network; only the two UIs are reachable from the host, and only on `127.0.0.1`. A telemetry endpoint without authentication must never face a network.

### Step 3. The collector and Prometheus
The **collector** sits between the services and the backends. A service exports OTLP to one address; the collector decides where traces and metrics go. To change from Jaeger to another trace backend you change this file and not four services.

**File: `observability/otel-collector.yaml`** (new)
```yaml
# OpenTelemetry Collector (the "contrib" distribution, which has the Prometheus exporter).
# Services send OTLP over gRPC to port 4317; the collector forwards traces to Jaeger and exposes metrics for Prometheus to scrape.
# The services know only the collector's address, so changing a backend is a change in this file.
receivers:
  otlp:
    protocols:
      grpc:
        endpoint: 0.0.0.0:4317

processors:
  # Groups telemetry into batches before sending: fewer, larger requests.
  batch: {}
  # The Prometheus exporter no longer turns resource attributes into labels, so copy service.name into a label here.
  transform/service_name:
    metric_statements:
      - context: datapoint
        statements:
          - set(attributes["service_name"], resource.attributes["service.name"])

exporters:
  # Jaeger 2 accepts OTLP itself. Inside the private Compose network the connection is plain text (no TLS).
  otlp/jaeger:
    endpoint: jaeger:4317
    tls:
      insecure: true
  # Prometheus pulls from this port. The label service_name comes from the transform processor above.
  prometheus:
    endpoint: 0.0.0.0:8889

service:
  pipelines:
    traces:
      receivers: [otlp]
      processors: [batch]
      exporters: [otlp/jaeger]
    metrics:
      receivers: [otlp]
      processors: [transform/service_name, batch]
      exporters: [prometheus]
```

**File: `observability/prometheus.yml`** (new)
```yaml
# Prometheus pulls the metrics that the collector exposes (see observability/otel-collector.yaml).
global:
  scrape_interval: 10s

scrape_configs:
  - job_name: otel-collector
    static_configs:
      - targets: ["otel-collector:8889"]
```
Logs are not sent to the collector: they stay as JSON on standard output (chapter 1) and carry the correlation id and the trace id in their scopes. That is a deliberate size decision (ADR-12): no log store in a lab. A real system adds one.

### Step 4. One line in `Kit`: the resilience meter
The traces need no code change: `Kit` has registered the ASP.NET Core, `HttpClient` and Npgsql instrumentation and the sources `Code101.*` (the relay and the consumer start spans, and continue the trace from the message's `traceparent` header) since chapter 1 and 5. The metrics of your own code (`outbox.published`, `outbox.pending`, `outbox.publish.lag`, `inbox.messages`, `saga.finished`) use meters named `Code101.*`, which are registered too. What is missing is the meter of the resilience pipeline: Polly publishes its events under the meter name `Polly`.

**File: `src/Kit/Observability/Telemetry.cs`** (changed: one line, `.AddMeter("Polly")`)
```csharp
using Npgsql;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Code101.Kit;

public static class Telemetry
{
    // Traces and metrics through OpenTelemetry (logs stay as JSON on standard output). Nothing leaves the process until OTEL_EXPORTER_OTLP_ENDPOINT is set
    // (chapter 7 sets it for the observability profile), so this is safe to switch on from the first chapter.
    public static WebApplicationBuilder AddKitTelemetry(this WebApplicationBuilder builder, string serviceName)
    {
        var otel = builder.Services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService(serviceName))
            .WithTracing(tracing => tracing
                .AddSource("Code101.*")
                .AddAspNetCoreInstrumentation(options =>
                    options.Filter = context => !context.Request.Path.StartsWithSegments("/health"))
                .AddHttpClientInstrumentation()
                .AddNpgsql())
            .WithMetrics(metrics => metrics
                .AddMeter("Code101.*")
                .AddMeter("Npgsql")
                .AddMeter("Polly")
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddRuntimeInstrumentation());
        if (!string.IsNullOrWhiteSpace(builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]))
        {
            otel.UseOtlpExporter();
        }
        return builder;
    }
}
```
`UseOtlpExporter()` reads the endpoint, the protocol and the metric interval from the standard `OTEL_*` environment variables that Compose sets (`OTEL_EXPORTER_OTLP_PROTOCOL=grpc`, `OTEL_METRIC_EXPORT_INTERVAL=10000`, which is ten seconds).

With the pipeline of chapter 6 the metric `resilience.polly.strategy.events` counts every retry, timeout and breaker transition (tag `event.name`: `OnRetry`, `OnTimeout`, `OnCircuitOpened`, ...). In Prometheus it is called `resilience_polly_strategy_events_total`.

### Step 5. Contract tests
**The problem.** tasks-service reads `team.deleted` with its own record `TeamDeletedEvent`. teams-service writes it with its own record `TeamDeleted`. Nothing connects the two at compile time, by design (no shared types: ADR-13). If teams-service renames a field, both services still compile, and the first production message breaks the consumer.

**The cure** is a **consumer-driven contract**: the *consumer* writes down exactly which fields and JSON types it reads (a small JSON file in `contracts/<consumer>/`), and the *producer's* build checks its real payload types against every such file. A rename fails in the producer's pull request, not in production.

What the tests do, in four layers:
1. `Contract` loads a contract file and checks a JSON payload against it (types: `string`, `uuid`, `int`, `uuid[]`; a trailing `?` allows `null`). Fields the contract does not mention are allowed: consumers must tolerate additions (**tolerant reader**).
2. `EventContractTests` serializes the producers' real records exactly as `Kit`'s `Emit` does (`JsonSerializerOptions.Web`) and checks them against every contract. It also checks that the consumer's own record has a property for each field its contract lists, and that no contract file is left without a test case.
3. `InternalCallContractTests` does the same for the one synchronous call.
4. `ContractCheckerTests` tests the checker, because a checker that never complains makes every test green.

**File: `contracts/tasks-service/team.created.json`** (new)
```json
{
  "consumer": "tasks-service",
  "provider": "teams-service",
  "message": "team.created",
  "fields": {
    "teamId": "uuid"
  }
}
```
**File: `contracts/tasks-service/member.upserted.json`** (new)
```json
{
  "consumer": "tasks-service",
  "provider": "teams-service",
  "message": "member.upserted",
  "fields": {
    "teamId": "uuid",
    "userId": "uuid",
    "role": "string"
  }
}
```
**File: `contracts/tasks-service/member.removed.json`** (new)
```json
{
  "consumer": "tasks-service",
  "provider": "teams-service",
  "message": "member.removed",
  "fields": {
    "teamId": "uuid",
    "userId": "uuid"
  }
}
```
**File: `contracts/tasks-service/team.deletion-requested.json`** (new)
```json
{
  "consumer": "tasks-service",
  "provider": "teams-service",
  "message": "team.deletion-requested",
  "fields": {
    "sagaId": "uuid",
    "teamId": "uuid"
  }
}
```
**File: `contracts/tasks-service/team.deleted.json`** (new)
```json
{
  "consumer": "tasks-service",
  "provider": "teams-service",
  "message": "team.deleted",
  "fields": {
    "sagaId": "uuid",
    "teamId": "uuid",
    "requestedBy": "uuid"
  }
}
```
**File: `contracts/tasks-service/team.deletion-cancelled.json`** (new)
```json
{
  "consumer": "tasks-service",
  "provider": "teams-service",
  "message": "team.deletion-cancelled",
  "fields": {
    "sagaId": "uuid",
    "teamId": "uuid"
  }
}
```
**File: `contracts/tasks-service/http.membership.json`** (new; the synchronous call)
```json
{
  "consumer": "tasks-service",
  "provider": "teams-service",
  "message": "GET /internal/teams/{teamId}/members/{userId}",
  "fields": {
    "teamId": "uuid",
    "teamName": "string",
    "userId": "uuid",
    "role": "string?"
  }
}
```
**File: `contracts/notifications-service/member.upserted.json`** (new)
```json
{
  "consumer": "notifications-service",
  "provider": "teams-service",
  "message": "member.upserted",
  "fields": {
    "teamId": "uuid",
    "teamName": "string",
    "userId": "uuid",
    "role": "string",
    "addedBy": "uuid"
  }
}
```
**File: `contracts/notifications-service/task.assigned.json`** (new)
```json
{
  "consumer": "notifications-service",
  "provider": "tasks-service",
  "message": "task.assigned",
  "fields": {
    "taskId": "uuid",
    "title": "string",
    "assigneeId": "uuid",
    "assignedBy": "uuid"
  }
}
```
**File: `contracts/notifications-service/task.completed.json`** (new)
```json
{
  "consumer": "notifications-service",
  "provider": "tasks-service",
  "message": "task.completed",
  "fields": {
    "taskId": "uuid",
    "title": "string",
    "completedBy": "uuid",
    "createdBy": "uuid"
  }
}
```
**File: `contracts/notifications-service/team.deleted.json`** (new)
```json
{
  "consumer": "notifications-service",
  "provider": "teams-service",
  "message": "team.deleted",
  "fields": {
    "teamId": "uuid",
    "name": "string",
    "requestedBy": "uuid",
    "memberUserIds": "uuid[]"
  }
}
```
**File: `contracts/notifications-service/team.deletion-cancelled.json`** (new)
```json
{
  "consumer": "notifications-service",
  "provider": "teams-service",
  "message": "team.deletion-cancelled",
  "fields": {
    "teamId": "uuid",
    "name": "string",
    "requestedBy": "uuid",
    "reason": "string"
  }
}
```
**File: `contracts/teams-service/team.content-held.json`** (new; teams-service is the consumer here, tasks-service the producer)
```json
{
  "consumer": "teams-service",
  "provider": "tasks-service",
  "message": "team.content-held",
  "fields": {
    "sagaId": "uuid",
    "teamId": "uuid",
    "projectCount": "int",
    "taskCount": "int"
  }
}
```

**The test project.** It references the three services (so it sees their real types) and copies the contract files next to the test assembly.

**File: `tests/ContractTests/ContractTests.csproj`** (new)
```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <IsPackable>false</IsPackable>
    <IsTestProject>true</IsTestProject>
  </PropertyGroup>

  <ItemGroup>
    <Using Include="Xunit" />
  </ItemGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" />
    <PackageReference Include="xunit" />
    <PackageReference Include="xunit.runner.visualstudio" />
  </ItemGroup>

  <!-- The tests use the services' real payload types: a renamed field in a service breaks this project, not a message in production. -->
  <ItemGroup>
    <ProjectReference Include="..\..\src\TeamsService\TeamsService.csproj" />
    <ProjectReference Include="..\..\src\TasksService\TasksService.csproj" />
    <ProjectReference Include="..\..\src\NotificationsService\NotificationsService.csproj" />
  </ItemGroup>

  <!-- The consumer-owned contract files, copied next to the test assembly. -->
  <ItemGroup>
    <Content Include="..\..\contracts\**\*.json" Link="contracts\%(RecursiveDir)%(Filename)%(Extension)" CopyToOutputDirectory="PreserveNewest" />
  </ItemGroup>

</Project>
```

**File: `tests/ContractTests/Contract.cs`** (new)
```csharp
using System.Text.Json;

namespace Code101.ContractTests;

// A consumer-owned contract: the fields (and their JSON types) that ONE consumer reads from ONE message.
// The file lives under contracts/<consumer>/. The consumer writes it; the provider's build checks it.
// Types: string, uuid, int, uuid[]; a trailing ? also allows null (for example string?).
public sealed record Contract(string Consumer, string Provider, string Message, IReadOnlyDictionary<string, string> Fields)
{
    public static Contract Load(string consumer, string file)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "contracts", consumer, file);
        return JsonSerializer.Deserialize<Contract>(File.ReadAllText(path), JsonSerializerOptions.Web)
               ?? throw new InvalidOperationException($"{path} is empty.");
    }

    // One line per problem; an empty list means the payload satisfies the contract.
    // Fields the contract does not mention are fine: a consumer must tolerate additions.
    public IReadOnlyList<string> Check(string payloadJson)
    {
        using var document = JsonDocument.Parse(payloadJson);
        var problems = new List<string>();
        foreach (var (name, type) in Fields)
        {
            if (!document.RootElement.TryGetProperty(name, out var value))
            {
                problems.Add($"{Message}: the field '{name}' is missing");
            }
            else if (!Matches(value, type))
            {
                problems.Add($"{Message}: the field '{name}' is {value.ValueKind}, the contract says {type}");
            }
        }
        return problems;
    }

    private static bool Matches(JsonElement value, string type)
    {
        if (type.EndsWith('?') && value.ValueKind == JsonValueKind.Null)
        {
            return true;
        }
        return type.TrimEnd('?') switch
        {
            "string" => value.ValueKind == JsonValueKind.String,
            "uuid" => IsUuid(value),
            "int" => value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out _),
            "uuid[]" => value.ValueKind == JsonValueKind.Array && value.EnumerateArray().All(IsUuid),
            _ => throw new InvalidOperationException($"The contract type '{type}' is not known."),
        };
    }

    private static bool IsUuid(JsonElement value) => value.ValueKind == JsonValueKind.String && Guid.TryParse(value.GetString(), out _);
}
```

**File: `tests/ContractTests/EventContractTests.cs`** (new)
```csharp
using System.Reflection;
using System.Text.Json;
using FromTasks = Code101.TasksService.Messaging;
using FromTeams = Code101.TeamsService.Messaging;
using NotificationsRead = Code101.NotificationsService.Messaging;
using TasksRead = Code101.TasksService.Messaging;
using TeamsRead = Code101.TeamsService.Sagas;

namespace Code101.ContractTests;

// For every message a consumer reads: the real payload record of the producer, serialized exactly as Kit's Emit does it,
// must satisfy the contract file the consumer owns; and the consumer's own record must have a property for every field it lists.
public sealed class EventContractTests
{
    private static readonly Guid Id = Guid.Parse("11111111-1111-4111-8111-111111111111");

    // consumer, contract file, a sample of the producer's payload, the consumer's own record
    public static TheoryData<string, string, object, Type> Cases => new()
    {
        { "tasks-service", "team.created.json", new FromTeams.TeamCreated(Id, "Platform", Id), typeof(TasksRead.TeamCreatedEvent) },
        { "tasks-service", "member.upserted.json", new FromTeams.MemberUpserted(Id, "Platform", Id, "lead", Id), typeof(TasksRead.MemberUpsertedEvent) },
        { "tasks-service", "member.removed.json", new FromTeams.MemberRemoved(Id, Id), typeof(TasksRead.MemberRemovedEvent) },
        { "tasks-service", "team.deletion-requested.json", new FromTeams.TeamDeletionRequested(Id, Id, Id), typeof(TasksRead.DeletionRequestedEvent) },
        { "tasks-service", "team.deleted.json", new FromTeams.TeamDeleted(Id, Id, "Platform", Id, [Id]), typeof(TasksRead.TeamDeletedEvent) },
        { "tasks-service", "team.deletion-cancelled.json", new FromTeams.TeamDeletionCancelled(Id, Id, "Platform", Id, "timeout"), typeof(TasksRead.DeletionCancelledEvent) },
        { "notifications-service", "member.upserted.json", new FromTeams.MemberUpserted(Id, "Platform", Id, "lead", Id), typeof(NotificationsRead.MemberUpsertedEvent) },
        { "notifications-service", "task.assigned.json", new FromTasks.TaskAssigned(Id, Id, Id, "Write docs", Id, Id), typeof(NotificationsRead.TaskAssignedEvent) },
        { "notifications-service", "task.completed.json", new FromTasks.TaskCompleted(Id, Id, Id, "Write docs", Id, Id), typeof(NotificationsRead.TaskCompletedEvent) },
        { "notifications-service", "team.deleted.json", new FromTeams.TeamDeleted(Id, Id, "Platform", Id, [Id, Id]), typeof(NotificationsRead.TeamDeletedEvent) },
        { "notifications-service", "team.deletion-cancelled.json", new FromTeams.TeamDeletionCancelled(Id, Id, "Platform", Id, "timeout"), typeof(NotificationsRead.TeamDeletionCancelledEvent) },
        { "teams-service", "team.content-held.json", new FromTasks.TeamContentHeld(Id, Id, 2, 5), typeof(TeamsRead.ContentHeldEvent) },
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public void The_producer_payload_satisfies_the_contract_of_the_consumer(string consumer, string file, object sample, Type consumerRecord)
    {
        var contract = Contract.Load(consumer, file);
        var json = JsonSerializer.Serialize(sample, JsonSerializerOptions.Web);

        Assert.Empty(contract.Check(json));
        Assert.NotNull(JsonSerializer.Deserialize(json, consumerRecord, JsonSerializerOptions.Web));
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void The_contract_lists_only_fields_the_consumer_record_has(string consumer, string file, object sample, Type consumerRecord)
    {
        var contract = Contract.Load(consumer, file);
        var flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase;

        foreach (var field in contract.Fields.Keys)
        {
            Assert.True(consumerRecord.GetProperty(field, flags) is not null,
                $"{consumer} lists '{field}' for {contract.Message}, but {consumerRecord.Name} has no such property.");
        }
    }

    [Fact]
    public void Every_contract_file_is_covered_by_a_case()
    {
        var covered = Cases.Select(c => $"{c[0]}/{c[1]}").ToHashSet();
        var files = Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "contracts"), "*.json", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(Path.Combine(AppContext.BaseDirectory, "contracts"), path).Replace('\\', '/'))
            .Where(path => !path.StartsWith("tasks-service/http."));

        Assert.Empty(files.Except(covered));
    }
}
```

**File: `tests/ContractTests/InternalCallContractTests.cs`** (new)
```csharp
using System.Text.Json;
using TasksAccess = Code101.TasksService.Access;
using TeamsData = Code101.TeamsService.Data;

namespace Code101.ContractTests;

// The one synchronous call: tasks-service reads the answer of teams-service's internal membership endpoint.
// Same idea as the events: tasks-service owns the contract, teams-service's real response type must satisfy it.
public sealed class InternalCallContractTests
{
    private static readonly Guid Id = Guid.Parse("22222222-2222-4222-8222-222222222222");

    [Fact]
    public void The_membership_reply_of_teams_service_satisfies_tasks_service()
    {
        var contract = Contract.Load("tasks-service", "http.membership.json");
        // Minimal APIs write results with JsonSerializerDefaults.Web, the same options used here.
        var lead = JsonSerializer.Serialize(new TeamsData.MembershipReply(Id, "Platform", Id, "lead"), JsonSerializerOptions.Web);
        var stranger = JsonSerializer.Serialize(new TeamsData.MembershipReply(Id, "Platform", Id, null), JsonSerializerOptions.Web);

        Assert.Empty(contract.Check(lead));
        Assert.Empty(contract.Check(stranger));
        Assert.Equal("lead", JsonSerializer.Deserialize<TasksAccess.MembershipReply>(lead, JsonSerializerOptions.Web)!.Role);
        Assert.Null(JsonSerializer.Deserialize<TasksAccess.MembershipReply>(stranger, JsonSerializerOptions.Web)!.Role);
    }
}
```

**File: `tests/ContractTests/ContractCheckerTests.cs`** (new)
```csharp
namespace Code101.ContractTests;

// The checker itself must notice what it is built to notice, otherwise a green test means nothing.
public sealed class ContractCheckerTests
{
    private static readonly Contract Sample = new("a-consumer", "a-provider", "thing.happened",
        new Dictionary<string, string> { ["id"] = "uuid", ["name"] = "string", ["count"] = "int", ["note"] = "string?" });

    private static string Payload(string id = "33333333-3333-4333-8333-333333333333", string name = "\"x\"", string count = "3", string note = "null") =>
        $$"""{"id":"{{id}}","name":{{name}},"count":{{count}},"note":{{note}},"somethingNew":true}""";

    [Fact]
    public void A_payload_that_matches_passes_and_extra_fields_are_tolerated() =>
        Assert.Empty(Sample.Check(Payload()));

    [Fact]
    public void A_missing_field_is_reported()
    {
        var withoutName = Payload().Replace("\"name\":\"x\",", "");

        var problem = Assert.Single(Sample.Check(withoutName));
        Assert.Contains("'name'", problem);
        Assert.Contains("missing", problem);
    }

    [Theory]
    [InlineData("not-a-uuid", "\"x\"", "3")]
    [InlineData("33333333-3333-4333-8333-333333333333", "5", "3")]
    [InlineData("33333333-3333-4333-8333-333333333333", "\"x\"", "\"3\"")]
    [InlineData("33333333-3333-4333-8333-333333333333", "\"x\"", "3.5")]
    public void A_field_of_the_wrong_type_is_reported(string id, string name, string count) =>
        Assert.Single(Sample.Check(Payload(id, name, count)));

    [Fact]
    public void A_contract_with_an_unknown_type_fails_loudly()
    {
        var broken = Sample with { Fields = new Dictionary<string, string> { ["id"] = "guid" } };

        Assert.Throws<InvalidOperationException>(() => broken.Check(Payload()));
    }
}
```

**File: `Microservices.slnx`** (changed: the test project)
```xml
<Solution>
  <Folder Name="/src/">
    <Project Path="src/Kit/Kit.csproj" />
    <Project Path="src/Gateway/Gateway.csproj" />
    <Project Path="src/TeamsService/TeamsService.csproj" />
    <Project Path="src/TasksService/TasksService.csproj" />
    <Project Path="src/NotificationsService/NotificationsService.csproj" />
  </Folder>
  <Folder Name="/tests/">
    <Project Path="tests/ContractTests/ContractTests.csproj" />
  </Folder>
</Solution>
```
The packages of the test project (`Microsoft.NET.Test.Sdk`, `xunit`, `xunit.runner.visualstudio`) have had a pinned version in `Directory.Packages.props` since chapter 1, so the `PackageReference` lines carry no version.

### Step 6. Two scripts
`observe.py` asks Jaeger and Prometheus questions from the command line, so a drill does not need a browser. `footprint.py` is the measuring tool of the measurement plan in Step 9.

**File: `scripts/observe.py`** (new)
```python
#!/usr/bin/env python3
"""Ask Jaeger and Prometheus about the running stack (needs the observability profile). Standard library only.

  python scripts/observe.py trace --service gateway --operation DELETE --expect teams-service,tasks-service,notifications-service
  python scripts/observe.py metric outbox_published_total
  python scripts/observe.py metric "sum by (service_name) (outbox_pending)"

trace   finds the newest traces of --service whose spans include --operation, prints the one that crosses the most services,
        and exits 1 when a service named in --expect is not part of it.
metric  runs an instant query against Prometheus and prints every series; exit 1 when there is none.

JAEGER_URL (default http://127.0.0.1:16686) and PROMETHEUS_URL (default http://127.0.0.1:9090) change the addresses.
"""
import argparse
import datetime
import json
import os
import sys
import urllib.error
import urllib.parse
import urllib.request

JAEGER = os.environ.get("JAEGER_URL", "http://127.0.0.1:16686").rstrip("/")
PROMETHEUS = os.environ.get("PROMETHEUS_URL", "http://127.0.0.1:9090").rstrip("/")
HIDDEN_LABELS = {"__name__", "job", "instance", "exported_job", "exported_instance", "otel_scope_name", "otel_scope_version"}


def get_json(url):
    try:
        with urllib.request.urlopen(url, timeout=15) as response:
            return json.load(response)
    except (urllib.error.URLError, OSError) as err:
        sys.exit(f"Cannot reach {url}: {err}")


def search_traces(service, lookback):
    """Jaeger 2 answers /api/v3/traces with OTLP JSON: one or more objects holding resourceSpans. Returns {traceId: [(service, name, start)]}."""
    now = datetime.datetime.now(datetime.timezone.utc)
    minutes = int(lookback[:-1]) * {"m": 1, "h": 60, "d": 1440}[lookback[-1]]
    query = urllib.parse.urlencode({
        "query.service_name": service,
        "query.start_time_min": (now - datetime.timedelta(minutes=minutes)).strftime("%Y-%m-%dT%H:%M:%SZ"),
        "query.start_time_max": (now + datetime.timedelta(minutes=5)).strftime("%Y-%m-%dT%H:%M:%SZ"),
        "query.num_traces": 50,
    })
    url = f"{JAEGER}/api/v3/traces?{query}"
    try:
        with urllib.request.urlopen(url, timeout=15) as response:
            text = response.read().decode("utf-8")
    except urllib.error.HTTPError as err:
        if err.code == 404:  # no trace matches yet
            return {}
        sys.exit(f"Cannot reach {url}: {err}")
    except (urllib.error.URLError, OSError) as err:
        sys.exit(f"Cannot reach {url}: {err}")

    decoder = json.JSONDecoder()
    traces = {}
    position = 0
    while position < len(text):
        if text[position].isspace():
            position += 1
            continue
        chunk, position = decoder.raw_decode(text, position)
        for resource_spans in chunk.get("result", {}).get("resourceSpans", []):
            attributes = {a["key"]: a["value"].get("stringValue", "") for a in resource_spans["resource"]["attributes"]}
            name = attributes.get("service.name", "unknown")
            for scope_spans in resource_spans["scopeSpans"]:
                for span in scope_spans["spans"]:
                    traces.setdefault(span["traceId"], []).append((name, span["name"], int(span["startTimeUnixNano"])))
    return traces


def trace(args):
    best = None
    for trace_id, spans in search_traces(args.service, args.lookback).items():
        if args.operation and not any(args.operation in operation for _, operation, _ in spans):
            continue
        services = {name for name, _, _ in spans}
        if best is None or len(services) > len(best[2]):
            best = (trace_id, spans, services)
    if best is None:
        print(f"No trace of {args.service} with an operation containing '{args.operation}' was found.")
        return 1

    trace_id, spans, services = best
    print(f"trace {trace_id}: {len(spans)} spans in {len(services)} services")
    for name, operation, _ in sorted(spans, key=lambda s: s[2]):
        print(f"  {name:<22} {operation}")
    print("services: " + ", ".join(sorted(services)))
    missing = [name for name in args.expect.split(",") if name and name not in services]
    if missing:
        print("missing: " + ", ".join(missing))
        return 1
    return 0


def metric(args):
    url = f"{PROMETHEUS}/api/v1/query?{urllib.parse.urlencode({'query': args.query})}"
    result = get_json(url)["data"]["result"]
    for series in result:
        labels = ",".join(f'{k}="{v}"' for k, v in sorted(series["metric"].items()) if k not in HIDDEN_LABELS)
        print(f"{series['metric'].get('__name__', args.query)}{{{labels}}} = {series['value'][1]}")
    if not result:
        print("No series yet. Metrics are exported every 10 seconds and scraped every 10 seconds.")
        return 1
    return 0


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = parser.add_subparsers(dest="command", required=True)
    traces = sub.add_parser("trace")
    traces.add_argument("--service", default="gateway")
    traces.add_argument("--operation", default="")
    traces.add_argument("--expect", default="", help="comma separated service names the trace must contain")
    traces.add_argument("--lookback", default="1h")
    metrics = sub.add_parser("metric")
    metrics.add_argument("query")
    args = parser.parse_args()
    return trace(args) if args.command == "trace" else metric(args)


if __name__ == "__main__":
    sys.exit(main())
```

**File: `scripts/footprint.py`** (new)
```python
#!/usr/bin/env python3
"""Measure what the stack uses on YOUR machine. Standard library only. The course promises no numbers: you write yours down.

  python scripts/footprint.py [--compose-project code101-ms] [--requests 50]

Prints one line per container of the Compose project (CPU, memory, processes, from "docker stats --no-stream"), and with
--requests N the latency of N authenticated GET /v1/teams calls through the gateway (milliseconds).
The gateway allows 100 requests per minute per user, so N is limited to 90.
"""
import argparse
import os
import statistics
import subprocess
import sys
import time
import urllib.request

from call import BASE_URL, token_for


def docker(*args):
    result = subprocess.run(["docker", *args], capture_output=True, text=True)
    if result.returncode != 0:
        sys.exit(result.stderr.strip() or "docker failed")
    return result.stdout


def containers(project):
    return docker("ps", "--filter", f"label=com.docker.compose.project={project}", "--format", "{{.ID}}").split()


def latency(count):
    token = token_for("alice")
    timings = []
    for _ in range(count):
        request = urllib.request.Request(f"{BASE_URL}/v1/teams", headers={"Authorization": f"Bearer {token}"})
        started = time.perf_counter()
        with urllib.request.urlopen(request, timeout=15) as response:
            response.read()
        timings.append((time.perf_counter() - started) * 1000)
    timings.sort()
    return timings


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--compose-project", default=os.environ.get("COMPOSE_PROJECT_NAME", "code101-ms"))
    parser.add_argument("--requests", type=int, default=0)
    args = parser.parse_args()
    if not 0 <= args.requests <= 90:
        sys.exit("--requests must be between 0 and 90")

    ids = containers(args.compose_project)
    if not ids:
        sys.exit(f"No running container belongs to the project {args.compose_project}.")
    print(f"{'container':<42} {'cpu':>8} {'memory (used / limit)':>26} {'pids':>6}")
    rows = docker("stats", "--no-stream", "--format", "{{.Name}}\t{{.CPUPerc}}\t{{.MemUsage}}\t{{.PIDs}}", *ids)
    for row in sorted(rows.strip().splitlines()):
        name, cpu, memory, pids = row.split("\t")
        print(f"{name:<42} {cpu:>8} {memory:>26} {pids:>6}")

    if args.requests:
        timings = latency(args.requests)
        print(f"\n{args.requests} x GET /v1/teams through the gateway (ms): "
              f"min {timings[0]:.1f}, median {statistics.median(timings):.1f}, "
              f"p95 {timings[max(0, int(len(timings) * 0.95) - 1)]:.1f}, max {timings[-1]:.1f}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
```

### Step 7. Start it with observability and look
Folder `microservices`. Start from an empty stack so the data matches this lesson (`down -v` deletes the data of the earlier chapters), then turn the profile on in `.env` (change `COMPOSE_PROFILES=` to `COMPOSE_PROFILES=observability` and `OTEL_EXPORTER_OTLP_ENDPOINT=` to `OTEL_EXPORTER_OTLP_ENDPOINT=http://otel-collector:4317`; in an editor, or with the command for your system below) and start (the images are rebuilt because `Telemetry.cs` changed):
```powershell
docker compose -p code101-ms down -v --remove-orphans
Copy-Item .env.example .env -Force
(Get-Content .env) -replace '^COMPOSE_PROFILES=$', 'COMPOSE_PROFILES=observability' -replace '^OTEL_EXPORTER_OTLP_ENDPOINT=$', 'OTEL_EXPORTER_OTLP_ENDPOINT=http://otel-collector:4317' | Set-Content .env
docker compose -p code101-ms up -d --build --wait
docker compose -p code101-ms ps --format "table {{.Name}}\t{{.Status}}"
```
On macOS and Linux the second and third lines are `cp .env.example .env` and `sed -i.bak -e 's|^COMPOSE_PROFILES=$|COMPOSE_PROFILES=observability|' -e 's|^OTEL_EXPORTER_OTLP_ENDPOINT=$|OTEL_EXPORTER_OTLP_ENDPOINT=http://otel-collector:4317|' .env`; the other lines are the same. Check: after `up`, the `ps` command lists ten services, including `otel-collector`, `jaeger` and `prometheus`.
Expected (not yet run): the four processes, the three platform containers (`db`, `keycloak`, `rabbitmq`) and the three new ones (`otel-collector`, `jaeger`, `prometheus`) are running; no container other than `gateway`, `keycloak`, `db`, `rabbitmq`, `jaeger` and `prometheus` shows a host port, and all of those are `127.0.0.1`.

Now make traffic: the saga from chapter 6 touches every service and both message directions.
```powershell
python scripts/conformance.py
python scripts/saga.py demo
```
Expected: `18 passed, 0 failed`, then the saga output of chapter 6 ending with `saga ended: completed`.

**(a) The trace.** Ask Jaeger:
```powershell
python scripts/observe.py trace --service gateway --operation DELETE --expect teams-service,tasks-service,notifications-service
```
Expected (not yet run; span names and counts are indicative, the last line is what matters):
```
trace 7b0f3a9e6c5d4b2f8e1a0c9d7b6a5f43: 21 spans in 4 services
  gateway                DELETE /v1/teams/{**rest}
  teams-service          DELETE /v1/teams/{teamId}
  teams-service          team.deletion-requested publish
  tasks-service          team.deletion-requested process
  tasks-service          team.content-held publish
  teams-service          team.content-held process
  teams-service          team.deleted publish
  tasks-service          team.deleted process
  notifications-service  team.deleted process
  ...
services: gateway, notifications-service, tasks-service, teams-service
```
**That is the answer to prediction (a):** one trace, four services, and it does **not** end when the `204` is sent. The messages carry the W3C `traceparent` as a header; the relay and the consumer host start their spans from it, so everything the request caused later, in other processes, stays in the same trace. Open `http://127.0.0.1:16686`, choose the service `gateway`, find the `DELETE` and open it: the timeline shows the two seconds of the saga as gaps between the spans. The gaps are the relay's poll interval (500 ms) and the queue. In the span of the `DELETE` the tag `correlation.id` has the value you can grep in the logs of every service (`docker compose -p code101-ms logs --no-log-prefix | Select-String <id>`; macOS and Linux: `docker compose -p code101-ms logs --no-log-prefix | grep <id>`).

**(b) The metrics.** Prometheus has them after ten seconds (export) plus ten seconds (scrape):
```powershell
python scripts/observe.py metric outbox_published_total
python scripts/observe.py metric "sum by (service_name) (outbox_pending)"
python scripts/observe.py metric saga_finished_total
python scripts/observe.py metric inbox_messages_total
```
Expected (not yet run; numbers differ):
```
outbox_published_total{service_name="teams-service",type="team.created"} = 4
outbox_published_total{service_name="teams-service",type="team.deleted"} = 2
outbox_published_total{service_name="tasks-service",type="team.content-held"} = 2
...
{service_name="teams-service"} = 0
{service_name="tasks-service"} = 0
saga_finished_total{service_name="teams-service",result="completed"} = 2
inbox_messages_total{service_name="tasks-service",result="processed"} = 11
```
(The names follow the OpenTelemetry-to-Prometheus rules: dots become underscores, a counter gets `_total`, a unit of seconds becomes `_seconds`, so `outbox.publish.lag` is a histogram named `outbox_publish_lag_seconds`.) Read the metrics as questions. **Is the outbox draining?** `outbox_pending` must come back to 0. **Is anything duplicated or failing?** `inbox_messages_total` with `result="duplicate"` or `result="failed"`. **Is a dependency suffering?** `resilience_polly_strategy_events_total` by `event_name`. Open `http://127.0.0.1:9090/targets` to check that the collector target is `UP`.

**(c) A failure you can now see.** Stop the broker and change data:
```powershell
docker compose -p code101-ms stop rabbitmq
python scripts/call.py --as carol POST /v1/tasks/7a500000-0000-4000-8000-000000000006/complete --if-match 1
python scripts/observe.py metric "sum by (service_name) (outbox_pending)"
docker compose -p code101-ms start rabbitmq
```
Expected: the `POST` answers `200`; within about twenty seconds `tasks-service` shows `outbox_pending` = 1; after the broker is back the value returns to 0. This is the number an alert should watch: **`outbox_pending` above zero for more than a minute**.

**(d) The contract tests.** They run on your machine, with the SDK, not in a container:
```powershell
dotnet test tests/ContractTests/ContractTests.csproj --nologo
```
Expected (not yet run): the build of the three services and the test project, then a summary starting `Passed!` with no failure (the exact count is 33 test cases: 12 + 12 event cases, 1 coverage test, 1 internal call, 7 checker cases). Now **break it** the way prediction (b) described. In `src/TeamsService/Messaging/Events.cs` change `IReadOnlyList<Guid> MemberUserIds` to `IReadOnlyList<Guid> Members` and run the tests again:
```powershell
dotnet test tests/ContractTests/ContractTests.csproj --nologo
```
Expected: teams-service still compiles, but the run ends with `Failed!`, and the failure text contains `team.deleted: the field 'memberUserIds' is missing` for the contract of notifications-service. **That is the answer to prediction (b):** the failure appears in the producer's test run, before any message is sent. Undo the change. What these tests do **not** catch: a change in *meaning* with the same shape (an amount in cents instead of euros), a message type nobody tested, and any ordering or timing problem. Contract tests catch the cheap mistakes cheaply; the expensive ones need the drills of chapters 5 and 6.

### Step 8. Why the 18 checks still pass
The conformance script was written for one process with one database. It runs unchanged. This table says which part of the design carries each group of checks (expected, not yet run):

| Check group | Where it is served | Why the split does not show |
|---|---|---|
| Keycloak discovery, tokens, Postgres reachable (4) | Keycloak and the db container | Not part of the services |
| `health`, `me` | gateway, teams-service | The gateway answers `/health` after asking every service; it also sets the `RateLimit-*` headers the check reads |
| `create team` | teams-service | One database, one transaction: `Location`, `ETag` and version 1 |
| `create project` | tasks-service | The team was created moments ago in another database. tasks-service's copy may not know it yet (the event is on its way); the **read-through** asks teams-service once and stores the answer (chapter 3). **This answers prediction (c)** |
| `create task` with `Idempotency-Key`, `get task` with `ETag`, `update` with `If-Match`, stale `If-Match`, cursor pagination | tasks-service | All data of the aggregate lives in one database: the version is the ETag, the idempotency table is local. Assigning to alice needs her membership: the copy or the same read-through |
| `no token`, `member forbidden`, `problem shape` | gateway and services | The gateway rejects a missing token with a `401` and a `WWW-Authenticate` header; the service decides the `403` and `404` |
| `audit log` | tasks-service | The check sends `entityType=task`, and the gateway routes by that parameter to the service that wrote the rows: read-your-writes holds. **Without** `entityType` the answer would come from teams-service only: a documented deviation (ADR-15) |
| `cleanup` | teams-service (and the saga) | `DELETE` hides the team in the same transaction, so the following `GET` is a `404` even though tasks-service purges the projects a second later |

The honest summary: the 18 checks pass **because** of three design choices and not by luck. Reads are served by the service that owns the data; the one cross-service read in the check sequence has a synchronous read-through; and the saga hides before it deletes. A client that did something the 18 checks do not do (list every audit entry of every kind in one call, or read a project in a team that was created a few milliseconds ago *by someone else*) could see the eventual consistency: that is what `CONTRACT-NOTES.md` lists.

### Step 9. Operate it: the runbook and the measurement plan
**Runbook.** Five failures, in the order you will probably meet them. Each row: what you see, where to look first, what to do.

| What you see | Look at | Cause and action |
|---|---|---|
| `outbox_pending` above 0 for more than a minute | `docker compose -p code101-ms ps rabbitmq`; relay warnings in the service log (`Publishing ... failed`) | The broker is down or unreachable. Restore it; the rows drain by themselves, nothing is lost. If one row never leaves: look for the log line with its type (a payload the broker refuses) |
| A dead-letter queue is not empty | `python scripts/mq.py queues`, then `python scripts/mq.py peek <queue>.dlq` | A handler failed three times. Read the message and the `Giving up on` line, fix the cause, then `python scripts/mq.py replay <queue>.dlq`. The inbox makes a replay of an already handled message harmless |
| A saga stays `holding` past its deadline | `python scripts/saga.py list --state holding`; log of teams-service | The timeout worker must compensate within `SweepSeconds` of the deadline. If it does not, the worker is failing (look for `The saga timeout worker failed`); restart teams-service, the next sweep compensates |
| Requests to tasks-service fail with `503` and `Retry-After` | log line `The call to teams-service failed: <type>`; metric `resilience_polly_strategy_events_total` | `BrokenCircuitException`: the breaker is open, teams-service is unhealthy; fix it and wait the break duration (15 s). `TimeoutRejectedException`: teams-service is slow: look at its database before raising any timeout |
| `401` for every request after Keycloak was recreated | Gateway and service logs (`The signature key was not found`) | The realm's signing keys changed; the services cache the key set. Restart the gateway and the services, or wait for the next refresh of the metadata |

Routine duties: **backup** each database on its own (`docker compose -p code101-ms exec db pg_dump -U tasks_admin teams` and the same for `tasks` and `notifications`); **upgrade order** for a changed message: add an optional field in the producer first (consumers ignore it), then let the consumer read it, and remove a field only after no contract file lists it; **credentials**: each service has its own database role (`teams_app`, `tasks_app`, `notifications_app`), so rotating one password touches one service.

**Measurement plan.** The course quotes no memory or CPU figure of its own, because any number from someone else's machine is a guess on yours. The two documented figures are the Keycloak sizing guide (about 1250 MB of RAM per pod as a production starting point, 70 percent of a container's memory limit given to the heap) and the RabbitMQ memory alarm (it triggers at about 60 percent of the detected RAM; it is a throttle point, not a footprint). Everything else you measure:

1. Start only the base stack (no profile): first `docker compose -p code101-ms down -v --remove-orphans` (while `.env` still has the profile on, so the three observability containers are removed too), then reset `.env` so the two observability lines are empty again (Windows `Copy-Item .env.example .env -Force`; macOS and Linux `cp .env.example .env`), then `docker compose -p code101-ms up -d --build --wait`. Wait two minutes. Run `python scripts/footprint.py --requests 20`. It prints one line per container and then one line like `20 x GET /v1/teams through the gateway (ms): min <a>, median <b>, p95 <c>, max <d>` (the values are yours). Copy the table.
2. Turn the profile on (Step 7), wait two minutes, run it again. The difference is the cost of observability.
3. Stop this stack (`docker compose -p code101-ms down -v --remove-orphans`; the two stacks use the same ports 8000, 8180 and 5432), then start the monolith of the sibling capstone ([backend-monolith](../../../backend-monolith/README.md)) by its README, with the same data, wait two minutes, and run `docker stats --no-stream`. Compare the **sum** of the containers of each variant, and the latency of the same `GET /v1/teams`.
4. Write the numbers into a table like the one below and add one sentence per row: what surprised you. Repeat after a minute of load (a loop of `call.py` at about one call per second).

| Variant | Containers | Total memory | Idle CPU | Median latency of `GET /v1/teams` | Surprise |
|---|---|---|---|---|---|
| Microservices, base | | | | | |
| Microservices + observability | | | | | |
| Modular monolith | | | | | |

What you will find (a prediction to test, not a figure): the microservice variant has more processes, more connections to the database and one more hop per request, so for this small system it will cost more memory and more latency than the monolith. That is the price of independent deployment and failure isolation; whether it is worth it depends on the people and the load, not on the laptop.

**Clean up** (the capstone ends here; folder `microservices`). Remove containers, network and volumes: `docker compose -p code101-ms down -v --remove-orphans`. Remove the images: `docker image rm code101/ms-gateway:1.0 code101/ms-teams-service:1.0 code101/ms-tasks-service:1.0 code101/ms-notifications-service:1.0`. Delete the file `.env` (Windows `Remove-Item .env`; macOS and Linux `rm .env`). Check: `docker ps -a` lists no container whose name starts with `code101-ms`.

## How it works
1. **Trace propagation across a broker.** HTTP carries the `traceparent` header and the instrumentation of `HttpClient` and ASP.NET Core read and write it for you. A message needs help: the outbox row stores the `traceparent` of the request that wrote it, the publisher puts it into a message header, and the consumer host reads it back and starts its `process` span as a child. The span of the relay (`publish`) and the span of the consumer are siblings under the request, which is why the trace shows both. Without that discipline every consumer starts a new, unrelated trace and the saga is invisible.
2. **Why a collector.** Services should not know the backend. The collector also is the place for the work that must not live in the application: batching, retries on export, dropping or adding attributes. Cost: one more container that must be up, or telemetry is lost (the SDK buffers briefly and drops).
3. **Metrics need care.** A label with many values (a user id, a team id) creates a time series per value: the **cardinality** problem. Here the labels are small sets: `type`, `result`, `service_name`. Never put an id in a label; put it in a trace.
4. **The three signals together.** A metric tells you *that* something is wrong (outbox backlog), a trace tells you *where* (which hop is slow), a log tells you *why* (the exception text). The correlation id and the trace id are what let you move between them.
5. **Contract tests versus integration tests.** An integration test starts services and sends messages: slow, flaky, late. A contract test reads two small things and compares them: fast, in the producer's build. They answer different questions (is the shape compatible; does the whole thing work), and you need both.
6. **What the owner of a contract promises.** Additive changes only: a new optional field is fine, a rename or a removal is a new message type (`team.deleted.v2`) published next to the old one until no contract file lists the old one. The consumer promises to read only what its contract lists.
7. **When not to use microservices, once more, with what you now know.** You have to run four processes, a broker, three databases, a gateway, a collector and two backends, and you needed this chapter just to *see* what is going on. Choose this design when teams must deploy independently, parts must scale or fail separately, or different parts have different security or data rules. Do **not** choose it for a team that can sit around one table, for a system whose load fits one machine, or because it is fashionable. A modular monolith with the same module boundaries ([backend-monolith](../../../backend-monolith/README.md)) gives you most of the structure for a fraction of the operation, and it is the right place to start; you can cut along its seams later, which is exactly the path of the C# 301 lesson "From modular monolith to microservices".

## Try it
Starter: `exercise/starter/tests/ContractTests/EvolutionTests.cs`; solution: `exercise/solution/tests/ContractTests/EvolutionTests.cs`. The starter is a new file: copy it into your project (folder `microservices`). Windows (PowerShell): `Copy-Item ..\Code101\capstones\backend-microservices\source\phase-7-observability-and-operations\07-observability-and-operations\exercise\starter\tests\ContractTests\EvolutionTests.cs tests\ContractTests\EvolutionTests.cs`. macOS and Linux: the same with `cp` and forward slashes.
1. **Guided.** In Jaeger, find the trace of the `DELETE` of Step 7 and answer in writing: which span is the longest, which gap between two spans is the longest, and which setting in the code or the configuration controls that gap? (Hint: the relay polls every `Outbox__PollMilliseconds`.) Change that setting to `100`: in `docker-compose.yml`, under `environment:` of `teams-service`, add the line `Outbox__PollMilliseconds: "100"` (same indentation as `Rabbit__ClientName`), run `docker compose -p code101-ms up -d --wait teams-service`, repeat the saga, and report what changed in the total time and what it cost (more queries on the database every second). Remove the line when you are done.
2. **Change.** Complete the two tests in `EvolutionTests.cs`: a producer **adds** an optional field (the consumer must not break), and a producer **renames** a field (the contract must report exactly one problem naming the field). Run `dotnet test`.
3. **Stretch (design).** (a) Write three alert rules in words with a threshold and a duration for the metrics you saw (outbox backlog, saga compensations, breaker opened), and say who is woken up for each. (b) ADR-15 left the unfiltered `GET /v1/audit-log` answered by teams-service only. Design the **audit service** that would fix it: which events it consumes, what it stores, and which of the 18 checks would become eventually consistent (hint: `audit log`), and what you would do about it.

<details><summary>Solution for rung 2</summary>

**File: `exercise/solution/tests/ContractTests/EvolutionTests.cs`**
```csharp
using System.Text.Json;
using System.Text.Json.Nodes;
using FromTeams = Code101.TeamsService.Messaging;
using NotificationsRead = Code101.NotificationsService.Messaging;

namespace Code101.ContractTests;

// How a message may evolve. The producer's real payload is turned into JSON, changed the way a later release might change it,
// and then read by the consumer's contract and the consumer's own record.
public sealed class EvolutionTests
{
    private static readonly Guid Id = Guid.Parse("44444444-4444-4444-8444-444444444444");

    private static JsonObject TeamDeletedPayload() =>
        JsonSerializer.SerializeToNode(new FromTeams.TeamDeleted(Id, Id, "Platform", Id, [Id]), JsonSerializerOptions.Web)!.AsObject();

    [Fact]
    public void A_new_optional_field_does_not_break_the_consumer()
    {
        var payload = TeamDeletedPayload();
        payload["region"] = "eu";
        var json = payload.ToJsonString();

        Assert.Empty(Contract.Load("notifications-service", "team.deleted.json").Check(json));
        var read = JsonSerializer.Deserialize<NotificationsRead.TeamDeletedEvent>(json, JsonSerializerOptions.Web);
        Assert.Equal("Platform", read!.Name);
    }

    [Fact]
    public void A_renamed_field_is_caught_before_release()
    {
        var payload = TeamDeletedPayload();
        var name = payload["name"];
        payload.Remove("name");
        payload["teamName"] = name;

        var problem = Assert.Single(Contract.Load("notifications-service", "team.deleted.json").Check(payload.ToJsonString()));
        Assert.Contains("'name'", problem);
    }
}
```
A `JsonNode` can only have one parent, so the rename removes the node from the object before it is added under the new key. Expected: `dotnet test` ends with `Passed!` (two more cases than before).

Rung 3 (no code). (a) *Outbox backlog*: `outbox_pending` above 0 for 1 minute pages the owner of the service, because events are not leaving. *Compensations*: `increase(saga_finished_total{result="compensated"}[15m]) > 0` creates a ticket (a downstream service failed for longer than the deadline, nobody is hurt yet). *Breaker*: `OnCircuitOpened` events above 0 for 2 minutes pages, because a user-visible dependency is down. (b) The audit service consumes every change event (all services would have to publish `*.changed` events with actor, entity type, entity id and details), stores them in its own database and serves `GET /v1/audit-log` for every filter. The check `audit log` reads a task's create and update entries a moment after the write; with a separate service those entries arrive after the event lag, so the check would need a retry or the gateway keeps routing `entityType`-filtered reads to the owning service (read-your-writes) while the unfiltered view comes from the audit service. That hybrid is what you would build.
</details>

## Check yourself
1. **Predict:** the collector container is stopped while the stack runs. What happens to the services and to their telemetry? <details><summary>Answer</summary>The services keep working (export errors do not affect requests); telemetry sent while the collector is away is lost after the SDK's small buffer fills, so there is a gap in the traces and metrics.</details>
2. Why does the contract live with the consumer and not with the producer? <details><summary>Answer</summary>Only the consumer knows what it really reads. If the producer wrote the contract it would promise everything and could change nothing; a consumer-written contract lets the producer see exactly what it may still change.</details>
3. Why is `outbox_pending` a better alert than "the broker is down"? <details><summary>Answer</summary>It measures the effect that matters (events are not leaving), and it also catches a relay that is stuck while the broker is fine.</details>
4. Why does `Every_contract_file_is_covered_by_a_case` exist? <details><summary>Answer</summary>A contract file without a test case checks nothing; the test makes a forgotten file visible.</details>
5. Which of the 18 conformance checks would first show a problem if the read-through of chapter 3 were removed? <details><summary>Answer</summary>`create project` (the team is not yet in tasks-service's copy), and later the assignee check of `update`.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| `Cannot reach http://127.0.0.1:16686/api/v3/traces?...` (typical) | The profile is not on: the Jaeger container does not exist | Set `COMPOSE_PROFILES=observability` in `.env` and run `up -d` again |
| Jaeger shows no services, or only `gateway` | `OTEL_EXPORTER_OTLP_ENDPOINT` is empty in `.env`, or the containers were not recreated after the change | Set it, run `docker compose -p code101-ms up -d`, and make a request |
| Prometheus target `otel-collector:8889` is `DOWN` | The collector failed to start (a mistake in `otel-collector.yaml`) | `docker compose -p code101-ms logs otel-collector` |
| `observe.py metric ...` prints `No series yet` | Metrics are exported every 10 s and scraped every 10 s; or the name is wrong (dots are underscores, counters end in `_total`) | Wait half a minute; look at `http://127.0.0.1:9090/graph` for the real names |
| `System.IO.FileNotFoundException: Could not find file '.../contracts/tasks-service/team.created.json'` (typical) | The test project did not copy the contract files (the `Content` item is missing or the glob is wrong) | Check the `Content Include` line in `ContractTests.csproj`, rebuild |
| The contract test fails after a **legitimate** change | The contract is a promise: a rename or a removal must be a new message type | Add the new field next to the old one, update the consumer, and only then remove the old field and its line in the contract |
| `The type or namespace name 'TeamDeletedEvent' could not be found` in the tests | The consumer's record was renamed or made `internal` | Records read by tests must be `public`; keep the names in the `TheoryData` in step |
| `docker compose` complains `service "jaeger" refers to undefined ...` or ignores the profile | `COMPOSE_PROFILES` is set in `.env` but the command runs in another folder | Run Compose in the folder with the `.env`, or pass `--profile observability` |
| Port 9090 or 16686 is already in use | Another Prometheus or Jaeger runs on the host | Set `PROMETHEUS_PORT` or `JAEGER_PORT` in `.env` and give the script `PROMETHEUS_URL` or `JAEGER_URL` |

## Best practice
Instrument for the questions you will have at 3 a.m.: *is it draining, where is it slow, why did it fail.* Propagate trace context through **every** hop, including messages; keep metric labels small; make the failure of your telemetry harmless to the request. Protect every boundary between services with a **contract test owned by the consumer**, and keep a runbook next to the code. Source: OpenTelemetry documentation, "Context propagation" <https://opentelemetry.io/docs/concepts/context-propagation/> and the .NET getting-started guide <https://opentelemetry.io/docs/languages/dotnet/>; the OpenTelemetry Collector configuration reference <https://opentelemetry.io/docs/collector/configuration/>; Jaeger documentation <https://www.jaegertracing.io/docs/>; Prometheus documentation, "Instrumentation" and "Querying" <https://prometheus.io/docs/introduction/overview/>; Microservices.io, "Consumer-driven contract test" <https://microservices.io/patterns/testing/service-integration-contract-test.html>.

## Going further
- The C# 301 lesson "Observability with OpenTelemetry" and the design 301 lesson on SLOs build the same ideas for a single service and give the vocabulary for alerts on error budgets. The Docker 301 lesson "Observability for containers" covers the container side (limits, restarts).
- Add Grafana on top of Prometheus and Jaeger when someone must *share* a dashboard; it was left out here on purpose (ADR-12).
- Replace the home-made contract files by a standard (Pact, or JSON Schema files plus a registry) when you have more than a handful of contracts; the *idea* (the consumer states what it reads, the producer's build checks it) stays.

## Summary
- You turned on traces and metrics with two lines in `.env` and one Compose profile, and followed one request across the gateway, HTTP, the outbox, the broker and three consumers in a single trace.
- You read the numbers that matter (`outbox_pending`, `inbox_messages_total`, `saga_finished_total`, the `Polly` events) and know what each answers.
- You wrote consumer-owned contract tests that fail in the producer's build on a rename, and know what they cannot catch.
- You explained why the 18 conformance checks pass, you have a runbook for five failures, and a plan to measure the real cost of the design on your own machine.

## Next lesson
This was the last chapter. Next: read the [README](../../README.md) of this capstone for the decision guide *monolith or microservices*, then try the practice capstone [P07 event-driven order processing](../../../_practice/P07-event-driven-order-processing/TDD.md), a complete design document (12 weeks) in which you build the same mechanisms for a different domain, with its own events, tables and numbers.

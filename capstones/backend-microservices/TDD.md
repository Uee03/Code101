# TDD: Backend microservices (Tasks and Teams, C# / ASP.NET Core)

| Field | Value |
|-------|-------|
| Id | backend-microservices |
| Level | 301 (capstone) |
| Status | Built capstone: the code of every chapter is in `source/`, the finished project is the code folder of chapter 7. Per-chapter verification state: [README](README.md) |
| Depends on | platform (contract, Keycloak realm, conformance script); recommended: [backend-dotnet](../backend-dotnet/README.md) and [backend-monolith](../backend-monolith/README.md) (the "before") |
| Stack | .NET 11.0.0 / SDK 11.0.100 (`net11.0`), ASP.NET Core 11 Minimal APIs, YARP 2.3.0, EF Core 11.0.0 + Npgsql 11.0.0, RabbitMQ 4.4.1 with RabbitMQ.Client 7.3.0, Microsoft.Extensions.Http.Resilience 11.0.0, OpenTelemetry .NET 1.21.0, OpenTelemetry Collector contrib 0.166.0, Jaeger 2.23.0, Prometheus 3.16.0, PostgreSQL 17, Keycloak 26.8.2, xUnit 2.9.3. Pins and sources: [VERSIONS.md](VERSIONS.md) |
| Estimated learner time | 7 chapters, about 14 hours (90 + 120 + 150 + 90 + 150 + 120 + 120 minutes) |
| Last updated | 2026-12-08 |

## 1. Purpose and learning goals
This capstone implements the whole [platform contract](../platform/TDD.md) (27 operations, one Keycloak realm, `python scripts/conformance.py` must print `18 passed, 0 failed`) as **a gateway and three independently deployable services**, each with its own database, talking through a message broker. It is the "after" of the [modular monolith](../backend-monolith/README.md): same language, same domain, same contract. What changes is that boundaries are now enforced by processes and networks, and that you pay for it in consistency, operations and failure modes. The capstone teaches the price as carefully as the pattern.

Skills gained:
1. Decompose by data ownership and decide which service owns which table, and what is refused to be shared.
2. Put a single public entry point (YARP) in front, validate tokens at the edge **and** again in each service.
3. Keep ETag/`If-Match`, cursor pagination, problem details and idempotency keys working when the data is split.
4. Replace cross-service joins with replicated read data (events) and a guarded synchronous read-through.
5. Publish events reliably: transactional outbox, publisher confirms, idempotent inbox, dead-letter queue.
6. Run a saga (team deletion across two services) with compensation, a deadline and a state you can read.
7. Make synchronous calls survivable: timeouts, retries with jitter, circuit breaker, bulkhead.
8. Observe the system: correlation id, W3C trace context over HTTP and messages, OpenTelemetry to a collector, Jaeger and Prometheus.
9. Test the seams with consumer-driven message contracts, and prove the whole with the 18 conformance checks.
10. Say honestly when **not** to use microservices (section 4.5).

## 2. Scope
**In scope:** `gateway`, `teams-service`, `tasks-service`, `notifications-service`, a shared `Kit` class library (cross-cutting code only), one PostgreSQL server with three databases, RabbitMQ, Keycloak (the platform realm, unchanged), the optional `observability` Compose profile, contract tests, helper scripts, seven chapters, this TDD.
**Out of scope:** changing the platform contract, schema semantics or realm; Kubernetes, service mesh, multi-region; TLS termination and mTLS (described, not built: section 7); a web or mobile client (any of the platform clients works unchanged); an audit service and a gateway-side fan-out (section 4.4 ADR-15 explains why and lists the exercise); EF Core migrations (each service owns a plain SQL schema file, like the platform); Grafana dashboards (Prometheus UI only).
**Assumptions:** Docker with Linux containers; host ports 8000, 8180, 5432 (loopback), 15672, 16686 and 9090 free; one platform-family stack at a time (the other backends of the platform use the same host ports 8000, 8180 and 5432).
**Constraints:** every password is fake and local; services publish **no** host port; the three service databases are reached only with their own least-privilege login role.

## 3. Requirements
Tags: `[build]` checked by building or running the stack; `[manual]` a drill or measurement the learner performs; `[review]` checked by reading. Priorities are MoSCoW.

| Id | Requirement | Priority | Tag | Acceptance check | Chapter |
|----|-------------|----------|-----|------------------|---------|
| X-01 | The gateway is the only public entry point, on `127.0.0.1:8000`; no service publishes a host port | Must | [build] | `docker compose ps` shows published ports only for gateway, db, keycloak, rabbitmq (management) and the observability UIs | 1 |
| X-02 | The gateway routes all 27 operations of the contract to the owning service; an unknown route is a 404 `application/problem+json` | Must | [build] | route table in chapter 1, 3 and 5; `curl /v1/nothing` | 1, 3 |
| X-03 | The stack passes the unchanged conformance script through the gateway | Must | [build] | `python scripts/conformance.py` prints `18 passed, 0 failed` | 7 |
| X-04 | The gateway validates Keycloak tokens (RS256, issuer, audience `tasks-api`, expiry) and answers 401 problem details with `WWW-Authenticate: Bearer` | Must | [build] | conformance `401 without token` | 4 |
| X-05 | Every service validates the token again and authorizes by scope, realm role and team membership (404 for non-members, 403 for known resources) | Must | [build] | conformance `403 for member on admin route`; section 7 table | 4 |
| X-06 | Each service has its own database and its own login role; no shared tables, no cross-database queries, no cross-service foreign keys | Must | [build] | `db/init/00-init.sh`; a role cannot connect to another database | 2, 3 |
| X-07 | `teams-service` owns users, teams and memberships and keeps ETag, `If-Match`, `create_team`, last-lead rule and audit | Must | [build] | conformance `create team`, `cleanup` | 2 |
| X-08 | `tasks-service` owns projects, tasks and comments and keeps ETag/`If-Match` (412, 428, 304), cursor pagination, filters, merge patch, idempotency and problem details | Must | [build] | conformance checks 8 to 13 | 3 |
| X-09 | `tasks-service` keeps a replica of team and membership facts, fed by events, with a guarded synchronous read-through on a miss | Must | [build] | create project right after create team works (conformance 8) | 3, 5 |
| X-10 | Events travel over RabbitMQ: durable topic exchange, one durable queue per consuming service, dead-letter queue per consumer | Must | [build] | management UI shows the exchange, and after chapter 5 two queues with two DLQs (chapter 6 adds `teams-service.events` and its DLQ) | 5, 6 |
| X-11 | Events are written to an outbox table in the same transaction as the change and published by a relay with publisher confirms | Must | [build] | stop the broker, change data, start the broker: events arrive | 5 |
| X-12 | Every consumer is idempotent through an inbox table; delivering a message twice changes state once | Must | [build] | replay drill (chapter 5) | 5 |
| X-13 | `notifications-service` consumes events and serves `GET /v1/notifications` for the caller | Must | [build] | assigning a task creates a notification | 5 |
| X-14 | Deleting a team is a saga: `holding`, then `completed` or `compensated` after a deadline; the state is readable by an admin and the team is hidden from the first moment | Must | [build] | chapter 6 drills | 6 |
| X-15 | The only synchronous service-to-service call is the membership read-through; it has a total and an attempt timeout, retries with jitter for GET only, a circuit breaker and a concurrency limit | Must | [build] | chapter 6 slow-dependency drill | 6 |
| X-16 | `X-Correlation-Id` and W3C `traceparent` travel through HTTP and through message headers; logs carry the correlation id | Must | [build] | one trace in Jaeger spans gateway, service, outbox publish and consumer | 5, 7 |
| X-17 | Traces and metrics are exported with OTLP to a collector that feeds Jaeger and Prometheus, behind the Compose profile `observability`; logs stay as JSON on standard output (ADR-12) | Must | [build] | Jaeger UI on 16686, Prometheus on 9090 | 7 |
| X-18 | Every service has `/health/live` and `/health/ready`; Compose healthchecks use them; the gateway `/health` aggregates | Must | [build] | `docker compose up -d --wait` | 1, 7 |
| X-19 | Consumer-driven contract tests fail when a producer breaks a message a consumer needs | Must | [build] | `dotnet test` in `tests/ContractTests` | 7 |
| X-20 | Configuration comes from environment variables; secrets exist only as fake values in `.env.example`; `.env` is git-ignored | Must | [review] | `git grep -n Password` shows only demo values | all |
| X-21 | Service images are multi-stage, non-root, read-only root file system, no capabilities, `no-new-privileges`; project name `code101-ms` | Must | [review] | `Dockerfile`, `docker-compose.yml` | 1, 7 |
| X-22 | Failure drills with expected and observed results: stop the broker, deliver a duplicate and a poison message (chapter 5); stop a service during a deletion, restart it in time, kill the dependency of the read-through, hang it with `docker compose pause` (chapter 6) | Should | [manual] | chapter 5 and 6 drills | 5, 6 |
| X-23 | Resource footprint is measured with `docker stats` and compared with the monolith; the plan is in section 10 | Should | [manual] | learner's table | 7 |
| X-24 | Rate limits and the `RateLimit-*` headers are answered by the gateway; 429 with `Retry-After` | Should | [build] | conformance `me` | 4 |
| X-25 | Known deviations from the contract are listed in [CONTRACT-NOTES.md](CONTRACT-NOTES.md) (audit log without `entityType`, 204 on a deletion that can still be compensated) | Must | [review] | the file | all |
| X-26 | A decision guide says when to choose the monolith and when this design | Must | [review] | README section 10, TDD section 4.5 | all |
| X-27 | Each chapter has: outcomes, recap, a predict-before-run step, numbered steps with every file in full, a three-rung exercise with a solution, check-yourself questions, common mistakes with real messages, a best practice with a source, and a summary | Must | [review] | the seven chapters in `tutorials/` | all |

| Non-functional requirement | Target |
|----------------------------|--------|
| Start | `docker compose -p code101-ms up -d --build --wait` returns without an error, which means every container with a health check is `healthy` |
| Latency | p95 of read and list through the gateway at most 200 ms on the seed data, as in the platform; `scripts/footprint.py` prints your p95 (chapter 7, Step 9) and you compare it with the monolith under the same load |
| Recovery | after `docker compose -p code101-ms stop tasks-service` and `start`, `docker compose -p code101-ms ps` shows it `healthy` again and the backlog of messages drains (chapter 6, drill a) |
| Outbox lag | the median time from commit to broker confirm is the metric `outbox.publish.lag`; the target is a measurement, not a promise |
| Image hygiene | all four service images run as the user `app` (uid 1654) with a read-only root file system |
| Portability | Windows, macOS and Linux with Docker; the helper scripts are Python with the standard library only |

## 4. Architecture

### 4.1 Context and containers
**Diagram 1: containers, data and keys.** Open [diagrams/01-containers.drawio](diagrams/01-containers.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it:
- Grey dashed boxes are outside the stack: the client and `scripts/conformance.py`. The big grey frame is the Compose project `code101-ms` with the network `tasksteams-net`.
- Blue is the `gateway` (YARP, port 8000), green are the three services (`teams-service`, `tasks-service`, `notifications-service`, each on port 8080 inside the network), red is Keycloak 26.8.2, purple is PostgreSQL 17 with one database per service.
- Solid arrows are requests and queries: the client enters at the gateway on port 8000, the gateway routes to the owning service, each service reaches only its own database with its own login role (`teams_app`, `tasks_app`, `notifications_app`).
- Dashed arrows are key fetches (gateway to Keycloak; every service does the same) and the one synchronous service call: `tasks-service` asks `teams-service` on a replica miss.
- The broker is in [diagram 2](#61-event-catalog); the host ports are in [diagram 5](#11-deployment-and-operations).

Observability profile (`docker compose --profile observability ...`): every service and the gateway push OTLP to `otel-collector`; the collector sends traces to `jaeger` (UI on 16686) and exposes metrics for `prometheus` (UI on 9090). **Diagram 7: telemetry flow.** Open [diagrams/07-telemetry-flow.drawio](diagrams/07-telemetry-flow.drawio): the four processes on the left export OTLP to the collector, the collector feeds Jaeger (traces) and is scraped by Prometheus on port 8889, and `scripts/observe.py` queries both UIs' APIs.

| Component | Responsibility | Owns |
|-----------|----------------|------|
| `gateway` | Only public entry. Routes by path, method and query to services; validates the token; rate limit and `RateLimit-*` headers; CORS; security headers; correlation id; aggregated `/health`; problem details for its own errors; 503 when an upstream is down | nothing (no database) |
| `teams-service` | Users, teams, memberships, the team deletion saga and its state, `create_team`, membership rules | database `teams` |
| `tasks-service` | Projects, tasks, comments, audit of those, idempotency keys; replica of team and membership facts; saga participant | database `tasks` |
| `notifications-service` | Turns events into per-user notifications; read API for the caller | database `notifications` |
| `Kit` | Cross-cutting code that is not domain: problem details, ETag, paging, JWT setup, outbox, inbox, RabbitMQ plumbing, telemetry, health. Referenced as a project, never a domain library | nothing |
| PostgreSQL | One server, three databases, three login roles | the data |
| RabbitMQ | Moves events; holds them while a consumer is down | nothing durable of the domain (messages are copies) |
| Keycloak | Identity | users, tokens |

### 4.2 Data ownership and read paths
| Data | Owner (writes) | Copies elsewhere | How a copy stays fresh | Read path for the contract |
|------|----------------|------------------|------------------------|----------------------------|
| users | `teams-service` | `user_refs` (id, username, display name) in `tasks-service` | filled from the caller's token claims when a comment is written | `GET /v1/users`, `/v1/me`: teams-service; comment author: tasks-service copy |
| teams, memberships | `teams-service` | `team_refs`, `member_refs` in `tasks-service` | events `team.created`, `member.upserted`, `member.removed`; read-through on a miss | teams and members: teams-service; authorization in tasks-service: copy |
| projects, tasks, comments | `tasks-service` | none | not copied; notifications get event payloads only | tasks-service |
| audit rows | the service that wrote the row (trigger) | none | not copied | `GET /v1/audit-log?entityType=...` routed by the gateway to the owner |
| notifications | `notifications-service` | none | built from events | notifications-service |
| saga state | `teams-service` | none | read by admins | `GET /v1/admin/sagas` |

No table is shared. Nothing joins across services. A foreign key never crosses a database: `tasks.created_by`, `tasks.assignee_id`, `comments.author_id` and `projects.team_id` are plain `uuid` columns validated by code.

### 4.3 The write path: outbox, relay, inbox
```mermaid
sequenceDiagram
    autonumber
    participant C as Client
    participant G as gateway
    participant T as tasks-service
    participant D as tasks database
    participant R as outbox relay in tasks-service
    participant B as RabbitMQ
    participant N as notifications-service
    participant ND as notifications database
    C->>G: PATCH /v1/tasks/{id} with If-Match
    G->>T: same request plus traceparent and X-Correlation-Id
    T->>D: BEGIN, UPDATE tasks, INSERT outbox_messages (task.assigned), COMMIT
    T-->>G: 200 with new ETag
    G-->>C: 200
    loop every poll interval
        R->>D: SELECT unpublished FOR UPDATE SKIP LOCKED
        R->>B: publish with confirm (message id, traceparent, correlation id)
        B-->>R: confirm
        R->>D: UPDATE published_at, COMMIT
    end
    B->>N: deliver task.assigned
    N->>ND: BEGIN, INSERT inbox (queue, message id), INSERT notification, COMMIT
    N->>B: ack
```
At-least-once delivery means the same message can arrive twice (relay crashed after the confirm but before `published_at`, or the broker redelivered). The inbox row with the primary key `(consumer, message_id)` turns the second delivery into a no-op.

### 4.4 The saga: deleting a team
```mermaid
sequenceDiagram
    autonumber
    actor A as Admin
    participant G as gateway
    participant TE as teams-service
    participant B as RabbitMQ
    participant TA as tasks-service
    participant NO as notifications-service
    A->>G: DELETE /v1/teams/{id}
    G->>TE: forward
    TE->>TE: tx: team hidden (deleting_since), saga state holding, deadline, outbox team.deletion-requested
    TE-->>A: 204 and X-Saga-Id
    TE->>B: team.deletion-requested
    B->>TA: deliver
    TA->>TA: tx: hold the team's projects (held_at), count them, outbox team.content-held
    TA->>B: team.content-held
    B->>TE: deliver
    TE->>TE: tx: saga completed, delete team and members (pivot), outbox team.deleted
    TE->>B: team.deleted
    B->>TA: purge held projects, tasks, comments and the replica rows
    B->>NO: notify every former member
```
```mermaid
stateDiagram-v2
    [*] --> holding: DELETE accepted
    holding --> completed: team.content-held received
    holding --> compensated: deadline passed, team restored
    completed --> [*]
    compensated --> [*]
```
Compensation: when the deadline passes while the saga is still `holding` (for example `tasks-service` was down), `teams-service` restores the team (`deleting_since = NULL`), marks the saga `compensated`, and emits `team.deletion-cancelled`; `tasks-service` releases the hold, `notifications-service` tells the admin who asked. The pivot is the step that deletes the team: after it, every remaining step (purge, notify) is retried until it succeeds because the messages are durable and the consumers idempotent.

### 4.5 Decisions (ADR style) and when NOT to use microservices
| Id | Decision | Alternatives considered | Consequences |
|----|----------|-------------------------|--------------|
| ADR-01 | Three services cut by data ownership: teams (identity and membership), tasks (work items), notifications (derived data). Projects live with tasks | Projects with teams (then every task call crosses the boundary); one service per table; users as a fourth service | Task, project and comment endpoints stay local to one database. Team facts are needed by tasks-service for authorization, which forces the replica (ADR-09) |
| ADR-02 | YARP gateway as the only entry, configured by JSON files, one file per service | Ocelot; nginx or Envoy; each service public (BFF per service); Azure API Management | One place for token check, limits, CORS and headers; one extra hop and one component that must be highly available; routes are data and change without code |
| ADR-03 | One PostgreSQL server, three databases, three login roles (`teams_app`, `tasks_app`, `notifications_app`), none can connect to another database | Shared schema with table prefixes; three servers; schema per service in one database | Separation of data and credentials with one container on a laptop. A single server is a shared fate and a shared noisy neighbour: production uses a server per service when the load or the blast radius demands it |
| ADR-04 | RabbitMQ 4.4 with a durable topic exchange, quorum queues recommended in production, classic durable queues locally | NATS JetStream (lighter, built-in replay); Kafka (log, replay, heavier); a cloud broker (managed, lock-in) | Mature routing, management UI, dead-lettering, publisher confirms. No history: a new consumer needs a snapshot (the seed or a replay endpoint) because a topic exchange does not keep messages for queues that did not exist |
| ADR-05 | Plain `RabbitMQ.Client` and about 300 lines of our own relay and consumer host | MassTransit (commercial licence since v9), Wolverine, NServiceBus | Every mechanism is visible and teachable; you own retries, topology and bugs. Use a library once the team knows the mechanics |
| ADR-06 | Transactional outbox, polling relay with `FOR UPDATE SKIP LOCKED`, publisher confirms | Publish after commit (dual write); change data capture (Debezium); two-phase commit | No lost event when the broker is down. Delay equals the poll interval; ordering is per relay, not guaranteed with two relays; the table needs cleanup |
| ADR-07 | Inbox table keyed by `(consumer, message_id)`, written in the same transaction as the handler's changes | Natural idempotency (upserts only); a cache of seen ids | Exactly-once effect on top of at-least-once delivery. Costs one insert per message |
| ADR-08 | Orchestrated saga owned by teams-service with a deadline and a compensation | Choreography (every service reacts to events); distributed transaction | The state is in one table and readable; teams-service knows the process. Orchestrators can become god services, so keep the steps few |
| ADR-09 | Replicate team and membership facts into tasks-service; on a miss, read through to teams-service once | Always call teams-service; share the table; put memberships in the token | Reads and writes of tasks survive a teams-service outage for known teams. Removing a member takes effect after the event lag (seconds). A miss costs a synchronous call |
| ADR-10 | Token check at the edge **and** in each service; the caller's token is relayed on the one internal call | Services trust gateway headers; token exchange; client-credentials service accounts; mTLS | A bypass of the gateway is not a bypass of authentication. Relaying keeps the user's identity and needs no new Keycloak client. Service accounts and mTLS are the next step (exercise, section 7) |
| ADR-11 | `Microsoft.Extensions.Http.Resilience` standard handler with explicit options | Hand-written Polly pipelines; service mesh policies | Five strategies in one tested package; options validated at startup; per client configuration |
| ADR-12 | OpenTelemetry to a collector, traces to Jaeger, metrics to Prometheus; no Grafana, no log store | Direct export to Jaeger; Grafana stack; vendor agent | The collector decouples services from backends. Prometheus answers "is the outbox draining". Logs stay on stdout (JSON) and carry trace ids |
| ADR-13 | Consumer-driven message contracts as JSON files owned by the consumer, checked by `dotnet test` against the producer's real payload types; the platform OpenAPI file covers HTTP | Pact broker; schema registry; HTTP mock servers | Small, readable, runs without infrastructure. No versions broker, so compatibility rules are manual (additive only) |
| ADR-14 | Minimal APIs and EF Core in the services, plain static endpoint classes; shared `Kit` project | FastEndpoints (as in the monolith and `backend-dotnet`); copy the cross-cutting code into each service; publish `Kit` as a NuGet package | Fewer moving parts per service and less ceremony. A shared project couples release cycles of the four services: version it as a package when teams differ. The monolith's FastEndpoints style is not repeated here on purpose |
| ADR-15 | Audit stays with the service that wrote the row; the gateway routes `GET /v1/audit-log` by `entityType` | A fifth audit service fed by events (eventually consistent, breaks the conformance read-your-writes check); fan-out merge in the gateway | Strong read-after-write for entity-filtered audit. Without `entityType` the call is answered by teams-service only (documented deviation X-25). The audit service is exercise 3 of chapter 7 |
| ADR-16 | Keep `204` for team deletion even though the saga can compensate later | `202 Accepted` with a status URL (the honest answer, but a contract change) | Contract and clients unchanged; the team reappears in the rare compensation case, the saga state explains it. Proposed for v1.1: 202 plus `Location` of the saga |

Eventual consistency per operation (what the contract must tolerate):
| Operation | Consistency | Why the conformance script still passes |
|-----------|-------------|-----------------------------------------|
| Create team, read team, delete team, `GET` after `DELETE` | Strong (owner reads its own database; the team is hidden in the same transaction that starts the saga) | check `cleanup`: 204 then 404 |
| Create project right after create team | Strong from the caller's view: replica miss triggers the read-through | check `create project` |
| Update task assignee right after create team | Strong: the read-through stored the membership | check `update with If-Match` |
| Member added, then tasks read by that member | Eventual (event lag, seconds); a miss triggers the read-through for non-admins | not in the 18 checks |
| Member removed, then tasks read | Eventual: access can last for the event lag | not in the 18 checks; documented risk |
| Audit log of tasks, projects, comments | Strong (owner database, same transaction as the write) | check `audit log` |
| Notifications | Eventual by design | not in the 18 checks |
| Contents of a deleted team | Eventual: held at once after the event, purged later | not in the 18 checks |

**When NOT to use microservices.** Do not choose this design when: the team is small and one team owns all the code; the domain boundaries are not yet understood (you will cut in the wrong place and pay for every move); you cannot yet run a CI pipeline, centralized logs and on-call for several deployables; the product needs transactions across the split data (here the saga is a workaround, not a feature); the load does not need independent scaling or isolation; or the main pain is slow builds or messy code, which a modular monolith with enforced boundaries solves cheaper. Costs this capstone makes visible: three more databases to back up and migrate, a broker to operate, distributed failure (partial outages, duplicates, reordering, lag), harder debugging (traces instead of a stack trace), more containers to run (section 10), contract versioning between teams, and local development that needs a stack. Start with the [monolith](../backend-monolith/README.md); extract a service when a measured reason appears (independent scaling, a team boundary, a different release rhythm, fault isolation, a different data store).

## 5. Domain and data model
The domain is the platform's ([platform TDD section 5](../platform/TDD.md)). The tables are split as below; each service ships its own SQL file derived from `platform/db/schema.sql` (same constraints, triggers and function style; foreign keys that would cross a database are removed).

| Service | Tables | Notes |
|---------|--------|-------|
| `teams-service` (`teams`) | `users`, `teams` (+ `deleting_since`), `team_members`, `team_deletion_sagas`, `audit_log` (`team`, `member`), `idempotency_keys`, `outbox_messages`, `inbox_messages` | triggers `bump_version`, `set_updated_at`, audit; function `create_team` |
| `tasks-service` (`tasks`) | `projects` (+ `held_at`), `tasks`, `comments`, `user_refs`, `team_refs`, `member_refs`, `audit_log` (`project`, `task`, `comment`), `idempotency_keys`, `outbox_messages`, `inbox_messages` | functions `complete_task`, `reassign_task` (assignee checked against `member_refs`) |
| `notifications-service` (`notifications`) | `notifications`, `inbox_messages` | no outbox: it publishes nothing |

**Diagram 4: data model per database.** Open [diagrams/04-data-model.drawio](diagrams/04-data-model.drawio) (viewer as in section 4.1).

How to read it:
- Three grey frames are the three databases (`teams`, `tasks`, `notifications`), each reachable only by its own login role. Purple boxes are tables with their key columns.
- A solid line with a crow's foot is a foreign key (one to many): `users` to `teams` (`created_by`), `teams` to `team_members`, `users` to `team_members`, `projects` to `tasks`, `tasks` to `comments`.
- A dashed line has no foreign key: `team_deletion_sagas.team_id` (the team row is gone when the saga is completed), `projects.team_id` (a plain uuid) and the replica tables `team_refs`, `member_refs`, `user_refs`, which are copies of facts that `teams-service` owns, kept fresh by events and the read-through (section 4.2).
- `audit_log`, `idempotency_keys`, `outbox_messages` and `inbox_messages` exist in `teams` and `tasks`; `notifications` has only `inbox_messages` (no outbox: it publishes nothing).

Outbox row: `id` bigint identity, `message_id` uuid, `type` text (the routing key), `payload` jsonb, `trace_parent` text, `correlation_id` text, `created_at`, `published_at` null until confirmed. Inbox row: primary key `(consumer, message_id)`, `received_at`. Seed data: the platform's three users, two teams, five memberships (teams DB); three projects, eight tasks, three comments and the replica rows for the same ids (tasks DB). The replica is seeded because a topic exchange keeps no history (ADR-04).

## 6. API design
The contract is [openapi.yaml](../platform/source/phase-4-conformance/04-conformance-script/code/openapi.yaml), copied byte for byte into `contract/` (never edited). Which service answers which operation:

| Operations | Service | Gateway route (path, method, query) |
|------------|---------|--------------------------------------|
| `GET /health` | gateway | aggregated from the services' `/health/ready` |
| `GET /v1/me`, `GET /v1/users` | teams | `/v1/me`, `/v1/users` |
| teams (list, create, get, patch, delete), members (list, put, delete) | teams | `/v1/teams`, `/v1/teams/{**rest}` (order 20) |
| projects of a team (list, create) | tasks | `/v1/teams/{teamId}/projects` (order 10, wins over the teams route) |
| projects (get, patch, delete), tasks, comments | tasks | `/v1/projects/{**rest}`, `/v1/tasks/{**rest}`, `/v1/comments/{**rest}`, `/v1/teams/{teamId}/projects` |
| `GET /v1/audit-log` | tasks when `entityType` is `project`, `task` or `comment`; teams otherwise | two routes with a query match (order 5) and one fallback (order 90) |
| additive, outside the 27: `GET /v1/notifications`, `POST /v1/notifications/{id}/read` | notifications | `/v1/notifications/{**rest}` |
| additive: `GET /v1/admin/sagas`, `GET /v1/admin/sagas/{id}` | teams | `/v1/admin/sagas/{**rest}` (role `admin`, scope `tasks:admin`) |
| not routed: `/internal/**`, `/health/**` of services | none | unreachable from the host and from the gateway routes |

Errors, pagination, filtering, ETag, idempotency, versioning: exactly the platform TDD section 6. Behaviour this design adds: `X-Saga-Id` response header on a team `DELETE`; `503` problem details with `Retry-After` when an upstream is unreachable (proposed for contract v1.1, see [CONTRACT-NOTES.md](CONTRACT-NOTES.md)); `X-Correlation-Id` echoed on every response. The decisions where the contract is silent follow [backend-dotnet](../backend-dotnet/README.md) (413 `payload-too-large`, 400 for unknown fields, 409 `last_lead`); see [CONTRACT-NOTES.md](CONTRACT-NOTES.md).

### 6.1 Event catalog
Exchange `tasksteams.events` (topic, durable). The routing key is the event type. Message properties: `message_id` (uuid, the idempotency key), `type`, `correlation_id`, `content_type: application/json`, persistent; headers `traceparent`, optional `tracestate`, `schema` (`1`). The body is the payload below, camelCase. Additive changes (new optional fields) keep `schema` 1; renaming or removing a field is a new event type (`team.deleted.v2`).

| Event (routing key) | Producer | Consumers | Payload fields (all required unless marked) |
|---------------------|----------|-----------|----------------------------------------------|
| `team.created` | teams | tasks | `teamId` uuid, `name`, `createdBy` uuid |
| `member.upserted` | teams | tasks, notifications | `teamId`, `teamName`, `userId`, `role` (`lead` or `member`), `addedBy` uuid |
| `member.removed` | teams | tasks | `teamId`, `userId` |
| `team.deletion-requested` | teams | tasks | `sagaId` uuid, `teamId`, `requestedBy` |
| `team.content-held` | tasks | teams | `sagaId`, `teamId`, `projectCount` int, `taskCount` int |
| `team.deleted` | teams | tasks, notifications | `sagaId`, `teamId`, `name`, `requestedBy`, `memberUserIds` uuid[] |
| `team.deletion-cancelled` | teams | tasks, notifications | `sagaId`, `teamId`, `name`, `requestedBy`, `reason` |
| `task.assigned` | tasks | notifications | `taskId`, `projectId`, `teamId`, `title`, `assigneeId`, `assignedBy` |
| `task.completed` | tasks | notifications | `taskId`, `projectId`, `teamId`, `title`, `completedBy`, `createdBy` |

Queues: `tasks-service.events` (bindings `team.created`, `member.upserted`, `member.removed`, `team.deletion-requested`, `team.deleted`, `team.deletion-cancelled`), `notifications-service.events` (`member.upserted`, `task.assigned`, `task.completed`, `team.deleted`, `team.deletion-cancelled`), `teams-service.events` (`team.content-held`). Each has a dead-letter queue `<queue>.dlq` through the direct exchange `tasksteams.dlx`. Consumer contracts live in `contracts/<consumer>/<event>.json` and list the fields and JSON types the consumer reads.

**Diagram 2: event topology.** Open [diagrams/02-event-topology.drawio](diagrams/02-event-topology.drawio) (viewer as in section 4.1).

How to read it:
- Left: the two services that publish (`teams-service` 6 event types, `tasks-service` 3). Every arrow into the yellow exchange `tasksteams.events` is "publish with confirm", written by the outbox relay.
- Middle: one durable queue per consuming service, named in the box together with its consumer. The label on each arrow is the number of routing keys bound (`tasks-service.events` 6, `notifications-service.events` 5, `teams-service.events` 1); the list is the table above.
- Right: the dead-letter queue of each consumer. A dashed arrow means "after 3 failed attempts the message is rejected without requeue and the broker moves it here".

### 6.2 Internal HTTP (not part of the public contract)
| Call | Caller | Callee | Request | Reply | Resilience |
|------|--------|--------|---------|-------|------------|
| `GET /internal/teams/{teamId}/members/{userId}` | tasks-service on a replica miss | teams-service | the caller's own credentials relayed (`Authorization` or the chapter 2 stand-in header) and `X-Correlation-Id` | 200 `{teamId, teamName, userId, role}` where `role` is `lead`, `member` or `null` (not a member); 404 problem when the team does not exist or is being deleted | attempt timeout 2 s, total 6 s, 2 retries with jitter (GET only), breaker opens at 50 percent failures over 10 s (minimum 5 calls) for 15 s, at most 20 concurrent calls |

## 7. Identity and security design
Identity is the platform's: realm `tasksteams`, issuer `http://localhost:8180/realms/tasksteams`, audience `tasks-api`, realm roles `admin` and `member`, scopes `tasks:read`, `tasks:write`, `tasks:admin`, test users alice, bob, carol. Configuration names are the same as in [backend-dotnet](../backend-dotnet/README.md): `Auth__Issuer`, `Auth__MetadataAddress`, `Auth__Audience`, `Auth__RequireHttpsMetadata`.

**Diagram 6: where each security check happens.** Open [diagrams/06-security-checks.drawio](diagrams/06-security-checks.drawio) (viewer as in section 4.1).

How to read it:
- The client signs in at Keycloak (red) and sends the access token as `Authorization: Bearer` to the `gateway` (blue), which makes the **first check**: signature (RS256), issuer, audience `tasks-api`, expiry; then rate limit per `sub`, CORS and the body size limit.
- The gateway forwards the same token to the owning service (green), which makes the **second check** itself: signature, issuer, audience and expiry again, then the scope and realm role policy of the operation, then team membership (from the replica in `tasks-service`, from its own database in `teams-service`).
- `tasks-service` relays the caller's token on the one internal call to `teams-service`, which validates it again.
- Dashed arrows are the signing-key fetches (JWKS); every process caches the keys. The sequence below shows the order of one request.

```mermaid
sequenceDiagram
    autonumber
    participant C as Client
    participant G as gateway
    participant K as Keycloak
    participant T as tasks-service
    participant E as teams-service
    C->>G: POST /v1/teams/{id}/projects with Authorization Bearer
    G->>G: signature, iss, aud, exp, RS256 (keys from K, cached)
    G->>G: rate limit by sub, then route
    G->>T: same Authorization header
    T->>T: validate the token again, policy: scope tasks:write
    T->>T: replica miss for the team
    T->>E: GET /internal/teams/{id}/members/{sub} with the same token
    E->>E: validate the token again, policy: scope tasks:read
    E-->>T: 200 with the caller's role
    T->>T: lead or admin? else 403 or 404
    T-->>C: 201 through the gateway
```
| Layer | Checks | Failure |
|-------|--------|---------|
| Gateway | valid token, rate limit, CORS, size limit; route exists | 401, 429, 404 |
| Service | valid token (again), scope per operation, realm role, team membership or lead | 401, 403, 404 |
| Internal call | same token relayed, `/internal` not routed by the gateway, services have no host port | 401, 404 |

Token rules, CORS origins and the security headers are as in the platform TDD section 7. Network isolation: services have no published ports and are reachable only on the Compose network; the gateway does not route `/internal`. **Not built, and said plainly:** TLS between containers and mTLS (production: a mesh or certificates per service), per-service broker users, secret stores, network policies. Exercises (chapter 4): split the network into `edge` and `backend`; give the internal call its own identity with a client-credentials service account and require a role in `/internal`.

OWASP API Security Top 10 (2023) mapped to this design:
| Risk | Mitigation here |
|------|-----------------|
| API1 Broken object level authorization | Every service checks team membership for every id; non-members get 404; the replica can lag, so removed members may keep access for the event lag (risk accepted, measured, documented) |
| API2 Broken authentication | Keycloak; token validated at the gateway and again in every service; `/internal` never exposed |
| API3 Broken object property level authorization | Request DTOs list writable fields; unknown fields are 400; events carry ids and names, not email addresses or tokens |
| API4 Unrestricted resource consumption | Gateway rate limit, 1 MiB body limit, page limit 100, consumer prefetch 10, concurrency limiter on the internal client |
| API5 Broken function level authorization | Policies per operation in each service; admin-only routes need role and scope |
| API6 Unrestricted access to sensitive business flows | Team deletion is admin only and idempotent per team (a second `DELETE` finds no team); idempotency keys on creates |
| API7 Server-side request forgery | The only outgoing HTTP calls go to configured service addresses and Keycloak; no user-supplied URLs |
| API8 Security misconfiguration | Pinned images, loopback ports, non-root read-only containers, no capabilities, RabbitMQ user not `guest`, fake secrets only in `.env.example` |
| API9 Improper inventory management | Route files are the inventory; `contract/openapi.yaml` is the public list; the additive routes are listed in section 6 |
| API10 Unsafe consumption of APIs | Every message is parsed into a typed record, unknown content goes to the dead-letter queue, replies from `/internal` are validated |

Threat table:
| Threat | Where | Control | Residual risk |
|--------|-------|---------|---------------|
| Client bypasses the gateway | network | no service host ports; services validate tokens | a container on the same network can call services directly: network policy and mTLS (not built) |
| Forged event published to the exchange | broker | broker user per stack, management bound to loopback | any service with the shared broker user can publish any type (per-service users and permissions: exercise) |
| Replayed or duplicated message | consumers | inbox table, idempotent handlers, contract tests | handlers that are not idempotent by state (reviewed in chapter 5) |
| Poison message blocks a queue | consumers | three attempts, then dead-letter queue | the DLQ needs an owner and an alert |
| Stale membership grants access | tasks-service | event lag metric, read-through on a miss, short poll interval | seconds of stale access after removal |
| Outbox grows without bound | databases | relay deletes published rows after a retention time; pending gauge | broker outage fills the table: alert on `outbox.pending` |
| Credential leak | repo, images, logs | `.env.example` fakes, env vars, no tokens in logs (only the path is logged), non-root images | developers copy demo values |
| Cross-database access | PostgreSQL | one role per database, `REVOKE ALL ... FROM PUBLIC` | the admin role in `.env` can reach all (demo only) |
| Telemetry leaks personal data | collector, Jaeger | URLs are logged without the query string; no bodies; no emails in events | span tags added by learners |

## 8. Project structure
```text
capstones/backend-microservices/
  README.md  TDD.md  GLOSSARY.md  VERSIONS.md  CONTRACT-NOTES.md
  diagrams/NN-<name>.drawio                      seven draw.io diagrams
  tutorials/phase-N-slug/NN-slug.md              seven chapters
  source/phase-N-slug/PACK-README.md
  source/phase-N-slug/NN-slug/{code, exercise/{starter,solution}, verify.json}
  code/ (the finished project, chapter 7)
    global.json  Directory.Build.props  Directory.Packages.props  Microservices.slnx
    Dockerfile  .dockerignore  .gitignore  .gitattributes  .env.example  docker-compose.yml
    contract/openapi.yaml            byte copy of the platform file
    keycloak/realm-tasksteams.json   byte copy of the platform file
    db/init/00-init.sh               creates roles and databases, runs the SQL files
    db/{teams.sql, teams-seed.sql, tasks.sql, tasks-seed.sql, notifications.sql}
    observability/{otel-collector.yaml, prometheus.yml}
    contracts/<consumer>/<event>.json
    requests/*.json                  request bodies for scripts/call.py
    scripts/{conformance.py, call.py, mq.py, saga.py, observe.py, footprint.py}
    src/Kit/            ServiceDefaults.cs, Problems, Http, Data, Security, Messaging, Observability, Resilience
    src/Gateway/        Program.cs, appsettings.json, routes.<service>.json, Edge/
    src/TeamsService/   Program.cs, Access/, Data/, Endpoints/, Sagas/, Messaging/
    src/TasksService/   Program.cs, Access/, Data/, Endpoints/, Messaging/
    src/NotificationsService/   Program.cs, Data/, Endpoints/, Messaging/
    tests/ContractTests/
```

**Diagram 3: layers inside a service.** Open [diagrams/03-service-layers.drawio](diagrams/03-service-layers.drawio) (viewer as in section 4.1).

How to read it:
- `Program.cs` (blue) is the composition root: it maps the endpoints and registers the handlers.
- Green boxes are the folders of a service. `Endpoints/` uses `Access/` (who may do what) and `Data/`; `Messaging/` and `Sagas/` write through `Data/`. `Access/` exists in `teams-service` and `tasks-service`, `Sagas/` only in `teams-service`.
- `Data/` (purple) uses only `Kit`. The frame at the bottom is `Kit` with its folders (yellow); it holds cross-cutting code, never domain code.
- Arrows point from the user to the used folder; no arrow ever points from `Kit` to a service.

Layering: a service uses `Kit` and itself, never another service's project. Inside a service: `Endpoints` use `Data`, `Access`, `Messaging`; `Data` uses only `Kit`. Naming: endpoints are static classes `<Area>Endpoints` with `Map<Area>`; handlers `<Verb><Thing>Async`; events are records named like the type (`TeamDeleted`); JSON is camelCase, columns snake_case.

**Configuration (environment variables).** `.env` is read by Compose; the rows with a service name in the last column are passed on to that container by `docker-compose.yml`.

| Variable | Default (container) | Used by |
|----------|---------------------|---------|
| `-p code101-ms` (a command-line flag, not a variable) | the Compose project name; always passed to `docker compose` | all commands |
| `POSTGRES_USER`, `POSTGRES_PASSWORD`, `POSTGRES_PORT` | `tasks_admin`, fake, `5432` | db container, conformance infra check |
| `TEAMS_DB_PASSWORD`, `TASKS_DB_PASSWORD`, `NOTIFICATIONS_DB_PASSWORD` | fake | db init script and the services |
| `RABBITMQ_USER`, `RABBITMQ_PASSWORD`, `RABBITMQ_MANAGEMENT_PORT` | `tasksteams`, fake, `15672` | RabbitMQ, services |
| `KEYCLOAK_ADMIN`, `KEYCLOAK_ADMIN_PASSWORD`, `KEYCLOAK_PORT` | as the platform | Keycloak |
| `GATEWAY_PORT` | `8000` | gateway |
| `TASKS_NETWORK` | `tasksteams-net` | Compose |
| `ConnectionStrings__Default` | per service, role `<service>_app` | each service |
| `Auth__Issuer`, `Auth__MetadataAddress`, `Auth__Audience`, `Auth__RequireHttpsMetadata` | as backend-dotnet | gateway, services |
| `Rabbit__Host`, `Rabbit__User`, `Rabbit__Password`, `Rabbit__Queue` | `rabbitmq`, ..., `<service>.events` | services with messaging |
| `Outbox__PollMilliseconds`, `Outbox__BatchSize`, `Outbox__RetentionHours` | 500, 50, 24 | services with an outbox |
| `Saga__DeadlineSeconds` (compose: `SAGA_DEADLINE_SECONDS`), `Saga__SweepSeconds` | 120, 5 | teams-service |
| `Services__Teams__BaseUrl` | `http://teams-service:8080` | tasks-service |
| `Resilience__Teams__AttemptTimeoutSeconds`, `TotalTimeoutSeconds`, `MaxRetries`, `RetryDelayMilliseconds`, `BreakerFailureRatio`, `BreakerMinimumThroughput`, `BreakerSamplingSeconds`, `BreakerBreakSeconds`, `MaxConcurrent` | 2, 6, 2, 200, 0.5, 5, 10, 15, 20 | tasks-service (`appsettings.json`, validated at start) |
| `COMPOSE_PROFILES`, `OTEL_EXPORTER_OTLP_ENDPOINT`, `JAEGER_PORT`, `PROMETHEUS_PORT` | empty, empty, 16686, 9090 | `.env`; both of the first two are set to switch observability on |
| `OTEL_EXPORTER_OTLP_PROTOCOL`, `OTEL_METRIC_EXPORT_INTERVAL` | `grpc`, `10000` | all four processes (set by Compose) |

## 9. Delivery plan (phases)
Everything is in one zip, `packs/backend-microservices.zip`; unzip it once and open the phase folder.

| Phase | Chapter | Time | Requirement ids | Exit check | Pack folder (in the zip) |
|-------|---------|------|-----------------|------------|------|
| 1 Decomposition | 01 Decomposition and the walking skeleton | 90 min | X-01, X-02, X-18, X-21 (part) | gateway and a stub teams-service healthy; `curl /health` and `curl /v1/teams` through port 8000 | `backend-microservices/phase-1-decomposition/` |
| 2 Teams | 02 teams-service and its database | 120 min | X-06, X-07 | teams CRUD with ETag and idempotency through the gateway (stand-in identity); member rules | `backend-microservices/phase-2-teams-service/` |
| 3 Tasks | 03 tasks-service: ETag, pagination, problem details | 150 min | X-02, X-06, X-08, X-09 | project, task, comment flows; the read-through; 412, 428, 304, cursors | `backend-microservices/phase-3-tasks-service/` |
| 4 Identity | 04 Identity at the edge and between services | 90 min | X-04, X-05, X-24 | real tokens; 401, 403, 404 behave; the stand-in is gone | `backend-microservices/phase-4-identity/` |
| 5 Events | 05 Events: broker, outbox, inbox, notifications-service | 150 min | X-10 to X-13, X-16 (part), X-22 (part) | assign a task, read the notification; stop the broker drill; replay drill | `backend-microservices/phase-5-events/` |
| 6 Saga | 06 The saga and resilience | 120 min | X-14, X-15, X-22 | saga completes; saga compensates after a stopped tasks-service; breaker drill | `backend-microservices/phase-6-saga-and-resilience/` |
| 7 Operations | 07 Observability, contract tests, conformance and operating it | 120 min | X-03, X-16, X-17, X-19, X-23 | `18 passed, 0 failed`; a trace across four processes; contract test fails when a field is renamed | `backend-microservices/phase-7-observability-and-operations/` |

Pairing: any platform web client (Angular on 4200, React on 5173) works unchanged against `http://localhost:8000`; any mobile client (Flutter) works like against the ASP.NET backend. Authentik: the same environment variables switch issuer and metadata address as in the other backends.

## 10. Verification plan
How each requirement is checked, in the order you meet them:

1. **Per chapter:** the "Run it" step of each chapter starts the stack with `docker compose -p code101-ms up -d --build --wait`, runs the chapter's calls with `scripts/call.py` or `curl`, runs the chapter's drill, and ends with `docker compose -p code101-ms down -v --remove-orphans`. The chapter's exercise solution builds with `dotnet build` (`0 Error(s)`).
2. **Final** (chapter 7): `python scripts/conformance.py` prints `18 passed, 0 failed`; with `COMPOSE_PROFILES=observability` and `OTEL_EXPORTER_OTLP_ENDPOINT=http://otel-collector:4317` in `.env`, three extra containers start (`otel-collector`, `jaeger`, `prometheus`); `python scripts/observe.py trace --service gateway --operation DELETE --expect teams-service,tasks-service,notifications-service` shows one trace with spans from the gateway, the services, the outbox publish and the consumers; `dotnet test tests/ContractTests/ContractTests.csproj` passes, and fails after renaming a payload field.
3. **Failure drills** ([manual], expected result first, observed result written by the learner): stop RabbitMQ and change data (the outbox grows, then drains; chapter 5); deliver the same message twice with `scripts/mq.py` (one notification) and a message that is not JSON (it lands in the dead-letter queue; chapter 5); stop `tasks-service` during a team deletion (compensation after `Saga__DeadlineSeconds`) and restart it in time (the saga completes; chapter 6); stop `teams-service` while `tasks-service` needs it (503 with `Retry-After`, then the breaker answers at once) and pause it (a 503 after about 6 seconds; chapter 6).
4. **Footprint measurement plan** (chapter 7, Step 9): with the base stack, then with the `observability` profile, then with the monolith running instead, wait two minutes and run `python scripts/footprint.py --requests 20` (or `docker stats --no-stream` for the monolith); repeat after one minute of load of about one call per second (the gateway allows 100 requests per minute per user). The only numbers quoted from documentation: Keycloak's sizing guide gives about 1250 MB of RAM per pod as a production starting point and says it allocates 70 percent of a container's memory limit to the heap; RabbitMQ's default memory alarm threshold is about 60 percent of the RAM it detects (a throttle point, not a footprint). Everything else is measured on your machine and written down.
5. **Review checks:** `git grep -n -i password` shows only fake demo values; the file `.env` is not tracked by Git.

## 11. Deployment and operations
**Diagram 5: deployment and ports.** Open [diagrams/05-deployment.drawio](diagrams/05-deployment.drawio) (viewer as in section 4.1).

How to read it:
- The outer frame is your computer with Docker (Linux containers). The grey dashed box on the left is whatever runs on your computer: browser, `curl`, the Python scripts.
- The middle frame lists the containers that publish a port, always bound to `127.0.0.1`; each arrow is labelled with the host port. The right frame lists the containers that publish nothing and are reachable only on the Compose network `tasksteams-net`.
- Dashed yellow boxes (`jaeger`, `prometheus`, `otel-collector`) exist only with the Compose profile `observability`. Dashed arrows are telemetry: the collector sends traces to Jaeger, Prometheus scrapes the collector.
- Volumes: `pg_data` (database files) and `rabbit_data` (broker files); `down -v` deletes both.

| Host port | Container | Notes |
|-----------|-----------|-------|
| 8000 | gateway | the only application port, `127.0.0.1` only |
| 8180 | Keycloak (container 8080) | from the platform |
| 5432 | PostgreSQL | loopback; needed by the conformance infrastructure check and for `psql`; the services use the Compose network |
| 15672 | RabbitMQ management | loopback; log in with the `.env` broker user |
| 16686 | Jaeger UI | profile `observability`, loopback |
| 9090 | Prometheus UI | profile `observability`, loopback |
| none | teams, tasks, notifications services, collector, AMQP 5672, OTLP 4317 | Compose network only |

Commands (folder: the project, see the README): `docker compose -p code101-ms up -d --build --wait` starts the stack (with the observability profile only when `.env` sets `COMPOSE_PROFILES=observability` and `OTEL_EXPORTER_OTLP_ENDPOINT=http://otel-collector:4317`); `docker compose -p code101-ms logs -f <service>` follows a log; `docker compose -p code101-ms down -v --remove-orphans` removes containers, network and volumes. Backup: `docker compose -p code101-ms exec db pg_dump -U tasks_admin <database>` for each of `teams`, `tasks`, `notifications`. Runbook entries (chapter 7, Step 9): outbox backlog growing, DLQ not empty, saga stuck `holding`, breaker open, token validation failures after a Keycloak restart.

## 12. Risks and decisions
| Risk or question | Impact | Mitigation / decision |
|------------------|--------|-----------------------|
| Replica lag | Wrong access for seconds | read-through on a miss; metric; documented in section 4.5 |
| Saga compensation after a 204 | A deleted team reappears | ADR-16; visible state; proposed `202` in v1.1 |
| Audit without `entityType` is partial | Contract deviation | CONTRACT-NOTES; chapter 7 exercise 3 |
| Shared `Kit` couples releases | Lockstep upgrades | ADR-14; version it as a package when teams differ |
| One Postgres server for three databases | Shared fate | ADR-03; one server per service in production |
| Classic queues, single broker node | No replication | ADR-04; quorum queues and a cluster in production |
| Outbox ordering with several relays | Reordering | consumers use state checks and versions; one relay per service locally |
| YARP and `Microsoft.Extensions.Http.Resilience` options validated at startup | A bad value stops the service | the lesson explains the rule (sampling duration at least twice the attempt timeout) |
| Resource use on small laptops | Slow stack | optional profile, measurement plan, stop what you do not need |

## 13. References
- Transactional outbox, saga, API gateway, database per service: https://microservices.io/patterns/ (accessed 2026-12-01)
- RabbitMQ .NET client API guide: https://www.rabbitmq.com/client-libraries/dotnet-api-guide ; publisher confirms tutorial: https://www.rabbitmq.com/tutorials/tutorial-seven-dotnet ; confirms and acknowledgements: https://www.rabbitmq.com/docs/confirms ; dead letter exchanges: https://www.rabbitmq.com/docs/dlx
- YARP: https://learn.microsoft.com/aspnet/core/fundamentals/servers/yarp/yarp-overview and configuration files: https://learn.microsoft.com/aspnet/core/fundamentals/servers/yarp/config-files
- Resilient HTTP apps: https://learn.microsoft.com/dotnet/core/resilience/http-resilience
- OpenTelemetry .NET: https://opentelemetry.io/docs/languages/dotnet/ ; OTLP exporter: https://github.com/open-telemetry/opentelemetry-dotnet/tree/main/src/OpenTelemetry.Exporter.OpenTelemetryProtocol ; W3C Trace Context: https://www.w3.org/TR/trace-context/ ; messaging semantic conventions: https://opentelemetry.io/docs/specs/semconv/messaging/
- Jaeger getting started: https://www.jaegertracing.io/docs/latest/getting-started/ ; Prometheus configuration: https://prometheus.io/docs/prometheus/latest/configuration/configuration/
- RFC 9457 problem details: https://www.rfc-editor.org/rfc/rfc9457 ; OWASP API Security Top 10 (2023): https://owasp.org/API-Security/editions/2023/en/0x11-t10/
- Keycloak sizing: https://www.keycloak.org/high-availability/single-cluster/concepts-memory-and-cpu-sizing ; RabbitMQ memory threshold: https://www.rabbitmq.com/docs/memory

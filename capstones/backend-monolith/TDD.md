# TDD: Backend modular monolith (Tasks and Teams, C# / ASP.NET Core)

| Field | Value |
|-------|-------|
| Id | backend-monolith |
| Level | 301 (capstone) |
| Status | All six chapters ran and passed on Windows 11 on 2026-12-07 (live record: [VERIFY-STATUS](../../docs/VERIFY-STATUS.md)) |
| Depends on | platform (contract, Keycloak realm); recommended: the [backend-dotnet](../backend-dotnet/README.md) capstone (the same contract as one project) |
| Pairs with | [backend-microservices](../backend-microservices/README.md) (the same domain and contract split into services: this capstone is its "before") |
| Stack | .NET 11.0.0 / SDK 11.0.100 (`net11.0`), ASP.NET Core 11, FastEndpoints 9.0.0, EF Core 11.0.0 with Npgsql.EntityFrameworkCore.PostgreSQL 11.0.0, Npgsql 11.0.0, JwtBearer 11.0.0, OpenTelemetry 1.21.0, NetArchTest.Rules 1.3.2, xUnit 2.9.3, PostgreSQL 17, Keycloak 26.8.2. Pins and sources: [VERSIONS.md](VERSIONS.md) |
| Estimated learner time | 6 chapters, about 13 hours (90 + 150 + 150 + 120 + 150 + 120 minutes) |
| Last updated | 2026-12-08 |

## 1. Purpose and learning goals
This capstone implements the whole [platform contract](../platform/TDD.md) as **one deployable ASP.NET Core process made of four strictly separated modules**: `Identity`, `Teams`, `Tasks` and `Notifications`. It is built to be the clear "before" of the microservices capstone: same language, same 27 operations, same domain, same Keycloak realm, same `python scripts/conformance.py` that must print `18 passed, 0 failed`. What changes is **where the boundaries are and what enforces them**.

Skills gained:
1. Split a product into modules along data ownership, not along technical layers.
2. Publish a small contract per module (an interface assembly) and keep everything else `internal`.
3. Enforce boundaries with project references **and** architecture tests (NetArchTest), so a violation fails the build, not the review.
4. Give each module its own PostgreSQL schema, its own migrations and its own `DbContext`, with no foreign keys and no queries across schemas.
5. Move data between modules with a transactional outbox, an in-process dispatcher and idempotent consumers (inbox).
6. Keep the contract behaviour of the single-project backend: ETag and `If-Match`, cursor pagination, problem details, idempotency keys, team scoping.
7. Observe the process: structured logs with a correlation id, OpenTelemetry traces and metrics, health endpoints.
8. Decide, with a measurement plan instead of fashion, when to extract a module into a service, and know the seams to cut.

Recommended before you start (advice, not a gate): [C# 301 clean architecture and vertical slices](../../tutorials/csharp/301-super-hero-to-legendary/phase-1-architecture/01-clean-architecture-and-vertical-slices.md), [C# 301 background services, outbox and sagas](../../tutorials/csharp/301-super-hero-to-legendary/phase-3-resilience-and-messaging/07-background-services-outbox-and-sagas.md), [C# 301 observability with OpenTelemetry](../../tutorials/csharp/301-super-hero-to-legendary/phase-3-resilience-and-messaging/08-observability-with-opentelemetry.md), [C# 301 modular monolith to microservices](../../tutorials/csharp/301-super-hero-to-legendary/phase-4-production/09-modular-monolith-to-microservices.md), [Design 301 events, outbox and saga](../../tutorials/design/301-super-hero-to-legendary/phase-4-scale/13-events-outbox-saga.md), [Design 301 monolith to microservices](../../tutorials/design/301-super-hero-to-legendary/phase-6-evolution/17-monolith-to-microservices.md), [Design 301 specification and query object](../../tutorials/design/301-super-hero-to-legendary/phase-1-application-patterns/03-specification-and-query-object.md), [Design 301 CQRS and the mediator](../../tutorials/design/301-super-hero-to-legendary/phase-1-application-patterns/04-cqrs-and-the-mediator.md), [Design 301 repository and unit of work](../../tutorials/design/301-super-hero-to-legendary/phase-1-application-patterns/02-repository-and-unit-of-work.md).

## 2. Scope
**In scope:** the 27 operations of `openapi.yaml`; four modules and their contracts; per-module SQL migrations and seed data; the outbox, dispatcher, inbox and four event types; a pluggable notification sender (log sender in the code, webhook sender as an exercise); architecture tests; Keycloak token validation; rate limits, security headers, CORS; logging, OpenTelemetry, health endpoints; a non-root Docker image and Compose; the chapters, this TDD and the README.
**Out of scope:** changing the contract, the realm or the clients (copied unchanged from the platform); a message broker (the whole point is in-process); EF Core migrations; an HTTP API to read notifications (the contract has none; adding one is a v1 additive change, left as an exercise idea); TLS termination.
**Assumptions:** Docker with Linux containers; host ports 5432, 8180, 8000 free (one backend at a time); the platform `realm-tasksteams.json` is used unchanged.
**Constraints:** all passwords are fake and local; the runtime connects as the limited role `tasks_app`; a user who is not a member of a team gets 404 for its objects; no module reads another module's tables.

### Honest deviations from the platform and backend-dotnet
| Platform or backend-dotnet | This capstone | Why |
|----------------------------|---------------|-----|
| One schema `public`, `db/schema.sql` byte-identical in every backend | Four schemas, per-module SQL migrations (columns and constraints per table are the platform's, minus cross-module foreign keys) | Data ownership is the point of this capstone. The platform schema is the reference; it is not copied |
| Stored functions `create_team`, `complete_task`, `reassign_task` | C# code in the owning module with an EF concurrency token | `reassign_task` checks team membership (Teams data) from the Tasks tables: a cross-module query. The rule moves to code and a contract call |
| Audit rows written by a database trigger, seed writes 21 audit rows | Audit rows written by the Notifications module from `EntityChanged` events; the seed writes none; `GET /v1/audit-log` flushes pending events first | Triggers cannot see across schemas; events are the module-safe way (ADR-07). The audit trail starts empty |
| `ON DELETE CASCADE` from teams to projects | `TeamDeleted` event; the Tasks module deletes the team's projects (eventually) | No foreign key across schemas (ADR-03) |
| Platform `.env.example` has no `tasks_app` password variable | Same workaround as backend-dotnet: `TASKS_APP_PASSWORD` in this capstone's `.env.example` | Contract v1.1 backlog, see [CONTRACT-NOTES.md](CONTRACT-NOTES.md) |

## 3. Requirements
Tags: **[build]** checked by a build, a test or a run, **[manual]** checked by hand with `curl`, `psql` or `docker`, **[review]** checked by reading the code or the lesson.

| Id | Requirement | Priority | Tag | Acceptance check | Phase |
|----|-------------|----------|-----|------------------|-------|
| M-01 | Four modules `Identity`, `Teams`, `Tasks`, `Notifications`, each an implementation assembly plus (except Notifications) a `.Contracts` assembly | Must | [build] | solution lists seven module projects plus `SharedKernel`, `BuildingBlocks`, `Host` and the test project | 1 |
| M-02 | Implementation assemblies reference only their own contracts, other modules' `.Contracts`, `SharedKernel` and `BuildingBlocks`; never another implementation | Must | [build] | architecture test `Module_implementations_reference_only_allowed_projects` | 1 |
| M-03 | The only public type of a module implementation is its entry class `<Module>Module`; endpoints, data, handlers and helpers are `internal` | Must | [build] | architecture test `Module_internals_are_not_public` | 1 |
| M-04 | Contract assemblies depend on no EF Core, Npgsql or ASP.NET type | Must | [build] | architecture test `Contracts_are_framework_free` | 1 |
| M-05 | The API implements the 27 operations of `openapi.yaml` with the platform's paths, statuses and headers | Must | [build] | conformance `18 passed, 0 failed` (Docker) | 2-6 |
| M-06 | One PostgreSQL database, one schema per module (`identity`, `teams`, `tasks`, `notifications`), one history table in schema `migrations` | Must | [manual] | `\dn` in `psql` | 2 |
| M-07 | No foreign key, view or query crosses a schema boundary | Must | [build] | architecture test `Migrations_do_not_reference_other_schemas` | 2 |
| M-08 | Each module owns its `DbContext`, entities and SQL migrations (embedded files `V001_*.sql`); a migrator applies them at start with the admin role when `Database__RunMigrations=true` | Must | [build] | startup log `Applied teams Migrations.V001_init.sql` | 2 |
| M-09 | The runtime role `tasks_app` has no DDL rights, no rights on schema `migrations`, and only INSERT and SELECT on `notifications.audit_log` | Must | [manual] | `permission denied` for an UPDATE on `audit_log` | 2, 5 |
| M-10 | Teams: list, create (admin), read, patch (lead), delete (admin); members: list, put, remove; last lead protected (409 `last_lead`) | Must | [build] | conformance `create team`, `cleanup` | 2 |
| M-11 | Tasks: projects, tasks, comments with filters, three sorts and keyset cursors; archived projects take no tasks | Must | [build] | conformance `cursor pagination` | 3 |
| M-12 | Strong ETag = quoted `version`; `If-Match` gives 412 stale and 428 missing; `If-None-Match` on a task gives 304 | Must | [build] | conformance `get task with ETag`, `stale If-Match gives 412` | 2, 3 |
| M-13 | `Idempotency-Key` on the four create operations; replay returns the stored response with `Idempotent-Replayed: true`; same key with another body gives 422 | Must | [build] | conformance `create task with Idempotency-Key` | 2, 3 |
| M-14 | All errors are `application/problem+json` (RFC 9457) with `traceId`; database errors map to 409, 412, 422 | Must | [build] | conformance `problem details shape` | 1-4 |
| M-15 | `ICurrentUser` maps the Keycloak claims (`sub`, `realm_access.roles`, `scope`); policies need scope and role; team level is checked per object (404 for strangers, 403 for non-leads) | Must | [build] | conformance `403 for member on admin route` (passes once chapter 5 adds `GET /v1/audit-log`); in chapter 4: `POST /v1/teams` as bob gives 403 | 4 |
| M-16 | Bearer tokens: RS256 only, exact `iss`, `aud` contains `tasks-api`, `exp` required, 30 s skew; 401 with `WWW-Authenticate: Bearer` | Must | [build] | conformance `401 without token` | 4 |
| M-17 | Dev sign-in stand-in exists only when `Auth__Mode=Dev` **and** the environment is `Development`; the process refuses to start otherwise | Must | [review] | `IdentityModule` guard clause | 2, 4 |
| M-18 | Rate limit headers on every response, 429 with `Retry-After`; security headers; exact CORS origins; body 1 MB (413) | Must | [build] | conformance `me` (headers) | 4 |
| M-19 | A module writes its state and its outgoing events in **one** database transaction (transactional outbox, one table per module schema) | Must | [review] | `Publish` is called before `SaveChangesAsync` in every write endpoint | 2, 3 |
| M-20 | A background dispatcher delivers outbox messages in-process, at least once, with retries, backoff and a dead-letter state; two dispatchers (loop and drain) never deliver one message twice at the same time (`FOR UPDATE SKIP LOCKED`) | Must | [build] | log `Delivered tasks.task-assigned.v1` | 5 |
| M-21 | Consumers are idempotent: an inbox table `processed_messages` makes a redelivered message a no-op | Must | [build] | handler returns early on unique violation | 5 |
| M-22 | Notifications module: audit trail from `EntityChanged`, notifications from `TaskAssigned` and `TaskCompleted`, sender behind `INotificationSender` | Must | [build] | conformance `audit log` | 5 |
| M-23 | Tasks removes a team's projects when it receives `TeamDeleted` | Should | [manual] | project of a deleted team is gone after a second | 5 |
| M-24 | `GET /v1/audit-log` flushes pending outbox messages first (read your writes) | Should | [review] | `IOutboxDrain` call in `ListAuditEndpoint` | 5 |
| M-25 | One JSON log line per request with method, path (no query), status, time, user id, trace id and correlation id; no tokens or bodies | Must | [build] | `docker compose logs api` | 6 |
| M-26 | OpenTelemetry traces (ASP.NET Core, HttpClient, Npgsql, outbox deliveries) and metrics (ASP.NET Core, HttpClient, Npgsql, outbox counters and `outbox.pending`) exported nowhere by default (`none`), to the console on request and to OTLP behind the Compose profile `observability` | Should | [manual] | Jaeger UI on `127.0.0.1:16686` | 6 |
| M-27 | `GET /health` (public, database state, 503 when down), `GET /health/live`, `GET /health/ready` | Must | [build] | conformance `health` | 1, 6 |
| M-28 | Configuration only through environment variables or `appsettings.json` keys; a bad value stops start-up | Must | [review] | options validation in `BuildingBlocks` | 2-6 |
| M-29 | Non-root, read-only, no-capabilities Docker image built in two stages; Compose joins `tasksteams-net`; ports 8000, 8180, 5432 bound to 127.0.0.1; the API container holds no admin database credentials (a one-off `migrate` service does) | Must | [manual] | `docker inspect` shows the image user, `docker compose config` shows no admin string on `api` | 6 |
| M-30 | A "path to microservices" chapter section names, per module, the seam, the data to move, the events that become messages and the first extraction step | Must | [review] | chapter 06 | 6 |
| M-31 | A decision guide (monolith or microservices) with honest trade-offs and a measurement plan without invented numbers | Must | [review] | chapter 06, this TDD section 13 | 6 |
| M-32 | Every chapter has a runnable source pack (finished code, exercise starter and solution) and a lesson that shows every code line | Must | [review] | the "Run it" output of each chapter | 1-6 |

| Non-functional requirement | Target (measure it on your machine; no result is published here) |
|----------------------------|--------|
| Response time | Same target as the platform: p95 under 200 ms for read and list on the seed data. Measure with 25 requests per endpoint and record your own numbers |
| Image | Non-root user, read-only root file system, no Linux capabilities, `no-new-privileges` |
| Request limits | Body 1 MB, headers 32 KB, header timeout 15 s, page size at most 100 |
| Rate limit | 100 requests per 60 seconds per user, 30 per client address when anonymous; `/health*` exempt |
| Event delivery | At least once, ordered per module outbox; lag is a metric (`outbox.pending`), no promise about a number |
| Portability | Windows, macOS and Linux (host build) and a Linux container |

## 4. Architecture
**Diagram 1: System context.** Open [diagrams/01-system-context.drawio](diagrams/01-system-context.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net). Identical to the other backends from the outside.

How to read it:
- Blue box: the one process (`TasksTeams.Host`, port 8000). A web, mobile or desktop client sends HTTP and JSON with a bearer token.
- Yellow box: Keycloak 26.8.2 (port 8180, realm `tasksteams`) issues the tokens; the API fetches the signing keys once (OIDC discovery and JWKS) and caches them.
- Green cylinder: PostgreSQL 17 (port 5432), one database with one schema per module; the API connects with SQL over Npgsql as `tasks_app`.
- Dashed boxes are outside actors: the client and `scripts/conformance.py`.

**Diagram 2: Containers and ports.** Open [diagrams/02-containers-and-ports.drawio](diagrams/02-containers-and-ports.drawio). The API is one container, but the Compose project has four services and one optional one (section 11 lists the ports).

How to read it:
- Grey frame: the Compose project on the network `tasksteams-net`; all published ports are on `127.0.0.1`.
- `db` stores data in the volume `pg_data`; `api` reads it as `tasks_app`; `migrate` (dashed, one-off) uses the admin role `tasks_admin`, applies the migrations and exits before `api` starts.
- `api` fetches keys from `keycloak` by its service name (`keycloak:8080`); with the profile `observability` it also sends OTLP traces to `jaeger` (port 4317 inside the network, UI on 16686).

**Diagram 3: Module dependencies.** Open [diagrams/03-module-dependencies.drawio](diagrams/03-module-dependencies.drawio). It shows the only allowed arrows between the ten projects of the solution (the sequence diagram below shows one request).

How to read it:
- Blue boxes (inside the grey "Module implementations" frame): `Teams`, `Tasks`, `Identity`, `Notifications`. Yellow boxes: `Teams.Contracts`, `Tasks.Contracts`, `Identity.Contracts`. Green: `BuildingBlocks` and `SharedKernel`. Grey box: `Host`.
- Solid arrow = project reference: an implementation references its own contracts, other modules' contracts and `BuildingBlocks`; contracts reference only `SharedKernel`; `BuildingBlocks` references only `SharedKernel`; `Host` references every implementation, `BuildingBlocks` and the `Identity.Contracts` and `Teams.Contracts` it needs for `GET /v1/me` (that arrow is not drawn).
- Dashed arrow = an event delivered through the outbox, with no project reference: `TeamDeleted` from Teams to Tasks, `EntityChanged` from Teams to Notifications, `TaskAssigned` and `TaskCompleted` (and `EntityChanged`) from Tasks to Notifications.
- There is no arrow between two implementations: that is rule M-02.

One write, end to end (task assigned):

```mermaid
sequenceDiagram
    autonumber
    participant C as Client
    participant T as Tasks module
    participant DB as PostgreSQL
    participant D as Outbox dispatcher
    participant N as Notifications module
    C->>T: POST /v1/tasks/id/reassign with If-Match
    T->>T: Teams.Contracts: is the assignee a member?
    T->>DB: one transaction: UPDATE tasks.tasks, INSERT tasks.outbox_messages
    T-->>C: 200 with the new ETag
    D->>DB: SELECT ... FOR UPDATE SKIP LOCKED in schema tasks
    D->>N: handler(TaskAssigned)
    N->>DB: one transaction: INSERT processed_messages, INSERT notifications
    D->>DB: UPDATE outbox_messages SET processed_at
```

Components:

| Component | Responsibility |
|-----------|----------------|
| `SharedKernel` | Nothing but the event vocabulary: `IIntegrationEvent`, `[IntegrationEvent("name")]`, the audit event `EntityChanged`. No logic, no packages |
| `BuildingBlocks` | Technical helpers every module may use: problem details, paging, ETag, merge-patch `Optional<T>`, `LIKE` escaping, snake-case mapping, SQL migrator, outbox, inbox base class, dispatcher, idempotency. **No domain knowledge** |
| `<Module>.Contracts` | The module's public API: interfaces, records, events, policy names. Free of EF Core, Npgsql and ASP.NET |
| `<Module>` | Endpoints, `Data` (entities, `DbContext`), handlers, SQL migrations as embedded resources, `<Module>Module` entry class. All `internal` except the entry class |
| `Host` | The only project that sees all modules. Builds the pipeline (logging, errors, headers, CORS, auth, rate limit), registers modules, hosts composition endpoints (`GET /v1/me`) and health |
| `tests/ArchitectureTests` | NetArchTest and reflection rules for M-02, M-03, M-04, M-07 |

### Architecture decisions (ADR style)
| Id | Decision | Alternatives considered | Consequences |
|----|----------|-------------------------|--------------|
| ADR-01 | **Modular monolith**: one deployable, modules with enforced boundaries | Microservices from day one; a layered monolith (controllers, services, repositories); a big ball of mud | One build, one deploy, one transaction scope per module, in-process calls with no network failure modes. Costs: one release train, one runtime for all modules, scaling is all-or-nothing, discipline needed (hence the tests) |
| ADR-02 | A module is **two assemblies**: `X.Contracts` (public) and `X` (internal); the compiler enforces references, architecture tests enforce the rest | One assembly per module with namespaces only; Roslyn analyzers; a single assembly for everything | The compiler stops illegal references for free. Seven module projects instead of four; a contract change is a visible diff in one small project |
| ADR-03 | **One database, one schema per module**, no foreign keys, views or joins across schemas | Shared `public` schema (like the platform); a database per module | Ownership is visible in SQL (`\dn`). Integrity across modules becomes eventual (events) or checked by contract calls. Splitting later means moving a schema, not untangling tables. One backup, one connection pool |
| ADR-04 | **SQL migration files per module**, embedded in the assembly, applied at start by a small migrator with the admin role; history in schema `migrations` | EF Core migrations; Flyway or DbUp; init scripts only (platform style) | No tooling is needed to author them (no `dotnet ef`); every module versions independently. The app needs admin credentials at start: in production run the migrator as a separate job (documented in chapter 06) |
| ADR-05 | **Transactional outbox, one table per module schema**, delivered by an in-process `BackgroundService` | Call other modules directly; MediatR notifications (lost on crash); a broker now (RabbitMQ, Kafka) | A crash cannot lose or invent an event: state and event commit together. Delivery is at least once and eventually consistent. Swapping the dispatcher for a broker publisher is the first microservice step |
| ADR-06 | **Idempotent consumers with an inbox table** (`processed_messages`, key `(message_id, handler)`) written in the same transaction as the handler's effect | Assume exactly-once; dedupe in memory | Redelivery after a crash or a failed sibling handler is safe. One more table per consuming module |
| ADR-07 | **Audit by events**: every write publishes `EntityChanged`; the Notifications module stores it. `GET /v1/audit-log` calls `IOutboxDrain` first for read-your-writes | Cross-schema triggers; each module keeps its own audit table and the endpoint merges them; accept eventual consistency in the API | One audit model, no cross-schema access. The audit endpoint is a rare read that may do a little work; the drain disappears in a microservice (clients then see eventual consistency) |
| ADR-08 | **Synchronous queries go through contract interfaces** (`ITeamsApi.GetAccessAsync`, `IIdentityApi.GetUsersAsync`) | Duplicate data into each module through events (read models); share entities | Simple and strongly consistent inside one process. Each call is a future network call: chapter 06 lists them and the traces show them |
| ADR-09 | **Composition at the edge**: `GET /v1/me` lives in the Host and combines `IIdentityApi` and `ITeamsApi` | Put it in Identity and let Identity reference Teams | Keeps Identity at the bottom of the dependency graph. In microservices the Host becomes a gateway or BFF |
| ADR-10 | **FastEndpoints**, one class per operation; endpoints, their request and response records and everything else are `internal`, found by assembly scanning (`AddFastEndpoints(o => o.Assemblies = ...)`) | Controllers; Minimal APIs; public endpoints | Same style as backend-dotnet. An `internal` endpoint can take `internal` services in its constructor (a `public` one cannot: compiler error CS0051). FastEndpoints finds `internal` endpoint classes by reflection when `options.Assemblies` lists the module assembly (chapters 1 to 6 run with all endpoints `internal`). If a module contributes no routes, its assembly is missing from that list |
| ADR-11 | **No stored functions**: optimistic concurrency with the `version` column as EF concurrency token, rules in C# | Keep `complete_task` and `reassign_task` in SQL | `reassign_task` needs Teams data. C# plus one contract call keeps the rule in the module that owns tasks |
| ADR-12 | **`EntityChanged` is a published language in `SharedKernel`** (one generic audit event) | One audit event per entity type in each module's contracts | One handler, one table. Cost: a shared type every publisher knows. Domain events (`TaskAssigned`) stay in the owner's contracts |
| ADR-13 | **Dev sign-in stand-in** (`Auth__Mode=Dev`, header `X-Dev-User`) in chapters 2 and 3 only, refused outside the `Development` environment | Real Keycloak from chapter 1; a fake token | Chapters 2 and 3 can run before identity is taught. The guard makes accidental use in a container impossible |
| ADR-14 | **OpenTelemetry**, exporter off by default, console exporter for learning, OTLP exporter when `Telemetry__Exporter=otlp`, collector (Jaeger 2.23.0) in the Compose profile `observability` | Vendor agent; logs only | Vendor-neutral; the same code reports to any OTLP backend. One more optional container |
| ADR-15 | **In-memory rate limiter** (same as backend-dotnet) | `AddRateLimiter`; a shared store | Per instance; a second instance needs a shared store (listed as a risk) |

## 5. Domain and data model
The columns, types and constraints of every table are the platform's ([platform TDD section 5](../platform/TDD.md)); this section lists what moves where.

### Data ownership
| Schema | Owner module | Tables | Read by others? | How others get the data |
|--------|--------------|--------|-----------------|-------------------------|
| `identity` | Identity | `users` | No | `IIdentityApi.GetUsersAsync`, `GetProfileAsync`, `ExistsAsync` |
| `teams` | Teams | `teams`, `team_members`, `outbox_messages`, `idempotency_keys` | No | `ITeamsApi.GetAccessAsync`, `GetTeamsOfUserAsync`; event `TeamDeleted` |
| `tasks` | Tasks | `projects`, `tasks`, `comments`, `outbox_messages`, `idempotency_keys`, `processed_messages` | No | events `TaskAssigned`, `TaskCompleted`; HTTP |
| `notifications` | Notifications | `notifications`, `audit_log`, `processed_messages` | No | HTTP `GET /v1/audit-log` only |
| `migrations` | BuildingBlocks (admin only) | `history` | No | none; `tasks_app` has no rights |

What the platform enforced with a foreign key is now a rule:

| Platform foreign key | Now |
|----------------------|-----|
| `teams.created_by`, `projects.created_by`, `tasks.created_by`, `comments.author_id` to `users` | plain `uuid` columns; the caller is authenticated, the id comes from the token |
| `team_members.user_id` to `users` | `PutMemberEndpoint` asks `IIdentityApi.ExistsAsync` (404 for an unknown user) |
| `tasks.assignee_id` to `users`, and the team-membership check in `reassign_task` | `TaskAccess.EnsureAssigneeAsync` asks `ITeamsApi.GetAccessAsync` (422 if not a member) |
| `projects.team_id` to `teams` (cascade) | plain `uuid`; `TeamDeleted` makes Tasks delete the projects |
| `team_members` to `teams` and `tasks` to `projects` and `comments` to `tasks` | still foreign keys with cascade: same schema, same owner |

**Diagram 4: Data ownership.** Open [diagrams/04-data-ownership.drawio](diagrams/04-data-ownership.drawio).

How to read it:
- Each grey frame is one PostgreSQL schema and names its owner module: `teams`, `tasks`, `notifications`, `identity`, and `migrations` (admin role only).
- Blue boxes are domain tables; yellow boxes are the technical tables of the messaging pattern (`outbox_messages`, `idempotency_keys`, `processed_messages` = the inbox).
- Solid arrows with "FK cascade" are the only foreign keys left: inside one schema (`team_members` to `teams`, `tasks` to `projects`, `comments` to `tasks`).
- Dashed arrows are events from an outbox table to the inbox of the consuming module (`TeamDeleted`, `EntityChanged`, task events). No arrow, join or foreign key crosses a schema.

**Triggers kept per schema:** `bump_version` (teams, projects, tasks; only on a real change), `set_updated_at` (users, teams, projects, tasks), `sync_completed_at` (tasks). Each schema has its own copy of the function it needs. The audit trigger is gone (ADR-07).
**Migration strategy:** `V001_init.sql` per module; later changes are `V002_*.sql` and so on, never edited after release. The seed (`Seed.*.sql`, only when `Database__Seed=true`) uses the same ids as the platform seed and the Keycloak realm, one file per module.
**Roles:** `tasks_admin` (the Compose superuser) runs migrations; `tasks_app` runs the API. Created by `db/init/01-roles.sql` on a fresh volume.

## 6. API design
The contract is the platform's [openapi.yaml](source/phase-6-ship/06-observability-and-ship/code/openapi.yaml) (byte-identical copy); the table in the [platform TDD section 6](../platform/TDD.md) lists method, path, access and statuses. This table adds the owner module.

| Operations | Module | Notes |
|------------|--------|-------|
| `GET /health`, `/health/live`, `/health/ready` | Host | `/health` is the contract's; the other two are for the container |
| `GET /v1/me` | Host (composition) | `IIdentityApi.GetProfileAsync` plus `ITeamsApi.GetTeamsOfUserAsync` |
| `GET /v1/users` | Identity | prefix search on `username` and `display_name` |
| Teams (5) and members (3) | Teams | access levels checked in `TeamGuard` |
| Projects (5), tasks (7), comments (3) | Tasks | access through `TaskAccess` which calls `ITeamsApi` |
| `GET /v1/audit-log` | Notifications | drains the outbox first (M-24) |

Policies (owned by Identity, names in `Identity.Contracts`): `Read` = scope `tasks:read`; `Write` = `tasks:write`; `AdminWrite` = `tasks:write` and role `admin`; `AdminOnly` = `tasks:admin` and role `admin`. Team level (`member`, `lead`) is decided by `TeamAccessInfo.Decide` in `Teams.Contracts` (one rule, used by Teams and Tasks): not found or not a member and not admin gives 404, lead-only without being lead or admin gives 403.

**Error mapping** is the one of backend-dotnet minus the stored-function codes: `DbUpdateConcurrencyException` gives 412; unique violation 409; foreign key violation 422; check violation 422; a body over 1 MB gives 413 `payload-too-large`; unknown fields and unreadable values give 400 with `errors[].pointer`.

### Event catalog
| Event name | CLR type (assembly) | Published by | Consumed by | Payload | Delivery effect |
|------------|--------------------|--------------|-------------|---------|-----------------|
| `audit.entity-changed.v1` | `EntityChanged` (SharedKernel) | Teams, Tasks | Notifications (`EntityChangedHandler`) | `entityType`, `entityId`, `action` (`create`, `update`, `delete`), `actorId`, `details` (JSON) | one `audit_log` row |
| `teams.team-deleted.v1` | `TeamDeleted` (Teams.Contracts) | Teams | Tasks (`TeamDeletedHandler`) | `teamId`, `actorId` | projects of the team (and tasks, comments by cascade) deleted |
| `tasks.task-assigned.v1` | `TaskAssigned` (Tasks.Contracts) | Tasks | Notifications (`TaskAssignedHandler`) | `taskId`, `title`, `projectId`, `teamId`, `assigneeId`, `previousAssigneeId`, `actorId` | notification for the assignee (not when the actor assigns themselves) |
| `tasks.task-completed.v1` | `TaskCompleted` (Tasks.Contracts) | Tasks | Notifications (`TaskCompletedHandler`) | `taskId`, `title`, `projectId`, `teamId`, `completedBy`, `createdBy`, `assigneeId` | notification for the task creator (not when they completed it) |

Rules: event names are lower-case, dot-separated, end in `.vN`; a new field is additive in the same version; removing or renaming a field creates `.v2` and both are delivered for a transition. Events carry ids and the facts needed to act, never entities. Ordering is guaranteed only within one module's outbox (by `seq`).

## 7. Identity and security design
Token validation, roles, scopes, CORS and the OWASP table are those of [backend-dotnet TDD section 7](../backend-dotnet/TDD.md), restructured: `Identity` owns JWT setup, `ICurrentUser`, policies and the 401/403 problem writers; the Host owns the pipeline order, rate limiter, security headers and CORS.

Configuration names are **exactly** those of the other backends:

| Setting | Value (local) |
|---------|---------------|
| `Auth__Issuer` | `http://localhost:8180/realms/tasksteams` |
| `Auth__MetadataAddress` | `http://127.0.0.1:8180/realms/tasksteams/.well-known/openid-configuration` (host run) or `http://keycloak:8080/realms/tasksteams/.well-known/openid-configuration` (Compose) |
| `Auth__Audience` | `tasks-api` |
| `Auth__RequireHttpsMetadata` | `false` locally only |
| Role claim | `realm_access.roles` (`admin`, `member`) |
| Scope claim | `scope`, space separated (`tasks:read`, `tasks:write`, `tasks:admin`) |
| User id | `sub`, equal to `identity.users.id` |

```mermaid
sequenceDiagram
    autonumber
    participant C as Client
    participant H as Host pipeline
    participant I as Identity module
    participant K as Keycloak
    participant E as Endpoint (Teams or Tasks)
    participant TA as ITeamsApi
    C->>H: request with Authorization Bearer
    H->>I: JwtBearer validates signature, iss, aud, exp (keys cached from K)
    H->>I: policy: scope and role present?
    H->>I: provisioning: users row exists?
    H->>E: handler runs with ICurrentUser
    E->>TA: GetAccessAsync(teamId, userId)
    TA-->>E: exists, role
    E-->>C: 200, 401, 403 or 404
```

Security rules that are specific to a modular monolith:
- Authorization is **never** delegated to a module's caller: every endpoint of every module calls its own guard. A module trusts only `ICurrentUser`, never ids from a body.
- A contract call returns **facts** (`TeamAccessInfo`), not a decision the caller must trust blindly; the decision rule (`Decide`) is shared code in the contract.
- The `Dev` stand-in is a hard failure outside `Development`.
- `tasks_app` cannot change the schema, cannot touch `migrations`, cannot update or delete audit rows.

Threat model summary. **Assets:** identities and tokens, tasks and comments, the audit trail, the outbox (it holds copies of data). **Entry points:** port 8000, the database credentials in the environment (two sets: admin for migrations, app for runtime), the Keycloak address. **Threats and answers:**

| Threat | Answer |
|--------|--------|
| A module reads another module's tables (boundary erosion) | Separate schemas, separate `DbContext` types, no shared entities, architecture tests, SQL scan test (M-07) |
| Privilege escalation through a contract call (a module passes a forged user id) | `ICurrentUser` comes from the validated token; contract methods that take a user id are only called with it |
| Stolen or replayed token | Short lifetime, audience check, RS256 only |
| Lost update | Strong ETag and the concurrency token in the `UPDATE` |
| Duplicate create on retry | Idempotency keys inside the create transaction |
| Poison event blocks the outbox | Per-message attempts, exponential backoff, dead-letter state, log line; other messages continue |
| Duplicate delivery | Inbox table, idempotent handlers |
| Event payload leaks personal data into logs | The dispatcher logs event name and id only; `last_error` stores the exception type and a trimmed message |
| Admin credentials in the app container | Two connection strings; the `Migrations` one is empty in production images where migration runs as a job |
| Notification sender used for SSRF | Webhook URL comes from configuration only, never from a request or an event |
| Information leak through errors | Neutral 500, no stack traces |

OWASP API Security Top 10 (2023): mapped exactly as in backend-dotnet TDD section 7; the module-specific additions are API1 (guards in every module, 404 for strangers), API5 (policies in `Identity.Contracts`, used by all endpoints), API8 (two database roles, dev stand-in guard, non-root container).

## 8. Project structure
```text
capstones/backend-monolith/
  README.md  TDD.md  GLOSSARY.md  VERSIONS.md  CONTRACT-NOTES.md
  diagrams/NN-name.drawio                             five draw.io diagrams
  tutorials/phase-N-slug/NN-slug.md                   six chapters
  source/phase-N-slug/PACK-README.md
  source/phase-N-slug/NN-slug/{code, exercise/{starter,solution}, verify.json}
  source/phase-6-ship/06-observability-and-ship/code/ (the finished project)
    global.json  Directory.Build.props  Directory.Packages.props  TasksTeams.slnx
    Dockerfile  docker-compose.yml  .env.example  .dockerignore  .gitignore
    openapi.yaml  keycloak/  db/init/01-roles.sql  scripts/{conformance.py, call.py, show_token.py}  requests/
    src/
      SharedKernel/                    event vocabulary
      BuildingBlocks/                  Problems, Http, Data, Messaging
      Identity.Contracts/  Identity/   Data, Endpoints, Security, Migrations, Seed
      Teams.Contracts/     Teams/      Data, Endpoints, Migrations, Seed
      Tasks.Contracts/     Tasks/      Data, Endpoints, Handlers, Migrations, Seed
      Notifications/                   Data, Endpoints, Handlers, Sending, Migrations
      Host/                            Program.cs, Endpoints, Middleware, Observability
    tests/ArchitectureTests/
```
Layering rule: `Host` may reference every module; a module implementation references only the allowed assemblies of section 4; `Contracts` reference `SharedKernel` only; `BuildingBlocks` references `SharedKernel` only. Namespace = assembly name (`TasksTeams.Teams`, `TasksTeams.Teams.Data`, `TasksTeams.Teams.Endpoints`, `TasksTeams.Teams.Contracts`). Naming: endpoint classes `<Verb><Thing>Endpoint`, requests `<Verb><Thing>Request`, validators `<Verb><Thing>Validator`, in the same file. JSON `camelCase`, columns `snake_case`.

### Configuration reference
| Variable (environment or `appsettings.json` key) | Default | Meaning |
|--------------------------------------------------|---------|---------|
| `Urls` | `http://127.0.0.1:8000` (container `http://0.0.0.0:8000`) | Where Kestrel listens |
| `ConnectionStrings__App` | `Host=127.0.0.1;Port=5432;Database=tasksteams;Username=tasks_app;Password=tasks_app_local_only;Timeout=5` | Runtime database user |
| `ConnectionStrings__Migrations` | `Host=127.0.0.1;Port=5432;Database=tasksteams;Username=tasks_admin;Password=tasks_admin_local_only;Timeout=5` | Admin user used only by the migrator |
| `Database__RunMigrations`, `Database__Seed` | `true`, `true` locally | Apply migrations at start; apply demo data |
| `Auth__Mode` | `Jwt` (`Dev` only in chapters 2 and 3) | Authentication scheme |
| `Auth__Issuer`, `Auth__MetadataAddress`, `Auth__Audience`, `Auth__RequireHttpsMetadata` | see section 7 | Token validation |
| `RateLimit__AuthenticatedLimit`, `AnonymousLimit`, `WindowSeconds` | 100, 30, 60 | Rate limits |
| `Cors__Origins__0`, `__1` | `http://localhost:4200`, `http://localhost:5173` | Allowed browser origins |
| `Outbox__PollMilliseconds`, `BatchSize`, `MaxAttempts` | 500, 20, 5 | Dispatcher |
| `Notifications__Sender` | `Log` | Sender implementation |
| `Telemetry__Exporter`, `Telemetry__OtlpEndpoint` | `none`, empty | `none`, `console` or `otlp` |
| `API_PORT`, `TASKS_APP_PASSWORD` (Compose `.env`) | `8000`, `tasks_app_local_only` | Published port and database password |

## 9. Delivery plan (phases)
Everything is in one zip, `packs/backend-monolith.zip`; unzip it once and open the phase folder.

| Phase | Title | Chapter | Requirement ids | Exit check | Pack folder (in the zip) |
|-------|-------|---------|-----------------|---------------------------------|------|
| 1 | Skeleton | 01 Skeleton and module layout with architecture tests | M-01 to M-04, M-14, M-27 | `dotnet test` passes 7 architecture tests; `GET /health` answers `{"status":"ok","version":"1.0.0"}` | `backend-monolith/phase-1-skeleton/` |
| 2 | Teams | 02 Teams module and data ownership | M-05 (part), M-06 to M-10, M-12, M-13, M-17, M-19, M-28 | `curl` with `X-Dev-User` creates a team; `psql` lists the schemas `identity`, `teams` and `migrations` (`tasks` and `notifications` follow in chapters 3 and 5) | `backend-monolith/phase-2-teams/` |
| 3 | Tasks | 03 Tasks module: ETag, cursors, problem details | M-11 to M-14, M-19 | conformance 14 passed, 4 failed (no `me` headers, no 401, no 403, no audit) | `backend-monolith/phase-3-tasks/` |
| 4 | Identity | 04 Identity and authorization | M-15 to M-18 | conformance 16 passed, 2 failed (`403 for member on admin route` and `audit log` need the audit endpoint of chapter 5) | `backend-monolith/phase-4-identity/` |
| 5 | Events | 05 Events, outbox and the Notifications module | M-20 to M-24 | conformance `18 passed, 0 failed` (host run) | `backend-monolith/phase-5-events/` |
| 6 | Ship | 06 Observability, Docker, conformance and the path to microservices | M-25 to M-31 | `docker compose -p monolith up -d --build --wait`, then `18 passed, 0 failed` | `backend-monolith/phase-6-ship/` |

Each pack holds the whole project at the end of its phase, so a learner may start at any phase.

## 10. Verification
Every chapter ends with a "Run it" step whose expected output is the acceptance check. All of them use the stack with the Compose project name `monolith` and the host ports 5432, 8180 and 8000, one capstone at a time, and end with `docker compose -p monolith down -v --remove-orphans`.

| Chapter | What the learner runs and sees |
|---------|--------------------------------|
| 1 | `dotnet build` (0 errors), `dotnet test` (7 architecture tests pass), `dotnet run --project src/Host`, `GET /health`, the problem-details answer for an unknown route |
| 2 | Postgres and Keycloak in Docker, the Host with `Auth__Mode=Dev`, the schemas `identity`, `migrations`, `teams` in `psql`, a team created with `curl.exe`, `permission denied` for DDL as `tasks_app`, `dotnet test` (adds the SQL scan tests) |
| 3 | the same stack, conformance `14 passed, 4 failed` (no `me` headers, no 401, no 403, no audit) |
| 4 | real tokens, conformance `16 passed, 2 failed` (`403 for member on admin route` and `audit log` need the audit endpoint of chapter 5), a garbage token gives 401, bob gets 403 on team creation |
| 5 | conformance `18 passed, 0 failed`; `psql` shows rows in `notifications.notifications` and `tasks.outbox_messages.processed_at` set |
| 6 | `docker compose -p monolith up -d --build --wait`, conformance `18 passed, 0 failed`, the container user is `app` (uid 1654), no admin connection string in the `api` container, Jaeger starts with the profile `observability` |

A backend is conformant when chapter 6 prints `18 passed, 0 failed`; [CONTRACT-NOTES.md](CONTRACT-NOTES.md) explains each check that fails in the earlier chapters.

## 11. Deployment and operations
| Item | Value |
|------|-------|
| Compose | one `docker-compose.yml`: `db`, `keycloak`, `migrate` (one-off, holds the admin credentials), `api`; profile `observability` adds `jaeger`; project name chosen by `-p` |
| Ports | `127.0.0.1:8000` API, `127.0.0.1:8180` Keycloak, `127.0.0.1:5432` Postgres, `127.0.0.1:16686` Jaeger UI (profile only; OTLP stays inside the Compose network) |
| Network | `tasksteams-net`, shared with the platform services |
| Health | `GET /health` (database), `/health/live` (process), `/health/ready` (database and migrations done) |
| Logs | JSON lines, one per request, plus events: `Delivered`, `Handler failed`, `dead-lettered` |
| Backup | `docker compose -p monolith exec -T db pg_dump -U tasks_admin -f /tmp/backup.sql tasksteams`, then `docker compose -p monolith cp db:/tmp/backup.sql backup.sql` (one backup covers every module; do not use `>` in Windows PowerShell 5.1, it writes UTF-16) |
| Migrations in production | run the Host image once with the argument `--migrate-only` and the admin connection (Compose service `migrate`), then start the API with `Database__RunMigrations=false` and no admin string |

## 12. Risks, open questions, decisions
| Risk or question | Impact | Mitigation / decision |
|------------------|--------|-----------------------|
| A package API changes in a newer release | A build fails on a fresh restore | Versions are pinned in `Directory.Packages.props` (see [VERSIONS.md](VERSIONS.md)); stay on the pinned versions |
| The in-process outbox hides the cost of eventual consistency from learners | They may think events are "free" | Chapter 05 shows the failure modes (retry, dead letter, duplicates); the audit drain is named a workaround |
| Boundary rules decay when nobody runs the tests | The monolith drifts into a big ball | The tests are part of the build in CI; the measurement plan tracks coupling |
| Shared `EntityChanged` couples all publishers to one shape | A change touches every publisher | Versioned event name; additive changes only |
| `tasks_app` passwords and the admin connection in one container | Admin credentials exposed to the app process | Separate migration job in production; documented |
| In-memory rate limiter per instance | Several instances each count separately | Same as backend-dotnet: shared store when scaling out |
| Contract calls are synchronous | A slow module slows its callers | Traces show them; they are the first candidates for caching or events |
| `GET /v1/me` lives in the Host | After an extraction the composition has to move to a gateway | Decision: ADR-09; chapter 06 discusses both |

## 13. Path to microservices and the decision guide
Full text with the diagram and exercises: chapter 06. Summary:

**Diagram 5: Extraction before and after.** Open [diagrams/05-extraction-before-after.drawio](diagrams/05-extraction-before-after.drawio). Left frame: the monolith (the `Host` calls the modules; `Tasks` asks `ITeamsApi` in process; Teams and Tasks send outbox events to Notifications, dashed). Right frame: the same system after extracting Teams and Notifications (a gateway replaces the `Host`; `ITeamsApi` becomes an HTTP call; events travel through a broker; each extracted service owns a database, green).

| Module | Seam today | Data to move | Events that become messages | First extraction step |
|--------|-----------|--------------|-----------------------------|----------------------|
| Notifications | no inbound calls, consumes events only | schema `notifications` | consumes `EntityChanged`, `TaskAssigned`, `TaskCompleted` | swap the dispatcher for a broker publisher and run Notifications as a consumer: **easiest first cut** |
| Identity | `IIdentityApi` (3 query methods) used by Teams, Tasks, Host | schema `identity` | none today (could publish `UserProvisioned`) | keep Keycloak as the real owner; the service becomes a cache of profiles |
| Teams | `ITeamsApi` (2 query methods) used by Tasks and Host | schema `teams` | `TeamDeleted`, `EntityChanged` | replace the in-process call by HTTP or gRPC; add caching for `GetAccessAsync` |
| Tasks | endpoints plus consumer of `TeamDeleted` | schema `tasks` | `TaskAssigned`, `TaskCompleted`, `EntityChanged` | last: it calls Teams on almost every request |

Decision guide (honest): choose the monolith when one team owns the product, deployments are not blocked by other teams, the domain is still moving, you cannot yet afford the operations load (tracing, contracts versioning, per-service CI, data consistency across services) and one database transaction per module is worth more than independent scaling. Consider extraction when a module has a **different scaling profile**, a **different release cadence or owner**, a **different failure-isolation need**, or when the build or test time of the whole solution measurably slows the team. Never extract because the monolith "feels old".

**Measurement plan (what to measure; no numbers are given because none were measured):**
| Question | Measure | Where |
|----------|---------|-------|
| Is the build too slow? | clean build time, incremental build time, test time, per project; trend per month | CI logs, `dotnet build -v:diag` summary |
| Do modules block each other's releases? | deployment frequency, lead time for changes, change failure rate (the DORA four keys), count of releases that contain changes of two or more modules | CI, git tags |
| Is coupling creeping in? | number of project references per module; number of contract methods per module; files of two modules changed in the same commit (change coupling); architecture test failures per month | `git log --name-only`, test reports |
| Which calls would become network calls? | contract calls per request (count spans), p95 latency of each contract method | OpenTelemetry traces and metrics |
| Is event delivery healthy? | `outbox.pending` (age of the oldest unprocessed message), handler failures, dead-lettered messages | metrics and `outbox_messages` |
| Does one module need its own scaling? | CPU, memory and request rate per endpoint group; database time per schema | metrics, `pg_stat_statements` per schema |
| Is the team the bottleneck? | number of people touching each module per quarter | git |

Set thresholds yourself after a baseline; write the decision and the numbers in an ADR.

## 14. References
- ASP.NET Core fundamentals and middleware: https://learn.microsoft.com/aspnet/core/fundamentals/
- ASP.NET Core authentication with JWT bearer: https://learn.microsoft.com/aspnet/core/security/authentication/
- Hosted services (`BackgroundService`): https://learn.microsoft.com/aspnet/core/fundamentals/host/hosted-services
- EF Core multiple `DbContext` types and default schema: https://learn.microsoft.com/ef/core/modeling/entity-types#table-schema
- EF Core concurrency tokens: https://learn.microsoft.com/ef/core/saving/concurrency
- Npgsql: https://www.npgsql.org/doc/ and the EF Core provider https://www.npgsql.org/efcore/
- PostgreSQL `SELECT ... FOR UPDATE SKIP LOCKED`: https://www.postgresql.org/docs/17/sql-select.html#SQL-FOR-UPDATE-SHARE
- NetArchTest: https://github.com/BenMorris/NetArchTest
- OpenTelemetry .NET: https://opentelemetry.io/docs/languages/dotnet/ and Npgsql tracing https://www.npgsql.org/doc/diagnostics/tracing.html
- Transactional outbox pattern: https://microservices.io/patterns/data/transactional-outbox.html
- FastEndpoints: https://fast-endpoints.com/docs/get-started
- RFC 9457 Problem Details, RFC 9110 (ETag, If-Match), RFC 7396 (JSON Merge Patch), RFC 6585 (428, 429): https://www.rfc-editor.org/
- OWASP API Security Top 10 2023: https://owasp.org/API-Security/editions/2023/en/0x11-t10/
- Platform contract: [../platform/TDD.md](../platform/TDD.md); the single-project version: [../backend-dotnet/TDD.md](../backend-dotnet/TDD.md); the split version: [../backend-microservices/README.md](../backend-microservices/README.md)

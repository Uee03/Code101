# Backend modular monolith: the Tasks and Teams API as one process with strict modules

This capstone implements the whole [platform contract](../platform/README.md) as **one ASP.NET Core 11 process made of four strictly separated modules** (`Identity`, `Teams`, `Tasks`, `Notifications`), **one PostgreSQL database with one schema per module**, and **in-process events with a transactional outbox**. It is built to be the clear "before" of the microservices capstone: the same language, the same 27 operations, the same domain, the same Keycloak realm and the same conformance script. What changes is where the boundaries are and what enforces them.

> **Status: written (not run).** No chapter, build, test, container or script of this capstone has been executed. Every lesson carries the "Draft: written but not yet run" notice and `verified: not yet run`. It claims the contract only after someone runs `python scripts/conformance.py` and sees `18 passed, 0 failed` (predicted for chapter 5 on the host and chapter 6 in Docker). The first-run checklist and the known risks are in [_STATE.md](_STATE.md).

| Part | Where |
|------|-------|
| Design: requirements `M-01` to `M-32`, ADRs, data ownership, event catalog, threats, phases | [TDD.md](TDD.md) |
| Where this backend differs from the other four (audit, cascade, stored functions) | [CONTRACT-NOTES.md](CONTRACT-NOTES.md) |
| Pinned versions and where they were read | [VERSIONS.md](VERSIONS.md) |
| Terms | [GLOSSARY.md](GLOSSARY.md) |
| Plan and progress for authors | [_BRIEF.md](_BRIEF.md), [_STATE.md](_STATE.md) |

## Recommended before you start (advice, not a gate)
- The single-project version of the same API: [backend-dotnet](../backend-dotnet/README.md) (read its chapters 2 and 3: this capstone is a restructuring of that code).
- The platform contract: [platform](../platform/README.md) (OpenAPI, Keycloak realm, conformance script).
- [C# 301 clean architecture and vertical slices](../../tutorials/csharp/301-super-hero-to-legendary/phase-1-architecture/01-clean-architecture-and-vertical-slices.md), [C# 301 background services, outbox and sagas](../../tutorials/csharp/301-super-hero-to-legendary/phase-3-resilience-and-messaging/07-background-services-outbox-and-sagas.md), [C# 301 observability with OpenTelemetry](../../tutorials/csharp/301-super-hero-to-legendary/phase-3-resilience-and-messaging/08-observability-with-opentelemetry.md), [C# 301 modular monolith to microservices](../../tutorials/csharp/301-super-hero-to-legendary/phase-4-production/09-modular-monolith-to-microservices.md).
- [Architecture 301 events, outbox and saga](../../tutorials/architecture/301-super-hero-to-legendary/phase-1-scale/03-events-outbox-saga.md) and [monolith to microservices](../../tutorials/architecture/301-super-hero-to-legendary/phase-3-evolution/07-monolith-to-microservices.md).
- [Patterns 301 repository and unit of work](../../tutorials/patterns/301-super-hero-to-legendary/phase-1-application-patterns/02-repository-and-unit-of-work.md), [specification and query object](../../tutorials/patterns/301-super-hero-to-legendary/phase-1-application-patterns/03-specification-and-query-object.md), [CQRS and the mediator](../../tutorials/patterns/301-super-hero-to-legendary/phase-1-application-patterns/04-cqrs-and-the-mediator.md).

## Chapters
Times are first-timer estimates for reading, typing and running (not measured). Packs are zips published in the repository `packs/` folder (built by `python scripts/build_packs.py backend-monolith`, not yet built); each pack holds the whole project at the end of its phase, so you may start at any phase.

| Phase | Chapter | What you build | Time | Pack |
|-------|---------|----------------|------|------|
| 1 | [01 Skeleton and module layout with architecture tests](tutorials/phase-1-skeleton/01-skeleton-and-modules.md) | ten projects, contracts before logic, problem details, seven architecture tests, `/health` | 90 min | `backend-monolith-phase-1-skeleton.zip` |
| 2 | [02 Teams module and data ownership](tutorials/phase-2-teams/02-teams-and-data-ownership.md) | schema per module, SQL migrator, Teams (8 endpoints), Identity data, dev sign-in, outbox write side, data tests | 150 min | `backend-monolith-phase-2-teams.zip` |
| 3 | [03 Tasks module: ETag, cursors and problem details](tutorials/phase-3-tasks/03-tasks-module.md) | projects, tasks, comments (15 endpoints), concurrency token, merge patch, keyset paging, idempotency | 150 min | `backend-monolith-phase-3-tasks.zip` |
| 4 | [04 Identity and authorization](tutorials/phase-4-identity/04-identity-and-authorization.md) | Keycloak JWT, policies, provisioning, rate limits, headers, CORS | 120 min | `backend-monolith-phase-4-identity.zip` |
| 5 | [05 Events, outbox and the Notifications module](tutorials/phase-5-events/05-events-and-notifications.md) | dispatcher, inbox, audit trail, notifications, pluggable sender | 150 min | `backend-monolith-phase-5-events.zip` |
| 6 | [06 Observability, Docker, conformance and the path to microservices](tutorials/phase-6-ship/06-observability-and-ship.md) | logs, OpenTelemetry, health, image, Compose, extraction guide, decision guide | 120 min | `backend-monolith-phase-6-ship.zip` |

About 13 hours in total. Predicted conformance (derived by reading the code against the script; not run): chapter 3 `14 passed, 4 failed`, chapter 4 `16 passed, 2 failed`, chapters 5 and 6 `18 passed, 0 failed`.

## System diagram

```mermaid
flowchart LR
    CLIENT["Web, mobile or desktop client<br/>bearer token"] -->|"HTTP + JSON, port 8000"| HOST
    subgraph PROC["One process: TasksTeams.Host (ASP.NET Core 11)"]
        HOST["Host<br/>pipeline, GET /v1/me, health"]
        subgraph MODS["Four modules (internal types, one public entry class each)"]
            ID["Identity"]
            TM["Teams"]
            TK["Tasks"]
            NT["Notifications"]
        end
        BUS["Outbox tables and dispatcher<br/>(in-process events)"]
        HOST --> ID
        HOST --> TM
        HOST --> TK
        HOST --> NT
        TM --> BUS
        TK --> BUS
        BUS --> NT
        BUS --> TK
    end
    KC["Keycloak 26.8.2<br/>port 8180, realm tasksteams"]
    PG[("PostgreSQL 17, port 5432<br/>schemas identity, teams, tasks, notifications")]
    HOST -->|"JWKS keys, cached"| KC
    MODS -->|"SQL as tasks_app, own schema only"| PG
    CON["scripts/conformance.py<br/>18 checks"] -.->|"black-box"| HOST
```

## How to run the finished project
You need Docker (Linux containers), Python 3.10+ and, only for the host run and the tests, the .NET SDK 11.0.100 or newer. Host ports **5432**, **8180** and **8000** must be free (one backend at a time; this is the same set of ports as every other capstone of the family).

1. Take the finished project: unzip `backend-monolith-phase-6-ship.zip` and open `06-observability-and-ship/code` (in the repository: `source/phase-6-ship/06-observability-and-ship/code`). It already contains the platform files (`keycloak/`, `openapi.yaml`, `scripts/conformance.py`), copied unchanged.
2. Create the local environment file (fake values only):
   ```powershell
   Copy-Item .env.example .env
   ```
   On macOS and Linux: `cp .env.example .env`.
3. Build the image and start Postgres, Keycloak, the migration job and the API:
   ```powershell
   docker compose -p monolith up -d --build --wait
   ```
4. Check it:
   ```powershell
   python scripts/conformance.py
   ```
   Expected last line (predicted, not run): `18 passed, 0 failed`.
5. Look around: `python scripts/call.py --as alice GET /v1/teams`; logs: `docker compose -p monolith logs -f api`; traces: set `TELEMETRY_EXPORTER=otlp` in `.env` and start with `--profile observability`, then open `http://127.0.0.1:16686`.
6. Stop and remove everything, including the database volume:
   ```powershell
   docker compose -p monolith down -v --remove-orphans
   docker image rm code101/tasksteams-backend-monolith:1.0
   ```
To run the API on the host (chapters 2 to 5): `docker compose -p monolith up -d --wait db keycloak`, then `dotnet run --project src/Host`. To run the architecture tests: `dotnet test`.

## Pairing with the clients
The contract is identical, so every client works with this backend unchanged: keep `API_BASE_URL=http://localhost:8000`.

| Client | Works with this backend? | Notes |
|--------|:------------------------:|-------|
| [Angular](../web-angular/README.md) (web) | yes | realm client `tasks-web`, origin `http://localhost:4200` |
| [React](../web-react/README.md) (web) | yes | realm client `tasks-web`, origin `http://localhost:5173` |
| [Flutter](../mobile-flutter/README.md) (mobile) | yes | realm client `tasks-mobile`; emulator needs `adb reverse` for 8000 and 8180 |
| [Kotlin + Compose](../mobile-kotlin/README.md) (mobile) | yes | same as Flutter |
| [Desktop C](../desktop-c/README.md) and [C++](../desktop-cpp/README.md) | yes | any backend that passes the conformance script |
One caveat for every client: after a write, `GET /v1/audit-log` is complete only because this backend drains pending events before it answers. Clients must not assume the audit trail is instantly consistent with every backend (see [CONTRACT-NOTES.md](CONTRACT-NOTES.md)).

## Choose: monolith or microservices?
| You want | Choose |
|----------|--------|
| to learn modular design, data ownership and events with one thing to run, one transaction scope per module and a debugger that steps through everything | **this capstone** (the monolith) |
| to learn what changes when the same boundaries become network calls: service discovery, broker, eventual consistency, per-service data, distributed tracing | [backend-microservices](../backend-microservices/README.md) |
| both, in the best order | do this one first: its contracts, events and schemas are the seams the microservices capstone cuts along; then read chapter 06 here ("the path to microservices") and open the sibling |
Honest trade-offs: a monolith is simpler to build, test, deploy and debug and has no network failure between modules; it scales and releases as one unit and relies on discipline (here: tests) to keep its modules apart. Microservices buy independent scaling, deployment and failure isolation, and charge for them in operations, consistency and complexity. Chapter 06 gives a decision guide and a measurement plan; neither contains invented numbers.

## Status and honesty
- **Written, not run.** The code was written by reading the official documentation of ASP.NET Core, EF Core, Npgsql, FastEndpoints, NetArchTest, OpenTelemetry and Docker. Expect to fix small compile or API details on the first run; [_STATE.md](_STATE.md) lists the likeliest ones.
- **Verification is planned, not done:** each chapter has a `verify.json` (build, tests, Docker, conformance) for the maintainer's later run.
- Differences from the other backends are deliberate and listed in [CONTRACT-NOTES.md](CONTRACT-NOTES.md).

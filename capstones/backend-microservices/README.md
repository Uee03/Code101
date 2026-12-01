# Backend microservices: the Tasks and Teams API as a gateway and independently deployable services

This capstone implements the whole [platform contract](../platform/README.md) as **a YARP gateway and three ASP.NET Core 11 services** (`teams-service`, `tasks-service`, `notifications-service`), each with **its own PostgreSQL database**, talking through **RabbitMQ** with a **transactional outbox and an idempotent inbox**, a **saga** for the one workflow that crosses a service boundary (deleting a team), a **resilience pipeline** around the one synchronous call, and **OpenTelemetry** traces and metrics. It is the "after" of the [modular monolith](../backend-monolith/README.md): the same language, the same 27 operations, the same domain, the same Keycloak realm and the same conformance script. What changes is that the boundaries are enforced by processes and networks, and that you pay for it in consistency, operations and failure modes. The capstone teaches the price as carefully as the pattern.

> **Status: written (not run).** No chapter, build, test, container or script of this capstone has been executed. Every lesson carries the "Draft: written but not yet run" notice and `verified: not yet run`. It claims the contract only after someone runs `python scripts/conformance.py` and sees `18 passed, 0 failed` (predicted from chapter 4 on). The first-run checklist and the known risks are in [_STATE.md](_STATE.md).

| Part | Where |
|------|-------|
| Design: requirements `X-01` to `X-27`, 16 ADRs, service catalog, data ownership, event catalog, threats, phases, verification plan | [TDD.md](TDD.md) |
| Where this backend differs from the contract and from the other backends | [CONTRACT-NOTES.md](CONTRACT-NOTES.md) |
| Pinned versions and where they were read | [VERSIONS.md](VERSIONS.md) |
| Terms | [GLOSSARY.md](GLOSSARY.md) |
| Plan and progress for authors | [_BRIEF.md](_BRIEF.md), [_STATE.md](_STATE.md) |

## Recommended before you start (advice, not a gate)
- The monolith of the same API, which this capstone splits: [backend-monolith](../backend-monolith/README.md) (read its extraction and decision guide in chapter 6), and the single-project version [backend-dotnet](../backend-dotnet/README.md).
- The platform contract: [platform](../platform/README.md) (OpenAPI, Keycloak realm, conformance script).
- [C# 301 resilience with Polly](../../tutorials/csharp/301-super-hero-to-legendary/phase-3-resilience-and-messaging/06-resilience-with-polly.md), [background services, outbox and sagas](../../tutorials/csharp/301-super-hero-to-legendary/phase-3-resilience-and-messaging/07-background-services-outbox-and-sagas.md), [observability with OpenTelemetry](../../tutorials/csharp/301-super-hero-to-legendary/phase-3-resilience-and-messaging/08-observability-with-opentelemetry.md), [modular monolith to microservices](../../tutorials/csharp/301-super-hero-to-legendary/phase-4-production/09-modular-monolith-to-microservices.md).
- [Architecture 301 events, outbox and saga](../../tutorials/architecture/301-super-hero-to-legendary/phase-1-scale/03-events-outbox-saga.md), [failure modes and resilience](../../tutorials/architecture/301-super-hero-to-legendary/phase-2-resilience-and-operations/04-failure-modes-resilience.md), [observability and SLOs](../../tutorials/architecture/301-super-hero-to-legendary/phase-2-resilience-and-operations/05-observability-slos.md), [monolith to microservices](../../tutorials/architecture/301-super-hero-to-legendary/phase-3-evolution/07-monolith-to-microservices.md).
- [Docker 301 observability for containers](../../tutorials/docker/301-super-hero-to-legendary/phase-3-operations/07-observability-for-containers.md) and [Patterns 301 domain events, outbox and saga](../../tutorials/patterns/301-super-hero-to-legendary/phase-1-application-patterns/05-domain-events-outbox-and-saga.md).

## Chapters
Times are first-timer estimates for reading, typing and running (not measured). Packs are zips published in the repository `packs/` folder (built by `python scripts/build_packs.py backend-microservices`, not yet built); each pack holds the whole project at the end of its phase, so you may start at any phase.

| Phase | Chapter | What you build | Time | Pack |
|-------|---------|----------------|------|------|
| 1 | [01 Decomposition and the walking skeleton](tutorials/phase-1-decomposition/01-decomposition-and-skeleton.md) | boundaries by data ownership, `Kit`, a YARP gateway, a stub service, Compose, one Dockerfile | 90 min | `backend-microservices-phase-1-decomposition.zip` |
| 2 | [02 teams-service and its database](tutorials/phase-2-teams-service/02-teams-service.md) | database per service and least-privilege roles, teams CRUD, ETag, idempotency, audit, outbox write side | 120 min | `backend-microservices-phase-2-teams-service.zip` |
| 3 | [03 tasks-service: ETag, pagination, problem details](tutorials/phase-3-tasks-service/03-tasks-service.md) | projects, tasks, comments, the local copy of team facts and the read-through | 150 min | `backend-microservices-phase-3-tasks-service.zip` |
| 4 | [04 Identity at the edge and between services](tutorials/phase-4-identity/04-identity.md) | Keycloak, JWT at the gateway and in every service, rate limit, headers, CORS | 90 min | `backend-microservices-phase-4-identity.zip` |
| 5 | [05 Events: broker, outbox, inbox and the notifications-service](tutorials/phase-5-events/05-events-and-notifications.md) | RabbitMQ, relay with confirms, consumer host with inbox and DLQ, notifications | 150 min | `backend-microservices-phase-5-events.zip` |
| 6 | [06 The saga and resilience](tutorials/phase-6-saga-and-resilience/06-saga-and-resilience.md) | team deletion saga with compensation, timeouts, retries, breaker, bulkhead, failure drills | 120 min | `backend-microservices-phase-6-saga-and-resilience.zip` |
| 7 | [07 Observability, contract tests and operating it](tutorials/phase-7-observability-and-operations/07-observability-and-operations.md) | collector, Jaeger, Prometheus, contract tests, conformance, runbook, measurement plan | 120 min | `backend-microservices-phase-7-observability-and-operations.zip` |

About 14 hours in total. Predicted conformance (derived by reading the code against the script; not run): chapters 1 to 3 do not apply (the identity is a stand-in until chapter 4), chapters 4 to 7 `18 passed, 0 failed`.

## System diagram

```mermaid
flowchart LR
    CLIENT["Web, mobile or desktop client<br/>bearer token"] -->|"HTTP + JSON, port 8000"| GW
    subgraph NET["Compose network tasksteams-net (no service publishes a port)"]
        GW["gateway (YARP)<br/>token check, rate limit,<br/>headers, CORS, routing"]
        TE["teams-service<br/>users, teams, members, saga"]
        TA["tasks-service<br/>projects, tasks, comments"]
        NO["notifications-service<br/>notifications"]
        MQ{{"RabbitMQ<br/>topic exchange,<br/>queues, DLQs"}}
        PG[("PostgreSQL 17<br/>databases teams, tasks, notifications<br/>one login role each")]
        KC["Keycloak 26.8.2<br/>realm tasksteams"]
        GW --> TE
        GW --> TA
        GW --> NO
        TA -.->|"read-through on a miss<br/>(timeout, retry, breaker)"| TE
        TE <-->|"outbox and inbox"| MQ
        TA <-->|"outbox and inbox"| MQ
        MQ --> NO
        TE --> PG
        TA --> PG
        NO --> PG
        GW -->|"JWKS, cached"| KC
    end
    OBS["otel-collector, Jaeger, Prometheus<br/>(profile observability)"] -.- NET
    CON["scripts/conformance.py<br/>18 checks"] -.->|"black-box"| GW
```

## How to run it (finished project)
You need Docker (Linux containers) and Python 3.10+; for the contract tests also the .NET SDK 11.0.100 or newer. Host ports 8000, 8180, 5432, 15672 (and 16686, 9090 with observability) must be free, and no other backend of the platform family may be running.

1. Take the finished project: unzip `backend-microservices-phase-7-observability-and-operations.zip` and open `07-observability-and-operations/code` (or `source/phase-7-observability-and-operations/07-observability-and-operations/code` in the repository).
2. Create the local environment file (fake values only): `Copy-Item .env.example .env` (macOS and Linux: `cp .env.example .env`).
3. Start everything: `docker compose -p code101-ms up -d --build --wait`. The first build downloads images and packages; Keycloak needs about a minute.
4. Run the conformance script: `python scripts/conformance.py`. Expected last line: `18 passed, 0 failed` (predicted).
5. Look around: `python scripts/call.py --as alice GET /v1/teams`; broker UI at `http://127.0.0.1:15672`; `python scripts/saga.py demo`.
6. Observability (optional): in `.env` set `COMPOSE_PROFILES=observability` and `OTEL_EXPORTER_OTLP_ENDPOINT=http://otel-collector:4317`, run step 3 again; Jaeger at `http://127.0.0.1:16686`, Prometheus at `http://127.0.0.1:9090`.
7. Stop and remove everything: `docker compose -p code101-ms down -v --remove-orphans`, then `docker image rm code101/ms-gateway:1.0 code101/ms-teams-service:1.0 code101/ms-tasks-service:1.0 code101/ms-notifications-service:1.0`.

## Pairing with the clients
The gateway serves the contract on `http://localhost:8000`, the address every platform client expects, with the same Keycloak realm `tasksteams`, issuer, audience `tasks-api` and role claims as the other backends.

| Client | How it pairs |
|--------|--------------|
| [web-angular](../web-angular/README.md) | Unchanged: `API_BASE_URL` stays `http://localhost:8000`; the gateway's CORS allows `http://localhost:4200` |
| [web-react](../web-react/README.md) | Unchanged; CORS allows `http://localhost:5173`. To add another origin set `Cors__Origins__0`, `Cors__Origins__1`, ... on the gateway |
| [mobile-flutter](../mobile-flutter/README.md), [mobile-kotlin](../mobile-kotlin/README.md) | Unchanged; an emulator reaches the host as `10.0.2.2` (Android) and needs `adb reverse` for port 8180, as with every backend |
| [desktop-c](../desktop-c/README.md), [desktop-cpp](../desktop-cpp/README.md) | Unchanged: they speak to the same URL |
| Authentik instead of Keycloak ([platform-authentik](../platform-authentik/README.md)) | The same environment variables switch the identity provider on the gateway and every service: `Auth__Issuer`, `Auth__MetadataAddress`, `Auth__Audience`; the claims mapping is the one of the other backends |

What a client may notice that it would not notice on the monolith: a `503` with `Retry-After` when a service is down (retry politely), `X-Saga-Id` on a team `DELETE`, the `ETag` of a project changing when a deletion saga holds and releases it, and the extra endpoints `GET /v1/notifications` and `GET /v1/admin/sagas`. [CONTRACT-NOTES.md](CONTRACT-NOTES.md) lists them all.

## Monolith or microservices? A decision guide
Start from the question, not from the fashion. Each row compares the two capstones that implement the same contract.

| Question | If the answer is yes | Lean toward |
|----------|----------------------|-------------|
| Do separate teams need to deploy and release parts of the system on their own schedule? | The monolith forces one release train | **microservices** |
| Must one part scale, fail or be patched without the others (a very different load profile, a different SLA)? | A monolith scales and fails as one | **microservices** |
| Do parts have different security, compliance or data-residency rules that a process boundary makes easier to prove? | Separate databases and credentials | **microservices** |
| Can the whole team sit around one codebase, and does the load fit one machine and one database? | One deployable, one transaction, one log | **monolith** |
| Is a change that touches teams, tasks and notifications at once common? | In a monolith it is one commit and one transaction; here it is three services, a saga and a contract test | **monolith** |
| Do you need cross-entity queries, reports and strong read-your-writes everywhere? | A join is cheap in one database and a project in many | **monolith** |
| Can you run and watch a broker, a gateway, a collector and several databases (alerts, runbooks, someone on call)? | If not, the failure modes arrive before the skills | **monolith** |
| Are the module boundaries still moving? | Wrong boundaries are cheap to move inside one process and expensive across a network | **monolith** |

What the split costs, from this capstone (every number you need you measure yourself; the measurement plan is in chapter 7): more processes and connections, one more network hop per request, eventual consistency between services (the team exists before tasks-service hears about it), a saga instead of a transaction for team deletion, a contract test for every message, and an operations surface that needs a runbook. What it buys: independent deployment, independent failure (tasks-service keeps serving known teams while teams-service is down), per-service credentials, and boundaries a compiler cannot erase.

A sensible path: build the [modular monolith](../backend-monolith/README.md) first, keep its module boundaries honest (its architecture tests exist for that), and cut along those seams only when a row above says yes. This capstone is what the cut looks like, with the bill attached.

## Phase packs
| Pack | What it holds | Conformance result |
|------|---------------|--------------------|
| `backend-microservices-phase-1-decomposition.zip` | gateway, stub teams-service, `Kit`, Compose | not applicable |
| `backend-microservices-phase-2-teams-service.zip` | teams-service and its database, stand-in identity | not applicable |
| `backend-microservices-phase-3-tasks-service.zip` | tasks-service, replica and read-through | not applicable |
| `backend-microservices-phase-4-identity.zip` | Keycloak, JWT at the edge and in services | predicted **18 passed, 0 failed** (not run) |
| `backend-microservices-phase-5-events.zip` | RabbitMQ, outbox, inbox, notifications-service | predicted 18 passed, 0 failed (not run) |
| `backend-microservices-phase-6-saga-and-resilience.zip` | saga, compensation, resilience pipeline | predicted 18 passed, 0 failed (not run) |
| `backend-microservices-phase-7-observability-and-operations.zip` | collector, Jaeger, Prometheus, contract tests, scripts | predicted 18 passed, 0 failed (not run) |

## Contract notes (short)
Where this backend deviates from the contract or adds to it (full list and reasoning in [CONTRACT-NOTES.md](CONTRACT-NOTES.md)): `GET /v1/audit-log` **without** `entityType` is answered by teams-service only; a team `DELETE` answers `204` although the saga can still compensate (`202` is proposed for contract v1.1); additive endpoints `GET /v1/notifications` and `GET /v1/admin/sagas`; the header `X-Saga-Id`; `503` with `Retry-After` when a dependency is unavailable.

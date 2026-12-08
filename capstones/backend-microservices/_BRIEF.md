# Brief: backend-microservices

Plan for authors. Progress is in [_STATE.md](_STATE.md); the full design is in [TDD.md](TDD.md).

## Goal
A built capstone that implements the Tasks and Teams platform contract (27 operations, Keycloak realm `tasksteams`, conformance script with 18 checks) as **a YARP gateway and three ASP.NET Core 11 services with a database each, a message broker, a transactional outbox, a saga, resilience and observability**, and that is the honest "after" of [backend-monolith](../backend-monolith/README.md): same language, same contract, same domain.

## Audience and level
Level 301 (Super Hero to Legendary). Learner has finished, or can skim, [backend-dotnet](../backend-dotnet/README.md), [backend-monolith](../backend-monolith/README.md) and the C# and design 301 lessons on outbox, sagas, resilience and observability. About 14 hours.

## Fixed decisions (see the 16 ADRs in the TDD)
- Three services cut by data ownership: `teams-service` (users, teams, members, saga), `tasks-service` (projects, tasks, comments; local copy of team facts plus one read-through), `notifications-service`. A YARP gateway is the only public entry (port 8000).
- One PostgreSQL server, three databases, three login roles; no shared table, no cross-database query.
- RabbitMQ with a durable topic exchange; plain `RabbitMQ.Client`, about 300 lines of our own relay and consumer host (no MassTransit); outbox with `FOR UPDATE SKIP LOCKED`, publisher confirms; inbox keyed by `(consumer, message_id)`; a DLQ per consumer.
- Minimal APIs and EF Core in the services (a departure from FastEndpoints, on purpose, ADR-14); a shared `Kit` library with cross-cutting code only.
- Token validated at the gateway **and** in every service; the caller's token relayed on the internal call.
- Saga orchestrated by teams-service: `holding`, then `completed` or `compensated`; pivot = deleting the team; deadline; visible state.
- Resilience on the one synchronous call with `Microsoft.Extensions.Http.Resilience`; options validated at start.
- OpenTelemetry to a collector, Jaeger and Prometheus behind the Compose profile `observability`; consumer-driven contract tests in `tests/ContractTests`.
- Ports: 8000 (gateway), 8180 (Keycloak), 5432 (db, loopback), 15672 (RabbitMQ UI), 16686 (Jaeger), 9090 (Prometheus). Services publish none. Project name `code101-ms`.
- Config names identical to the other backends (`Auth__Issuer`, `Auth__MetadataAddress`, `Auth__Audience`).

## Chapters
| # | Slug | Outcome | Time |
|---|------|---------|------|
| 01 | decomposition-and-skeleton | boundaries, `Kit`, gateway, stub service, Compose, one Dockerfile | 90 min |
| 02 | teams-service | database per service, teams CRUD, ETag, idempotency, audit, outbox write side | 120 min |
| 03 | tasks-service | projects, tasks, comments, local copy and read-through, cursors | 150 min |
| 04 | identity | Keycloak, JWT at the edge and in services, rate limit, headers, CORS | 90 min |
| 05 | events-and-notifications | RabbitMQ, relay, consumer host, inbox, DLQ, notifications-service | 150 min |
| 06 | saga-and-resilience | deletion saga, compensation, pipeline, failure drills | 120 min |
| 07 | observability-and-operations | collector, Jaeger, Prometheus, contract tests, conformance, runbook, measurement plan | 120 min |

## Rules that apply to this capstone
- Written, not run: no build, test, container or verifier has been executed. Statuses say so; `verified: not yet run`.
- Every code line of every `code/` file appears in its lesson text, except the files listed in `skip_lesson_check` of a `verify.json` (they were shown in an earlier chapter). Each phase `code` is the whole solution at the end of that phase.
- Security by default: non-root, read-only containers, no capabilities, loopback ports, least-privilege database roles, only fake values in `.env.example`.
- No lockfiles that need a tool to create; no invented figures (the footprint is measured by the learner).
- Art only from `assets/art`; this capstone uses none.
- Edit nothing outside this folder (the other capstones are owned by other authors).

## Definition of done (for the maintainer)
1. The first-run checklist in `_STATE.md` is complete and every fix is recorded.
2. `python scripts/verify_labs.py backend-microservices` passes.
3. `python scripts/conformance.py` reports `18 passed, 0 failed` for chapters 4 to 7.
4. Lessons are marked `verified` only then; packs are built with `python scripts/build_packs.py backend-microservices` (one zip, `packs/backend-microservices.zip`).

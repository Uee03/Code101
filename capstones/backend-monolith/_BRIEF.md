# Brief: backend-monolith

Plan for authors. Progress is in [_STATE.md](_STATE.md); the full design is in [TDD.md](TDD.md).

## Goal
A built capstone that implements the Tasks and Teams platform contract (27 operations, Keycloak realm `tasksteams`, conformance script with 18 checks) as a **modular monolith in C# / ASP.NET Core 11**, and that is the clear "before" of [backend-microservices](../backend-microservices/README.md).

## Audience and level
Level 301 (Super Hero to Legendary). Learner has finished, or can skim, [backend-dotnet](../backend-dotnet/README.md) and the C# 301 architecture lessons. About 13 hours.

## Fixed decisions (see ADRs in the TDD)
- Four modules: `Identity`, `Teams`, `Tasks`, `Notifications`. Contracts assembly per module (except Notifications); everything else `internal`.
- One Postgres database, one schema per module, per-module embedded SQL migrations, no cross-schema foreign keys, no stored functions.
- In-process events through a transactional outbox, a background dispatcher, inbox tables for idempotent handlers.
- Same stack and versions as backend-dotnet (FastEndpoints, EF Core, Npgsql, JwtBearer); NetArchTest for architecture tests; OpenTelemetry for telemetry.
- Ports 8000 (API), 8180 (Keycloak), 5432 (Postgres). Config names identical to the other backends (`Auth__Issuer`, `Auth__Audience`, ...).

## Chapters
| # | Slug | Outcome |
|---|------|---------|
| 01 | skeleton | ten projects, seven architecture tests, health, problem details |
| 02 | teams | schemas, migrator, Teams module, data ownership tests |
| 03 | tasks | Tasks module: ETag, If-Match, cursors, idempotency |
| 04 | identity | JWT, policies, team scoping, rate limit, headers |
| 05 | events | outbox dispatcher, inbox, Notifications, audit |
| 06 | ship | observability, Docker, conformance, path to microservices |

## Rules that apply to this capstone
- Written, not run: no build, test, container or verifier has been executed. Statuses say so; `verified: not yet run`.
- Every code line of every `code/` file appears in its lesson text. Each phase `code` is the whole solution at the end of that phase.
- Security by default: non-root read-only container, loopback ports, least-privilege database role, no secrets (only fake values in `.env.example`).
- Art only from `assets/art`; this capstone uses none.
- Edit nothing outside this folder (the other capstones are owned by other authors).

## Definition of done (for the maintainer)
1. First-run checklist in `_STATE.md` is complete and every fix is recorded.
2. `python scripts/verify_labs.py backend-monolith` passes.
3. `python scripts/conformance.py` reports `18 passed, 0 failed` for chapter 5 on the host and chapter 6 in Docker.
4. Lessons are marked `verified` only then; packs are built with `python scripts/build_packs.py` (one zip per project).

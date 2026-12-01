# Backend Supabase: the Tasks and Teams API on Supabase

An implementation of the [platform contract](../platform/README.md) on **Supabase**: the platform's Postgres schema and stored functions as migrations, **row level security** on every table, **Supabase Auth** (or Keycloak and Authentik tokens), and **one Edge Function** (Hono on Deno) that serves all 27 operations with RFC 9457 problem details, `ETag` and `If-Match`, keyset pagination and idempotency keys. A small proxy gives the contract's base URL `http://localhost:8000`, so any web, mobile or desktop client capstone works with it by configuration. The target is the platform's `18 passed, 0 failed`.

> **Status: written, not run.** On 2026-12-01 nothing in this capstone was executed, built or installed (user rule of the day). The code and every expected output were derived from the official Supabase, Hono, jose, postgres.js and Caddy documentation and from reading the code. Treat the first run as part of the exercise: the checklist is in [_STATE.md](_STATE.md), known gaps in [CONTRACT-NOTES.md](CONTRACT-NOTES.md).

| Part | Where | Chapter | Time |
|------|-------|---------|------|
| Design | [TDD.md](TDD.md): requirements `S-01` to `S-26`, ADRs, threat table, verification plan | all | 20 min reading |
| Project and schema | `config.toml`, the platform schema as migration 0100, the seed, pgTAP | [01](tutorials/phase-1-project-and-schema/01-project-and-schema.md) | 90 min |
| Auth and RLS | signing key, token hook, fixture users, RLS and exposure rules | [02](tutorials/phase-2-auth-and-rls/02-auth-and-rls.md) | 120 min |
| API core | Edge Function with Hono, token verification, problem details, teams, proxy on 8000 | [03](tutorials/phase-3-api/03-api-core.md) | 120 min |
| API resources | projects, tasks, comments, audit log, `complete` and `reassign` | [04](tutorials/phase-3-api/04-api-resources.md) | 120 min |
| Conformance and clients | 18 checks in two token modes, client presets | [05](tutorials/phase-4-conformance-and-clients/05-conformance-and-clients.md) | 90 min |
| Production | hardening migration, hosting checklist, limits, backups | [06](tutorials/phase-5-production/06-production-hardening.md) | 90 min |
| Terms, versions | [GLOSSARY.md](GLOSSARY.md), [VERSIONS.md](VERSIONS.md) | | |

Recommended before you start (advice, not a gate): the platform capstone chapters 01 and 02 (contract and schema), and the Supabase lessons [101](../../tutorials/supabase/101-zero-to-hero/phase-1-first-project/01-what-is-supabase-and-your-first-project.md) and [201](../../tutorials/supabase/201-hero-to-super-hero/phase-1-local-development-and-migrations/01-local-development-with-the-cli.md). They are not repeated here.

## System diagram

```mermaid
flowchart LR
    subgraph Clients
        WEB["Angular 4200<br/>React 5173"]
        MOB["Flutter, Kotlin"]
        DSK["C and C++ desktop"]
        CURL["curl, conformance.py"]
    end
    subgraph Host["Your machine, ports on 127.0.0.1"]
        PX["Caddy proxy :8000"]
        KC["Keycloak :8180<br/>mode oidc"]
        subgraph SB["Supabase local stack"]
            GW["Gateway :54321"]
            EF["Edge Function api<br/>Hono on Deno"]
            AU["Auth, ES256 keys,<br/>token hook"]
            RS["PostgREST<br/>read only, RLS"]
            DB[("Postgres 17 :54322")]
        end
    end
    WEB -->|"bearer token"| PX
    MOB -->|"bearer token"| PX
    DSK -->|"bearer token"| PX
    CURL -->|"bearer token"| PX
    PX --> GW
    GW --> EF
    EF -->|"SQL as tasks_app"| DB
    EF -.->|"JWKS"| AU
    EF -.->|"JWKS"| KC
    GW --> RS
    RS --> DB
    AU --> DB
    WEB -.->|"PKCE sign-in"| KC
    CURL -.->|"password grant"| AU
```

Two doors lead to the database: the Edge Function (the contract) and PostgREST (read only, filtered by RLS). Both end in the same tables.

## How it compares with the other backends (honestly)

| | Python, ASP.NET, Go, Rust | Supabase (this capstone) |
|---|---|---|
| What you write | the whole HTTP service in one language | one TypeScript function, SQL migrations and policies; Auth, the Data API, Studio and tooling come with the platform |
| Local setup | one container, plus Postgres and Keycloak from the platform | the Supabase CLI starts many containers (give Docker about 2 GB), plus a proxy container; Keycloak optional |
| Where rules live | the platform's stored functions, called from the service | the same stored functions, plus RLS for the Data API |
| Identity | Keycloak or Authentik | both: Supabase Auth, or Keycloak and Authentik tokens verified by the function |
| Runtime limits | yours | hosted Edge Functions: 256 MB memory, 2 s CPU time per worker, 150 s idle timeout; no state between requests |
| Extra attack surface | none | the Data API and Auth are always on; they must be secured (RLS, grants) or switched off |
| Tests | the conformance script | the conformance script plus pgTAP for SQL and RLS |
| Portability | a container runs anywhere | the database and migrations are plain Postgres; the function uses Deno and Supabase's environment variables, so moving it means a small port |
| Speed to a working hosted API | you provide the server, TLS, backups | Supabase provides them; you configure and pay by plan |

Choose Supabase when you want hosted Postgres, Auth and backups from one provider and are happy to write the HTTP layer as one function. Choose another backend when you need long-running requests, heavy CPU work, or no dependency on a vendor's platform. No latency or cost numbers are claimed here: measure them (chapter 06).

## Which client works with it

The function must run in token mode `oidc` for the existing clients, because they sign in with PKCE against Keycloak or Authentik (mode `supabase` issues tokens that none of them can obtain). Their API base URL is the default `http://localhost:8000`.

| Client | Works with this backend | What you set |
|--------|--------------------------|--------------|
| [web-angular](../web-angular/README.md) | yes, mode `oidc` | nothing (`apiBaseUrl` is already `http://localhost:8000`) |
| [web-react](../web-react/README.md) | yes, mode `oidc` | nothing (`VITE_API_BASE_URL`) |
| [mobile-flutter](../mobile-flutter/README.md) | yes, mode `oidc`; the mobile capstones teach the ASP.NET, Python and Go backends, so this pairing follows from the contract and is not part of their lessons | emulator: `API_BASE_URL` `http://10.0.2.2:8000` and `adb reverse tcp:8180 tcp:8180` |
| [mobile-kotlin](../mobile-kotlin/README.md) | same as Flutter | the API address in the app's Settings: `http://10.0.2.2:8000` |
| [desktop-c](../desktop-c/README.md), [desktop-cpp](../desktop-cpp/README.md) | yes, mode `oidc` | nothing (`TASKS_API_BASE`, `API_BASE_URL`) |
| curl, scripts, your own `supabase-js` client | yes, mode `supabase` | sign in with Supabase Auth and send the access token as a bearer token |

[Chapter 05](tutorials/phase-4-conformance-and-clients/05-conformance-and-clients.md) has the files and the check script.

## Run it (expected, not yet run)

You need Docker (Linux containers), the Supabase CLI 3.5.0, Python 3.10+ and free ports 54321 to 54323 and 8000. Run one backend at a time (port 8000). Open the finished project: `source/phase-5-production/06-production-hardening/code`.

**PowerShell or bash**
```bash
python scripts/make_signing_key.py
python scripts/use_mode.py supabase
supabase start
python scripts/create_fixture_users.py
docker compose -p tasksteams-supabase up -d --wait
python scripts/conformance_supabase.py
```
(Windows: `py` instead of `python` if `python` opens the Microsoft Store.) The last command should print `18 passed, 0 failed`. With Keycloak tokens: start Keycloak from the platform folder (`docker compose -p platform up -d --wait keycloak`), then `python scripts/use_mode.py oidc`, `supabase stop`, `supabase start` and `POSTGRES_PORT=54322 python scripts/conformance.py`.

Stop and delete everything:
```bash
docker compose -p tasksteams-supabase down -v --remove-orphans
supabase stop --no-backup
```
`supabase db reset` rebuilds the database from the migrations and the seed and empties Auth: run `create_fixture_users.py` again afterwards.

### Ports

| Port | Service |
|------|---------|
| 8000 | the contract's base URL (Caddy proxy, `127.0.0.1` only) |
| 54321 | Supabase API gateway (Auth, Data API, Functions) |
| 54322 | Postgres (`postgresql://postgres:postgres@127.0.0.1:54322/postgres`, local default) |
| 54323 | Supabase Studio |
| 8180, 9000, 5432 | Keycloak, Authentik, platform Postgres: unchanged, may run beside |

### Settings of the function

| Variable | Default | Meaning |
|----------|---------|---------|
| `AUTH_MODE` | `supabase` | `supabase` or `oidc` |
| `TOKEN_ISSUER`, `TOKEN_AUDIENCE` | per mode | exact issuer and audience of accepted tokens |
| `JWKS_URL` | injected keys (supabase), required (oidc) | where the public keys come from |
| `TASKS_APP_PASSWORD`, `TASKS_APP_DATABASE_URL` | fake local password | the limited database role |
| `PUBLIC_BASE_URL` | `http://localhost:8000` | address used in `Location` headers |
| `CORS_ORIGINS` | `http://localhost:4200,http://localhost:5173` | allowed browser origins |
| `RATE_LIMIT_PER_MINUTE`, `RATE_LIMIT_ANONYMOUS_PER_MINUTE` | `100`, `30` | request budgets |

## How to work through it

1. Read the [TDD](TDD.md) sections 3, 4 and 7 (about 25 minutes).
2. Do the six chapters in order. Each phase pack contains the whole project at that point, so you may start at any phase; the text of a chapter shows every new or changed file in full and names the files that did not change.
3. Compare your own run with the expected lines of each chapter, and report where they differ.

| Phase | Pack (in the repository's `packs/` folder) | Chapters | Time | Expected conformance of that phase |
|-------|---------------------------------------------|----------|------|-------------------------------------|
| 1 Project and schema | `backend-supabase-phase-1-project-and-schema.zip` | 01 | 90 min | not applicable (database only) |
| 2 Auth and RLS | `backend-supabase-phase-2-auth-and-rls.zip` | 02 | 120 min | not applicable (tokens and RLS only) |
| 3 API | `backend-supabase-phase-3-api.zip` | 03, 04 | 120 + 120 min | after 03 only health, 401 and the team routes exist; after 04 all 27 operations exist (conformance is run in phase 4) |
| 4 Conformance and clients | `backend-supabase-phase-4-conformance-and-clients.zip` | 05 | 90 min | **18 passed, 0 failed** (to be confirmed) |
| 5 Production | `backend-supabase-phase-5-production.zip` | 06 | 90 min | 18 passed, 0 failed again |

The zips are built by `python scripts/build_packs.py backend-supabase` (not run yet, so `packs/` does not contain them).

## Status
Written on 2026-12-01 (Supabase CLI 3.5.0 read from its repository, documentation read the same day). **Not run:** no `verify_labs.py` (not even `--static`), no `build_packs.py`, no Docker, no CLI. Before sharing: `python scripts/verify_labs.py --static capstones/backend-supabase`, then the full `python scripts/verify_labs.py capstones/backend-supabase`, then `python scripts/build_packs.py backend-supabase`, then the first-run checklist.

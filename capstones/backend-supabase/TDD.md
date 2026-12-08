# TDD: Backend Supabase (Tasks and Teams)

| Field | Value |
|-------|-------|
| Id | backend-supabase |
| Level | 201 |
| Status | **Written, not yet run end to end.** Every behaviour below was derived from the official documentation and from reading the code; the human checks per chapter are in section 10 |
| Depends on | platform (contract, schema, seed, conformance script). Optional: Keycloak from the platform capstone (token mode `oidc`) |
| Recommended before | the official Supabase docs on [getting started](https://supabase.com/docs/guides/getting-started) and [local development](https://supabase.com/docs/guides/local-development/cli/getting-started) (advice, not a gate) |
| Stack | Supabase CLI 3.5.0, local stack with Postgres 17, Supabase Auth with an ES256 signing key, Edge Runtime with Deno 2, Hono 4.13.23 (JSR), jose 6.2.19, postgres.js 3.4.10, Caddy 2.11.9, Python 3.10+ (scripts), Docker. All read on 2026-12-01, see [VERSIONS.md](VERSIONS.md) |
| Estimated learner time | 6 chapters, about 10.5 hours (90 + 120 + 120 + 120 + 90 + 90 minutes) |
| Last updated | 2026-12-08 |

## 1. Purpose and learning goals
`backend-supabase` implements the whole [platform contract](../platform/TDD.md) on **Supabase**: the same Postgres schema and stored functions, **row level security** on every table, **Supabase Auth** (or Keycloak and Authentik tokens), and **one Edge Function** (Hono on Deno) that serves the 27 operations with the contract's paths, `ETag` and `If-Match`, cursor pagination, idempotency keys and RFC 9457 problem details. It is the fifth interchangeable backend: every web, mobile and desktop client capstone works with it unchanged, and it passes the platform conformance script (`18 passed, 0 failed`).

Skills gained:
1. Create a Supabase project as code: `config.toml`, numbered migrations, a seed file, pgTAP tests.
2. Adopt an existing schema as migration 0100 and extend it only with additive migrations.
3. Design row level security for two doors into one database (the Data API and your own API) and test it.
4. Issue and verify tokens: asymmetric signing keys, the custom access token hook, JWKS verification with `jose`.
5. Serve a REST contract from an Edge Function with Hono: middleware, problem details, validation, keyset pagination, optimistic concurrency, idempotency.
6. Reach Postgres from a function as a limited role, with parameterised SQL and one transaction per request.
7. Put the contract's base URL in front of Supabase's gateway and keep CORS right at both layers.
8. Prove conformance with the platform script in two token modes, and ship to a hosted project with secrets, backups and limits understood.

## 2. Scope
**In scope:** the Supabase project in `source/phase-5-production/06-production-hardening/code`, six chapters with an exercise and a `verify.json` each, the token modes `supabase` and `oidc`, the conformance wrapper `conformance_supabase.py`, client configuration presets, a hosted-deployment checklist.
**Out of scope:** changing the platform, backend or client capstones (gaps go to [CONTRACT-NOTES.md](CONTRACT-NOTES.md)), a Supabase-native sign-in screen in the clients (they keep their Keycloak PKCE sign-in), Realtime, Storage, Supabase Vault, client unit tests, self-hosting Supabase.
**Assumptions:** Docker (Linux containers) and Python 3.10+; the Supabase CLI 3.5.0 (install steps in the [README](README.md#what-to-install)); Deno 2 only for the two small TypeScript exercises. The learner knows the contract (platform chapter 01) and ideally the basics of Supabase from its official docs.
**Constraints:** the API must be reachable at `http://localhost:8000` with the contract's paths; ports 54321, 54322, 54323 (Supabase) and 8000 (proxy) do not clash with 8180 (Keycloak), 9000 (Authentik) or 5432 (platform Postgres); the service role and secret keys never reach a client; every password in the repository is fake and local.

## 3. Requirements
Platform ids (`P R-xx`) are from the [platform TDD](../platform/TDD.md). Tags: `[build]` the code or file exists and a command can check it, `[manual]` a human looks at something, `[review]` a human reads code or a setting.

| Id | Requirement | Platform id | Priority | Tag | Acceptance check | Chapter |
|----|-------------|-------------|----------|-----|------------------|---------|
| S-01 | The project starts with `supabase start`; ports are 54321 (gateway), 54322 (database), 54323 (Studio) and the proxy publishes `127.0.0.1:8000`; nothing else is published | P R-21 | Must | [build] | `supabase start` ends with the URLs; `docker compose ps` shows `127.0.0.1:8000` | 1, 3 |
| S-02 | `schema.sql` of the platform is the first migration, unchanged; later changes are numbered, additive migrations | P R-16 | Must | [build] | `supabase test db` (`01_schema.test.sql`) | 1 |
| S-03 | The seed is the platform seed plus `app_roles`; users, teams, projects, tasks and comments have the platform ids | P R-18 | Must | [build] | pgTAP counts 3, 2, 8 | 1, 2 |
| S-04 | Every table in `public` has RLS on; `anon` has no table privilege; `authenticated` has read-only access to rows its teams own; no platform function is executable by PUBLIC, `anon` or `authenticated` | P R-23 | Must | [build] | `02_rls.test.sql`, `03_hardening.test.sql` | 2, 6 |
| S-05 | The API connects as the limited role `tasks_app`, which cannot change the schema and cannot edit or delete audit entries | P R-23 | Must | [review] | `permission denied for table audit_log` when updating as `tasks_app` | 1, 3 |
| S-06 | Supabase Auth signs access tokens with an asymmetric key (ES256); sign-up is closed; alice, bob and carol exist with the platform user ids and the fake realm passwords | P R-18 | Must | [build] | `inspect_token.py --user bob` prints `all parity checks passed` | 2 |
| S-07 | The custom access token hook adds `roles` (`admin` or `member`) and `scope` (`tasks:read tasks:write`, plus `tasks:admin` for admins) | P R-19, P R-20 | Must | [build] | `02_rls.test.sql`, `inspect_token.py` | 2 |
| S-08 | One Edge Function `api` serves all 27 operations of `openapi.yaml` with the contract's paths, methods, statuses and DTO names | P R-01, R-04 to R-07, R-15 | Must | [build] | conformance plus the curl runs of chapters 03 and 04 | 3, 4 |
| S-09 | Bearer tokens are verified: signature by JWKS, exact `iss`, `aud`, `exp`, 30 s skew, allowed algorithms only (`ES256`, `RS256` in mode `supabase`; `RS256` in mode `oidc`) | P R-20 | Must | [build] | conformance `401 without token`; chapter 03 attack runs | 3 |
| S-10 | Authorization is role and scope together, then team membership: strangers get 404, members without lead rights get 403, admins pass | P R-20 | Must | [build] | conformance `403 for member on admin route` | 3, 4 |
| S-11 | Every error is `application/problem+json` with `type`, `title`, `status`, `detail`, `instance`, `traceId`; 405, 413, 415 and 503 follow platform section 12.1 | P R-09 | Must | [build] | conformance `problem details shape`, `401 without token` | 3 |
| S-12 | Tasks, projects and teams carry a strong ETag (the version); `PATCH`, `complete`, `reassign` need `If-Match` (412 stale, 428 missing); `If-None-Match` gives 304 on tasks | P R-12 | Must | [build] | conformance `get task with ETag`, `stale If-Match gives 412` | 3, 4 |
| S-13 | Lists use opaque keyset cursors that survive microsecond timestamps; a bad cursor is 400 | P R-10, R-11 | Must | [build] | conformance `cursor pagination` | 3, 4 |
| S-14 | `Idempotency-Key` on the four creates: replay with `Idempotent-Replayed: true`, 422 for another body | P R-13 | Must | [build] | conformance `create task with Idempotency-Key` | 3, 4 |
| S-15 | `create_team`, `complete_task` and `reassign_task` are called as stored functions; `TS404`, `TS409`, `TS412`, `TS422` map to 404, 409, 412, 422 | P R-17 | Must | [build] | chapter 04 curl runs (409 for a cancelled task) | 3, 4 |
| S-16 | Every write runs in one transaction that sets `app.current_user_id`, so the audit trigger names the caller | P R-08 | Must | [build] | conformance `audit log` | 3 |
| S-17 | `RateLimit-Limit`, `-Remaining`, `-Reset` on every response, 429 with `Retry-After`; the counters live in Postgres | P R-14 | Should | [build] | conformance `me`; chapter 06 loop | 3, 6 |
| S-18 | CORS allows only `http://localhost:4200` and `http://localhost:5173` (production: the real origins), at the proxy and in the function; security headers; bodies over 1 MiB give 413 | platform section 7 | Must | [build] | chapter 05 preflight runs | 3, 5 |
| S-19 | The platform conformance prints `18 passed, 0 failed` in mode `supabase` (`conformance_supabase.py`, the 14 API checks unchanged) and in mode `oidc` (`conformance.py` with `POSTGRES_PORT=54322`) | P R-22 | Must | [manual] | the last line of each run | 5 |
| S-20 | Secrets: only `.env.example` files are committed; the service role and secret keys are used by one script only and never by a client or the function; `signing_keys.json` is git-ignored | platform section 7 | Must | [review] | `git ls-files`; `prod_check.py` | 2, 6 |
| S-21 | The Angular, React, Flutter, C and C++ clients work with this backend by configuration only (their defaults already point at port 8000 and Keycloak) | P section 9 | Should | [manual] | `check_clients.py` prints `12 passed, 0 failed`; a sign-in on each client you own | 5 |
| S-22 | A hosted project is possible: `db push`, `functions deploy`, `secrets set`, JWT signing keys, `tasks_app` password, backups and limits are explained and checked by `prod_check.py` | P section 11 | Must | [review] | chapter 06 checklist | 6 |
| S-23 | pgTAP tests cover the schema, the RLS matrix and the hardening migration | P R-24 | Should | [build] | `supabase test db` prints `Result: PASS` | 1, 2, 6 |
| S-24 | Each chapter shows every file of its `code/` folder in full, or names the earlier chapter or the platform capstone that shows it; each phase pack holds the whole project as it is at the end of that phase | P R-24 | Must | [review] | read the chapter; unzip the phase pack and compare | 1 to 6 |
| S-25 | Logs are one JSON line per request with a trace id and the user id; never a token, body, query string or password | platform section 11 | Should | [review] | chapter 06 log excerpt | 3, 6 |
| S-26 | Expired idempotency keys and old rate-limit counters are purged by `pg_cron` where available | P R-13 | Should | [build] | `select * from cron.job` | 6 |

| Non-functional requirement | Target |
|----------------------------|--------|
| First `supabase start` | not measured (images are downloaded); the stack needs several containers; the README recommends at least 4 GB of memory for Docker. Measure it on your machine |
| Request latency | platform target p95 under 200 ms on the seed data; one request makes 2 or 3 database round trips (rate limit, `ensure_user`, the statement). **Measure** with the 25 timed requests of chapter 06 and write the numbers down; none are claimed here |
| Edge Function limits (hosted) | 256 MB memory, 2 s CPU time per worker, 150 s request idle timeout, 20 MB bundle (read 2026-12-01) |
| Token lifetime | 300 seconds (`jwt_expiry`), refresh rotation on |
| Portability | Windows, macOS, Linux with Docker; scripts avoid shell syntax; PowerShell and bash forms are given where they differ |

## 4. Architecture
**Diagram 1: containers and ports.** Open [diagrams/01-containers-and-ports.drawio](diagrams/01-containers-and-ports.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it:
- Dashed boxes are things outside the stack: the clients (Angular 4200, React 5173, Flutter, C and C++ desktop, curl, the conformance scripts) and Keycloak (8180, only in token mode `oidc`).
- Every client sends a bearer token to the **Caddy proxy** on `127.0.0.1:8000`; the proxy prefixes `/functions/v1/api` and forwards to the **API gateway** (54321) of the Supabase local stack.
- The gateway routes `/functions/v1` to the **Edge Runtime** (function `api`, Hono on Deno), `/auth/v1` to **Auth** (ES256 key, token hook) and `/rest/v1` to **PostgREST** (the Data API, read only).
- Blue: request path. Yellow: identity and Data API. Green cylinder: **Postgres 17** on 54322. Solid arrows are requests and SQL, dashed arrows are public-key (JWKS) sources: injected `SUPABASE_JWKS` locally in mode `supabase`, a fetch from Keycloak in mode `oidc`.
- Two doors lead to the database: the Edge Function (the contract, all writes, connects as `tasks_app`) and PostgREST (read only, as `authenticated`, filtered by RLS). Both end in the same tables and the same rules.

One request through the function:

```mermaid
sequenceDiagram
    autonumber
    participant C as Client
    participant P as Caddy proxy
    participant F as Edge Function api
    participant D as Postgres
    C->>P: GET /v1/tasks/ID with Authorization Bearer
    P->>F: GET /functions/v1/api/v1/tasks/ID
    F->>F: trace id, CORS, verify JWT (cached keys)
    F->>D: rate_limit_hit(bucket, 100, 60)
    F->>D: BEGIN; set_config actor; ensure_user
    F->>D: SELECT task joined with its project team
    F->>D: team membership of the caller
    D-->>F: rows
    F->>D: COMMIT
    F-->>C: 200 with ETag, or 304, or problem+json
```

| Component | Responsibility |
|-----------|----------------|
| `supabase/config.toml` | Ports, Auth settings (sign-up closed, ES256 key, hook), the function (`verify_jwt = false`), what is switched off |
| `supabase/migrations/*` | 0100 the platform baseline, 0200 rate limits and `ensure_user`, 0300 RLS and exposure, 0400 roles and the token hook, 0500 production hardening |
| `supabase/functions/api` | The contract: auth, authorization, validation, SQL, problem details |
| `proxy/Caddyfile` + `docker-compose.yml` | The contract's base URL `http://localhost:8000` and the CORS allow-list in front of the gateway (local only) |
| `scripts/*.py` | Fixture users, signing key, mode switch, token inspector, conformance wrapper, client check, production check |

**Diagram 2: components of the function.** Open [diagrams/02-function-components.drawio](diagrams/02-function-components.drawio) (same viewer as diagram 1).

How to read it:
- The big box is the folder `supabase/functions/api`. Blue boxes form the request pipeline: `index.ts` creates the Hono app with `basePath('/api')`, registers the four middleware of `middleware.ts` (`trace`, `cors`, `authenticate`, `rateLimit`), mounts the six route files and sets `onError` to `errors.ts`.
- Yellow boxes are shared helpers: `auth.ts` verifies the bearer token and builds the `Principal`; `access.ts` decides team access and admin rights; `http.ts` validates input, builds keyset pages and reads `If-Match`; `idempotency.ts` replays stored answers; `problem.ts` builds RFC 9457 problems.
- The green box `db.ts` is the only code that talks SQL: `run` for a statement, `withTx` for one transaction per request that sets `app.current_user_id`, `toApiError` for the SQLSTATE to problem mapping. `access.ts` and `idempotency.ts` also call `db.ts` (not drawn, to keep the picture readable).
- Outside the box: the public keys (JWKS) that `auth.ts` fetches, and Postgres 17 reached as the role `tasks_app`. `config.ts` (environment settings) is read by most files and is not drawn.

### Decisions (ADR style)
| Id | Decision | Alternatives | Why, and what it costs |
|----|----------|--------------|------------------------|
| ADR-1 | **One Edge Function with Hono** serves the contract | PostgREST alone; one function per operation; Postgres functions behind `rpc` | PostgREST cannot produce the contract: its paths are `/rest/v1/<table>`, its errors are not problem details, its ETags are not versions, its pagination is offset or filter based, and it cannot add `Location`, `Idempotent-Replayed` or `RateLimit-*`. Splitting 27 operations into many functions multiplies cold starts and duplicates middleware ([routing guide](https://supabase.com/docs/guides/functions/routing) recommends one function with a framework). Cost: you own the HTTP layer and a 2 s CPU limit per worker |
| ADR-2 | The function talks SQL to Postgres **as `tasks_app`** with postgres.js | supabase-js with the caller's JWT (RLS does everything); supabase-js with the secret key | The platform's stored functions take the actor and a version and raise `TS404` to `TS422`; the audit trigger reads `app.current_user_id`. PostgREST `rpc` would expose them to users who could then name any actor. The secret key bypasses RLS, so it would make RLS meaningless. Cost: the function repeats the membership rules that RLS also expresses (ADR-8) |
| ADR-3 | The contract's base URL is `http://localhost:8000`, served by a **Caddy proxy** that prefixes `/functions/v1/api` | Clients use `http://127.0.0.1:54321/functions/v1/api` directly; a Deno reverse proxy | Clients and the conformance script need `/health` and `/v1/...` under one base. Caddy is one 30-line file in Compose, adds the CORS allow-list that the local gateway would overwrite with `*`, and needs no code. Hosted: the base URL is `https://<ref>.supabase.co/functions/v1/api` (a base URL with a path prefix) or a custom domain. Cost: one more container locally; clients must accept a path in the base URL for the hosted form |
| ADR-4 | **Two token modes** in one function: `supabase` (Supabase Auth issues) and `oidc` (Keycloak or Authentik issues) | Supabase Auth only; Supabase third-party auth only | The clients sign in with PKCE against Keycloak, and Supabase Auth cannot be that provider for them. Supabase's third-party auth would let the Data API trust Keycloak tokens, but it needs an **https** issuer, is hosted only (the CLI has no custom OIDC option) and is not needed because the function verifies tokens itself. So mode `oidc` keeps every client unchanged; mode `supabase` gives a self-contained stack for curl, the conformance script and a Supabase-native client you build yourself. Cost: two code paths, both small (`auth.ts`) |
| ADR-5 | In mode `supabase` the **hook** adds `roles` and a `scope` string derived from the role | Read roles from `app_metadata`; no scopes | Supabase Auth has no scopes for first-party sessions. The hook is the documented way to add claims. The scope is derived from the role, so "scope and role" is weaker than in Keycloak, where the client picks scopes. Documented in the threat table |
| ADR-6 | Verify with **`jose` and a JWKS** (`SUPABASE_JWKS` injected locally, `JWKS_URL` in production) | `supabase.auth.getClaims()`; the legacy JWT secret; asking Auth on every request | [JWT docs](https://supabase.com/docs/guides/auth/jwts) recommend a JWT library with the JWKS endpoint and warn against shared secrets. `jose` lets the function check `iss`, `aud` and the algorithm list exactly as the contract wants. Needs an asymmetric signing key, so `config.toml` points at `signing_keys.json` (generated by a script, never committed). The CLI's default local keys are HS256 (legacy), which a JWKS cannot verify |
| ADR-7 | The platform `schema.sql` is **migration 0100, unchanged**; everything else is additive | Rewrite the schema in Supabase style (RLS first, `auth.users` foreign keys) | Same tables, same stored functions, same `TS*` codes as the four other backends; a change in the platform stays a platform change. Cost: the baseline creates `tasks_app` with a fake password (production: `ALTER ROLE`), and installs `pg_trgm` in `public` (migration 0500 moves it) |
| ADR-8 | RLS: **read-only for `authenticated`**, a permissive policy for `tasks_app`, helper functions in a private schema | Full CRUD policies for users; `FORCE ROW LEVEL SECURITY`; `tasks_app` as `BYPASSRLS` (not possible for the `postgres` role of Supabase) | The Data API is always on in Supabase, so it must be safe by itself. The function needs 403 vs 404 and admin cross-team reads, which are easier in code. Writes only go through the function. Cost: the function's checks are the only authorization on the write path; `tasks_app` is the trusted tier. A stricter variant (policies that read `app.current_user_id`) is a chapter 02 stretch exercise |
| ADR-9 | Rate limit **in Postgres** (fixed window, `UNLOGGED` table) | In-memory counters; Upstash Redis | An Edge Function isolate has no memory that survives between requests. Postgres is already there. Cost: one extra round trip per request; a fixed window allows a burst at the window edge |
| ADR-10 | An idempotent create **waits** for a running first request, then replays | 409 while running (the contract) | The key and the response are stored in the same transaction, so a concurrent second request blocks on the unique key until the first commits. Simple and safe; differs from the contract's "409 while running" (see CONTRACT-NOTES) |
| ADR-11 | Fixture users are created by the **Auth admin API** with fixed ids (`POST /auth/v1/admin/users`) | Insert into `auth.users` from the seed | The admin API is documented and stable; direct inserts depend on GoTrue's internal columns. Cost: run `create_fixture_users.py` after every `supabase db reset` |
| ADR-12 | CORS is enforced **twice**: in the proxy (local) and in the function (hosted) | Only one layer | The local gateway adds `Access-Control-Allow-Origin: *` to function responses, so the proxy strips it and sets the allow-list. The hosted gateway adds nothing, so the function must answer preflights itself |
| ADR-13 | Realtime, Storage, Analytics and the local mail server are **off** | Leave the defaults | The contract uses none of them; fewer containers and less surface. Switch them on again in `config.toml` when you extend the product |
| ADR-14 | postgres.js **3.4.10** (not 4.x), `prepare: false` | postgres.js 4.2.0; the Deno Postgres driver | 3.x is the API the lessons use; 4.x was released two days before writing. `prepare: false` is needed behind the hosted transaction pooler |
| ADR-15 | `config.toml` (TOML) is shipped | `config.jsonc`, the CLI 3 default | TOML allows comments, the lessons annotate every line. `supabase config convert --to toml` is the official switch; do not keep both files |

## 5. Domain and data model
The tables, constraints, triggers and stored functions are the platform's ([platform TDD section 5](../platform/TDD.md)); migration 0100 is its `schema.sql` byte for byte (line endings may differ).

**Diagram 3: data model.** Open [diagrams/03-data-model.drawio](diagrams/03-data-model.drawio) (same viewer as diagram 1).

How to read it:
- One box per table with its key columns. Blue: the platform tables of migration 0100 (`users`, `teams`, `team_members`, `projects`, `tasks`, `comments`). Yellow: `rate_limits` (migration 0200) and `app_roles` (migration 0400). Grey: `audit_log` and `idempotency_keys`, which have no foreign keys.
- Each line is a foreign key from the many side to the one side, labelled with the column: a `team_members` row points to one team and one user, a project to one team, a task to one project (and to users through `assignee_id` and `created_by`), a comment to one task and one author. `teams.created_by`, `projects.created_by` and `tasks.created_by` also point to `users` (written in the boxes, not drawn).
- `app_roles.user_id` equals `users.id` but has no foreign key on purpose, like the platform's `users` table has none to `auth.users`. `audit_log` is filled by triggers; `rate_limits` is `UNLOGGED`.

Additions of this capstone:

| Migration | Adds |
|-----------|------|
| `20261201000200_api_support` | `rate_limits` (UNLOGGED), `rate_limit_hit`, `purge_rate_limits`, `ensure_user` (creates the `users` row from the token on first use), grants for `tasks_app` |
| `20261201000300_rls_and_exposure` | RLS on all tables, schema `private` with `is_admin`, `can_see_team`, `can_see_project`, `can_see_task`, `SELECT` grants and policies for `authenticated`, permissive policies for `tasks_app`, revokes on the platform functions |
| `20261201000400_access_token_hook` | `app_roles` (global role per user), `custom_access_token_hook` |
| `20261201000500_production_hardening` | `pg_trgm` moved to `extensions`, `pg_cron` jobs |

| Role | Privileges |
|------|-----------|
| `postgres` | owner of everything; runs migrations |
| `tasks_app` (login) | CRUD on the tables, `EXECUTE` on the platform functions, `SELECT` and `INSERT` on `audit_log` only; passes every policy |
| `authenticated`, `anon` | `authenticated`: `SELECT` on `teams`, `team_members`, `projects`, `tasks`, `comments` and three columns of `users`, filtered by RLS; `anon`: nothing |
| `supabase_auth_admin` | `SELECT` on `app_roles`, `EXECUTE` on the hook |

User ids: `users.id` is the token's `sub`. In mode `supabase` the fixture users get the seed ids through the admin API; in mode `oidc` the Keycloak realm already uses them.

## 6. API design
The contract is `openapi.yaml` of the platform. Where it leaves room, this backend decides as follows (they match the other backends where possible).

| Topic | Decision |
|-------|----------|
| Base URL | `http://localhost:8000` locally (proxy); hosted `https://<ref>.supabase.co/functions/v1/api` |
| Unknown path, wrong method | 404 `not-found`; 405 `method-not-allowed` with `Allow` |
| Malformed path id or query value | 400 `bad-request` (platform 12.1); the Go backend answers 404 for a bad path id |
| Wrong `Content-Type` on a body | 415 `unsupported-media-type` (`application/json` and `application/merge-patch+json` are accepted) |
| Unknown JSON field, wrong type | 422 with `errors[].pointer` (the RUBRIC row; platform 12.1 says 400, see CONTRACT-NOTES) |
| Body over 1 MiB | 413 `payload-too-large` |
| Database down | 503 `service-unavailable` with `Retry-After: 5`; `/health` answers 503 `degraded` |
| `If-Match` | a quoted version only; anything else is 400; `*` is not supported |
| `archived=true` on the project list | includes archived projects next to active ones |
| Idempotent create while the first request runs | waits, then replays (ADR-10) |
| Replayed response body | the stored `jsonb` document: same data, key order may differ |

Order of checks in a handler: token (401) then scope (403) then rate limit (429, runs earlier in the pipeline) then team access (404, 403) then `If-Match` presence (428) then body (415, 413, 400, 422) then version (412) then the statement (409, 422). Creates read and validate the body before the team check, because the idempotency record is written in the same transaction.

SQLSTATE to problem: `TS404` 404, `TS409` 409, `TS412` 412, `TS422` 422, `23505` 409, `23503` 23514 22001 422, connection errors and `57P01`, `57P03`, `08xxx` 503, everything else 500 with a generic detail (the cause goes to the log with the trace id).

## 7. Identity and security design
### 7.1 Token modes
**Diagram 4: token modes.** Open [diagrams/04-token-modes.drawio](diagrams/04-token-modes.drawio) (same viewer as diagram 1).

How to read it:
- Blue is mode `supabase`: curl, scripts or your own `supabase-js` client sign in at Supabase Auth with a password grant; Auth asks the table `app_roles` (through the token hook) for the user's role and signs an ES256 token with audience `authenticated`.
- Yellow is mode `oidc`: the Angular, React, Flutter, C and C++ clients sign in at Keycloak (or Authentik) with PKCE and get an RS256 token with audience `tasks-api`.
- Both token kinds go to the Edge Function as bearer tokens. `auth.ts` gets the public keys (dashed arrows: the injected key set or a fetch from the issuer of the configured mode), checks issuer, audience, expiry and the algorithm list, and produces one `Principal` (`sub`, roles, scopes).

The sequence of both modes:
```mermaid
sequenceDiagram
    autonumber
    participant C as Client or script
    participant A as Supabase Auth
    participant K as Keycloak or Authentik
    participant F as Edge Function api
    Note over C,F: Mode supabase (self-contained)
    C->>A: POST /auth/v1/token?grant_type=password with apikey
    A->>A: custom access token hook adds roles and scope
    A-->>C: ES256 access token, 300 s
    C->>F: request with Authorization Bearer
    F->>F: verify with the injected JWKS (aud authenticated)
    Note over C,F: Mode oidc (clients unchanged)
    C->>K: PKCE sign-in (tasks-web, tasks-mobile, tasks-desktop)
    K-->>C: RS256 access token (aud tasks-api)
    C->>F: request with Authorization Bearer
    F->>K: JWKS once, then cached (10 minutes)
    F->>F: verify, roles from realm_access.roles
```
What Supabase supports, honestly (read 2026-12-01): the Data API, Storage and Realtime accept third-party tokens from Clerk, Firebase Auth, Auth0, AWS Cognito, WorkOS and **any OIDC provider (custom OIDC)** if the issuer is **https**, the keys are asymmetric with a `kid`, and the token has `role: authenticated`; the CLI has **no** option for custom OIDC, so it does not work locally. Our function does not use that feature: it verifies tokens itself, so Keycloak or Authentik tokens work for the contract in both local and hosted setups, but they do **not** pass the Data API (`auth.uid()` is empty), which is acceptable because the Data API is read-only convenience, not the contract.

| Claim | Mode `supabase` | Mode `oidc` |
|-------|-----------------|-------------|
| `iss` | `http://127.0.0.1:54321/auth/v1` (pinned by `jwt_issuer`) | `http://localhost:8180/realms/tasksteams` (Authentik: `http://localhost:9000/application/o/tasks-teams/`) |
| `aud` | `authenticated` | `tasks-api` |
| `sub` | the user id (= `users.id`) | the same ids |
| roles | `roles` array from the hook | `realm_access.roles` |
| scopes | `scope` string from the hook, derived from the role | `scope` string chosen by the client |
| algorithms accepted | `ES256`, `RS256` | `RS256` |

Roles and scopes are as in the platform: `admin`, `member`; `tasks:read`, `tasks:write`, `tasks:admin`. Fixture users (fake passwords): alice (`alice-local-fake`, admin, `alice@tasksteams.test`), bob (`bob-local-fake`, member), carol (`carol-local-fake`, member).

### 7.2 Secrets and keys
| Secret | Where it lives | Who may read it |
|--------|----------------|-----------------|
| service role and secret key | the local stack prints them; `scripts/create_fixture_users.py` reads them from `supabase status` | that one script. Never a client, never the function, never Git |
| publishable key | `supabase status`; sent as `apikey` by scripts | public by design (still needs RLS) |
| ES256 private key | `supabase/signing_keys.json` (git-ignored); hosted: managed by Supabase | Auth only |
| `tasks_app` password | `supabase/functions/.env` (git-ignored) locally; `supabase secrets set` hosted | the function |
| fixture passwords | `.env.example` (fake) | everyone |

### 7.3 OWASP API Security Top 10 (2023)
| Risk | Mitigation here |
|------|-----------------|
| API1 Broken object level authorization | Every object read or write resolves its team and checks membership; strangers get 404; the Data API is filtered by RLS; UUID ids |
| API2 Broken authentication | Asymmetric signing, `iss`, `aud`, `exp`, algorithm allow-list, 5 minute tokens, sign-up closed, brute-force limits of Auth (`auth.rate_limit`) |
| API3 Broken object property level authorization | Strict field lists (unknown field gives 422); id, version, timestamps and `createdBy` are never writable; `users` exposes three columns to the Data API |
| API4 Unrestricted resource consumption | `limit` at most 100, field length limits, 1 MiB body, Postgres rate limit, hosted CPU and memory limits |
| API5 Broken function level authorization | `need(scope)` on every route plus role and team checks; platform functions not executable by users |
| API6 Unrestricted access to sensitive business flows | Idempotency keys; team creation is admin only |
| API7 Server-side request forgery | The only outgoing request is the JWKS fetch from a configured URL |
| API8 Security misconfiguration | Sign-up closed, unused services off, exact CORS origins, no `service_role` in code, security headers, `verify_jwt` off only because the function verifies itself, advisors run in chapter 06 |
| API9 Improper inventory management | One function, one `/v1` prefix, the contract file; migrations in Git |
| API10 Unsafe consumption of APIs | Tokens accepted only from the configured issuer; every input validated before SQL; SQL is parameterised |

### 7.4 Threat table
| Threat | Entry point | Mitigation | Residual risk |
|--------|-------------|------------|---------------|
| Forged or replayed token | `Authorization` header | JWKS signature, `iss`, `aud`, `exp`; 5 minute life | revocation waits for expiry (the JWKS cache is 10 minutes after a key revocation) |
| A user calls a platform function with a chosen actor | PostgREST `rpc` | `REVOKE` from PUBLIC, `anon`, `authenticated`; test `02_rls.test.sql` | a new function created without a revoke is exposed: always revoke in the same migration |
| Data API reads another team's rows | `/rest/v1/...` | RLS policies with `private.can_see_*`, column grant on `users` | policy mistakes: pgTAP matrix |
| Service key leak | clients, logs, Git | key used by one script; `prod_check.py` scans the production file; `.gitignore` | a developer pastes it somewhere: rotate with the signing-keys and API-keys pages |
| Scope and role are not independent in mode `supabase` | the hook | admin scope only for admins; documented | a bug in the hook grants too much: test the hook output |
| Rate-limit bypass by spoofed `X-Forwarded-For` (anonymous bucket) | any request without a token | authenticated callers are keyed by user id | anonymous callers share a bucket when the gateway hides the client address |
| SQL injection | any parameter | only static SQL with `$n` placeholders; column names come from a map | none known |
| Lost update | two editors | `If-Match` and `FOR UPDATE` | none |
| Audit tampering | `tasks_app` | no `UPDATE` or `DELETE` right on `audit_log` | the `postgres` role can still change it |
| Cross-site calls from a hostile page | browsers | exact CORS origins at both layers; tokens are not cookies | a client stores tokens badly (client capstones) |
| Denial of service | public function URL | rate limit, body limit, Supabase platform limits | a determined attacker needs a WAF or captcha in front (out of scope) |

## 8. Project structure
```text
capstones/backend-supabase/
  README.md  TDD.md  GLOSSARY.md  VERSIONS.md  CONTRACT-NOTES.md
  diagrams/NN-name.drawio                                 five draw.io diagrams
  tutorials/phase-N-slug/NN-slug.md                       six chapters
  source/phase-N-slug/PACK-README.md
  source/phase-N-slug/NN-slug/{code, exercise/{starter,solution}, verify.json}
  source/phase-5-production/06-production-hardening/code/    the finished project
    supabase/config.toml  seed.sql  signing_keys.json (generated, ignored)
    supabase/migrations/20261201000{100,200,300,400,500}_*.sql
    supabase/tests/database/0{1,2,3}_*.test.sql
    supabase/functions/api/{index,config,problem,auth,db,http,access,idempotency,middleware,errors}.ts, deno.json
    supabase/functions/api/routes/{platform,teams,projects,tasks,comments,audit}.ts
    supabase/functions/.env.{supabase,oidc}.example        (copy one to supabase/functions/.env)
    docker-compose.yml  proxy/Caddyfile  .env.example  .env.production.example
    scripts/{supabase_env,make_signing_key,create_fixture_users,inspect_token,use_mode,conformance,conformance_supabase,check_clients,prod_check}.py
    clients/{angular,react,flutter,desktop}/...
```
Each phase pack holds the whole project at that point. The platform files that this capstone reuses: `schema.sql` (migration 0100), `seed.sql` (plus `app_roles`), `conformance.py` (unchanged copy). `openapi.yaml` is **not** copied: use the platform's file.

| Variable | Default | Used by |
|----------|---------|---------|
| `AUTH_MODE` | `supabase` | function: `supabase` or `oidc` |
| `TOKEN_ISSUER`, `TOKEN_AUDIENCE` | per mode (section 7.1) | function, scripts |
| `JWKS_URL` | injected keys (supabase) / required (oidc) | function |
| `TASKS_APP_PASSWORD` or `TASKS_APP_DATABASE_URL` | `tasks_app_local_only` (fake) / full URL for hosted | function |
| `PUBLIC_BASE_URL` | `http://localhost:8000` | function (`Location` header) |
| `CORS_ORIGINS` | `http://localhost:4200,http://localhost:5173` | function |
| `RATE_LIMIT_PER_MINUTE`, `RATE_LIMIT_ANONYMOUS_PER_MINUTE` | `100`, `30` | function |
| `API_URL`, `PUBLISHABLE_KEY`, `SECRET_KEY`, `SERVICE_ROLE_KEY` | from `supabase status -o env` | scripts |
| `BASE_URL`, `POSTGRES_PORT`, `SMOKE_*_PASSWORD` | `http://127.0.0.1:8000`, `54322`, fake | conformance |

## 9. Delivery plan (phases)
Everything is in one zip, `packs/backend-supabase.zip`; unzip it once and open the phase folder (see the [README](README.md#get-the-code)).

| Phase | Title | Chapter | Time | Requirement ids | Exit check | Pack folder (in the zip) |
|-------|-------|---------|------|-----------------|---------------------------|------|
| 1 | Project and schema | 01 The project, the baseline migration and the seed | 90 min | S-01, S-02, S-03, S-05, S-23 | `supabase test db` | `backend-supabase/phase-1-project-and-schema/` |
| 2 | Auth and RLS | 02 Auth, the token hook and row level security | 120 min | S-03, S-04, S-06, S-07, S-20, S-23 | `inspect_token.py --user bob` | `backend-supabase/phase-2-auth-and-rls/` |
| 3 | API | 03 The API core: Hono, tokens, problems, teams | 120 min | S-08 to S-11, S-14 to S-18, S-25 | `curl` health, 401, 405 | `backend-supabase/phase-3-api/` |
| 3 | API | 04 The API resources: projects, tasks, comments, audit | 120 min | S-08, S-10, S-12, S-13, S-15 | curl runs of the chapter | (same folder) |
| 4 | Conformance and clients | 05 Conformance in two token modes and the client switch | 90 min | S-18, S-19, S-21 | `18 passed, 0 failed` | `backend-supabase/phase-4-conformance-and-clients/` |
| 5 | Production | 06 Production hardening: secrets, hosting, limits, backups | 90 min | S-17, S-20, S-22, S-23, S-26 | `prod_check.py`, `18 passed` again | `backend-supabase/phase-5-production/` |

## 10. Verification plan
What a human checks, per chapter (the commands and expected lines are in the chapters; the whole-project run is in the [README](README.md#check-it-works)). The code has not been run end to end yet: the first person who runs a chapter should note any line that differs.

| Chapter | Human check | Tag |
|---------|-------------|-----|
| 01 | `supabase start` succeeds with the `config.toml` keys of this capstone (no "unknown key" warning); `supabase test db` passes | [manual] |
| 02 | the hook URI form `pg-functions://postgres/public/custom_access_token_hook` is accepted; `signing_keys.json` makes Auth publish a JWKS with one ES256 key; `inspect_token.py` passes | [manual] |
| 03 | the function boots (no import or type error), `SUPABASE_JWKS` and `SUPABASE_DB_URL` exist in the container, `host.docker.internal` works from Caddy, the 401 answer is problem details, not the gateway's | [manual] |
| 04 | every route answers as the contract says; the keyset cursor does not skip or repeat rows when two rows share a second | [manual] |
| 05 | `conformance_supabase.py` ends with `18 passed, 0 failed`; with Keycloak (`use_mode.py oidc`) and `POSTGRES_PORT=54322` the platform script also ends with `18 passed, 0 failed`; a real browser sign-in on a web client works against port 8000 | [manual] |
| 06 | `prod_check.py` on a filled file passes; a hosted deploy works with the documented commands | [manual] |
| all | read the SQL and the TypeScript once for injection, missing checks and secrets | [review] |

## 11. Deployment and operations
**Diagram 5: hosted deployment.** Open [diagrams/05-hosted-deployment.drawio](diagrams/05-hosted-deployment.drawio) (same viewer as diagram 1).

How to read it:
- Your computer (dashed) runs the Supabase CLI 3.5.0: `db push --remote` applies the migrations, `secrets set` stores the function settings, `functions deploy api` uploads the function.
- The grey box is the hosted project; `[ref]` stands for your project reference (`<ref>` in the text). Clients call the https gateway `https://<ref>.supabase.co/functions/v1/api`, which runs the Edge Function `api` (`verify_jwt = false`, the function verifies tokens itself).
- The function reads its secrets at run time and reaches Postgres as `tasks_app` through the transaction pooler (port 6543) with `TASKS_APP_DATABASE_URL`; it fetches public keys from Supabase Auth (`JWKS_URL`) or, in mode `oidc`, from your own https Keycloak or Authentik (dashed).

Local ports:

| Host port | Used by | Notes |
|-----------|---------|-------|
| 8000 | Caddy proxy (`127.0.0.1` only) | the contract's base URL |
| 54321 | Supabase API gateway | Auth, Data API, Functions |
| 54322 | Postgres | `postgresql://postgres:postgres@127.0.0.1:54322/postgres` (local default) |
| 54323 | Studio | |
| 8180, 9000, 5432 | Keycloak, Authentik, platform Postgres | unchanged; may run next to this stack |
| 4200, 5173 | Angular, React dev servers | |

Commands: `supabase start`, `supabase status`, `supabase stop`, `supabase stop --no-backup` (deletes data), `supabase db reset` (re-runs migrations and the seed, empties Auth: run `create_fixture_users.py` again), `supabase test db`, `docker compose -p tasksteams-supabase up -d --wait` and `down -v --remove-orphans` for the proxy. Logs: `docker logs` of the edge runtime container, or the Studio log pages. Hosted: see chapter 06 (`link`, `db push`, `functions deploy api`, `secrets set`, signing keys, backups, limits).

## 12. Risks, open questions, decisions
| Risk or question | Impact | Mitigation / decision |
|------------------|--------|-----------------------|
| The code has not been run end to end yet | Typos, wrong key names, wrong output | Every chapter has the draft notice; the first run of each chapter is the check (section 10) |
| CLI 3.5.0 is a rewrite (TypeScript); config keys and defaults changed (for example `auto_expose_new_tables`, `jwt_issuer`, `config.jsonc`) | `config.toml` keys may be warned about | Every key was compared with the CLI 3.5.0 template (tag `v3.5.0`); `supabase config validate` (chapter 01) reports any key it does not accept |
| Local default signing keys are HS256 | Tokens cannot be verified with a JWKS | `signing_keys_path` plus `make_signing_key.py` (chapter 02); mode `supabase` fails loudly without it (`check_keys`) |
| `SUPABASE_JWKS` or `SUPABASE_DB_URL` not present locally in the form assumed | The function cannot start | The secrets and development-environment guides list both as default variables; locally the database host is `supabase_db_<project>`, which postgres.js cannot resolve, so `config.ts` replaces it with `db`. Fallbacks: `JWKS_URL`, `TASKS_APP_DATABASE_URL`. If the function logs `missing environment variable`, the message names the variable |
| Token hook URI form and hook signature | Tokens without `roles` and `scope` | `inspect_token.py` fails on the claim check; docs example uses the same signature |
| `host.docker.internal` from the proxy and the function (Docker Desktop yes; Linux needs host-gateway and ports published on all interfaces) | 502 from the proxy; no Keycloak keys | `extra_hosts: host-gateway`; Linux notes in chapters 03 and 05 |
| Local gateway CORS `*` | Browser sees two allow-origin headers | The proxy strips the gateway's headers (ADR-12) |
| Edge Function CPU limit 2 s per worker | Hosted timeouts under load | Keep SQL in the database; measure (chapter 06) |
| Clients and a base URL with a path (`/functions/v1/api`) | Hosted use of generated clients | Test once; a custom domain removes the path |
| Idempotency waits instead of 409 | Differs from the contract text | Documented in CONTRACT-NOTES |
| Supabase Auth cannot be the PKCE sign-in for the existing clients | Clients cannot use Auth tokens | Mode `oidc` (ADR-4); a Supabase-native client is a stretch exercise |
| Open: Authentik discovery host (`host.docker.internal:9000`) and `iss` with the trailing slash | Mode `oidc` with Authentik fails | The `.env.oidc.example` comment shows the values; verify in chapter 05 |

## 13. References
- Supabase CLI getting started, config reference and releases: https://supabase.com/docs/guides/local-development/cli/getting-started, https://supabase.com/docs/guides/local-development/cli/config, https://github.com/supabase/cli/releases (v3.5.0, 2026-12-01); CLI source at tag `v3.5.0`: `apps/cli/src/shared/init/testdata/templates/config.toml`, `apps/cli/src/commands/start/templates/kong.yml.ts`, `apps/cli/src/commands/gen/signing-key/signing-key.handler.ts`; config file formats https://supabase.com/docs/guides/local-development/cli/config-formats
- Edge Functions: routing https://supabase.com/docs/guides/functions/routing, securing https://supabase.com/docs/guides/functions/auth, authorization headers https://supabase.com/docs/guides/functions/auth-headers, secrets and default variables https://supabase.com/docs/guides/functions/secrets, Postgres https://supabase.com/docs/guides/functions/connect-to-postgres, limits https://supabase.com/docs/guides/functions/limits
- Auth: JWTs https://supabase.com/docs/guides/auth/jwts, signing keys https://supabase.com/docs/guides/auth/signing-keys, custom access token hook https://supabase.com/docs/guides/auth/auth-hooks/custom-access-token-hook, third-party auth https://supabase.com/docs/guides/auth/third-party/overview and https://supabase.com/docs/guides/auth/third-party/custom-oidc; admin `POST /admin/users` (GoTrue source `internal/api/admin.go`, field `id`)
- Backups: https://supabase.com/docs/guides/platform/backups
- Hono https://hono.dev, jose https://github.com/panva/jose, postgres.js https://github.com/porsager/postgres, Caddy https://caddyserver.com/docs/, PostgreSQL 17 RLS https://www.postgresql.org/docs/17/ddl-rowsecurity.html
- RFC 9457, RFC 7396, RFC 9110, RFC 7517 (JWK), RFC 8725, OWASP API Security Top 10 2023: links in the [platform TDD](../platform/TDD.md#13-references)

---
track: capstone
level: 201
phase: 5
phase_name: production
lesson: 06
title: "Production hardening: secrets, hosting, limits and backups"
time: 90 min
prerequisites: [capstone-backend-supabase-05]
versions: { supabase_cli: "3.5.0", postgres: "17", python: "3.10+" }
verified: not yet run
source: capstones/backend-supabase/source/phase-5-production/06-production-hardening/
assets: []
---

# 06. Production hardening: secrets, hosting, limits and backups

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
By the end of this lesson you will be able to:
- **write** a hardening migration (extension schema, scheduled clean-up) and **test** it;
- **fill and check** the production settings, and **explain** where each secret lives and who can read it;
- **list** the steps to host this project on Supabase (link, push, signing keys, role password, secrets, deploy) and **name** what the platform limits mean for the design;
- **plan** backups and a restore test, including the role password that backups do not hold.

## Recap
1. Which two modes can the function verify tokens in? <details><summary>Answer</summary>`supabase` (tokens from Supabase Auth, ES256 or RS256, audience `authenticated`) and `oidc` (Keycloak or Authentik, RS256, audience `tasks-api`).</details>
2. Who may use the secret and service role keys in this project? <details><summary>Answer</summary>One script, `create_fixture_users.py`, locally. No client, no function, no Git.</details>
3. Why does the proxy strip CORS headers from the gateway's answer locally? <details><summary>Answer</summary>The local gateway adds `Access-Control-Allow-Origin: *`, which would overwrite the allow-list.</details>

## Why it matters
A shop that works on the opening day is not yet a shop that stays safe: doors need keys, the till needs a safe, and somebody must know what to do after a fire. For an API that means: secrets in a secret store, no fake passwords left from the lessons, known limits, backups that have been **restored at least once**, and a short list somebody can tick before going live. Supabase takes over much of the operation (servers, patches, backups), but it does not choose your settings.

## What you will build
- Migration 0500: move `pg_trgm` out of `public` and schedule clean-up with `pg_cron`.
- `03_hardening.test.sql`: two pgTAP checks.
- `.env.production.example` and `scripts/prod_check.py`: the settings of a hosted project and a gate that checks a filled copy.
- One line in `middleware.ts` (HSTS), the hosting steps and a backup plan.

Expected end state (expected output, not yet run): `prod_check.py --file .env.production.example` prints `3 passed, 4 failed` (the template still has placeholders); with a filled file it prints `7 passed, 0 failed`; the 18 conformance checks still pass.

## Before you start
- Chapter 05 done (folder `tasksteams-supabase`), or unzip `packs/backend-supabase.zip` and open `backend-supabase/phase-5-production/06-production-hardening/code` (README, "Get the code").
- Tools, checked in a terminal: Docker Desktop running (`docker compose version`); `supabase --version` prints `3.5.0`; `python --version` prints `Python 3.10` or newer (Windows: `py --version`); `curl.exe --version` (macOS and Linux: `curl --version`) prints `curl 8...`.
- To follow the hosting part for real you need a Supabase account (https://supabase.com/dashboard) and a project. The free plan is enough to try, but note: the free plan has no daily backups to download (use `db dump`) and may pause inactive projects. For Step 3 of the checklist you also need either `psql` (the PostgreSQL command-line client: https://www.postgresql.org/download/ ; the Windows installer lets you select only **Command Line Tools**; check with `psql --version`) or the **SQL Editor** of the dashboard, which needs nothing installed. Nothing in this chapter is required for the local tests.
- Time: 90 minutes. The hosted deployment adds time; it is a checklist you can do later.
- Source pack (optional): every new file is shown in full in this lesson. The finished code, the exercise starter and the solution are in your clone under `capstones/backend-supabase/source/phase-5-production/06-production-hardening/`. Files unchanged from chapter 05 are not repeated.

## Steps
### Step 1. The hardening migration
**File: `supabase/migrations/20261201000500_production_hardening.sql`**
```sql
-- Chapter 06: what the Supabase advisors and a production review ask for.

-- 1. Extensions do not belong in public: the Data API would expose their functions. The GIN index on tasks.title keeps working.
ALTER EXTENSION pg_trgm SET SCHEMA extensions;

-- 2. Housekeeping with pg_cron, only where the extension is available: expired idempotency keys and old rate-limit counters.
DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM pg_available_extensions WHERE name = 'pg_cron') THEN
        CREATE EXTENSION IF NOT EXISTS pg_cron WITH SCHEMA pg_catalog;
        PERFORM cron.schedule('purge-idempotency-keys', '17 * * * *', 'SELECT public.purge_expired_idempotency_keys()');
        PERFORM cron.schedule('purge-rate-limits', '*/15 * * * *', 'SELECT public.purge_rate_limits()');
    END IF;
END
$$;
```
- The baseline (migration 0100) ran `CREATE EXTENSION pg_trgm` in `public`. An extension in `public` puts its functions where the Data API can see them; Supabase's security advisor warns about it. `ALTER EXTENSION ... SET SCHEMA extensions` moves it. The GIN index that speeds up `LIKE '%text%'` on task titles refers to the operator class by identity, so it keeps working, and `extensions` is on the `search_path` (`extra_search_path` in `config.toml`). We do **not** edit migration 0100: the move is a new migration.
- `pg_cron` runs SQL on a schedule inside the database. The `DO` block does nothing if the extension is not available in your image (so the migration cannot fail the whole `db reset`). `cron.schedule(name, cron expression, command)`: every hour at minute 17 purge expired idempotency keys (they live 24 hours, so the table does not grow forever), every 15 minutes purge old rate-limit counters. Re-running the migration on a database that already has the jobs is harmless in `pg_cron` 1.4 and later because a job with the same name is updated.

**File: `supabase/tests/database/03_hardening.test.sql`**
```sql
begin;
create extension if not exists pgtap with schema extensions;
select plan(2);

select is(
    (select n.nspname::text from pg_extension e join pg_namespace n on n.oid = e.extnamespace where e.extname = 'pg_trgm'),
    'extensions',
    'pg_trgm lives in the extensions schema'
);
select is(
    (select count(*)::int from information_schema.role_table_grants where table_schema = 'public' and grantee = 'anon'),
    0,
    'anon has no table privileges in public'
);

select * from finish();
rollback;
```
The second check is a safety net for the whole project: if a future migration grants a table to `anon`, this test fails. Add tests like it for every rule you rely on.

### Step 2. One more security header
Hosted traffic always uses https, so the browser can be told to refuse plain http for a year. In `middleware.ts`, function `trace`, add one line after the `Content-Security-Policy` line (the rest of the file is as in chapter 03):

**File: `supabase/functions/api/middleware.ts` (the changed region)**
```ts
  c.header('Content-Security-Policy', "default-src 'none'; frame-ancestors 'none'")
  if (config.publicBaseUrl.startsWith('https://')) c.header('Strict-Transport-Security', 'max-age=31536000; includeSubDomains')
```
`Strict-Transport-Security` (HSTS) is only sent when `PUBLIC_BASE_URL` is https, so local http development is not affected.

### Step 3. The production settings template
**File: `.env.production.example`**
```text
# Template for `supabase secrets set --env-file .env.production` (hosted project). Copy to .env.production, fill every <placeholder>, never commit it.
# Secret names must not start with SUPABASE_ (reserved); SUPABASE_URL, SUPABASE_JWKS and SUPABASE_DB_URL are injected by the platform.
AUTH_MODE=supabase
TOKEN_ISSUER=https://<ref>.supabase.co/auth/v1
TOKEN_AUDIENCE=authenticated
# Fetch the public keys instead of using the injected copy, so a key rotation needs no redeploy.
JWKS_URL=https://<ref>.supabase.co/auth/v1/.well-known/jwks.json
# The limited role through the transaction pooler: the user name carries the project ref.
TASKS_APP_DATABASE_URL=postgresql://tasks_app.<ref>:<password>@<pooler-host>:6543/postgres
# The address clients use: the function URL (or your custom domain in front of it).
PUBLIC_BASE_URL=https://<ref>.supabase.co/functions/v1/api
CORS_ORIGINS=https://app.example.com
RATE_LIMIT_PER_MINUTE=100
RATE_LIMIT_ANONYMOUS_PER_MINUTE=30
```
- `<ref>` is your project reference (20 letters, in the dashboard URL and the project settings).
- `TOKEN_ISSUER` and `JWKS_URL` are the hosted forms of the local ones: `https://<ref>.supabase.co/auth/v1` and its `/.well-known/jwks.json`. Setting `JWKS_URL` makes the function fetch and cache the keys (10 minutes) instead of using the copy injected at deploy time, so a key rotation needs no redeploy. The JWT docs ask you not to cache keys longer than that.
- `TASKS_APP_DATABASE_URL` is a full URL because `SUPABASE_DB_URL` logs in as `postgres`. For a function the **transaction pooler** (port 6543) is the usual choice: each Edge Function worker opens its own few connections, and many workers can exceed the database's connection limit without a pooler. The user name of a pooled connection is `<role>.<ref>`. Copy the exact host and port from the project's **Connect** dialog (the host depends on the region). `prepare: false` in `db.ts` is what makes postgres.js work behind it.
- `PUBLIC_BASE_URL` is what clients use and what ends up in `Location` headers: `https://<ref>.supabase.co/functions/v1/api` (a base URL with a path prefix) or your own domain in front of it.
- `CORS_ORIGINS` lists the **real** origins of your web apps, https only.

### Step 4. The pre-deployment gate
**File: `scripts/prod_check.py`**
```python
#!/usr/bin/env python3
"""Check a production settings file before `supabase secrets set`. Standard library only.

  python scripts/prod_check.py --file .env.production.example

Every check prints PASS or FAIL. Exit code 0 means the file is ready; the template itself fails on purpose
because its <placeholders> are not filled in yet.
"""
import argparse
import sys
from urllib.parse import urlparse


def parse(text):
    values = {}
    for line in text.splitlines():
        line = line.strip()
        if line and not line.startswith("#") and "=" in line:
            key, _, value = line.partition("=")
            values[key.strip()] = value.strip()
    return values


def https_url(value):
    return value.startswith("https://") and "<" not in value and urlparse(value).hostname is not None


def cors_ok(value):
    origins = [item.strip() for item in value.split(",") if item.strip()]
    return bool(origins) and all(
        origin != "*" and https_url(origin) and urlparse(origin).hostname not in ("localhost", "127.0.0.1") and urlparse(origin).path == ""
        for origin in origins
    )


def database_ok(value):
    parts = urlparse(value)
    return (
        parts.scheme == "postgresql" and "<" not in value and (parts.username or "").startswith("tasks_app")
        and parts.password not in (None, "", "tasks_app_local_only", "postgres")
    )


def checks(values):
    return [
        ("AUTH_MODE is supabase or oidc", values.get("AUTH_MODE") in ("supabase", "oidc")),
        ("TOKEN_ISSUER is a filled-in https URL", https_url(values.get("TOKEN_ISSUER", ""))),
        ("JWKS_URL is a filled-in https URL", https_url(values.get("JWKS_URL", ""))),
        ("PUBLIC_BASE_URL is a filled-in https URL", https_url(values.get("PUBLIC_BASE_URL", ""))),
        ("CORS_ORIGINS has only https origins, no wildcard, no localhost", cors_ok(values.get("CORS_ORIGINS", ""))),
        ("TASKS_APP_DATABASE_URL uses the tasks_app role and a real password", database_ok(values.get("TASKS_APP_DATABASE_URL", ""))),
        ("no SUPABASE_ names and no service key in the file", not any(key.startswith("SUPABASE_") for key in values)
         and not any("service_role" in value or "sb_secret_" in value for value in values.values())),
    ]


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--file", default=".env.production", help="the settings file to check")
    args = parser.parse_args()
    try:
        with open(args.file, encoding="utf-8") as handle:
            values = parse(handle.read())
    except OSError as err:
        print(f"cannot read {args.file}: {err}")
        return 2
    results = checks(values)
    for name, passed in results:
        print(("PASS  " if passed else "FAIL  ") + name)
    failed = sum(1 for _, passed in results if not passed)
    print(f"{len(results) - failed} passed, {failed} failed")
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
```
Run it on the template: it must fail (the placeholders are still there), which proves the gate works.
```bash
python scripts/prod_check.py --file .env.production.example
```
Expected output (derived from the code; exit code 1):
```text
PASS  AUTH_MODE is supabase or oidc
FAIL  TOKEN_ISSUER is a filled-in https URL
FAIL  JWKS_URL is a filled-in https URL
FAIL  PUBLIC_BASE_URL is a filled-in https URL
PASS  CORS_ORIGINS has only https origins, no wildcard, no localhost
FAIL  TASKS_APP_DATABASE_URL uses the tasks_app role and a real password
PASS  no SUPABASE_ names and no service key in the file
3 passed, 4 failed
```
The checks encode the rules of this chapter: https everywhere, no wildcard or local origin in CORS, the database URL uses the limited role with a password that is not one of the lesson's fake ones, and no reserved or powerful names in the file.

### Step 5. Predict, then test the database and the limiter
**Predict before you run.** With `RATE_LIMIT_ANONYMOUS_PER_MINUTE=3`, five `GET /health` requests within a minute: how many answer 200, and what do the others return? Write your answer down.

1. Apply the migration, create the users and run all database tests. **Terminal (folder `tasksteams-supabase`)**:
   ```bash
   python scripts/make_signing_key.py
   python scripts/use_mode.py supabase
   supabase stop
   supabase start
   supabase db reset
   python scripts/create_fixture_users.py
   supabase test db
   ```
   (Windows: `py` instead of `python` if needed. `db reset` applies migration 0500. The first two scripts print `wrote supabase/signing_keys.json with 1 ES256 key (git-ignored, never commit it)` or `kept ...`, and `mode supabase: copied .env.supabase.example to .env; restart the stack (supabase stop, supabase start)`; `create_fixture_users.py` ends with `fixture users ready: 3`.) Expected from `supabase test db` (typical `pg_prove` output):
   ```text
   ./supabase/tests/database/01_schema.test.sql ... ok
   ./supabase/tests/database/02_rls.test.sql ...... ok
   ./supabase/tests/database/03_hardening.test.sql  ok
   All tests successful.
   Files=3, Tests=41, ...
   Result: PASS
   ```
2. Lower the anonymous budget. `use_mode.py` copies the template over `supabase/functions/.env`, so edit the file **after** step 1: open `supabase/functions/.env` and change the line `RATE_LIMIT_ANONYMOUS_PER_MINUTE=30` to `RATE_LIMIT_ANONYMOUS_PER_MINUTE=3`. Save it, then restart so the function reads it, and start the proxy:
   ```bash
   supabase stop
   supabase start
   docker compose -p tasksteams-supabase up -d --wait
   ```
   Expected: `supabase start` ends with `Started supabase local development setup.`; the proxy is `Healthy`.
3. Send five requests within a minute.

   **PowerShell**
   ```powershell
   1..5 | ForEach-Object { curl.exe -s -o NUL -w "%{http_code}`n" http://127.0.0.1:8000/health }
   ```
   **bash**
   ```bash
   for i in 1 2 3 4 5; do curl -s -o /dev/null -w "%{http_code}\n" http://127.0.0.1:8000/health; done
   ```
   Expected output (derived from the code):
   ```text
   200
   200
   200
   429
   429
   ```
4. Put the setting back: `python scripts/use_mode.py supabase` copies the template again (the value is `30` in it), then `supabase stop` and `supabase start`.

**Answer:** three requests are within the budget; the fourth and fifth are refused with `429`, a problem of type `.../rate-limited` and a `Retry-After` of the seconds left in the window. (Locally the gateway may hide the client address, so all anonymous callers can share one bucket.)

## Run it
The checks you can run now are in Step 4 and Step 5. To run the whole local regression: `python scripts/conformance_supabase.py` must still print `18 passed, 0 failed`.

## Hosting on Supabase: the checklist
Every command below comes from the CLI reference and the guides named under "Best practice". Do it once on a throwaway project, in this order.

1. **Create the project** in the dashboard (https://supabase.com/dashboard, **New project**; choose the region near your users; the **database password** you set is for the `postgres` role: put it in a password manager). Note the project ref: it is the 20-letter part of the dashboard address `https://supabase.com/dashboard/project/<ref>` and is also shown under **Project Settings, General, Reference ID**.
2. **Link and push the schema** (folder `tasksteams-supabase`).
   ```bash
   supabase login
   supabase link --project-ref <ref>
   supabase db push --remote
   ```
   `supabase login` opens a browser page to confirm; `supabase link` may ask for the database password of step 1. (CLI 3 names the flag `--remote`; in CLI 2.x it was `--linked`. Use `supabase db push --help` to confirm.) Expected: `db push` lists the migrations it will apply and asks for confirmation; answer `y`. This applies migrations 0100 to 0500. It does **not** run `seed.sql`: the demo data stays on your laptop. If the CLI complains that the remote has migrations your folder does not (or the reverse), read the message; never "fix" it by editing an applied migration.
3. **Replace the fake role password immediately.** Migration 0100 created `tasks_app` with `tasks_app_local_only`. Connect as `postgres` with `psql` (connection string from the dashboard's **Connect** dialog) and run `\password tasks_app`, which asks for the new password twice without echoing it or writing it into your shell history. Use a long random one from your password manager.
4. **JWT signing keys.** In the dashboard open **Settings, JWT signing keys**. The function needs an **asymmetric** key (ES256 or RS256) to be the *current* key, because it verifies with the public key set. New projects may already have one; older ones use the legacy secret and the dashboard offers *Migrate JWT secret* and *Rotate keys*. After rotation, the keys endpoint is cached by the platform edge for 10 minutes: wait at least 20 minutes before revoking the previous key, as the signing-keys page recommends.
5. **Authentication settings** (dashboard **Authentication**): turn **sign-ups off**; set the site URL and exact redirect URLs; configure a real **SMTP** provider (the built-in mail sender is for trying out, with a low hourly limit); set the password rules; review the rate limits; consider a CAPTCHA. Enable the **custom access token hook** `public.custom_access_token_hook` under **Authentication, Hooks** (the local `[auth.hook...]` block is for the CLI stack; `supabase config push` can send the Auth part of `config.toml` to the project, but read what it will change first).
6. **Create your real first administrator**: add the user in **Authentication, Users** (or with the admin API), copy the user's id and run, as `postgres`:
   ```sql
   insert into app_roles (user_id, role) values ('<the user id>', 'admin');
   ```
   Do **not** create alice, bob and carol in production: their passwords are public.
7. **Settings and secrets.** Copy the template and fill it (PowerShell `Copy-Item .env.production.example .env.production`; bash `cp .env.production.example .env.production`): open `.env.production`, replace every `<ref>`, `<password>` and `<pooler-host>`, and the example origin, as described in Step 3. Then:
   ```bash
   python scripts/prod_check.py --file .env.production
   supabase secrets set --env-file .env.production
   ```
   The check must print `7 passed, 0 failed`. Secrets are stored encrypted by the platform and read by the function at run time; a function sees a new secret immediately (no redeploy). Never put `.env.production` under Git.
8. **Deploy the function.**
   ```bash
   supabase functions deploy api
   ```
   The setting `[functions.api] verify_jwt = false` of `config.toml` is used. Then: `curl https://<ref>.supabase.co/functions/v1/api/health` must answer `{"status":"ok",...,"database":"up"}`.
9. **Point the clients at it.** Set the clients' API base URL to `https://<ref>.supabase.co/functions/v1/api` (or your custom domain) and check the presets: `python scripts/check_clients.py --api https://<ref>.supabase.co/functions/v1/api --issuer <your https issuer>` after you edited the files in `clients/`. Mode `oidc` needs your Keycloak or Authentik at an **https** address that the function can reach from the internet (`TOKEN_ISSUER` and `JWKS_URL`). Run the conformance script against the hosted URL with `BASE_URL=https://<ref>.supabase.co/functions/v1/api` once, on a project that has the fixture users **temporarily**, then delete them.
10. **Review the exposure.** In the dashboard open the **Security advisor** and read every finding. Our contract does not use the Data API at all: if you do not need it for anything else, you may switch the Data API off in the project settings; that closes one of the two doors completely.

## What the platform limits mean (read on 2026-12-01)
| Limit | Value | What it means for this design |
|-------|-------|-------------------------------|
| Edge Function memory | 256 MB | fine: no large payloads (body limit is 1 MiB) |
| CPU time per worker | 2 s (does not count waiting for the database) | keep SQL in the database; do not hash or compress big data in the function |
| Request idle timeout | 150 s | a request that waits longer gets 504 |
| Wall-clock per worker | 150 s (free plan), 400 s (paid) | workers are recycled: never keep state in memory |
| Bundle size | 20 MB with the CLI, 5 MB otherwise | our function is small |
| Secrets | up to 100 per project, 48 KiB each, names not starting with `SUPABASE_` | we use about 9 |
| Database connections | depends on the compute size; Edge Functions open their own | use the pooler URL (Step 3); keep `max: 5` or lower |
| Auth | built-in rate limits per IP; email sending limited unless you bring SMTP | tune `auth.rate_limit`, use your own SMTP |

**Measure, do not guess.** The platform target is a p95 under 200 ms on the seed data. Take 25 timed requests and write the numbers down. First run the token block of the [README, "Get a token and call the API by hand"](../../README.md#get-a-token-and-call-the-api-by-hand) (it sets `$TOKEN`), with the local stack and the proxy running:

**PowerShell**
```powershell
1..25 | ForEach-Object { curl.exe -s -o NUL -w "%{time_total}`n" -H "Authorization: Bearer $TOKEN" http://127.0.0.1:8000/v1/me }
```
**bash**
```bash
for i in $(seq 25); do curl -s -o /dev/null -w "%{time_total}\n" -H "Authorization: Bearer $TOKEN" http://127.0.0.1:8000/v1/me; done
```
Expected: 25 numbers (seconds per request, for example `0.043`; your values differ). The first request after a pause includes a cold start; compare it with the others.

## Backups and restore
- **Daily backups** exist for paid plans (7 days on Pro, 14 on Team, 30 on Enterprise); **point-in-time recovery** is an add-on. The free plan has none: take your own with `supabase db dump`.
- A logical backup of the linked project, one command per part (folder `tasksteams-supabase`, project linked): `supabase db dump --remote -f schema.sql` (schema only: the default dump contains **no** data and no custom roles), `supabase db dump --remote --data-only -f data.sql` (data) and `supabase db dump --remote --role-only -f roles.sql` (custom roles). The CLI reference says the dump leaves out Supabase-managed schemas such as `auth` and `storage`, so these files do **not** hold your Auth users: re-create the administrator (checklist step 6) after a restore, or rely on the plan's backups. Keep copies **off** the project's provider and encrypt them: they contain your data.
- **Backups do not contain the passwords of custom roles.** After a restore you must set the `tasks_app` password again (Step 3 of the checklist), or the function cannot connect and answers 503.
- Backups do not include Storage objects (unused here).
- **A backup you never restored is a hope.** Once a quarter: restore into a throwaway project, set the `tasks_app` password, point a copy of the function at it and run the conformance script. Write down how long it took: that is your real recovery time.

## How it works
1. **Layers of defence.** The gateway and Auth have rate limits; the function has a Postgres limiter; the database has RLS and the limited role. A failure in one layer is not a breach.
2. **Secrets.** Local secrets sit in `supabase/functions/.env` (ignored by Git); hosted ones in the platform's secret store; the only strong keys (secret and service role) never enter the function. Secret rotation is "change the value and let the function read it", which is why `JWKS_URL` is set instead of baking keys in.
3. **Limits shape code.** A worker with 2 s of CPU and no state between requests is why the limiter is in Postgres, the keys are cached by `jose` per worker, and the SQL does the heavy work.
4. **Misconception:** "the platform backs up everything". It backs up the **database** (without custom role passwords) on paid plans; code, secrets and configuration live in your repository and your secret store.
5. **Misconception:** "RLS makes the API safe". RLS protects the Data API. The write path is protected by the function's checks and the limited role; both need review.

## Try it
**Rung 1, guided.** The production rule for `CORS_ORIGINS` as a function that lists the problems. Create a folder `try06` next to `tasksteams-supabase`, save the file below in it as `cors_problems.py` (or copy `exercise/starter/cors_problems.py` from your clone), and fill the five TODOs. Run it inside `try06` with `python cors_problems.py` (Windows: `py cors_problems.py`).

**File: `exercise/starter/cors_problems.py`**
```python
"""Exercise 06: the production rule for CORS_ORIGINS as a function that lists the problems."""
from urllib.parse import urlparse


def cors_problems(value):
    """value is the text of CORS_ORIGINS: origins separated by commas. An empty list means it is fine."""
    found = []
    origins = [item.strip() for item in value.split(",") if item.strip()]
    # TODO 1: with no origin at all, add "no origin set"
    for origin in origins:
        # TODO 2: for "*" add f"wildcard: {origin}" and continue with the next origin
        parts = urlparse(origin)
        # TODO 3: when the scheme is not "https" add f"not https: {origin}"
        # TODO 4: when the host name is localhost or 127.0.0.1 add f"local address: {origin}"
        # TODO 5: when the URL has a path (anything after the host and port) add f"not an origin: {origin}"
    return found


if __name__ == "__main__":
    for case in ("https://app.example.com", "*", "http://localhost:4200", "https://a.example.com/path", ""):
        print(f"{case!r}: {cors_problems(case)}")
```
Goal: five lines; the good origin gives `[]`, the others one or two messages.

**Rung 2, change.** Extend `prod_check.py` with an eighth check: `TOKEN_ISSUER` must be the same host as `JWKS_URL`. Predict whether the template passes it (it has placeholders) and what a filled file for mode `oidc` with Keycloak on `https://id.example.com` needs.

**Rung 3, stretch (optional).** Write a restore drill for your project: the commands, what you check afterwards and the time you allow. Decide how often you rehearse it and who does it. No single answer.

<details><summary>Solution (rung 1)</summary>

**File: `exercise/solution/cors_problems.py`**
```python
"""Exercise 06: the production rule for CORS_ORIGINS as a function that lists the problems."""
from urllib.parse import urlparse


def cors_problems(value):
    """value is the text of CORS_ORIGINS: origins separated by commas. An empty list means it is fine."""
    found = []
    origins = [item.strip() for item in value.split(",") if item.strip()]
    if not origins:
        found.append("no origin set")
    for origin in origins:
        if origin == "*":
            found.append(f"wildcard: {origin}")
            continue
        parts = urlparse(origin)
        if parts.scheme != "https":
            found.append(f"not https: {origin}")
        if parts.hostname in ("localhost", "127.0.0.1"):
            found.append(f"local address: {origin}")
        if parts.path:
            found.append(f"not an origin: {origin}")
    return found


if __name__ == "__main__":
    for case in ("https://app.example.com", "*", "http://localhost:4200", "https://a.example.com/path", ""):
        print(f"{case!r}: {cors_problems(case)}")
```
Expected output:
```text
'https://app.example.com': []
'*': ['wildcard: *']
'http://localhost:4200': ['not https: http://localhost:4200', 'local address: http://localhost:4200']
'https://a.example.com/path': ['not an origin: https://a.example.com/path']
'': ['no origin set']
```
An origin is `scheme://host[:port]` and nothing else, so a path makes it "not an origin"; the wildcard stops early (`continue`) because the other rules make no sense for it.
</details>

## Check yourself
1. Why does a restored database need a manual step before the function works again? <details><summary>Answer</summary>Backups do not hold the passwords of custom roles; `tasks_app` needs its password set again.</details>
2. Why is `TASKS_APP_DATABASE_URL` used instead of `SUPABASE_DB_URL` when hosted? <details><summary>Answer</summary>`SUPABASE_DB_URL` logs in as `postgres`; the function must run as the limited `tasks_app`, and through the transaction pooler.</details>
3. Which of the 2 s CPU limit and the 150 s idle timeout does a slow database query count against? <details><summary>Answer</summary>The idle (request) timeout: waiting for the database is not CPU time. CPU time counts only work done in the function.</details>
4. **Predict:** `RATE_LIMIT_ANONYMOUS_PER_MINUTE=3` and five requests in one minute from the same address: statuses? <details><summary>Answer</summary>200, 200, 200, 429, 429.</details>
5. **Find the bug:** a teammate adds the secret `SUPABASE_JWT_SECRET=...` to `.env.production`. What happens? <details><summary>Answer</summary>The platform rejects secret names that start with `SUPABASE_` (reserved), and the legacy shared secret must not be copied around anyway; `prod_check.py` fails the file.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| `supabase secrets set` refuses a name (typical) | the name starts with `SUPABASE_` | rename it; the platform injects those itself |
| function answers `503` after a restore or a password change | `tasks_app` password differs from the secret | `\password tasks_app` and update `TASKS_APP_DATABASE_URL` |
| `401` for every request after a key rotation | the old key was revoked before clients refreshed, or the keys are cached | keep the old key until its tokens expired; wait 20 minutes; JWKS cache is 10 minutes |
| `error: could not connect` / `too many connections` in the function log (typical) | direct connection used, or `max` too high | use the pooler URL on port 6543, lower `max` |
| `db push` says remote migrations are missing locally (typical) | somebody pushed from another machine | pull the migrations into your folder (`supabase migration list`, `db pull`), do not force |
| the browser shows a CORS error only in production | `CORS_ORIGINS` has a trailing slash or `http` instead of `https` | exact origin: `https://app.example.com` |
| `PASS` count is lower than 7 in `prod_check.py` | placeholders left in the file | fill them |

## Best practice
Treat production as a separate environment: its own project, its own secrets, a gate before every deploy, and a restore you have actually rehearsed. Source: Supabase, "Production checklist" https://supabase.com/docs/guides/deployment/going-into-prod and "Database backups" https://supabase.com/docs/guides/platform/backups

## Going further
- Supabase docs: [production checklist](https://supabase.com/docs/guides/deployment/going-into-prod) and [platform performance](https://supabase.com/docs/guides/platform/performance).
- The [capstone rubric](../../../RUBRIC.md) lists what "done" means for a backend, including the reflection you should write.
- Contract gaps found while writing this capstone are in [CONTRACT-NOTES.md](../../CONTRACT-NOTES.md).

## Summary
- You wrote and tested a hardening migration.
- You filled and gated the production settings and explained where each secret lives.
- You listed the hosting steps and what the platform limits mean for the design.
- You planned backups and a restore drill, including the role password they do not hold.

## Next lesson
This is the last chapter. Next: write the reflection of the [rubric](../../../RUBRIC.md), then pair this backend with a client capstone of your choice (README, "Which client works with it").

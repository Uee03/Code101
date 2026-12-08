---
track: capstone
level: 201
phase: 2
phase_name: auth-and-rls
lesson: 02
title: "Auth, the token hook and row level security"
time: 120 min
prerequisites: [capstone-backend-supabase-01]
versions: { supabase_cli: "3.5.0", postgres: "17", python: "3.10+" }
verified: not yet run
source: capstones/backend-supabase/source/phase-2-auth-and-rls/02-auth-and-rls/
assets: []
---

# 02. Auth, the token hook and row level security

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
By the end of this lesson you will be able to:
- **configure** Supabase Auth with an asymmetric signing key, closed sign-up and a custom access token hook;
- **create** the fixture users alice, bob and carol with the platform's user ids, and **inspect** their tokens;
- **write** row level security so that the Data API shows a user only their teams and nothing can be written through it;
- **explain** why the platform's stored functions must not be callable by users, and **test** all of it with pgTAP.

## Recap
1. Why is migration 0100 never edited? <details><summary>Answer</summary>Databases that already ran it will not run it again; changes go into new migrations.</details>
2. What does `begin; ... rollback;` do in a pgTAP file? <details><summary>Answer</summary>It throws all changes of the test away, so the seed stays intact.</details>
3. Which role does the API of this capstone use to reach the database? <details><summary>Answer</summary>`tasks_app`, created by the baseline with limited rights (chapter 03 connects as it).</details>

## Why it matters
A building has a front door for visitors and a service entrance for staff. Supabase gives your database **two** public doors you cannot remove: the Data API (PostgREST) and your own API. If you lock only one, the other is a way in. This chapter does three things: it makes tokens that say who you are (**Auth**), it puts the roles and scopes of the contract into them (**the hook**), and it locks the Data API door so that a user sees only their own teams and can write nothing (**row level security**, RLS).

## What you will build
- `[auth]` settings in `config.toml`: a pinned issuer, a 5 minute token life, an ES256 signing key, sign-up closed, the hook.
- `app_roles` and `custom_access_token_hook` (migration 0400): add `roles` and `scope` to every token.
- RLS on every table, helper functions in a private schema, read-only grants for signed-in users, revokes on the platform functions (migration 0300).
- Scripts: `make_signing_key.py`, `create_fixture_users.py`, `inspect_token.py`, and the helper `supabase_env.py`.
- `02_rls.test.sql`: an RLS matrix in pgTAP.

Expected end state (expected output, not yet run): `inspect_token.py --user bob` ends with `all parity checks passed`, and `supabase test db` prints `Result: PASS` for two files.

## Before you start
- Chapter 01 done (folder `tasksteams-supabase` with migrations 0100 and 0200, the seed and `01_schema.test.sql`), or unzip `packs/backend-supabase.zip` and open `backend-supabase/phase-2-auth-and-rls/02-auth-and-rls/code` (README, "Get the code").
- The stack from chapter 01 stopped (`supabase stop`): you change `config.toml`.
- Tools, checked in a terminal: `supabase --version` prints `3.5.0`; `python --version` prints `Python 3.10` or newer (Windows: `py --version`); `docker compose version` prints `Docker Compose version v2...` with Docker Desktop running. The scripts call `supabase status` and `supabase gen signing-key`, so the CLI must be on the `PATH`.
- Time: 120 minutes. Two sittings: stop after Step 4 (the SQL), continue with the scripts.
- Source pack (optional): every new file is shown in full in this lesson. The finished code, the exercise starter and the solution are in your clone under `capstones/backend-supabase/source/phase-2-auth-and-rls/02-auth-and-rls/`. Files unchanged from chapter 01 are not repeated: `.gitignore`, both migrations 0100 and 0200 and the test `01_schema.test.sql`.
- **Tool:** Docker Desktop running in Linux-container mode. Check it with `docker compose version`.

## Steps
### Step 1. Auth settings in `config.toml`
Open `supabase/config.toml`, select **all** its text and replace it with this file (the first part is chapter 01's, the `[auth]` blocks are new).

**File: `supabase/config.toml`**
```toml
#:schema https://supabase.com/schemas/config/v1.json
# Tasks and Teams on Supabase: local stack for Supabase CLI 3.x.
# Ports: API gateway 54321, database 54322, Studio 54323. They do not clash with 8000 (contract API), 8180 (Keycloak) or 5432 (platform Postgres).
project_id = "tasksteams-supabase"

[api]
enabled = true
port = 54321
# Only `public` is exposed through the Data API (PostgREST). Nothing in it is reachable until a GRANT and a policy allow it (chapter 02).
schemas = ["public"]
extra_search_path = ["public", "extensions"]
max_rows = 1000

[db]
port = 54322
shadow_port = 54320
# The same major version as the platform's Postgres 17.
major_version = 17

[db.migrations]
enabled = true

[db.seed]
enabled = true
sql_paths = ["./seed.sql"]

[studio]
enabled = true
port = 54323
api_url = "http://127.0.0.1"

# The contract needs the database and, from chapter 02, Auth and the Edge Runtime. Everything else stays off.
[local_smtp]
enabled = false

[realtime]
enabled = false

[storage]
enabled = false

[analytics]
enabled = false

[auth]
enabled = true
site_url = "http://localhost:4200"
additional_redirect_urls = []
# Five minutes, like the Keycloak realm of the platform.
jwt_expiry = 300
# Pin the issuer so the API can compare it exactly: <API URL>/auth/v1.
jwt_issuer = "http://127.0.0.1:54321/auth/v1"
# Asymmetric signing key (ES256) so the API verifies tokens with public keys only. DO NOT commit this file.
signing_keys_path = "./signing_keys.json"
# Users are created by the admin API (scripts/create_fixture_users.py); nobody can sign up on their own.
enable_signup = false
enable_anonymous_sign_ins = false
enable_refresh_token_rotation = true
refresh_token_reuse_interval = 10
minimum_password_length = 8

# Adds the `roles` and `scope` claims to every access token.
[auth.hook.custom_access_token]
enabled = true
uri = "pg-functions://postgres/public/custom_access_token_hook"
```
The new keys:
- `jwt_expiry = 300`: an access token lives 5 minutes (the default is 3600). Short tokens limit the damage of a stolen one; clients refresh in the background.
- `jwt_issuer`: the `iss` claim. Without it the CLI derives it from the API URL. Pinning it makes the API's exact comparison independent of how you reach the stack.
- `signing_keys_path`: the file with the private key Auth signs with. The CLI's default local keys are **HS256** (a shared secret), which cannot be checked with public keys. With this file Auth signs with **ES256** and publishes the public half at `/auth/v1/.well-known/jwks.json`. **The CLI refuses to start if the file is missing**: create it in Step 5 before you start.
- `enable_signup = false`: nobody can register. Users are created by the admin API. (Admin-created users still work.)
- `enable_refresh_token_rotation`: every refresh gives a new refresh token and invalidates the old one; `refresh_token_reuse_interval = 10` tolerates a double request within 10 seconds.
- `minimum_password_length = 8`: the fixture passwords (`alice-local-fake`) are longer.
- `[auth.hook.custom_access_token]`: run the Postgres function `public.custom_access_token_hook` before each token is issued. The form is `pg-functions://<database>/<schema>/<function>`. (If the CLI rejects the URI, compare with the [auth hooks page](https://supabase.com/docs/guides/auth/auth-hooks).)

Do not start the stack yet: `signing_keys.json` does not exist (Step 6 creates it). Check the file now:
```bash
supabase config validate
```
Expected: no problem reported, exit code `0` (typical). The key file itself is needed when the stack starts (Step 6).

### Step 2. Row level security and exposure (migration 0300)
**What RLS is.** A table with `ENABLE ROW LEVEL SECURITY` shows each role only the rows that a **policy** allows; with no policy for a role, that role sees nothing. The table owner (`postgres`) is not affected. A `GRANT` is the first lock (can the role touch the table at all?), a policy is the second (which rows?).

**File: `supabase/migrations/20261201000300_rls_and_exposure.sql`**
```sql
-- Chapter 02: nothing is exposed by default, every table has row level security, and the Data API gets read-only access to what a user may see.
-- The Edge Function API connects as tasks_app and does its own checks; these policies protect the other door (PostgREST) and any later Realtime use.

-- 1. Take away what Supabase's default privileges may have granted, and what PUBLIC has on our functions.
REVOKE ALL ON ALL TABLES IN SCHEMA public FROM anon, authenticated;
ALTER DEFAULT PRIVILEGES FOR ROLE postgres IN SCHEMA public REVOKE ALL ON TABLES FROM anon, authenticated;
ALTER DEFAULT PRIVILEGES FOR ROLE postgres IN SCHEMA public REVOKE ALL ON FUNCTIONS FROM anon, authenticated;
REVOKE ALL ON FUNCTION
    create_team(text, text, uuid, uuid),
    complete_task(uuid, uuid, integer),
    reassign_task(uuid, uuid, uuid, integer),
    purge_expired_idempotency_keys(),
    rate_limit_hit(text, integer, integer),
    purge_rate_limits(),
    ensure_user(uuid, text, text, text)
FROM PUBLIC, anon, authenticated;

-- 2. Helper functions in a schema the Data API does not expose. SECURITY DEFINER lets them read team_members without recursion.
CREATE SCHEMA IF NOT EXISTS private;
GRANT USAGE ON SCHEMA private TO authenticated;

CREATE FUNCTION private.is_admin() RETURNS boolean
LANGUAGE sql STABLE SET search_path = '' AS $$
    SELECT coalesce((SELECT auth.jwt() -> 'roles') ? 'admin', false)
$$;

CREATE FUNCTION private.can_see_team(p_team uuid) RETURNS boolean
LANGUAGE sql STABLE SECURITY DEFINER SET search_path = '' AS $$
    SELECT private.is_admin() OR EXISTS (
        SELECT 1 FROM public.team_members m WHERE m.team_id = p_team AND m.user_id = (SELECT auth.uid())
    )
$$;

CREATE FUNCTION private.can_see_project(p_project uuid) RETURNS boolean
LANGUAGE sql STABLE SECURITY DEFINER SET search_path = '' AS $$
    SELECT EXISTS (SELECT 1 FROM public.projects p WHERE p.id = p_project AND private.can_see_team(p.team_id))
$$;

CREATE FUNCTION private.can_see_task(p_task uuid) RETURNS boolean
LANGUAGE sql STABLE SECURITY DEFINER SET search_path = '' AS $$
    SELECT EXISTS (
        SELECT 1 FROM public.tasks t JOIN public.projects p ON p.id = t.project_id
        WHERE t.id = p_task AND private.can_see_team(p.team_id)
    )
$$;

REVOKE ALL ON FUNCTION private.is_admin(), private.can_see_team(uuid), private.can_see_project(uuid), private.can_see_task(uuid) FROM PUBLIC;
GRANT EXECUTE ON FUNCTION private.is_admin(), private.can_see_team(uuid), private.can_see_project(uuid), private.can_see_task(uuid) TO authenticated;

-- 3. Row level security on every table.
ALTER TABLE users            ENABLE ROW LEVEL SECURITY;
ALTER TABLE teams            ENABLE ROW LEVEL SECURITY;
ALTER TABLE team_members     ENABLE ROW LEVEL SECURITY;
ALTER TABLE projects         ENABLE ROW LEVEL SECURITY;
ALTER TABLE tasks            ENABLE ROW LEVEL SECURITY;
ALTER TABLE comments         ENABLE ROW LEVEL SECURITY;
ALTER TABLE audit_log        ENABLE ROW LEVEL SECURITY;
ALTER TABLE idempotency_keys ENABLE ROW LEVEL SECURITY;
ALTER TABLE rate_limits      ENABLE ROW LEVEL SECURITY;

-- 4. Signed-in users may read, never write, what they belong to. Users expose three columns only (no e-mail).
GRANT SELECT (id, username, display_name) ON users TO authenticated;
GRANT SELECT ON teams, team_members, projects, tasks, comments TO authenticated;

CREATE POLICY users_read   ON users        FOR SELECT TO authenticated USING (true);
CREATE POLICY teams_read   ON teams        FOR SELECT TO authenticated USING (private.can_see_team(id));
CREATE POLICY members_read ON team_members FOR SELECT TO authenticated USING (private.can_see_team(team_id));
CREATE POLICY projects_read ON projects    FOR SELECT TO authenticated USING (private.can_see_team(team_id));
CREATE POLICY tasks_read   ON tasks        FOR SELECT TO authenticated USING (private.can_see_project(project_id));
CREATE POLICY comments_read ON comments    FOR SELECT TO authenticated USING (private.can_see_task(task_id));

-- 5. The API role is the trusted tier: it passes every policy, the API code decides who may do what.
--    The audit log stays append-only (tasks_app has no UPDATE or DELETE right on it).
CREATE POLICY api_all ON users            FOR ALL TO tasks_app USING (true) WITH CHECK (true);
CREATE POLICY api_all ON teams            FOR ALL TO tasks_app USING (true) WITH CHECK (true);
CREATE POLICY api_all ON team_members     FOR ALL TO tasks_app USING (true) WITH CHECK (true);
CREATE POLICY api_all ON projects         FOR ALL TO tasks_app USING (true) WITH CHECK (true);
CREATE POLICY api_all ON tasks            FOR ALL TO tasks_app USING (true) WITH CHECK (true);
CREATE POLICY api_all ON comments         FOR ALL TO tasks_app USING (true) WITH CHECK (true);
CREATE POLICY api_all ON idempotency_keys FOR ALL TO tasks_app USING (true) WITH CHECK (true);
CREATE POLICY api_all ON rate_limits      FOR ALL TO tasks_app USING (true) WITH CHECK (true);
CREATE POLICY api_read   ON audit_log FOR SELECT TO tasks_app USING (true);
CREATE POLICY api_append ON audit_log FOR INSERT TO tasks_app WITH CHECK (true);
```
Section by section:
1. **Take away.** `REVOKE ALL ON ALL TABLES ... FROM anon, authenticated` removes any grant Supabase's default privileges gave the two Data API roles. The two `ALTER DEFAULT PRIVILEGES` lines stop future tables and functions in `public` from being granted to them automatically. The long `REVOKE ALL ON FUNCTION` list matters most: in Postgres every function is executable by `PUBLIC` (everyone) unless you revoke it. `complete_task(task, actor, version)` takes the **actor as an argument**: if a user could call it through the Data API (`/rest/v1/rpc/complete_task`), they could name any actor and forge the audit trail. After the revoke only `tasks_app` (granted in the baseline and in 0200) can call them.
2. **Private helpers.** `private` is not in `api.schemas`, so PostgREST does not expose it. `auth.jwt()` returns the token's claims, `auth.uid()` its `sub` as a uuid. `private.can_see_team(team)` is true for admins (token claim `roles` contains `admin`) and for members of that team. `SECURITY DEFINER` runs the function with its owner's rights, so it can read `team_members` without going through that table's own policy (which calls the same function again and would loop forever). `SET search_path = ''` is the safe form for definer functions: every name in them is schema-qualified. `(SELECT auth.uid())` in a subselect lets Postgres evaluate it once per statement instead of once per row.
3. **Switch RLS on** for all nine tables, including the ones nobody may read (`audit_log`, `idempotency_keys`, `rate_limits`): RLS on plus no policy for a role means that role sees no row.
4. **What a signed-in user may do.** Only `SELECT`, and only the three non-secret columns of `users` (no e-mail). `USING (...)` is the row filter. The policy names say what they do.
5. **The API role.** `tasks_app` is the role of the Edge Function. Policies `FOR ALL ... USING (true) WITH CHECK (true)` let it through on every table except `audit_log`, where it may only read and append. The code of chapter 03 decides who may do what, because the contract needs distinctions (404 for strangers, 403 for members) that a row filter cannot express. This is a conscious trade-off ([ADR-8](../../TDD.md)): RLS protects the Data API, and the function is the trusted tier of the write path.

### Step 3. Roles and the token hook (migration 0400)
Supabase Auth has no roles or scopes for first-party sessions. The documented way to add claims is a **custom access token hook**: a Postgres function that Auth calls with the token's claims just before signing, and that returns the (changed) claims.

**File: `supabase/migrations/20261201000400_access_token_hook.sql`**
```sql
-- Chapter 02: global roles and the custom access token hook.
-- Supabase Auth has no roles or scopes of its own for this contract, so the hook adds two claims to every access token:
--   roles  ["admin"] or ["member"]            (from app_roles, default member)
--   scope  "tasks:read tasks:write [tasks:admin]"   (derived from the role)

CREATE TABLE app_roles (
    user_id    uuid        PRIMARY KEY,
    role       text        NOT NULL CHECK (role IN ('admin', 'member')),
    updated_at timestamptz NOT NULL DEFAULT now()
);

ALTER TABLE app_roles ENABLE ROW LEVEL SECURITY;
CREATE POLICY auth_hook_read ON app_roles FOR SELECT TO supabase_auth_admin USING (true);
REVOKE ALL ON app_roles FROM PUBLIC, anon, authenticated;
GRANT SELECT ON app_roles TO supabase_auth_admin;

CREATE FUNCTION public.custom_access_token_hook(event jsonb) RETURNS jsonb
LANGUAGE plpgsql STABLE AS $$
DECLARE
    claims    jsonb := event -> 'claims';
    user_role text;
    scopes    text;
BEGIN
    SELECT role INTO user_role FROM public.app_roles WHERE user_id = (event ->> 'user_id')::uuid;
    user_role := coalesce(user_role, 'member');
    scopes := CASE user_role WHEN 'admin' THEN 'tasks:read tasks:write tasks:admin' ELSE 'tasks:read tasks:write' END;
    claims := jsonb_set(claims, '{roles}', to_jsonb(ARRAY[user_role]));
    claims := jsonb_set(claims, '{scope}', to_jsonb(scopes));
    RETURN jsonb_set(event, '{claims}', claims);
END
$$;

GRANT USAGE ON SCHEMA public TO supabase_auth_admin;
GRANT EXECUTE ON FUNCTION public.custom_access_token_hook(jsonb) TO supabase_auth_admin;
REVOKE EXECUTE ON FUNCTION public.custom_access_token_hook(jsonb) FROM PUBLIC, anon, authenticated;
```
- `app_roles` holds each user's **global** role (the contract's `admin` or `member`; team roles `lead` and `member` stay in `team_members`). There is no foreign key to `auth.users` on purpose: the platform's `users` table has none either.
- The hook receives `event` (`user_id`, `claims`, `authentication_method`) and returns `event` with changed `claims`. It looks the role up, defaults to `member`, derives `scope` from the role and writes both claims with `jsonb_set`. `to_jsonb(ARRAY[user_role])` turns the text into a JSON array `["admin"]`.
- Only `supabase_auth_admin` (the role Auth uses) may run it and read `app_roles`. The `REVOKE` lines keep users from calling the hook or reading roles through the Data API.
- **Honest limitation:** the scope is derived from the role, so "scope and role" is less independent than with Keycloak, where the client chooses its scopes. See the threat table of the TDD.

Append the roles to the seed. Your `supabase/seed.sql` is the platform's seed (copied in chapter 01); add these lines at the **end** of the file:
```sql

-- Chapter 02 (not in the platform seed): the global roles that Supabase Auth puts into the access token.
INSERT INTO app_roles (user_id, role) VALUES
    ('a11ce000-0000-4000-8000-000000000001', 'admin'),
    ('b0b00000-0000-4000-8000-000000000002', 'member'),
    ('ca401000-0000-4000-8000-000000000003', 'member');
```
The ids are alice, bob and carol of the seed.

### Step 4. The RLS test
**File: `supabase/tests/database/02_rls.test.sql`**
```sql
begin;
create extension if not exists pgtap with schema extensions;
select plan(16);

-- A team that nobody belongs to, created as the table owner before we switch roles.
insert into public.teams (id, name, created_by) values ('7ea00000-0000-4000-8000-0000000000aa', 'Secret Team', 'a11ce000-0000-4000-8000-000000000001');

select ok(
    (select bool_and(c.relrowsecurity) from pg_class c join pg_namespace n on n.oid = c.relnamespace where n.nspname = 'public' and c.relkind = 'r'),
    'row level security is on for every table in public'
);
select ok(not has_function_privilege('authenticated', 'public.complete_task(uuid,uuid,integer)', 'EXECUTE'), 'signed-in users cannot call complete_task');
select ok(not has_function_privilege('anon', 'public.create_team(text,text,uuid,uuid)', 'EXECUTE'), 'anonymous callers cannot call create_team');
select ok(not has_function_privilege('authenticated', 'public.custom_access_token_hook(jsonb)', 'EXECUTE'), 'signed-in users cannot call the token hook');
select ok(has_function_privilege('supabase_auth_admin', 'public.custom_access_token_hook(jsonb)', 'EXECUTE'), 'Auth can call the token hook');

select is((public.custom_access_token_hook(jsonb_build_object('user_id', 'a11ce000-0000-4000-8000-000000000001', 'claims', '{}'::jsonb)) -> 'claims' ->> 'scope'), 'tasks:read tasks:write tasks:admin', 'alice gets all three scopes');
select is((public.custom_access_token_hook(jsonb_build_object('user_id', 'b0b00000-0000-4000-8000-000000000002', 'claims', '{}'::jsonb)) -> 'claims' ->> 'scope'), 'tasks:read tasks:write', 'bob gets two scopes');
select is((public.custom_access_token_hook(jsonb_build_object('user_id', '22222222-2222-4222-8222-222222222222', 'claims', '{}'::jsonb)) -> 'claims' -> 'roles' ->> 0), 'member', 'an unknown user defaults to member');

-- Bob, signed in through the Data API.
select set_config('request.jwt.claims', '{"sub":"b0b00000-0000-4000-8000-000000000002","role":"authenticated","roles":["member"]}', true);
set local role authenticated;

select is((select count(*)::int from public.teams), 2, 'bob sees the two teams he belongs to, not the secret one');
select is((select count(*)::int from public.tasks), 8, 'bob sees the tasks of his teams');
select throws_ok('select * from public.audit_log', '42501', 'permission denied for table audit_log', 'bob cannot read the audit log');
select throws_ok($$update public.tasks set title = 'x'$$, '42501', 'permission denied for table tasks', 'bob cannot write through the Data API');
select throws_ok('select email from public.users', '42501', 'permission denied for table users', 'bob cannot read e-mail addresses');

-- Alice is an admin: the same query sees the secret team too.
select set_config('request.jwt.claims', '{"sub":"a11ce000-0000-4000-8000-000000000001","role":"authenticated","roles":["admin"]}', true);
select is((select count(*)::int from public.teams), 3, 'alice (admin) sees every team');

-- Anonymous callers get nothing.
set local role anon;
select throws_ok('select * from public.teams', '42501', 'permission denied for table teams', 'anonymous callers cannot read teams');

reset role;
select is((select count(*)::int from public.app_roles), 3, 'three global roles are seeded');

select * from finish();
rollback;
```
- How a test "becomes bob": PostgREST sets two things for each request: the Postgres **role** from the token's `role` claim and the claims as the setting `request.jwt.claims`. The test does the same with `set_config(...)` and `set local role authenticated`. After that every query runs under bob's rights and policies.
- `42501` is the SQLSTATE `insufficient_privilege`.
- The `Secret Team` row is inserted **before** the role switch (as owner), so bob can only see it if a policy lets him.

### Step 5. The scripts
All scripts use the standard library only. They live in a new folder `scripts` in the project root; create it first (folder `tasksteams-supabase`):

**PowerShell**
```powershell
New-Item -ItemType Directory -Force -Path scripts | Out-Null
```
**bash**
```bash
mkdir -p scripts
```
Create the four `.py` files below in `scripts/` and `.env.example` in the project root (next to `.gitignore`), each with exactly the text shown.

**File: `scripts/supabase_env.py`**
```python
"""Shared helper for the lab scripts: reads ../.env, then asks the Supabase CLI for anything still missing."""
import os
import subprocess
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
KEYS = ("API_URL", "DB_URL", "PUBLISHABLE_KEY", "SECRET_KEY", "SERVICE_ROLE_KEY")


def parse(text):
    """Turn KEY=VALUE lines (values may be quoted, as `supabase status -o env` prints them) into a dict."""
    values = {}
    for line in text.splitlines():
        line = line.strip()
        if line and not line.startswith("#") and "=" in line:
            key, _, value = line.partition("=")
            values[key.strip()] = value.strip().strip('"')
    return values


def fill(values):
    for key, value in values.items():
        if value:
            os.environ.setdefault(key, value)  # real environment variables win


def load():
    env_file = ROOT / ".env"
    if env_file.is_file():
        fill(parse(env_file.read_text(encoding="utf-8")))
    if all(os.environ.get(key) for key in KEYS):
        return
    cli = os.environ.get("SUPABASE_CLI", "supabase")
    try:
        done = subprocess.run([cli, "status", "-o", "env"], cwd=ROOT, capture_output=True, text=True, timeout=60)
    except (OSError, subprocess.SubprocessError) as err:
        raise SystemExit(f"cannot run '{cli} status -o env': {err}")
    if done.returncode != 0:
        raise SystemExit("supabase status failed: is the stack running? Start it with: supabase start")
    fill(parse(done.stdout))


def need(name):
    value = os.environ.get(name, "")
    if not value:
        raise SystemExit(f"{name} is not set: put it in .env or start the stack (supabase start)")
    return value
```
`load()` first reads `.env` (if you made one from `.env.example`), then asks the CLI for the rest: `supabase status -o env` prints `API_URL="..."`, `PUBLISHABLE_KEY="..."`, `SECRET_KEY="..."`, `SERVICE_ROLE_KEY="..."` and `DB_URL="..."`, one per line. You never paste a secret into a file.

**File: `.env.example`**
```text
API_URL=http://127.0.0.1:54321
DB_URL=postgresql://postgres:postgres@127.0.0.1:54322/postgres
TOKEN_ISSUER=http://127.0.0.1:54321/auth/v1
PUBLISHABLE_KEY=
SECRET_KEY=
SERVICE_ROLE_KEY=
BASE_URL=http://127.0.0.1:8000
SMOKE_ALICE_PASSWORD=alice-local-fake
SMOKE_BOB_PASSWORD=bob-local-fake
SMOKE_CAROL_PASSWORD=carol-local-fake
```
You do not need a `.env` for this capstone; copy this file to `.env` only to override a value (PowerShell: `Copy-Item .env.example .env`; bash: `cp .env.example .env`). The keys are left empty on purpose: the CLI supplies them through `supabase status -o env`. The passwords are the fake ones of the Keycloak realm. Line by line: `API_URL` is the gateway, `DB_URL` the local database, `TOKEN_ISSUER` the exact `iss` the scripts expect (same as `jwt_issuer` in `config.toml`), `BASE_URL` the proxy of chapter 03 (the contract's address), `SMOKE_*_PASSWORD` the passwords the scripts use to sign alice, bob and carol in. Change none of them.

**File: `scripts/make_signing_key.py`**
```python
#!/usr/bin/env python3
"""Create supabase/signing_keys.json (an array with one ES256 key) using `supabase gen signing-key`. Standard library only.

  python scripts/make_signing_key.py

The CLI runs in a scratch project, so it works before this project's config points at the key file.
An existing file is never overwritten. The file is git-ignored: never commit it.
"""
import json
import os
import subprocess
import sys
import tempfile
from pathlib import Path

from supabase_env import ROOT

TARGET = ROOT / "supabase" / "signing_keys.json"


def generate(cli):
    with tempfile.TemporaryDirectory() as scratch:
        (Path(scratch) / "supabase").mkdir()
        (Path(scratch) / "supabase" / "config.toml").write_text('project_id = "keygen"\n', encoding="utf-8")
        done = subprocess.run(
            [cli, "gen", "signing-key", "--algorithm", "ES256", "--workdir", scratch],
            capture_output=True, text=True, timeout=60,
        )
    if done.returncode != 0:
        raise SystemExit(f"'{cli} gen signing-key' failed: {done.stderr.strip()[:300]}")
    text = done.stdout
    try:
        return json.loads(text[text.index("{"):text.rindex("}") + 1])
    except ValueError:
        raise SystemExit("could not find a JSON key in the CLI output")


def main():
    if TARGET.exists():
        print(f"kept {TARGET.relative_to(ROOT)} (it already exists)")
        return 0
    key = generate(os.environ.get("SUPABASE_CLI", "supabase"))
    TARGET.write_text(json.dumps([key], indent=2) + "\n", encoding="utf-8")
    print(f"wrote {TARGET.relative_to(ROOT)} with 1 ES256 key (git-ignored, never commit it)")
    return 0


if __name__ == "__main__":
    sys.exit(main())
```
`supabase gen signing-key` prints a new private key (ES256 is the default; here named explicitly). The file Auth expects is a JSON **array** of keys. The script runs the CLI in a throwaway project (so the CLI does not complain that your real config points at a file that does not exist yet), wraps the key in an array and writes the file as UTF-8 without BOM (which is why we do not use `>` in Windows PowerShell 5.1: it writes UTF-16). It refuses to overwrite an existing key, because replacing the key signs out everybody.

**File: `scripts/create_fixture_users.py`**
```python
#!/usr/bin/env python3
"""Create alice, bob and carol in Supabase Auth with the platform's user ids. Safe to run twice. Standard library only.

  python scripts/create_fixture_users.py

The ids are the ones in supabase/seed.sql, so the token's `sub` is the users.id of the database.
Run it again after every `supabase db reset` (a reset also empties Auth).
"""
import json
import os
import sys
import urllib.error
import urllib.request

import supabase_env as env

env.load()
API_URL = env.need("API_URL").rstrip("/")
SECRET_KEY = env.need("SECRET_KEY")
SERVICE_ROLE_KEY = env.need("SERVICE_ROLE_KEY")

USERS = [
    ("a11ce000-0000-4000-8000-000000000001", "alice", "Alice Admin", os.environ.get("SMOKE_ALICE_PASSWORD", "alice-local-fake")),
    ("b0b00000-0000-4000-8000-000000000002", "bob", "Bob Member", os.environ.get("SMOKE_BOB_PASSWORD", "bob-local-fake")),
    ("ca401000-0000-4000-8000-000000000003", "carol", "Carol Member", os.environ.get("SMOKE_CAROL_PASSWORD", "carol-local-fake")),
]


def create(user_id, username, display_name, password):
    body = {
        "id": user_id,
        "email": f"{username}@tasksteams.test",
        "password": password,
        "email_confirm": True,
        "user_metadata": {"username": username, "full_name": display_name},
    }
    request = urllib.request.Request(
        f"{API_URL}/auth/v1/admin/users",
        data=json.dumps(body).encode(),
        method="POST",
        headers={
            "Content-Type": "application/json",
            "apikey": SECRET_KEY,
            "Authorization": f"Bearer {SERVICE_ROLE_KEY}",
        },
    )
    try:
        with urllib.request.urlopen(request, timeout=15) as response:
            return response.status, ""
    except urllib.error.HTTPError as err:
        return err.code, err.read().decode("utf-8", errors="replace")[:200]


def main():
    failed = 0
    for user_id, username, display_name, password in USERS:
        status, detail = create(user_id, username, display_name, password)
        if status == 200:
            print(f"created {username} ({user_id})")
        elif status in (409, 422):
            print(f"exists  {username} ({user_id})")
        else:
            failed += 1
            print(f"FAIL    {username}: HTTP {status} {detail}")
    if failed:
        return 1
    print(f"fixture users ready: {len(USERS)}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
```
This is the **only** script that uses the secret and service role keys. The Auth admin endpoint `POST /auth/v1/admin/users` creates a user and accepts an optional `id`, which is how alice gets the same id as in the seed. `email_confirm: true` marks the address as confirmed so the password sign-in works at once. The user name and display name go into `user_metadata`, from where the API reads them in chapter 03. A 422 (or 409) means the user already exists, so the script can run twice. Sign-in is by e-mail: `alice@tasksteams.test`.

**File: `scripts/inspect_token.py`**
```python
#!/usr/bin/env python3
"""Sign a fixture user in with Supabase Auth and check the token against the contract. Standard library only.

  python scripts/inspect_token.py --user bob

Prints the header and the claims the API relies on, then the parity checks. Exit code 0 means all passed.
"""
import argparse
import base64
import json
import os
import sys
import urllib.error
import urllib.request

import supabase_env as env

env.load()
API_URL = env.need("API_URL").rstrip("/")
PUBLISHABLE_KEY = env.need("PUBLISHABLE_KEY")
ISSUER = os.environ.get("TOKEN_ISSUER", f"{API_URL}/auth/v1")

# username -> (user id, password, role, scopes)
EXPECTED = {
    "alice": ("a11ce000-0000-4000-8000-000000000001", os.environ.get("SMOKE_ALICE_PASSWORD", "alice-local-fake"), "admin",
              {"tasks:read", "tasks:write", "tasks:admin"}),
    "bob": ("b0b00000-0000-4000-8000-000000000002", os.environ.get("SMOKE_BOB_PASSWORD", "bob-local-fake"), "member",
            {"tasks:read", "tasks:write"}),
    "carol": ("ca401000-0000-4000-8000-000000000003", os.environ.get("SMOKE_CAROL_PASSWORD", "carol-local-fake"), "member",
              {"tasks:read", "tasks:write"}),
}


def sign_in(username, password):
    body = json.dumps({"email": f"{username}@tasksteams.test", "password": password}).encode()
    request = urllib.request.Request(
        f"{API_URL}/auth/v1/token?grant_type=password",
        data=body,
        method="POST",
        headers={"Content-Type": "application/json", "apikey": PUBLISHABLE_KEY},
    )
    try:
        with urllib.request.urlopen(request, timeout=15) as response:
            return json.loads(response.read())["access_token"]
    except urllib.error.HTTPError as err:
        raise SystemExit(f"sign-in answered HTTP {err.code}: {err.read().decode('utf-8', errors='replace')[:200]}")


def decode(part):
    return json.loads(base64.urlsafe_b64decode(part + "=" * (-len(part) % 4)))


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--user", choices=sorted(EXPECTED), default="alice")
    args = parser.parse_args()
    user_id, password, role, scopes = EXPECTED[args.user]
    header_part, payload_part, _signature = sign_in(args.user, password).split(".")
    header, claims = decode(header_part), decode(payload_part)
    print(f"alg {header.get('alg')}, kid {header.get('kid')}")
    for name in ("iss", "aud", "sub", "role", "roles", "scope", "exp"):
        print(f"{name:5} {claims.get(name)}")
    checks = [
        ("alg is asymmetric", header.get("alg") in ("ES256", "RS256")),
        ("iss is the configured issuer", claims.get("iss") == ISSUER),
        ("aud is authenticated", claims.get("aud") == "authenticated"),
        ("sub is the database user id", claims.get("sub") == user_id),
        ("postgres role is authenticated", claims.get("role") == "authenticated"),
        (f"roles is [{role}]", claims.get("roles") == [role]),
        ("scopes match the role", set(str(claims.get("scope", "")).split()) == scopes),
    ]
    failed = 0
    for label, passed in checks:
        failed += 0 if passed else 1
        print(("OK   " if passed else "FAIL ") + label)
    print("all parity checks passed" if not failed else f"{failed} parity check(s) failed")
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
```
The sign-in is the documented password grant of Supabase Auth: `POST /auth/v1/token?grant_type=password` with the **publishable** key in the `apikey` header (it is public by design) and the e-mail and password as JSON. The answer holds `access_token`. A JWT has three dot-separated parts: header, payload, signature; the script decodes the first two (base64url, without verifying: it only inspects).

### Step 6. Make the key, restart, reset, create the users
**Terminal (folder `tasksteams-supabase`)**
```bash
python scripts/make_signing_key.py
supabase stop
supabase start
supabase db reset
python scripts/create_fixture_users.py
```
(Windows: `py` instead of `python` if `python` opens the Microsoft Store.) Why each: the key file must exist before `start`; `stop` and `start` make the CLI re-read `config.toml` (if the stack from chapter 01 is already stopped, `supabase stop` only reports that nothing is running); `db reset` applies the new migrations 0300 and 0400 and the seed to the database (an existing database does not pick up new migrations by itself; `supabase migration up` would also work but would not re-seed); `create_fixture_users.py` is needed after every reset because a reset empties Auth.

What you see: `supabase start` ends with `Started supabase local development setup.` and the tables of chapter 01 Step 6; `supabase db reset` prints one line per migration and for the seed it applies (the exact wording differs between CLI versions) and returns without an error. Keys that appear in `supabase status`: `Publishable` and `Secret` (see the README, "What `supabase status` shows"). If `supabase start` stops with an error that names `signing_keys.json`, the first command did not create it: run it again and check that `supabase\signing_keys.json` exists.

Expected output (not yet run):
```text
wrote supabase/signing_keys.json with 1 ES256 key (git-ignored, never commit it)
...
created alice (a11ce000-0000-4000-8000-000000000001)
created bob (b0b00000-0000-4000-8000-000000000002)
created carol (ca401000-0000-4000-8000-000000000003)
fixture users ready: 3
```
(On Windows the first line shows `supabase\signing_keys.json`.)

### Step 7. Predict, then inspect bob's token
**Predict before you run.** For bob, what are `roles` and `scope`? Will `aud` be `tasks-api`? Write your answers down.

```bash
python scripts/inspect_token.py --user bob
```
Expected output (the `kid` and `exp` differ on your machine):
```text
alg ES256, kid <your key id>
iss   http://127.0.0.1:54321/auth/v1
aud   authenticated
sub   b0b00000-0000-4000-8000-000000000002
role  authenticated
roles ['member']
scope tasks:read tasks:write
exp   <a unix time five minutes from now>
OK   alg is asymmetric
OK   iss is the configured issuer
OK   aud is authenticated
OK   sub is the database user id
OK   postgres role is authenticated
OK   roles is [member]
OK   scopes match the role
all parity checks passed
```
Answers: `roles` is `['member']`, `scope` has two scopes, and `aud` is `authenticated` (Supabase's fixed audience: the API of chapter 03 accepts that value in this mode; the Keycloak mode uses `tasks-api`). Try `--user alice`: `roles ['admin']` and three scopes.

## Run it
```bash
supabase test db
```
Expected output (typical `pg_prove` output, not captured):
```text
./supabase/tests/database/01_schema.test.sql .. ok
./supabase/tests/database/02_rls.test.sql ..... ok
All tests successful.
Files=2, Tests=39, ...
Result: PASS
```
(23 tests in the first file and 16 in the second.)

Now try the Data API by hand. First run the token block of the [README, "Get a token and call the API by hand"](../../README.md#get-a-token-and-call-the-api-by-hand): it sets `$KEY` (the publishable key from `supabase status -o env`, the value of `PUBLISHABLE_KEY`) and `$TOKEN` (bob's token). In the commands below `$KEY` and `$TOKEN` are those values; in bash write `$KEY` and `$TOKEN` too.

**1. Anonymous.**

PowerShell:
```powershell
curl.exe -s -i http://127.0.0.1:54321/rest/v1/teams -H "apikey: $KEY"
```
bash:
```bash
curl -s -i http://127.0.0.1:54321/rest/v1/teams -H "apikey: $KEY"
```
Expected (typical): `HTTP/1.1 401` and a JSON body whose message is `permission denied for table teams` (code `42501`). The `anon` role has no privilege at all.

**2. Bob.** Three calls with bob's token: read the teams, try to change one, try to call a stored function.

PowerShell:
```powershell
curl.exe -s "http://127.0.0.1:54321/rest/v1/teams?select=name" -H "apikey: $KEY" -H "Authorization: Bearer $TOKEN"
'{"name":"Hacked"}' | curl.exe -s -i -X PATCH "http://127.0.0.1:54321/rest/v1/teams?name=eq.Mobile%20Team" -H "apikey: $KEY" -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" --data-binary "@-"
'{"p_task_id":"7a500000-0000-4000-8000-000000000004","p_actor_id":"a11ce000-0000-4000-8000-000000000001"}' | curl.exe -s -i -X POST "http://127.0.0.1:54321/rest/v1/rpc/complete_task" -H "apikey: $KEY" -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" --data-binary "@-"
```
bash:
```bash
curl -s "http://127.0.0.1:54321/rest/v1/teams?select=name" -H "apikey: $KEY" -H "Authorization: Bearer $TOKEN"
curl -s -i -X PATCH "http://127.0.0.1:54321/rest/v1/teams?name=eq.Mobile%20Team" -H "apikey: $KEY" -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" -d '{"name":"Hacked"}'
curl -s -i -X POST "http://127.0.0.1:54321/rest/v1/rpc/complete_task" -H "apikey: $KEY" -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" -d '{"p_task_id":"7a500000-0000-4000-8000-000000000004","p_actor_id":"a11ce000-0000-4000-8000-000000000001"}'
```
Expected: the first answers with both teams (`Mobile Team` and `Platform Team`, order not guaranteed) because bob belongs to both; the second is refused (typical `403` with `permission denied for table teams`: no `UPDATE` grant); the third is refused (typical `403`, `permission denied for function complete_task`, or `404` if the function is not visible to the role at all). If the third call **succeeds**, the revoke in migration 0300 did not work: stop and fix it, because that would let any user forge the audit trail.

## How it works
1. **Auth** stores users in its own schema (`auth.users`). The password sign-in returns a JWT signed with the private key from `signing_keys.json`. Before signing, Auth calls the hook, which adds `roles` and `scope`. The public key is at `/auth/v1/.well-known/jwks.json`; anybody (the API, in chapter 03) can verify the token with it, but nobody can forge one.
2. **Claims the stack cares about.** `role: authenticated` is the Postgres role PostgREST switches to; `sub` is the user id that `auth.uid()` returns; `iss` and `aud` identify the issuer and the audience; `exp` is the expiry. `roles` and `scope` are ours.
3. **Two doors, one set of rules.** The Data API door is closed by grants and RLS (this chapter). The API door (chapter 03) is closed by code. A user can use either; neither shows more than the contract allows.
4. **Misconception:** "RLS is only for the browser". RLS applies to every query of every role that is not the table owner. Without it, a leaked publishable key plus a token would read every team's tasks.
5. **Misconception:** "the publishable key is a secret". It is meant to be public; RLS and grants make it harmless. The **secret** and **service role** keys bypass RLS and are used by one script only.

## Try it
**Rung 1, guided.** Mirror the policy `private.can_see_team` in Python so that you can reason about it without a database. Create a folder `try02` next to `tasksteams-supabase`, save the file below in it as `rls_matrix.py` (or copy `exercise/starter/rls_matrix.py` from your clone), and fill the four TODOs. Run it with `python rls_matrix.py` in that folder (Windows: `py rls_matrix.py`).

**File: `exercise/starter/rls_matrix.py`**
```python
"""Exercise 02: mirror the row level security policy private.can_see_team in Python."""

ALICE = {"role": "authenticated", "roles": ["admin"]}
BOB = {"role": "authenticated", "roles": ["member"]}
ANON = {"role": "anon"}
BOB_TEAMS = {"1", "2"}


def can_see_team(claims, member_of, team_id):
    """claims is the decoded token (a dict); member_of is the set of team ids the user belongs to."""
    # TODO 1: return False unless claims.get("role") == "authenticated" (anonymous callers have no GRANT at all)
    # TODO 2: return True when "admin" is in claims.get("roles", [])
    # TODO 3: otherwise return True only when team_id is in member_of
    return None


def can_write_through_data_api(claims, table):
    """The Data API only gets SELECT (migration 20261201000300); every write goes through the Edge Function."""
    # TODO 4: return the right answer for every caller and table
    return None


if __name__ == "__main__":
    print("alice sees team 1:", can_see_team(ALICE, set(), "1"))
    print("bob sees team 1:", can_see_team(BOB, BOB_TEAMS, "1"))
    print("bob sees team 3:", can_see_team(BOB, BOB_TEAMS, "3"))
    print("anonymous sees team 1:", can_see_team(ANON, BOB_TEAMS, "1"))
    print("bob writes tasks through the Data API:", can_write_through_data_api(BOB, "tasks"))
```
Goal: five lines, `True`, `True`, `False`, `False`, `False`.

**Rung 2, change.** Add a column-level rule: `can_read_column(claims, table, column)` that returns `False` for `users.email` (only `id`, `username`, `display_name` are granted) and `True` for the other tables' columns for authenticated callers.

**Rung 3, stretch (optional).** The function of chapter 03 is the trusted tier. Design stricter policies for `tasks_app` that read `current_setting('app.current_user_id')` and allow only the rows of that user's teams, so that a forgotten check in the function cannot leak data. What would break (hint: admins, the audit trigger, `ensure_user`) and what would it cost per query? No single answer.

<details><summary>Solution (rung 1)</summary>

**File: `exercise/solution/rls_matrix.py`**
```python
"""Exercise 02: mirror the row level security policy private.can_see_team in Python."""

ALICE = {"role": "authenticated", "roles": ["admin"]}
BOB = {"role": "authenticated", "roles": ["member"]}
ANON = {"role": "anon"}
BOB_TEAMS = {"1", "2"}


def can_see_team(claims, member_of, team_id):
    """claims is the decoded token (a dict); member_of is the set of team ids the user belongs to."""
    if claims.get("role") != "authenticated":
        return False
    if "admin" in claims.get("roles", []):
        return True
    return team_id in member_of


def can_write_through_data_api(claims, table):
    """The Data API only gets SELECT (migration 20261201000300); every write goes through the Edge Function."""
    return False


if __name__ == "__main__":
    print("alice sees team 1:", can_see_team(ALICE, set(), "1"))
    print("bob sees team 1:", can_see_team(BOB, BOB_TEAMS, "1"))
    print("bob sees team 3:", can_see_team(BOB, BOB_TEAMS, "3"))
    print("anonymous sees team 1:", can_see_team(ANON, BOB_TEAMS, "1"))
    print("bob writes tasks through the Data API:", can_write_through_data_api(BOB, "tasks"))
```
Expected output:
```text
alice sees team 1: True
bob sees team 1: True
bob sees team 3: False
anonymous sees team 1: False
bob writes tasks through the Data API: False
```
The order of the checks matters: the role check comes first (the grant), then the admin shortcut, then membership (the policy).
</details>

## Check yourself
1. Why must `complete_task` not be executable by `authenticated`? <details><summary>Answer</summary>It takes the acting user as an argument. A user could name another actor and write false audit entries; PUBLIC has EXECUTE on new functions unless it is revoked.</details>
2. What two things does a Data API request need before a policy is even looked at? <details><summary>Answer</summary>A `role` claim that maps to a Postgres role, and a `GRANT` for that role on the table or column.</details>
3. Why does the pack keep `signing_keys.json` out of Git? <details><summary>Answer</summary>It is the private key that signs every token; anyone who has it can forge a token for any user.</details>
4. **Find the bug:** a new migration creates `create function public.reset_all() ...` without a `REVOKE`. Who can call it through the Data API? <details><summary>Answer</summary>Everyone with a role that can reach the schema, including `anon`, because `PUBLIC` has `EXECUTE` by default (the `ALTER DEFAULT PRIVILEGES` lines of 0300 remove the grants to `anon` and `authenticated`, but always add an explicit `REVOKE` as well).</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| `supabase start` fails and names `signing_keys.json` (typical) | `signing_keys_path` is set but the file does not exist | `python scripts/make_signing_key.py` |
| `inspect_token.py` shows `alg HS256` | the stack still runs with the old config | `supabase stop`, then `supabase start` |
| `FAIL roles is [member]` and `roles None` | the hook is not active (wrong `uri` or migration 0400 not applied) | check `[auth.hook.custom_access_token]`, run `supabase db reset` |
| `sign-in answered HTTP 400 ... invalid_credentials` (typical) | the fixture users do not exist (a reset empties Auth) or a wrong password | `python scripts/create_fixture_users.py` |
| `supabase status failed: is the stack running?` | the stack is stopped | `supabase start` |
| `permission denied for table users` when you `select *` through the Data API | only three columns are granted | select `id,username,display_name` |
| pgTAP `Looks like you planned 16 tests but ran 15` (typical) | a check was removed or one fails to run | recount; every `select is(...)` and `select ok(...)` is one |

## Best practice
Make every table safe on its own: enable RLS on every table in an exposed schema, grant the least you can, put helper functions in an unexposed schema and never grant `EXECUTE` on a function that takes an identity as an argument. Source: Supabase, "Row Level Security" https://supabase.com/docs/guides/database/postgres/row-level-security and "Custom Access Token Hook" https://supabase.com/docs/guides/auth/auth-hooks/custom-access-token-hook

## Going further
- Supabase docs: [Row Level Security](https://supabase.com/docs/guides/database/postgres/row-level-security), [testing your database (pgTAP)](https://supabase.com/docs/guides/local-development/testing/overview), [JWTs](https://supabase.com/docs/guides/auth/jwts) and [Auth Hooks](https://supabase.com/docs/guides/auth/auth-hooks).
- Supabase docs on [Auth](https://supabase.com/docs/guides/auth).
- Chapter 03 verifies these tokens in an Edge Function.

## Summary
- You configured Auth with an ES256 signing key, closed sign-up and a custom access token hook.
- You created alice, bob and carol with the platform's user ids and inspected their tokens.
- You wrote RLS so the Data API is read-only and filtered by team, and revoked the platform functions from users.
- You tested the whole matrix with pgTAP.

## Next lesson
03. The API core: an Edge Function with Hono: configuration, token verification, problem details, middleware, health, `me`, users, teams and members, behind a proxy on port 8000.

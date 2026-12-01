---
track: capstone
level: 201
phase: 1
phase_name: project-and-schema
lesson: 01
title: "The Supabase project, the baseline migration and the seed"
time: 90 min
prerequisites: [capstone-platform-02]
versions: { supabase_cli: "3.5.0", postgres: "17", docker: "any current", python: "3.10+" }
verified: not yet run
source: capstones/backend-supabase/source/phase-1-project-and-schema/01-project-and-schema/
assets: []
---

# 01. The Supabase project, the baseline migration and the seed

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
By the end of this lesson you will be able to:
- **create** a Supabase project as code (`config.toml`, migrations, seed) without `supabase init`, and explain each key you set;
- **adopt** the platform's `schema.sql` as migration 0100 and **add** an additive migration for rate limits and `ensure_user`;
- **start** the local stack and **run** pgTAP tests against the seeded database;
- **predict** what `supabase test db` reports before you run it.

## Recap
None, this is the start of the capstone. If you want a refresher first: [platform chapter 02](../../../platform/tutorials/phase-2-data/02-database-and-procedures.md) explains the schema you adopt here, and the Supabase lessons [101 first project](../../../../tutorials/supabase/101-zero-to-hero/phase-1-first-project/01-what-is-supabase-and-your-first-project.md) and [201 local development](../../../../tutorials/supabase/201-hero-to-super-hero/phase-1-local-development-and-migrations/01-local-development-with-the-cli.md) explain the CLI (recommended, not required).

## Why it matters
A restaurant kitchen is not a pile of pans: it is a layout (stations, order of work) written down so a new cook can set it up in an hour. A Supabase project **as code** is that layout: one folder from which anybody can rebuild the same database, the same Auth settings and the same functions. Migrations are the cookbook's numbered pages: they run in order, once, and never change after they have been shared.

## What you will build
A folder `tasksteams-supabase` with:
- `supabase/config.toml`: ports and switches of the local stack;
- two migrations: the platform's `schema.sql` unchanged (0100) and the API support objects (0200);
- `supabase/seed.sql`: the platform's demo data (alice, bob, carol, two teams, eight tasks);
- a pgTAP test `01_schema.test.sql` that checks tables, functions, seed counts and three small behaviours.

Expected end state (expected output, not yet run): the stack runs on ports 54321, 54322 and 54323, and `supabase test db` prints `Result: PASS`.

## Before you start
- **Docker** running with Linux containers (Docker Desktop on Windows and macOS). The Supabase local stack starts several containers; give Docker about 2 GB of memory.
- **Supabase CLI 3.5.0** (the version read on 2026-12-01). Install with one of the routes of the [official page](https://supabase.com/docs/guides/local-development/cli/getting-started): Windows `scoop bucket add supabase https://github.com/supabase/scoop-bucket.git` then `scoop install supabase`; macOS or Linux `brew install supabase/tap/supabase`; or `npm install supabase --save-dev` and then write `npx supabase` wherever this lesson says `supabase`. Close the terminal and open a new one after installing, so the new PATH is seen. Check with `supabase --version`.
- **Python 3.10+** (the exercise and later scripts). Check with `python --version` (Windows: `py --version`).
- The platform capstone's `db/schema.sql` and `db/seed.sql` files: in this repository they are in `capstones/platform/source/phase-2-data/02-database-and-procedures/code/db/`. If you only have this lesson's pack, they are already inside it (`supabase/migrations/...baseline.sql` and `supabase/seed.sql`).
- Ports 54320 to 54323 free. The proxy of chapter 03 will use 8000; Keycloak (8180), Authentik (9000) and the platform's Postgres (5432) may run at the same time.
- Time: 90 minutes, mostly the first image download. Two sittings are fine: stop after Step 6.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the course repository https://github.com/Uee03/Code101 under `capstones/backend-supabase/source/phase-1-project-and-schema/01-project-and-schema/` (on that page choose **Code, Download ZIP**, or run `git clone https://github.com/Uee03/Code101.git`).

## Steps
### Step 1. Make the project folder and the Git ignore file
**Where:** any folder you like for projects (called `<projects>` below). The prompt shows your current folder; if you get lost, `cd` back to the project folder.

**PowerShell**
```powershell
New-Item -ItemType Directory -Path tasksteams-supabase\supabase\migrations, tasksteams-supabase\supabase\tests\database | Out-Null
cd tasksteams-supabase
```
**bash**
```bash
mkdir -p tasksteams-supabase/supabase/migrations tasksteams-supabase/supabase/tests/database
cd tasksteams-supabase
```
Open the folder in your editor and create this file. A dot on the editor tab means "not saved": save every file.

**File: `.gitignore`**
```text
.env
supabase/.env
supabase/functions/.env
supabase/signing_keys.json
supabase/.branches
supabase/.temp
*.log
```
- Lines 1 to 3 are the files that will hold passwords (`.env`, the function's `.env`). They must never reach Git.
- `supabase/signing_keys.json` is the private key of chapter 02. A private key in Git cannot be taken back.
- `supabase/.branches` and `supabase/.temp` are the CLI's local state.

Expected result: the folder holds only `.gitignore` and the empty folders. (`supabase init` would also create a `config.jsonc`; we write `config.toml` by hand instead, see Step 2.)

### Step 2. The configuration file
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
```
Line by line:
- `#:schema ...` lets editors with a TOML extension validate the keys. A comment, not a setting.
- `project_id` names the Docker containers (`supabase_db_tasksteams-supabase`) and volumes. Two projects with the same id would share them; change it and the old data volume is orphaned.
- `[api]`: `port` is the gateway that serves Auth, the Data API and the functions. `schemas = ["public"]` is the list of schemas PostgREST exposes. `extra_search_path` is added to every request's `search_path`. `max_rows` caps what the Data API returns for one request.
- `[db]`: `port` is the Postgres port on your machine (default 54322); `shadow_port` is used by `supabase db diff` for a scratch database; `major_version = 17` must match your hosted project's version later (`SHOW server_version;`).
- `[db.migrations]` and `[db.seed]`: the CLI runs every file in `supabase/migrations` in name order, then the seed files, whenever the database is created or reset (`supabase db reset`).
- `[studio]`: the dashboard on 54323.
- `[local_smtp]`, `[realtime]`, `[storage]`, `[analytics]` are switched **off** ([ADR-13](../../TDD.md)): the contract does not use them, so there are fewer containers and less to attack.
- Not set on purpose: `auto_expose_new_tables`. The CLI's own template says that when it is unset, new tables in `public` are **not** reachable by the Data API roles without explicit grants. We want exactly that.

### Step 3. The baseline migration: the platform schema, unchanged
The platform's `schema.sql` creates the tables, triggers and stored functions (`create_team`, `complete_task`, `reassign_task`) and the limited role `tasks_app`. Copy it under a timestamped name. Migration files are `<14 digit timestamp>_<slug>.sql`; the CLI applies them in name order, so the digits decide the order.

**PowerShell (folder `tasksteams-supabase`; adjust the first path to where your Code101 clone is)**
```powershell
Copy-Item C:\code101\capstones\platform\source\phase-2-data\02-database-and-procedures\code\db\schema.sql supabase\migrations\20261201000100_platform_baseline.sql
Copy-Item C:\code101\capstones\platform\source\phase-2-data\02-database-and-procedures\code\db\seed.sql supabase\seed.sql
```
**bash**
```bash
cp ~/code101/capstones/platform/source/phase-2-data/02-database-and-procedures/code/db/schema.sql supabase/migrations/20261201000100_platform_baseline.sql
cp ~/code101/capstones/platform/source/phase-2-data/02-database-and-procedures/code/db/seed.sql supabase/seed.sql
```
This lesson does not repeat the 340 lines: they are shown and explained in [platform chapter 02](../../../platform/tutorials/phase-2-data/02-database-and-procedures.md), and the file here is the same text (the pack lists it in `skip_lesson_check`). What matters for Supabase:
- The file creates the role `tasks_app` with the fake password `tasks_app_local_only`. A migration is the wrong place for a real password: chapter 06 changes it in production with `ALTER ROLE`, outside Git.
- It runs `CREATE EXTENSION IF NOT EXISTS pg_trgm;` in `public`. Supabase's advisors dislike extensions in `public`; chapter 06 moves it with a new migration. **Never edit migration 0100**: once a migration has run on a shared database, only new migrations may change it.
- The seed creates the users with the platform ids (`a11ce000-...` is alice). Those ids will be the `sub` of the tokens.

Expected result: two new files, `supabase/migrations/20261201000100_platform_baseline.sql` and `supabase/seed.sql`.

### Step 4. The API support migration
The Edge Function of chapter 03 needs three things the platform database does not have: a rate-limit counter, a way to create the `users` row from a token on first use, and grants for them.

**File: `supabase/migrations/20261201000200_api_support.sql`**
```sql
-- Support objects for the Edge Function API. The platform baseline (migration 20261201000100) is never edited.

-- Rate limiting: one counter per caller and fixed window. UNLOGGED is fast; a crash only resets the counters.
CREATE UNLOGGED TABLE rate_limits (
    bucket       text        PRIMARY KEY,
    window_start timestamptz NOT NULL,
    hits         integer     NOT NULL
);

CREATE FUNCTION rate_limit_hit(p_bucket text, p_limit integer, p_window_seconds integer)
RETURNS TABLE (allowed boolean, remaining integer, reset_seconds integer)
LANGUAGE plpgsql AS $$
DECLARE
    r rate_limits;
BEGIN
    INSERT INTO rate_limits AS rl (bucket, window_start, hits)
    VALUES (p_bucket, now(), 1)
    ON CONFLICT (bucket) DO UPDATE
    SET window_start = CASE WHEN rl.window_start + make_interval(secs => p_window_seconds) <= now() THEN now() ELSE rl.window_start END,
        hits         = CASE WHEN rl.window_start + make_interval(secs => p_window_seconds) <= now() THEN 1 ELSE rl.hits + 1 END
    RETURNING rl.* INTO r;
    RETURN QUERY SELECT
        r.hits <= p_limit,
        greatest(p_limit - r.hits, 0),
        greatest(ceil(extract(epoch FROM (r.window_start + make_interval(secs => p_window_seconds) - now())))::integer, 0);
END
$$;

CREATE FUNCTION purge_rate_limits() RETURNS integer LANGUAGE plpgsql AS $$
DECLARE
    removed integer;
BEGIN
    DELETE FROM rate_limits WHERE window_start < now() - interval '1 hour';
    GET DIAGNOSTICS removed = ROW_COUNT;
    RETURN removed;
END
$$;

-- The user row is created on the first authenticated request; the id is the token's `sub`.
CREATE FUNCTION ensure_user(p_id uuid, p_username text, p_email text, p_display_name text)
RETURNS users LANGUAGE plpgsql AS $$
DECLARE
    u         users;
    base_name text;
BEGIN
    SELECT * INTO u FROM users WHERE id = p_id;
    IF FOUND THEN
        RETURN u;
    END IF;
    base_name := left(regexp_replace(lower(coalesce(nullif(btrim(p_username), ''),
                 nullif(split_part(coalesce(p_email, ''), '@', 1), ''), 'user')), '[^a-z0-9._-]', '-', 'g'), 90);
    IF EXISTS (SELECT 1 FROM users WHERE lower(username) = base_name) THEN
        base_name := base_name || '-' || left(p_id::text, 8);
    END IF;
    INSERT INTO users (id, username, email, display_name)
    VALUES (p_id, base_name, lower(coalesce(nullif(btrim(p_email), ''), p_id::text || '@users.invalid')),
            left(coalesce(nullif(btrim(p_display_name), ''), base_name), 120))
    ON CONFLICT (id) DO NOTHING;
    SELECT * INTO u FROM users WHERE id = p_id;
    RETURN u;
END
$$;

-- Objects created after the baseline need their own grants for the API role.
GRANT SELECT, INSERT, UPDATE, DELETE ON rate_limits TO tasks_app;
GRANT EXECUTE ON FUNCTION rate_limit_hit(text, integer, integer), purge_rate_limits(), ensure_user(uuid, text, text, text) TO tasks_app;
```
How it works:
- **`rate_limits` and `rate_limit_hit`.** One row per caller (`bucket`, for example `user:<id>`). `INSERT ... ON CONFLICT DO UPDATE` is atomic: if the row's window (`window_start` plus the window length) has passed, the counter restarts at 1 and the window restarts now; otherwise `hits` goes up by one. The function returns whether the call is still allowed (`hits <= limit`), how many calls remain and how many seconds until the window resets. It is a **fixed window**: a caller can use the whole budget at the end of one window and again at the start of the next. `UNLOGGED` skips the write-ahead log; a crash empties the table, which only resets the counters.
- **`purge_rate_limits`** deletes counters older than an hour. Chapter 06 schedules it.
- **`ensure_user`** returns the `users` row for a token's `sub`, creating it the first time. The username comes from the token, or from the part of the e-mail before `@`; characters outside `a-z 0-9 . _ -` become `-`; if the name is taken, the first 8 characters of the id are appended. `RETURNS users` means "one row of the table `users`".
- **Grants.** The baseline granted `tasks_app` rights on the objects that existed then (`GRANT ... ON ALL TABLES`). New objects need new grants.

Expected result: the file is saved.

### Step 5. The pgTAP test
[pgTAP](https://pgtap.org) is a test framework written in SQL. `supabase test db` runs every `.sql` file under `supabase/tests` inside the database and prints the results.

**File: `supabase/tests/database/01_schema.test.sql`**
```sql
begin;
create extension if not exists pgtap with schema extensions;
select plan(23);

select has_table('public', t) from unnest(array['users', 'teams', 'team_members', 'projects', 'tasks', 'comments', 'audit_log', 'idempotency_keys', 'rate_limits']) as t;
select has_function('public', f) from unnest(array['create_team', 'complete_task', 'reassign_task', 'ensure_user', 'rate_limit_hit']) as f;

select is((select count(*)::int from public.users), 3, 'the seed has three fixture users');
select is((select count(*)::int from public.teams), 2, 'the seed has two teams');
select is((select count(*)::int from public.tasks), 8, 'the seed has eight tasks');

select throws_ok(
    $$select public.complete_task('00000000-0000-4000-8000-0000000000ff', 'a11ce000-0000-4000-8000-000000000001')$$,
    'TS404',
    'task 00000000-0000-4000-8000-0000000000ff not found',
    'completing an unknown task raises TS404'
);
select is(
    (select version from public.complete_task('7a500000-0000-4000-8000-000000000004', 'a11ce000-0000-4000-8000-000000000001')),
    2,
    'completing a todo task bumps its version to 2'
);

select is((select allowed from public.rate_limit_hit('test', 2, 60)), true, 'the first hit is allowed');
select is((select allowed from public.rate_limit_hit('test', 2, 60)), true, 'the second hit is allowed');
select is((select allowed from public.rate_limit_hit('test', 2, 60)), false, 'the third hit is refused');

select is(
    (select username from public.ensure_user('11111111-1111-4111-8111-111111111111', null, 'Dana.Test@example.com', 'Dana')),
    'dana.test',
    'ensure_user derives the username from the e-mail address'
);

select * from finish();
rollback;
```
- `begin; ... rollback;` wraps the whole test in a transaction that is thrown away, so the test leaves no data behind (the seed stays untouched).
- `create extension ... pgtap with schema extensions` loads the framework into the `extensions` schema, where Supabase keeps extensions.
- `plan(23)` says how many checks must run: 9 tables, 5 functions, 3 counts, 1 error, 1 version, 3 rate-limit hits, 1 user = 23. If fewer or more run, the test fails.
- `has_table`, `has_function`, `is`, `throws_ok`: check that an object exists, that two values are equal, and that a statement raises the error with the given SQLSTATE (`TS404`, the platform's "not found") and message.
- The `select ... from unnest(array[...]) as t` lines run one check per array item.

### Step 6. Predict, then start the stack
**Predict before you run.** The test has `plan(23)`. How many `ok` lines will the output show, and what will the last line say? Write your answer down. (Answer in the "Run it" part.)

**Terminal (folder `tasksteams-supabase`)**
```bash
supabase start
```
The first run downloads the images and takes several minutes. When it ends, the CLI prints the URLs. Expected output (typical, not captured; the keys are different on your machine):
```text
Started supabase local development setup.

╭──────────────────────────────────────╮
│ 🔧 Development Tools                 │
├─────────┬────────────────────────────┤
│ Studio  │ http://127.0.0.1:54323     │
...
╭──────────────────────────────────────────────────────╮
│ 🌐 APIs                                              │
├────────────────┬─────────────────────────────────────┤
│ Project URL    │ http://127.0.0.1:54321              │
...
│ ⛁ Database                                                    │
│ URL │ postgresql://postgres:postgres@127.0.0.1:54322/postgres │
```
`supabase start` created the containers, applied the two migrations in order and ran the seed. If the CLI warns about an unknown key in `config.toml`, note the key and compare it with the [config reference](https://supabase.com/docs/guides/local-development/cli/config).

## Run it
```bash
supabase test db
```
Expected output (typical `pg_prove` output, not captured):
```text
./supabase/tests/database/01_schema.test.sql .. ok
All tests successful.
Files=1, Tests=23, ...
Result: PASS
```
**Answer to the prediction:** 23 `ok` lines inside the file's run (the summary shows `Tests=23`), and `Result: PASS`.

Look at the data yourself in Studio (`http://127.0.0.1:54323`, SQL editor) or with any Postgres client:
```sql
select username, display_name from users order by username;
```
Expected result (derived from the seed): `alice | Alice Admin`, `bob | Bob Member`, `carol | Carol Member`.

When you are done for now, stop the stack: `supabase stop` keeps the data volume; `supabase stop --no-backup` deletes it.

## How it works
1. `supabase start` reads `config.toml`, starts containers (Postgres, the gateway, Auth, PostgREST, the Edge Runtime, Studio and a few helpers), waits for the database and then applies `supabase/migrations/*.sql` in name order and `supabase/seed.sql`. That is why the file names start with a timestamp.
2. A **migration** is a SQL file that runs once. The CLI records applied migrations in a table so it never runs the same file twice. Because production databases have already run old migrations, you never edit them: you add a new one.
3. The **baseline** is the platform's `schema.sql`. All five backends of the Tasks and Teams family share it, so a rule such as "completing a cancelled task is a 409" lives once, in `complete_task`.
4. The **seed** runs after the migrations and only on `start` of a fresh database and on `supabase db reset`. It is demo data.
5. **Misconception:** "the seed is part of the schema". It is not. Production gets the migrations, never the seed.
6. This lesson did not touch Auth. The local Auth service is running (it is on by default) with open sign-up; chapter 02 closes it.

## Try it
The CLI orders migrations by file name. Write the checker that a team would run in CI.

**Rung 1, guided.** Copy the `starter` folder, rename the copy `try01` (copying the folder itself, not its contents into an existing folder), and fill the four TODOs.

**File: `exercise/starter/migration_order.py`**
```python
"""Exercise 01: check migration file names the way the Supabase CLI orders them."""
import re

NAME = re.compile(r"^TODO$")  # TODO 1: 14 digits, an underscore, a lowercase slug, then .sql


def problems(names):
    """Return a list of messages; an empty list means the folder is fine."""
    found = []
    seen = set()
    for name in names:
        # TODO 2: add 'bad name: <name>' and continue when the name does not match NAME
        # TODO 3: add 'duplicate version: <version>' when an earlier name has the same first 14 digits
        pass
    valid = [name for name in names if NAME.match(name)]
    # TODO 4: add 'out of order: <name>' for every valid name that sorts before the valid name before it
    return found


if __name__ == "__main__":
    good = ["20261201000100_platform_baseline.sql", "20261201000200_api_support.sql"]
    bad = [
        "20261201000200_api_support.sql",
        "20261201000100_platform_baseline.sql",
        "2026-12-01_notes.sql",
        "20261201000200_again.sql",
    ]
    print("good:", problems(good))
    print("bad:", problems(bad))
```
Run it in `try01` with `python migration_order.py` (Windows: `py migration_order.py`). Goal: the first line prints `good: []`; the second prints three messages, one per kind of problem, in the order of the TODOs.

**Rung 2, change.** Add a second parameter `latest_applied` (a 14 digit string). Every valid name whose version is **lower** than `latest_applied` and that is not in an `applied` set you also pass gets the message `would be skipped: <name>`. This is what `supabase db push` refuses unless you use `--include-all`.

**Rung 3, stretch (optional).** Two teammates create migrations in the same minute on different branches. Design a naming habit or a CI rule that avoids the clash. There is no single answer: write down the trade-off.

<details><summary>Solution (rung 1)</summary>

**File: `exercise/solution/migration_order.py`**
```python
"""Exercise 01: check migration file names the way the Supabase CLI orders them."""
import re

NAME = re.compile(r"^\d{14}_[a-z0-9_]+\.sql$")


def problems(names):
    """Return a list of messages; an empty list means the folder is fine."""
    found = []
    seen = set()
    for name in names:
        if not NAME.match(name):
            found.append(f"bad name: {name}")
            continue
        version = name[:14]
        if version in seen:
            found.append(f"duplicate version: {version}")
        seen.add(version)
    valid = [name for name in names if NAME.match(name)]
    for earlier, later in zip(valid, valid[1:]):
        if later < earlier:
            found.append(f"out of order: {later}")
    return found


if __name__ == "__main__":
    good = ["20261201000100_platform_baseline.sql", "20261201000200_api_support.sql"]
    bad = [
        "20261201000200_api_support.sql",
        "20261201000100_platform_baseline.sql",
        "2026-12-01_notes.sql",
        "20261201000200_again.sql",
    ]
    print("good:", problems(good))
    print("bad:", problems(bad))
```
Expected output:
```text
good: []
bad: ['bad name: 2026-12-01_notes.sql', 'duplicate version: 20261201000200', 'out of order: 20261201000100_platform_baseline.sql']
```
The name with dashes fails the pattern (`bad name`), the fourth name repeats the version `20261201000200` of the first (`duplicate version`), and in the valid list the second name sorts before the first (`out of order`). `zip(valid, valid[1:])` pairs each name with the next one.
</details>

## Check yourself
1. Why does the migration file name start with 14 digits? <details><summary>Answer</summary>The CLI applies migrations in name order, and the timestamp makes the order obvious and collision-free for a team.</details>
2. A teammate finds a typo in migration 0100 and edits it. What goes wrong? <details><summary>Answer</summary>Databases that already ran 0100 will not run it again, so they keep the typo while new databases get the fix: the environments drift apart. Add a new migration instead.</details>
3. What does `begin; ... rollback;` in the test file achieve? <details><summary>Answer</summary>All test changes (the completed task, the rate-limit counters, the new user) disappear at the end, so the seed stays as it was and tests can run in any order.</details>
4. **Predict:** `rate_limit_hit('test', 2, 60)` is called three times within a minute. What does `allowed` return each time? <details><summary>Answer</summary>`true`, `true`, `false`: `hits` goes 1, 2, 3 and the check is `hits <= 2`.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| `supabase : The term 'supabase' is not recognized` (typical PowerShell message) or `command not found` | The CLI is not installed, or the terminal was opened before the install | Install it (Before you start), close the terminal, open a new one |
| `Cannot connect to the Docker daemon` or `error during connect` (typical) | Docker is not running | Start Docker Desktop and wait until it says it is running |
| `port is already allocated` for 54321, 54322 or 54323 (typical) | Another Supabase project or a service uses the port | `supabase stop` in the other project, or change the port in `config.toml` |
| `supabase start` ends with an error about the migration | A typo in a migration file | Fix the file (it has not been shared yet), then `supabase db reset` |
| `supabase test db` says `Looks like you planned 23 tests but ran 22` (typical pgTAP message) | The `plan` number does not match the checks | Count the checks again; the plan counts each row of an `unnest` query |
| Nothing is found by `supabase test db` | The file is not under `supabase/tests` or does not end in `.sql` | Move it to `supabase/tests/database/` |

## Best practice
Treat database changes as code: every change is a new, reviewed, numbered migration, and shared migrations are never edited. Source: Supabase, "Database migrations" https://supabase.com/docs/guides/deployment/database-migrations

## Going further
- The platform's [chapter 02](../../../platform/tutorials/phase-2-data/02-database-and-procedures.md) explains each table and trigger of the baseline.
- Supabase 201 lesson [02 migrations and environments](../../../../tutorials/supabase/201-hero-to-super-hero/phase-1-local-development-and-migrations/02-migrations-and-environments.md) covers `db diff`, `db push` and branches.
- Chapter 02 of this capstone uses the Auth service you left running.

## Summary
- You created a Supabase project as code and explained each key of `config.toml`.
- You adopted the platform's schema as migration 0100 and added migration 0200 without editing the baseline.
- You started the local stack and ran pgTAP tests against the seeded database.
- You predicted the test result from the plan.

## Next lesson
02. Auth, the token hook and row level security: turn on a signing key, create alice, bob and carol in Supabase Auth, put roles and scopes into the token, and close every table with RLS.

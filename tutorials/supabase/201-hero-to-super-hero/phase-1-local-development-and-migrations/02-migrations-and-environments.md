---
track: supabase
level: 201
phase: 1
phase_name: local-development-and-migrations
lesson: 02
title: "Migrations and environments"
time: 70 min
prerequisites: [supabase.201.1.01]
versions: { supabase_cli: "3.5.0", supabase_js: "2.120.0", node: ">=22", docker: "Docker Desktop or a Docker-compatible runtime" }
verified: not yet run
source: source/supabase/201-hero-to-super-hero/phase-1-local-development-and-migrations/02-migrations-and-environments/
assets: []
---

# 02. Migrations and environments

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
- Create, apply and reset migrations with `migration new`, `db reset` and `migration list`.
- Explain why migrations are forward-only and why you never edit an applied one.
- Turn Studio changes into a migration with `db diff`, and review it before committing.
- Describe how a change travels from local to staging to production, and what Branching adds.

## Recap
1. What does `supabase stop --no-backup` delete? <details><summary>Answer</summary>The data volumes: tables, users, files.</details>
2. Which file lists the files that run after a database reset? <details><summary>Answer</summary>`config.toml`, key `[db.seed] sql_paths` (default `./seed.sql`).</details>
3. Why is a secret key never put in a `VITE_` variable? <details><summary>Answer</summary>Vite bundles every `VITE_` variable into the page.</details>

## Why it matters
Think of a building's blueprint history. Every change is a numbered revision: "move the wall, add a window". Anybody can rebuild the building at any revision, and a contractor on another continent applies the same revisions in the same order. **Migrations** are those revisions for your database. Without them, "the database" is whatever happens to be on one machine; with them, the schema is code: reviewed, versioned, testable, and the same in local, staging and production.

## What you will build
The first two migrations of the multi-tenant task board (teams, members, tasks, and a priority column), a `seed.sql`, and a `check-schema.sql` query that proves the result. You also learn the commands that move changes between environments.

## Before you start
- Time: about 70 minutes. Lesson 01 finished: folder `supabase-201`, stack running, `.env` filled.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/supabase/201-hero-to-super-hero/phase-1-local-development-and-migrations/02-migrations-and-environments/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- Unchanged: `package.json`, `.gitignore`, `.env.example`, `.env`, `supabase/config.toml`, `scripts/check-stack.mjs`.
- Recommended, not required: [Databases 201, plain SQL migrations](../../../databases/201-hero-to-super-hero/phase-1-schema-design/03-plain-sql-migrations.md).

## Steps

### Step 1. Create the first migration file
**Folder: `supabase-201`**
```powershell
npx supabase migration new create_teams_and_tasks
```
Expected result (typical): the CLI prints the path of a new empty file `supabase/migrations/<timestamp>_create_teams_and_tasks.sql`, where `<timestamp>` is the current date and time as `YYYYMMDDHHMMSS`. The timestamp orders the migrations; the CLI applies them from the oldest to the newest. (Since CLI 3.x, creating a migration with the same timestamp and name twice fails instead of overwriting; wait a second and run it again.) This track's pack uses fixed timestamps (`20260201000001...`) so the order is the same for everybody.

### Step 2. Write the schema
Open the new file and paste the SQL.

**File: `supabase/migrations/<timestamp>_create_teams_and_tasks.sql`** (the pack calls it `20260201000001_create_teams_and_tasks.sql`)
```sql
-- Lesson 02: teams, their members and their tasks. Every table starts locked.
create table public.teams (
  id uuid primary key default gen_random_uuid(),
  name text not null check (char_length(name) between 1 and 80),
  created_by uuid references auth.users (id) on delete set null,
  created_at timestamptz not null default now()
);

create table public.team_members (
  team_id uuid not null references public.teams (id) on delete cascade,
  user_id uuid not null references auth.users (id) on delete cascade,
  role text not null default 'member' check (role in ('owner', 'admin', 'member')),
  created_at timestamptz not null default now(),
  primary key (team_id, user_id)
);

create table public.tasks (
  id bigint generated always as identity primary key,
  team_id uuid not null references public.teams (id) on delete cascade,
  title text not null check (char_length(title) between 1 and 200),
  status text not null default 'todo' check (status in ('todo', 'doing', 'done')),
  assignee_id uuid references auth.users (id) on delete set null,
  created_by uuid default auth.uid() references auth.users (id) on delete set null,
  created_at timestamptz not null default now()
);

alter table public.teams enable row level security;
alter table public.team_members enable row level security;
alter table public.tasks enable row level security;

-- Locked on purpose: no grants for the API roles and no policies yet (lesson 04 opens them).
revoke all on table public.teams, public.team_members, public.tasks from anon, authenticated;
```
Why these choices: `uuid` keys for teams (hard to guess, safe to expose in URLs); a composite primary key `(team_id, user_id)` on the membership table (a user is in a team at most once); `on delete cascade` where the child makes no sense without its parent; `on delete set null` where the history should survive a deleted user. RLS is on from the first migration and the API roles hold **no grants**: the tables exist but the Data API cannot see them until you open them on purpose (lesson 04).

### Step 3. Add a seed file
**File: `supabase/seed.sql`**
```sql
-- Reference data for local development. It runs after the migrations on every `db reset`.
insert into public.teams (id, name)
values ('00000000-0000-0000-0000-0000000000a1', 'Demo team')
on conflict (id) do nothing;
```
A **seed** is starting data for development. It is not a migration: it runs only locally, after the schema exists, on every reset. Never put real personal data or secrets in it.

### Step 4. Apply everything from scratch
```powershell
npx supabase db reset
```
Expected result (typical shape): the CLI recreates the local database container, prints one line per applied migration and one for the seed (`Seeding data from supabase/seed.sql...`), and ends with a message that the reset finished. Everything you created by hand in the local database is gone: that is the point. The files are the truth.

### Step 5. Make a second, forward-only change
```powershell
npx supabase migration new add_task_priority
```
Paste into the new file:

**File: `supabase/migrations/<timestamp>_add_task_priority.sql`** (the pack calls it `20260201000002_add_task_priority.sql`)
```sql
-- Lesson 02: a forward-only change. Existing rows get the default priority 2.
alter table public.tasks
  add column priority smallint not null default 2 check (priority between 1 and 3);
```
Apply it without wiping the database:

```powershell
npx supabase migration up
```
Expected result (typical): the CLI applies only the one pending migration. `db reset` would also work and also reapply the seed.

### Step 6. Check the result
**File: `sql/check-schema.sql`**
```sql
-- Which tables exist in public, and is Row Level Security on?
select c.relname as table_name, c.relrowsecurity as rls_enabled
from pg_class c
join pg_namespace n on n.oid = c.relnamespace
where n.nspname = 'public' and c.relkind = 'r'
order by c.relname;
```
```powershell
npx supabase db query -f sql/check-schema.sql
npx supabase migration list
```
Expected result of the first command: three rows, `tasks`, `team_members`, `teams`, each with `rls_enabled` true (the CLI prints JSON by default; add `-o table` for a grid). `migration list` shows the two migration timestamps in the *Local* column and, in the database column, that both are applied.

## Run it
**Predict first:** you run `npx supabase db reset` again. Which of these survive: the `Demo team` row, a team you added by hand in Studio, the `priority` column?

Run it and check with `npx supabase db query "select name from public.teams"`. Expected: only `Demo team` (seed). The hand-made team is gone; the column is back because migration 2 ran again.

## How it works
- **A migration is an append-only history.** The CLI records the version (the timestamp) of every applied migration in the table `supabase_migrations.schema_migrations` and applies only the ones it has not seen. If you **edit an applied migration**, nothing re-runs: your machine and your teammate's machine now differ silently. To change the schema again, write a **new** migration. This is called *forward-only*.
- **`db reset`** (local) = drop and recreate the database, apply all migrations, then run the seed. **`migration up`** = apply only the pending ones. **`migration list`** = compare files with the history table.
- **`db diff`** compares your database with a *shadow* database built from the migration files, and prints the SQL that makes up the difference. With `-f name` it saves that SQL as a new migration. Use it when you changed things in Studio. The diff engine is generated code: always read the file, remove noise (for example extra `grant` statements you did not intend), and test it with `db reset`. In CLI 3 the default engine is `pg-delta`; `--use-migra` selects the older engine.
- **Environments.** Your local database is one environment; a hosted staging project and a production project are others. The same migration files go to each: `supabase link` ties the folder to a hosted project, and `supabase db push --remote` applies the pending migrations there. In CLI 3 the default target of `db push`, `db reset` and `db diff` is the **local** database and `--remote` selects the linked project; older guides say the opposite, so read the `Target:` line the CLI prints. Hosted changes ask for confirmation (default No); CI uses `--yes`. `supabase db push --dry-run` lists what would run.
- **Branching** (a platform feature, check the plan page for availability) gives each Git branch its own preview database, applies your migrations and seed to it, and tears it down after the merge. It turns "does this migration work on a fresh database?" into an automatic check on every pull request.

```mermaid
flowchart LR
  dev["Local stack: db reset"] -->|"git push, pull request"| ci["CI: start stack, db reset, supabase test db"]
  ci -->|"merge to develop"| staging["Staging project: db push --remote"]
  staging -->|"merge to main"| prod["Production project: db push --remote"]
```

> **Why this, not that.**
> *Migrations vs "click in the dashboard".* Dashboard changes are quick but invisible: no review, no rollback plan, no way to rebuild. Use Studio to explore, then capture the result with `db diff -f`, or write the SQL directly.
> *Forward-only vs "down" migrations.* Down scripts are rarely tested and cannot restore dropped data. Fix mistakes with a new forward migration, and design risky changes as expand, then contract: add the new column, move the data, switch the code, drop the old column later.
> *Migrations vs declarative schemas.* The CLI also supports keeping the *desired* schema in files and generating migrations from the difference (`supabase db schema declarative ...`). It is a good fit for big schemas; this track uses plain migrations because they show exactly what runs.
> *Seed vs migration.* A migration runs everywhere; a seed runs only where you ask for it. Reference rows that production needs (for example a list of roles) belong in a migration; demo rows belong in the seed.

**Common misconception:** "the migration file is only a backup of what I did in Studio." It is the **source of truth**: the database is built from it, not the other way around.

## Try it
Starter: `exercise/starter/supabase/migrations/20260201000090_add_task_due_date.sql` (copy it into your `supabase/migrations`).
1. **Guided.** Add a nullable `due_date` column of type `date` to `public.tasks` in that new migration. Apply it with `npx supabase migration up` and check with `npx supabase db query "select column_name from information_schema.columns where table_name = 'tasks' order by ordinal_position"`.
2. **Change.** Instead of writing SQL, create a text column `note` through the Studio Table Editor, then run `npx supabase db diff -f add_task_note` and read the file it wrote. What did the tool add that you did not type? Then delete both the column and the generated file, and run `npx supabase db reset`.
3. **Stretch (optional).** Draw the expand-and-contract steps for renaming `tasks.title` to `tasks.name` without breaking a running app. How many migrations and deployments do you need?
When you finish, **delete the exercise migration** and run `npx supabase db reset`, so lesson 03 starts from the same files as everybody else.

<details><summary>Solution</summary>

**File: `exercise/solution/supabase/migrations/20260201000090_add_task_due_date.sql`**
```sql
-- Exercise solution: add a due date to tasks, as a new forward-only migration.
alter table public.tasks add column due_date date;
```
Rung 1: the query lists `due_date` among the columns. Rung 2: a generated migration often contains fully schema-qualified, quoted statements (`alter table "public"."tasks" add column "note" text;`) and, depending on the engine and your permissions, extra `grant` lines for the default roles; review them and keep only what you mean. Rung 3: (1) add `name`, a trigger or code that writes both; (2) deploy the app that writes both and reads `name`; (3) backfill old rows; (4) deploy the app that no longer uses `title`; (5) drop `title` in a later migration. That is three migrations and two app deployments.

</details>

## Check yourself
1. Why must you not edit a migration that has been applied? <details><summary>Answer</summary>The CLI records only its version; it will not re-run it, so environments silently diverge. Write a new migration.</details>
2. What is the difference between `db reset` and `migration up`? <details><summary>Answer</summary>`db reset` rebuilds the database from scratch (migrations and seed); `migration up` applies only pending migrations to the existing database.</details>
3. In CLI 3, where does `supabase db push` go without flags? <details><summary>Answer</summary>To the local database; add `--remote` for the linked project.</details>
4. Where would you put a list of rows that production needs? <details><summary>Answer</summary>In a migration, not in the seed.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| `migration new` fails because the file already exists (typical message) | Same timestamp and name twice in one second | Wait a second and run it again |
| `relation "public.teams" already exists` (typical message) | The same table is created by two migrations, or you created it by hand in Studio | `npx supabase db reset`; keep the object in exactly one migration |
| `db reset` applies migrations in an odd order | A file name has the wrong timestamp | Names must sort in the order you want them to run; rename before sharing |
| The seed fails after you add a not-null column | The seed does not set the new column | Update `seed.sql` or give the column a default |
| `db push --remote` says the project is not linked (typical message) | You never ran `supabase link` | `npx supabase login`, then `npx supabase link --project-ref <ref>` |
| `Remote migration versions not found in local migrations directory` (typical message) | Someone changed the remote database by hand or from another branch | Use `migration list --remote`, then `migration repair` or pull the missing file |
| `db diff` prints nothing (typical) | No difference between the database and the migration files | Make a change first, or check you are diffing the right target |

## Best practice
Keep every schema change in a timestamped migration file in Git, review generated SQL before you commit it, and never edit a migration that is applied anywhere else. Source: Supabase, "Database Migrations" https://supabase.com/docs/guides/deployment/database-migrations

## Going further
- Managing environments: https://supabase.com/docs/guides/deployment/managing-environments
- Branching: https://supabase.com/docs/guides/deployment/branching
- The platform capstone keeps its schema the same way: [capstones/platform](../../../../capstones/platform/README.md).

## Summary
- You created two migrations and rebuilt the database from them with a seed.
- You explained forward-only history and the difference between `db reset` and `migration up`.
- You described how `db diff`, `link` and `db push --remote` move changes between environments.

## Next lesson
03. Database functions, triggers and RPC: put logic next to the data, and call it safely from the API.

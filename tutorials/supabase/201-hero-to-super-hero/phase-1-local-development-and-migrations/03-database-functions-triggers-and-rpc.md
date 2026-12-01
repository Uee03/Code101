---
track: supabase
level: 201
phase: 1
phase_name: local-development-and-migrations
lesson: 03
title: "Database functions, triggers and RPC"
time: 75 min
prerequisites: [supabase.201.1.02]
versions: { supabase_cli: "3.5.0", supabase_js: "2.120.0", node: ">=22", docker: "Docker Desktop or a Docker-compatible runtime" }
verified: not yet run
source: source/supabase/201-hero-to-super-hero/phase-1-local-development-and-migrations/03-database-functions-triggers-and-rpc/
assets: []
---

# 03. Database functions, triggers and RPC

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
- Write a Postgres function and a trigger, and say when each runs.
- Call a function from `supabase-js` with `rpc()` and explain how the API exposes it.
- Choose between `security invoker` and `security definer`, and harden a definer function with `set search_path` and explicit grants.
- Predict who may call a function, given its privileges.

## Recap
1. Which command rebuilds the local database from migrations and the seed? <details><summary>Answer</summary>`npx supabase db reset`.</details>
2. Why were the three tables locked (no grants) in lesson 02? <details><summary>Answer</summary>So nothing is reachable through the Data API until you open it deliberately with grants and policies.</details>
3. What is a forward-only migration? <details><summary>Answer</summary>A change you add as a new file instead of editing an applied one.</details>

## Why it matters
A bank teller does not let you walk into the vault and move money between two drawers yourself; you ask for "a transfer" and the teller performs both steps or neither. A **database function** is that teller: a named, checked operation that lives next to the data. A **trigger** is the alarm that fires automatically when something happens (a row is edited). Both keep rules in one place, whichever app, script or dashboard touches the data. And one function call is **atomic**: creating a team and making its creator the owner either both happen or neither does.

## What you will build
Migration 3 for the task board: a trigger that keeps `tasks.updated_at` current, and `create_team(team_name)`, a function that creates a team and its first owner in one step. A script calls it through the API and shows what a visitor and a direct insert are refused.

## Before you start
- Time: about 75 minutes. Lessons 01 and 02 finished (migrations 000001 and 000002 and `seed.sql` exist; the stack runs).
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/supabase/201-hero-to-super-hero/phase-1-local-development-and-migrations/03-database-functions-triggers-and-rpc/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- Unchanged: everything from lessons 01 and 02. If you left the lesson 02 exercise migration (`20260201000090_...`) in `supabase/migrations`, delete it now.
- Recommended, not required: [Databases 201, functions and procedures](../../../databases/201-hero-to-super-hero/phase-3-programmable-database/09-functions-and-procedures.md) and [triggers](../../../databases/201-hero-to-super-hero/phase-3-programmable-database/10-triggers-and-auditing.md).

## Steps

### Step 1. Create the migration
**Folder: `supabase-201`**
```powershell
npx supabase migration new team_functions
```
Open the new file and paste the SQL below. (The pack calls it `20260201000003_team_functions.sql`.)

**File: `supabase/migrations/<timestamp>_team_functions.sql`**
```sql
-- Lesson 03: a trigger that keeps updated_at current, and a function that creates a team.
alter table public.tasks
  add column updated_at timestamptz not null default now();

create function public.set_updated_at()
returns trigger
language plpgsql
set search_path = ''
as $$
begin
  new.updated_at = now();
  return new;
end;
$$;

-- Nobody calls a trigger function directly; only the trigger runs it.
revoke execute on function public.set_updated_at() from public, anon, authenticated;

create trigger tasks_set_updated_at
  before update on public.tasks
  for each row
  execute function public.set_updated_at();

-- Creating a team and its first owner must happen together or not at all.
create function public.create_team(team_name text)
returns uuid
language plpgsql
security definer
set search_path = ''
as $$
declare
  new_team_id uuid;
  caller uuid := (select auth.uid());
begin
  if caller is null then
    raise exception 'You must be signed in to create a team' using errcode = '28000';
  end if;

  insert into public.teams (name, created_by)
  values (team_name, caller)
  returning id into new_team_id;

  insert into public.team_members (team_id, user_id, role)
  values (new_team_id, caller, 'owner');

  return new_team_id;
end;
$$;

-- Functions are executable by everybody by default. Allow only signed-in users.
revoke execute on function public.create_team(text) from public, anon;
grant execute on function public.create_team(text) to authenticated;
```

### Step 2. Apply it
```powershell
npx supabase db reset
```
Expected result (typical): the three migrations and the seed are applied without errors.

### Step 3. Watch the trigger work
Run the insert demo, then (as a separate command, so it is a later transaction) the update demo.

**File: `sql/03-trigger-demo-insert.sql`**
```sql
-- Create one demo task in the seeded team (runs as the database owner, so RLS is bypassed).
delete from public.tasks where title like 'Trigger demo%';

insert into public.tasks (team_id, title)
values ('00000000-0000-0000-0000-0000000000a1', 'Trigger demo')
returning title, created_at = updated_at as untouched;
```

**File: `sql/03-trigger-demo-update.sql`**
```sql
-- Run this as a separate statement, after the insert demo: the trigger stamps a later time.
update public.tasks set title = 'Trigger demo (edited)' where title = 'Trigger demo';

select title, updated_at > created_at as touched
from public.tasks
where title like 'Trigger demo%';
```
```powershell
npx supabase db query -f sql/03-trigger-demo-insert.sql
npx supabase db query -f sql/03-trigger-demo-update.sql
```
**Predict first:** after the update, is `updated_at` later than `created_at`? You never wrote `updated_at` in the `update` statement.

Expected result: the first command shows one row, `Trigger demo` with `untouched` true (both timestamps were set by the same insert). The second shows `Trigger demo (edited)` with `touched` true.

### Step 4. Call the function through the API
**File: `scripts/03-rpc.mjs`**
```javascript
import { createClient } from '@supabase/supabase-js';

const options = { auth: { persistSession: false, autoRefreshToken: false } };
const makeClient = () => createClient(process.env.SUPABASE_URL, process.env.SUPABASE_PUBLISHABLE_KEY, options);
const show = (error) => (error ? `${error.code} ${error.message}` : 'worked');

const client = makeClient();
const signUp = await client.auth.signUp({
  email: `rpc-${Date.now()}@example.com`,
  password: 'correct-horse-battery',
});
if (signUp.error) {
  console.error('Sign up failed:', signUp.error.message);
  process.exit(1);
}

const created = await client.rpc('create_team', { team_name: 'Rocket crew' });
console.log('Created a team:', typeof created.data === 'string' && created.data.length === 36);

const direct = await client.from('teams').insert({ name: 'Sneaky team' });
console.log('Direct insert into teams:', show(direct.error));

const visitor = makeClient();
const refused = await visitor.rpc('create_team', { team_name: 'Visitor team' });
console.log('A visitor calls create_team:', show(refused.error));
```

## Run it
**Predict first:** the signed-in user may call `create_team`, yet a direct `insert` into `teams` is refused. Which lock makes the difference, and why does the function succeed?

```powershell
node --env-file=.env scripts/03-rpc.mjs
```
Expected output (the two refusals are the typical Postgres texts):
```text
Created a team: true
Direct insert into teams: 42501 permission denied for table teams
A visitor calls create_team: 42501 permission denied for function create_team
```

## How it works
- **A function** is code stored in the database. `create function public.create_team(team_name text) returns uuid ...` takes a text and returns the new team's id. The body is **PL/pgSQL**, Postgres's procedural language: `declare` variables, `begin ... end`, `if`, `raise exception`, `insert ... returning ... into`.
- **A trigger** binds a function to an event: `before update on public.tasks for each row execute function set_updated_at()`. Before every updated row is written, the function edits the row (`new`) and returns it. The application cannot forget to set `updated_at`, and a dashboard edit gets the same behaviour. (`now()` is the transaction's start time; two statements inside one transaction share it, which is why the demo runs them separately.)
- **RPC** (remote procedure call) is how the Data API exposes functions: every function in an exposed schema becomes `POST /rest/v1/rpc/<name>`, and `supabase.rpc('create_team', { team_name })` sends it. Arguments are matched by **name**.
- **`security invoker` (the default)** runs the function with the caller's privileges and RLS applies inside it. **`security definer`** runs it with the privileges of the function's owner (`postgres`, which bypasses RLS). We need that here: a normal user has no right to insert into `teams`, yet "create my team" must work, and the function itself decides who may call it and what exactly happens. That power is why definer functions are reviewed twice.
- **Hardening a definer function** has three parts. (1) `set search_path = ''` makes the function ignore the caller's search path, so nobody can plant a look-alike table or function in a schema earlier in the path; every name inside is written with its schema (`public.teams`, `auth.uid()`). (2) Take privileges away: Postgres grants `execute` on new functions to `public` (everybody) by default, so we `revoke ... from public, anon` and `grant ... to authenticated`. (3) Check the caller **inside** (`caller is null` raises an error) because the function bypasses RLS.
- The visitor's error is `permission denied for function create_team`: the **grant** fails before the function body runs. The direct insert fails because `authenticated` has no insert grant on `teams` (lesson 04 will open reads and writes with policies, but team creation will stay in this function).
- `(select auth.uid())` inside the function is the same helper you know from policies; here it reads the caller's JWT claims even though the function runs as its owner.

> **Why this, not that.**
> *RPC function vs several client calls.* Two client calls (insert team, insert member) can fail halfway and leave a team without an owner; one function runs both in one transaction. Use functions for multi-step writes that must be atomic.
> *Function vs trigger.* Use a trigger for something that must happen whatever the entry point (timestamps, audit rows); use a function for an operation a client asks for.
> *Function vs Edge Function.* Database functions are fast, transactional and next to the data but limited to SQL and PL/pgSQL; Edge Functions (lesson 07) run TypeScript, can call other services and keep secrets, but add a network hop and no transaction with your tables.
> *Definer vs invoker.* Default to invoker (RLS protects you). Use definer only when the work must cross the policies, and then lock it down as above.

**Common misconception:** "a function in `public` is private because my table policies are strict." Functions are not covered by RLS. Whoever has `execute` can call them, and a definer function runs with the owner's power. Review their grants as carefully as your policies.

## Try it
Starter: `exercise/starter/supabase/migrations/20260201000091_rename_team.sql` (copy it into your `supabase/migrations`).
1. **Guided.** Finish `rename_team(target_team, new_name)`: raise an error with code `42501` unless the caller is an owner or admin of the team, and set the two privilege lines. Apply it with `npx supabase migration up`.
2. **Change.** Extend `scripts/03-rpc.mjs` to call `rename_team` for the team you created and to try it as a second user who is not a member. What do you expect each call to return?
3. **Stretch (optional).** Should `create_team` limit how many teams one user may create? Where would you enforce it (function, trigger, constraint)? Sketch the SQL idea in words.
Delete the exercise migration when you are done, then run `npx supabase db reset`.

<details><summary>Solution</summary>

**File: `exercise/solution/supabase/migrations/20260201000091_rename_team.sql`**
```sql
-- Exercise solution: a function that lets an owner or admin rename a team.
create function public.rename_team(target_team uuid, new_name text)
returns void
language plpgsql
security definer
set search_path = ''
as $$
begin
  if not exists (
    select 1
    from public.team_members
    where team_id = target_team
      and user_id = (select auth.uid())
      and role in ('owner', 'admin')
  ) then
    raise exception 'Only an owner or admin can rename a team' using errcode = '42501';
  end if;

  update public.teams set name = new_name where id = target_team;
end;
$$;

revoke execute on function public.rename_team(uuid, text) from public, anon;
grant execute on function public.rename_team(uuid, text) to authenticated;
```
Rung 2: for the owner, `rpc('rename_team', { target_team, new_name })` returns no error (the function returns `void`, so `data` is `null`); for a non-member the call returns an error with code `42501` and the message from `raise exception`. Rung 3: a trigger or the function can count teams by `created_by` and raise an exception above a limit; a constraint cannot count rows, and a unique index only expresses "at most one".

</details>

## Check yourself
1. What runs `set_updated_at`, and who may call it directly? <details><summary>Answer</summary>The trigger runs it before each row update; nobody may call it directly because execute was revoked.</details>
2. Why is `set search_path = ''` on a definer function important? <details><summary>Answer</summary>It stops a caller from changing which schema is searched first, which could redirect the function to look-alike objects.</details>
3. What does `execute` on a new function default to? <details><summary>Answer</summary>Everybody (`public`), so you revoke it and grant it only to the roles that need it.</details>
4. Why does the direct insert into `teams` fail but `create_team` succeed? <details><summary>Answer</summary>`authenticated` has no insert grant on `teams`; the definer function runs as its owner, which may insert.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| `function public.create_team(team_name => text) does not exist` or `Could not find the function public.create_team(team_name) in the schema cache` (typical message) | The argument name or type differs, or the migration was not applied | Call it with `{ team_name: '...' }` and run `npx supabase db reset` |
| `permission denied for function create_team` for a signed-in user (typical) | The `grant execute ... to authenticated` line is missing | Add it in a new migration |
| `You must be signed in to create a team` | `auth.uid()` was null: no valid session | Sign in; for scripts keep the session on the client that calls `rpc` |
| `relation "teams" does not exist` inside the function (typical message) | A name without schema while `search_path` is empty | Write every table and function with its schema |
| `trigger "tasks_set_updated_at" for relation "tasks" already exists` (typical message) | The trigger was created twice (for example by editing an applied migration) | `npx supabase db reset`, and keep each object in one migration |
| `updated_at` does not change | The update ran in the same transaction as the insert, or the trigger is missing | Run the demos as separate statements; check the trigger exists |

## Best practice
Treat every `security definer` function as a public API of your database: set `search_path`, schema-qualify every name, revoke `execute` from `public`, grant it explicitly, and validate the caller inside. Source: Supabase, "Database Functions" https://supabase.com/docs/guides/database/functions

## Going further
- PostgREST on functions as RPC: https://docs.postgrest.org/en/stable/references/api/functions.html
- Postgres on `CREATE FUNCTION` (security and search_path): https://www.postgresql.org/docs/current/sql-createfunction.html
- The same pattern in the platform capstone's team creation: [capstones/platform](../../../../capstones/platform/README.md).

## Summary
- You wrote a trigger and a definer function, and applied them as migration 3.
- You called the function with `rpc()` and read why direct writes and visitors are refused.
- You hardened a definer function with `search_path`, explicit grants and an inside check.

## Next lesson
04. RLS design patterns and performance: open the tables with policies for owners, team members and roles, and keep them fast.

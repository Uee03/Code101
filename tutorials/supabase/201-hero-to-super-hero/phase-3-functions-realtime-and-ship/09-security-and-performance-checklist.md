---
track: supabase
level: 201
phase: 3
phase_name: functions-realtime-and-ship
lesson: 09
title: "Security and performance checklist"
time: 70 min
prerequisites: [supabase.201.2.05, supabase.201.3.08]
versions: { supabase_cli: "3.5.0", node: ">=22", docker: "Docker Desktop or a Docker-compatible runtime" }
verified: not yet run
source: source/supabase/201-hero-to-super-hero/phase-3-functions-realtime-and-ship/09-security-and-performance-checklist/
assets: []
---

# 09. Security and performance checklist

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
- Audit a Supabase project for the common exposure mistakes: tables without RLS, over-wide grants, callable functions, leaked keys.
- Write a guard test that fails when a new table or function breaks a rule, and fix what it finds.
- Change the default privileges so new objects start locked.
- Run the Security and Performance Advisors and name the next measurements to take.

## Recap
1. Which policies protect Broadcast and Presence messages? <details><summary>Answer</summary>Policies on `realtime.messages`, with private channels.</details>
2. Why should a webhook function verify a signature? <details><summary>Answer</summary>The caller is another server with no user token; the signature proves it knows the secret and the body was not changed.</details>
3. What happens to a role claim when the role is revoked? <details><summary>Answer</summary>It stays in existing tokens until they expire or refresh.</details>

## Why it matters
Before a restaurant opens, the inspector walks through with a checklist: exits, fire extinguishers, fridge temperatures. They do not need to be a chef; they check the same things in every kitchen, and a missing item is a finding, not an opinion. A Supabase project also has a short list of places where data leaks in practice. Most breaches of "backend as a service" apps are not clever attacks: they are a table nobody locked, a key that reached a browser, or a function everyone could call. A checklist plus an automated test turns "I think it is secure" into "this fails the build if it is not".

## What you will build
A guard test (`security_guard_test.sql`) with four assertions, run first to **fail** (it finds a real gap from lesson 08), then fixed by migration 7 that also revokes risky default privileges. You also add two audit queries, tighten two `config.toml` keys, and keep a `SECURITY-CHECKLIST.md` in the repository.

## Before you start
- Time: about 70 minutes. Lessons 01 to 08 finished (migrations 1 to 6 applied; the stack running). Delete leftover exercise migrations first.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/supabase/201-hero-to-super-hero/phase-3-functions-realtime-and-ship/09-security-and-performance-checklist/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- Unchanged: lessons 01 to 08.

## Steps

### Step 1. Audit by hand first
Two small queries answer the first two questions of any audit.

**File: `sql/09-audit-rls.sql`**
```sql
-- Audit 1: tables in public without Row Level Security. The answer should be: no rows.
select c.relname as table_without_rls
from pg_class c
join pg_namespace n on n.oid = c.relnamespace
where n.nspname = 'public' and c.relkind = 'r' and not c.relrowsecurity;
```

**File: `sql/09-audit-grants.sql`**
```sql
-- Audit 2: which table-level privileges do the API roles hold in public?
select table_name, grantee, string_agg(privilege_type, ', ' order by privilege_type) as privileges
from information_schema.role_table_grants
where table_schema = 'public' and grantee in ('anon', 'authenticated')
group by table_name, grantee
order by table_name, grantee;
```
**Folder: `supabase-201`**
```powershell
npx supabase db query -f sql/09-audit-rls.sql
npx supabase db query -f sql/09-audit-grants.sql
```
**Predict first:** which privileges does `authenticated` hold on `tasks`? (Remember lesson 04: `update` was granted only on columns.)

Expected result: the first query returns no rows (every table has RLS). The second shows no row for `anon` and three rows for `authenticated`: `tasks` with `DELETE, INSERT, SELECT`; `team_members` with `DELETE, INSERT, SELECT`; `teams` with `DELETE, SELECT`. Column-level `update` grants do not appear in this view; they are in `information_schema.column_privileges`. `user_roles` does not appear because no API role has any grant on it.

### Step 2. Write the guard test
A manual audit is a snapshot. A test is a rule that keeps being checked. This test asserts four rules and runs with every `supabase test db`.

**File: `supabase/tests/security_guard_test.sql`**
```sql
begin;
select plan(4);

select is_empty(
  $$select c.relname
    from pg_class c
    join pg_namespace n on n.oid = c.relnamespace
    where n.nspname = 'public' and c.relkind = 'r' and not c.relrowsecurity$$,
  'every table in public has row level security'
);

select is_empty(
  $$select table_name
    from information_schema.role_table_grants
    where table_schema = 'public' and grantee = 'anon'$$,
  'anon holds no table grants in public'
);

select is_empty(
  $$select p.proname
    from pg_proc p
    join pg_namespace n on n.oid = p.pronamespace
    where n.nspname = 'public'
      and p.prosecdef
      and has_function_privilege('anon', p.oid, 'execute')$$,
  'anon cannot execute any security definer function in public'
);

select is_empty(
  $$select p.proname
    from pg_proc p
    join pg_namespace n on n.oid = p.pronamespace
    where n.nspname = 'private'
      and has_function_privilege('anon', p.oid, 'execute')$$,
  'anon cannot execute anything in the private schema'
);

select * from finish();
rollback;
```
Each `is_empty` query lists **offenders**; the assertion passes when the list is empty, and the failure output names the offenders, which is why the test queries are written as "find the bad things".

### Step 3. Run it and read the failure
```powershell
npx supabase test db
```
**Predict first:** which assertion do you expect to fail, and which function will be named? (Think about lesson 08, where `private.topic_team_id` got only `grant execute ... to authenticated`.)

Expected output (typical TAP; the other test files pass):
```text
supabase/tests/security_guard_test.sql .. 
not ok 4 - anon cannot execute anything in the private schema
#         Failed test 4: "anon cannot execute anything in the private schema"
...
Result: FAIL
```
The test found a real gap: Postgres gives `execute` on every new function to `public` (everybody), including `anon`, unless you revoke it. `anon` still cannot reach the function through the API (the schema is not exposed and has no `usage` for `anon`), but "not reachable today" is a weaker promise than "not allowed". Defense in depth means both.

### Step 4. Fix it with a migration
**Folder: `supabase-201`**
```powershell
npx supabase migration new hardening
```
**File: `supabase/migrations/<timestamp>_hardening.sql`** (the pack calls it `20260201000007_hardening.sql`)
```sql
-- Lesson 09: harden the defaults, and close the gap that the audit finds.
-- New tables, sequences and functions that postgres creates in public no longer reach the API roles by default.
-- (service_role is left alone: it is for trusted server-side code only.)
alter default privileges for role postgres in schema public
  revoke all on tables from anon, authenticated;
alter default privileges for role postgres in schema public
  revoke all on sequences from anon, authenticated;
alter default privileges for role postgres in schema public
  revoke all on functions from anon, authenticated;

-- Postgres gives execute on every new function to everybody (public). Take that away for functions postgres creates.
-- From now on every new function needs an explicit grant to the roles that may call it.
alter default privileges for role postgres
  revoke execute on functions from public;

-- The audit found helper functions in private that anon could execute. Only signed-in users need them.
revoke execute on all functions in schema private from public, anon;
grant execute on all functions in schema private to authenticated;
```
```powershell
npx supabase db reset
npx supabase test db
```
Expected result: all test files pass, including `security_guard_test.sql` (`Result: PASS`).

### Step 5. Tighten the configuration
Merge these two keys into the `[api]` section of `supabase/config.toml` (replace the lines from lesson 01).

**File: `supabase/config.toml` (excerpt: the keys this lesson changes)**
```toml
# Excerpt: the keys this lesson changes in your generated file.
[api]
schemas = ["public", "storage"]
max_rows = 200
```
`graphql_public` is removed from the exposed schemas because the app does not use GraphQL (less surface), and no request may return more than 200 rows (a guard against runaway queries; paginate for more). Restart the stack (`npx supabase stop`, `npx supabase start`).

### Step 6. Keep the checklist in the repository
**File: `docs/SECURITY-CHECKLIST.md`**
```markdown
# Security and performance checklist

Review it before every release. Tick an item only when you checked it, not when you assume it.

## Exposure
- [ ] `[api] schemas` lists only schemas you mean to expose (here: `public`, `storage`).
- [ ] Helper functions live in a schema that is not exposed (`private`).
- [ ] New tables, sequences and functions need explicit grants (default privileges revoked).
- [ ] `[api] max_rows` is set to a sensible limit.

## Data access
- [ ] Every table in `public` has Row Level Security on (the guard test proves it).
- [ ] Each role has only the grants it needs; column-level `update` grants where possible.
- [ ] Policies name their role (`to authenticated`) and wrap helpers as `(select auth.uid())`.
- [ ] Columns used by policies are indexed.
- [ ] Every `security definer` function sets `search_path`, is schema-qualified, and has explicit `execute` grants.
- [ ] Policies never trust `user_metadata`.

## Keys and secrets
- [ ] The secret key is used only in scripts and functions on trusted machines, never in a browser app.
- [ ] No `.env` is committed; `.env.example` holds fake values only.
- [ ] Function secrets live in `supabase/functions/.env` locally and in the platform secret store when hosted.

## Services
- [ ] Storage buckets are private unless the files are meant to be public; size and type limits are set; policies cover each action.
- [ ] Broadcast and Presence use private channels with `realtime.messages` policies.
- [ ] Webhook endpoints verify a signature (and a timestamp) before they act.
- [ ] Edge Functions keep `verify_jwt` on unless they authenticate callers another way.
- [ ] Auth: e-mail confirmation on, rate limits reviewed, strong passwords required, MFA offered for staff.

## Verification
- [ ] `npx supabase test db` passes in CI on every pull request.
- [ ] `npx supabase db advisors` shows no unexpected security warnings.
- [ ] Slow queries were measured with `explain (analyze, buffers)` before and after each change.
```

## Run it
Run the full cycle once more and the advisors:

```powershell
npx supabase db reset
npx supabase test db
npx supabase db advisors --type security
```
Expected output: the pgTAP summary ends with `Result: PASS`. The advisors command prints findings of the Security Advisor (for example missing RLS, exposed views, functions with a mutable search path) as a list; the exact wording and which findings appear depend on the CLI version, so read each one and decide. CI can fail the build with `--fail-on error` (or `warn`).

## How it works
**The checklist, by risk**

| Risk | What goes wrong | The rule in this track | How to check |
|---|---|---|---|
| Open table | A table in an exposed schema without RLS is readable and writable by any role with a grant | RLS on in the migration that creates the table | Guard test 1; audit 1 |
| Over-wide grants | New tables grant everything to `anon` and `authenticated` by default on many projects; adding policies does not remove grants | Revoke default privileges; grant per table and column | Guard test 2; audit 2 |
| Callable functions | `execute` defaults to everybody; RLS does not cover functions; `security definer` runs as the owner | Revoke from `public`; grant explicitly; `search_path = ''` | Guard tests 3 and 4 |
| Leaked key | The secret key (and legacy `service_role`) bypasses RLS | Never in a browser or Git; scripts and functions only; rotate if leaked | Search the repository and bundle for `sb_secret_` |
| Trusting the client | Policies reading `user_metadata`; checks only in the app | Authorize on `app_metadata` or hook claims; rules in the database | Code review; pgTAP |
| Unsigned webhooks | Anyone can post to the endpoint | Signature plus timestamp; `verify_jwt` only off when you do it | Lesson 07 script |
| Public storage | A public bucket serves every file to anyone with the link | Private buckets, size and type limits, per-user folder policies | Lesson 101.06 and Storage settings |
| Open channels | Public Realtime channels accept anyone | `private: true` and `realtime.messages` policies | Lesson 08 script |
| Abuse | Unlimited sign-ups, sign-ins, queries | Auth rate limits (`[auth.rate_limit]`), `max_rows`, captcha and MFA where needed; a Data API pre-request function for custom limits (it applies to the Data API only) | Config review |
| No safety net | A bad migration or deletion | Backups and point-in-time recovery on hosted plans, tested restores | Platform settings (check your plan) |

**Where grants and RLS meet.** The Data API checks **grants** first (which role may touch the table at all), then **policies** (which rows). A missing grant gives `42501 permission denied`; a missing policy gives an empty result. The platform is moving new projects towards "nothing is exposed until you grant it"; this lesson makes your project behave that way regardless of the platform default, because grants and RLS belong together in the same migration.

**`alter default privileges`** changes what *future* objects get; existing ones keep their grants, which is why the migration also revokes explicitly for the private schema. The last `revoke execute ... from public` is global for functions that `postgres` creates, so a future helper function without an explicit grant will fail until you grant it. That is the point: silent exposure becomes a loud error in development.

**Performance, measured not guessed.** Security rules run on every query, so check cost too: (1) policy columns are indexed (`team_members_user_id_idx`, `tasks_team_id_idx`); (2) policies call helpers inside `(select ...)`; (3) pagination (`range`, `limit`) and `max_rows` cap result sizes; (4) `explain (analyze, buffers)` on the query shapes your app really sends, run as the role that sends them (`set role authenticated` as in lesson 04); (5) `npx supabase inspect db` has report commands (for example `index-stats`, `table-stats`, `outliers`, `locks`) that look at the real database and run against local by default (add `--remote` for the linked project). Do not copy performance numbers from articles: measure your own tables.

> **Why this, not that.**
> *Guard tests vs a one-off review.* A review ages the day after it is done; a test fails the pull request that introduces the problem.
> *Revoking default privileges vs trusting every author to remember.* People forget; defaults do not. Make the safe path the default.
> *Advisors vs your own tests.* Advisors are broad and maintained by Supabase (use them on every release); your tests encode your own rules (use both).
> *Rate limits in config vs a pre-request function.* Config limits cover Auth endpoints; for Data API limits per user or per IP use a pre-request function, and remember it does not cover Realtime or Storage.

**Common misconception:** "if my policies are right I am safe." Policies do not cover functions, grants, keys, buckets, channels or webhooks. Security is the checklist, not one mechanism.

## Try it
Starter: `exercise/starter/supabase/tests/hook_privileges_test.sql` (copy it into `supabase/tests`). One of the three assertions is written.
1. **Guided.** Add the two missing assertions (the authenticated role cannot call the access token hook, the `supabase_auth_admin` role can). Run `npx supabase test db`.
2. **Change.** Add a fifth assertion to `security_guard_test.sql` (do not forget `plan(5)`): no table in `public` is in the `supabase_realtime` publication without RLS. Which catalog view lists published tables?
3. **Stretch (optional).** Draft a one-page "key rotation" procedure: what you do when you suspect the secret key leaked (where it may be used, how to replace it, what to restart).

<details><summary>Solution</summary>

**File: `exercise/solution/supabase/tests/hook_privileges_test.sql`**
```sql
begin;
select plan(3);

select ok(
  not has_function_privilege('anon', 'public.custom_access_token_hook(jsonb)', 'execute'),
  'anon cannot call the access token hook'
);

select ok(
  not has_function_privilege('authenticated', 'public.custom_access_token_hook(jsonb)', 'execute'),
  'authenticated cannot call the access token hook'
);

select ok(
  has_function_privilege('supabase_auth_admin', 'public.custom_access_token_hook(jsonb)', 'execute'),
  'the Auth service can call the access token hook'
);

select * from finish();
rollback;
```
Rung 2: the view is `pg_publication_tables`; join it to `pg_class` on schema and table name and keep rows with `not relrowsecurity`. Rung 3: generate a new key in the dashboard, update the secret stores (local `.env`, CI secrets, function secrets), redeploy functions, revoke the old key, search logs and Git history for the old value, and note when and why.

</details>

## Check yourself
1. Why can a function in `private` still be a risk if the schema is not exposed? <details><summary>Answer</summary>`execute` defaults to everybody, so a future change (exposing the schema, a view or another function calling it) could open it; deny explicitly.</details>
2. What does `alter default privileges ... revoke ... from anon, authenticated` change, and what does it not change? <details><summary>Answer</summary>It changes grants of future objects only; existing objects keep their grants until you revoke them.</details>
3. Which two checks does the Data API run, in which order? <details><summary>Answer</summary>Grants (role may use the table), then RLS policies (which rows).</details>
4. Why measure with `explain (analyze, buffers)` instead of copying numbers? <details><summary>Answer</summary>Costs depend on your data, indexes and hardware; only a measurement on your own tables is evidence.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| Guard test 4 fails after the fix | A newer function in `private` was created after the migration | Run the `revoke/grant on all functions in schema private` lines in the migration that creates it |
| `permission denied for function ...` after the hardening migration (typical message) | A new function relies on the old "everybody may execute" default | Add an explicit `grant execute ... to` the right role |
| `permission denied for table ...` after the hardening migration | A new table has no grants because the defaults are revoked | Grant the needed operations in the same migration as the table |
| The advisors command prints nothing useful (typical) | The stack is not running or the CLI version prints a different format | Start the stack; read `npx supabase db advisors --help` |
| `config.toml` change has no effect | The stack was not restarted | `npx supabase stop`, then `npx supabase start` |
| Realtime or Storage breaks after removing a schema from `[api] schemas` (typical) | The schema is needed by that feature | `public` and `storage` are always included; add back what your app uses |

## Best practice
Make the secure path the default (revoke default privileges, RLS in every create-table migration), encode your rules as pgTAP guard tests, and run the Security and Performance Advisors on every release. Source: Supabase, "Securing your API" https://supabase.com/docs/guides/api/securing-your-api

## Going further
- Production checklist: https://supabase.com/docs/guides/deployment/going-into-prod
- Advisors: https://supabase.com/docs/guides/observability/advisors
- Platform security of the capstone: [capstones/platform](../../../../capstones/platform/README.md).

## Summary
- You audited tables, grants and functions with SQL and with a guard test that fails on a real gap.
- You fixed the gap and changed the default privileges so new objects start locked.
- You tightened the exposed schemas and row limit, ran the advisors and kept a written checklist.

## Next lesson
10. Project: multi-tenant task board: put it all together in a small app with teams, roles, realtime and presence.

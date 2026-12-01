---
track: supabase
level: 201
phase: 2
phase_name: rls-and-auth
lesson: 05
title: "Testing RLS with pgTAP"
time: 75 min
prerequisites: [supabase.201.2.04]
versions: { supabase_cli: "3.5.0", node: ">=22", docker: "Docker Desktop or a Docker-compatible runtime" }
verified: not yet run
source: source/supabase/201-hero-to-super-hero/phase-2-rls-and-auth/05-testing-rls-with-pgtap/
assets: []
---

# 05. Testing RLS with pgTAP

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
- Write a pgTAP test file that proves what each role may and may not do.
- Switch roles and identities inside a test with `set local role` and `set local request.jwt.claim.sub`.
- Choose the right assertion for each kind of denial: `throws_ok`, `is_empty`, `results_eq`.
- Run the suite with `supabase test db` and read the result.

## Recap
1. Why did Carol get an empty list when reading but an error when inserting? <details><summary>Answer</summary>Select policies hide rows silently; a failed `with check` on a new row raises an error.</details>
2. Where do the membership helper functions live and why? <details><summary>Answer</summary>In schema `private`, which the API does not expose; they are `security definer` so they avoid policy recursion.</details>
3. What makes `(select auth.uid())` faster than `auth.uid()`? <details><summary>Answer</summary>Postgres evaluates it once per statement (an initPlan) instead of once per row.</details>

## Why it matters
A security guard who has never been tested may be asleep. In lesson 04 you proved the policies by hand with a script, once. A **test suite** proves them every time the schema changes, on every pull request, in seconds, with no server and no browser. RLS bugs are silent: a wrong policy usually shows as "works for me" until a customer sees someone else's data. The Supabase docs say it plainly: until the suite passes, you do not know whether the policies do what you intended.

## What you will build
`supabase/tests/rls_teams_tasks_test.sql`: fourteen assertions about `teams`, `team_members` and `tasks`, run with `npx supabase test db`.

## Before you start
- Time: about 75 minutes. Lesson 04 finished: migrations 1 to 4 applied and the stack running (`npx supabase db reset` if unsure).
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/supabase/201-hero-to-super-hero/phase-2-rls-and-auth/05-testing-rls-with-pgtap/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- Unchanged: everything from lessons 01 to 04. Delete leftover exercise migrations (`...0090`, `...0091`, `...0092`) first so the tests run against the lesson schema.
- This lesson **tests the database**; there are no client unit tests in this track.

## Steps

### Step 1. Know the vocabulary
**pgTAP** is a unit testing framework written in SQL and PL/pgSQL. A test file is a SQL script that prints lines in the **TAP** format (Test Anything Protocol): `ok 1 - description` or `not ok 2 - description`. `supabase test db` starts the pgTAP runner (`pg_prove`) in a container, runs every `.sql` file under `supabase/tests/` against your **local** database, and prints a summary. It enables the pgTAP extension for the run. Each file runs inside its own transaction that you `rollback`, so tests leave no data behind.

### Step 2. Create the test file
You can create a skeleton with the CLI (`npx supabase test new rls_teams_tasks`), then replace its content. The file name ends in `_test.sql`.

**Folder: `supabase-201`**
```powershell
npx supabase test new rls_teams_tasks
```
Expected result (typical): a file under `supabase/tests/` with a starter template. Replace the whole content with the test below (the pack names it `rls_teams_tasks_test.sql`; use any name that ends in `_test.sql`).

**File: `supabase/tests/rls_teams_tasks_test.sql`**
```sql
begin;
select plan(14);

-- Fixtures: three users, two teams, a few tasks. They live only inside this transaction.
insert into auth.users (id, email) values
  ('aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', 'alice@example.com'),
  ('bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb', 'bob@example.com'),
  ('cccccccc-cccc-cccc-cccc-cccccccccccc', 'carol@example.com');

insert into public.teams (id, name, created_by) values
  ('11111111-1111-1111-1111-111111111111', 'Rocket crew', 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa'),
  ('22222222-2222-2222-2222-222222222222', 'Garden club', 'cccccccc-cccc-cccc-cccc-cccccccccccc');

insert into public.team_members (team_id, user_id, role) values
  ('11111111-1111-1111-1111-111111111111', 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', 'owner'),
  ('11111111-1111-1111-1111-111111111111', 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb', 'member'),
  ('22222222-2222-2222-2222-222222222222', 'cccccccc-cccc-cccc-cccc-cccccccccccc', 'owner');

insert into public.tasks (team_id, title, created_by) values
  ('11111111-1111-1111-1111-111111111111', 'Alice task', 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa'),
  ('11111111-1111-1111-1111-111111111111', 'Bob task', 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb'),
  ('22222222-2222-2222-2222-222222222222', 'Carol task', 'cccccccc-cccc-cccc-cccc-cccccccccccc');

-- Structure: RLS is on for every table.
select ok((select relrowsecurity from pg_class where oid = 'public.teams'::regclass), 'RLS is on for teams');
select ok((select relrowsecurity from pg_class where oid = 'public.team_members'::regclass), 'RLS is on for team_members');
select ok((select relrowsecurity from pg_class where oid = 'public.tasks'::regclass), 'RLS is on for tasks');

-- A visitor holds no grant, so the request stops before any policy runs.
set local role anon;
select throws_ok($$select * from public.tasks$$, '42501', null, 'anon cannot read tasks');

-- Alice: owner of the Rocket crew.
set local role authenticated;
set local request.jwt.claim.sub = 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa';

select results_eq(
  $$select title from public.tasks order by title$$,
  array['Alice task', 'Bob task'],
  'a member sees the tasks of her own team only'
);
select is_empty(
  $$select * from public.teams where id = '22222222-2222-2222-2222-222222222222'$$,
  'a member cannot see another team'
);
select results_eq(
  $$insert into public.tasks (team_id, title)
    values ('11111111-1111-1111-1111-111111111111', 'New task')
    returning title$$,
  array['New task'],
  'a member can add a task to her team'
);
select throws_ok(
  $$insert into public.tasks (team_id, title)
    values ('22222222-2222-2222-2222-222222222222', 'Sneaky task')$$,
  '42501',
  null,
  'a member cannot add a task to another team'
);

-- Bob: plain member of the Rocket crew.
set local request.jwt.claim.sub = 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb';

select is_empty(
  $$update public.team_members set role = 'owner'
    where user_id = 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb'
    returning role$$,
  'a member cannot promote himself'
);
select is_empty(
  $$delete from public.tasks where title = 'Alice task' returning title$$,
  'a member cannot delete a task that someone else created'
);
select results_eq(
  $$delete from public.tasks where title = 'Bob task' returning title$$,
  array['Bob task'],
  'a member can delete the task he created'
);

-- Carol: owner of the Garden club, outsider to the Rocket crew.
set local request.jwt.claim.sub = 'cccccccc-cccc-cccc-cccc-cccccccccccc';

select results_eq(
  $$select title from public.tasks$$,
  array['Carol task'],
  'a user sees only the tasks of her own team'
);
select throws_ok(
  $$insert into public.team_members (team_id, user_id, role)
    values ('11111111-1111-1111-1111-111111111111', 'cccccccc-cccc-cccc-cccc-cccccccccccc', 'member')$$,
  '42501',
  null,
  'an outsider cannot add herself to a team'
);

-- Alice again: the owner may add an admin.
set local request.jwt.claim.sub = 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa';

select results_eq(
  $$insert into public.team_members (team_id, user_id, role)
    values ('11111111-1111-1111-1111-111111111111', 'cccccccc-cccc-cccc-cccc-cccccccccccc', 'admin')
    returning role$$,
  array['admin'],
  'an owner can add an admin'
);

select * from finish();
rollback;
```

## Run it
**Predict first:** count the assertions in the file (the `select ok`, `throws_ok`, `results_eq`, `is_empty` lines). Does the count match `plan(14)`? What would happen if you added a fifteenth assertion and forgot to change the plan?

```powershell
npx supabase test db
```
Expected output (typical `pg_prove` summary; the CLI may print extra lines about the target database):
```text
supabase/tests/rls_teams_tasks_test.sql .. ok
All tests successful.
Files=1, Tests=14, ...
Result: PASS
```
If something fails you see `not ok N - description` with a diagnostic of what was expected and what the database returned.

## How it works
- `begin; ... rollback;` wraps the file in one transaction, so every fixture disappears at the end. `select plan(14);` declares how many assertions must run; `select * from finish();` checks the count and prints the verdict. If the file stops early (an unexpected error), the plan is not met and the file fails loudly.
- **Fixtures are inserted as the test runner's own role**, which is a powerful Postgres role that is *not* subject to RLS. That is why the fixture inserts at the top work even though the API roles may not insert into `teams`. This is also the biggest trap: **a test that forgets `set local role authenticated` runs with RLS bypassed and proves nothing.**
- `set local role anon;` and `set local role authenticated;` switch the current role for the rest of the transaction, exactly as the API does for a request. `set local request.jwt.claim.sub = '<uuid>';` sets the claim that `auth.uid()` reads: the identity of the caller. Change it to act as another user in the same file.
- **Choose the assertion by how the denial works.**

| Denied by | Postgres does | Assert with |
|---|---|---|
| A missing grant (visitor reads `tasks`) | raises `42501` | `throws_ok(sql, '42501', null, description)` |
| A failed `with check` (insert into another team) | raises `42501` | `throws_ok` |
| A `using` filter (update or delete someone else's row, read another team) | raises nothing; zero rows match | `is_empty($$... returning ...$$)` |

- **Never prove an allowed write with `lives_ok`.** It passes when the write matched zero rows. Use `results_eq` over a statement with `returning` and assert the returned value, as the file does for the allowed insert and delete.
- **Pair denials with intact checks** where it matters: after "Bob cannot delete Alice's task", Carol's and Alice's later reads still see consistent data, and the final assertion shows the owner can still act.
- Policies are **allow lists**; a good suite tests both what is allowed and what is not. Every table should have at least one allowed and one denied case per operation you offer.
- The `supabase test db` run targets the local database and does not need your keys or `.env`.

```mermaid
flowchart TD
  start["begin; plan(n)"] --> fix["Insert fixtures as the owner role"]
  fix --> anon["set local role anon: assert refusals"]
  anon --> auth["set local role authenticated + set claim sub"]
  auth --> asserts["Assert allowed and denied operations per user"]
  asserts --> done["finish(); rollback;"]
```

> **Why this, not that.**
> *pgTAP in the database vs client tests through the API.* pgTAP is fast, needs no keys or running API and tests the policy itself; client tests also cover PostgREST, grants as the API sees them and the Realtime path, but are slower and need users. Use pgTAP for policies and functions, and add a few end-to-end checks (like lesson 04's script) for the whole path.
> *Fixtures in the test vs the seed file.* Fixtures inside the transaction cannot leak into development data and make each file self-contained.
> *`supabase-test-helpers` extension vs plain `set local`.* The community helpers add `tests.create_supabase_user()` and `tests.authenticate_as()`; they are convenient, but plain `set local` shows exactly what happens and needs nothing installed.

**Common misconception:** "the policy works because my app works." Your app uses one user. A suite tries the other people, the visitor and the edge cases, which is where the bugs hide.

## Try it
Starter: `exercise/starter/supabase/tests/roster_test.sql` (copy it into `supabase/tests`). It contains fixtures, one finished assertion and three TODOs; `plan(4)` already counts all four.
1. **Guided.** Write the three missing assertions: anon cannot read `team_members` (`throws_ok`), an outsider sees nothing of another team's roster (`is_empty`), and a member can leave a team (`results_eq` over a `delete ... returning`). Run `npx supabase test db`; both files should pass.
2. **Change.** Break something on purpose: in a new migration drop the policy "Members read the roster" and run the suite. Which assertions fail, and what do they print? Restore the policy.
3. **Stretch (optional).** Add the suite to a pull request check. Write the steps of a CI job that starts the stack, resets it and runs the tests.

<details><summary>Solution</summary>

**File: `exercise/solution/supabase/tests/roster_test.sql`**
```sql
begin;
select plan(4);

-- Fixtures: two users in one team, one outsider with her own team.
insert into auth.users (id, email) values
  ('aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', 'alice@example.com'),
  ('bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb', 'bob@example.com'),
  ('cccccccc-cccc-cccc-cccc-cccccccccccc', 'carol@example.com');

insert into public.teams (id, name, created_by) values
  ('11111111-1111-1111-1111-111111111111', 'Rocket crew', 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa'),
  ('22222222-2222-2222-2222-222222222222', 'Garden club', 'cccccccc-cccc-cccc-cccc-cccccccccccc');

insert into public.team_members (team_id, user_id, role) values
  ('11111111-1111-1111-1111-111111111111', 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', 'owner'),
  ('11111111-1111-1111-1111-111111111111', 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb', 'member'),
  ('22222222-2222-2222-2222-222222222222', 'cccccccc-cccc-cccc-cccc-cccccccccccc', 'owner');

set local role anon;
select throws_ok(
  $$select * from public.team_members$$,
  '42501',
  null,
  'anon cannot read the roster'
);

set local role authenticated;
set local request.jwt.claim.sub = 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb';

select results_eq(
  $$select count(*)::int from public.team_members where team_id = '11111111-1111-1111-1111-111111111111'$$,
  array[2],
  'a member sees the whole roster of his team'
);

set local request.jwt.claim.sub = 'cccccccc-cccc-cccc-cccc-cccccccccccc';

select is_empty(
  $$select * from public.team_members where team_id = '11111111-1111-1111-1111-111111111111'$$,
  'an outsider sees nothing of another team roster'
);

set local request.jwt.claim.sub = 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb';

select results_eq(
  $$delete from public.team_members
    where user_id = 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb'
    returning user_id::text$$,
  array['bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb'],
  'a member can leave a team'
);

select * from finish();
rollback;
```
Rung 2: the roster assertions fail: the member's count is `0` instead of `2` (`results_eq` prints expected and got), and the "leave" assertion is unaffected because delete uses its own policy. Rung 3: a CI job checks out the code, installs Node, runs `npm ci`, `npx supabase start`, `npx supabase db reset` and `npx supabase test db`, and fails when any exits non-zero (the Supabase docs show a GitHub Actions workflow using `supabase/setup-cli`).

</details>

## Check yourself
1. Why must a test call `set local role authenticated`? <details><summary>Answer</summary>Without it the file runs as the owner role, which bypasses RLS, so nothing is proven.</details>
2. A user tries to update a row that a `using` clause hides. Which assertion fits? <details><summary>Answer</summary>`is_empty` over the update with `returning`, because Postgres raises nothing and zero rows match.</details>
3. Why not `lives_ok` for an allowed insert? <details><summary>Answer</summary>It passes even when no row was written; assert the `returning` value instead.</details>
4. What does `plan(14)` protect against? <details><summary>Answer</summary>A file that stops early or has a different number of assertions than intended.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| `Looks like you planned 14 tests but ran 13` (typical TAP text) | An assertion was removed or the file aborted | Fix the plan, or find the failing statement |
| `not ok 5 - ...` followed by `caught: no exception` (typical) | `throws_ok` expected an error but the statement succeeded: the policy is too open | Fix the policy, not the test |
| `permission denied for table ...` in a fixture insert | You ran fixtures after `set local role` | Insert fixtures before switching role |
| `duplicate key value violates unique constraint` in a fixture (typical message) | A fixture id clashes with a row in the database (for example from seed data) | Use new ids, or `db reset` before the run |
| Every test passes but a bug exists | The role was never switched, or `request.jwt.claim.sub` was never set | Check the first `set local` lines; also test the negative case |
| `supabase test db` cannot connect (typical message) | The stack is not running | `npx supabase start` |

## Best practice
Give every table you protect a pgTAP file that tests allow and deny for `anon` and `authenticated`, assert allowed writes with `returning`, and run the suite in CI on every pull request. Source: Supabase, "Testing Overview" https://supabase.com/docs/guides/local-development/testing/overview

## Going further
- Test Row Level Security policies with pgTAP: https://supabase.com/docs/guides/database/postgres/testing-row-level-security
- pgTAP documentation: https://pgtap.org
- Lesson 09 adds a guard test that fails when any public table lacks RLS.

## Summary
- You wrote a pgTAP file with fixtures, role switches and fourteen assertions.
- You matched each denial to the right assertion and avoided `lives_ok` for writes.
- You ran the suite with `supabase test db` and explained why it must switch roles.

## Next lesson
06. Auth deep dive: JWT claims and hooks: read a token, add your own claim with a custom access token hook, and use it in a policy safely.

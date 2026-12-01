---
track: supabase
level: 201
phase: 2
phase_name: rls-and-auth
lesson: 04
title: "RLS design patterns and performance"
time: 80 min
prerequisites: [supabase.201.1.03]
versions: { supabase_cli: "3.5.0", supabase_js: "2.120.0", node: ">=22", docker: "Docker Desktop or a Docker-compatible runtime" }
verified: not yet run
source: source/supabase/201-hero-to-super-hero/phase-2-rls-and-auth/04-rls-design-patterns-and-performance/
assets: []
---

# 04. RLS design patterns and performance

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
- Write RLS policies for the four common patterns: owner, team membership, role inside a team, and public read.
- Explain why membership checks go into `security definer` helper functions in a private schema.
- Apply the performance rules from the Supabase docs: `to <role>`, `(select auth.uid())`, indexes on policy columns, column-level grants.
- Read a query plan to see where a policy's filter runs.

## Recap
1. What is the difference between `using` and `with check`? <details><summary>Answer</summary>`using` selects the existing rows a user may see or change; `with check` tests the new row.</details>
2. Why did `create_team` need `security definer`? <details><summary>Answer</summary>Users have no insert grant on `teams`; the function runs as its owner and decides who may call it.</details>
3. What does `revoke execute ... from public` achieve? <details><summary>Answer</summary>It removes the default "everybody may call it" permission.</details>

## Why it matters
Think of an office building with badges. Some doors open for "the person who owns this desk" (owner), some for "anyone on the third-floor team" (membership), some only for "floor managers" (role), and the lobby opens for everyone (public). A building with one badge reader per door, each running a short rule, is safe and quick; a building where every door calls head office and waits is slow, and slow rules tempt people to switch them off. RLS policies run on **every** query on that table, so their shape decides both your security and your speed.

## What you will build
Migration 4: the grants, helper functions, indexes and policies that open `teams`, `team_members` and `tasks` to the right people. A script with three users proves who sees what, and a query plan shows where the policy runs.

## Before you start
- Time: about 80 minutes. Lessons 01 to 03 finished (migrations 1 to 3; the stack runs; `.env` has the publishable and secret keys).
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/supabase/201-hero-to-super-hero/phase-2-rls-and-auth/04-rls-design-patterns-and-performance/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- Unchanged: everything from lessons 01 to 03. Delete leftover exercise migrations (`...0090`, `...0091`) first.
- Recommended, not required: [Databases 201, roles, RLS, backup and pooling](../../../databases/201-hero-to-super-hero/phase-4-operations-and-security/11-roles-rls-backup-and-pooling.md) and [Databases 301, RLS in depth](../../../databases/301-super-hero-to-legendary/phase-3-security-and-multitenancy/06-row-level-security-in-depth.md).

## Steps

### Step 1. Create the migration
**Folder: `supabase-201`**
```powershell
npx supabase migration new rls_policies
```
Paste this into the new file. (The pack calls it `20260201000004_rls_policies.sql`.) It is long, so read the comments; the next section explains each part.

**File: `supabase/migrations/<timestamp>_rls_policies.sql`**
```sql
-- Lesson 04: open the tables with grants and policies. Helpers live in a schema the API does not expose.
create schema if not exists private;
grant usage on schema private to authenticated;

-- Is the caller a member of the team? It is security definer so it can read team_members
-- without triggering team_members' own policy again (which would loop).
create function private.is_team_member(target_team uuid)
returns boolean
language sql
stable
security definer
set search_path = ''
as $$
  select exists (
    select 1
    from public.team_members
    where team_id = target_team
      and user_id = (select auth.uid())
  );
$$;

-- Does the caller hold one of the given roles in the team?
create function private.has_team_role(target_team uuid, allowed_roles text[])
returns boolean
language sql
stable
security definer
set search_path = ''
as $$
  select exists (
    select 1
    from public.team_members
    where team_id = target_team
      and user_id = (select auth.uid())
      and role = any (allowed_roles)
  );
$$;

revoke execute on function private.is_team_member(uuid) from public, anon;
revoke execute on function private.has_team_role(uuid, text[]) from public, anon;
grant execute on function private.is_team_member(uuid) to authenticated;
grant execute on function private.has_team_role(uuid, text[]) to authenticated;

-- Grants: the operations the API may attempt. Policies then decide which rows.
grant select, delete on table public.teams to authenticated;
grant update (name) on table public.teams to authenticated;
grant select, insert, delete on table public.team_members to authenticated;
grant update (role) on table public.team_members to authenticated;
grant select, insert, delete on table public.tasks to authenticated;
grant update (title, status, assignee_id, priority) on table public.tasks to authenticated;

-- Indexes on the columns the policies filter by.
create index team_members_user_id_idx on public.team_members (user_id);
create index tasks_team_id_idx on public.tasks (team_id);

-- teams: members read; owners and admins rename; owners delete. Creation goes through create_team().
create policy "Members read their teams"
  on public.teams
  for select
  to authenticated
  using (private.is_team_member(id));

create policy "Owners and admins rename teams"
  on public.teams
  for update
  to authenticated
  using (private.has_team_role(id, array['owner', 'admin']))
  with check (private.has_team_role(id, array['owner', 'admin']));

create policy "Owners delete teams"
  on public.teams
  for delete
  to authenticated
  using (private.has_team_role(id, array['owner']));

-- team_members: members see the roster; owners and admins add people; owners change roles.
create policy "Members read the roster"
  on public.team_members
  for select
  to authenticated
  using (private.is_team_member(team_id));

create policy "Owners and admins add members"
  on public.team_members
  for insert
  to authenticated
  with check (
    private.has_team_role(team_id, array['owner', 'admin'])
    and role in ('admin', 'member')
  );

create policy "Owners change roles"
  on public.team_members
  for update
  to authenticated
  using (private.has_team_role(team_id, array['owner']))
  with check (private.has_team_role(team_id, array['owner']));

create policy "Admins remove members and members leave"
  on public.team_members
  for delete
  to authenticated
  using (
    private.has_team_role(team_id, array['owner', 'admin'])
    or user_id = (select auth.uid())
  );

-- tasks: members read, add and update; owners, admins and the creator delete.
create policy "Members read team tasks"
  on public.tasks
  for select
  to authenticated
  using (private.is_team_member(team_id));

create policy "Members add team tasks"
  on public.tasks
  for insert
  to authenticated
  with check (
    private.is_team_member(team_id)
    and created_by = (select auth.uid())
  );

create policy "Members update team tasks"
  on public.tasks
  for update
  to authenticated
  using (private.is_team_member(team_id))
  with check (private.is_team_member(team_id));

create policy "Admins and creators delete tasks"
  on public.tasks
  for delete
  to authenticated
  using (
    private.has_team_role(team_id, array['owner', 'admin'])
    or created_by = (select auth.uid())
  );
```
Apply it:
```powershell
npx supabase db reset
```
Expected result (typical): four migrations and the seed apply without errors.

### Step 2. Add the shared script helper
Scripts from now on create several users. They use the **secret key** to create users with the Auth admin API (this is a script on your machine, never a browser) and then sign in with the publishable key.

**File: `scripts/lib.mjs`**
```javascript
import { createClient } from '@supabase/supabase-js';

const options = { auth: { persistSession: false, autoRefreshToken: false } };

export function publicClient() {
  return createClient(process.env.SUPABASE_URL, process.env.SUPABASE_PUBLISHABLE_KEY, options);
}

// The secret key skips every policy. Use it only in scripts on your own machine, never in a browser.
export function adminClient() {
  return createClient(process.env.SUPABASE_URL, process.env.SUPABASE_SECRET_KEY, options);
}

export async function newUser(admin, name) {
  const email = `${name}-${Date.now()}@example.com`;
  const password = 'correct-horse-battery';
  const created = await admin.auth.admin.createUser({ email, password, email_confirm: true });
  if (created.error) {
    throw new Error(`Could not create ${name}: ${created.error.message}`);
  }
  const client = publicClient();
  const signedIn = await client.auth.signInWithPassword({ email, password });
  if (signedIn.error) {
    throw new Error(`Could not sign in ${name}: ${signedIn.error.message}`);
  }
  return { id: created.data.user.id, email, client, token: signedIn.data.session.access_token };
}

export function outcome(error) {
  return error ? `${error.code} ${error.message}` : 'ok';
}
```
Make sure `.env` contains `SUPABASE_SECRET_KEY` (lesson 01, Step 3).

### Step 3. Write the isolation script
**File: `scripts/04-isolation.mjs`**
```javascript
import { adminClient, newUser, outcome } from './lib.mjs';

const admin = adminClient();
const alice = await newUser(admin, 'alice');
const bob = await newUser(admin, 'bob');
const carol = await newUser(admin, 'carol');

const created = await alice.client.rpc('create_team', { team_name: 'Rocket crew' });
const teamId = created.data;
console.log('Alice created a team:', typeof teamId === 'string');

const invite = await alice.client.from('team_members').insert({ team_id: teamId, user_id: bob.id, role: 'member' });
console.log('Alice adds Bob as a member:', outcome(invite.error));

const bobTeams = await bob.client.from('teams').select('name');
console.log('Bob sees teams:', bobTeams.data.map((team) => team.name).join(', '));

const carolTeams = await carol.client.from('teams').select('name');
console.log('Carol sees teams:', carolTeams.data.length);

const bobTask = await bob.client.from('tasks').insert({ team_id: teamId, title: 'Paint the rocket' });
console.log('Bob adds a task:', outcome(bobTask.error));

const carolTask = await carol.client.from('tasks').insert({ team_id: teamId, title: 'Sneak in' });
console.log('Carol adds a task:', outcome(carolTask.error));

const carolReads = await carol.client.from('tasks').select('title');
console.log('Carol reads tasks:', carolReads.data.length);

const promote = await bob.client.from('team_members').update({ role: 'owner' }).eq('user_id', bob.id).select();
console.log('Bob promotes himself:', promote.data.length, 'row(s) changed');
```

## Run it
**Predict first:** Carol is not in the team. For each of her two actions (read tasks, add a task), will she get an error or an empty result? Why do the two differ?

```powershell
node --env-file=.env scripts/04-isolation.mjs
```
Expected output (the refusal text is the typical Postgres message):
```text
Alice created a team: true
Alice adds Bob as a member: ok
Bob sees teams: Rocket crew
Carol sees teams: 0
Bob adds a task: ok
Carol adds a task: 42501 new row violates row-level security policy for table "tasks"
Carol reads tasks: 0
Bob promotes himself: 0 row(s) changed
```
Reading is filtered (hidden rows are simply absent), writing is checked (a rejected new row is an error), and updating a row you cannot see changes nothing.

## How it works
**The four patterns, with the lines that implement them**

| Pattern | Policy idea | Where in the migration |
|---|---|---|
| Owner | "the row's own user": `created_by = (select auth.uid())` | Delete and insert on `tasks`; leaving a team on `team_members` |
| Membership | "I am in this team": `private.is_team_member(team_id)` | Read teams, roster and tasks; add and update tasks |
| Role in a team | "I am owner or admin of this team": `private.has_team_role(team_id, array[...])` | Rename and delete teams; add members; delete any task |
| Public read | `to anon, authenticated using (true)` | The recipes of Supabase 101 lesson 02 (none in the task board on purpose) |

A fifth pattern, **a role claim in the JWT**, comes in lesson 06.

**Why helper functions in a private schema.** A policy on `team_members` that says "you may see a row if you are a member of its team" has to read `team_members`, which triggers the same policy: an endless loop. The helper is `security definer` and its owner (`postgres`) bypasses RLS on that read, so the loop never starts. The helper lives in schema `private` because Supabase exposes only the schemas in `[api] schemas` as REST and RPC endpoints (`public` and `storage` here): a helper in `public` would be callable by anyone with `execute`, a helper in `private` is not reachable through the API at all. `authenticated` still needs `usage` on the schema and `execute` on the function, because policies run with the caller's privileges; both are granted above and `anon` gets neither. `stable` tells Postgres the function gives the same answer within a statement, which lets it cache the result.

**The performance rules (all from the Supabase RLS docs)**
1. **Name the role.** `to authenticated` stops evaluation for `anon` immediately. A policy without `to` applies to `public`, every role.
2. **Wrap functions in `select`.** `(select auth.uid())` makes Postgres compute the value once per statement (an *initPlan*) instead of once per row. Only do this when the function does not depend on the row. The helper functions take the row's `team_id`, so they run per distinct input; keeping them `stable`, small and index-backed is what matters.
3. **Index the filter columns.** Policies add a condition to every query. `team_members` is looked up by `user_id` in the helpers, and its primary key `(team_id, user_id)` only indexes `team_id` as the leading column, so we add `team_members_user_id_idx`. `tasks_team_id_idx` serves "tasks of a team".
4. **Keep policies small.** One membership lookup is cheap. Joins across several tables inside a policy, or subqueries that scan, multiply with every row. Move such logic into a helper, or denormalise a `team_id` column (the exercise does it for comments).
5. **Grant only what is used.** `grant update (name) on public.teams` lets the API change one column, so even a policy mistake cannot let a client rewrite `created_by`.
6. **Write one policy per operation** (select, insert, update, delete) so each rule has one reason.

**Reading a plan.** Run the plan query as a member (the user id is made up, only the plan shape matters; the seed table is empty):

**File: `sql/04-explain-policy.sql`**
```sql
-- Look at the plan Postgres chooses when a member reads tasks. The user id is made up: only the plan shape matters.
set role authenticated;
set request.jwt.claim.sub = '11111111-1111-1111-1111-111111111111';
explain (costs off)
select * from public.tasks where team_id = '00000000-0000-0000-0000-0000000000a1';
```
```powershell
npx supabase db query -f sql/04-explain-policy.sql
```
Expected result (typical shape, not exact text): a scan of `tasks` with a condition on `team_id`, and a `Filter` line that mentions `private.is_team_member(team_id)`. That filter is your policy, added to the query by Postgres. On a tiny table the planner prefers a sequential scan; on a big table the `tasks_team_id_idx` index scan should appear. To see real timings, use `explain (analyze, buffers)` on your own data, and measure before you change anything.

> **Why this, not that.**
> *Helper function vs inline subquery in the policy.* An inline `exists (select 1 from team_members ...)` policy on `tasks` works, but on `team_members` itself it recurses, and copies of it drift apart. One helper means one definition to review and test.
> *Membership table vs `team_id` in the JWT.* A claim is fast (no lookup) but stale until the token refreshes and grows with the number of teams. Use claims for stable, global facts (lesson 06), tables for membership that changes.
> *Policies vs RPC-only writes.* RPC-only (no table grants, every write through a function) gives you full control but loses the free REST CRUD and Realtime filtering. Policies keep both; use RPC for multi-step operations such as `create_team`.
> *`for all` policy vs one per operation.* One `for all` policy is short but hides which operation a rule was meant for; Postgres evaluates it for every command.

**Common misconception:** "security definer helpers make my data readable by everyone." The helper returns only a boolean about the **caller's own** membership (`auth.uid()` is read from the request), and it is not callable by `anon` or through the API.

## Try it
Starter: `exercise/starter/supabase/migrations/20260201000092_comments.sql` (copy it into your migrations folder). It creates a `comments` table with RLS on and grants; the policies are missing.
1. **Guided.** Write the three TODO policies, then `npx supabase db reset`. Why does the table carry its own `team_id` although the task already has one?
2. **Change.** Change "Authors delete their own comments" so that owners and admins of the team can delete any comment too. Which helper do you reuse?
3. **Stretch (optional).** Today an owner can demote themselves and leave a team without an owner. Describe two ways to prevent it (a policy, a trigger or a function) and what each costs.
Delete the exercise migration when you finish and run `npx supabase db reset`.

<details><summary>Solution</summary>

**File: `exercise/solution/supabase/migrations/20260201000092_comments.sql`**
```sql
-- Exercise solution: comments on tasks, protected by team membership.
create table public.comments (
  id bigint generated always as identity primary key,
  team_id uuid not null references public.teams (id) on delete cascade,
  task_id bigint not null references public.tasks (id) on delete cascade,
  author_id uuid not null default auth.uid() references auth.users (id) on delete cascade,
  body text not null check (char_length(body) between 1 and 1000),
  created_at timestamptz not null default now()
);

alter table public.comments enable row level security;

revoke all on table public.comments from anon, authenticated;
grant select, insert, delete on table public.comments to authenticated;

create index comments_team_id_idx on public.comments (team_id);
create index comments_task_id_idx on public.comments (task_id);

create policy "Members read team comments"
  on public.comments
  for select
  to authenticated
  using (private.is_team_member(team_id));

create policy "Members add their own comments"
  on public.comments
  for insert
  to authenticated
  with check (
    private.is_team_member(team_id)
    and author_id = (select auth.uid())
  );

create policy "Authors delete their own comments"
  on public.comments
  for delete
  to authenticated
  using (author_id = (select auth.uid()));
```
The comment carries its own `team_id` so the policy needs one indexed column on the same row, not a join through `tasks`. (A trigger or a composite foreign key should make sure `team_id` matches the task's team; a real design needs that.) Rung 2: `using (author_id = (select auth.uid()) or private.has_team_role(team_id, array['owner', 'admin']))`. Rung 3: a policy `with check` on the role update that refuses changing the last owner needs a subquery counting owners; a trigger on `team_members` that raises when the last owner row is deleted or demoted is simpler to reason about but is another thing to test.

</details>

## Check yourself
1. Why is the membership helper `security definer`? <details><summary>Answer</summary>So its read of `team_members` bypasses RLS and cannot loop into the policy that calls it.</details>
2. Why is `private` not reachable from the API? <details><summary>Answer</summary>It is not listed in `[api] schemas`, so PostgREST does not expose it.</details>
3. Carol reads tasks and gets zero rows, but her insert errors. Why? <details><summary>Answer</summary>Read policies filter rows silently; a failed `with check` on a new row raises an error.</details>
4. Which index would you add for a policy `using (owner_id = (select auth.uid()))`? <details><summary>Answer</summary>A btree index on `owner_id`.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| `infinite recursion detected in policy for relation "team_members"` (typical message) | A policy on `team_members` reads `team_members` directly | Use the `security definer` helper in a private schema |
| `permission denied for schema private` (typical message) | `authenticated` lacks `usage` on the helper's schema | `grant usage on schema private to authenticated;` |
| `permission denied for function is_team_member` (typical message) | `execute` was revoked from `public` and not granted back | Grant it to `authenticated` |
| `permission denied for table tasks` | The role has no grant for that operation or column | Check the `grant` lines; an `update (...)` grant lists columns |
| Reads return nothing for a real member | Missing `team_members` row, or the policy is `to anon` | Query `team_members` as `postgres` and check `pg_policies` |
| Queries slow down as data grows | A policy column has no index | Index it; compare plans with `explain` |
| `new row violates row-level security policy for table "tasks"` | Not a member, or `created_by` does not match the caller | Join the team; do not send `created_by` |

## Best practice
Write one policy per operation, name the role, wrap `auth.uid()` as `(select auth.uid())`, index every column a policy filters by, and keep membership checks in small `security definer` helpers outside exposed schemas. Source: Supabase, "Row Level Security" https://supabase.com/docs/guides/database/postgres/row-level-security

## Going further
- RLS performance and best practices: https://supabase.com/docs/guides/database/postgres/row-level-security-performance
- The platform capstone shows the same membership model: [capstones/platform](../../../../capstones/platform/README.md). A Supabase-backed capstone is planned at [capstones/backend-supabase](../../../../capstones/backend-supabase/README.md).

## Summary
- You opened three tables with grants, helper functions, indexes and policies.
- You explained why membership checks use definer helpers in an unexposed schema.
- You applied the documented performance rules and read a plan.
- You proved with three users who sees and changes what.

## Next lesson
05. Testing RLS with pgTAP: write database tests for these policies and run them with `supabase test db`.

---
track: supabase
level: 101
phase: 2
phase_name: auth-and-security
lesson: 05
title: "Row Level Security basics"
time: 50 min
prerequisites: [supabase.101.2.04]
versions: { supabase_cli: "3.5.0", supabase_js: "2.120.0", node: ">=22" }
verified: not yet run
source: source/supabase/101-zero-to-hero/phase-2-auth-and-security/05-row-level-security-basics/
assets: []
---

# 05. Row Level Security basics

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
- Write the four policies (select, insert, update, delete) that make a table private to its owner.
- Explain the difference between `using` and `with check`.
- Predict what a second user, and a visitor, get when they ask for someone else's rows.
- Explain why an unlocked table in an exposed schema is a data leak.

## Recap
1. What does `auth.uid()` return, and where does it get the value? <details><summary>Answer</summary>The id of the signed-in user, read from the JWT's `sub` claim. (Lesson 04 showed `sub` in the token.)</details>
2. Which two checks must pass before `anon` can read a row? <details><summary>Answer</summary>A grant on the table, and a policy that allows the row.</details>
3. Are users stored in a table you may edit? <details><summary>Answer</summary>They are in `auth.users`; you never edit it directly.</details>

## Why it matters
An apartment block has one building door and many flats. The building door (the API key) lets people into the lobby; it does not open every flat. **Row Level Security (RLS)** is the lock on each flat: a person gets in only if the flat's lock recognises them. Because Supabase's API lets browsers talk to your database directly, these locks are not optional extras. They *are* your server-side access control. A table without RLS in the `public` schema is a flat with no door.

## What you will build
A `notes` table where each signed-in user sees and changes only their own notes. A script with two users, Ada and Ben, and one visitor will try to read, change and forge each other's data.

## Before you start
- Time: about 50 minutes. Lessons 01 to 04 finished; the stack runs.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/supabase/101-zero-to-hero/phase-2-auth-and-security/05-row-level-security-basics/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- Unchanged: `package.json`, `.gitignore`, `.env.example`, `.env`.

## Steps

### Step 1. Write the table, the grants and the four policies
Create `sql/05-notes.sql` (same `sql` folder as before).

**File: `sql/05-notes.sql`**
```sql
-- Lesson 05: private notes. Safe to run again.
drop table if exists public.notes cascade;

create table public.notes (
  id bigint generated always as identity primary key,
  user_id uuid not null default auth.uid() references auth.users (id) on delete cascade,
  body text not null check (char_length(body) between 1 and 500),
  created_at timestamptz not null default now()
);

alter table public.notes enable row level security;

-- Grants: only signed-in users may touch notes. Visitors (anon) get nothing.
revoke all on table public.notes from anon, authenticated;
grant select, insert, update, delete on table public.notes to authenticated;

-- Policies: a signed-in user sees and changes only the rows where user_id is their own id.
create policy "Users read their own notes"
  on public.notes
  for select
  to authenticated
  using ((select auth.uid()) = user_id);

create policy "Users add their own notes"
  on public.notes
  for insert
  to authenticated
  with check ((select auth.uid()) = user_id);

create policy "Users change their own notes"
  on public.notes
  for update
  to authenticated
  using ((select auth.uid()) = user_id)
  with check ((select auth.uid()) = user_id);

create policy "Users delete their own notes"
  on public.notes
  for delete
  to authenticated
  using ((select auth.uid()) = user_id);

-- An index on the column the policies compare keeps lookups fast as the table grows.
create index notes_user_id_idx on public.notes (user_id);
```
Run it in the Studio **SQL Editor** (lesson 02, Step 3) or with `npx supabase db query -f sql/05-notes.sql` in `supabase-101`. Expected result: it finishes without an error (it returns no rows).

### Step 2. Write the script
**File: `scripts/05-notes.mjs`**
```javascript
import { createClient } from '@supabase/supabase-js';

const options = { auth: { persistSession: false, autoRefreshToken: false } };
const makeClient = () => createClient(process.env.SUPABASE_URL, process.env.SUPABASE_PUBLISHABLE_KEY, options);

async function newUser(name) {
  const client = makeClient();
  const email = `${name}-${Date.now()}@example.com`;
  const { data, error } = await client.auth.signUp({ email, password: 'correct-horse-battery' });
  if (error) {
    throw new Error(`Sign up failed for ${name}: ${error.message}`);
  }
  return { client, id: data.user.id };
}

const ada = await newUser('ada');
const ben = await newUser('ben');
const visitor = makeClient();

const added = await ada.client.from('notes').insert({ body: 'Ada private note' }).select('id, body').single();
console.log('Ada added a note:', added.data.body);

const adaReads = await ada.client.from('notes').select('body');
console.log('Ada sees:', adaReads.data.length, 'note(s)');

const benReads = await ben.client.from('notes').select('body');
console.log('Ben sees:', benReads.data.length, 'note(s)');

const benChange = await ben.client.from('notes').update({ body: 'Ben was here' }).eq('id', added.data.id).select();
console.log("Ben changed Ada's note:", benChange.data.length, 'row(s) changed');

const forged = await ben.client.from('notes').insert({ body: 'Forged', user_id: ada.id });
console.log('Ben forged a note for Ada:', forged.error ? `${forged.error.code} ${forged.error.message}` : 'worked');

const visitorReads = await visitor.from('notes').select('body');
console.log('A visitor reads notes:', visitorReads.error ? `${visitorReads.error.code} ${visitorReads.error.message}` : 'worked');

const removed = await ada.client.from('notes').delete().eq('id', added.data.id).select();
console.log('Ada deleted her note:', removed.data.length === 1);
```

## Run it
**Predict first:** how many notes does Ben see? When Ben tries to change Ada's note, will he get an error, or quietly change nothing? Which of the two failures is a *grant* problem and which is a *policy* problem?

**Folder: `supabase-101`**
```powershell
node --env-file=.env scripts/05-notes.mjs
```
Expected output:
```text
Ada added a note: Ada private note
Ada sees: 1 note(s)
Ben sees: 0 note(s)
Ben changed Ada's note: 0 row(s) changed
Ben forged a note for Ada: 42501 new row violates row-level security policy for table "notes"
A visitor reads notes: 42501 permission denied for table notes
Ada deleted her note: true
```

## How it works
- A **policy** is a rule attached to a table. For `select`, `update` and `delete` it uses a `using (...)` test that picks which *existing* rows the user may see or touch. Think of it as a hidden `where` clause added to every query. For `insert` and `update` it also uses `with check (...)`, which tests the *new* version of the row, so nobody can write a row they would not be allowed to own.
- `(select auth.uid()) = user_id` compares the asking user's id with the owner column. Writing `(select auth.uid())` instead of `auth.uid()` is a performance habit: Postgres runs the function once per query instead of once per row (lesson 201.04 explains why).
- `user_id uuid not null default auth.uid()`: when the app does not say who owns the note, the database fills in the signed-in user. The app cannot forget it, and cannot pretend to be somebody else: the `with check` rejects a forged `user_id`.
- Ben sees `0` notes: the select policy hides Ada's row from him, so his update finds nothing to change. No error appears, because to Ben that row does not exist. That is a **policy** at work.
- Ben's forged insert is refused with `new row violates row-level security policy`: the `with check` failed.
- The visitor's read fails with `permission denied for table notes`: `anon` has **no grant at all**, so Postgres stops before looking at policies.
- With RLS on and **no policy** for a role, the role sees nothing and can change nothing (**deny by default**). Policies only ever *add* permissions.
- The index on `user_id` is for speed: policies add a filter on `user_id` to every query.
- Updating a row also needs a select policy for that row, because Postgres must first find it.

**Common misconception:** "I hide other users' rows in my app code, so I do not need policies." The browser calls the database API directly. Anybody can open the developer tools, copy your key and URL, and ask for any row. Only rules inside the database stop them.

## Try it
Starter: `exercise/starter/sql/exercise.sql`. Run it in the SQL Editor after you finish the TODOs.
1. **Guided.** Create private `bookmarks`: write the three policies named in the TODOs. Expected result of the final query: three rows, `Users add their own bookmarks | INSERT`, `Users delete their own bookmarks | DELETE`, `Users read their own bookmarks | SELECT`.
2. **Change.** Change the select policy of `bookmarks` so that *every signed-in user* can read all bookmarks, while inserting and deleting stay owner-only. Which words in the policy change? Predict what a visitor would still see.
3. **Stretch (optional).** Design (do not build) "friends may read my notes": which new table would you add, and what would the select policy have to look at? Write a sketch in plain words.

<details><summary>Solution</summary>

**File: `exercise/solution/sql/exercise.sql`**
```sql
-- Exercise solution: private bookmarks.
drop table if exists public.bookmarks cascade;

create table public.bookmarks (
  id bigint generated always as identity primary key,
  user_id uuid not null default auth.uid() references auth.users (id) on delete cascade,
  url text not null,
  created_at timestamptz not null default now()
);

alter table public.bookmarks enable row level security;

revoke all on table public.bookmarks from anon, authenticated;
grant select, insert, delete on table public.bookmarks to authenticated;

create policy "Users read their own bookmarks"
  on public.bookmarks
  for select
  to authenticated
  using ((select auth.uid()) = user_id);

create policy "Users add their own bookmarks"
  on public.bookmarks
  for insert
  to authenticated
  with check ((select auth.uid()) = user_id);

create policy "Users delete their own bookmarks"
  on public.bookmarks
  for delete
  to authenticated
  using ((select auth.uid()) = user_id);

create index bookmarks_user_id_idx on public.bookmarks (user_id);

select policyname, cmd
from pg_policies
where schemaname = 'public' and tablename = 'bookmarks'
order by policyname;
```
Expected result:

| policyname | cmd |
|---|---|
| Users add their own bookmarks | INSERT |
| Users delete their own bookmarks | DELETE |
| Users read their own bookmarks | SELECT |

Rung 2: replace `using ((select auth.uid()) = user_id)` in the select policy with `using (true)`; the policy stays `to authenticated`, so a visitor still has no grant and no policy and sees nothing. Rung 3: a `friendships (user_id, friend_id)` table, and a select policy that allows a row when `user_id = auth.uid()` or when a friendship row exists for `(note owner, auth.uid())`. That needs a helper function; lesson 201.04 shows the pattern.

</details>

## Check yourself
1. What is the difference between `using` and `with check`? <details><summary>Answer</summary>`using` filters existing rows the user may see or change; `with check` tests the new row being written.</details>
2. Ben updates Ada's note and gets `0 row(s) changed`, not an error. Why? <details><summary>Answer</summary>The select policy hides the row from him, so the update finds no row to change.</details>
3. A table has RLS on and no policies. What can a signed-in user do? <details><summary>Answer</summary>Nothing: deny by default.</details>
4. Why is "I filter in my app code" not enough? <details><summary>Answer</summary>Anyone can call the database API directly with the public key; only database rules stop them.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| `new row violates row-level security policy for table "notes"` | The row you insert breaks the `with check` (for example a different `user_id`), or you are not signed in | Let the default fill `user_id`, or send your own id; sign in first |
| `permission denied for table notes` | The role has no grant (for example a visitor) | Grant only what the role really needs, or sign in |
| A signed-in user sees an empty list although rows exist | RLS is on and no select policy matches, or the policy is `to anon` | Check `select policyname, roles, cmd from pg_policies where tablename = 'notes';` |
| `ERROR: relation "notes" already exists` (typical message) | The `drop table if exists` line was removed | Put it back |
| An update changes nothing and reports no error | The row is hidden by the select policy, or the `.eq(...)` filter matched nothing | Check the owner and the filter |
| `Sign up failed for ada: ...` (our own message with Auth's text) | Auth refused the user (rate limit or rules) | Read the text after the colon; wait a minute if you ran the script very often |

## Best practice
Enable RLS on every table in an exposed schema, name the role in `to ...`, wrap `auth.uid()` as `(select auth.uid())`, and index the columns your policies compare. Source: Supabase, "Row Level Security" https://supabase.com/docs/guides/database/postgres/row-level-security

## Going further
- The Postgres manual on policies: https://www.postgresql.org/docs/current/ddl-rowsecurity.html
- Tasks and Teams uses the same idea in a real app: [capstones/platform](../../../../capstones/platform/README.md) (a Supabase-backed version is planned at [capstones/backend-supabase](../../../../capstones/backend-supabase/README.md)).
- Lesson 201.05 tests policies automatically with pgTAP.

## Summary
- You wrote select, insert, update and delete policies that keep notes private.
- You explained `using` versus `with check` and "deny by default".
- You saw a second user, a forged insert and a visitor all refused for different reasons.

## Next lesson
06. Storage buckets and policies: let each user upload a file into a private folder.

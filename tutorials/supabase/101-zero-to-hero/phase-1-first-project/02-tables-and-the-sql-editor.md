---
track: supabase
level: 101
phase: 1
phase_name: first-project
lesson: 02
title: "Tables and the SQL editor"
time: 40 min
prerequisites: [supabase.101.1.01]
versions: { supabase_cli: "3.5.0", postgres: "the version of your local stack" }
verified: not yet run
source: source/supabase/101-zero-to-hero/phase-1-first-project/02-tables-and-the-sql-editor/
assets: []
---

# 02. Tables and the SQL editor

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
- Create a table with typed columns and rules (`not null`, `check`, defaults) in the Studio SQL Editor.
- Explain in one sentence what Row Level Security, a grant and a policy each do.
- Add rows with `insert` and read them back with `select`.
- Run the same SQL file from the command line.

## Recap
1. Which key may be used in a browser, and why is that safe? <details><summary>Answer</summary>The publishable key. What a visitor can do with it is limited by the database rules, not by hiding the key.</details>
2. What does `npx supabase stop --no-backup` do? <details><summary>Answer</summary>It stops the stack and deletes the data volumes.</details>

## Why it matters
A table is a page in a ledger: fixed columns across the top, one row per entry. In a paper ledger the clerk can refuse a bad entry ("minutes must be above zero"). In a database the **column rules** do the same, always, for every program that writes to it. Because Supabase publishes your tables as a web API (lesson 03), you also need a bouncer at the door of every table. That bouncer is **Row Level Security**, and you meet it in this lesson on the first table so that you never build an unlocked one.

## What you will build
A `recipes` table with four rows, protected so that anybody may read recipes but nobody can change them through the API.

## Before you start
- Time: about 40 minutes. Lesson 01 finished: folder `supabase-101` with the CLI installed and the stack started (`npx supabase start`; check with `npx supabase status`).
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/supabase/101-zero-to-hero/phase-1-first-project/02-tables-and-the-sql-editor/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- Helpful: [Databases 101, tables and data types](../../../databases/101-zero-to-hero/phase-1-first-queries/03-tables-and-data-types.md). This lesson repeats what it needs.

## Steps

### Step 1. Make sure the stack runs
**Folder: `supabase-101`**
```powershell
npx supabase status
```
Expected result: a list that contains the Studio and Project URL addresses. If it says the stack is not running, start it with `npx supabase start` (a minute or two).

### Step 2. Write the SQL in a file
**SQL** (Structured Query Language) is the language you use to talk to a database. Keeping SQL in a file means you can run it again. Make a folder `sql` in `supabase-101` and create this file.

**File: `sql/02-create-recipes.sql`**
```sql
-- Lesson 02: a small public table. Safe to run again: it starts by dropping the old copy.
drop table if exists public.recipes cascade;

create table public.recipes (
  id bigint generated always as identity primary key,
  title text not null,
  minutes integer not null check (minutes > 0),
  vegetarian boolean not null default false,
  created_at timestamptz not null default now()
);

-- Row Level Security: switched on from the first minute (explained in lesson 05).
alter table public.recipes enable row level security;

-- Grants: which database roles may even try. Visitors (anon) and signed-in users may only read.
revoke all on table public.recipes from anon, authenticated;
grant select on table public.recipes to anon, authenticated;

-- Policy: which rows those roles may read. These recipes are public.
create policy "Recipes are public to read"
  on public.recipes
  for select
  to anon, authenticated
  using (true);

insert into public.recipes (title, minutes, vegetarian) values
  ('Lentil soup', 40, true),
  ('Cheese omelette', 10, true),
  ('Chicken curry', 55, false),
  ('Tomato pasta', 20, true);

select id, title, minutes, vegetarian from public.recipes order by id;
```

### Step 3. Run it in the SQL Editor
1. Open Studio at `http://127.0.0.1:54323`.
2. In the left sidebar choose **SQL Editor** (the label may differ slightly). Open a new, empty query.
3. Copy the whole file, paste it into the editor, and press **Run** (or Ctrl+Enter, Cmd+Enter on macOS). Do not select only a part of the text: the editor runs the selected text only.

**Predict first:** the last statement is a `select`. How many rows do you expect, and which `id` does *Cheese omelette* get?

Expected result: the results grid shows the last statement:

| id | title | minutes | vegetarian |
|---|---|---|---|
| 1 | Lentil soup | 40 | true |
| 2 | Cheese omelette | 10 | true |
| 3 | Chicken curry | 55 | false |
| 4 | Tomato pasta | 20 | true |

Four rows, and *Cheese omelette* has id `2`: the database counted for you.

### Step 4. See the table in the Table Editor
Open **Table Editor** in the sidebar and choose the `recipes` table (schema `public`). You see the four rows as a spreadsheet and an indicator that Row Level Security is on (wording varies by version). Studio can also add rows by hand; SQL is repeatable, so we use files.

### Step 5. Run the same file from the command line (alternative)
Instead of pasting, the CLI can run a file against your local database:

**Folder: `supabase-101`**
```powershell
npx supabase db query -f sql/02-create-recipes.sql
```
Expected result (typical): the last statement's rows, printed as JSON by default, with the same four recipes.

## Run it
You just did. Re-run Step 3 once more: because the file begins with `drop table if exists`, it works a second time and you get exactly the same four rows with the same ids.

## How it works
- `create table public.recipes (...)`: **public** is the **schema**, a folder that groups tables. Tables in `public` are the ones Supabase publishes through its API.
- `id bigint generated always as identity primary key`: a whole number the database fills in (1, 2, 3, ...). **Primary key** means "this value identifies one row, and it is unique".
- `title text not null`: text that must be present. `not null` rejects an empty entry.
- `minutes integer not null check (minutes > 0)`: a whole number, and a **check** rule: the database refuses zero or negative values.
- `vegetarian boolean not null default false`: true or false; when you do not say, it is false.
- `created_at timestamptz not null default now()`: a point in time with time zone, filled in automatically.
- `alter table ... enable row level security`: **Row Level Security (RLS)** turns the table from "open" into "closed until a policy says otherwise". Without it, anybody with a grant sees every row.
- `revoke ... / grant select ...`: a **grant** decides which database **roles** may touch the table at all. The two roles of the API are `anon` (a visitor who is not signed in) and `authenticated` (a signed-in user). We take everything away first, then give back only `select`.
- `create policy ... using (true)`: a **policy** is a rule that picks the rows a role may use. `using (true)` means "all rows", fine for public recipes. You will write stricter policies in lesson 05.
- The grants and the policy are two locks on the same door: a role needs both to read a row. Writing needs a grant and a policy too, so nobody can change recipes through the API: there is no insert, update or delete grant at all.
- The `insert` and `select` run in the SQL Editor as the powerful `postgres` role, which is why they work even though `anon` could not insert.

**Common misconception:** "RLS is something I add later when the app is finished." Tables created in SQL are open to the API roles by default on many projects. Switch RLS on in the same file that creates the table, every time.

## Try it
Starter: `exercise/starter/sql/exercise.sql`. Fill in the TODOs and run it in the SQL Editor (it needs the `recipes` table from this lesson).
1. **Guided.** Create an `ingredients` table as safe as `recipes`: the three TODOs (columns, RLS, grants and policy). Expected result: three rows, *Lentil soup / Red lentils / 200*, *Lentil soup / Onion / 150*, *Cheese omelette / Egg / 120*.
2. **Change.** Try to insert a recipe with `minutes` set to `0`. Predict the error before you run it.
3. **Stretch (optional).** Where would you store the cooking steps: a text column on `recipes` or a `steps` table? Write down one advantage of each. There is no single answer.

<details><summary>Solution</summary>

**File: `exercise/solution/sql/exercise.sql`**
```sql
-- Exercise solution: an ingredients table that is as safe as recipes.
drop table if exists public.ingredients;

create table public.ingredients (
  id bigint generated always as identity primary key,
  recipe_id bigint not null references public.recipes (id) on delete cascade,
  name text not null,
  grams integer not null check (grams > 0)
);

alter table public.ingredients enable row level security;

revoke all on table public.ingredients from anon, authenticated;
grant select on table public.ingredients to anon, authenticated;

create policy "Ingredients are public to read"
  on public.ingredients
  for select
  to anon, authenticated
  using (true);

insert into public.ingredients (recipe_id, name, grams) values
  (1, 'Red lentils', 200),
  (1, 'Onion', 150),
  (2, 'Egg', 120);

select r.title, i.name, i.grams
from public.ingredients i
join public.recipes r on r.id = i.recipe_id
order by i.id;
```
`references public.recipes (id)` is a **foreign key**: every ingredient must point to an existing recipe, and `on delete cascade` removes the ingredients when their recipe is deleted. Rung 2: inserting `minutes = 0` fails with `new row for relation "recipes" violates check constraint "recipes_minutes_check"`: Postgres names the check `<table>_<column>_check` when you do not name it.

</details>

## Check yourself
1. What does `not null` do? <details><summary>Answer</summary>The database rejects a row where that column is empty.</details>
2. Which two things must be true before `anon` can read a row of `recipes`? <details><summary>Answer</summary>`anon` has the `select` grant on the table, and a policy allows that row for `anon`.</details>
3. You run the file a second time and there is no error. Which line makes that possible? <details><summary>Answer</summary>`drop table if exists public.recipes cascade;` at the top.</details>
4. What happens if you leave out `enable row level security` but keep the grant? <details><summary>Answer</summary>Every row is readable by every role that has the grant, whatever the policies say; the policy has no effect until RLS is on.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| Only some of the SQL ran, or the grid shows an old result | Part of the text was selected, and the editor runs only the selection | Click once in the editor so nothing is selected, then Run |
| `relation "recipes" already exists` | You removed the `drop table` line and ran the file again | Put the `drop table if exists ...` line back |
| `new row for relation "recipes" violates check constraint "recipes_minutes_check"` | A row had `minutes` zero or less | Use a positive number |
| `null value in column "title" of relation "recipes" violates not-null constraint` | An insert left `title` out | Give every `not null` column without a default a value |
| `syntax error at or near ...` (typical message) | A missing comma, quote or semicolon | Compare your text with the file, line by line |
| `db query` prints a connection error (typical message) | The stack is not running or you are in the wrong folder | Run `npx supabase status` in `supabase-101`; start the stack if needed |

## Best practice
Turn on Row Level Security in the same SQL that creates every table in `public`, and grant each role only the operations it needs. Source: Supabase, "Row Level Security" https://supabase.com/docs/guides/database/postgres/row-level-security

## Going further
- Postgres data types: https://www.postgresql.org/docs/current/datatype.html
- In [201.02](../../201-hero-to-super-hero/phase-1-local-development-and-migrations/02-migrations-and-environments.md) SQL files like this become versioned migrations.

## Summary
- You created a typed table with column rules in the SQL Editor.
- You explained RLS, grants and policies as locks on the same door.
- You inserted and read rows, and ran the same file from the command line.

## Next lesson
03. Querying with the Data API: read the table from a script without writing SQL, and see what a visitor cannot do.

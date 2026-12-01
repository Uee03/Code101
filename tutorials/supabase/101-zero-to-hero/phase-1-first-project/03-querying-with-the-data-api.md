---
track: supabase
level: 101
phase: 1
phase_name: first-project
lesson: 03
title: "Querying with the Data API"
time: 45 min
prerequisites: [supabase.101.1.02]
versions: { supabase_cli: "3.5.0", supabase_js: "2.120.0", node: ">=22" }
verified: not yet run
source: source/supabase/101-zero-to-hero/phase-1-first-project/03-querying-with-the-data-api/
assets: []
---

# 03. Querying with the Data API

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
- Explain what the Data API is and how one request becomes one SQL query.
- Read rows with `supabase-js`: choose columns, filter, sort and limit.
- Read the `{ data, error }` result of every call.
- Predict why a write by a visitor is refused.

## Recap
1. Which two database roles does the API use for visitors and for signed-in users? <details><summary>Answer</summary>`anon` and `authenticated`.</details>
2. Why did we write `enable row level security` in the same file as `create table`? <details><summary>Answer</summary>So the table is never open to the API even for a moment.</details>
3. What does a `check (minutes > 0)` rule do? <details><summary>Answer</summary>The database refuses rows that break the rule.</details>

## Why it matters
Imagine a restaurant with a ticket window. You do not walk into the kitchen; you hand over an order slip ("one vegetarian dish under 30 minutes, cheapest first") and a dish comes back. The **Data API** is that window: every table in the `public` schema becomes web addresses you can ask questions of. You describe *what* you want; the database does the work. Supabase's API layer (**PostgREST**) turns your slip into one SQL query. **supabase-js** writes the slip for you.

## What you will build
A script that asks four questions of the `recipes` table (all, quick vegetarian ones, first two by title, the same question as a plain web address) and then tries something a visitor must not be able to do: insert a recipe.

## Before you start
- Time: about 45 minutes. Lesson 02 finished: the `recipes` table exists and the stack runs. `.env` from lesson 01 is in `supabase-101`.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/supabase/101-zero-to-hero/phase-1-first-project/03-querying-with-the-data-api/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- Unchanged from earlier lessons: `package.json`, `.gitignore`, `.env.example`, `.env`, `sql/02-create-recipes.sql` (the pack repeats `package.json` and the SQL file so the folder runs alone).

## Steps

### Step 1. Check that the table is there
Open the **Table Editor** in Studio (`http://127.0.0.1:54323`) and look for `recipes` with four rows. If it is missing, run `sql/02-create-recipes.sql` again (lesson 02, Step 3).

### Step 2. Write the script
Create `scripts/03-recipes.mjs` in `supabase-101`.

**File: `scripts/03-recipes.mjs`**
```javascript
import { createClient } from '@supabase/supabase-js';

const supabase = createClient(process.env.SUPABASE_URL, process.env.SUPABASE_PUBLISHABLE_KEY);

const all = await supabase.from('recipes').select('id, title, minutes').order('id');
console.log('All recipes:', all.data.length);

const quick = await supabase
  .from('recipes')
  .select('title, minutes')
  .eq('vegetarian', true)
  .lte('minutes', 30)
  .order('minutes', { ascending: true });
console.log('Quick vegetarian recipes:');
for (const recipe of quick.data) {
  console.log(`- ${recipe.title} (${recipe.minutes} min)`);
}

const firstTwo = await supabase.from('recipes').select('title').order('title').limit(2);
console.log('First two by title:', firstTwo.data.map((recipe) => recipe.title).join(', '));

const plainUrl = `${process.env.SUPABASE_URL}/rest/v1/recipes?select=title,minutes&vegetarian=eq.true&minutes=lte.30&order=minutes.asc`;
const raw = await fetch(plainUrl, { headers: { apikey: process.env.SUPABASE_PUBLISHABLE_KEY } });
console.log('Same question as a plain URL:', raw.status, JSON.stringify(await raw.json()));

const attempt = await supabase.from('recipes').insert({ title: 'Secret sauce', minutes: 5 });
console.log('Insert as a visitor:', attempt.error ? `${attempt.error.code} ${attempt.error.message}` : 'worked');
```

## Run it
**Predict first:** which two recipes are vegetarian *and* take 30 minutes or less, and in which order will they print? And will the last line say `worked`?

**Folder: `supabase-101`**
```powershell
node --env-file=.env scripts/03-recipes.mjs
```
Expected output:
```text
All recipes: 4
Quick vegetarian recipes:
- Cheese omelette (10 min)
- Tomato pasta (20 min)
First two by title: Cheese omelette, Chicken curry
Same question as a plain URL: 200 [{"title":"Cheese omelette","minutes":10},{"title":"Tomato pasta","minutes":20}]
Insert as a visitor: 42501 permission denied for table recipes
```
The ordering of titles uses the database's sort rules; with a typical English setup "Cheese omelette" comes before "Chicken curry".

## How it works
- `createClient(url, key)` builds the client object. You give it the project URL and the publishable key from `.env`. Every call carries the key in an `apikey` header; because you are not signed in, the database sees the role `anon`.
- `supabase.from('recipes')` picks the table. `.select('id, title, minutes')` picks columns (without it you get all columns). `.eq('vegetarian', true)` means "equals", `.lte('minutes', 30)` means "less than or equal", `.order(...)` sorts, `.limit(2)` keeps two rows. Each of these adds a condition, like adding words to the order slip.
- Each call returns an object `{ data, error }`. When it worked, `error` is `null` and `data` is a list; when it failed, `data` is `null` and `error` has a `code` and a `message`. This lesson's script reads `data` straight away; later scripts check `error` first.
- The plain URL line shows there is no magic: the same question is `GET /rest/v1/recipes?select=title,minutes&vegetarian=eq.true&minutes=lte.30&order=minutes.asc`. **REST** is the style of API where the address names the thing and the HTTP verb (`GET`, `POST`, `PATCH`, `DELETE`) names the action. `supabase-js` builds such addresses for you.
- The insert fails with code `42501` because we granted `anon` only `select` on `recipes` (lesson 02). That is the first lock, the **grant**, doing its job before any policy is even looked at. A message like this is good news: the door is locked.

**Common misconception:** "the publishable key is a password, so showing it in the browser leaks my data." It is not a password. It only says *which project* you talk to. What the visitor may do is decided by grants and policies inside the database.

## Try it
Starter: `exercise/starter/scripts/exercise.mjs` (copy it into your `scripts` folder). It runs as shipped but prints every title; make it print the right ones.
1. **Guided.** Fix TODO 1: only recipes that are not vegetarian. Fix TODO 2: only titles containing "soup", whatever the capitals. Expected output: `Not vegetarian: Chicken curry` and `Soups: Lentil soup`.
2. **Change.** Add a third query that uses `.range(2, 3)` to fetch the third and fourth recipe by `id` and print their titles. What does `range` count from?
3. **Stretch (optional).** A page of a website shows 10 recipes at a time. Describe in two sentences how you would ask for page 3, and what the user sees if there are only 25 recipes in total.

<details><summary>Solution</summary>

**File: `exercise/solution/scripts/exercise.mjs`**
```javascript
import { createClient } from '@supabase/supabase-js';

const supabase = createClient(process.env.SUPABASE_URL, process.env.SUPABASE_PUBLISHABLE_KEY);

const meat = await supabase.from('recipes').select('title').eq('vegetarian', false);
console.log('Not vegetarian:', meat.data.map((recipe) => recipe.title).join(', '));

const soups = await supabase.from('recipes').select('title').ilike('title', '%soup%');
console.log('Soups:', soups.data.map((recipe) => recipe.title).join(', '));

const page = await supabase.from('recipes').select('title').order('id').range(2, 3);
console.log('Rows 3 and 4:', page.data.map((recipe) => recipe.title).join(', '));
```
Expected output:
```text
Not vegetarian: Chicken curry
Soups: Lentil soup
Rows 3 and 4: Chicken curry, Tomato pasta
```
`ilike` is a case-insensitive match; `%` stands for "any text". `range(from, to)` counts from zero and includes both ends, so `range(2, 3)` is the third and fourth rows. Stretch: page 3 of size 10 is `.range(20, 29)`; with 25 recipes the user sees 5 rows.

</details>

## Check yourself
1. What does `supabase.from('recipes').select('title').limit(2)` ask for? <details><summary>Answer</summary>The `title` column of at most two rows.</details>
2. A call returns `{ data: null, error: {...} }`. What happened? <details><summary>Answer</summary>The request failed; `error.code` and `error.message` tell why. No rows came back.</details>
3. Why does the insert as a visitor fail with `42501`? <details><summary>Answer</summary>The `anon` role has no `insert` grant on `recipes`.</details>
4. What is the plain-URL form of `.eq('vegetarian', true)`? <details><summary>Answer</summary>`vegetarian=eq.true` in the query string.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| `TypeError: Cannot read properties of null (reading 'length')` (typical message) | A call failed, so `data` is `null` (for example the table is missing or the key is wrong) | Run lesson 02's SQL again and print `all.error` to read the cause |
| `All recipes: 0` | RLS is on but the select policy is missing | Run `sql/02-create-recipes.sql` again; it creates the policy |
| `Invalid API key` or HTTP 401 (typical message) | A wrong key in `.env` | Copy the Publishable key again from `npx supabase status` |
| `fetch failed` / `ECONNREFUSED` (typical message) | The stack is not running | `npx supabase start` |
| `Cannot find package '@supabase/supabase-js'` (typical message) | You ran the script outside the project folder or skipped `npm install` | `cd` to `supabase-101`, run `npm install` |
| `node: .env: not found` (typical message) | Wrong folder | `cd` to `supabase-101` |

## Best practice
Ask only for the columns and rows you need (`select('title, minutes')`, filters and `limit`) instead of downloading the whole table and filtering in your program. Source: Supabase, "Querying data" https://supabase.com/docs/reference/javascript/select

## Going further
- All filters: https://supabase.com/docs/reference/javascript/using-filters
- The PostgREST manual explains the URL form: https://postgrest.org/en/stable/references/api/tables_views.html

## Summary
- You explained the Data API as a ticket window that turns requests into SQL.
- You read rows with `select`, `eq`, `lte`, `order`, `limit` and `range`.
- You read `{ data, error }` and saw a visitor's insert refused.

## Next lesson
04. Auth: sign up and sign in: create a user, sign in, and see how the API learns who is asking.

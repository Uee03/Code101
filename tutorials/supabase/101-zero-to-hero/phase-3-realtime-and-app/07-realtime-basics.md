---
track: supabase
level: 101
phase: 3
phase_name: realtime-and-app
lesson: 07
title: "Realtime basics"
time: 40 min
prerequisites: [supabase.101.2.05]
versions: { supabase_cli: "3.5.0", supabase_js: "2.120.0", node: ">=22" }
verified: not yet run
source: source/supabase/101-zero-to-hero/phase-3-realtime-and-app/07-realtime-basics/
assets: []
---

# 07. Realtime basics

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
- Explain the difference between asking again and again (polling) and being told (realtime).
- Add a table to the Realtime publication and subscribe to its changes with `supabase-js`.
- Filter events by type and by column value.
- Explain how Row Level Security applies to realtime events.

## Recap
1. What does `(select auth.uid())` give a policy? <details><summary>Answer</summary>The id of the signed-in user, read from the access token.</details>
2. Which role does a signed-in user have? <details><summary>Answer</summary>`authenticated`.</details>
3. What does a `select policy` hide from a user? <details><summary>Answer</summary>Rows whose `using` test is false for that user.</details>

## Why it matters
In a restaurant you can walk to the counter every minute and ask "is my order ready?" (that is **polling**), or you can take a buzzer that vibrates when the food is ready (that is **realtime**). Chat messages, shared to-do lists and live scores feel alive because the server pushes changes to you. **Supabase Realtime** has three kinds of buzzer; this lesson covers the first, **Postgres Changes**: "tell me whenever a row of this table is inserted, updated or deleted". Broadcast and Presence follow in lesson 201.08.

## What you will build
A script that subscribes to changes of `notes`, then inserts, updates and deletes a note and prints each event as it arrives.

## Before you start
- Time: about 40 minutes. Lessons 01 to 05 finished; the stack runs and `notes` exists with its policies (lesson 05; the pack repeats the SQL so you can recreate it).
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/supabase/101-zero-to-hero/phase-3-realtime-and-app/07-realtime-basics/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- Unchanged: `package.json`, `.gitignore`, `.env.example`, `.env`, `sql/05-notes.sql`.

## Steps

### Step 1. Publish the table
Realtime only watches tables you add to a **publication**: a named list of tables whose changes Postgres announces. Supabase created one called `supabase_realtime`. Create `sql/07-realtime.sql`.

**File: `sql/07-realtime.sql`**
```sql
-- Lesson 07: tell Realtime to publish the changes of public.notes. Safe to run again.
do $$
begin
  if not exists (
    select 1
    from pg_publication_tables
    where pubname = 'supabase_realtime' and schemaname = 'public' and tablename = 'notes'
  ) then
    alter publication supabase_realtime add table public.notes;
  end if;
end
$$;
```
Run it in the SQL Editor, or with `npx supabase db query -f sql/07-realtime.sql` in `supabase-101`. The core line is `alter publication supabase_realtime add table public.notes;`. The `do $$ ... $$` wrapper only makes the file safe to run twice: it adds the table when it is not yet in the list. Expected result: no error. (If you ever recreate `notes` with `drop table ... cascade`, run this file again, because dropping a table removes it from the publication.) You can also toggle tables in Studio under **Database, Publications** (labels may vary).

### Step 2. Write the script
**File: `scripts/07-listen.mjs`**
```javascript
import { createClient } from '@supabase/supabase-js';

const supabase = createClient(process.env.SUPABASE_URL, process.env.SUPABASE_PUBLISHABLE_KEY, {
  auth: { persistSession: false, autoRefreshToken: false },
});

const { data: auth, error: signUpError } = await supabase.auth.signUp({
  email: `live-${Date.now()}@example.com`,
  password: 'correct-horse-battery',
});
if (signUpError) {
  console.error('Sign up failed:', signUpError.message);
  process.exit(1);
}
await supabase.realtime.setAuth(auth.session.access_token);

const events = [];
const channel = supabase.channel('my-notes').on(
  'postgres_changes',
  { event: '*', schema: 'public', table: 'notes' },
  (payload) => {
    events.push(payload);
    console.log(`Event: ${payload.eventType} ${payload.new.body ?? ''}`.trim());
  },
);

await new Promise((resolve, reject) => {
  channel.subscribe((status, err) => {
    if (status === 'SUBSCRIBED') {
      resolve();
    } else if (status === 'CHANNEL_ERROR' || status === 'TIMED_OUT') {
      reject(err ?? new Error(status));
    }
  });
});
console.log('Subscribed.');

const added = await supabase.from('notes').insert({ body: 'hello realtime' }).select('id').single();
await supabase.from('notes').update({ body: 'hello again' }).eq('id', added.data.id);
await supabase.from('notes').delete().eq('id', added.data.id);

const deadline = Date.now() + 5000;
while (events.length < 3 && Date.now() < deadline) {
  await new Promise((resolve) => setTimeout(resolve, 100));
}
console.log('Events received:', events.length);

await supabase.removeAllChannels();
```

## Run it
**Predict first:** the script itself makes three changes. How many events do you expect, in which order, and what does the third one contain about the note's text?

**Folder: `supabase-101`**
```powershell
node --env-file=.env scripts/07-listen.mjs
```
Expected output:
```text
Subscribed.
Event: INSERT hello realtime
Event: UPDATE hello again
Event: DELETE
Events received: 3
```

## How it works
- A **channel** is a named connection over a **WebSocket**: a web connection that stays open so the server can send you messages at any time. `supabase.channel('my-notes')` creates it; the name is yours.
- `.on('postgres_changes', { event, schema, table }, callback)` says what you want to hear: `event` can be `INSERT`, `UPDATE`, `DELETE` or `*` (all), and the callback runs for each one. `payload.eventType` names the event, `payload.new` is the row after the change, and `payload.old` holds the row before (for updates and deletes only the primary key by default).
- `.subscribe(callback)` opens the connection; the status `SUBSCRIBED` means the server is ready. Changes made *before* you are subscribed are never replayed, which is why the script waits before it inserts.
- `supabase.realtime.setAuth(token)` hands the signed-in user's access token to Realtime. Realtime then checks **your** Row Level Security policies for every change: you receive an insert or update only when your select policy lets you see that row. That is why a user never hears about other users' notes. (A delete carries only the old primary key, and Realtime cannot check select policies on a row that no longer exists, so delete events are not filtered by RLS; keep that in mind for sensitive data.)
- The `while` loop waits up to five seconds for three events, then the script prints the count. `removeAllChannels()` closes the connection so Node can exit.
- Realtime is **at-most-once** best effort: if your connection drops, you miss events. Real apps fetch the current rows again after reconnecting (lesson 08 does).

**Common misconception:** "realtime sends me the whole table whenever it changes." It sends one small message per changed row, only for tables in the publication and only for rows you may see.

## Try it
Starter: `exercise/starter/scripts/exercise.mjs`. It inserts `ping`, inserts `pong`, then changes `ping` to `ping again`.
1. **Guided.** Do TODO 1 and 2 so only new rows whose body is `ping` arrive. Expected output: `Event: INSERT ping` and `Events received: 1`.
2. **Change.** Add a second `.on(...)` for `DELETE` events that prints `Deleted id ` and the id from `payload.old.id`. When does it fire in the starter script?
3. **Stretch (optional).** Your page shows a list of tasks. Would you rebuild the list from scratch on every event, or patch the one changed item? Write two sentences on the trade-off.

<details><summary>Solution</summary>

**File: `exercise/solution/scripts/exercise.mjs`**
```javascript
import { createClient } from '@supabase/supabase-js';

const supabase = createClient(process.env.SUPABASE_URL, process.env.SUPABASE_PUBLISHABLE_KEY, {
  auth: { persistSession: false, autoRefreshToken: false },
});

const { data: auth, error: signUpError } = await supabase.auth.signUp({
  email: `exercise-${Date.now()}@example.com`,
  password: 'correct-horse-battery',
});
if (signUpError) {
  console.error('Sign up failed:', signUpError.message);
  process.exit(1);
}
await supabase.realtime.setAuth(auth.session.access_token);

let count = 0;
const channel = supabase
  .channel('exercise')
  .on('postgres_changes', { event: 'INSERT', schema: 'public', table: 'notes', filter: 'body=eq.ping' }, (payload) => {
    count += 1;
    console.log(`Event: ${payload.eventType} ${payload.new.body ?? ''}`.trim());
  });

await new Promise((resolve, reject) => {
  channel.subscribe((status, err) => {
    if (status === 'SUBSCRIBED') {
      resolve();
    } else if (status === 'CHANNEL_ERROR' || status === 'TIMED_OUT') {
      reject(err ?? new Error(status));
    }
  });
});

await supabase.from('notes').insert({ body: 'ping' });
await supabase.from('notes').insert({ body: 'pong' });
await supabase.from('notes').update({ body: 'ping again' }).eq('body', 'ping');

await new Promise((resolve) => setTimeout(resolve, 2000));
console.log('Events received:', count);

await supabase.from('notes').delete().in('body', ['ping again', 'pong']);
await supabase.removeAllChannels();
```
Expected output:
```text
Event: INSERT ping
Events received: 1
```
`filter: 'body=eq.ping'` uses the same `column=operator.value` form as the REST API. The `pong` insert and the update to `ping again` do not match the filter or the event type. Rung 2: the delete handler fires at the end of the script, when the two notes are removed (after the count was printed). Rung 3: patching one item is faster and keeps scroll position and focus; rebuilding is simpler and cannot drift, so many apps re-fetch the list on any event until it becomes slow.

</details>

## Check yourself
1. What is a publication, and which one does Supabase use? <details><summary>Answer</summary>A list of tables whose changes Postgres announces; `supabase_realtime`.</details>
2. A second user subscribes to `notes` with the same code. Does she receive Ada's inserts? <details><summary>Answer</summary>No: Realtime applies her select policy and Ada's rows are hidden from her.</details>
3. What do you miss if the connection drops for ten seconds? <details><summary>Answer</summary>The changes made during that time; fetch the current rows again after reconnecting.</details>
4. Why does the script wait for `SUBSCRIBED` before it inserts? <details><summary>Answer</summary>Changes made before the subscription is ready are not replayed.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| `Events received: 0` | The table is not in the publication, or RLS hides the rows, or `setAuth` was skipped | Run `sql/07-realtime.sql` again, keep the `setAuth` line, check your select policy |
| The script never ends | The channel stays open | Call `await supabase.removeAllChannels()` at the end |
| `CHANNEL_ERROR` or `TIMED_OUT` (typical status text) | Realtime is not running, or the stack just started | `npx supabase status`; wait a few seconds and retry |
| `Sign up failed: ...` | Auth refused the new user (limits) | Read the message; wait a minute and retry |
| `relation "notes" does not exist` (typical message) | `notes` was not created | Run `sql/05-notes.sql` |
| `Cannot read properties of undefined (reading 'body')` (typical message) | You read `payload.new` in a handler for a payload without a new row | Use `payload.new?.body` where the event can be a delete |

## Best practice
Fetch the current data first and treat realtime events as updates to that data, and never rely on events alone: they can be missed. Source: Supabase, "Postgres Changes" https://supabase.com/docs/guides/realtime/postgres-changes

## Going further
- Realtime overview: https://supabase.com/docs/guides/realtime
- Lesson 201.08 adds Broadcast and Presence, with authorization on private channels.

## Summary
- You added a table to the `supabase_realtime` publication.
- You subscribed to changes and received insert, update and delete events.
- You filtered events and explained that RLS decides who hears what.

## Next lesson
08. Project: a task app: sign in, list, create and complete tasks in the browser, protected by RLS.

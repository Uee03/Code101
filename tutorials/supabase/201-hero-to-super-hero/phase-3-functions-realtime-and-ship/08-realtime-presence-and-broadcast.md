---
track: supabase
level: 201
phase: 3
phase_name: functions-realtime-and-ship
lesson: 08
title: "Realtime: Presence and Broadcast"
time: 80 min
prerequisites: [supabase.201.2.04, supabase.101.3.07]
versions: { supabase_cli: "3.5.0", supabase_js: "2.120.0", node: ">=22", docker: "Docker Desktop or a Docker-compatible runtime" }
verified: not yet run
source: source/supabase/201-hero-to-super-hero/phase-3-functions-realtime-and-ship/08-realtime-presence-and-broadcast/
assets: []
---

# 08. Realtime: Presence and Broadcast

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
- Choose between Postgres Changes, Broadcast and Presence for a feature.
- Write `realtime.messages` policies that restrict private channels to team members.
- Subscribe to a private channel, track presence, send a broadcast and receive row changes.
- Explain why RLS applies differently to each of the three.

## Recap
1. What must you do before a table's changes reach Realtime? <details><summary>Answer</summary>Add it to the `supabase_realtime` publication.</details>
2. Why does a user not receive other users' inserts in Postgres Changes? <details><summary>Answer</summary>Realtime applies that user's select policy to each change.</details>
3. How do you stop the membership helper from being callable by the API? <details><summary>Answer</summary>It lives in the unexposed schema `private` and only `authenticated` has `execute`.</details>

## Why it matters
A meeting room has three kinds of signals. The **minutes** (what was decided and written down), the **whiteboard sketches** ("I'm drawing here!", thrown away after the meeting) and the **badge board** at the door ("who is in the room right now"). Supabase Realtime has the same three:
- **Postgres Changes**: row changes from the database, the minutes. Durable because they come from your tables.
- **Broadcast**: small messages that clients send to each other through a channel, the sketches. Fast, not stored.
- **Presence**: the shared state of who is connected right now and what each client says about itself, the badge board.
All three need access control, and the rules are not the same.

## What you will build
Migration 6 (publish `tasks`, a topic helper and two `realtime.messages` policies) and a script where Alice and Bob, members of a team, share a private channel `team:<team id>`: Bob sees both online, receives Alice's "typing" broadcast and a Postgres Changes event for her new task, while Carol, an outsider, is refused.

## Before you start
- Time: about 80 minutes. Lessons 01 to 07 finished (stack running; `.env` with both keys; `scripts/lib.mjs`). Delete leftover exercise migrations first.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/supabase/201-hero-to-super-hero/phase-3-functions-realtime-and-ship/08-realtime-presence-and-broadcast/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- Unchanged: lessons 01 to 07; the pack repeats `scripts/lib.mjs`.

## Steps

### Step 1. Create the migration
**Folder: `supabase-201`**
```powershell
npx supabase migration new realtime_channels
```
**File: `supabase/migrations/<timestamp>_realtime_channels.sql`** (the pack calls it `20260201000006_realtime_channels.sql`)
```sql
-- Lesson 08: realtime for the task board. Postgres Changes for tasks, authorization for private channels.
alter publication supabase_realtime add table public.tasks;

-- Channel topics look like team:<team id>. This turns a topic into the team id, or null when it does not fit.
create function private.topic_team_id(topic text)
returns uuid
language sql
immutable
set search_path = ''
as $$
  select case
    when topic ~ '^team:[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$'
    then substr(topic, 6)::uuid
  end;
$$;

grant execute on function private.topic_team_id(text) to authenticated;

-- Row Level Security is already on for realtime.messages: only add policies.
create policy "Team members can receive broadcast and presence"
  on realtime.messages
  for select
  to authenticated
  using (
    realtime.messages.extension in ('broadcast', 'presence')
    and private.is_team_member(private.topic_team_id((select realtime.topic())))
  );

create policy "Team members can send broadcast and presence"
  on realtime.messages
  for insert
  to authenticated
  with check (
    realtime.messages.extension in ('broadcast', 'presence')
    and private.is_team_member(private.topic_team_id((select realtime.topic())))
  );
```
Apply it: `npx supabase db reset`. Expected result (typical): no errors.

### Step 2. Write the script
**File: `scripts/08-presence.mjs`**
```javascript
import { adminClient, newUser } from './lib.mjs';

const admin = adminClient();
const alice = await newUser(admin, 'alice');
const bob = await newUser(admin, 'bob');
const carol = await newUser(admin, 'carol');

const created = await alice.client.rpc('create_team', { team_name: 'Live crew' });
const teamId = created.data;
await alice.client.from('team_members').insert({ team_id: teamId, user_id: bob.id, role: 'member' });

// Private channels check the caller's token, so give each client's realtime connection its token.
for (const user of [alice, bob, carol]) {
  await user.client.realtime.setAuth(user.token);
}

function subscribe(channel) {
  return new Promise((resolve) => {
    channel.subscribe((status) => {
      if (['SUBSCRIBED', 'CHANNEL_ERROR', 'TIMED_OUT', 'CLOSED'].includes(status)) {
        resolve(status);
      }
    });
  });
}

async function waitFor(check, ms = 5000) {
  const deadline = Date.now() + ms;
  while (!check() && Date.now() < deadline) {
    await new Promise((resolve) => setTimeout(resolve, 100));
  }
  return check();
}

const topic = `team:${teamId}`;
const received = { online: [], broadcasts: [], changes: [] };

const bobChannel = bob.client.channel(topic, { config: { private: true, presence: { key: 'bob' } } });
bobChannel
  .on('presence', { event: 'sync' }, () => {
    received.online = Object.keys(bobChannel.presenceState()).sort();
  })
  .on('broadcast', { event: 'typing' }, ({ payload }) => {
    received.broadcasts.push(`typing from ${payload.who}`);
  });
const bobStatus = await subscribe(bobChannel);
await bobChannel.track({ status: 'online' });

const bobChanges = bob.client
  .channel('tasks-changes')
  .on(
    'postgres_changes',
    { event: 'INSERT', schema: 'public', table: 'tasks', filter: `team_id=eq.${teamId}` },
    (payload) => {
      received.changes.push(`${payload.eventType} ${payload.new.title}`);
    },
  );
await subscribe(bobChanges);

const aliceChannel = alice.client.channel(topic, { config: { private: true, presence: { key: 'alice' } } });
const aliceStatus = await subscribe(aliceChannel);
await aliceChannel.track({ status: 'online' });
console.log('Bob and Alice joined:', bobStatus, aliceStatus);

await waitFor(() => received.online.length === 2);
console.log('Bob sees online:', received.online.join(', '));

await aliceChannel.send({ type: 'broadcast', event: 'typing', payload: { who: 'alice' } });
await waitFor(() => received.broadcasts.length === 1);
console.log('Bob received broadcast:', received.broadcasts[0]);

await alice.client.from('tasks').insert({ team_id: teamId, title: 'Write the docs' });
await waitFor(() => received.changes.length === 1);
console.log('Bob received change:', received.changes[0]);

const carolChannel = carol.client.channel(topic, { config: { private: true } });
console.log('Carol joins the private channel:', await subscribe(carolChannel));

for (const user of [alice, bob, carol]) {
  await user.client.removeAllChannels();
}
```

## Run it
**Predict first:** who is allowed to join the private channel, and which of the three signals does Postgres Changes not need the `realtime.messages` policies for?

```powershell
node --env-file=.env scripts/08-presence.mjs
```
Expected output (the last status is the typical result of a refused private channel; the script depends on timing, so a slow machine may need a second run):
```text
Bob and Alice joined: SUBSCRIBED SUBSCRIBED
Bob sees online: alice, bob
Bob received broadcast: typing from alice
Bob received change: INSERT Write the docs
Carol joins the private channel: CHANNEL_ERROR
```

## How it works
- **Postgres Changes** (channel `tasks-changes`): the database announces changes of tables in the publication. Realtime then checks, for each subscriber, whether the **table's select policy** lets them see the changed row. So the access rules are the ones you wrote in lesson 04: Bob receives the insert because he is a member; Carol would not. (Delete events carry only the old primary key and are not filtered by RLS, so do not put secrets in what a delete event could reveal; filters like `team_id=eq.<id>` need the column in the row, so they do not work for deletes.) Each change is authorized per subscriber, which costs database work as audiences grow: keep policies cheap and, for very high traffic, prefer Broadcast.
- **Broadcast and Presence** do not read your tables at all. They are messages between clients, so their access control is a different mechanism: **policies on `realtime.messages`**. When a client joins a channel, Realtime asks Postgres in a trial query on `realtime.messages` whether this user may `select` (receive) and `insert` (send) for this topic and message kind, then rolls the query back. Nothing is stored in that table. A channel is **private** when the client sets `config: { private: true }`; a channel without it is public and policies do not apply to it. (On a hosted project, also disable *Allow public access* in the Realtime settings so that only private channels are accepted.)
- The policy reads `realtime.topic()` (the topic the client is joining), turns it into a team id with our helper `private.topic_team_id` (null when the topic does not fit the pattern, so a malformed topic never raises a cast error) and reuses `private.is_team_member` from lesson 04. `realtime.messages.extension` is `broadcast` or `presence`; checking it lets you grant sending presence but not broadcasting if you want. You must not run `alter table realtime.messages enable row level security`: it is already on and the statement would fail.
- **Presence** is a shared state map. Each client calls `track(payload)`; every client gets `sync` events with `presenceState()`, an object keyed by the presence `key` we chose (`alice`, `bob`), each value a list of the payloads that key tracked. Calling `track` again **replaces** the payload, which is how "typing" status works (exercise). When a client disconnects, its entry disappears.
- **Broadcast** is `channel.send({ type: 'broadcast', event, payload })`; others register `.on('broadcast', { event }, handler)`. By default the sender does not receive its own message. Messages are not stored: a client that joins later never sees them.
- Carol's join fails: her trial `select` on `realtime.messages` is refused by the policy because she is not a member of that team. The status is `CHANNEL_ERROR` with an explanatory error.
- The script gives each client its token with `realtime.setAuth(token)` before joining, because the policy needs a real user.

```mermaid
flowchart LR
  subgraph clients
    alice["Alice"] 
    bob["Bob"]
  end
  alice -- "track / send (checked by realtime.messages insert policy)" --> rt["Realtime"]
  rt -- "presence sync, broadcast (checked by select policy)" --> bob
  db[("Postgres: tasks")] -- "WAL changes" --> rt
  rt -- "row changes (checked by tasks select policy)" --> bob
```

> **Why this, not that.**
> *Postgres Changes vs Broadcast.* Changes are tied to rows, ordered by the database and need no client cooperation, but cost database work per subscriber. Broadcast is lightweight and fast for ephemeral things (cursors, typing, reactions) and is not durable; also consider sending Broadcast messages from the database (the docs describe broadcast triggers) for large audiences. Use Changes for "the data changed", Broadcast for "something is happening".
> *Presence vs a `last_seen` column.* Presence is live and disappears on disconnect, but it is not history; a column is durable but needs writes and polling.
> *Private channels vs public channels with an unguessable name.* An unguessable name is not access control (names leak in logs and URLs). Use private channels with policies.
> *One channel per team vs one per user.* A per-team topic matches the membership rule in one policy; per-user topics need a different rule (`topic = 'user:' || auth.uid()`).

**Common misconception:** "my table policies protect my Broadcast messages." They do not; Broadcast never touches your tables. If you skip the `realtime.messages` policies and leave the channel public, anyone with your project key can join and read.

## Try it
Starter: `exercise/starter/scripts/exercise.mjs` (copy it into `scripts`).
1. **Guided.** Do the two TODOs: Alice updates her presence to `typing: true`, then the script prints Bob's view. Expected output: `Alice typing: true`.
2. **Change.** Make Bob also track `{ typing: false }` and print the sorted list of keys Bob sees online together with each `typing` value. Why does `track` called twice by the same client not create two entries?
3. **Stretch (optional).** Only admins may *broadcast* announcements, but every member may *receive* them. Sketch the two policies (which command, which `extension`, which helper).

<details><summary>Solution</summary>

**File: `exercise/solution/scripts/exercise.mjs`**
```javascript
import { adminClient, newUser } from './lib.mjs';

const admin = adminClient();
const alice = await newUser(admin, 'alice');
const bob = await newUser(admin, 'bob');

const teamId = (await alice.client.rpc('create_team', { team_name: 'Typing crew' })).data;
await alice.client.from('team_members').insert({ team_id: teamId, user_id: bob.id, role: 'member' });

for (const user of [alice, bob]) {
  await user.client.realtime.setAuth(user.token);
}

function subscribe(channel) {
  return new Promise((resolve) => {
    channel.subscribe((status) => {
      if (['SUBSCRIBED', 'CHANNEL_ERROR', 'TIMED_OUT', 'CLOSED'].includes(status)) {
        resolve(status);
      }
    });
  });
}

const topic = `team:${teamId}`;
let aliceTyping = false;

const bobChannel = bob.client.channel(topic, { config: { private: true, presence: { key: 'bob' } } });
bobChannel.on('presence', { event: 'sync' }, () => {
  const state = bobChannel.presenceState();
  aliceTyping = state.alice?.[0]?.typing === true;
});
await subscribe(bobChannel);

const aliceChannel = alice.client.channel(topic, { config: { private: true, presence: { key: 'alice' } } });
await subscribe(aliceChannel);
await aliceChannel.track({ typing: false });

await aliceChannel.track({ typing: true });

await new Promise((resolve) => setTimeout(resolve, 1500));

console.log('Alice typing:', aliceTyping);

for (const user of [alice, bob]) {
  await user.client.removeAllChannels();
}
```
Expected output: `Alice typing: true`. Rung 2: presence is keyed by the `key` you chose, and `track` replaces the previous payload for that key, so a second call updates the entry. Rung 3: a `for insert` policy on `realtime.messages` with `extension in ('broadcast')` and `private.has_team_role(private.topic_team_id((select realtime.topic())), array['owner','admin'])`, and a `for select` policy for members with `extension in ('broadcast','presence')` as in this lesson. Because the select policy covers broadcast too, members receive; only admins pass the insert policy for broadcast. If members must also track presence, give them a separate insert policy limited to `extension = 'presence'`.

</details>

## Check yourself
1. Which mechanism protects Broadcast messages? <details><summary>Answer</summary>RLS policies on `realtime.messages`, with `private: true` on the channel.</details>
2. Why does Bob receive Alice's task insert? <details><summary>Answer</summary>He passes the select policy of `tasks`, and the table is in the publication.</details>
3. A client calls `track` twice. How many entries does Presence hold for it? <details><summary>Answer</summary>One: the second payload replaces the first.</details>
4. What would happen to the `realtime.topic()` policy if you removed the regular expression guard in the helper? <details><summary>Answer</summary>A malformed topic could make the `::uuid` cast raise an error and fail the join with a confusing error instead of a clean denial.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| `Bob sees online:` is empty or only one name | Timing, or Bob's `track` call did not run | Run again; check both clients have `setAuth`, and that `track` is called after `SUBSCRIBED` |
| `Carol joins the private channel: SUBSCRIBED` | The channel was created without `private: true`, or "Allow public access" is on | Add `config: { private: true }` |
| Everybody gets `CHANNEL_ERROR` (typical) | No policy for `select` on `realtime.messages`, or the helper is not executable by `authenticated` | Re-run `db reset` with the migration; check `grant execute` and `grant usage on schema private` (lesson 04) |
| `must be owner of table messages` (typical, with `42501`) | The migration contains `alter table realtime.messages enable row level security` | Remove that line: RLS is already on |
| `permission denied for schema realtime` (typical) | A migration tried to create a table or function in `realtime` | Only manage policies on `realtime.messages` |
| No `Bob received change` line | `tasks` is not in the publication, or the filter is wrong | Check `pg_publication_tables`; the filter is `team_id=eq.<uuid>` |

## Best practice
Use private channels and write `realtime.messages` policies for every Broadcast or Presence topic, keep those policies cheap (they run when a client joins), and use Postgres Changes only where row-level data changes are the event. Source: Supabase, "Realtime Authorization" https://supabase.com/docs/guides/realtime/authorization

## Going further
- Broadcast: https://supabase.com/docs/guides/realtime/broadcast and Presence: https://supabase.com/docs/guides/realtime/presence
- Lesson 10 uses a private team channel for "who is online" in the task board.
- Realtime in the platform capstone: [capstones/platform](../../../../capstones/platform/README.md).

## Summary
- You compared Postgres Changes, Broadcast and Presence and their access rules.
- You wrote `realtime.messages` policies for private team channels.
- You tracked presence, sent a broadcast and received row changes, and saw an outsider refused.

## Next lesson
09. Security and performance checklist: audit the project, fix what the audit finds and keep it from regressing with a test.

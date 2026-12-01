---
track: supabase
level: 201
phase: 3
phase_name: functions-realtime-and-ship
lesson: 10
title: "Project: multi-tenant task board"
time: 150 min (two sittings, break after Step 6)
prerequisites: [supabase.201.1.03, supabase.201.2.04, supabase.201.3.08, supabase.201.3.09]
versions: { supabase_cli: "3.5.0", supabase_js: "2.120.0", vite: "8.3.8", typescript: "5.9.3", node: ">=22", docker: "Docker Desktop or a Docker-compatible runtime" }
verified: not yet run
source: source/supabase/201-hero-to-super-hero/phase-3-functions-realtime-and-ship/10-project-multi-tenant-task-board/
assets: []
---

# 10. Project: multi-tenant task board

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
- Build a small browser app on top of a multi-tenant Supabase schema: teams, roles, tasks, live updates and presence.
- Trace every button of the app to the API call, the grant and the policy that allow or refuse it.
- Seed a realistic demo with three users in different roles, and prove with them that tenants stay separate.
- Review the finished project against the security checklist.

## Recap
1. Which test would catch a new table that someone forgot to protect? <details><summary>Answer</summary>The guard test: every table in `public` has row level security.</details>
2. Which mechanism protects the presence list of a team? <details><summary>Answer</summary>A private channel and `realtime.messages` policies that check team membership.</details>
3. Why does `create_team` exist as a function and not as two client inserts? <details><summary>Answer</summary>It creates the team and its owner membership atomically, and users have no insert grant on `teams`.</details>

## Why it matters
A **multi-tenant** application serves many separate customers ("tenants", here: teams) from one deployment and one database, and a customer must never see another customer's data. It is how most business software works, and the place where one wrong policy becomes a headline. This project is the whole level in one screen: every earlier lesson is a rule that this app relies on, and the app contains **no** server code of its own.

## What you will build
A browser app, `board-app`, with sign-in, a team selector, a "create team" form, a Kanban-style board (To do, Doing, Done) with priorities, a roster line (how many members and their roles), live updates when anybody changes a task, and a "who is online" line for the selected team. A seed script creates Alice (owner), Bob (admin) and Carol (member) of the Demo team. Typical work flow: sign in as Alice in one window and as Bob in another, move a task and watch the other window change.

## Before you start
- Time: about 150 minutes in two sittings. Break after Step 6 (the data layer and seed are done; the screen is next).
- Lessons 01 to 09 finished: `supabase-201` with migrations 1 to 7 and tests, the stack running, `.env` with both keys. Delete leftover exercise migrations and tests that are not part of the lessons if you want a clean slate.
- Node.js 22 or newer. The app uses Vite 8.3.8 and TypeScript 5.9.3 (teaching versions).
- Source pack (optional): every file is shown in full in this lesson (or marked identical to Supabase 101 lesson 08 with the differences listed), so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/supabase/201-hero-to-super-hero/phase-3-functions-realtime-and-ship/10-project-multi-tenant-task-board/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- Recommended, not required: [Supabase 101 lesson 08](../../101-zero-to-hero/phase-3-realtime-and-app/08-project-a-task-app.md), whose app structure this project reuses.

## Steps

### Step 1. Start from a clean, tested database
**Folder: `supabase-201`**
```powershell
npx supabase start
npx supabase db reset
npx supabase test db
```
Expected result: the seven migrations and the seed apply, and the test run ends with `Result: PASS` (typical text). The seed created the `Demo team` row (lesson 02) with no members yet.

### Step 2. Write the seed script
The demo needs real users in real roles. Users can only be created through the Auth admin API, so a script does it with the secret key (it runs on your machine; the browser app never sees that key). It is safe to run again: it reuses existing users and refreshes the demo tasks.

**File: `scripts/seed-demo.mjs`**
```javascript
import { adminClient } from './lib.mjs';

const admin = adminClient();
const demoTeamId = '00000000-0000-0000-0000-0000000000a1';
const password = 'correct-horse-battery';
const people = [
  { email: 'alice@example.com', role: 'owner' },
  { email: 'bob@example.com', role: 'admin' },
  { email: 'carol@example.com', role: 'member' },
];

async function ensureUser(email) {
  const created = await admin.auth.admin.createUser({ email, password, email_confirm: true });
  if (!created.error) {
    return created.data.user.id;
  }
  const list = await admin.auth.admin.listUsers({ page: 1, perPage: 200 });
  const existing = list.data?.users.find((user) => user.email === email);
  if (!existing) {
    throw new Error(`Could not create or find ${email}: ${created.error.message}`);
  }
  return existing.id;
}

for (const person of people) {
  const id = await ensureUser(person.email);
  const { error } = await admin
    .from('team_members')
    .upsert({ team_id: demoTeamId, user_id: id, role: person.role }, { onConflict: 'team_id,user_id' });
  if (error) {
    throw new Error(`Could not add ${person.email}: ${error.message}`);
  }
  console.log(`${person.email} is ${person.role} of the Demo team`);
}

await admin.from('tasks').delete().eq('team_id', demoTeamId);
const { error } = await admin.from('tasks').insert([
  { team_id: demoTeamId, title: 'Plan the launch', status: 'todo', priority: 1 },
  { team_id: demoTeamId, title: 'Design the logo', status: 'doing', priority: 2 },
  { team_id: demoTeamId, title: 'Write the announcement', status: 'done', priority: 3 },
]);
if (error) {
  throw new Error(`Could not create demo tasks: ${error.message}`);
}
console.log('Demo tasks created: 3');
console.log('Sign in to the app with any of these e-mails and the local demo password:', password);
```
The password is a **local demo value** for a database that lives on your laptop; never reuse a pattern like this for a hosted project. The script needs `scripts/lib.mjs` from lesson 04.

### Step 3. Run the seed
```powershell
node --env-file=.env scripts/seed-demo.mjs
```
Expected output:
```text
alice@example.com is owner of the Demo team
bob@example.com is admin of the Demo team
carol@example.com is member of the Demo team
Demo tasks created: 3
Sign in to the app with any of these e-mails and the local demo password: correct-horse-battery
```

### Step 4. Create the app folder and boilerplate
Inside `supabase-201`, make `board-app` and `board-app/src`. These files are **identical** to the ones in Supabase 101 lesson 08 (Steps 3 to 5) except for the differences listed, so type them from there and change only what is named here:

| File | Difference from 101 lesson 08 |
|---|---|
| `board-app/package.json` | `"name": "board-app"` (instead of `task-app`); everything else the same, including `@supabase/supabase-js` 2.120.0, `typescript` 5.9.3, `vite` 8.3.8 |
| `board-app/tsconfig.json` | none |
| `board-app/index.html` | `<title>Task board</title>` (instead of `Task app`) |
| `board-app/.gitignore` | none |
| `board-app/.env.example` | first line ends `Never add the secret key.` and the file otherwise has the same two `VITE_` variables |
| `board-app/src/supabase.ts` | the error message says `board-app/.env` instead of `task-app/.env` |

Then create `board-app/.env` from `.env.example` and paste the publishable key from `npx supabase status`, and run `npm install --no-audit --no-fund` inside `board-app`. **Never put the secret key in a `VITE_` variable:** Vite bundles it into the page.

### Step 5. Write the data layer
**File: `board-app/src/api.ts`**
```typescript
import { supabase } from './supabase';

export type Status = 'todo' | 'doing' | 'done';
export const statuses: Status[] = ['todo', 'doing', 'done'];
export const statusLabels: Record<Status, string> = { todo: 'To do', doing: 'Doing', done: 'Done' };

export type Team = { id: string; name: string };
export type Task = { id: number; title: string; status: Status; priority: number };
export type Member = { user_id: string; role: string };

function fail(error: { message: string } | null): void {
  if (error) {
    throw new Error(error.message);
  }
}

export async function listTeams(): Promise<Team[]> {
  const { data, error } = await supabase.from('teams').select('id, name').order('name');
  fail(error);
  return (data ?? []) as Team[];
}

export async function createTeam(name: string): Promise<string> {
  const { data, error } = await supabase.rpc('create_team', { team_name: name });
  fail(error);
  return data as string;
}

export async function listTasks(teamId: string): Promise<Task[]> {
  const { data, error } = await supabase
    .from('tasks')
    .select('id, title, status, priority')
    .eq('team_id', teamId)
    .order('priority')
    .order('id');
  fail(error);
  return (data ?? []) as Task[];
}

export async function addTask(teamId: string, title: string, priority: number): Promise<void> {
  const { error } = await supabase.from('tasks').insert({ team_id: teamId, title, priority });
  fail(error);
}

export async function moveTask(id: number, status: Status): Promise<void> {
  const { error } = await supabase.from('tasks').update({ status }).eq('id', id);
  fail(error);
}

export async function listMembers(teamId: string): Promise<Member[]> {
  const { data, error } = await supabase
    .from('team_members')
    .select('user_id, role')
    .eq('team_id', teamId)
    .order('role');
  fail(error);
  return (data ?? []) as Member[];
}
```

### Step 6. Write the styles
**File: `board-app/src/style.css`**
```css
:root {
  color-scheme: light dark;
  font-family: system-ui, sans-serif;
}

body {
  margin: 0;
}

#app {
  max-width: 60rem;
  margin: 0 auto;
  padding: 1rem;
}

.bar {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 1rem;
  flex-wrap: wrap;
}

form {
  display: flex;
  gap: 0.5rem;
  flex-wrap: wrap;
  align-items: end;
  margin-bottom: 1rem;
}

.field {
  display: grid;
  gap: 0.25rem;
}

label {
  font-weight: 600;
}

input,
select,
button {
  padding: 0.5rem;
  font-size: 1rem;
}

button {
  cursor: pointer;
}

.columns {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(14rem, 1fr));
  gap: 1rem;
}

.columns section {
  border: 1px solid #66788a;
  border-radius: 0.5rem;
  padding: 0.5rem;
}

ul {
  list-style: none;
  padding: 0;
  display: grid;
  gap: 0.5rem;
}

li {
  display: grid;
  gap: 0.25rem;
  padding: 0.5rem;
  border: 1px solid #66788a;
  border-radius: 0.5rem;
}

:focus-visible {
  outline: 3px solid #1a5fb4;
  outline-offset: 2px;
}
```
**Good place for a break.** The database, the seed and the data layer are done and nothing is half-written.

### Step 7. Write the screens
**File: `board-app/src/main.ts`**
```typescript
import './style.css';
import type { RealtimeChannel } from '@supabase/supabase-js';
import { supabase } from './supabase';
import { addTask, createTeam, listMembers, listTasks, listTeams, moveTask, statusLabels, statuses } from './api';
import type { Status, Task } from './api';

let dbChannel: RealtimeChannel | null = null;
let presenceChannel: RealtimeChannel | null = null;
let currentUserId: string | null | undefined;

function byId<T extends HTMLElement>(id: string): T {
  const node = document.getElementById(id);
  if (!node) {
    throw new Error(`Missing element #${id}`);
  }
  return node as T;
}

function showMessage(text: string): void {
  byId('message').textContent = text;
}

function errorText(error: unknown): string {
  return error instanceof Error ? error.message : 'Something went wrong.';
}

function stopRealtime(): void {
  for (const channel of [dbChannel, presenceChannel]) {
    if (channel) {
      void supabase.removeChannel(channel);
    }
  }
  dbChannel = null;
  presenceChannel = null;
}

function showOnline(channel: RealtimeChannel): void {
  const entries = Object.values(channel.presenceState<{ email: string }>()).flat();
  const emails = [...new Set(entries.map((entry) => entry.email))].sort();
  byId('online').textContent = `Online now: ${emails.length > 0 ? emails.join(', ') : 'nobody'}`;
}

function renderBoard(container: HTMLElement, tasks: Task[]): void {
  container.replaceChildren();
  for (const status of statuses) {
    const column = document.createElement('section');
    column.setAttribute('aria-labelledby', `column-${status}`);
    const inColumn = tasks.filter((task) => task.status === status);
    const heading = document.createElement('h2');
    heading.id = `column-${status}`;
    heading.textContent = `${statusLabels[status]} (${inColumn.length})`;
    const list = document.createElement('ul');
    for (const task of inColumn) {
      const item = document.createElement('li');
      const title = document.createElement('span');
      title.textContent = `P${task.priority} ${task.title}`;
      item.append(title);
      for (const target of statuses.filter((other) => other !== status)) {
        const button = document.createElement('button');
        button.type = 'button';
        button.textContent = `Move to ${statusLabels[target]}`;
        button.dataset.id = String(task.id);
        button.dataset.status = target;
        button.setAttribute('aria-label', `Move ${task.title} to ${statusLabels[target]}`);
        item.append(button);
      }
      list.append(item);
    }
    column.append(heading, list);
    container.append(column);
  }
}

function showSignedOut(): void {
  stopRealtime();
  const app = byId<HTMLDivElement>('app');
  app.innerHTML = `
    <h1>Task board</h1>
    <form id="auth-form">
      <div class="field">
        <label for="email">Email</label>
        <input id="email" type="email" autocomplete="email" required />
      </div>
      <div class="field">
        <label for="password">Password (at least 8 characters)</label>
        <input id="password" type="password" autocomplete="current-password" minlength="8" required />
      </div>
      <button type="submit">Sign in</button>
      <button type="button" id="sign-up">Sign up</button>
    </form>
    <p id="message" role="status" aria-live="polite"></p>
  `;
  const form = byId<HTMLFormElement>('auth-form');
  const email = byId<HTMLInputElement>('email');
  const password = byId<HTMLInputElement>('password');

  async function submit(kind: 'in' | 'up'): Promise<void> {
    showMessage(kind === 'in' ? 'Signing in...' : 'Creating your account...');
    const credentials = { email: email.value.trim(), password: password.value };
    const result =
      kind === 'in'
        ? await supabase.auth.signInWithPassword(credentials)
        : await supabase.auth.signUp(credentials);
    if (result.error) {
      showMessage(result.error.message);
    } else if (kind === 'up' && !result.data.session) {
      showMessage('Account created. Confirm your e-mail address, then sign in.');
    }
  }

  form.addEventListener('submit', (event) => {
    event.preventDefault();
    void submit('in');
  });
  byId('sign-up').addEventListener('click', () => {
    if (form.reportValidity()) {
      void submit('up');
    }
  });
}

function showSignedIn(userId: string, email: string): void {
  const app = byId<HTMLDivElement>('app');
  app.innerHTML = `
    <header class="bar">
      <h1>Task board</h1>
      <p><span id="who"></span> <button type="button" id="sign-out">Sign out</button></p>
    </header>
    <p id="message" role="status" aria-live="polite"></p>
    <form id="team-form">
      <div class="field">
        <label for="team-select">Team</label>
        <select id="team-select"></select>
      </div>
      <div class="field">
        <label for="team-name">New team</label>
        <input id="team-name" type="text" maxlength="80" />
      </div>
      <button type="submit">Create team</button>
    </form>
    <p id="roster"></p>
    <p id="online" aria-live="polite"></p>
    <form id="task-form">
      <div class="field">
        <label for="task-title">New task</label>
        <input id="task-title" type="text" maxlength="200" required />
      </div>
      <div class="field">
        <label for="task-priority">Priority</label>
        <select id="task-priority">
          <option value="1">1 (high)</option>
          <option value="2" selected>2 (normal)</option>
          <option value="3">3 (low)</option>
        </select>
      </div>
      <button type="submit">Add task</button>
    </form>
    <div id="board" class="columns"></div>
  `;
  byId('who').textContent = `Signed in as ${email}`;
  const select = byId<HTMLSelectElement>('team-select');
  const board = byId<HTMLDivElement>('board');
  let teamId: string | null = null;

  async function refresh(): Promise<void> {
    if (!teamId) {
      board.replaceChildren();
      byId('roster').textContent = 'Create a team to start.';
      return;
    }
    try {
      const [tasks, members] = await Promise.all([listTasks(teamId), listMembers(teamId)]);
      renderBoard(board, tasks);
      byId('roster').textContent = `Members: ${members.length} (${members.map((member) => member.role).join(', ')})`;
    } catch (error) {
      showMessage(errorText(error));
    }
  }

  function openTeam(id: string): void {
    teamId = id;
    stopRealtime();
    void refresh();
    dbChannel = supabase
      .channel(`tasks-${id}`)
      .on(
        'postgres_changes',
        { event: '*', schema: 'public', table: 'tasks', filter: `team_id=eq.${id}` },
        () => void refresh(),
      )
      .subscribe();
    const channel = supabase.channel(`team:${id}`, { config: { private: true, presence: { key: userId } } });
    channel.on('presence', { event: 'sync' }, () => showOnline(channel)).subscribe(async (status) => {
      if (status === 'SUBSCRIBED') {
        await channel.track({ email });
      }
    });
    presenceChannel = channel;
  }

  async function loadTeams(preferred?: string): Promise<void> {
    try {
      const teams = await listTeams();
      select.replaceChildren(...teams.map((team) => new Option(team.name, team.id)));
      if (teams.length === 0) {
        teamId = null;
        void refresh();
        return;
      }
      const chosen = preferred ?? teams[0].id;
      select.value = chosen;
      openTeam(chosen);
    } catch (error) {
      showMessage(errorText(error));
    }
  }

  select.addEventListener('change', () => openTeam(select.value));

  byId<HTMLFormElement>('team-form').addEventListener('submit', async (event) => {
    event.preventDefault();
    const name = byId<HTMLInputElement>('team-name');
    if (!name.value.trim()) {
      return;
    }
    try {
      const id = await createTeam(name.value.trim());
      name.value = '';
      showMessage('');
      await loadTeams(id);
    } catch (error) {
      showMessage(errorText(error));
    }
  });

  byId<HTMLFormElement>('task-form').addEventListener('submit', async (event) => {
    event.preventDefault();
    const title = byId<HTMLInputElement>('task-title');
    const priority = byId<HTMLSelectElement>('task-priority');
    if (!teamId || !title.value.trim()) {
      return;
    }
    try {
      await addTask(teamId, title.value.trim(), Number(priority.value));
      title.value = '';
      showMessage('');
      await refresh();
    } catch (error) {
      showMessage(errorText(error));
    }
  });

  board.addEventListener('click', async (event) => {
    const button = event.target;
    if (button instanceof HTMLButtonElement && button.dataset.status) {
      try {
        await moveTask(Number(button.dataset.id), button.dataset.status as Status);
        await refresh();
      } catch (error) {
        showMessage(errorText(error));
      }
    }
  });

  byId('sign-out').addEventListener('click', () => {
    void supabase.auth.signOut();
  });

  void loadTeams();
}

supabase.auth.onAuthStateChange((_event, session) => {
  const userId = session?.user.id ?? null;
  if (userId === currentUserId) {
    return;
  }
  currentUserId = userId;
  // Do the work outside the callback: calling Supabase from inside it can block.
  setTimeout(() => {
    if (session) {
      showSignedIn(session.user.id, session.user.email ?? 'you');
    } else {
      showSignedOut();
    }
  }, 0);
});
```

## Run it
**Predict first:** you sign in as Carol (a plain member) in a private window and as Alice (owner) in another. Alice moves "Plan the launch" to Doing. What happens in Carol's window, and which two mechanisms made it happen?

**Folder: `supabase-201/board-app`**
```powershell
npm run dev
```
Expected output (typical Vite text): `VITE v8.3.8  ready in NNN ms` and a `Local:` address, normally `http://localhost:5173/`. Open it, then try:
1. Sign in as `alice@example.com` with `correct-horse-battery`. The page shows *Task board*, the team selector with **Demo team**, the line `Members: 3 (...)` listing roles, `Online now: alice@example.com`, and three columns: *To do (1)* with "P1 Plan the launch", *Doing (1)*, *Done (1)*.
2. In a private window sign in as `carol@example.com`. Both windows list both e-mails under *Online now* (presence). Alice moves "Plan the launch" to Doing: Carol's window updates by itself (Postgres Changes, filtered by team).
3. As Carol add a task: it appears for Alice. Carol is a member, so the policy allows her to add and move tasks.
4. As Carol create a team named `Private team`: the selector now has two teams. Switch to it: an empty board and `Online now` shows only Carol. Alice's selector never lists it.
5. Sign up a brand-new user: the selector is empty and the page says `Create a team to start.` A stranger sees nothing of Demo team.
6. Open the browser's developer console as Carol and call the API for another team's tasks: you get an empty list, not an error. RLS, not your page, does that.

## How it works
```mermaid
flowchart LR
  subgraph Browser
    ui["board-app (TypeScript, no server)"]
  end
  ui -->|"publishable key + user JWT"| gw["Gateway"]
  gw --> rest["Data API: teams, tasks, team_members, rpc create_team"]
  gw --> rt["Realtime: tasks changes + private team channel"]
  rest --> pg[("Postgres: grants + RLS + helpers")]
  rt --> pg
  seed["scripts/seed-demo.mjs (secret key, your machine only)"] --> pg
```
**Every action, traced to its rule**

| In the app | Request | Allowed by |
|---|---|---|
| Team selector fills | `select id, name from teams` | Grant `select` on `teams`; policy "Members read their teams" (`is_team_member(id)`) |
| Roster line | `select user_id, role from team_members where team_id = ...` | Policy "Members read the roster" |
| Create team | `rpc create_team` | `execute` granted to `authenticated`; definer function inserts team and owner row |
| Board | `select ... from tasks where team_id = ...` | Policy "Members read team tasks" |
| Add task | `insert into tasks` | Policy "Members add team tasks" (member, `created_by` is the caller) |
| Move task | `update tasks set status` | Column grant `update (title, status, assignee_id, priority)`; policy "Members update team tasks" |
| Live board | Postgres Changes on `tasks` filtered by `team_id` | `tasks` in the publication; the select policy |
| Online list | Private channel `team:<id>` | `realtime.messages` policies and `is_team_member` |

- **The app is a thin client.** It never decides who may see what; if you comment out every check in `main.ts`, the data stays separated, because each request carries the user's token and the database applies the policies. The UI hides nothing from a determined user; the database refuses.
- **Live updates re-fetch.** The Postgres Changes callback calls `refresh()`, which asks the API again. That keeps the screen correct even if one event was missed, and every fetch is checked by RLS again. `DELETE` events cannot be filtered by `team_id`, so a board that deletes tasks must also refresh after its own delete (the exercise).
- **`onAuthStateChange` decides the screen** (lesson 101.08): signed out shows the form; signed in shows the board; the callback defers work with `setTimeout`.
- **Presence key.** Each client tracks `{ email }` under its user id as the key, so two tabs of the same user count once (`showOnline` removes duplicates).
- **User text goes in with `textContent`**, never `innerHTML`, so a task titled `<script>` is only text.
- **Accessibility.** Every control has a visible `<label>`; the columns are `section`s labelled by their `h2`; the move buttons have names that say which task and where; messages use `aria-live`; focus outlines are visible; everything works with the keyboard.
- **What this project does not do** (and a production app would): invite people by e-mail (the seed script adds members; a real invite flow needs an Edge Function or RPC and e-mail), show names instead of ids (a `profiles` table, readable by teammates, would hold them), paginate, handle several owners and last-owner protection, or log in with a provider.

> **Why this, not that.**
> *Shared tables with `team_id` and RLS vs a schema or database per tenant.* One schema with a tenant column is cheapest to run and migrate and works with RLS; separate schemas or databases isolate better and ease per-tenant backups, but cost operations, migrations multiplied by tenants and connection management (see Databases 301, multi-tenant designs). Start shared; move big tenants out only when you can measure a reason.
> *Client-side filter `eq('team_id', ...)` plus RLS.* The filter is for speed and correctness of the screen; the policy is for security. You need both, and only the second may be trusted.
> *Refetch on event vs patching the list.* Refetching is simple and self-healing; patching is faster at scale and needs ordering and de-duplication logic.

**Common misconception:** "multi-tenant means a `tenant_id` column." The column is the label; the **policies, grants and tests** are what make tenants separate.

## Try it
Starter: `exercise/starter/board-app/src/api.ts` (copy it over `board-app/src/api.ts`). It is the finished file plus an unfinished `deleteTask`.
1. **Guided.** Finish `deleteTask(id)`: delete the row and ask for the deleted row back, throw when the API returns an error, and throw `Nothing was deleted: you may not delete this task.` when no row came back. Run `npm run build`.
2. **Change.** Add a **Delete** button to every task in `renderTasks` (in `main.ts`) that calls `deleteTask` and then `await refresh()`; `refresh` is inside `showSignedIn`, so attach the click to the existing click handler on the board, for example with a second `data-action` attribute. Test it three ways: Alice (owner) deletes any task; Carol deletes a task she created; Carol tries to delete Alice's task. What message does Carol see, and why is there no database error?
3. **Stretch (optional).** Design a `profiles` table (display name) that teammates can read but only the owner of the row can change: write the migration, the policies and one pgTAP test.

<details><summary>Solution</summary>

**File: `exercise/solution/board-app/src/api.ts`** (the whole file; only `deleteTask` is new)
```typescript
import { supabase } from './supabase';

export type Status = 'todo' | 'doing' | 'done';
export const statuses: Status[] = ['todo', 'doing', 'done'];
export const statusLabels: Record<Status, string> = { todo: 'To do', doing: 'Doing', done: 'Done' };

export type Team = { id: string; name: string };
export type Task = { id: number; title: string; status: Status; priority: number };
export type Member = { user_id: string; role: string };

function fail(error: { message: string } | null): void {
  if (error) {
    throw new Error(error.message);
  }
}

export async function listTeams(): Promise<Team[]> {
  const { data, error } = await supabase.from('teams').select('id, name').order('name');
  fail(error);
  return (data ?? []) as Team[];
}

export async function createTeam(name: string): Promise<string> {
  const { data, error } = await supabase.rpc('create_team', { team_name: name });
  fail(error);
  return data as string;
}

export async function listTasks(teamId: string): Promise<Task[]> {
  const { data, error } = await supabase
    .from('tasks')
    .select('id, title, status, priority')
    .eq('team_id', teamId)
    .order('priority')
    .order('id');
  fail(error);
  return (data ?? []) as Task[];
}

export async function addTask(teamId: string, title: string, priority: number): Promise<void> {
  const { error } = await supabase.from('tasks').insert({ team_id: teamId, title, priority });
  fail(error);
}

export async function moveTask(id: number, status: Status): Promise<void> {
  const { error } = await supabase.from('tasks').update({ status }).eq('id', id);
  fail(error);
}

export async function listMembers(teamId: string): Promise<Member[]> {
  const { data, error } = await supabase
    .from('team_members')
    .select('user_id, role')
    .eq('team_id', teamId)
    .order('role');
  fail(error);
  return (data ?? []) as Member[];
}

export async function deleteTask(id: number): Promise<void> {
  const { data, error } = await supabase.from('tasks').delete().eq('id', id).select('id');
  fail(error);
  if (!data || data.length === 0) {
    throw new Error('Nothing was deleted: you may not delete this task.');
  }
}
```
Rung 2 in `renderTasks`, after the move buttons: create a `button` with `textContent = 'Delete'`, `dataset.id = String(task.id)`, `dataset.action = 'delete'` and an `aria-label` that names the task; in the board's click handler, if `button.dataset.action === 'delete'` call `await deleteTask(Number(button.dataset.id))`, otherwise move as before, then `await refresh()`. Carol sees `Nothing was deleted: you may not delete this task.` for Alice's task: the delete policy hides the row from her (`has_team_role` fails and she is not the creator), so Postgres reports no error and zero rows. That is why `deleteTask` checks the returned rows.

</details>

## Check yourself
1. Which single rule makes tenants separate: the `team_id` column, or the policies and grants? <details><summary>Answer</summary>The policies and grants (the column only holds the label they use).</details>
2. Why does the board fetch again after a realtime event instead of using the event's row? <details><summary>Answer</summary>It is simpler and self-healing: the fetch is checked by RLS again and corrects any missed event.</details>
3. Carol is a member. Which of "move a task", "rename the team", "add a member" may she do? <details><summary>Answer</summary>Only moving a task; renaming needs owner or admin, adding a member needs owner or admin.</details>
4. Why is `seed-demo.mjs` allowed to use the secret key but `board-app` is not? <details><summary>Answer</summary>The script runs on your machine and never ships; everything in `board-app` reaches every visitor's browser.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| Blank page and `Set VITE_SUPABASE_URL and VITE_SUPABASE_PUBLISHABLE_KEY in board-app/.env` | `.env` missing or empty in `board-app` | Copy `.env.example` to `.env`, paste the key, restart `npm run dev` |
| `Invalid login credentials` for alice | The seed script was not run, or the database was reset afterwards | Run `node --env-file=.env scripts/seed-demo.mjs` again |
| The selector is empty for Alice | No `team_members` row for her (seed not run or `db reset` after it) | Run the seed again |
| `Online now:` never shows anybody (typical) | The private channel was refused (no `realtime.messages` policy, or `private` helper not executable) | Check lesson 08; read the browser console for the channel error |
| The board does not update live | `tasks` is not in the publication, or Realtime is not running | Check `pg_publication_tables`; `npx supabase status` |
| `Could not create or find alice@example.com: ...` (our script message) | The secret key in `.env` is missing or wrong | Copy it from `npx supabase status` |
| `permission denied for table ...` after lesson 09 | A new table has no grants because default privileges are revoked | Grant explicitly in the migration that creates it |
| `npm.ps1 cannot be loaded because running scripts is disabled on this system` (typical) | PowerShell policy | Use `npm.cmd` |

## Best practice
Review the finished project against a written checklist and a guard test, keep the secret key out of every browser bundle, and trace each user action to its grant and policy before you ship. Source: Supabase, "Production checklist" https://supabase.com/docs/guides/deployment/going-into-prod

## Going further
- The Tasks and Teams platform ([capstones/platform](../../../../capstones/platform/README.md)) has the same product with a separate API and identity provider; a Supabase-backed capstone is planned at [capstones/backend-supabase](../../../../capstones/backend-supabase/README.md).
- Why Supabase 301 is not planned: scaling, replication and operating Postgres are covered by [Databases 301](../../../databases/README.md) and Docker 301.
- Multi-tenant designs in depth: [Databases 301, multi-tenant designs](../../../databases/301-super-hero-to-legendary/phase-3-security-and-multitenancy/07-multi-tenant-designs.md).

## Summary
- You seeded three users in different roles and built a team task board on the whole stack of this level.
- You traced each button to its API call, grant and policy.
- You proved tenant separation with real users, live updates and presence, and reviewed the project with the checklist.

## Next lesson
This is the last lesson of Supabase 201. Next steps: the Supabase-backed capstone ([capstones/backend-supabase](../../../../capstones/backend-supabase/README.md), planned), [Databases 301](../../../databases/README.md) for scaling and operating Postgres, and [Docker 201 and 301](../../../docker/README.md) for running it.

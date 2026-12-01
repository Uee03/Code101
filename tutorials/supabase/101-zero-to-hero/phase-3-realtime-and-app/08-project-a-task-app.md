---
track: supabase
level: 101
phase: 3
phase_name: realtime-and-app
lesson: 08
title: "Project: a task app"
time: 120 min (two sittings, break after Step 6)
prerequisites: [supabase.101.1.03, supabase.101.2.04, supabase.101.2.05, supabase.101.3.07]
versions: { supabase_cli: "3.5.0", supabase_js: "2.120.0", vite: "8.3.8", typescript: "5.9.3", node: ">=22" }
verified: not yet run
source: source/supabase/101-zero-to-hero/phase-3-realtime-and-app/08-project-a-task-app/
assets: []
---

# 08. Project: a task app

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
- Build a small browser app (Vite and TypeScript, no framework) that signs a user in, lists, adds and completes tasks.
- Explain which parts of the app are protected by the browser, and which by the database.
- Turn a table, its grants and its policies into one migration file and apply it.
- Keep the page up to date with a realtime subscription.

## Recap
1. Why can the publishable key sit in browser code? <details><summary>Answer</summary>Because the database rules (grants and policies) decide what it may do; the key only names the project.</details>
2. What does `with check` do on an insert? <details><summary>Answer</summary>It tests the new row, so a user cannot create a row owned by somebody else.</details>
3. Why wait for `SUBSCRIBED` before expecting events? <details><summary>Answer</summary>Changes before the subscription is ready are not replayed.</details>

## Why it matters
So far you tested the shop's locks with scripts. Now you open the shop to customers: a real page with real buttons. The important lesson is what you do **not** have to write. There is no server of your own: the browser talks to Supabase, Postgres enforces who may see what, and Auth knows who is asking. Your app is mostly a screen.

## What you will build
A one-page task app. Signed out, you see an e-mail and password form with **Sign in** and **Sign up**. Signed in, you see your own tasks as a list of checkboxes, a form to add one, a **Sign out** button, and the list updates by itself when tasks change in another tab.

## Before you start
- Time: about 120 minutes in two sittings. Break after Step 6 (the data layer is finished and nothing is half done).
- Lessons 01 to 07 finished; Docker running; the stack started (`npx supabase start`).
- Node.js 22 or newer. The app uses Vite 8.3.8 and TypeScript 5.9.3 (teaching versions) and the same `@supabase/supabase-js` as before.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/supabase/101-zero-to-hero/phase-3-realtime-and-app/08-project-a-task-app/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- Unchanged: `package.json`, `.gitignore`, `.env.example` and `.env` of `supabase-101` (the CLI project).

The final layout inside `supabase-101`:
```text
supabase-101/
  supabase/migrations/<timestamp>_create_tasks.sql
  task-app/
    package.json  tsconfig.json  index.html  .gitignore  .env.example  .env
    src/supabase.ts  src/tasks.ts  src/main.ts  src/style.css
```

## Steps

### Step 1. Write the database part as a migration
A **migration** is a SQL file that changes the database, kept in a folder so the whole history can be replayed. This is how real projects keep the schema in Git; lesson 201.02 goes deeper. Create an empty migration:

**Folder: `supabase-101`**
```powershell
npx supabase migration new create_tasks
```
Expected result (typical): the CLI prints the path of a new, empty file `supabase/migrations/<timestamp>_create_tasks.sql`; `<timestamp>` is the current date and time. Open that file and paste this.

**File: `supabase/migrations/<timestamp>_create_tasks.sql`** (the pack names it `20260101000000_create_tasks.sql`)
```sql
-- Lesson 08: the tasks table for the task app.
create table public.tasks (
  id bigint generated always as identity primary key,
  user_id uuid not null default auth.uid() references auth.users (id) on delete cascade,
  title text not null check (char_length(title) between 1 and 200),
  done boolean not null default false,
  created_at timestamptz not null default now()
);

alter table public.tasks enable row level security;

-- Grants: only signed-in users may touch tasks. Visitors (anon) get nothing.
revoke all on table public.tasks from anon, authenticated;
grant select, insert, update, delete on table public.tasks to authenticated;

-- Policies: every user sees and changes only their own tasks.
create policy "Users read their own tasks"
  on public.tasks
  for select
  to authenticated
  using ((select auth.uid()) = user_id);

create policy "Users add their own tasks"
  on public.tasks
  for insert
  to authenticated
  with check ((select auth.uid()) = user_id);

create policy "Users update their own tasks"
  on public.tasks
  for update
  to authenticated
  using ((select auth.uid()) = user_id)
  with check ((select auth.uid()) = user_id);

create policy "Users delete their own tasks"
  on public.tasks
  for delete
  to authenticated
  using ((select auth.uid()) = user_id);

create index tasks_user_id_idx on public.tasks (user_id);

-- Realtime: announce changes of this table so the app can refresh its list.
alter publication supabase_realtime add table public.tasks;
```
It is the same recipe as `notes` in lesson 05, plus a `done` flag and the realtime line from lesson 07. Save the file.

### Step 2. Apply the migration
```powershell
npx supabase migration up
```
Expected result (typical): the CLI applies the one pending migration and prints its name. In Studio, **Table Editor** now shows `tasks`, empty, with RLS on. If you would rather start from a completely clean database, `npx supabase db reset` rebuilds it from all migrations (and erases the tables from lessons 02 to 07, which are not migrations).

### Step 3. Create the app folder and its settings files
Inside `supabase-101`, make a folder `task-app` and a folder `task-app/src`. Create these five files.

**File: `task-app/package.json`**
```json
{
  "name": "task-app",
  "private": true,
  "version": "1.0.0",
  "type": "module",
  "scripts": {
    "dev": "vite",
    "build": "tsc && vite build",
    "preview": "vite preview"
  },
  "dependencies": {
    "@supabase/supabase-js": "2.120.0"
  },
  "devDependencies": {
    "typescript": "5.9.3",
    "vite": "8.3.8"
  }
}
```
`vite` is the development server and bundler; `typescript` checks your types; the `build` script type-checks (`tsc`) and then bundles (`vite build`).

**File: `task-app/tsconfig.json`**
```json
{
  "compilerOptions": {
    "target": "ES2022",
    "lib": ["ES2022", "DOM", "DOM.Iterable"],
    "module": "ESNext",
    "moduleResolution": "Bundler",
    "isolatedModules": true,
    "verbatimModuleSyntax": true,
    "noEmit": true,
    "strict": true,
    "skipLibCheck": true,
    "types": ["vite/client"]
  },
  "include": ["src"]
}
```
`strict` turns on all of TypeScript's checks. `noEmit` means `tsc` only checks; Vite produces the output. `vite/client` teaches TypeScript about `import.meta.env`.

**File: `task-app/index.html`**
```html
<!doctype html>
<html lang="en">
  <head>
    <meta charset="UTF-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>Task app</title>
  </head>
  <body>
    <div id="app"></div>
    <script type="module" src="/src/main.ts"></script>
  </body>
</html>
```
`lang="en"` helps screen readers. The empty `div` is where `main.ts` draws everything.

**File: `task-app/.env.example`**
```text
# Copy to .env. Only the URL and the publishable key belong here: Vite sends every VITE_ variable to the browser.
VITE_SUPABASE_URL=http://127.0.0.1:54321
VITE_SUPABASE_PUBLISHABLE_KEY=paste-the-publishable-key-here
```

**File: `task-app/.gitignore`**
```text
node_modules
dist
.env
*.log
```

### Step 4. Create `.env` and install
Copy `.env.example` to `.env` inside `task-app` and paste the Publishable key from `npx supabase status` (as in lesson 01, Step 9).

**Folder: `supabase-101/task-app`, Windows PowerShell**
```powershell
cd task-app
Copy-Item .env.example .env
npm install --no-audit --no-fund
```

**macOS / Linux**
```bash
cd task-app
cp .env.example .env
npm install --no-audit --no-fund
```
Expected result: npm prints `added NN packages`. Remember: **everything** with the prefix `VITE_` is copied into the page that you send to browsers. That is fine for the URL and the publishable key. Never put the secret key here.

### Step 5. Write the Supabase client
**File: `task-app/src/supabase.ts`**
```typescript
import { createClient } from '@supabase/supabase-js';

const url = import.meta.env.VITE_SUPABASE_URL;
const key = import.meta.env.VITE_SUPABASE_PUBLISHABLE_KEY;

if (!url || !key) {
  throw new Error('Set VITE_SUPABASE_URL and VITE_SUPABASE_PUBLISHABLE_KEY in task-app/.env');
}

export const supabase = createClient(url, key);
```
This time we keep the defaults of `createClient`: in a browser the session is stored in local storage and refreshed automatically.

### Step 6. Write the data functions
**File: `task-app/src/tasks.ts`**
```typescript
import { supabase } from './supabase';

export type Task = {
  id: number;
  title: string;
  done: boolean;
  created_at: string;
};

export async function listTasks(): Promise<Task[]> {
  const { data, error } = await supabase
    .from('tasks')
    .select('id, title, done, created_at')
    .order('created_at', { ascending: true });
  if (error) {
    throw new Error(error.message);
  }
  return (data ?? []) as Task[];
}

export async function addTask(title: string): Promise<void> {
  const { error } = await supabase.from('tasks').insert({ title });
  if (error) {
    throw new Error(error.message);
  }
}

export async function setDone(id: number, done: boolean): Promise<void> {
  const { error } = await supabase.from('tasks').update({ done }).eq('id', id);
  if (error) {
    throw new Error(error.message);
  }
}
```
Notice what is **missing**: no `user_id` in `insert` (the database default fills it) and no "only my tasks" filter in `listTasks` (the policy applies it). **Good place for a break.** Everything so far compiles and nothing is half-written.

### Step 7. Write the styles
**File: `task-app/src/style.css`**
```css
:root {
  color-scheme: light dark;
  font-family: system-ui, sans-serif;
}

body {
  margin: 0;
}

#app {
  max-width: 36rem;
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
  display: grid;
  gap: 0.5rem;
  margin-bottom: 1rem;
}

label {
  font-weight: 600;
}

input[type='email'],
input[type='password'],
input[type='text'] {
  padding: 0.5rem;
  font-size: 1rem;
}

button {
  padding: 0.5rem 0.75rem;
  font-size: 1rem;
  cursor: pointer;
}

.row {
  display: flex;
  gap: 0.5rem;
}

ul {
  list-style: none;
  padding: 0;
  display: grid;
  gap: 0.5rem;
}

li {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  padding: 0.5rem;
  border: 1px solid #66788a;
  border-radius: 0.5rem;
}

li label {
  font-weight: normal;
}

label.done {
  text-decoration: line-through;
}

:focus-visible {
  outline: 3px solid #1a5fb4;
  outline-offset: 2px;
}
```
`color-scheme: light dark` lets the browser choose readable default colours in dark mode. The `:focus-visible` rule draws a clear outline around whatever has keyboard focus.

### Step 8. Write the page logic
Create `task-app/src/main.ts`. It is the longest file; the "How it works" section walks through it in order.

**File: `task-app/src/main.ts`**
```typescript
import './style.css';
import type { RealtimeChannel } from '@supabase/supabase-js';
import { supabase } from './supabase';
import { addTask, listTasks, setDone } from './tasks';
import type { Task } from './tasks';

let channel: RealtimeChannel | null = null;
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
  if (channel) {
    void supabase.removeChannel(channel);
    channel = null;
  }
}

function startRealtime(onChange: () => void): void {
  stopRealtime();
  channel = supabase
    .channel('tasks-changes')
    .on('postgres_changes', { event: '*', schema: 'public', table: 'tasks' }, onChange)
    .subscribe();
}

function renderTasks(list: HTMLUListElement, tasks: Task[]): void {
  list.replaceChildren();
  if (tasks.length === 0) {
    const empty = document.createElement('li');
    empty.textContent = 'No tasks yet. Add your first one above.';
    list.append(empty);
    return;
  }
  for (const task of tasks) {
    const item = document.createElement('li');
    const checkbox = document.createElement('input');
    checkbox.type = 'checkbox';
    checkbox.id = `task-${task.id}`;
    checkbox.dataset.id = String(task.id);
    checkbox.checked = task.done;
    const label = document.createElement('label');
    label.htmlFor = checkbox.id;
    label.textContent = task.title;
    if (task.done) {
      label.className = 'done';
    }
    item.append(checkbox, label);
    list.append(item);
  }
}

function showSignedOut(): void {
  stopRealtime();
  const app = byId<HTMLDivElement>('app');
  app.innerHTML = `
    <h1>Task app</h1>
    <form id="auth-form">
      <label for="email">Email</label>
      <input id="email" type="email" autocomplete="email" required />
      <label for="password">Password (at least 8 characters)</label>
      <input id="password" type="password" autocomplete="current-password" minlength="8" required />
      <div class="row">
        <button type="submit">Sign in</button>
        <button type="button" id="sign-up">Sign up</button>
      </div>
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

function showSignedIn(email: string): void {
  const app = byId<HTMLDivElement>('app');
  app.innerHTML = `
    <header class="bar">
      <h1>My tasks</h1>
      <p><span id="who"></span> <button type="button" id="sign-out">Sign out</button></p>
    </header>
    <form id="add-form">
      <label for="title">New task</label>
      <input id="title" type="text" maxlength="200" required />
      <button type="submit">Add</button>
    </form>
    <p id="message" role="status" aria-live="polite"></p>
    <ul id="list" aria-label="Tasks"></ul>
  `;
  byId('who').textContent = `Signed in as ${email}`;
  const list = byId<HTMLUListElement>('list');
  const title = byId<HTMLInputElement>('title');

  async function reload(): Promise<void> {
    try {
      renderTasks(list, await listTasks());
    } catch (error) {
      showMessage(errorText(error));
    }
  }

  byId<HTMLFormElement>('add-form').addEventListener('submit', async (event) => {
    event.preventDefault();
    const text = title.value.trim();
    if (!text) {
      return;
    }
    try {
      await addTask(text);
      title.value = '';
      showMessage('');
      await reload();
    } catch (error) {
      showMessage(errorText(error));
    }
  });

  list.addEventListener('change', async (event) => {
    const box = event.target;
    if (box instanceof HTMLInputElement && box.type === 'checkbox') {
      try {
        await setDone(Number(box.dataset.id), box.checked);
        await reload();
      } catch (error) {
        showMessage(errorText(error));
      }
    }
  });

  byId('sign-out').addEventListener('click', () => {
    void supabase.auth.signOut();
  });

  startRealtime(() => void reload());
  void reload();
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
      showSignedIn(session.user.email ?? 'you');
    } else {
      showSignedOut();
    }
  }, 0);
});
```

## Run it
**Predict first:** you sign up as `ada@example.com` and add two tasks. You open the page in a private window and sign up as a second user. How many tasks does the second user see? Where is the rule that makes it so: in `main.ts` or in the database?

**Folder: `supabase-101/task-app`**
```powershell
npm run dev
```
Expected output (typical Vite text; the address may differ if the port is busy):
```text
  VITE v8.3.8  ready in NNN ms

  ➜  Local:   http://localhost:5173/
```
Open `http://localhost:5173/`. Then:
1. Enter an e-mail and a password of at least 8 characters, press **Sign up**. You see the heading *My tasks*, `Signed in as <your e-mail>` and the line *No tasks yet. Add your first one above.*
2. Type a task title, press **Add** (or Enter): it appears as a checkbox row.
3. Tick the box: the title is struck through. Reload the page: you stay signed in and the tasks are still there.
4. Open a second tab with the same address and tick a task there: the first tab updates without a reload (realtime).
5. Press **Sign out**: the form returns. Open a private window and sign up as another user: the list is empty.

To stop the dev server press Ctrl+C. To stop the stack: `npx supabase stop` (keep data) or `npx supabase stop --no-backup` (delete data).

## How it works
- **The screen has three parts, and none of them is a server.** The browser downloads the page, `supabase-js` talks to the project URL, and Postgres decides. If you delete all the checks from `main.ts`, other users' tasks still stay hidden.
- `supabase.ts` creates one client and exports it. It reads the address and key from `import.meta.env`, where Vite puts the `VITE_` variables from `.env`. It refuses to start with a clear message when they are missing. If you change `.env`, restart `npm run dev`.
- `tasks.ts` is the **data layer**: three small functions, one per question (list, add, complete). Each turns a Supabase `error` into a thrown `Error`, so the page has one way to handle failures: `try`/`catch` and show the message. The `Task` type describes a row. `listTasks` returns `(data ?? []) as Task[]`: `data` is `null` after an error and the cast tells TypeScript what a row looks like (lesson 201.01 and later show generated types).
- `main.ts` has two screens, **signed out** and **signed in**. Each one writes its static layout with `innerHTML`, then fills in anything that came from a user with `textContent`. That difference matters: text set with `textContent` is never treated as HTML, so a task titled `<img src=x onerror=alert(1)>` is shown as plain text instead of running. Never put user text into `innerHTML`.
- `onAuthStateChange` is the **single place** that decides which screen to show. It fires when the page loads (with the stored session, if any), when you sign in or out, and when the token refreshes. We remember `currentUserId` so the screen is not rebuilt for the same user, and we switch screens inside `setTimeout(..., 0)` because the library documents that calling Supabase directly inside that callback can block.
- Sign in and Sign up share the `submit` function. If e-mail confirmation is on, `signUp` returns no session and the app tells the user to confirm first.
- The checkbox change handler is attached once to the list (**event delegation**): any checkbox inside raises `change`, and `dataset.id` says which task it was. `setDone` then `reload`.
- `startRealtime` subscribes to changes of `tasks` (lesson 07). The callback simply reloads the list, which is the safest way to stay correct. `stopRealtime` closes the channel when the user signs out so another user on the same browser cannot see leftovers.
- **Accessibility**: every input has a `<label>`, the checkbox is a real checkbox with its label attached through `htmlFor`, the message line has `role="status"` and `aria-live="polite"` so screen readers announce it, and the focus outline is visible for keyboard users. Everything works with Tab, Space and Enter.
- **Security checklist for this app**: only the publishable key is in the browser; the table has RLS and explicit grants; `user_id` is set by the database, not by the page; user text never goes into `innerHTML`.

**Common misconception:** "the task list is private because the page only asks for my tasks." Any visitor can open the browser console and call `supabase.from('tasks').select()` without your page. They get only their own rows because of the policies. Privacy lives in the database.

## Try it
Starter: `exercise/starter/task-app/src/tasks.ts` (copy it over `task-app/src/tasks.ts`).
1. **Guided.** Finish `removeTask(id)`: delete the row with that id and throw on error, exactly like the other functions. Nothing visible changes yet, but `npm run build` must still pass.
2. **Change.** Add a **Delete** button to every task row in `renderTasks` (in `main.ts`) that calls `removeTask`. Give it an accessible name that includes the task title. After you delete a task, the list should refresh by itself. Why does it, even though your click handler does not call `reload`?
3. **Stretch (optional).** Add a `due_date` to tasks. Sketch the migration (a new file, never an edit of the old one), the form change and what you would do about tasks created before the column existed. There is no single answer.

<details><summary>Solution</summary>

**File: `exercise/solution/task-app/src/tasks.ts`**
```typescript
import { supabase } from './supabase';

export type Task = {
  id: number;
  title: string;
  done: boolean;
  created_at: string;
};

export async function listTasks(): Promise<Task[]> {
  const { data, error } = await supabase
    .from('tasks')
    .select('id, title, done, created_at')
    .order('created_at', { ascending: true });
  if (error) {
    throw new Error(error.message);
  }
  return (data ?? []) as Task[];
}

export async function addTask(title: string): Promise<void> {
  const { error } = await supabase.from('tasks').insert({ title });
  if (error) {
    throw new Error(error.message);
  }
}

export async function setDone(id: number, done: boolean): Promise<void> {
  const { error } = await supabase.from('tasks').update({ done }).eq('id', id);
  if (error) {
    throw new Error(error.message);
  }
}

export async function removeTask(id: number): Promise<void> {
  const { error } = await supabase.from('tasks').delete().eq('id', id);
  if (error) {
    throw new Error(error.message);
  }
}
```
Rung 2, in `main.ts`: change the import to `import { addTask, listTasks, removeTask, setDone } from './tasks';` and, in `renderTasks`, replace `item.append(checkbox, label);` with:

```typescript
    const remove = document.createElement('button');
    remove.type = 'button';
    remove.textContent = 'Delete';
    remove.setAttribute('aria-label', `Delete task ${task.title}`);
    remove.addEventListener('click', async () => {
      try {
        await removeTask(task.id);
      } catch (error) {
        showMessage(errorText(error));
      }
    });
    item.append(checkbox, label, remove);
```
The list refreshes because the realtime subscription receives the `DELETE` event and reloads (delete events are not filtered by RLS, see lesson 07). If you want the refresh not to depend on realtime, call `await reload()` yourself; `renderTasks` is outside `showSignedIn`, so pass a callback or move the click handler into `showSignedIn`.

</details>

## Check yourself
1. Which file contains the rule "a user sees only their own tasks"? <details><summary>Answer</summary>The migration (the policies). Not any TypeScript file.</details>
2. Why is `task.title` written with `textContent` and not inside the `innerHTML` template? <details><summary>Answer</summary>So user text is never interpreted as HTML (it prevents cross-site scripting).</details>
3. You edit `.env` while `npm run dev` runs and nothing changes. Why? <details><summary>Answer</summary>Vite reads `.env` at start; restart the dev server.</details>
4. What would be wrong with putting the secret key in `VITE_SUPABASE_SECRET_KEY`? <details><summary>Answer</summary>Every `VITE_` variable is bundled into the page, so every visitor could read a key that bypasses all policies.</details>
5. What happens to the `tasks` table if you forget `enable row level security`? <details><summary>Answer</summary>Anyone with the grant can read all rows, whatever the policies say; here `authenticated` users could read every task.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| A blank page and the console says `Set VITE_SUPABASE_URL and VITE_SUPABASE_PUBLISHABLE_KEY in task-app/.env` | `.env` is missing, misnamed or empty | Copy `.env.example` to `.env` inside `task-app` and paste the key; restart `npm run dev` |
| `Invalid API key` (typical message) | A wrong key in `.env` | Copy the Publishable key again from `npx supabase status` |
| `Could not find the table 'public.tasks' in the schema cache` (typical message) | The migration was not applied | Run `npx supabase migration up` in `supabase-101` |
| `Failed to fetch` in the page (typical message) | The stack is not running or the URL is wrong | `npx supabase start`; check `VITE_SUPABASE_URL` |
| `Account created. Confirm your e-mail address, then sign in.` | E-mail confirmation is on | Open Mailpit at `http://127.0.0.1:54324`, click the link, then sign in |
| `npm.ps1 cannot be loaded because running scripts is disabled on this system` (typical message) | PowerShell policy | Use `npm.cmd` instead of `npm` |
| `Port 5173 is in use, trying another one...` (typical Vite text) | Another dev server runs | Use the address Vite prints, or stop the other one |
| `new row violates row-level security policy for table "tasks"` | You sent a different `user_id`, or are not signed in | Do not send `user_id`; sign in first |

## Best practice
Treat the browser as untrusted: ship only the publishable key, put every rule in the database, and render user text with `textContent`. Source: Supabase, "Securing your API" https://supabase.com/docs/guides/api/securing-your-api

## Going further
- Vite guide: https://vite.dev/guide/
- The task board in lesson 201.10 adds teams: several users share tasks, with membership checked by policies.
- Tasks and Teams as a full platform: [capstones/platform](../../../../capstones/platform/README.md). A Supabase-backed capstone is planned at [capstones/backend-supabase](../../../../capstones/backend-supabase/README.md).
- Web 101 lessons on the DOM and forms: [tutorials/web](../../../web/README.md).

## Summary
- You turned a table, grants and policies into a migration and applied it.
- You built a TypeScript and Vite app that signs in, lists, adds and completes tasks as the signed-in user.
- You explained why the database, not the page, keeps tasks private, and kept the secret key out of the browser.
- You refreshed the list from a realtime subscription.

## Next lesson
Supabase 201, lesson 01 (local development with the CLI): understand what runs in the local stack, read the whole `config.toml`, and set up a repeatable project. You are now ready for [201.01](../../201-hero-to-super-hero/phase-1-local-development-and-migrations/01-local-development-with-the-cli.md).

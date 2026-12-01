---
track: react
level: 301
phase: 2
phase_name: performance-and-rendering
lesson: "07"
title: "Server rendering, hydration and Server Components"
time: "85-105 min"
prerequisites: [react.301.2.06, react.201.2.05]
versions: { node: "26.13.1", npm: "11.20.0", react: "19.3.1", next: "16.4.6", typescript: "5.9.3" }
verified: not yet run
source: source/react/301-super-hero-to-legendary/phase-2-performance-and-rendering/07-server-rendering-and-server-components/
assets: []
---

# 07. Server rendering, hydration and Server Components

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
- Explain client rendering, server-side rendering (SSR), streaming, hydration and React Server Components (RSC), and say which of them need a framework.
- Choose a framework for Server Components and justify the choice (and the alternatives) in an ADR.
- Build a small Next.js App Router app with a Server Component, a Client Component, a Server Action and a streamed `Suspense` section.
- Find and fix a hydration mismatch, and list the security rules for Server Functions.

## Recap
1. Lesson 06: what is "initial JavaScript"? <details><summary>Answer</summary>The entry chunk plus every chunk it imports statically: what must download before the page works.</details>
2. 201.05: what does an error boundary not catch? <details><summary>Answer</summary>Errors in event handlers and in asynchronous code.</details>
3. Lesson 01: what is the public API of a module? <details><summary>Answer</summary>The names it exports on purpose (`index.ts`, `exports`); a Server/Client boundary is one more such line.</details>

## Why it matters
A single-page app sends an empty `<div id="root">` and a bundle; the user sees nothing until JavaScript has downloaded, run and fetched data. For some products that is fine (an internal tool behind a login). For public pages, slow phones or content that must be indexed, rendering earlier on a server helps first paint. Server Components go further: some components never reach the browser at all, so their code, their dependencies and their secrets stay on the server. The price is a server to run, a new mental model (what runs where), and a bigger attack surface. This lesson draws the map, then walks it with a small app.

## What you will build
Project `ssr-lab` (Next.js 16, App Router): a server-rendered page that lists tasks read on the server, a client form that calls a **Server Action**, a client `Clock` that avoids a hydration mismatch, and a slow `Stats` section that streams in after the rest of the page.
```mermaid
flowchart LR
    B["Browser"] -->|"GET /"| S["Next.js server"]
    S -->|"1. HTML shell and fast parts (streamed)"| B
    S -->|"2. RSC payload: Server Component output + references to client code"| B
    B -->|"3. hydrate client components"| B
    B -->|"4. POST (Server Action)"| S
```

## Before you start
- Prerequisites: [lesson 06](06-virtualization-and-bundle-budgets.md), 201.05. Node 26.13.1 (Next.js 16 needs at least Node 20.9), npm 11.20.0.
- **Honest framework note.** Server Components are a React feature, but React does not ship the server, the bundler integration or the router for them: a **framework** (or your own build tooling) must provide that. The React documentation recommends frameworks for new apps. We use **Next.js 16 (App Router)** because it is the framework in which Server Components are generally available; it is not the only choice (ADR below). Version read from the npm registry on 2026-12-01: `next` 16.4.6, `server-only` 0.0.1. **Teaching versions**, not a claim they are the newest. Check the official guides if a command differs: https://nextjs.org/docs/app/getting-started/installation
- Time: 85-105 minutes. Folder `code101/react301/lesson07`. Next.js collects anonymous telemetry by default; `npx next telemetry disable` turns it off.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/react/301-super-hero-to-legendary/phase-2-performance-and-rendering/07-server-rendering-and-server-components/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- No `package-lock.json` is supplied; `npm install` creates it. Tests are not part of this track.

## Steps

### Step 1. The vocabulary
| Term | Meaning | Where it runs |
|---|---|---|
| **CSR** (client-side rendering) | The browser downloads a bundle and builds the page | Browser |
| **SSR** (server-side rendering) | The server renders your components to HTML per request; the browser shows it, then **hydrates** | Server, then browser |
| **SSG** (static generation) | Same, but HTML is made at build time | Build machine |
| **Streaming** | The server sends HTML in pieces as parts become ready (`Suspense` marks the pieces) | Server |
| **Hydration** | React attaches event handlers to the HTML and checks that its own output matches it | Browser |
| **Server Component** | A component that runs only on the server; its code never ships; it can read data directly and be `async` | Server only |
| **Client Component** | A module marked `'use client'`; rendered on the server for the first HTML **and** in the browser | Both |
| **Server Function / Server Action** | An async function marked `'use server'` that the browser can call through a network request | Server only |

**The misconception to correct first:** Server Components are **not** SSR. SSR renders client components to HTML once so the first paint is early; the same components then run again in the browser. Server Components are never sent to the browser as code; the browser receives their **output** in a serialized format (the RSC payload). You can use SSR without Server Components (React Router framework mode, Remix style, your own Express server) and Server Components with or without SSR of the client parts.

### Step 2. Choose a framework (ADR first)
| Option | SSR | RSC | Note (read on 2026-12-01) |
|---|---|---|---|
| **Next.js (App Router)** | Yes | Yes, the default model: layouts and pages are Server Components | Largest ecosystem; own build pipeline (Turbopack default in 16); runs on a Node server, containers, or platforms |
| **React Router framework mode** | Yes (stable) | **Experimental**: its documentation says RSC support "is experimental and subject to breaking changes in minor/patch releases" | The same router as the capstone; the natural next step for SSR without RSC |
| Vite SSR by hand (or `@vitejs/plugin-rsc`) | You build it | Experimental plugin | Maximum control, you own routing, bundling and security |
| Other frameworks (for example Waku, TanStack Start) | Varies | Varies | Evaluate maturity, security response and support |

| | |
|---|---|
| **Context** | Public pages need fast first paint and indexing; the team uses React 19 and the capstone's React Router. |
| **Decision** | For the part of the product that needs Server Components, use Next.js now because RSC is stable there; keep the authenticated SPA (capstone) on React Router; if only SSR is needed, prefer React Router framework mode because it adds no RSC model. Re-evaluate when React Router marks RSC stable. |
| **Consequences** | Two build systems if you run both; shared design tokens and API client (lessons 02, 201.04) are what keep them consistent. A server is now part of your threat model (lesson 09). |

### Step 3. Folders and project files
Windows PowerShell:
```powershell
New-Item -ItemType Directory -Force "$HOME/code101/react301/lesson07/app/_components", "$HOME/code101/react301/lesson07/lib"
Set-Location "$HOME/code101/react301/lesson07"
```
macOS/Linux:
```bash
mkdir -p "$HOME/code101/react301/lesson07/app/_components" "$HOME/code101/react301/lesson07/lib"
cd "$HOME/code101/react301/lesson07"
```
A folder that starts with an underscore (`_components`) is a **private folder** in the App Router: it is never a URL.

**File: `package.json`**
```json
{
  "name": "ssr-lab",
  "private": true,
  "version": "1.0.0",
  "scripts": {
    "dev": "next dev",
    "build": "next build",
    "start": "next start"
  },
  "dependencies": {
    "next": "16.4.6",
    "react": "19.3.1",
    "react-dom": "19.3.1",
    "server-only": "0.0.1"
  },
  "devDependencies": {
    "@types/node": "26.6.6",
    "@types/react": "19.3.0",
    "@types/react-dom": "19.3.0",
    "typescript": "5.9.3"
  }
}
```
`next dev` and `next build` use Turbopack by default in Next.js 16 (per its installation guide). `server-only` is a tiny package that makes a **build error** if a client module imports a file that imports it.

Run `npm install`. **Security note:** React Server Components had a critical vulnerability in late 2025 (CVE-2025-55182, an unauthenticated remote code execution in how Server Function payloads are decoded; the React blog "Critical Security Vulnerability in React Server Components", 2025-12-03). Fixes were released for React and for Next.js release lines. Always run a version at or above the patched ones, subscribe to the framework's security advisories and treat updates of RSC packages as urgent (lesson 10).

**File: `.gitignore`**
```text
node_modules
.next
out
next-env.d.ts
.env
.env*.local
*.log
*.tsbuildinfo
```

**File: `next.config.ts`**
```typescript
import type { NextConfig } from 'next';

const config: NextConfig = {
  reactStrictMode: true,
  poweredByHeader: false,
};

export default config;
```
`poweredByHeader: false` removes the `X-Powered-By: Next.js` response header (a small step against fingerprinting; it is not a security control on its own).

**File: `tsconfig.json`**
```json
{
  "compilerOptions": {
    "target": "ES2017",
    "lib": ["dom", "dom.iterable", "esnext"],
    "allowJs": true,
    "skipLibCheck": true,
    "strict": true,
    "noEmit": true,
    "esModuleInterop": true,
    "module": "esnext",
    "moduleResolution": "bundler",
    "resolveJsonModule": true,
    "isolatedModules": true,
    "jsx": "react-jsx",
    "incremental": true,
    "plugins": [{ "name": "next" }],
    "paths": { "@/*": ["./*"] }
  },
  "include": ["next-env.d.ts", "**/*.ts", "**/*.tsx", ".next/types/**/*.ts", ".next/dev/types/**/*.ts"],
  "exclude": ["node_modules"]
}
```
This is the shape Next.js generates for a TypeScript project. **Next.js may rewrite this file** the first time you run `next dev` or `next build` (it also creates `next-env.d.ts`); accept its changes. `"@/*": ["./*"]` makes `@/lib/store` mean `lib/store` at the project root.

### Step 4. Server-only code
**File: `lib/store.ts`**
```typescript
import 'server-only';

export type Task = { id: number; title: string };

type Store = { tasks: Task[]; nextId: number };

// Kept on globalThis so the development server's hot reload does not reset the data.
const holder = globalThis as typeof globalThis & { __taskStore?: Store };
const store: Store = (holder.__taskStore ??= {
  tasks: [
    { id: 1, title: 'Read the Server Components documentation' },
    { id: 2, title: 'Check the audit log' },
  ],
  nextId: 3,
});

export async function listTasks(): Promise<Task[]> {
  return [...store.tasks];
}

export async function countTasks(): Promise<number> {
  return store.tasks.length;
}

export async function insertTask(title: string): Promise<Task> {
  const task = { id: store.nextId, title };
  store.nextId += 1;
  store.tasks.push(task);
  return task;
}
```
This stands in for a database. `import 'server-only'` is the guard: if a Client Component ever imports this module (directly or through other files), the build fails instead of shipping the data layer and its secrets to the browser. The functions are `async` because real data access is; Server Components can `await` them directly. In-memory data is shared by all users of this process and lost on restart: it is a teaching device, not a design.

**File: `lib/auth.ts`**
```typescript
import 'server-only';

// Teaching stub. A real app reads the session cookie or token here and throws when there is none.
export async function requireUser(): Promise<{ id: string }> {
  return { id: 'demo-user' };
}
```
Remember: this stub **always lets everyone in**. It exists to show where the check goes (next step).

**File: `app/actions.ts`**
```typescript
'use server';

import { revalidatePath } from 'next/cache';
import { requireUser } from '@/lib/auth';
import { insertTask } from '@/lib/store';

export type AddTaskState = { message: string; ok: boolean };

export async function addTask(_previous: AddTaskState, formData: FormData): Promise<AddTaskState> {
  await requireUser();

  const raw = formData.get('title');
  const title = typeof raw === 'string' ? raw.trim() : '';
  if (title === '' || title.length > 80) {
    return { message: 'Enter a title of 1 to 80 characters.', ok: false };
  }

  await insertTask(title);
  revalidatePath('/');
  return { message: `Added: ${title}`, ok: true };
}
```
`'use server'` at the top of the file marks every export as a Server Function. **A Server Function is a public HTTP endpoint.** The Next.js documentation warns that it can be reached by a direct POST request, not only through your form, so each one must (1) check authentication and authorization (`requireUser()` at the top), (2) validate every input (`FormData` values are `FormDataEntryValue`, a string or a file, so check the type; trim; limit length), and (3) return only what the caller may see. The first parameter `_previous` is the previous state that `useActionState` passes in. `revalidatePath('/')` tells Next.js that the page `/` is out of date so the list refreshes. Next.js also compares the `Origin` header of a Server Action request with the host as a basic defence against cross-site requests, but that is not authentication: a script on your own origin, or any non-browser client, can still call it.

### Step 5. The page, the client parts and the streamed part
**File: `app/layout.tsx`**
```tsx
import type { Metadata } from 'next';
import type { ReactNode } from 'react';
import './globals.css';

export const metadata: Metadata = {
  title: 'SSR lab',
  description: 'Server rendering, hydration and Server Components',
};

export default function RootLayout({ children }: { children: ReactNode }) {
  return (
    <html lang="en">
      <body>{children}</body>
    </html>
  );
}
```
The root layout is required and must contain `<html>` and `<body>`. It is a Server Component: no state, no handlers.

**File: `app/globals.css`**
```css
:root {
  color-scheme: light dark;
  font-family: system-ui, sans-serif;
}

main {
  max-width: 40rem;
  margin: 0 auto;
  padding: 1rem;
}

input,
button {
  font: inherit;
  padding: 0.4rem 0.8rem;
}

:focus-visible {
  outline: 3px solid light-dark(#0759aa, #8ec5ff);
  outline-offset: 2px;
}
```

**Predict before you run:** in the browser's "view source" of the finished page, will the task titles be visible as text in the HTML? Will the text of `lib/store.ts` be in any JavaScript file the browser downloads? Write down both answers.

**File: `app/page.tsx`**
```tsx
import { connection } from 'next/server';
import { Suspense } from 'react';
import { listTasks } from '@/lib/store';
import { AddTaskForm } from './_components/AddTaskForm';
import { Clock } from './_components/Clock';
import { Stats } from './_components/Stats';

export default async function Page() {
  await connection();
  const tasks = await listTasks();

  return (
    <main>
      <h1>SSR lab</h1>
      <p>This text was rendered on the server at {new Date().toISOString()}.</p>
      <h2>Tasks</h2>
      <ul>
        {tasks.map((task) => (
          <li key={task.id}>{task.title}</li>
        ))}
      </ul>
      <AddTaskForm />
      <Clock />
      <Suspense fallback={<p>Loading stats...</p>}>
        <Stats />
      </Suspense>
    </main>
  );
}
```
The page is an **`async` function component**: it awaits data directly, with no `useEffect`, no loading state and no API route. `await connection()` tells Next.js "render this on each request, not at build time" (otherwise a page without request-dependent input could be generated once at build). The `Suspense` boundary lets the server send the rest of the page first and stream `Stats` when it is ready.

**Caching in this lesson.** Read the defaults of your Next.js version before you rely on them. This project does **not** set `cacheComponents` in `next.config.ts`, so it uses the "previous" caching model: a route with no request-time input is prerendered at build time and served as static HTML (that is why `connection()` is there), and `fetch` responses and `GET` route handlers are not cached unless you ask. The current Next.js documentation says new apps made with `create-next-app` have Cache Components switched on (`cacheComponents: true`, the `'use cache'` directive); with it on, reading the clock or other request-time data in the page body must happen inside a `Suspense` boundary, so this lesson's `page.tsx` would need to be reshaped. Our data comes from an in-memory store, not from `fetch`, so nothing here is cached by a framework cache.

**File: `app/_components/Stats.tsx`**
```tsx
import { countTasks } from '@/lib/store';

function sleep(milliseconds: number): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve, milliseconds));
}

export async function Stats() {
  await sleep(1500);
  const total = await countTasks();
  return <p>Tasks stored on the server: {total}</p>;
}
```
Another Server Component with an artificial delay of 1.5 seconds standing in for a slow query. It has no `'use client'`, so it is a Server Component by default.

**File: `app/_components/AddTaskForm.tsx`**
```tsx
'use client';

import { useActionState } from 'react';
import { addTask, type AddTaskState } from '../actions';

const initialState: AddTaskState = { message: '', ok: true };

export function AddTaskForm() {
  const [state, action, pending] = useActionState(addTask, initialState);

  return (
    <form action={action}>
      <label htmlFor="title">New task</label>{' '}
      <input id="title" name="title" maxLength={80} required />{' '}
      <button type="submit" disabled={pending}>
        {pending ? 'Adding...' : 'Add task'}
      </button>
      <p role="status">{state.message}</p>
    </form>
  );
}
```
`'use client'` makes this module (and what it imports) part of the browser bundle. `useActionState(action, initialState)` returns the latest state, a wrapped action for `<form action>`, and a `pending` flag. The client **imports** `addTask` but receives only a reference to it: the server code stays on the server and the browser POSTs to it. `maxLength` and `required` help users; they do **not** protect the server, which validates again.

**File: `app/_components/Clock.tsx`**
```tsx
'use client';

import { useEffect, useState } from 'react';

export function Clock() {
  const [now, setNow] = useState<string | null>(null);

  // The time is only known in the browser, so it is set after hydration.
  useEffect(() => {
    setNow(new Date().toLocaleTimeString());
  }, []);

  return <p>Browser time: {now ?? 'loading...'}</p>;
}
```
A Client Component is rendered **twice at first load**: once on the server (to make HTML) and once in the browser (hydration). The two results must match. The clock cannot match (the server and the browser do not have the same time or locale), so the first render prints a placeholder and the effect, which only runs in the browser, sets the real value.

### Step 6. Run it
```powershell
npm run dev
```
Expected (typical, not yet run): the terminal shows the Next.js version and `http://localhost:3000`. The first run may rewrite `tsconfig.json` and create `next-env.d.ts`. Open `http://localhost:3000/`:
- heading "SSR lab", the line "This text was rendered on the server at 2026-..." with an ISO timestamp, a list with "Read the Server Components documentation" and "Check the audit log";
- a form "New task" with an "Add task" button;
- "Browser time: loading..." that becomes a time right away;
- "Loading stats..." for about a second and a half, then "Tasks stored on the server: 2".

### Step 7. Look at what the server sent
Choose "View page source" in the browser (not the DevTools Elements tab, which shows the live DOM). Expected: the task titles appear as **text in the HTML** (that is SSR output); the "Browser time: loading..." paragraph is there too; and near the end you find `<script>` tags that push strings into a global array (typical: `self.__next_f.push(...)`): that is the **RSC payload**, the serialized output of the Server Components plus references to client code. Answer to the prediction: yes for the titles; no for `lib/store.ts`.

Prove the second claim. Stop the server, then:
```powershell
npm run build
```
Expected output (typical, not yet run): `next build` compiles, type-checks and prints a route table where `/` is marked dynamic (it was rendered on demand because of `await connection()`). Then search the **browser** files for text that exists only in `lib/store.ts`.

Windows PowerShell:
```powershell
Get-ChildItem .next/static -Recurse -File | Select-String -Pattern "Check the audit log" -SimpleMatch
```
macOS/Linux:
```bash
grep -r "Check the audit log" .next/static
```
Expected: no match. The string lives only in server files (`.next/server`), never in `.next/static`, which is what browsers can download.

### Step 8. A Server Action
```powershell
npm run start
```
(`next start` serves the production build on port 3000; stop it with Ctrl+C when done.) In the page: click "Add task" with an empty box. The browser's `required` stops it. Remove the `required` attribute in DevTools, click again: the message "Enter a title of 1 to 80 characters." appears. That message came from the **server's** validation. Now type "Write the ADR" and press the button: the status line says "Added: Write the ADR", the list shows three tasks, and after the stats delay it says 3. The title box is empty again afterwards, because React resets an uncontrolled form after its action finishes (this also happens after a failed validation, so a real form would return the typed value in its state to refill the field).

### Step 9. A hydration mismatch on purpose
Overlay `exercise/starter/app/_components/Clock.tsx` (it prints `new Date().toLocaleTimeString()` directly) and run `npm run dev`. Open the page with the browser console visible. Expected (typical; not yet run): a console error such as "Hydration failed because the server rendered text didn't match the client" (the exact wording belongs to React and Next.js; the point is that text rendered at two times differs). The mismatch only appears when the server's text differs from the browser's text, which is very likely (the clock moved on, the time zone or locale may differ) but not guaranteed; reload once or twice if the console stays quiet. Restore the Step 5 file to fix it.

## How it works
1. The request reaches the server. React renders the **Server Components** (`Page`, `Stats`) to an internal tree. `Page` awaits `listTasks()`; `Stats` awaits a timer.
2. For the Client Components (`AddTaskForm`, `Clock`) the server creates a **reference** (module id, export name) and renders them once to HTML so the first paint has content.
3. Because `Stats` is inside `Suspense`, the server sends everything else first, then the finished `Stats` part with a small script that swaps it in (streaming).
4. In the browser React reads the RSC payload, builds the same tree, downloads only the client modules, and **hydrates**: it reuses the HTML and attaches handlers. If its own render differs from the HTML, it warns (or, in some cases, throws the HTML away and renders again).
5. A Server Action call is an HTTP POST. The server runs the function, sends back the new state and, because of `revalidatePath`, a fresh render of the page.

What crosses the boundary must be **serializable**: strings, numbers, plain objects, arrays, dates, promises, Server Functions. A function from a client component cannot be passed to a Server Component, and a class instance cannot cross either way. `'use client'` marks the **edge of the browser's module graph**, not "a client component": everything that module imports ships to the browser.

## When not to use this
- An authenticated tool behind a login where no one needs indexing and the first paint is not a business goal: the SPA of the capstone is simpler and cheaper to run.
- A team that cannot run, patch and monitor a Node server (or does not want the security duty it brings).
- Pages whose content is almost entirely interactive: you ship the same JavaScript plus a server.
- If a static export with client-side fetching meets the performance target, choose it.

## Failure modes to review
| Failure | What it looks like | Mitigation |
|---|---|---|
| Hydration mismatch | Console warning, flicker, lost input | No `Date.now()`, `Math.random()`, `window` checks or locale formatting in the first render of a client component; set them in an effect; same markup server and client |
| Server waterfalls | `await a(); await b();` in sequence | Start independent requests together (`Promise.all`) or give each its own `Suspense` |
| `'use client'` too high | A layout marked client moves its whole subtree to the browser | Mark the smallest interactive leaf as client |
| Secrets in props | A token passed from a Server Component to a Client Component is visible to the user | Pass only what the browser may see; use `server-only` modules for secrets |
| Server Function without authorization | Anyone can POST to it | `requireUser()` and ownership checks in **every** function; validate input |
| In-memory state on a server | Data differs between instances and disappears on restart | Real database or cache (this lesson's store is a toy) |
| Cache confusion | Users see stale or each other's data | Know what your framework caches by default and for whom; this lesson avoids the question with `connection()` and an in-memory store, so read the caching guide before you add `fetch`, `'use cache'` or per-user data |
| Framework lock-in and cadence | Frequent majors and security patches | Pin, read advisories, schedule upgrade time (lesson 10) |
| RSC protocol vulnerabilities | A critical flaw in server decoding (CVE-2025-55182) | Patch immediately; a WAF rule is a mitigation, not a fix |

## Measurements to take (do not invent numbers)
- Time to first byte, First Contentful Paint and Largest Contentful Paint for the SSR page versus a client-rendered equivalent, from the same device and network profile (DevTools Performance, then lesson 08 in the field).
- Bytes of JavaScript downloaded for `/` (Network tab, "JS" filter) with the client form only versus a version where everything is a Client Component.
- Server cost: CPU and memory per request under a load you can reproduce, and the 95th percentile response time (measure with your own tools; none is bundled here).
- The number of hydration warnings in the console during a normal session (target: zero).

## Production checklist
- [ ] Framework and React versions are patched for all published RSC advisories; there is an alert for new ones.
- [ ] Every Server Function authenticates, authorizes and validates; none relies on the form's HTML attributes.
- [ ] Modules that touch the database, the file system or secrets import `server-only`.
- [ ] No secret, token or internal id is passed as a prop to a Client Component.
- [ ] Security headers and a CSP are set at the server or proxy (lesson 09 teaches the headers and the policy on a Vite server; in Next.js 16 a per-request nonce is added in `proxy.ts`, the file that was named `middleware.ts` before version 16, and needs dynamic rendering).
- [ ] The app runs as a non-root user in a container with a health endpoint, logs and metrics (lesson 08).
- [ ] You know which responses are cached, where (CDN, framework cache) and for whom.

## Try it
**Rung 1, guided.** Overlay `exercise/starter/app/_components/Clock.tsx`. Run `npm run dev`, find the hydration warning in the console (Step 9), then fix the component so the first render prints a placeholder and the browser sets the time afterwards. Goal: no hydration warning and the clock still shows the time.

No download? Replace the file of Step 5 with the starter, reproduce the warning, then restore the Step 5 version:
```tsx
'use client';

export function Clock() {
  // TODO 1: the server and the browser print different times, so hydration can fail.
  // Show the time only after hydration (state set in an effect) and print a placeholder first.
  return <p>Browser time: {new Date().toLocaleTimeString()}</p>;
}
```

**Rung 2, change.** Move the `Stats` delay out of the page's critical path differently: add a second `Suspense` section "Recent activity" with its own 3000 ms delay as a new Server Component. Does the first section appear when it is ready or only when both are? Then change the page so both sections start their (fake) work at the same time and explain what a waterfall would have cost.

**Rung 3, stretch (no single answer).** The `addTask` action returns the user's text in a message. Argue whether that is safe, how React escapes it, and what you would change if the message were inserted with `dangerouslySetInnerHTML` (lesson 09). Then design the authorization rule for "delete a task": who may call it, and how does the server know?

<details><summary>Solution (rung 1)</summary>

**File: `app/_components/Clock.tsx`**
```tsx
'use client';

import { useEffect, useState } from 'react';

export function Clock() {
  const [now, setNow] = useState<string | null>(null);

  // The time is only known in the browser, so it is set after hydration.
  useEffect(() => {
    setNow(new Date().toLocaleTimeString());
  }, []);

  return <p>Browser time: {now ?? 'loading...'}</p>;
}
```
The server and the browser both render "loading..." first, so hydration matches; the effect (which never runs on the server) then updates the text. A linter with the React Compiler rules may suggest alternatives for setting state in an effect (for example `useSyncExternalStore` for external values); for a one-time browser-only value this pattern is the documented fallback.
</details>

## Check yourself
1. Is a Server Component the same as SSR? <details><summary>Answer</summary>No. SSR renders (client) components to HTML on the server and they run again in the browser. A Server Component runs only on the server; its code is not sent.</details>
2. Predict: you import `lib/store.ts` from `AddTaskForm.tsx`. What happens? <details><summary>Answer</summary>The build fails because of `import 'server-only'` (typical message about importing server-only code into a Client Component).</details>
3. Why does `addTask` validate although the input has `required` and `maxLength`? <details><summary>Answer</summary>A Server Function is a public endpoint; requests can bypass the form entirely.</details>
4. What goes wrong with `new Date().toLocaleTimeString()` in a client component's first render? <details><summary>Answer</summary>The server and the browser produce different text, so hydration finds a mismatch.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| Typical: a Server Component error about using `useState` or `useEffect` in a Server Component | Missing `'use client'` at the top of a file that needs state | Add the directive to the smallest interactive file |
| Typical: error that a function cannot be passed from a Client Component to a Server Component (or the other way) | Non-serializable prop across the boundary | Pass data, or a Server Function, not a plain function |
| `Module not found: Can't resolve '@/lib/store'` | `paths` missing in `tsconfig.json` | Compare with Step 3 |
| Task list does not update after adding | `revalidatePath('/')` missing, or the page is cached | Check `actions.ts`; check `await connection()` in `page.tsx` |
| Port 3000 already in use | Another dev server is running | Stop it or run `npx next dev -p 3001` |
| `npm.ps1 cannot be loaded` (Windows) | Execution policy | Use `npm.cmd` |

## Best practice
Keep Server and Client boundaries small and explicit, treat every Server Function as a public endpoint, and keep framework and React packages patched. Source: Next.js documentation, Server and Client Components https://nextjs.org/docs/app/getting-started/server-and-client-components and Mutating Data https://nextjs.org/docs/app/getting-started/mutating-data

## Going further
- React: Server Components https://react.dev/reference/rsc/server-components and Server Functions https://react.dev/reference/rsc/server-functions
- React Router RSC (experimental): https://reactrouter.com/how-to/react-server-components
- The React Team's security post: https://react.dev/blog/2025/12/03/critical-security-vulnerability-in-react-server-components
- Lesson 08 measures this in the field; lesson 09 teaches CSP on a Vite server. For a Next.js app read its guide, which adds the nonce in `proxy.ts`: https://nextjs.org/docs/app/guides/content-security-policy

## Summary
- You distinguished CSR, SSR, streaming, hydration and Server Components, and chose a framework with an ADR.
- You built a Next.js app with a Server Component, a client form calling a Server Action, a streamed section and a `server-only` data layer.
- You caused and fixed a hydration mismatch and listed the security rules for Server Functions.

## Next lesson
08. Observability: error boundaries that report, Web Vitals measured in the field, and trace headers that tie a user's click to a server log line.

---
track: react
level: 301
phase: 1
phase_name: architecture-and-systems
lesson: "04"
title: "Micro-frontends with Module Federation"
time: "80-100 min"
prerequisites: [react.301.1.01, react.201.2.05]
versions: { node: "26.13.1", npm: "11.20.0", react: "19.3.1", vite: "8.3.8", typescript: "5.9.3", "@module-federation/vite": "1.25.1" }
verified: not yet run
source: source/react/301-super-hero-to-legendary/phase-1-architecture-and-systems/04-micro-frontends/
assets: []
---

# 04. Micro-frontends with Module Federation

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
- Explain what a micro-frontend is, which problem it solves (independent deployment by independent teams) and what it costs.
- Build a host and a remote with `@module-federation/vite`, share React as a singleton, and load the remote at run time.
- Make the host survive a remote that is down, slow or broken.
- Choose between Module Federation and four alternatives, and write the decision as an ADR.

## Recap
1. Lesson 01: what is the public API of a feature slice? <details><summary>Answer</summary>Its `index.ts`; everything else in the folder is private.</details>
2. 201.05: which kind of component catches an error thrown while a child renders? <details><summary>Answer</summary>An error boundary (a class component with `getDerivedStateFromError`).</details>

## Why it matters
Micro-frontends are an **organisational** tool wearing a technical coat. They answer: "team A must release its part of the page on Tuesday without waiting for team B". If one team owns the whole front end, they add moving parts for no benefit. If twelve teams share one repository and one release train, they can be the difference between shipping weekly and shipping quarterly. In both cases the decision has to be made on paper (an ADR) before it is made in code, because the price is paid in runtime coupling, duplicated dependencies, inconsistent UX, harder debugging and a larger attack surface.

## What you will build
Two Vite projects in one folder: `remote` (a tasks widget that exposes `./TaskWidget` and also runs standalone on port 5174) and `host` (a shell on port 5173 that loads the widget at run time, shows a loading text, and shows a message instead of a blank page when the remote fails).
```mermaid
flowchart LR
    Browser["Browser"] -->|"1. page"| Host["host: localhost:5173"]
    Browser -->|"2. remoteEntry.js and chunks (CORS: host origin only)"| Remote["remote: localhost:5174"]
    Host -. "shared singleton: react, react-dom" .- Remote
```

## Before you start
- Prerequisites: [lesson 01](01-feature-slices-and-boundaries.md), 201.05. Node 26.13.1, npm 11.20.0. Teaching versions read from the npm registry on 2026-12-01: `@module-federation/vite` 1.25.1 (its documentation lists Vite 5 to 8 as supported).
- Time: 80-100 minutes, two terminals. Folder `code101/react301/lesson04`.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/react/301-super-hero-to-legendary/phase-1-architecture-and-systems/04-micro-frontends/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- No `package-lock.json` is supplied; `npm install` creates one in each of the two projects.
- Tests are not part of this track; running the two apps together is the check.

## Steps

### Step 1. Decide whether you need it
| Option | Independent deploys | Runtime sharing | Main cost |
|---|---|---|---|
| **Route-level split** (several SPAs behind one reverse proxy, links between them) | Yes | None | Full page loads between areas; shared header must be duplicated or fetched |
| **Build-time packages** (workspaces, lesson 02) | No, one release | Perfect | Releases are coupled |
| **Module Federation** (this lesson) | Yes | Shared dependencies at run time | Version skew, runtime failures, more tooling |
| **iframes** | Yes | None | Weak accessibility, sizing and deep-link problems; strongest isolation |
| **Web components** as the contract | Yes | None needed (framework-neutral) | Weaker React integration (events, props as attributes) |
| **Server-side composition** (edge or server includes fragments) | Yes | None | New infrastructure |

**Rule of thumb for the ADR:** try the route-level split first. It is the only option with no new runtime code. Choose federation when you need to compose several teams' parts **inside one page** and release them independently.

### Step 2. Folders
Windows PowerShell:
```powershell
New-Item -ItemType Directory -Force "$HOME/code101/react301/lesson04/remote/src", "$HOME/code101/react301/lesson04/host/src"
Set-Location "$HOME/code101/react301/lesson04"
```
macOS/Linux:
```bash
mkdir -p "$HOME/code101/react301/lesson04/remote/src" "$HOME/code101/react301/lesson04/host/src"
cd "$HOME/code101/react301/lesson04"
```
Each project has its own `package.json`; there is no workspace. Files that are **identical to lesson 01 Step 3** (copy into **both** `remote/` and `host/`; nothing changes): `.gitignore`, `tsconfig.json`, `tsconfig.app.json`, `tsconfig.node.json` and `src/main.tsx`.

### Step 3. The remote: package and HTML
**File: `remote/package.json`**
```json
{
  "name": "tasks-remote",
  "private": true,
  "version": "1.0.0",
  "type": "module",
  "scripts": {
    "dev": "vite",
    "build": "tsc -b && vite build",
    "preview": "vite preview"
  },
  "dependencies": {
    "react": "19.3.1",
    "react-dom": "19.3.1"
  },
  "devDependencies": {
    "@module-federation/vite": "1.25.1",
    "@types/node": "26.6.6",
    "@types/react": "19.3.0",
    "@types/react-dom": "19.3.0",
    "@vitejs/plugin-react": "6.3.0",
    "typescript": "5.9.3",
    "vite": "8.3.8"
  }
}
```

**File: `remote/index.html`**
```html
<!doctype html>
<html lang="en">
  <head>
    <meta charset="UTF-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>Tasks remote (standalone)</title>
  </head>
  <body>
    <div id="root"></div>
    <script type="module" src="/src/main.tsx"></script>
  </body>
</html>
```

### Step 4. The remote: federation configuration
**File: `remote/vite.config.ts`**
```typescript
import { federation } from '@module-federation/vite';
import react from '@vitejs/plugin-react';
import { defineConfig } from 'vite';

const origin = 'http://localhost:5174';
const hostOrigin = 'http://localhost:5173';

export default defineConfig({
  base: origin,
  plugins: [
    react({ reactRefreshHost: hostOrigin }),
    federation({
      name: 'tasksRemote',
      filename: 'remoteEntry.js',
      exposes: { './TaskWidget': './src/TaskWidget.tsx' },
      shared: {
        react: { singleton: true },
        'react/': { singleton: true },
        'react-dom': { singleton: true },
        'react-dom/': { singleton: true },
      },
    }),
  ],
  server: {
    host: 'localhost',
    port: 5174,
    strictPort: true,
    origin,
    cors: { origin: hostOrigin },
  },
  preview: { host: 'localhost', port: 5174, strictPort: true, cors: { origin: hostOrigin } },
  build: { target: 'chrome89' },
});
```
Line by line:
- `base: origin`: asset URLs in the remote's build are **absolute**, pointing at the remote's own address. Without it, the host would try to load the remote's chunks from the host's origin and get 404 errors. (The plugin documentation uses the same pattern.)
- `reactRefreshHost`: in development, one hot-reload runtime must serve both apps; this tells the React plugin to take it from the host (documented in the `@vitejs/plugin-react` README for federation).
- `name`: the remote's identity, used by hosts. Keep it a valid JavaScript identifier.
- `filename: 'remoteEntry.js'`: the small manifest file the host fetches first.
- `exposes`: the **public API** of this micro-frontend, just like `index.ts` in lesson 01 and `exports` in lesson 02. Only `./TaskWidget` can be imported.
- `shared`: dependencies the host and the remote must use **one copy** of. `singleton: true` forces one instance even if versions differ. React must be a singleton: two copies break hooks. The entries with a trailing slash cover sub-paths such as `react/jsx-runtime`.
- `server.cors: { origin: hostOrigin }`: the host's page may fetch the remote's files; nobody else's page may. Do not use `cors: true` or `*` outside a throwaway demo.
- `build.target: 'chrome89'`: the plugin documentation sets this for builds because the runtime uses features that older targets do not support.

### Step 5. The remote: the widget
**File: `remote/src/TaskWidget.tsx`**
```tsx
import { useEffect, useState } from 'react';
import './task-widget.css';

export type TaskWidgetProps = {
  teamName: string;
  onCountChange?: (openCount: number) => void;
};

type Task = { id: number; title: string; done: boolean };

const initialTasks: Task[] = [
  { id: 1, title: 'Review the release plan', done: false },
  { id: 2, title: 'Update the runbook', done: false },
  { id: 3, title: 'Close last sprint', done: true },
];

export default function TaskWidget({ teamName, onCountChange }: TaskWidgetProps) {
  const [tasks, setTasks] = useState(initialTasks);
  const openCount = tasks.filter((task) => !task.done).length;

  useEffect(() => {
    onCountChange?.(openCount);
  }, [onCountChange, openCount]);

  function toggle(id: number) {
    setTasks((current) =>
      current.map((task) => (task.id === id ? { ...task, done: !task.done } : task)),
    );
  }

  return (
    <section className="tasks-widget" aria-label={`Tasks of ${teamName}`}>
      <h2>Tasks of {teamName}</h2>
      <ul>
        {tasks.map((task) => (
          <li key={task.id}>
            <label>
              <input type="checkbox" checked={task.done} onChange={() => toggle(task.id)} />{' '}
              {task.title}
            </label>
          </li>
        ))}
      </ul>
    </section>
  );
}
```
The component's **props are the contract** between the two teams: a `teamName` going in and an `onCountChange` callback coming out. Keep the contract small and serialisable; do not pass stores, router objects or React elements across the boundary.

**File: `remote/src/task-widget.css`**
```css
.tasks-widget {
  border: 1px solid #6b7785;
  border-radius: 0.5rem;
  padding: 0.5rem 1rem;
}

.tasks-widget ul {
  list-style: none;
  padding: 0;
}

.tasks-widget li {
  margin: 0.4rem 0;
}
```
Every selector starts with `.tasks-widget`: the plugin adds a CSS file imported by an exposed module to the host's `<head>`, where it would style the host's elements as well. A prefix per micro-frontend is the minimum protection (shadow DOM or CSS modules are stronger).

**File: `remote/src/App.tsx`**
```tsx
import TaskWidget from './TaskWidget';

export default function App() {
  return (
    <main>
      <h1>Tasks remote, standalone</h1>
      <TaskWidget teamName="Standalone" />
    </main>
  );
}
```

**File: `remote/src/styles.css`**
```css
:root {
  color-scheme: light dark;
  font-family: system-ui, sans-serif;
}

main {
  max-width: 36rem;
  margin: 0 auto;
  padding: 1rem;
}

:focus-visible {
  outline: 3px solid light-dark(#0759aa, #8ec5ff);
  outline-offset: 2px;
}
```
Run `npm install` in `remote`.

### Step 6. The host
**File: `host/package.json`**
```json
{
  "name": "shell-host",
  "private": true,
  "version": "1.0.0",
  "type": "module",
  "scripts": {
    "dev": "vite",
    "build": "tsc -b && vite build",
    "preview": "vite preview"
  },
  "dependencies": {
    "react": "19.3.1",
    "react-dom": "19.3.1"
  },
  "devDependencies": {
    "@module-federation/vite": "1.25.1",
    "@types/node": "26.6.6",
    "@types/react": "19.3.0",
    "@types/react-dom": "19.3.0",
    "@vitejs/plugin-react": "6.3.0",
    "typescript": "5.9.3",
    "vite": "8.3.8"
  }
}
```

**File: `host/index.html`**
```html
<!doctype html>
<html lang="en">
  <head>
    <meta charset="UTF-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>Shell host</title>
  </head>
  <body>
    <div id="root"></div>
    <script type="module" src="/src/main.tsx"></script>
  </body>
</html>
```

**File: `host/vite.config.ts`**
```typescript
import { federation } from '@module-federation/vite';
import react from '@vitejs/plugin-react';
import { defineConfig } from 'vite';

export default defineConfig({
  plugins: [
    react(),
    federation({
      name: 'shellHost',
      remotes: {
        tasksRemote: {
          type: 'module',
          name: 'tasksRemote',
          entry: 'http://localhost:5174/remoteEntry.js',
        },
      },
      shared: {
        react: { singleton: true },
        'react/': { singleton: true },
        'react-dom': { singleton: true },
        'react-dom/': { singleton: true },
      },
    }),
  ],
  server: { host: 'localhost', port: 5173, strictPort: true, origin: 'http://localhost:5173' },
  build: { target: 'chrome89' },
});
```
`remotes` maps a local alias (`tasksRemote`) to where the remote's entry file lives. `type: 'module'` says the remote is an ES module build (the plugin documentation warns that an object without a `type` falls back to the older `var` format). `server.origin` makes the URLs of the dev server's generated modules absolute, as the plugin documentation shows for both host and remote. The entry URL is **baked into the host build** here. Real systems usually resolve it at run time (a configuration file or the Module Federation runtime API) so a remote can move without rebuilding the host; that is a separate decision (see ADR).

**File: `host/src/remotes.d.ts`**
```typescript
declare module 'tasksRemote/TaskWidget' {
  import type { ComponentType } from 'react';

  const TaskWidget: ComponentType<{
    teamName: string;
    onCountChange?: (openCount: number) => void;
  }>;
  export default TaskWidget;
}
```
TypeScript cannot see across a run-time boundary, so the host **declares** what it expects. This is the contract written twice: if the remote changes its props, the host's type still compiles and fails at run time. Contract tests or generated types (the plugin can download remote types) reduce this risk.

**File: `host/src/RemoteBoundary.tsx`**
```tsx
import { Component, type ErrorInfo, type ReactNode } from 'react';

type RemoteBoundaryProps = { name: string; children: ReactNode };
type RemoteBoundaryState = { failed: boolean };

export class RemoteBoundary extends Component<RemoteBoundaryProps, RemoteBoundaryState> {
  state: RemoteBoundaryState = { failed: false };

  static getDerivedStateFromError(): RemoteBoundaryState {
    return { failed: true };
  }

  componentDidCatch(error: Error, info: ErrorInfo) {
    console.error(`Remote "${this.props.name}" failed`, error, info.componentStack);
  }

  render() {
    if (this.state.failed) {
      return (
        <p role="alert">
          The {this.props.name} part is not available right now. The rest of the page still works.
        </p>
      );
    }
    return this.props.children;
  }
}
```
**Predict before you run:** if the remote server is not running and you open the host, what happens without this component? Write it down. (Answer in Step 8.)

**File: `host/src/App.tsx`**
```tsx
import { lazy, Suspense, useState } from 'react';
import { RemoteBoundary } from './RemoteBoundary';

const TaskWidget = lazy(() => import('tasksRemote/TaskWidget'));

export default function App() {
  const [openCount, setOpenCount] = useState(0);

  return (
    <main>
      <h1>Shell host</h1>
      <p>Open tasks reported by the remote: {openCount}</p>
      <RemoteBoundary name="tasks">
        <Suspense fallback={<p>Loading tasks...</p>}>
          <TaskWidget teamName="Platform" onCountChange={setOpenCount} />
        </Suspense>
      </RemoteBoundary>
    </main>
  );
}
```
`import('tasksRemote/TaskWidget')` looks like a normal dynamic import; the plugin turns it into "fetch `remoteEntry.js`, then the chunk". `lazy` plus `Suspense` shows the fallback while it loads (201.08); the boundary catches a failure.

**File: `host/src/styles.css`**
```css
:root {
  color-scheme: light dark;
  font-family: system-ui, sans-serif;
}

main {
  max-width: 36rem;
  margin: 0 auto;
  padding: 1rem;
}

:focus-visible {
  outline: 3px solid light-dark(#0759aa, #8ec5ff);
  outline-offset: 2px;
}
```
Run `npm install` in `host`.

### Step 7. Run both
Terminal 1, folder `lesson04/remote`:
```powershell
npm run dev
```
Expected result: Vite prints a ready banner with `http://localhost:5174/` (typical). Open it: "Tasks remote, standalone" with the widget "Tasks of Standalone" and three checkboxes (two unchecked, "Close last sprint" checked). Also open `http://localhost:5174/remoteEntry.js`: typically the browser shows JavaScript text (the dev server generates this file).

Terminal 2, folder `lesson04/host`:
```powershell
npm run dev
```
Open `http://localhost:5173/`. Expected: heading "Shell host"; for a moment "Loading tasks..."; then the widget "Tasks of Platform" with the same three tasks, and the paragraph "Open tasks reported by the remote: 2". Tick "Review the release plan": the paragraph says 1. The host never contained the widget's source code: open the browser's Network tab and find `remoteEntry.js` loaded from port 5174.

### Step 8. Break it on purpose
Stop the remote (Ctrl+C in terminal 1) and reload `http://localhost:5173/`. Expected: "Loading tasks...", then the line "The tasks part is not available right now. The rest of the page still works." (with `role="alert"`, so a screen reader announces it) and a console error starting `Remote "tasks" failed` with the underlying fetch error (typical text: `Failed to fetch dynamically imported module`, or a Module Federation runtime error code; not yet run). The heading and the counter still render.

Answer to the prediction: without the boundary, the error escapes to the root and React unmounts the whole tree: a blank page. One broken remote must not take down the shell.

The boundary has no "Try again" button on purpose: `lazy` remembers a rejected import, so re-rendering the same `TaskWidget` would fail again without a new request. A real retry needs a new `lazy(...)` call (for example created on a button click and stored in state) or a page reload; try it as an extra after the exercise.

## How it works
At build time the plugin turns the remote's `exposes` into a small entry file (`remoteEntry.js`) that lists exposed modules and their chunks and the shared dependencies. At run time the host's plugin runtime loads that entry, negotiates the **share scope** (which copy of React wins; a singleton means the first registered copy), then loads the chunk of the exposed module. The "micro-frontend" is therefore a file on another server that **runs inside your page with all its privileges**.

The misconception to correct: "micro-frontends isolate teams from each other's failures". They isolate **deployments**, not **runtimes**. A remote can throw, leak memory, block the main thread, add global CSS or read the host's cookies and storage. Isolation needs explicit work (boundaries, CSS scoping, a content security policy, performance budgets per remote).

## Decision record (ADR)
| | |
|---|---|
| **Context** | Three teams own the tasks, reports and settings areas of one product. They want independent release trains. |
| **Options** | (A) one app, one release; (B) route-level split behind a reverse proxy; (C) Module Federation; (D) iframes; (E) web components. |
| **Decision** | B for areas on different routes; C only for a widget that must appear inside another team's page (this lesson's tasks widget). Remote entry URLs come from run-time configuration, not from the host build. |
| **Consequences** | Each remote needs its own error boundary, size budget, owner and monitoring (lesson 08). Shared libraries (React) are a **contract**: upgrades are coordinated (lesson 10). The security review treats a remote like first-party code from a second deployment (lesson 09). |

## When not to use this
- One team, one release: you add failure modes and gain nothing.
- Shared state is the main thing the parts exchange: you would rebuild a distributed monolith.
- You cannot afford a shared design system and a version policy for shared libraries: the product will look and behave like a patchwork.
- Strong consistency of the page matters more than independent releases (checkout, payment pages).

## Failure modes to review
| Failure | What it looks like | Mitigation |
|---|---|---|
| Remote down or slow | Blank area or hung spinner | Error boundary, a timeout, a fallback (this lesson), monitoring of remote availability |
| Version skew in shared libraries | "Invalid hook call", or a remote built for React 18 loaded into React 19 | Singleton, `requiredVersion`, a compatibility matrix tested before release, upgrade policy |
| Contract drift | Remote renames a prop; host compiles, breaks at run time | Versioned contract, contract tests or generated types, deploy remote changes behind compatible props |
| Global CSS leaks | Host buttons change look after the remote loads | Prefixes, CSS modules or shadow DOM |
| Slow page | Waterfall: host, `remoteEntry.js`, chunk, then data | Preload the entry, measure per remote (lesson 06, lesson 08) |
| Supply chain and trust | A compromised remote deployment runs in every host page | Restrict origins with CSP `script-src`, limit who can deploy a remote, review remote changes like first-party code (lesson 09); there is no integrity hash for a dynamic remote entry |
| CORS opened too wide | `Access-Control-Allow-Origin: *` on a remote that also serves private data | Allow only the host origins |

## Measurements to take (do not invent numbers)
- Bytes of JavaScript downloaded by the host with and without the remote (Network tab, transferred size), and the time from navigation to the remote's first render (Performance panel).
- Number of shared packages that fall back to a second copy (check in the Network tab whether two React chunks load).
- Lead time of a change in the remote (commit to production) versus before the split, and the number of cross-team coordination meetings per release.
- Remote availability and error rate once reporting exists (lesson 08).

## Production checklist
- [ ] ADR written, with the trigger for going back to a monolith.
- [ ] Every remote is behind an error boundary and a fallback with an accessible message.
- [ ] Shared singletons and their version ranges are documented; CI builds host and remotes together before a release.
- [ ] Remote entry URLs are configuration, and `Content-Security-Policy` lists exactly those origins.
- [ ] CORS on remotes lists host origins only.
- [ ] CSS is scoped; accessibility is checked on the composed page, not per part (lesson 03).

## Try it
**Rung 1, guided.** Overlay `exercise/starter/host/src/App.tsx` onto the host. It loads the widget without a boundary and without `Suspense`. Do `TODO 1` and `TODO 2`. Test it: with the remote running the page must look as in Step 7; with the remote stopped it must show the message of Step 8 and **not** a blank page. Goal: both situations behave correctly.

No download? Take the Step 6 `App.tsx`, delete the `RemoteBoundary` import, the `Suspense` import and the two wrapper elements, then restore them without looking.

**Rung 2, change.** Expose a second module `./TeamBadge` from the remote (a small component that shows a team name), declare it in `host/src/remotes.d.ts`, and use it in the host. Which two files change in the remote, and which two in the host?

**Rung 3, stretch (no single answer).** The widget needs the signed-in user. Compare three designs: (a) the host passes the user as a prop, (b) the remote reads a token from storage, (c) both talk to a shared module. Which one lets you replace the identity provider without touching the remote? Write the contract as a TypeScript type and list who owns it.

<details><summary>Solution (rung 1)</summary>

**File: `host/src/App.tsx`**
```tsx
import { lazy, Suspense, useState } from 'react';
import { RemoteBoundary } from './RemoteBoundary';

const TaskWidget = lazy(() => import('tasksRemote/TaskWidget'));

export default function App() {
  const [openCount, setOpenCount] = useState(0);

  return (
    <main>
      <h1>Shell host</h1>
      <p>Open tasks reported by the remote: {openCount}</p>
      <RemoteBoundary name="tasks">
        <Suspense fallback={<p>Loading tasks...</p>}>
          <TaskWidget teamName="Platform" onCountChange={setOpenCount} />
        </Suspense>
      </RemoteBoundary>
    </main>
  );
}
```
The `RemoteBoundary` wraps the `Suspense` element (and so the lazy component): `Suspense` alone only handles waiting, not failure, so the error from a failed import has to reach a boundary above it.
</details>

The starter file for reference:

**File: `host/src/App.tsx`** (starter)
```tsx
import { lazy, useState } from 'react';

// TODO 1: import RemoteBoundary from './RemoteBoundary' and Suspense from 'react'.
const TaskWidget = lazy(() => import('tasksRemote/TaskWidget'));

export default function App() {
  const [openCount, setOpenCount] = useState(0);

  return (
    <main>
      <h1>Shell host</h1>
      <p>Open tasks reported by the remote: {openCount}</p>
      {/* TODO 2: wrap the widget in RemoteBoundary (name "tasks") and in Suspense with a loading text. */}
      <TaskWidget teamName="Platform" onCountChange={setOpenCount} />
    </main>
  );
}
```

## Check yourself
1. What does `singleton: true` guarantee, and why does React need it? <details><summary>Answer</summary>One instance of the package is used by host and remote; two React copies break hooks and context.</details>
2. Predict: the remote changes the prop `teamName` to `team`. What do the host's TypeScript build and the page do? <details><summary>Answer</summary>The host still compiles (its hand-written declaration is unchanged); at run time the widget shows no team name. Contract drift is a run-time failure.</details>
3. Why is `base: origin` set in the remote? <details><summary>Answer</summary>So asset URLs are absolute and point at the remote's server, not at whichever origin loads the remote.</details>
4. Name two things an error boundary does not protect against. <details><summary>Answer</summary>Errors in event handlers and asynchronous code, and a remote that blocks the main thread or leaks CSS.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| Typical message: `Failed to fetch dynamically imported module` | The remote server is not running, or the entry URL is wrong | Start the remote first; compare `entry` with the remote's address |
| A CORS error in the browser console | `server.cors` does not list the host's origin (for example you opened `127.0.0.1` instead of `localhost`) | Use `localhost`; keep the origin in `cors` identical to the host's address |
| `Invalid hook call` | React is not shared as a singleton, or two versions load | Check both `shared` blocks and `npm ls react` in both projects |
| Typical TypeScript message: cannot find module `tasksRemote/TaskWidget` | `remotes.d.ts` is missing or not under `src` | Create it exactly as in Step 6 |
| The host styles change after the widget loads | Unscoped CSS in the remote | Prefix selectors |
| `npm.ps1 cannot be loaded` (Windows) | Execution policy | Use `npm.cmd` |

## Best practice
Treat every remote as an external dependency that can fail: wrap it, time-box it, scope its styles and list its origin in your security policy. Source: Module Federation documentation, Vite integration https://module-federation.io/integrations/build-tool/vite

## Going further
- Compare with Martin Fowler's article "Micro Frontends" for the architectural options: https://martinfowler.com/articles/micro-frontends.html
- Production: read about manifest-based remotes (`mf-manifest.json`), the run-time API and server-side rendering support in the Module Federation documentation.
- Capstone connection: none yet; the React and Angular capstones are single applications on purpose.

## Summary
- You compared six ways to split a front end and wrote an ADR with a default of "route-level first".
- You built a host and a remote with shared React singletons and exact CORS.
- You made the host survive a missing remote and listed the failure modes (skew, drift, CSS leaks, trust).

## Next lesson
05. React Compiler, memoization and transitions: let a compiler memoize for you, keep the manual tools for what it cannot see, and keep typing responsive with transitions.

---
track: react
level: 201
phase: 1
phase_name: hooks-and-state
lesson: 01
title: "Hooks in depth: useReducer, useRef, useMemo and useCallback"
time: 70 min
prerequisites: [react.101.3.12]
versions: { node: "26.13.1", npm: "11.20.0", react: "19.3.1", vite: "8.3.8", typescript: "5.9.3" }
verified: 2026-12-06 on Windows 11, Node 26.13.1 (run by the maintainer)
source: source/react/201-hero-to-super-hero/phase-1-hooks-and-state/01-hooks-in-depth/
assets: []
---

# 01. Hooks in depth: useReducer, useRef, useMemo and useCallback


## What you will be able to do
- model related state changes with `useReducer` and a typed, exhaustive reducer;
- use `useRef` for a DOM element and for a value that must not cause a redraw;
- explain when `useMemo`, `useCallback` and `memo` help and when they only add noise;
- read the console to see which components redraw, and fix an unnecessary redraw.

## Recap
1. What does a custom hook share between two components? <details><summary>Answer</summary>Logic, never data; each call has its own state.</details>
2. Why do we write `setItems([...items, x])` and not `items.push(x)`? <details><summary>Answer</summary>State must be replaced by a new value so React notices the change.</details>
3. What is a derived value? <details><summary>Answer</summary>A value calculated from props and state during the draw instead of stored.</details>

## Why it matters
Level 101 gave you the tools for small apps. Real apps have state with rules ("a task can only move to a known status"), forms that need focus, and lists where one change must not redraw everything. These four hooks are the next layer. The capstone `web-react` uses `useRef` (guards in sign-in), `useMemo`-style stable objects and callbacks only where a measured problem exists; this lesson teaches you to tell the difference.

## What you will build
A tiny board in a new project `hooks-lab`: add, move and remove tasks through one reducer, with a summary line, and a console that shows exactly which rows redraw when you type in an unrelated field.

## Before you start
- Time: 70 minutes. Prerequisite: [React 101](../../101-zero-to-hero/phase-1-first-app/01-install-node-and-run-a-vite-app.md), at least lessons 01 to 12.
- Tools: the three tools below, installed once in 101 lesson 01, Step 1. Every 201 lesson uses the same ones.

| Tool | Version | Why you need it | Check in any terminal | Expected output | Install |
|---|---|---|---|---|---|
| Node.js (includes npm) | Node 26.13.1, npm 11.20.0 (any 26.x works) | Runs Vite, the TypeScript compiler and npm | `node --version` then `npm --version` | `v26.13.1` then `11.20.0` | 101 lesson 01, Step 1 (Windows `winget`, macOS `.pkg` or `brew`, Linux archive); download page https://nodejs.org/en/download/archive/v26.13.1 |
| VS Code | any current release | Editor with a built-in terminal | `code --version` | a version number on the first line | https://code.visualstudio.com/download |
| A browser | current Edge, Chrome or Firefox | Shows the app and the console | open `http://localhost:5173/` after Run it | the lab page | already installed on most machines |

- Folder: every lab is a new folder inside `code101` in your user folder (`%USERPROFILE%\code101` on Windows, `~/code101` on macOS and Linux), the folder you made in 101 lesson 01. This lesson makes `code101/hooks-lab`.
- Level 201 uses the **capstone's** stricter TypeScript settings (`noUncheckedIndexedAccess` is on): reading `array[0]` gives `T | undefined`.
- Source pack (optional): `source/react/201-hero-to-super-hero/phase-1-hooks-and-state/01-hooks-in-depth/` in https://github.com/Uee03/Code101 holds the finished code, the exercise starter and the solution (**Code > Download ZIP**, or `git clone https://github.com/Uee03/Code101.git`). You can follow without it: every file is shown in full.
- No `package-lock.json` is shipped: `npm install` creates it.

## Steps

### Step 1. The project files
1. **Make the folder.** Open PowerShell (Windows) or a terminal (macOS and Linux) and run:

   **Windows PowerShell**
   ```powershell
   New-Item -ItemType Directory -Force "$HOME\code101\hooks-lab\src\components" | Out-Null
   Set-Location "$HOME\code101\hooks-lab"
   ```
   **macOS and Linux**
   ```bash
   mkdir -p "$HOME/code101/hooks-lab/src/components"
   cd "$HOME/code101/hooks-lab"
   ```
   Check: the prompt ends in `hooks-lab`.
2. **Open it in VS Code.** Choose **File > Open Folder**, select `hooks-lab` inside `code101` and click **Select Folder** (macOS: **Open**). If VS Code asks whether you trust the authors, choose **Yes, I trust the authors**. Open a terminal with **Terminal > New Terminal**: it starts in `hooks-lab`. Use this terminal for every command of the lesson.
3. **Create the files below.** In the Explorer panel, hover over `HOOKS-LAB`, click the **New File** icon, type the path exactly as shown after **File:** (for example `src/main.tsx`; VS Code creates missing folders), press Enter, paste the content and save with **Ctrl+S** (macOS **Cmd+S**). They follow the capstone. In the 101 track you met most of the settings; the differences are `noUncheckedIndexedAccess` and `allowImportingTsExtensions`.

**File: `package.json`**
```json
{
  "name": "hooks-lab",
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
    "@types/node": "26.6.6",
    "@types/react": "19.3.0",
    "@types/react-dom": "19.3.0",
    "@vitejs/plugin-react": "6.3.0",
    "typescript": "5.9.3",
    "vite": "8.3.8"
  }
}
```

**File: `vite.config.ts`**
```typescript
import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

export default defineConfig({
  plugins: [react()],
  server: { host: 'localhost', port: 5173, strictPort: true },
});
```

**File: `tsconfig.json`**
```json
{
  "files": [],
  "references": [
    { "path": "./tsconfig.app.json" },
    { "path": "./tsconfig.node.json" }
  ]
}
```

**File: `tsconfig.app.json`**
```json
{
  "compilerOptions": {
    "target": "ES2022",
    "lib": ["ES2022", "DOM", "DOM.Iterable"],
    "module": "ESNext",
    "moduleResolution": "Bundler",
    "allowImportingTsExtensions": true,
    "resolveJsonModule": true,
    "isolatedModules": true,
    "verbatimModuleSyntax": true,
    "noEmit": true,
    "strict": true,
    "noUncheckedIndexedAccess": true,
    "skipLibCheck": true,
    "jsx": "react-jsx",
    "types": ["vite/client"],
    "tsBuildInfoFile": "./node_modules/.tmp/tsconfig.app.tsbuildinfo"
  },
  "include": ["src"]
}
```

**File: `tsconfig.node.json`**
```json
{
  "compilerOptions": {
    "target": "ES2022",
    "lib": ["ES2022", "DOM", "DOM.Iterable"],
    "module": "ESNext",
    "moduleResolution": "Bundler",
    "allowImportingTsExtensions": true,
    "resolveJsonModule": true,
    "isolatedModules": true,
    "verbatimModuleSyntax": true,
    "noEmit": true,
    "strict": true,
    "noUncheckedIndexedAccess": true,
    "skipLibCheck": true,
    "types": ["node", "vite/client"],
    "tsBuildInfoFile": "./node_modules/.tmp/tsconfig.node.tsbuildinfo"
  },
  "include": ["vite.config.ts"]
}
```

**File: `index.html`**
```html
<!doctype html>
<html lang="en">
  <head>
    <meta charset="UTF-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>Hooks lab</title>
  </head>
  <body>
    <div id="root"></div>
    <script type="module" src="/src/main.tsx"></script>
  </body>
</html>
```

**File: `.gitignore`**
```text
node_modules
dist
.env
*.log
src/api/schema.d.ts
*.tsbuildinfo
```
(`src/api/schema.d.ts` is a generated file that lessons 04 to 10 create; ignoring it now keeps the file identical in every lesson.)

**File: `src/main.tsx`**
```tsx
import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import App from './App';
import './styles.css';

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <App />
  </StrictMode>,
);
```

**File: `src/styles.css`**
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

li {
  margin: 0.5rem 0;
}

input,
select,
button {
  font: inherit;
  padding: 0.3rem 0.5rem;
}

:focus-visible {
  outline: 3px solid #0759aa;
  outline-offset: 2px;
}
```
4. **Install the packages.** In the VS Code terminal (prompt ends in `hooks-lab`), run `npm install`. Expected result: npm prints a summary line such as `added 70 packages` (the number differs), and `node_modules` and `package-lock.json` appear in the Explorer. A notice about `allowScripts` or `npm audit` is not an error; a line starting with `npm error` is (see Common mistakes).

### Step 2. The model and the reducer
A **reducer** is a pure function `(state, action) => newState`. `useReducer` keeps the state and gives you `dispatch(action)`. An **action** is a small object that says what happened. Using a discriminated union for actions lets TypeScript check that every kind is handled.

**File: `src/tasks.ts`**
```typescript
export type Status = 'todo' | 'doing' | 'done';

export type Task = {
  id: number;
  title: string;
  status: Status;
};

export type Action =
  | { type: 'add'; title: string }
  | { type: 'move'; id: number; status: Status }
  | { type: 'remove'; id: number };

export const statuses: Status[] = ['todo', 'doing', 'done'];

export const initialTasks: Task[] = [
  { id: 1, title: 'Write the plan', status: 'done' },
  { id: 2, title: 'Build the board', status: 'doing' },
  { id: 3, title: 'Review the code', status: 'todo' },
  { id: 4, title: 'Ship it', status: 'todo' },
];

export function isStatus(value: string): value is Status {
  return (statuses as string[]).includes(value);
}

function assertNever(value: never): never {
  throw new Error(`Unhandled action: ${JSON.stringify(value)}`);
}

export function tasksReducer(state: Task[], action: Action): Task[] {
  switch (action.type) {
    case 'add': {
      const id = Math.max(0, ...state.map((task) => task.id)) + 1;
      return [...state, { id, title: action.title, status: 'todo' }];
    }
    case 'move':
      return state.map((task) => (task.id === action.id ? { ...task, status: action.status } : task));
    case 'remove':
      return state.filter((task) => task.id !== action.id);
    default:
      return assertNever(action);
  }
}

export function countByStatus(tasks: Task[]): Record<Status, number> {
  const counts: Record<Status, number> = { todo: 0, doing: 0, done: 0 };
  for (const task of tasks) {
    counts[task.status] += 1;
  }
  return counts;
}
```
Things to notice: `isStatus` is a **type guard** (`value is Status`): after `if (isStatus(x))` TypeScript knows `x` is a `Status`, which replaces an unsafe `as Status` cast. `assertNever(action)` only compiles when every case is handled; if you add a fourth action kind and forget it, TypeScript reports that `action` is not assignable to `never`.

### Step 3. A form that returns focus (useRef for the DOM)
**File: `src/components/AddTask.tsx`**
```tsx
import { useRef, useState, type FormEvent } from 'react';

type AddTaskProps = {
  onAdd: (title: string) => void;
};

export default function AddTask({ onAdd }: AddTaskProps) {
  const [title, setTitle] = useState('');
  const inputRef = useRef<HTMLInputElement>(null);

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const trimmed = title.trim();
    if (trimmed !== '') {
      onAdd(trimmed);
      setTitle('');
    }
    inputRef.current?.focus();
  }

  return (
    <form onSubmit={handleSubmit}>
      <label>
        New task <input ref={inputRef} value={title} onChange={(event) => setTitle(event.target.value)} />
      </label>{' '}
      <button type="submit">Add</button>
    </form>
  );
}
```

### Step 4. Two components that report their redraws
`memo(Component)` tells React: "skip drawing this component again if its props are the same as last time". Props are compared one by one with `Object.is` (same value, or same object **reference**). The `console.log` lines are the instrument; remove them when you are done experimenting.

**File: `src/components/TaskRow.tsx`**
```tsx
import { memo } from 'react';
import { isStatus, statuses, type Status, type Task } from '../tasks';

type TaskRowProps = {
  task: Task;
  onMove: (id: number, status: Status) => void;
  onRemove: (id: number) => void;
};

const TaskRow = memo(function TaskRow({ task, onMove, onRemove }: TaskRowProps) {
  console.log('render TaskRow', task.id);
  return (
    <li>
      {task.title} <small>({task.status})</small>{' '}
      <select
        aria-label={`Move ${task.title}`}
        value={task.status}
        onChange={(event) => {
          const next = event.target.value;
          if (isStatus(next)) {
            onMove(task.id, next);
          }
        }}
      >
        {statuses.map((status) => (
          <option key={status} value={status}>
            {status}
          </option>
        ))}
      </select>{' '}
      <button type="button" onClick={() => onRemove(task.id)}>
        Remove
      </button>
    </li>
  );
});

export default TaskRow;
```

**File: `src/components/Summary.tsx`**
```tsx
import { memo } from 'react';
import type { Status } from '../tasks';

type SummaryProps = {
  counts: Record<Status, number>;
};

const Summary = memo(function Summary({ counts }: SummaryProps) {
  console.log('render Summary');
  return (
    <p role="status">
      {counts.todo} to do, {counts.doing} doing, {counts.done} done
    </p>
  );
});

export default Summary;
```

### Step 5. Wire it together
**File: `src/App.tsx`**
```tsx
import { useCallback, useMemo, useReducer, useState } from 'react';
import AddTask from './components/AddTask';
import Summary from './components/Summary';
import TaskRow from './components/TaskRow';
import { countByStatus, initialTasks, tasksReducer, type Status } from './tasks';

export default function App() {
  const [tasks, dispatch] = useReducer(tasksReducer, initialTasks);
  const [note, setNote] = useState('');

  const counts = useMemo(() => countByStatus(tasks), [tasks]);
  const handleAdd = useCallback((title: string) => dispatch({ type: 'add', title }), []);
  const handleMove = useCallback((id: number, status: Status) => dispatch({ type: 'move', id, status }), []);
  const handleRemove = useCallback((id: number) => dispatch({ type: 'remove', id }), []);

  return (
    <main>
      <h1>Hooks lab</h1>
      <AddTask onAdd={handleAdd} />
      <Summary counts={counts} />
      <ul>
        {tasks.map((task) => (
          <TaskRow key={task.id} task={task} onMove={handleMove} onRemove={handleRemove} />
        ))}
      </ul>
      <label>
        Scratch note (unrelated to the tasks) <input value={note} onChange={(event) => setNote(event.target.value)} />
      </label>
    </main>
  );
}
```

## Run it
**Folder: `hooks-lab`** (the VS Code terminal)
```powershell
npm run dev
```
Expected: a Vite banner with `Local:   http://localhost:5173/`. The terminal stays busy while the server runs; open a second terminal (**Terminal > New Terminal**) for other commands. If it prints `Error: Port 5173 is already in use`, an older lab is still running: stop it with **Ctrl+C** in its terminal (or see [101 lesson 01, Step 8](../../101-zero-to-hero/phase-1-first-app/01-install-node-and-run-a-vite-app.md#step-8-start-the-development-server)).

Open `http://localhost:5173/` and open the browser console (F12, **Console**). Do each experiment and compare. (In development `StrictMode` may run each render twice, so you can see every line doubled; compare *which* lines appear, not how many times.)
1. Page load. Expected: `render Summary` and `render TaskRow 1` to `render TaskRow 4`. The summary reads "2 to do, 1 doing, 1 done".
2. Type letters in "Scratch note". Expected: **no new console lines**. `App` redraws on every keystroke, but `Summary` and every `TaskRow` get identical props, so `memo` skips them.
3. Add a task "Test it". Expected: new lines `render Summary` and `render TaskRow 5` only. The four old rows are not drawn again: their `task` objects are the same references, and the handlers are stable.
4. Change "Review the code" to `doing`. Expected: `render Summary` and `render TaskRow 3`.
5. Click Remove on a task. Expected: `render Summary` only (the other rows keep their props).
6. Stop the server: click in the terminal that runs it and press **Ctrl+C** (on Windows it may ask `Terminate batch job (Y/N)?`: type `y`). The prompt returns.

## How it works
```mermaid
flowchart LR
    UI["User picks 'doing'"] -->|"dispatch({type:'move', id, status})"| R["tasksReducer(state, action)"]
    R -->|"new array, only the changed task is a new object"| S["React stores the state"]
    S --> D["App draws again"]
    D -->|"props compared with Object.is"| M{"memo: same props?"}
    M -->|"yes"| X["skip the component"]
    M -->|"no"| Y["draw the component"]
```
- **`useReducer`** puts all state transitions in one pure function that you can read in one place and test without React. Use it when state has several fields that change together, or when the next state depends on the kind of event (a rule); use `useState` for independent single values (`note`, `title`).
- **`dispatch` has a stable identity** (the same function for the life of the component), which is why `useCallback(..., [])` is correct here: the callbacks read no changing values.
- **`useRef`** returns `{ current }`, one object kept between draws. Changing `current` does **not** cause a redraw. Two good uses: pointing at a DOM element (`inputRef.current?.focus()`), and keeping a value that is not shown (a timer id, a "request already sent" flag, the previous value). Do not read or write `ref.current` while drawing (except to set it once on first use); do it in event handlers and effects.
- **`useMemo(fn, deps)`** remembers the result of `fn` until a value in `deps` changes. **`useCallback(fn, deps)`** is the same for a function (`useCallback(fn, deps)` is `useMemo(() => fn, deps)`).
- **Why memo needs both:** `memo` compares props by reference. Without `useMemo`, `countByStatus(tasks)` creates a new object on every draw, so `Summary` would redraw on every keystroke in the note field. Without `useCallback`, `handleMove` is a new function each time, so every `TaskRow` would redraw too. One missing piece cancels the effect.

### Why this, not that
| Question | Choose | Because |
|---|---|---|
| Two or three independent values | `useState` each | A reducer adds ceremony without any rule to enforce |
| One value with rules, or several fields that change together | `useReducer` | Transitions are named, testable and exhaustive |
| A value that must not redraw when changed | `useRef` | `current` is mutable and silent |
| A value derived from state | Calculate it while drawing | No state to keep in step |
| An expensive calculation (you measured it) | `useMemo` | Skips the work while inputs are the same |
| A child wrapped in `memo` receives an object or function | `useMemo` / `useCallback` in the parent | Keeps references stable so `memo` can skip |
| Everything "just in case" | Nothing | Each hook has a cost (comparisons, memory) and makes code harder to read; measure first with the React DevTools Profiler |

React also offers an optional build-time tool, the **React Compiler**, that adds this kind of memoization for you. This project does not use it, and the capstone adds `memo`, `useMemo` and `useCallback` only where it is needed.

**Common misconception:** "`useCallback` makes a function run faster." It does not. It only keeps the *same function object* between draws, which matters when something compares it (`memo`, a `useEffect` dependency array).

## Try it
Starter: `exercise/starter/src/App.tsx` in the source pack (the same `App` without the three memo hooks, with two TODOs). Without the pack, make the starter yourself: in `src/App.tsx` change the first line to `import { useReducer, useState } from 'react';` and replace the three `useCallback` lines and the `useMemo` line by the plain versions:
```tsx
  const counts = countByStatus(tasks);
  const handleAdd = (title: string) => dispatch({ type: 'add', title });
  const handleMove = (id: number, status: Status) => dispatch({ type: 'move', id, status });
  const handleRemove = (id: number) => dispatch({ type: 'remove', id });
```
1. **Guided.** With `src/App.tsx` in that starter state, save, keep `npm run dev` running (restart it if you stopped it) and repeat experiment 2 from Run it. Expected: every keystroke in the scratch note now prints `render Summary` and four `render TaskRow` lines. Then wrap the counts line as `useMemo(() => countByStatus(tasks), [tasks])` (add `useMemo` to the import) and look again: only the `TaskRow` lines remain. Then wrap each of the three handlers in `useCallback(..., [])` (add `useCallback` to the import) and they disappear too.
2. **Change.** Add a fourth action `{ type: 'clearDone' }` that removes every done task, and a "Clear done" button. Before you add the `case`, save the file and read the TypeScript error from `assertNever`; that is exhaustiveness checking at work.
3. **Stretch (optional).** Use a `useRef` to remember the previous value of `tasks.length` and show "(one more than before)" when it grew. Decide whether the previous value should live in a ref or in state, and why.

<details><summary>Solution</summary>

**File: `exercise/solution/src/App.tsx`** (identical to the finished `App.tsx` of Step 5)
```tsx
import { useCallback, useMemo, useReducer, useState } from 'react';
import AddTask from './components/AddTask';
import Summary from './components/Summary';
import TaskRow from './components/TaskRow';
import { countByStatus, initialTasks, tasksReducer, type Status } from './tasks';

export default function App() {
  const [tasks, dispatch] = useReducer(tasksReducer, initialTasks);
  const [note, setNote] = useState('');

  const counts = useMemo(() => countByStatus(tasks), [tasks]);
  const handleAdd = useCallback((title: string) => dispatch({ type: 'add', title }), []);
  const handleMove = useCallback((id: number, status: Status) => dispatch({ type: 'move', id, status }), []);
  const handleRemove = useCallback((id: number) => dispatch({ type: 'remove', id }), []);

  return (
    <main>
      <h1>Hooks lab</h1>
      <AddTask onAdd={handleAdd} />
      <Summary counts={counts} />
      <ul>
        {tasks.map((task) => (
          <TaskRow key={task.id} task={task} onMove={handleMove} onRemove={handleRemove} />
        ))}
      </ul>
      <label>
        Scratch note (unrelated to the tasks) <input value={note} onChange={(event) => setNote(event.target.value)} />
      </label>
    </main>
  );
}
```
For rung 2 add `| { type: 'clearDone' }` to `Action` and `case 'clearDone': return state.filter((task) => task.status !== 'done');` to the reducer.

</details>

## Check yourself
1. Why must a reducer be pure? <details><summary>Answer</summary>React may call it more than once and compares results; side effects or changing the old state would give wrong or duplicated results.</details>
2. `inputRef.current` is `null` on the first draw. Why, and where is it safe to read? <details><summary>Answer</summary>The element does not exist until React has attached it after drawing; read it in event handlers and effects.</details>
3. Predict: you remove `useCallback` from `handleRemove` only. After typing in the note, which lines appear? <details><summary>Answer</summary>Four <code>render TaskRow</code> lines, because <code>onRemove</code> is a new function each draw, so every row's props differ; <code>Summary</code> stays quiet.</details>
4. Find the bug: `const counts = useMemo(() => countByStatus(tasks), []);` <details><summary>Answer</summary>The dependency list is empty, so the counts never update when tasks change; list <code>tasks</code>.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| `Argument of type '{ type: string; ... }' is not assignable to parameter of type 'Action'` (typical message) | The literal widened to `string`, or a field is missing | Dispatch an object that matches one union member exactly |
| `Type '{...}' is not assignable to type 'never'` in `assertNever` (typical message) | A new action kind has no `case` | Add the case |
| `Cannot read properties of null (reading 'focus')` | Ref read during the draw, or the element is not rendered | Use `inputRef.current?.focus()` in a handler |
| `npm error` lines during `npm install` (typical) | Wrong folder (no `package.json`), no network, or a typo in `package.json` | Check the prompt ends in `hooks-lab`, check the file text against Step 1, run `npm install` again |
| Rows redraw although `memo` is present | A prop changes identity each draw | Stabilise it with `useCallback` or `useMemo`, or compare in the Profiler |
| `React Hook "useMemo" is called conditionally` or the hooks-order error (typical message) | Hook after an early return | Call hooks first |
| Lines appear twice in the console | `StrictMode` runs renders twice in development | Compare relative differences; it does not happen in a production build |

## Best practice
Write the plain version first, measure with the React DevTools Profiler, and add `memo`, `useMemo` and `useCallback` only for a problem you can show. Source: React, `memo` https://react.dev/reference/react/memo and `useMemo` https://react.dev/reference/react/useMemo

## Going further
- `useReducer`: https://react.dev/reference/react/useReducer
- `useRef`: https://react.dev/reference/react/useRef
- The capstone uses stable callbacks around its token gate: [web-react chapter 2](../../../../capstones/web-react/tutorials/phase-2-auth/02-sign-in.md).

## Summary
- You modelled state changes with a typed reducer and checked it for completeness with `assertNever`.
- You used `useRef` for focus and explained refs as silent mutable boxes.
- You saw with console output which components redraw and fixed it with `memo`, `useMemo` and `useCallback`.

## Next lesson
02. TanStack Query: move server data out of your own state, with queries, mutations and cache invalidation.

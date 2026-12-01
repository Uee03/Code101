---
track: react
level: 301
phase: 1
phase_name: architecture-and-systems
lesson: "01"
title: "Feature slices and enforced boundaries"
time: "70-85 min"
prerequisites: [react.201.3.10]
versions: { node: "26.13.1", npm: "11.20.0", react: "19.3.1", vite: "8.3.8", typescript: "5.9.3", eslint: "9.39.5", typescript-eslint: "8.74.0" }
verified: not yet run
source: source/react/301-super-hero-to-legendary/phase-1-architecture-and-systems/01-feature-slices-and-boundaries/
assets: []
---

# 01. Feature slices and enforced boundaries

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
- Organise a React app into feature slices with a public API (`index.ts`) and explain the layer rules between app, features and shared code.
- Enforce those rules with ESLint (`no-restricted-imports`) so a wrong import fails `npm run lint` instead of a code review.
- Compare folder-level boundaries, npm workspaces and a build tool such as Nx, and write the decision as an ADR.
- Name the failure modes of this approach (barrel files, relative-path escapes, a `shared` folder that grows without limit).

## Recap
1. In the capstone TDD, which rule says where `fetch` may be called? <details><summary>Answer</summary>Components never call `fetch`; only the `api/` folder does (capstones/web-react TDD, architecture rules).</details>
2. Lesson 201.08 gave a loop for any optimisation. What is it? <details><summary>Answer</summary>Measure, change one thing, measure again. The same loop applies to architecture changes: measure what hurts first.</details>

## Why it matters
A 201 app is small enough that every developer knows every file. A 301 app has several teams, hundreds of components and years of changes. The folder layout stops being a matter of taste: it decides which changes are safe, which tests have to run, and whether two teams can ship on the same day. A folder convention nobody enforces lasts until the first deadline. This lesson turns the convention into a failing command.

## What you will build
Project `slices-lab`: a small app with two **feature slices** (`tasks` and `teams`), a `shared` layer with one component, and an `App.tsx` that composes them. An ESLint configuration generated from a list of feature names makes three kinds of import fail: reaching into another slice's internals, one slice importing another slice, and shared code importing features. No backend is needed.

## Before you start
- Prerequisites: React 201 finished (hooks, Vite project layout, TypeScript). Node 26.13.1 and npm 11.20.0 as in the capstone TDD. Versions in this lesson are **teaching versions** read from the npm registry on 2026-12-01; they are not a claim that they are the newest or advisory-free.
- Time: 70-85 minutes. New folder `code101/react301/lesson01` (create it in Step 1).
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/react/301-super-hero-to-legendary/phase-1-architecture-and-systems/01-feature-slices-and-boundaries/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- No `package-lock.json` is supplied; `npm install` creates it (commit it for an application).
- Tests are not part of this track; the linter is the check in this lesson.

## Steps

### Step 1. Decide the rules first
```mermaid
flowchart TD
    App["App layer: src/App.tsx, src/main.tsx<br/>composes features"] --> Tasks["features/tasks<br/>(public API: index.ts)"]
    App --> Teams["features/teams<br/>(public API: index.ts)"]
    App --> Shared["shared/ui, shared/lib"]
    Tasks --> Shared
    Teams --> Shared
    Tasks -. "forbidden" .-> Teams
    Shared -. "forbidden" .-> Tasks
```
| Rule | Why |
|---|---|
| Layers point down: app, then features, then shared | A change in `shared` can break everything; a change in a feature breaks only the app that composes it |
| A feature is used only through its `index.ts` | Everything else in the folder can be renamed or deleted without asking anyone |
| Features never import each other | Two features that need each other are really one feature, or the app layer must pass data between them |
| Inside a feature use relative imports; across slices use the `@/` alias | The linter can tell "inside" from "outside" by the path form |

**Why this, not that.** Folders by type (`components/`, `hooks/`, `utils/`) put unrelated code side by side and force a change to a feature to touch five folders. Folders by feature keep what changes together close together. The price is a decision for every new file ("is this shared yet?") and an enforcement tool, which is what you build now.

### Step 2. Create the project folder and the package file
Windows PowerShell, any folder:
```powershell
New-Item -ItemType Directory -Force "$HOME/code101/react301/lesson01/src/features/tasks", "$HOME/code101/react301/lesson01/src/features/teams", "$HOME/code101/react301/lesson01/src/shared/ui"
Set-Location "$HOME/code101/react301/lesson01"
```
macOS/Linux:
```bash
mkdir -p "$HOME/code101/react301/lesson01/src/features/tasks" "$HOME/code101/react301/lesson01/src/features/teams" "$HOME/code101/react301/lesson01/src/shared/ui"
cd "$HOME/code101/react301/lesson01"
```
The text before `>` or `$` in your terminal shows the current folder. If you lose it, run the `Set-Location` or `cd` line again.

**File: `package.json`**
```json
{
  "name": "slices-lab",
  "private": true,
  "version": "1.0.0",
  "type": "module",
  "scripts": {
    "dev": "vite",
    "build": "tsc -b && vite build",
    "lint": "eslint src",
    "preview": "vite preview"
  },
  "dependencies": {
    "react": "19.3.1",
    "react-dom": "19.3.1"
  },
  "devDependencies": {
    "@eslint/js": "9.39.5",
    "@types/node": "26.6.6",
    "@types/react": "19.3.0",
    "@types/react-dom": "19.3.0",
    "@vitejs/plugin-react": "6.3.0",
    "eslint": "9.39.5",
    "eslint-plugin-react-hooks": "7.1.1",
    "globals": "17.14.0",
    "typescript": "5.9.3",
    "typescript-eslint": "8.74.0",
    "vite": "8.3.8"
  }
}
```
Exact versions (no `^`) make the install repeatable; the lockfile (created by `npm install`) records the transitive packages. ESLint is pinned to the 9.x maintenance line because `eslint-plugin-jsx-a11y` 6.10.2 (lesson 03) declares a peer range that ends at ESLint 9, while `eslint-plugin-react-hooks` 7.1.1 already lists 10. Check each plugin's peer range (`peerDependencies` on its npm page) before you jump to a newer ESLint major.

Run `npm install`. Expected result: a `node_modules` folder and a `package-lock.json` appear. On Windows PowerShell, if `npm.ps1 cannot be loaded` appears, use `npm.cmd install` (or fix the execution policy as in 101 lesson 01).

### Step 3. The project configuration (same files as 201.08)
These files are the 201 project skeleton. Differences from lesson 201.08: `vite.config.ts` gets the `@` alias, `tsconfig.app.json` gets `paths`, and the folder has `eslint.config.js` and a `lint` script.

**File: `.gitignore`**
```text
node_modules
dist
.env
*.log
*.tsbuildinfo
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
    "paths": { "@/*": ["./src/*"] },
    "tsBuildInfoFile": "./node_modules/.tmp/tsconfig.app.tsbuildinfo"
  },
  "include": ["src"]
}
```
`"paths": { "@/*": ["./src/*"] }` tells TypeScript that `@/features/tasks` means `src/features/tasks`. The `@/` form is how code **outside** a slice names a slice.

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

**File: `vite.config.ts`**
```typescript
import { fileURLToPath } from 'node:url';
import react from '@vitejs/plugin-react';
import { defineConfig } from 'vite';

export default defineConfig({
  plugins: [react()],
  resolve: { alias: { '@': fileURLToPath(new URL('./src', import.meta.url)) } },
  server: { host: 'localhost', port: 5173, strictPort: true },
});
```
TypeScript's `paths` only helps the type checker; Vite needs its own `resolve.alias` to find the files at run time. Both must say the same thing.

**File: `index.html`**
```html
<!doctype html>
<html lang="en">
  <head>
    <meta charset="UTF-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>Slices lab</title>
  </head>
  <body>
    <div id="root"></div>
    <script type="module" src="/src/main.tsx"></script>
  </body>
</html>
```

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

.card {
  border: 1px solid #6b7785;
  border-radius: 0.5rem;
  padding: 0.5rem 1rem;
  margin: 1rem 0;
}

ul {
  list-style: none;
  padding: 0;
}

button,
select,
textarea {
  font: inherit;
}

:focus-visible {
  outline: 3px solid light-dark(#0759aa, #8ec5ff);
  outline-offset: 2px;
}
```

### Step 4. The shared layer
**File: `src/shared/ui/Card.tsx`**
```tsx
import type { ReactNode } from 'react';

type CardProps = { title: string; children: ReactNode };

export function Card({ title, children }: CardProps) {
  return (
    <section className="card">
      <h2>{title}</h2>
      {children}
    </section>
  );
}
```
`Card` knows nothing about tasks or teams. That is what makes it safe to share.

### Step 5. The `teams` slice
**File: `src/features/teams/teams.ts`**
```typescript
export type Team = { id: string; name: string };

export const teams: Team[] = [
  { id: 'platform', name: 'Platform' },
  { id: 'growth', name: 'Growth' },
];
```

**File: `src/features/teams/TeamSwitcher.tsx`**
```tsx
import type { Team } from './teams';

type TeamSwitcherProps = {
  teams: Team[];
  selectedId: string;
  onSelect: (id: string) => void;
};

export function TeamSwitcher({ teams, selectedId, onSelect }: TeamSwitcherProps) {
  return (
    <label>
      Team{' '}
      <select value={selectedId} onChange={(event) => onSelect(event.target.value)}>
        {teams.map((team) => (
          <option key={team.id} value={team.id}>
            {team.name}
          </option>
        ))}
      </select>
    </label>
  );
}
```
The component receives the teams as a prop and reports the choice with `onSelect`; it does not know who is listening. Note the relative import `./teams`: inside a slice you use relative paths.

**File: `src/features/teams/index.ts`**
```typescript
export { TeamSwitcher } from './TeamSwitcher';
export { teams } from './teams';
export type { Team } from './teams';
```
This file is the **public API** of the slice: three names. Everything else in the folder is private.

### Step 6. The `tasks` slice
**Predict before you run:** `TaskList` needs the team name for its heading. Where does the name come from, given that `tasks` may not import `teams`? Write down your answer, then read on.

**File: `src/features/tasks/model.ts`**
```typescript
export type Task = { id: string; teamId: string; title: string; done: boolean };

export const seedTasks: Task[] = [
  { id: 't1', teamId: 'platform', title: 'Upgrade the build image', done: false },
  { id: 't2', teamId: 'platform', title: 'Rotate the signing key', done: true },
  { id: 't3', teamId: 'growth', title: 'Review the sign-up funnel', done: false },
];
```

**File: `src/features/tasks/useTasks.ts`**
```typescript
import { useState } from 'react';
import { seedTasks, type Task } from './model';

export function useTasks(teamId: string) {
  const [tasks, setTasks] = useState<Task[]>(seedTasks);
  const visible = tasks.filter((task) => task.teamId === teamId);

  function toggle(id: string) {
    setTasks((current) =>
      current.map((task) => (task.id === id ? { ...task, done: !task.done } : task)),
    );
  }

  return { visible, toggle };
}
```

**File: `src/features/tasks/TaskList.tsx`**
```tsx
import { useTasks } from './useTasks';

type TaskListProps = { teamId: string; teamName: string };

export function TaskList({ teamId, teamName }: TaskListProps) {
  const { visible, toggle } = useTasks(teamId);

  return (
    <section aria-label={`Tasks of ${teamName}`}>
      <ul>
        {visible.map((task) => (
          <li key={task.id}>
            <label>
              <input type="checkbox" checked={task.done} onChange={() => toggle(task.id)} />{' '}
              {task.title}
            </label>
          </li>
        ))}
      </ul>
      <p>
        {visible.length} tasks for {teamName}
      </p>
    </section>
  );
}
```
The answer to the prediction: the name arrives as the prop `teamName`. The **app layer** knows both slices and passes data from one to the other.

**File: `src/features/tasks/index.ts`**
```typescript
export { TaskList } from './TaskList';
export type { Task } from './model';
```
`seedTasks` and `useTasks` are not exported: no other code can depend on them.

### Step 7. The app layer
**File: `src/App.tsx`**
```tsx
import { useState } from 'react';
import { TaskList } from '@/features/tasks';
import { TeamSwitcher, teams } from '@/features/teams';
import { Card } from '@/shared/ui/Card';

export default function App() {
  const [teamId, setTeamId] = useState('platform');
  const team = teams.find((candidate) => candidate.id === teamId);

  return (
    <main>
      <h1>Slices lab</h1>
      <TeamSwitcher teams={teams} selectedId={teamId} onSelect={setTeamId} />
      <Card title="Tasks">
        <TaskList teamId={teamId} teamName={team?.name ?? 'Unknown team'} />
      </Card>
    </main>
  );
}
```
`App` owns the state that two slices share (the selected team). This is "lifting state up" (101 lesson 08) applied to architecture.

### Step 8. The boundary rules
**File: `eslint.config.js`**
```javascript
import js from '@eslint/js';
import { defineConfig, globalIgnores } from 'eslint/config';
import reactHooks from 'eslint-plugin-react-hooks';
import globals from 'globals';
import tseslint from 'typescript-eslint';

const features = ['tasks', 'teams'];

const deepImport = {
  group: ['@/features/*/*'],
  message: 'Import a feature only through its index.ts. Inside a feature use relative paths.',
};
const noApp = { group: ['@/App'], message: 'Lower layers must not import the app layer.' };

function otherFeatures(name) {
  return features
    .filter((feature) => feature !== name)
    .flatMap((feature) => [`@/features/${feature}`, `@/features/${feature}/*`]);
}

function restrict(...patterns) {
  return { 'no-restricted-imports': ['error', { patterns }] };
}

export default defineConfig([
  globalIgnores(['dist']),
  js.configs.recommended,
  tseslint.configs.recommended,
  reactHooks.configs.flat.recommended,
  {
    files: ['src/**/*.{ts,tsx}'],
    languageOptions: { globals: globals.browser },
    rules: restrict(deepImport),
  },
  {
    files: ['src/shared/**/*.{ts,tsx}'],
    rules: restrict(deepImport, noApp, {
      group: ['@/features', '@/features/*'],
      message: 'Shared code must not depend on features.',
    }),
  },
  ...features.map((name) => ({
    files: [`src/features/${name}/**/*.{ts,tsx}`],
    rules: restrict(deepImport, noApp, {
      group: otherFeatures(name),
      message: 'Features must not import each other. Compose them in src/App.tsx.',
    }),
  })),
]);
```
How to read it, top to bottom:
- `defineConfig`, `globalIgnores`: helpers from `eslint/config` (ESLint 9.22 and later). `globalIgnores(['dist'])` skips build output.
- `js.configs.recommended`, `tseslint.configs.recommended`, `reactHooks.configs.flat.recommended`: the base rule sets for JavaScript, TypeScript and the Rules of Hooks (version 7 of the hooks plugin also includes the React Compiler rules you meet in lesson 05).
- `features`: the one list you edit when you add a slice.
- `deepImport`: `@/features/*/*` matches two path segments after `features`, for example `@/features/tasks/model`. The patterns of `no-restricted-imports` use the same matching style as `.gitignore`.
- `restrict(...)`: builds the rule object. **Important:** a later config block that sets `no-restricted-imports` **replaces** the earlier setting, it does not add to it. That is why every block lists all its patterns.
- The generated blocks: for each feature name, a block that applies to files under `src/features/<name>/` and forbids every other feature.

### Step 9. Run it and lint it
In the project folder:
```powershell
npm run lint
```
Expected output (not yet run): the two npm echo lines `> slices-lab@1.0.0 lint` and `> eslint src`, then nothing. ESLint prints nothing when it finds no problems, and the exit code is 0.
```powershell
npm run dev
```
Expected result: the terminal prints a local address `http://localhost:5173/`. Open it in a browser (use `localhost`, as in the capstone). You see the heading "Slices lab", a team selector, a "Tasks" card with two checkboxes ("Upgrade the build image" unchecked, "Rotate the signing key" checked) and the text "2 tasks for Platform". Choose "Growth": one checkbox "Review the sign-up funnel" and "1 tasks for Growth" (the lesson keeps the text simple on purpose). Stop the server with Ctrl+C.

### Step 10. Break a rule on purpose
Open `src/features/tasks/TaskList.tsx` and add this line after the first import:
```tsx
import { teams } from '@/features/teams';
```
Run `npm run lint`. Typical message (not yet run; the layout and wording come from the ESLint and typescript-eslint documentation):
```text
<project>/src/features/tasks/TaskList.tsx
  2:1   error  '@/features/teams' import is restricted from being used by a pattern. Features must not import each other. Compose them in src/App.tsx.  no-restricted-imports
  2:10  error  'teams' is defined but never used  @typescript-eslint/no-unused-vars

✖ 2 problems (2 errors, 0 warnings)
```
The second line is expected: you imported `teams` and did not use it, so the TypeScript rule complains too. The first line is the boundary rule you care about. Now try `import { seedTasks } from '@/features/tasks/model';` in `src/App.tsx`: you get the `deepImport` text (plus the same unused-variable line). Remove both lines again.

## How it works
`no-restricted-imports` looks at the text of every `import` and checks it against your patterns; it knows nothing about React. That is its strength (nothing to install, fast) and its limit: it cannot see a relative import such as `../teams/teams` that climbs out of a slice, and it cannot see `import()` calls built from variables. **A boundary rule is a guard rail, not a proof.** A second line of defence is reviewing the import graph with a tool such as dependency-cruiser or `eslint-plugin-boundaries` (Going further).

The misconception to correct: "a barrel file (`index.ts`) is free". It is not. Importing one name from a barrel can pull the whole slice into a module graph (slower dev start-up, more chance of circular imports), and a bundler can only drop unused exports if the code has no side effects. Keep barrels small and **at slice level only**, never a barrel for a whole `shared` folder with 60 exports.

## Decision record (ADR)
| | |
|---|---|
| **Context** | Several teams will work in one React app; changes in one area keep breaking another. |
| **Options** | (A) folders by type; (B) feature slices with lint-enforced boundaries (this lesson); (C) npm workspaces with one package per slice; (D) Nx or Turborepo with generators and an affected-graph. |
| **Decision** | B now. Move a slice to C when two teams need separate release schedules or a different dependency set; move to D when build and lint time for the whole repo hurts. |
| **Consequences** | The boundary is only as good as the lint rule; relative-path escapes need a review habit or a second tool. Packages (C) give a hard boundary because only the `exports` of a package can be imported (lesson 02 builds one). |

## When not to use this
- A prototype or an app with one team and fewer than about 30 components: the folders cost more than they save.
- When slices are not stable yet (you are still discovering the domain): premature slices become a wrong guess you must move later. Start with one `features` folder and split when two clusters stop touching each other.

## Failure modes to review
| Failure | What it looks like | Mitigation |
|---|---|---|
| `shared` becomes a junk drawer | Every file nobody can place lands in `shared`; it imports from everywhere through props typed as `any` | Rule: code enters `shared` only when two slices already use it |
| Cross-slice data via global store | Slices read each other's state from a store, bypassing the import rule | Treat store modules as part of a slice; communicate through props or events in the app layer |
| Barrel explosion | `index.ts` re-exports `*` from 40 files | Export names explicitly (as here) |
| Relative escape | `../../teams/teams` passes the lint | Add a second rule or tool; review in pull requests |
| Rule list out of date | A new slice is not in `features`, so nothing protects it | Exercise: a check that fails when a folder under `features` is missing from the list (stretch) |

## Measurements to take (do not invent numbers)
- Count lint errors from the boundary rules per week in CI; a number that trends to zero shows the rule is respected, a number that is always zero may mean nobody turned the rule on for new slices.
- Time `npm run dev` start-up and `npm run build` before and after you introduce barrels (same machine, three runs each, write down the median).
- Count files changed per pull request that touch more than one `features/*` folder; the goal is a falling share, not a fixed number.

## Production checklist
- [ ] Every slice has an `index.ts` that lists names explicitly.
- [ ] The `features` array in `eslint.config.js` lists every folder under `src/features`.
- [ ] `npm run lint` runs in CI and blocks a merge.
- [ ] The ADR above is in the repository, with the trigger for moving to packages.

## Try it
**Rung 1, guided.** Overlay the starter files from `exercise/starter` onto your project (copy them over the same paths: `eslint.config.js`, `src/App.tsx`, `src/features/notes/NoteBox.tsx`, `src/features/notes/index.ts`). Follow the four `TODO` comments: (1) register `notes`, then run `npm run lint` and read the error; (2) fix `NoteBox` so it receives `teamName` as a prop instead of importing `teams`; (3) export `NoteBox` from the slice's `index.ts`; (4) render it in `App.tsx`. Goal: `npm run lint` prints nothing and the page shows a "Notes for Platform" card with a text area and "0 characters".

No download? Create the starter by hand. `eslint.config.js` is Step 8 with one extra comment line above `const features` (`// TODO 1: add 'notes' to this list so the new slice is protected too.`). `src/App.tsx` is Step 7 with one comment added before `</main>`:
```tsx
      <Card title="Tasks">
        <TaskList teamId={teamId} teamName={team?.name ?? 'Unknown team'} />
      </Card>
      {/* TODO 4: render the NoteBox from '@/features/notes' here and pass the team name. */}
    </main>
```
The two new files are:

**File: `src/features/notes/NoteBox.tsx`** (starter)
```tsx
import { useState } from 'react';
// TODO 2: once lint rejects this import, receive teamName as a prop (the app layer knows both slices).
import { teams } from '@/features/teams';
import { Card } from '@/shared/ui/Card';

type NoteBoxProps = { teamId: string };

export function NoteBox({ teamId }: NoteBoxProps) {
  const [note, setNote] = useState('');
  const teamName = teams.find((team) => team.id === teamId)?.name ?? 'Unknown team';

  return (
    <Card title={`Notes for ${teamName}`}>
      <label>
        Note <textarea value={note} onChange={(event) => setNote(event.target.value)} rows={3} />
      </label>
      <p>{note.length} characters</p>
    </Card>
  );
}
```

**File: `src/features/notes/index.ts`** (starter)
```typescript
// TODO 3: export NoteBox here. This file is the public API of the notes feature.
export {};
```

**Rung 2, change.** Add a fourth slice `audit` with a component `AuditLog` that shows a list of strings it receives as a prop, and render it from `App.tsx` with a fixed array of three strings of your choice (the done tasks are private to `useTasks`; rung 3 asks how to expose them). Register `audit` in the `features` list first, then try to import `@/features/teams` from `AuditLog` to see the rule fire, remove that line, and keep `npm run lint` clean.

**Rung 3, stretch (no single answer).** The `useTasks` hook keeps its own state, so `App` cannot see the finished tasks. Decide and write two sentences on each: (a) lift the state to `App`, (b) keep the hook and add an `onChange` prop to `TaskList`, (c) a shared store. Which rule of this lesson does (c) put under pressure?

<details><summary>Solution (rung 1)</summary>

**File: `eslint.config.js`** (only this line changes)
```javascript
const features = ['tasks', 'teams', 'notes'];
```

**File: `src/features/notes/NoteBox.tsx`**
```tsx
import { useState } from 'react';
import { Card } from '@/shared/ui/Card';

type NoteBoxProps = { teamName: string };

export function NoteBox({ teamName }: NoteBoxProps) {
  const [note, setNote] = useState('');

  return (
    <Card title={`Notes for ${teamName}`}>
      <label>
        Note <textarea value={note} onChange={(event) => setNote(event.target.value)} rows={3} />
      </label>
      <p>{note.length} characters</p>
    </Card>
  );
}
```

**File: `src/features/notes/index.ts`**
```typescript
export { NoteBox } from './NoteBox';
```

**File: `src/App.tsx`**
```tsx
import { useState } from 'react';
import { NoteBox } from '@/features/notes';
import { TaskList } from '@/features/tasks';
import { TeamSwitcher, teams } from '@/features/teams';
import { Card } from '@/shared/ui/Card';

export default function App() {
  const [teamId, setTeamId] = useState('platform');
  const team = teams.find((candidate) => candidate.id === teamId);
  const teamName = team?.name ?? 'Unknown team';

  return (
    <main>
      <h1>Slices lab</h1>
      <TeamSwitcher teams={teams} selectedId={teamId} onSelect={setTeamId} />
      <Card title="Tasks">
        <TaskList teamId={teamId} teamName={teamName} />
      </Card>
      <NoteBox teamName={teamName} />
    </main>
  );
}
```
The starter's `NoteBox` imported `teams` to find the name; once `notes` is registered that import is exactly the error of Step 10. Passing `teamName` from the app layer removes the dependency.
</details>

## Check yourself
1. Which import is allowed: `@/features/tasks/model` from `App.tsx`, or `@/features/tasks`? <details><summary>Answer</summary>`@/features/tasks` (the public API). The first is a deep import and fails `deepImport`.</details>
2. A block for `src/features/tasks/**` lists only one pattern. What happens to the deep-import rule for those files? <details><summary>Answer</summary>It stops applying, because a later block replaces the whole `no-restricted-imports` setting. Every block must list all its patterns.</details>
3. Predict: `src/shared/ui/Card.tsx` gets `import { teams } from '@/features/teams';`. Which message appears? <details><summary>Answer</summary>"Shared code must not depend on features." (typical message layout, see Step 10).</details>
4. Name one import that escapes the rule. <details><summary>Answer</summary>A relative path that leaves the slice, such as `../teams/teams` from `features/tasks/TaskList.tsx`.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| `npm run lint` prints nothing after you added a forbidden import | The new slice is not in `features`, or the file is outside `src` | Add the name to the `features` list; check the path under `src/` |
| Typical message: `Failed to resolve import "@/features/tasks"` from Vite | `resolve.alias` is missing or has a typo | Compare `vite.config.ts` with Step 3 |
| TypeScript reports it cannot find module `@/features/tasks` | `paths` is missing in `tsconfig.app.json` | Add `"paths": { "@/*": ["./src/*"] }` |
| The rule fires inside a slice on `@/features/tasks/model` | You used the alias inside the slice | Use `./model` inside the slice |
| `npm.ps1 cannot be loaded` (Windows) | PowerShell execution policy | Use `npm.cmd`, as in 101 lesson 01 |

## Best practice
Make an architecture rule a failing command, not a wiki page, and keep the public surface of each module as small as possible. Source: ESLint documentation, `no-restricted-imports` https://eslint.org/docs/latest/rules/no-restricted-imports

## Going further
- `eslint-plugin-boundaries` and dependency-cruiser describe allowed dependencies between element types and also report cycles; read their READMEs and compare with the 30 lines you wrote.
- Capstone connection: [capstones/web-react TDD](../../../../capstones/web-react/TDD.md), architecture rules section, uses the same layer idea (pages, hooks, shared, api).

## Summary
- You organised an app into slices with a public `index.ts` and layer rules app, features, shared.
- You enforced the rules with a generated ESLint configuration and read the error each violation produces.
- You compared folders, workspaces and a build tool in an ADR and named the failure modes (barrels, relative escapes, a junk-drawer `shared`).

## Next lesson
02. Design tokens and a shared component library: turn `shared/ui` into a real package in an npm workspace, with design tokens, theming and an `exports` map that makes the boundary hard.

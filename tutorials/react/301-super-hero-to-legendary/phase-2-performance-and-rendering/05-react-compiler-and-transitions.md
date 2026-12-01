---
track: react
level: 301
phase: 2
phase_name: performance-and-rendering
lesson: "05"
title: "React Compiler, memoization and transitions"
time: "75-95 min"
prerequisites: [react.201.3.08, react.301.1.03]
versions: { node: "26.13.1", npm: "11.20.0", react: "19.3.1", vite: "8.3.8", typescript: "5.9.3", "babel-plugin-react-compiler": "1.0.0", "@rolldown/plugin-babel": "0.3.2" }
verified: not yet run
source: source/react/301-super-hero-to-legendary/phase-2-performance-and-rendering/05-react-compiler-and-transitions/
assets: []
---

# 05. React Compiler, memoization and transitions

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
- Enable React Compiler in a Vite project, compare a compiled and an uncompiled build, and read the signs that a component was compiled.
- Explain what the compiler memoizes, what it skips (code that breaks the Rules of React) and when manual `memo`, `useMemo` and `useCallback` still make sense.
- Use `useTransition` so typing stays responsive, and explain why a transition does not help when the urgent render is itself slow.
- Plan an incremental rollout of the compiler (annotation mode, directory by directory, gating) with measurements.

## Recap
1. 201.08: what counts as "the same props" for `memo`? <details><summary>Answer</summary>Each prop is compared with `Object.is`; a new object, array or function on every render counts as a change.</details>
2. 201.08: which hook keeps typing responsive by letting a copy of a value lag behind? <details><summary>Answer</summary>`useDeferredValue`.</details>
3. Lesson 03: which ESLint plugin did you already configure with the React rules? <details><summary>Answer</summary>`eslint-plugin-react-hooks` (version 7 also contains the compiler rules).</details>

## Why it matters
In 201 you added `memo`, `useCallback` and `useMemo` by hand wherever a profile said so. That is correct but expensive: it is easy to forget, easy to get stale, and every memoized prop makes code harder to read. React Compiler is a build-time tool that adds this memoization automatically to components and hooks that follow the Rules of React. It does not make slow code fast, and it cannot compile code it cannot prove safe; it removes a class of manual work and a class of "forgot to memoize" mistakes. Transitions solve a different problem: when work **is** slow, keep the urgent part (typing) fast and let the rest lag. This lesson shows both, and shows where each fails.

## What you will build
Project `compiler-lab`: a filter box over 2000 artificially slow rows, a click counter that has nothing to do with the list, a radio switch between an urgent update and a transition, and two builds from the same source: with and without the compiler. You will predict, then observe, a 2 by 2 table of behaviours.

## Before you start
- Prerequisites: [201.08 Performance](../../201-hero-to-super-hero/phase-3-architecture-and-quality/08-performance.md), lesson 03 of this level. Node 26.13.1, npm 11.20.0, desktop Chrome or Edge with the **React Developer Tools** extension (recommended; the Profiler is the measuring tool of this lesson).
- Teaching versions (npm registry, 2026-12-01): `babel-plugin-react-compiler` 1.0.0, `@rolldown/plugin-babel` 0.3.2 (peer: Vite 8), `@babel/core` 7.29.16 with `@types/babel__core` 7.20.5 (the `@vitejs/plugin-react` README asks for Babel 7 types when you use TypeScript). The installation steps follow https://react.dev/learn/react-compiler/installation for Vite with `@vitejs/plugin-react` 6.
- Time: 75-95 minutes. Folder `code101/react301/lesson05`.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/react/301-super-hero-to-legendary/phase-2-performance-and-rendering/05-react-compiler-and-transitions/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- No `package-lock.json` is supplied; `npm install` creates it.
- Tests are not part of this track; the Profiler, the console and the build output are the checks.

## Steps

### Step 1. What the compiler does, in one picture
You write plain components. The compiler rewrites each one so that every value and every piece of JSX is cached until the inputs that produced it change. From the React documentation, the compiled shape of `function MyApp() { return <div>Hello World</div>; }` is:
```javascript
import { c as _c } from "react/compiler-runtime";
export default function MyApp() {
  const $ = _c(1);
  let t0;
  if ($[0] === Symbol.for("react.memo_cache_sentinel")) {
    t0 = <div>Hello World</div>;
    $[0] = t0;
  } else {
    t0 = $[0];
  }
  return t0;
}
```
`_c(1)` asks React for a cache with one slot; the code computes the JSX once and reuses it. Because React skips a component whose JSX element object is **the same object** as last time, a parent that re-renders for an unrelated reason no longer forces this child to render.

Two rules follow. (1) The compiler only trusts code that follows the Rules of React (pure render, no mutation of props and state, hooks at the top level). When it finds a violation it **skips that component** and leaves it as written; the ESLint rules tell you which ones. (2) It is an optimisation, not a contract: your app must work with and without it (you will test exactly that).

### Step 2. Folders and the package file
Windows PowerShell:
```powershell
New-Item -ItemType Directory -Force "$HOME/code101/react301/lesson05/src"
Set-Location "$HOME/code101/react301/lesson05"
```
macOS/Linux:
```bash
mkdir -p "$HOME/code101/react301/lesson05/src"
cd "$HOME/code101/react301/lesson05"
```

**File: `package.json`**
```json
{
  "name": "compiler-lab",
  "private": true,
  "version": "1.0.0",
  "type": "module",
  "scripts": {
    "dev": "vite",
    "dev:nocompiler": "vite --mode nocompiler",
    "build": "tsc -b && vite build",
    "build:nocompiler": "tsc -b && vite build --mode nocompiler --outDir dist-nocompiler",
    "lint": "eslint src",
    "preview": "vite preview"
  },
  "dependencies": {
    "react": "19.3.1",
    "react-dom": "19.3.1"
  },
  "devDependencies": {
    "@babel/core": "7.29.16",
    "@eslint/js": "9.39.5",
    "@rolldown/plugin-babel": "0.3.2",
    "@types/babel__core": "7.20.5",
    "@types/node": "26.6.6",
    "@types/react": "19.3.0",
    "@types/react-dom": "19.3.0",
    "@vitejs/plugin-react": "6.3.0",
    "babel-plugin-react-compiler": "1.0.0",
    "eslint": "9.39.5",
    "eslint-plugin-react-hooks": "7.1.1",
    "globals": "17.14.0",
    "typescript": "5.9.3",
    "typescript-eslint": "8.74.0",
    "vite": "8.3.8"
  }
}
```
A Vite **mode** is just a label. `--mode nocompiler` has no built-in meaning; `vite.config.ts` below reads it to leave the compiler out. A build with another mode is still a production build. `--outDir dist-nocompiler` keeps the two outputs apart so you can compare their sizes.

Run `npm install`. Files **identical to lesson 01 Step 3** (copy them): `tsconfig.json`, `tsconfig.app.json`, `tsconfig.node.json`, `src/main.tsx`. Differences: none.

**File: `.gitignore`**
```text
node_modules
dist
dist-nocompiler
.env
*.log
*.tsbuildinfo
```

**File: `index.html`**
```html
<!doctype html>
<html lang="en">
  <head>
    <meta charset="UTF-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>Compiler lab</title>
  </head>
  <body>
    <div id="root"></div>
    <script type="module" src="/src/main.tsx"></script>
  </body>
</html>
```

### Step 3. Build configuration and lint
**File: `vite.config.ts`**
```typescript
import babel from '@rolldown/plugin-babel';
import react, { reactCompilerPreset } from '@vitejs/plugin-react';
import { defineConfig } from 'vite';

// `--mode nocompiler` builds the same code without React Compiler, so you can compare.
export default defineConfig(({ mode }) => ({
  plugins: [
    react(),
    ...(mode === 'nocompiler' ? [] : [babel({ presets: [reactCompilerPreset()] })]),
  ],
  server: { host: 'localhost', port: 5173, strictPort: true },
}));
```
`@vitejs/plugin-react` 6 no longer runs Babel itself (it uses a faster transformer). `@rolldown/plugin-babel` runs Babel only where you ask, and `reactCompilerPreset()` is the helper from the React plugin that applies `babel-plugin-react-compiler` to files that look like components or hooks. `reactCompilerPreset({ compilationMode: 'annotation' })` would compile only functions marked with the `"use memo"` directive: the safest way to start in an existing code base (see the rollout plan below).

**File: `eslint.config.js`**
```javascript
import js from '@eslint/js';
import { defineConfig, globalIgnores } from 'eslint/config';
import reactHooks from 'eslint-plugin-react-hooks';
import globals from 'globals';
import tseslint from 'typescript-eslint';

export default defineConfig([
  globalIgnores(['dist', 'dist-nocompiler']),
  js.configs.recommended,
  tseslint.configs.recommended,
  reactHooks.configs.flat.recommended,
  { files: ['src/**/*.{ts,tsx}'], languageOptions: { globals: globals.browser } },
]);
```
`reactHooks.configs.flat.recommended` in version 7 includes the compiler's rules (for example `react-hooks/immutability`, `react-hooks/purity`, `react-hooks/refs`). A component that breaks one of them cannot be optimised: lint shows you where compilation will be skipped.

### Step 4. The slow list
**File: `src/data.ts`**
```typescript
export type Item = { id: number; label: string };

const words = ['alpha', 'bravo', 'charlie', 'delta', 'echo', 'foxtrot', 'golf', 'hotel'];

export function makeItems(count: number): Item[] {
  return Array.from({ length: count }, (_, index) => ({
    id: index + 1,
    label: `${words[index % words.length] ?? 'item'} ${index + 1}`,
  }));
}
```
`makeItems(2000)` gives 250 items per word, labelled for example `alpha 1`, `bravo 2`.

**File: `src/slow.ts`**
```typescript
// Teaching device: makes a row artificially slow. Real cost depends on your computer.
export function burn(milliseconds: number): void {
  const start = performance.now();
  while (performance.now() - start < milliseconds) {
    // wait
  }
}
```
Each row waits 0.2 ms while rendering, so drawing all 2000 rows has a visible cost. This is a **fake** cost chosen to make the effect visible; the lesson never claims a real figure.

**File: `src/ResultList.tsx`**
```tsx
import { useEffect } from 'react';
import type { Item } from './data';
import { burn } from './slow';

type ResultListProps = { items: Item[]; query: string };

function Row({ label }: { label: string }) {
  burn(0.2);
  return <li>{label}</li>;
}

export function ResultList({ items, query }: ResultListProps) {
  const needle = query.trim().toLowerCase();
  const visible = items
    .filter((item) => item.label.toLowerCase().includes(needle))
    .sort((a, b) => a.label.localeCompare(b.label));

  useEffect(() => {
    console.info(`ResultList committed: ${visible.length} rows for "${query}"`);
  });

  return (
    <ul className="results">
      {visible.map((item) => (
        <Row key={item.id} label={item.label} />
      ))}
    </ul>
  );
}
```
There is **no** `memo`, `useMemo` or `useCallback` anywhere in this lesson's source. The `useEffect` has no dependency array on purpose: it runs after every commit of `ResultList`, so a log line means "this component really rendered and was applied". If React skips the component, nothing is logged. `.filter(...)` creates a new array, so calling `.sort` on it does not change the parent's `items`.

### Step 5. The app
**Predict before you run:** you have two builds (compiler on and off) and two update modes (transition and urgent). For each of the four combinations, answer: (a) is typing in the filter box smooth? (b) is clicking the counter smooth? Write a 2 by 2 table, then compare with Step 8.

**File: `src/App.tsx`**
```tsx
import { useState, useTransition, type ChangeEvent } from 'react';
import { makeItems } from './data';
import { ResultList } from './ResultList';

type Mode = 'transition' | 'urgent';

const items = makeItems(2000);

export default function App() {
  const [mode, setMode] = useState<Mode>('transition');
  const [text, setText] = useState('');
  const [query, setQuery] = useState('');
  const [clicks, setClicks] = useState(0);
  const [isPending, startTransition] = useTransition();

  function onChange(event: ChangeEvent<HTMLInputElement>) {
    const next = event.target.value;
    setText(next);
    if (mode === 'urgent') {
      setQuery(next);
    } else {
      startTransition(() => setQuery(next));
    }
  }

  return (
    <main>
      <h1>Compiler lab</h1>
      <fieldset>
        <legend>Update mode for the list</legend>
        <label>
          <input
            type="radio"
            name="mode"
            checked={mode === 'transition'}
            onChange={() => setMode('transition')}
          />{' '}
          Transition (low priority)
        </label>{' '}
        <label>
          <input
            type="radio"
            name="mode"
            checked={mode === 'urgent'}
            onChange={() => setMode('urgent')}
          />{' '}
          Urgent (same priority as typing)
        </label>
      </fieldset>
      <p>
        <label htmlFor="filter">Filter</label> <input id="filter" value={text} onChange={onChange} />
      </p>
      <p>
        <button type="button" onClick={() => setClicks(clicks + 1)}>
          Clicks: {clicks}
        </button>{' '}
        <span>{isPending ? 'Updating the list...' : 'List is up to date'}</span>
      </p>
      <ResultList items={items} query={query} />
    </main>
  );
}
```
The input needs **two** pieces of state. `text` is what the box shows and must update immediately (a controlled input that lags feels broken). `query` drives the slow list; in transition mode it is set inside `startTransition`, which tells React: "this update may be interrupted by more urgent work and can wait". `isPending` is true while that update is waiting. The pending text is deliberately **not** a live region: it would flip on every keystroke and a screen reader would announce each flip (the announcement spam of lesson 03). If the wait mattered to a screen-reader user, announce the outcome once, when it finishes.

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

fieldset {
  margin: 1rem 0;
}

input[type='text'],
#filter {
  font: inherit;
  padding: 0.4rem;
}

button {
  font: inherit;
  padding: 0.4rem 0.8rem;
}

.results {
  max-height: 20rem;
  overflow: auto;
  margin: 1rem 0;
  padding: 0.5rem 1rem 0.5rem 2rem;
  border: 1px solid #6b7785;
  border-radius: 0.5rem;
}

:focus-visible {
  outline: 3px solid light-dark(#0759aa, #8ec5ff);
  outline-offset: 2px;
}
```

### Step 6. Lint, then run with the compiler
```powershell
npm run lint
```
Expected output (not yet run): the npm echo lines and nothing else.
```powershell
npm run dev
```
Open `http://localhost:5173/` and the browser console. Expected: the page shows "Compiler lab", the mode switch (transition selected), the Filter box, "Clicks: 0", "List is up to date" and a long list that starts with `alpha 1` (the list is sorted by text). The console shows `ResultList committed: 2000 rows for ""`; in development React's Strict Mode runs effects twice, so you may see that line twice.

Open React DevTools, the **Components** tab: the components compiled by React Compiler show a "Memo ✨" badge (the React documentation describes this as the check that the compiler works). If no component shows it, see Common mistakes.

### Step 7. Run the same code without the compiler
Stop the server and start the other mode:
```powershell
npm run dev:nocompiler
```
Reload. Same page; DevTools shows no ✨ badge.

### Step 8. The observations
For each combination, click the counter ten times and type `alpha` letter by letter. Mark the table you predicted:

| Build | Mode | Click the counter | Type in the box |
|---|---|---|---|
| compiler | transition | list is **skipped**: no log line, button reacts immediately | input updates at once; list catches up; "Updating the list..." shows while waiting |
| compiler | urgent | skipped, immediate | every keystroke renders the list in the same pass: typing stutters |
| no compiler | transition | `ResultList committed...` is logged for every click and the click feels slow | each keystroke first re-renders the whole list with the **old** query (nothing is memoized), so typing still stutters |
| no compiler | urgent | slow | slow |

This table is derived by reading the code (it is not a measurement; your machine decides how big "slow" is). In development, Strict Mode renders every component twice to expose impure code, so each `Row` waits twice and everything feels slower than in a production build (`npm run build`, then `npm run preview`). Three things to notice in the console: with the compiler, clicking the counter adds **no** `ResultList committed` line, because the compiler cached `<ResultList items={items} query={query} />` and React reused the previous element. After typing `alpha` and waiting, the last line is `ResultList committed: 250 rows for "alpha"`. In transition mode some intermediate queries may never be logged: React drops renders that were interrupted by newer typing.

**The lesson in one sentence:** a transition only helps if the urgent part is cheap. In the uncompiled build the urgent render of `App` re-renders the slow list anyway; the compiler (or a manual `memo`) is what makes the urgent part cheap.

### Step 9. Compare the production builds
Stop the dev server. In the project folder:
```powershell
npm run build
npm run build:nocompiler
```
Expected result: both end with Vite's list of output files, written to `dist` and `dist-nocompiler`. Compare the two JavaScript sizes printed by Vite (raw and gzip). The compiled build usually contains extra memoization code and the runtime import; whether it is bigger, equal or smaller overall depends on your code, so **write down your own two numbers** (this lesson prints none).

Optional check that the compiler ran: count how often the cache check appears. React's own code contains the string `react.memo_cache_sentinel` (it implements the cache), so a bare "does it match" test cannot tell the builds apart; the compiled components add one occurrence per cached value, so the **count** is much higher in the compiled build. Windows PowerShell:
```powershell
(Select-String -Path dist/assets/*.js -Pattern "react.memo_cache_sentinel" -SimpleMatch -AllMatches | ForEach-Object { $_.Matches.Count } | Measure-Object -Sum).Sum
(Select-String -Path dist-nocompiler/assets/*.js -Pattern "react.memo_cache_sentinel" -SimpleMatch -AllMatches | ForEach-Object { $_.Matches.Count } | Measure-Object -Sum).Sum
```
macOS/Linux:
```bash
grep -o "react.memo_cache_sentinel" dist/assets/*.js | wc -l
grep -o "react.memo_cache_sentinel" dist-nocompiler/assets/*.js | wc -l
```
Expected: the first number is clearly larger than the second (write both down; this lesson prints none). If they are equal, the compiler did not run: check `vite.config.ts` and that you did not build in the `nocompiler` mode twice.

### Step 10. The manual alternative
In the **uncompiled** mode, add `memo` to see the same effect by hand. Change `ResultList.tsx` temporarily:
```tsx
import { memo, useEffect } from 'react';
// ...
export const ResultList = memo(function ResultList({ items, query }: ResultListProps) {
  // same body as before
});
```
Run `npm run dev:nocompiler`: clicking the counter now logs nothing, like the compiler build. This is what you wrote in 201.08. The compiler does the same for every component without the wrapper, including values inside components that you would have forgotten. Undo the edit afterwards.

## How it works
- **Cache per component.** `_c(n)` gives each component instance an array of slots. Every expression that depends only on props, state or earlier cached values is stored with a check of its inputs.
- **Same element, skipped render.** React bails out of a child whose element is referentially the same as in the last render. The compiler provides that sameness; you used to provide it with `memo` and stable props.
- **Skipped components.** If a component mutates its props (`items.sort()` on a prop), reads a ref while rendering, or breaks the rules of hooks, the compiler leaves it alone. Nothing breaks; you just do not get the benefit. The exercise makes you cause and fix one.
- **Opt out.** `"use no memo"` as the first statement of a function excludes it (a temporary tool: write the reason and a ticket).

The misconception to correct: "with the compiler I never need `useMemo` or `useCallback` again". They remain useful as an **escape hatch**: for an expensive pure calculation you want to keep across renders even if the compiler skips the component; for a value that must keep its identity because an effect or a third-party library depends on it. The compiler memoizes what it can see in React code; it cannot reason about what a library does with your object.

## Decision record (ADR)
| | |
|---|---|
| **Context** | Screens re-render too much; the code base has few and inconsistent `memo` calls. |
| **Options** | (A) hand memoization where a profile shows pain (201.08); (B) React Compiler for everything; (C) React Compiler in annotation mode, then widening; (D) split state so less re-renders (colocate state, lesson 01 slices). |
| **Decision** | D first (free), then C with a measurement per widened area, B when lint is clean and the Profiler shows no regression. Manual memoization stays only with a comment explaining what it protects. |
| **Consequences** | Build time and bundle size change a little (measure); a compiler bug is possible, so keep the `"use no memo"` escape and a rollback switch (the `nocompiler` mode in this lesson is the minimal version). |

## Rollout plan (the React documentation's three approaches)
1. **Directory by directory:** apply the compiler to `src/features/new-things` first (Babel overrides in the documentation; here, a filter on the preset).
2. **Annotation mode:** `reactCompilerPreset({ compilationMode: 'annotation' })` and add `"use memo"` to the functions you choose.
3. **Gating:** wrap compiled output in a run-time feature flag (the `gating` option) to compare users with and without it in production.

## When not to use this
- Code that breaks the Rules of React deliberately (mutating shared objects, reading mutable globals in render): fix it first; the compiler will skip it.
- Libraries that need referential identity from your own objects in a way the compiler cannot see (some imperative widgets): test them with the compiler on.
- Teams that cannot afford a build-pipeline change this quarter: manual `memo` at the two or three real hotspots is fine.
- Never use a transition to hide slow work you could remove; use it to keep urgent input fast when the work is unavoidable.

## Failure modes to review
| Failure | What it looks like | Mitigation |
|---|---|---|
| Silent skips | Large components never get the "Memo ✨" badge | Fix the lint findings from `react-hooks/*` rules; track the share of compiled components |
| Hidden dependence on re-rendering | A component only worked because something re-rendered every time | Test with the compiler on and off (this lesson's two modes) |
| Stale data in a transition | The list shows the old query for a moment | Show a pending state (`isPending`), as here |
| Tearing in third-party stores | A non-React store updates mid-render | Use `useSyncExternalStore` (201.03) |
| Compiler version drift | A new compiler release changes memoization | Pin the version (as here), upgrade deliberately and re-measure |
| Transition without a cheap urgent path | Typing still lags | Make the urgent render cheap (compiler, `memo`, smaller subtree) |

## Measurements to take (do not invent numbers)
- React DevTools **Profiler**: record "click the counter ten times" in both builds; write down the commit durations and the list of components that rendered.
- Browser **Performance** panel: record a typing session; read the longest task and the Interaction to Next Paint figure (lesson 06 and 08 measure it in the field).
- Gzip size of the main JavaScript file with and without the compiler (Step 9) and `npm run build` time, three runs each, median.
- The share of components with the "Memo ✨" badge, and the number of lint findings from `react-hooks/*` before and after cleanup.

## Production checklist
- [ ] Compiler version pinned; upgrade is a reviewed change with a before/after profile.
- [ ] `react-hooks` lint rules are errors in CI.
- [ ] The app was tested with the compiler off (rollback path exists).
- [ ] Manual `memo`, `useMemo` and `useCallback` each carry a comment saying what they protect.
- [ ] Interaction latency for the three slowest interactions is measured on a mid-range device, not only on a developer machine.

## Try it
**Rung 1, guided.** Overlay `exercise/starter/src/ResultList.tsx` onto your project. It sorts the parent's array **in place** (`TODO 1`). Run `npm run lint` and read the finding (the rule is one of the compiler rules in `react-hooks`); fix it so the output does not change and lint is clean. Then check in DevTools that `ResultList` has the "Memo ✨" badge again. Goal: no lint errors and a badge.

No download? In Step 4's `ResultList`, replace the `const visible = ...` statement (three lines) by exactly these lines, run lint, then restore the original:
```tsx
  // TODO 1: sort() changes the array it is called on, and `items` belongs to the parent.
  // Run `npm run lint`, read the message, then fix it without changing the output.
  items.sort((a, b) => a.label.localeCompare(b.label));
  const visible = items.filter((item) => item.label.toLowerCase().includes(needle));
```

**Rung 2, change.** Add a second component `Counter` that owns its own click state and starts with the directive `"use no memo"`. In DevTools compare its badge with the other components. Why does a component that owns its own state not need the compiler to avoid re-rendering the list?

**Rung 3, stretch (no single answer).** Write a rollout plan for a 400-component app: which directories first, which metric gates each step, when you stop, and who can switch the compiler off in production. Decide between a build-time rollback and a run-time flag and justify the cost.

<details><summary>Solution (rung 1)</summary>

**File: `src/ResultList.tsx`** (the changed part)
```tsx
  const visible = [...items]
    .sort((a, b) => a.label.localeCompare(b.label))
    .filter((item) => item.label.toLowerCase().includes(needle));
```
`[...items]` makes a **copy**, so `sort` changes the copy and the parent's array stays untouched. Typical lint message for the starter (not yet run): a finding from `react-hooks/immutability` saying that props or hook arguments must not be modified. The compiler skipped `ResultList` while the mutation was there; after the fix it compiles it.
</details>

## Check yourself
1. Why does clicking the counter log nothing in the compiled build? <details><summary>Answer</summary>The compiler cached the JSX element for `ResultList` with its inputs `items` and `query`; they did not change, so React reuses the element and skips the component.</details>
2. Predict: uncompiled build, transition mode, you type one character. What renders first? <details><summary>Answer</summary>The urgent update (`text`): `App` re-renders and, without memoization, re-renders `ResultList` with the old query as well, which is the slow part; then the transition render with the new query.</details>
3. What does the compiler do with a component that mutates its props? <details><summary>Answer</summary>It skips that component (leaves it as written); lint shows the reason.</details>
4. Give one remaining use of `useMemo` with the compiler. <details><summary>Answer</summary>Keeping the identity of a value that an effect or a third-party library depends on, or caching a heavy calculation in a component the compiler skipped.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| No "Memo ✨" badge on any component | DevTools extension missing, or you are in `dev:nocompiler`, or the preset is not in `vite.config.ts` | Check the three; restart the dev server |
| Typical message: `Cannot find module '@rolldown/plugin-babel'` | `npm install` was skipped or failed | Run `npm install` |
| Typical TypeScript error about missing types for `@babel/core` in `vite.config.ts` | `@types/babel__core` missing | Install it as in `package.json` |
| Typing is still slow in transition mode in the uncompiled build | The urgent render re-renders the slow list | Memoize (compiler or `memo`); see Step 8 |
| The list never updates | You called `setQuery` outside `startTransition` and expected a pending state; or `mode` is stuck | Read `onChange` in Step 5 |
| `npm.ps1 cannot be loaded` (Windows) | Execution policy | Use `npm.cmd` |

## Best practice
Adopt the compiler incrementally, keep the Rules of React as lint errors, and measure before and after each widening step. Source: React documentation, React Compiler: Installation and Incremental Adoption https://react.dev/learn/react-compiler/installation

## Going further
- Debugging and compiler options: https://react.dev/learn/react-compiler/debugging and https://react.dev/reference/react-compiler/configuration
- `useTransition` reference: https://react.dev/reference/react/useTransition
- Lesson 06 adds virtualization, so a slow list renders only what is visible instead of hiding the cost.

## Summary
- You enabled React Compiler in Vite, built with and without it, and read the badge and the build output.
- You explained what the compiler skips and where manual memoization is still the right tool.
- You used a transition for typing and showed that it needs a cheap urgent render.
- You wrote an incremental rollout plan with measurements and an ADR.

## Next lesson
06. Virtualization, code splitting and bundle budgets: render only what is visible, load only what is needed, and make the build fail when it grows past a budget.

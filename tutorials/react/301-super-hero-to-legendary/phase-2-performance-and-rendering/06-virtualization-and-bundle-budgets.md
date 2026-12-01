---
track: react
level: 301
phase: 2
phase_name: performance-and-rendering
lesson: "06"
title: "Virtualization, code splitting and bundle budgets"
time: "70-90 min"
prerequisites: [react.301.2.05]
versions: { node: "26.13.1", npm: "11.20.0", react: "19.3.1", vite: "8.3.8", typescript: "5.9.3", "@tanstack/react-virtual": "3.14.31" }
verified: not yet run
source: source/react/301-super-hero-to-legendary/phase-2-performance-and-rendering/06-virtualization-and-bundle-budgets/
assets: []
---

# 06. Virtualization, code splitting and bundle budgets

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
- Render a 20,000-row list with `@tanstack/react-virtual` and explain what a virtualized list gives up (find in page, simple semantics).
- Split code with `lazy` and a dynamic `import()`, and explain the difference between **initial** and **lazy** JavaScript.
- Write a bundle budget as a command that fails a build, reading Vite's manifest.
- Choose between virtualization, pagination, `content-visibility` and doing nothing, using measurements.

## Recap
1. Lesson 05: why does a transition not help when the urgent render is slow? <details><summary>Answer</summary>The urgent update still has to render before anything else; if it re-renders the slow list, typing stays slow.</details>
2. 201.08: what does `lazy` need around it? <details><summary>Answer</summary>A `Suspense` boundary that shows a fallback while the chunk loads.</details>

## Why it matters
Two costs hit users first: how much JavaScript they must download and run before the page works, and how much work the browser does for what is on screen. A 20,000-row list creates 20,000 elements, but a screen shows about a dozen. A report panel that opens on a click does not belong in the first download. Both fixes are easy to apply once and easy to lose again, because nothing fails when a developer imports a heavy library at the top of a file. A **budget** turns "keep it small" into a failing command.

## What you will build
Project `budget-lab`: a list of 20,000 rows with a switch between a virtualized and a plain list, a "Show report" button that loads a lazy chunk, and a Node script `check-budget.mjs` that reads `dist/.vite/manifest.json`, computes gzip sizes and fails when the initial JavaScript is over its limit, when a lazy chunk is over its limit, or when the report is no longer a lazy chunk.

## Before you start
- Prerequisites: [lesson 05](05-react-compiler-and-transitions.md), 201.08. Node 26.13.1, npm 11.20.0. A Chromium browser with DevTools.
- Teaching version read from the npm registry on 2026-12-01: `@tanstack/react-virtual` 3.14.31.
- Time: 70-90 minutes. Folder `code101/react301/lesson06`.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/react/301-super-hero-to-legendary/phase-2-performance-and-rendering/06-virtualization-and-bundle-budgets/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- No `package-lock.json` is supplied; `npm install` creates it.
- Tests are not part of this track; the budget command and the browser are the checks.

## Steps

### Step 1. Choose the tool for the problem
| Problem | Tool | Gives up |
|---|---|---|
| Thousands of rows, all needed in one scrolling list | **Virtualization** (this lesson) | Find in page (Ctrl+F) only sees rendered rows; select-all and print; simple accessibility semantics |
| Thousands of rows, a user rarely needs all | **Pagination or "load more"** (201.10) | One scroll; needs server support |
| Many sections that are long but static | CSS `content-visibility: auto` (skips rendering of off-screen boxes) | Layout size can jump; support differs by browser |
| Code the first screen does not need | **Code splitting** (`lazy`, dynamic `import()`) | One more request later; a loading state |
| Everything is fast enough | **Nothing** | Nothing: write it in the ADR |

### Step 2. Folders and project files
Windows PowerShell:
```powershell
New-Item -ItemType Directory -Force "$HOME/code101/react301/lesson06/src", "$HOME/code101/react301/lesson06/scripts"
Set-Location "$HOME/code101/react301/lesson06"
```
macOS/Linux:
```bash
mkdir -p "$HOME/code101/react301/lesson06/src" "$HOME/code101/react301/lesson06/scripts"
cd "$HOME/code101/react301/lesson06"
```

**File: `package.json`**
```json
{
  "name": "budget-lab",
  "private": true,
  "version": "1.0.0",
  "type": "module",
  "scripts": {
    "dev": "vite",
    "build": "tsc -b && vite build",
    "check": "node scripts/check-budget.mjs",
    "build:check": "npm run build && npm run check",
    "preview": "vite preview"
  },
  "dependencies": {
    "@tanstack/react-virtual": "3.14.31",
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
Run `npm install`. Files **identical to lesson 01 Step 3** (copy them): `.gitignore`, `tsconfig.json`, `tsconfig.app.json`, `tsconfig.node.json`, `src/main.tsx`. Differences: none.

**File: `index.html`**
```html
<!doctype html>
<html lang="en">
  <head>
    <meta charset="UTF-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>Budget lab</title>
  </head>
  <body>
    <div id="root"></div>
    <script type="module" src="/src/main.tsx"></script>
  </body>
</html>
```

**File: `vite.config.ts`**
```typescript
import react from '@vitejs/plugin-react';
import { defineConfig } from 'vite';

export default defineConfig({
  plugins: [react()],
  build: { manifest: true },
  server: { host: 'localhost', port: 5173, strictPort: true },
});
```
`build.manifest: true` makes Vite write `dist/.vite/manifest.json`: for every chunk, its file name, whether it is an entry (`isEntry`) or a dynamic one (`isDynamicEntry`), and which chunks it imports statically (`imports`). The budget script reads it.

### Step 3. The data and the two lists
**File: `src/data.ts`**
```typescript
export type Row = { id: number; title: string; status: 'open' | 'done' | 'blocked' };

const statuses = ['open', 'done', 'blocked'] as const;

export function makeRows(count: number): Row[] {
  return Array.from({ length: count }, (_, index) => ({
    id: index + 1,
    title: `Task ${index + 1}`,
    status: statuses[index % 3] ?? 'open',
  }));
}
```

**Predict before you run:** with 20,000 rows and a 24 rem tall scroller, roughly how many `<div class="row">` elements exist in the page when the virtualized list is shown? Write a guess (a dozen, a hundred, a thousand?), then read the number on the page in Step 5.

**File: `src/VirtualList.tsx`**
```tsx
import { useVirtualizer } from '@tanstack/react-virtual';
import { useRef } from 'react';
import type { Row } from './data';

type VirtualListProps = { rows: Row[] };

const rowHeight = 36;

export function VirtualList({ rows }: VirtualListProps) {
  const scrollRef = useRef<HTMLDivElement>(null);
  const virtualizer = useVirtualizer({
    count: rows.length,
    getScrollElement: () => scrollRef.current,
    estimateSize: () => rowHeight,
    overscan: 8,
  });
  const items = virtualizer.getVirtualItems();

  return (
    <>
      <p>
        Rows in the page: {items.length} of {rows.length}
      </p>
      <div
        ref={scrollRef}
        className="scroller"
        tabIndex={0}
        role="list"
        aria-label="Tasks (virtualized)"
      >
        <div style={{ height: virtualizer.getTotalSize(), position: 'relative' }}>
          {items.map((item) => {
            const row = rows[item.index];
            if (!row) return null;
            return (
              <div
                key={item.key}
                role="listitem"
                aria-posinset={item.index + 1}
                aria-setsize={rows.length}
                className="row"
                style={{
                  position: 'absolute',
                  top: 0,
                  left: 0,
                  width: '100%',
                  height: item.size,
                  transform: `translateY(${item.start}px)`,
                }}
              >
                {row.title} <span className="status">{row.status}</span>
              </div>
            );
          })}
        </div>
      </div>
    </>
  );
}
```
How it works: the outer `div` (`scrollRef`) is the scroll container with a fixed height (CSS `.scroller`). Inside, one tall `div` has the height of **all** rows together (`getTotalSize()`), so the scrollbar is the right size. `getVirtualItems()` returns only the rows near the visible area plus `overscan` (8) extra on each side, and each is positioned with `translateY`. `estimateSize` is a guess for the height of a row; with fixed-height rows (36 px, set in `.row`) it is exact; for variable heights the library can measure rows, which costs more.

Accessibility choices: the list is focusable (`tabIndex={0}`, with a name) so keyboard users can scroll it with the arrow keys; `role="list"`/`listitem` with `aria-posinset` and `aria-setsize` tell a screen reader the real position and the full count although most rows are not in the page. The counter text is a normal paragraph, **not** a live region: it changes while scrolling and would flood a screen reader.

**File: `src/PlainList.tsx`**
```tsx
import type { Row } from './data';

type PlainListProps = { rows: Row[] };

export function PlainList({ rows }: PlainListProps) {
  return (
    <>
      <p>
        Rows in the page: {rows.length} of {rows.length}
      </p>
      <div className="scroller" tabIndex={0} role="list" aria-label="Tasks (all rows)">
        {rows.map((row) => (
          <div key={row.id} role="listitem" className="row" style={{ height: 36 }}>
            {row.title} <span className="status">{row.status}</span>
          </div>
        ))}
      </div>
    </>
  );
}
```

### Step 4. The lazy report and the app
**File: `src/ReportPanel.tsx`**
```tsx
import type { Row } from './data';

type ReportPanelProps = { rows: Row[] };

export default function ReportPanel({ rows }: ReportPanelProps) {
  const counts = { open: 0, done: 0, blocked: 0 };
  for (const row of rows) {
    counts[row.status] += 1;
  }

  return (
    <section aria-labelledby="report-heading">
      <h2 id="report-heading">Report</h2>
      <table>
        <thead>
          <tr>
            <th scope="col">Status</th>
            <th scope="col">Tasks</th>
          </tr>
        </thead>
        <tbody>
          <tr>
            <th scope="row">Open</th>
            <td>{counts.open}</td>
          </tr>
          <tr>
            <th scope="row">Done</th>
            <td>{counts.done}</td>
          </tr>
          <tr>
            <th scope="row">Blocked</th>
            <td>{counts.blocked}</td>
          </tr>
        </tbody>
      </table>
    </section>
  );
}
```
The component is a **default export** because `lazy` needs a module whose default export is the component. It is small on purpose: the lesson is about the mechanism; a real report would import a charting library, which is exactly what should not land in the first download.

**File: `src/App.tsx`**
```tsx
import { lazy, Suspense, useState } from 'react';
import { makeRows } from './data';
import { PlainList } from './PlainList';
import { VirtualList } from './VirtualList';

const ReportPanel = lazy(() => import('./ReportPanel'));

const rows = makeRows(20000);

export default function App() {
  const [virtualized, setVirtualized] = useState(true);
  const [showReport, setShowReport] = useState(false);

  return (
    <main>
      <h1>Budget lab</h1>
      <p>
        <label>
          <input
            type="checkbox"
            checked={virtualized}
            onChange={(event) => setVirtualized(event.target.checked)}
          />{' '}
          Virtualize the list
        </label>
      </p>
      {virtualized ? <VirtualList rows={rows} /> : <PlainList rows={rows} />}
      <p>
        <button type="button" onClick={() => setShowReport(!showReport)}>
          {showReport ? 'Hide report' : 'Show report'}
        </button>
      </p>
      {showReport ? (
        <Suspense fallback={<p>Loading the report...</p>}>
          <ReportPanel rows={rows} />
        </Suspense>
      ) : null}
    </main>
  );
}
```
`import('./ReportPanel')` is the split point: the bundler makes a separate file for `ReportPanel` and everything only it imports, and loads it the first time the component is drawn (here, on the first click of "Show report").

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

.scroller {
  height: 24rem;
  overflow: auto;
  border: 1px solid #6b7785;
  border-radius: 0.5rem;
}

.row {
  box-sizing: border-box;
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 0 0.75rem;
  border-bottom: 1px solid #6b7785;
}

.status {
  font-size: 0.875rem;
}

button {
  font: inherit;
  padding: 0.4rem 0.8rem;
}

table {
  border-collapse: collapse;
}

th,
td {
  border: 1px solid #6b7785;
  padding: 0.3rem 0.6rem;
  text-align: left;
}

:focus-visible {
  outline: 3px solid light-dark(#0759aa, #8ec5ff);
  outline-offset: 2px;
}
```

### Step 5. Run it and look
```powershell
npm run dev
```
Open `http://localhost:5173/`. Expected: heading "Budget lab", a checked "Virtualize the list" box, the text "Rows in the page: N of 20000" where N is a small number (the answer to the prediction; read it yourself), a scrolling list starting with "Task 1" and the status "open", and a "Show report" button. Scroll to the bottom: the last row is "Task 20000" with the status `done` (its index is 19999, and 19999 divided by 3 leaves remainder 1, the second word of the status list).

Open DevTools, Elements tab, and count the `.row` elements: they match N. Scroll: N stays about the same while the titles change.

Now untick "Virtualize the list". Expected: the text reads "Rows in the page: 20000 of 20000" and the browser needs noticeably longer to draw; scrolling may feel heavier (your machine decides how much). Record the two situations in the Performance panel (record, scroll, stop) and write down the scripting plus rendering time for each: these are **your** measurements.

Click "Show report": a short "Loading the report..." may flash, then a table with Open 6667, Done 6667, Blocked 6666 (20,000 rows: indexes with remainder 0, 1, 2 are 6667, 6667 and 6666). In the Network tab you see a new JavaScript file requested on that click (the lazy chunk).

### Step 6. The budget
**File: `budget.json`**
```json
{
  "initialJsGzipBytes": 250000,
  "lazyChunkGzipBytes": 100000,
  "mustBeLazy": ["src/ReportPanel.tsx"]
}
```
- `initialJsGzipBytes`: 250,000 bytes is the "initial JavaScript under 250 kB gzip" target of the capstone TDD (section 3.3). It is a **policy**, not a measurement: after your first real build, set it to a value a little above what you measured and tighten over time.
- `lazyChunkGzipBytes`: an illustrative ceiling for any single lazy chunk. Choose yours from your own measurements.
- `mustBeLazy`: sources that must stay behind a dynamic `import()`. A heavy panel that someone later imports statically would silently move into the first download; this list catches it.

**File: `scripts/check-budget.mjs`**
```javascript
import { readFile } from 'node:fs/promises';
import { gzipSync } from 'node:zlib';

const budget = JSON.parse(await readFile(new URL('../budget.json', import.meta.url), 'utf8'));
const manifest = JSON.parse(
  await readFile(new URL('../dist/.vite/manifest.json', import.meta.url), 'utf8'),
);

async function gzipSize(file) {
  const bytes = await readFile(new URL(`../dist/${file}`, import.meta.url));
  return gzipSync(bytes).length;
}

const entryKey = Object.keys(manifest).find((key) => manifest[key].isEntry);
if (!entryKey) throw new Error('No entry chunk found in dist/.vite/manifest.json');

// The initial JavaScript is the entry chunk plus every chunk it imports statically.
function collectInitial(key, seen = new Set()) {
  if (seen.has(key)) return seen;
  seen.add(key);
  for (const next of manifest[key].imports ?? []) collectInitial(next, seen);
  return seen;
}

const problems = [];

let initialBytes = 0;
for (const key of collectInitial(entryKey)) {
  initialBytes += await gzipSize(manifest[key].file);
}
console.log(`initial JavaScript: ${initialBytes} bytes gzip (limit ${budget.initialJsGzipBytes})`);
if (initialBytes > budget.initialJsGzipBytes) problems.push('initial JavaScript is over budget');

for (const [key, chunk] of Object.entries(manifest)) {
  if (!chunk.isDynamicEntry) continue;
  const size = await gzipSize(chunk.file);
  console.log(`lazy chunk ${key}: ${size} bytes gzip (limit ${budget.lazyChunkGzipBytes})`);
  if (size > budget.lazyChunkGzipBytes) problems.push(`${key} is over the lazy chunk budget`);
}

for (const source of budget.mustBeLazy) {
  const found = Object.values(manifest).some(
    (chunk) => chunk.isDynamicEntry && chunk.src === source,
  );
  console.log(`${found ? 'ok' : 'MISSING'} lazy chunk for ${source}`);
  if (!found) problems.push(`${source} must be loaded with import()`);
}

if (problems.length > 0) {
  console.error(`Budget failed:\n- ${problems.join('\n- ')}`);
  process.exitCode = 1;
} else {
  console.log('Budget passed');
}
```
Read it in order of execution: load the budget and the manifest; find the entry chunk; follow `imports` recursively to get every chunk that must be downloaded before the page works; add up their **gzip** sizes (`gzipSync` from Node's `zlib`); then check every dynamic chunk and the `mustBeLazy` list; set the exit code. Gzip is a stand-in: your server probably sends Brotli, which is smaller, so a gzip budget is slightly conservative.

### Step 7. Build and check
```powershell
npm run build:check
```
Expected output (not yet run): `tsc -b` and Vite's build report first (a list of files in `dist/assets` with sizes), then the check script:
```text
initial JavaScript: <n> bytes gzip (limit 250000)
lazy chunk src/ReportPanel.tsx: <n> bytes gzip (limit 100000)
ok lazy chunk for src/ReportPanel.tsx
Budget passed
```
where `<n>` are your own numbers; write them down (they are the baseline for Measurements below).

### Step 8. Break it on purpose
Overlay `exercise/starter/src/App.tsx` (static `import ReportPanel`) and run `npm run build:check` again. Expected output (derived from the code, not yet run):
```text
initial JavaScript: <n> bytes gzip (limit 250000)
MISSING lazy chunk for src/ReportPanel.tsx
Budget failed:
- src/ReportPanel.tsx must be loaded with import()
```
and the exit code is 1, so a CI job would stop here. In the starter the report is merged into the first chunk (no dynamic entry in the manifest), which is exactly the regression the `mustBeLazy` list exists to catch.

## How it works
Vite (Rolldown in Vite 8) builds a graph of modules. A static `import` keeps modules in the same chunk (or in a chunk loaded before the entry runs); a dynamic `import()` creates a new chunk loaded on demand. The manifest is a report of that graph. Virtualization is not a bundler feature at all: the library computes which indexes are visible from the scroll position and the row size and gives you only those.

The misconception to correct: "virtualization makes lists faster". It makes the **rendering** of long lists cheaper. It does not make data loading, sorting or filtering cheaper (20,000 rows are still in memory), and it breaks things the browser does for free (Ctrl+F, text selection across rows, printing).

## Decision record (ADR)
| | |
|---|---|
| **Context** | The task list can hold tens of thousands of rows, and the first load must stay small on a mid-range phone. |
| **Options** | (A) render everything; (B) pagination; (C) virtualization; (D) `content-visibility: auto`. |
| **Decision** | B for the default list view (the server already pages, 201.10), C only for the audit log where users scroll through years of rows; code splitting for every route except login (capstone TDD 3.3) enforced by `check-budget.mjs`. |
| **Consequences** | The audit log has no browser find; provide a search box instead. Row heights must be fixed or measured. The budget file needs an owner and a review when it changes. |

## When not to use this
- Under a few hundred simple rows: the browser handles them; virtualization adds code, testing and accessibility work.
- When users need to find text with Ctrl+F, print the page, or select across rows: use pagination.
- Do not hide a slow component behind `lazy` to pass a budget: if the chunk loads immediately after first paint, the user still waits for it. Budget the **initial** and the **interaction** cost.
- Do not set a budget before you measured: an arbitrary number is either ignored or breaks the build for no reason.

## Failure modes to review
| Failure | What it looks like | Mitigation |
|---|---|---|
| Blank rows while scrolling fast | Rows appear late | Raise `overscan`; make rows cheap; avoid layout in rows |
| Variable heights | Scrollbar jumps | Fixed heights, or measure rows (library API) and accept the cost |
| Screen reader users lose position | "list with 20 items" instead of 20,000 | `aria-setsize` and `aria-posinset`, as here; consider a different pattern for very long lists |
| Focus lost on scroll | A focused row is unmounted | Keep focus on the container and manage an "active row" id (`aria-activedescendant`), or paginate |
| Compiler incompatibility | With React Compiler on, a virtualizer returns stale values | `eslint-plugin-react-hooks` warns about known incompatible libraries (`react-hooks/incompatible-library`); test with the compiler off |
| Budget drift | Everyone raises the limit by 10 percent per release | Review budget changes like code; track the trend |
| Lazy chunk waterfall | A lazy chunk imports another lazy chunk | Look at the manifest's `dynamicImports`; preload what is certain to be needed |

## Measurements to take (do not invent numbers)
- `npm run build:check` output on every pull request: initial and lazy sizes, tracked per release (a plain table in the pull request is enough).
- Performance panel: scripting and rendering time for scrolling the list with and without virtualization on **your** slowest target device.
- Number of DOM nodes (Elements panel or `document.querySelectorAll('*').length` in the console) with and without virtualization.
- Field data from lesson 08: LCP and INP at the 75th percentile, since a smaller bundle is only a proxy for a faster page.

## Production checklist
- [ ] `build.manifest` is on and `check-budget` runs in CI after `npm run build`.
- [ ] Every route except the first screen is a lazy chunk; `mustBeLazy` lists the heavy ones.
- [ ] Budget numbers come from measurements and have a documented owner.
- [ ] Virtualized lists have names, `aria-setsize` and `aria-posinset`, a keyboard path and a search alternative.
- [ ] Brotli (or gzip) compression and long-lived caching of hashed files are configured on the server.

## Try it
**Rung 1, guided.** Overlay `exercise/starter/src/App.tsx` onto your project and run `npm run build:check`: it fails. Do `TODO 1` (remove the static import) and `TODO 2` (load `ReportPanel` with `lazy` and show a `Suspense` fallback while it loads). Goal: `Budget passed` and the report still opens.

No download? In Step 4 replace the `lazy(...)` line by `import ReportPanel from './ReportPanel';`, remove `lazy` and `Suspense`, build and check, then restore.

**Rung 2, change.** Add a second budget rule: a limit on the **total** gzip size of all JavaScript in the manifest (`totalJsGzipBytes` in `budget.json`) and print a line for it. Which number would you choose and from which measurement?

**Rung 3, stretch (no single answer).** The audit log needs variable-height rows (long comments). Compare three designs: (a) measure rows with the virtualizer, (b) truncate each row to a fixed height with "show more", (c) paginate. Which keeps the accessibility story simplest, and which costs most to test?

<details><summary>Solution (rung 1)</summary>

**File: `src/App.tsx`**
```tsx
import { lazy, Suspense, useState } from 'react';
import { makeRows } from './data';
import { PlainList } from './PlainList';
import { VirtualList } from './VirtualList';

const ReportPanel = lazy(() => import('./ReportPanel'));
```
and in the JSX the report is wrapped in `<Suspense fallback={<p>Loading the report...</p>}>` exactly as in Step 4. The static import was the only reason the manifest had no dynamic chunk.
</details>

The starter file for reference (the part that differs from Step 4):

**File: `src/App.tsx`** (starter, imports and the report line)
```tsx
import { useState } from 'react';
import { makeRows } from './data';
import { PlainList } from './PlainList';
// TODO 1: this static import puts the report in the first download. Remove it.
import ReportPanel from './ReportPanel';
import { VirtualList } from './VirtualList';
```
```tsx
      {/* TODO 2: load ReportPanel with lazy() and show a Suspense fallback while it loads. */}
      {showReport ? <ReportPanel rows={rows} /> : null}
```
Everything else in the starter `App.tsx` equals Step 4 (without the `const ReportPanel = lazy(...)` line).

## Check yourself
1. Why does the script follow `imports` but not `dynamicImports`? <details><summary>Answer</summary>Static imports must load before the page works (initial); dynamic imports load later on demand.</details>
2. Predict: you add `import './ReportPanel'` in `main.tsx` for a side effect. What does the budget script print? <details><summary>Answer</summary>The report is no longer a dynamic entry, so `MISSING lazy chunk for src/ReportPanel.tsx` and a failing exit code (and the initial size grows).</details>
3. Name two things Ctrl+F cannot do on the virtualized list. <details><summary>Answer</summary>Find text in rows that are not in the page, and highlight all matches across the whole list.</details>
4. Why is the counter paragraph not `role="status"`? <details><summary>Answer</summary>It changes while scrolling and would flood a screen reader with announcements.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| Typical message: `ENOENT ... dist/.vite/manifest.json` | You ran `npm run check` before the build, or `build.manifest` is missing | Run `npm run build:check`; check `vite.config.ts` |
| The virtualized list is blank | The scroller has no height (CSS missing) | Check `.scroller { height: 24rem; overflow: auto; }` |
| `Rows in the page` shows 0 | The scroll element was not ready on the first render | Reload; make sure `ref={scrollRef}` is on the scroller |
| The report never shows a fallback | The chunk is already cached or the build merged it | Look at Network on first click; check the manifest |
| Typical message: `Cannot find module '@tanstack/react-virtual'` | `npm install` skipped | Run `npm install` |
| `npm.ps1 cannot be loaded` (Windows) | Execution policy | Use `npm.cmd` |

## Best practice
Set performance budgets from measurements, enforce them in CI, and budget what users wait for (initial JavaScript and interaction time), not only total size. Source: web.dev, Incorporate performance budgets into your build process https://web.dev/articles/incorporate-performance-budgets-into-your-build-tools

## Going further
- TanStack Virtual documentation: https://tanstack.com/virtual/latest
- `content-visibility`: https://web.dev/articles/content-visibility
- Vite: `build.manifest` and the manifest format at https://vite.dev/guide/backend-integration.html
- Lesson 08 measures what users actually experience (Core Web Vitals in the field).

## Summary
- You rendered a 20,000-row list with virtualization and named what it costs (find, selection, semantics).
- You split code with `lazy` and read initial and lazy sizes from the Vite manifest.
- You wrote a budget that fails the build, including a rule that keeps a heavy panel lazy.
- You wrote an ADR that prefers pagination by default.

## Next lesson
07. Server rendering and Server Components: what SSR and hydration are, why Server Components need a framework, and a small Next.js app that shows the boundary.

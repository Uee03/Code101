---
track: react
level: 301
phase: 1
phase_name: architecture-and-systems
lesson: "03"
title: "Accessibility at scale"
time: "70-85 min"
prerequisites: [react.301.1.02]
versions: { node: "26.13.1", npm: "11.20.0", react: "19.3.1", vite: "8.3.8", typescript: "5.9.3", eslint: "9.39.5", axe-core: "4.14.1" }
verified: not yet run
source: source/react/301-super-hero-to-legendary/phase-1-architecture-and-systems/03-accessibility-at-scale/
assets: []
---

# 03. Accessibility at scale

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
- Explain why accessibility erodes as an app grows and design layers that catch problems at different times (types, lint, runtime audit, manual checks).
- Configure `eslint-plugin-jsx-a11y` and read its errors.
- Run `axe-core` in development only, and prove the production bundle does not contain it.
- Build a live-region announcer and a focus rule for deletions, and write a manual checklist that a team can own.

## Recap
1. Lesson 02: how did the `TextField` type enforce accessibility? <details><summary>Answer</summary>`label` is a required prop, so a field without a name does not compile.</details>
2. 201.09: why must a live region exist before its message changes? <details><summary>Answer</summary>Assistive technology watches a region it already knows; a region inserted together with its text is often not announced.</details>

## Why it matters
Accessibility fails quietly. One developer adds a `div` with a click handler; nobody notices because a mouse still works. Over a year, forty such changes make the product unusable by keyboard. At scale the question is not "do we know the rules" but "what stops the forty-first mistake". The answer is layers: types make some mistakes impossible, lint catches patterns while typing, a runtime audit catches what only exists in the rendered page, and people check what no tool can (does this make sense with a screen reader?). Automated tools find only a part of all problems; treat a green audit as "no known automated failures", never as "accessible".

## What you will build
Project `a11y-lab`: a task panel with a labelled form, remove buttons with accessible names, a live-region `Announcer`, focus moved to the heading after a deletion, a skip link, landmarks and CSS for reduced motion and forced colours. ESLint runs `jsx-a11y`; in development `axe-core` audits the page one second after it stops changing and logs violations to the console.

## Before you start
- Prerequisites: [lesson 02](02-design-tokens-and-components.md) and 201.09 (accessibility basics). Teaching versions read from the npm registry on 2026-12-01: `axe-core` 4.14.1, `eslint-plugin-jsx-a11y` 6.10.2 (peer range ends at ESLint 9, so ESLint stays 9.39.5).
- Time: 70-85 minutes. Folder `code101/react301/lesson03`.
- A desktop browser with developer tools. A screen reader is optional (NVDA on Windows, VoiceOver on macOS); the lesson does not depend on one.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/react/301-super-hero-to-legendary/phase-1-architecture-and-systems/03-accessibility-at-scale/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- No `package-lock.json` is supplied; `npm install` creates it.
- Tests are not part of this track; lint and the browser audit are the checks.

## Steps

### Step 1. The layers
```mermaid
flowchart LR
    A["Types<br/>(required label)"] --> B["Lint<br/>(jsx-a11y, on every save and in CI)"]
    B --> C["Runtime audit<br/>(axe-core in dev)"]
    C --> D["Manual checks<br/>(keyboard, zoom, screen reader)"]
    D --> E["Real users<br/>(feedback channel)"]
```
| Layer | Catches | Misses |
|---|---|---|
| Types | A missing name on your own components | Anything not modelled in a prop |
| Lint | A `div` with `onClick`, a `label` not tied to an input, an `img` without `alt` | What depends on runtime data or computed CSS (contrast, focus order) |
| axe-core in the page | Contrast, duplicate ids, wrong ARIA, names that are empty at run time | Whether the experience makes sense, keyboard flows, reading order sense |
| Manual checks | Flow and meaning | Regressions between checks |

### Step 2. Folders and project files
Windows PowerShell:
```powershell
New-Item -ItemType Directory -Force "$HOME/code101/react301/lesson03/src/a11y"
Set-Location "$HOME/code101/react301/lesson03"
```
macOS/Linux:
```bash
mkdir -p "$HOME/code101/react301/lesson03/src/a11y"
cd "$HOME/code101/react301/lesson03"
```

**File: `package.json`**
```json
{
  "name": "a11y-lab",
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
    "axe-core": "4.14.1",
    "eslint": "9.39.5",
    "eslint-plugin-jsx-a11y": "6.10.2",
    "eslint-plugin-react-hooks": "7.1.1",
    "globals": "17.14.0",
    "typescript": "5.9.3",
    "typescript-eslint": "8.74.0",
    "vite": "8.3.8"
  }
}
```
`axe-core` is a development dependency: it is only used in development and must not reach users.

Files that are **identical to lesson 01 Step 3** (copy them, nothing changes): `.gitignore`, `tsconfig.json`, `tsconfig.app.json`, `tsconfig.node.json` and `src/main.tsx`. Differences: none (the `paths` entry in `tsconfig.app.json` is simply unused here).

**File: `index.html`**
```html
<!doctype html>
<html lang="en">
  <head>
    <meta charset="UTF-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>Accessibility lab</title>
  </head>
  <body>
    <div id="root"></div>
    <script type="module" src="/src/main.tsx"></script>
  </body>
</html>
```
`lang="en"` tells screen readers which pronunciation rules to use; the `<title>` is the first thing a screen reader announces.

**File: `vite.config.ts`**
```typescript
import react from '@vitejs/plugin-react';
import { defineConfig } from 'vite';

export default defineConfig({
  plugins: [react()],
  server: { host: 'localhost', port: 5173, strictPort: true },
});
```
Run `npm install`.

### Step 3. Lint rules
**File: `eslint.config.js`**
```javascript
import js from '@eslint/js';
import { defineConfig, globalIgnores } from 'eslint/config';
import jsxA11y from 'eslint-plugin-jsx-a11y';
import reactHooks from 'eslint-plugin-react-hooks';
import globals from 'globals';
import tseslint from 'typescript-eslint';

export default defineConfig([
  globalIgnores(['dist']),
  js.configs.recommended,
  tseslint.configs.recommended,
  reactHooks.configs.flat.recommended,
  jsxA11y.flatConfigs.recommended,
  { files: ['src/**/*.{ts,tsx}'], languageOptions: { globals: globals.browser } },
]);
```
`jsxA11y.flatConfigs.recommended` is the plugin's recommended rule set in flat-config form. It looks only at JSX text: it knows that `<img>` needs `alt` but cannot know what your component renders for a prop named `src`. It checks your own components only if you tell it which ones act as DOM elements (setting `components`/`settings`, see its README); do that for your design-system `Button` and `TextField` when you use them widely.

### Step 4. The runtime audit
**File: `src/a11y/audit.ts`**
```typescript
import axe from 'axe-core';

const tags = ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa'];

async function runAudit(): Promise<void> {
  const results = await axe.run(document, { runOnly: { type: 'tag', values: tags } });
  if (results.violations.length === 0) {
    console.info('axe: no violations found by the automated rules');
    return;
  }
  for (const violation of results.violations) {
    console.warn(
      `axe: ${violation.id} (${violation.impact ?? 'unknown'}): ${violation.help}`,
      violation.nodes.map((node) => String(node.target)),
      violation.helpUrl,
    );
  }
}

// Re-run one second after the page stops changing. Returns a function that stops the audit.
export function startAudit(): () => void {
  let timer: number | undefined;
  const schedule = () => {
    window.clearTimeout(timer);
    timer = window.setTimeout(() => void runAudit(), 1000);
  };
  const observer = new MutationObserver(schedule);
  observer.observe(document.body, { childList: true, subtree: true, attributes: true });
  schedule();
  return () => {
    observer.disconnect();
    window.clearTimeout(timer);
  };
}
```
- `axe.run(context, options)` returns a promise of results; `results.violations` is a list, each with an `id`, an `impact`, a `help` text, a `helpUrl` and the `nodes` that failed. Passing `document` audits the whole page, including page-level rules such as the document title and the `lang` attribute (a `document.body` context would skip them).
- `runOnly` with `type: 'tag'` selects rules by WCAG tag. Here: levels A and AA of WCAG 2.0, 2.1 and 2.2.
- The `MutationObserver` watches for DOM changes; the debounce (clear the old timer, start a new one) means one audit after a burst of changes instead of one per change.

### Step 5. Announcements
**File: `src/a11y/Announcer.tsx`**
```tsx
import { createContext, useCallback, useContext, useState, type ReactNode } from 'react';

type Announce = (message: string) => void;

const AnnounceContext = createContext<Announce>(() => {});

export function AnnouncerProvider({ children }: { children: ReactNode }) {
  const [message, setMessage] = useState('');

  // Clearing first makes a repeated message count as a change, so it is announced again.
  const announce = useCallback((next: string) => {
    setMessage('');
    window.setTimeout(() => setMessage(next), 50);
  }, []);

  return (
    <AnnounceContext value={announce}>
      {children}
      <div role="status" className="visually-hidden">
        {message}
      </div>
    </AnnounceContext>
  );
}

export function useAnnounce(): Announce {
  return useContext(AnnounceContext);
}
```
`role="status"` is a polite live region: screen readers read changes when the user is idle. The region is always in the page, as the recap said. In React 19 a context object can be used directly as the provider element (`<AnnounceContext value=...>`). The region is hidden visually with a CSS technique that keeps it available to assistive technology (see `.visually-hidden` below); `display: none` would remove it from the accessibility tree.

### Step 6. The panel
**Predict before you run:** a user deletes the focused "Remove" button with the keyboard. Where is keyboard focus afterwards if the code does nothing special? Write it down, then read `remove`.

**File: `src/TaskPanel.tsx`**
```tsx
import { useRef, useState, type FormEvent } from 'react';
import { useAnnounce } from './a11y/Announcer';

type Task = { id: number; title: string };

export function TaskPanel() {
  const announce = useAnnounce();
  const headingRef = useRef<HTMLHeadingElement>(null);
  const [tasks, setTasks] = useState<Task[]>([
    { id: 1, title: 'Write the release notes' },
    { id: 2, title: 'Book the review meeting' },
  ]);
  const [title, setTitle] = useState('');
  const [nextId, setNextId] = useState(3);

  function add(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const clean = title.trim();
    if (clean === '') return;
    setTasks((current) => [...current, { id: nextId, title: clean }]);
    setNextId(nextId + 1);
    setTitle('');
    announce(`Task added: ${clean}`);
  }

  function remove(task: Task) {
    setTasks((current) => current.filter((candidate) => candidate.id !== task.id));
    announce(`Task removed: ${task.title}`);
    headingRef.current?.focus();
  }

  return (
    <section aria-labelledby="tasks-heading">
      <h2 id="tasks-heading" tabIndex={-1} ref={headingRef}>
        Tasks
      </h2>
      <form onSubmit={add}>
        <label htmlFor="new-task">New task</label>{' '}
        <input id="new-task" value={title} onChange={(event) => setTitle(event.target.value)} />{' '}
        <button type="submit">Add task</button>
      </form>
      <ul>
        {tasks.map((task) => (
          <li key={task.id}>
            {task.title}{' '}
            <button type="button" aria-label={`Remove ${task.title}`} onClick={() => remove(task)}>
              <span aria-hidden="true">×</span>
            </button>
          </li>
        ))}
      </ul>
    </section>
  );
}
```
Answer to the prediction: when the focused element is removed from the page, focus falls back to the document body and a keyboard user must start from the top. `tabIndex={-1}` makes the heading focusable by code but not part of the Tab order; `headingRef.current?.focus()` moves focus there. The remove button has an accessible name that includes the task (`Remove Write the release notes`), because ten buttons that all say "×" are indistinguishable in a list of controls; the `×` itself is hidden from assistive technology with `aria-hidden`.

### Step 7. The app shell and styles
**File: `src/App.tsx`**
```tsx
import { useEffect } from 'react';
import { AnnouncerProvider } from './a11y/Announcer';
import { TaskPanel } from './TaskPanel';

export default function App() {
  useEffect(() => {
    let stop: (() => void) | undefined;
    let cancelled = false;
    if (import.meta.env.DEV) {
      void import('./a11y/audit').then((module) => {
        if (!cancelled) stop = module.startAudit();
      });
    }
    return () => {
      cancelled = true;
      stop?.();
    };
  }, []);

  return (
    <AnnouncerProvider>
      <a className="skip-link" href="#main">
        Skip to main content
      </a>
      <header>
        <p className="brand">Accessibility lab</p>
      </header>
      <main id="main" tabIndex={-1}>
        <h1>Accessibility at scale</h1>
        <TaskPanel />
      </main>
      <footer>
        <p>Teaching example, no real data.</p>
      </footer>
    </AnnouncerProvider>
  );
}
```
`import.meta.env.DEV` is replaced by `false` in a production build, and the bundler removes the dead `if` block, including the dynamic `import('./a11y/audit')`; so `axe-core` never ships. The import sits inside a positive `if (import.meta.env.DEV)` block on purpose: that is the shape Vite documents for tree-shaking development-only code. You will verify the result in Step 9. The `cancelled` flag matters because React's Strict Mode runs effects twice in development: the first cleanup must not leave an observer running (the promise from the first run may resolve after that cleanup). Landmarks (`header`, `main`, `footer`) let screen-reader users jump between regions; the skip link is the first focusable element and jumps over repeated content.

**File: `src/styles.css`**
```css
:root {
  color-scheme: light dark;
  font-family: system-ui, sans-serif;
}

header,
main,
footer {
  max-width: 40rem;
  margin: 0 auto;
  padding: 0.5rem 1rem;
}

.brand {
  font-weight: 700;
}

ul {
  list-style: none;
  padding: 0;
}

li {
  margin: 0.5rem 0;
}

button,
input {
  font: inherit;
  padding: 0.4rem 0.8rem;
  transition: background-color 200ms;
}

.visually-hidden {
  position: absolute;
  width: 1px;
  height: 1px;
  margin: -1px;
  padding: 0;
  overflow: hidden;
  clip-path: inset(50%);
  white-space: nowrap;
}

.skip-link {
  position: absolute;
  left: 0.5rem;
  top: -4rem;
  padding: 0.5rem 1rem;
  background: Canvas;
  color: LinkText;
  border: 2px solid currentColor;
}

.skip-link:focus {
  top: 0.5rem;
}

:focus-visible {
  outline: 3px solid light-dark(#0759aa, #8ec5ff);
  outline-offset: 2px;
}

@media (forced-colors: active) {
  :focus-visible {
    outline-color: Highlight;
  }
}

@media (prefers-reduced-motion: reduce) {
  * {
    transition: none !important;
    animation: none !important;
  }
}
```
`Canvas`, `LinkText` and `Highlight` are CSS system colours: they follow the user's theme, including forced-colours (high contrast) mode. `light-dark(#0759aa, #8ec5ff)` returns the first colour in a light scheme and the second in a dark one (it needs `color-scheme: light dark`, set at the top); a single dark-blue ring would have a contrast ratio of about 2.7:1 against a dark page background, below the 3:1 that WCAG 1.4.11 asks for focus indicators, while the light blue gives about 10:1. The `prefers-reduced-motion` rule is one of the few places where `!important` is the right tool: it is a user setting that must win.

### Step 8. Lint and run
```powershell
npm run lint
```
Expected output (not yet run): the two npm echo lines, then nothing; exit code 0.
```powershell
npm run dev
```
Open `http://localhost:5173/` with the browser console open (F12, Console tab). Expected result: after about a second the console shows `axe: no violations found by the automated rules` (an info line). If your browser or extensions add something, you may see warnings starting with `axe:`; read the `helpUrl` it prints. Try the page by keyboard only: Tab goes to the skip link (it slides into view), then the input, then "Add task", then the two remove buttons. Press Enter on a remove button: the task disappears and focus is on "Tasks". With a screen reader, listen for "Task removed: ..." and for the heading: moving focus can make the screen reader speak the heading first and the polite announcement after it, or cut one of them; if that happens in your reader, that is a real finding to note in your checklist.

### Step 9. Prove axe is not in the production build
Stop the server (Ctrl+C), then:
```powershell
npm run build
```
Expected result (not yet run): tsc passes and Vite prints a list of files in `dist/assets`: one HTML file, one CSS file and one JavaScript file. There is **no separate chunk for the audit**. To be sure, search the output:

Windows PowerShell (`-List` prints one entry per matching file, not the huge minified line):
```powershell
Select-String -Path dist/assets/*.js -Pattern "axe-core" -SimpleMatch -List | Select-Object Path
```
macOS/Linux:
```bash
grep -l "axe-core" dist/assets/*.js
```
Expected result: no output. `axe-core` writes its own name into its source (for example in its version and rule metadata), so a match means the library is in the bundle, and you have shipped a large testing tool to every user: check that the audit import is behind `import.meta.env.DEV`. If you want a second proof, compare the size of `dist/assets/*.js` with the size you get after removing the audit import.

### Step 10. Break it on purpose
Overlay the files from `exercise/starter` (`src/TaskPanel.tsx`) and run `npm run lint`. Typical output (not yet run; the wording comes from the plugin source and may differ between versions; the line and column numbers are those of the starter file):
```text
<project>/src/TaskPanel.tsx
  39:9   error  A form label must be associated with a control.   jsx-a11y/label-has-associated-control
  48:13  error  Visible, non-interactive elements with click handlers must have at least one keyboard listener   jsx-a11y/click-events-have-key-events
  48:13  error  Static HTML elements with event handlers require a role   jsx-a11y/no-static-element-interactions
  53:7   error  Anchor used as a button. Anchors are primarily expected to navigate. Use the button element instead. Learn more: https://github.com/jsx-eslint/eslint-plugin-jsx-a11y/blob/HEAD/docs/rules/anchor-is-valid.md   jsx-a11y/anchor-is-valid
```
The unlabelled input is also something the runtime audit would flag (the label exists but is not connected). That is the point of the layers: the same defect is seen twice, from two sides.

## How it works
`jsx-a11y` reads the syntax tree and checks patterns. `axe-core` reads the live page (computed styles, the accessibility tree) and checks results. Neither knows the **purpose** of your page, so neither can tell that a perfectly valid label says "Item 1" for everything. That is what the manual checklist covers:
| Check | How | When |
|---|---|---|
| Keyboard only | Unplug the mouse; every action reachable; focus always visible; no focus trap; Esc closes overlays | Every feature |
| Zoom and reflow | 200% zoom and a 320 px wide window: nothing is cut off or needs two-way scrolling | Every layout change |
| Screen reader smoke test | One flow with NVDA or VoiceOver: names, states, announcements | Every release or major flow |
| Motion and colour | `prefers-reduced-motion` and forced colours on; light and dark | Design-system changes |
| Text spacing | Increase line, word and letter spacing; nothing overlaps | New components |

The misconception to correct: "we passed the automated audit, so we are accessible". Automated rules find a part of the possible problems; the rest needs a person.

## Decision record (ADR)
| | |
|---|---|
| **Context** | Accessibility defects keep appearing in review and, worse, in production. |
| **Options** | (A) a yearly external audit only; (B) lint in CI plus an in-browser audit in development (this lesson); (C) B plus automated end-to-end audits in CI; (D) C plus a named owner and a manual checklist per release. |
| **Decision** | D: automate what can be automated, schedule what cannot. This lesson implements B and the checklist; CI-driven end-to-end audits are a tool choice outside this track (it would mean a browser-automation dependency). |
| **Consequences** | A checklist costs time per release; cut it down by making design-system components accessible by construction (lesson 02). Someone must own triage: define severities and a fix deadline for each. |

## When not to use this
- Do not run axe on every page of a large app in production: it is slow and ships tooling users do not need. Keep it in development or in CI.
- Do not suppress a lint rule with a comment to ship faster unless you write the reason and a ticket; a rule disabled once is disabled forever.
- Do not read "no violations" as a compliance statement; conformance claims need a defined scope and a manual evaluation.

## Failure modes to review
| Failure | What it looks like | Mitigation |
|---|---|---|
| Live region added with its text | Nothing is announced | Render the region at app start (as here) |
| Announcement spam | Every keystroke announces something | Announce outcomes (added, removed, failed), not intermediate states |
| Focus lost after deletion or route change | Keyboard users restart from the top | Move focus to a stable heading or next item |
| `aria-label` that contradicts visible text | Voice-control users cannot say what they see | Make the accessible name contain the visible text (WCAG 2.5.3, Label in Name) |
| Lint disabled for a "temporary" fix | An error group appears in a later audit | Require a reason and a ticket on every disable comment |
| Audit noise ignored | The console is full of warnings so nobody reads it | Keep the baseline at zero; fix or consciously allow-list with a comment |

## Measurements to take (do not invent numbers)
- Number of `jsx-a11y` errors in CI over time, and the number of rule-disable comments in the codebase.
- The list of `axe` violation ids from your real pages in a table with date and fix status; the trend matters more than any one value.
- Task completion by keyboard only for your three most important flows (a manual run: yes or no, and the step where it stops).
- Support requests or feedback tagged accessibility, per release.

## Production checklist
- [ ] `jsx-a11y` runs in CI and blocks merging; disable comments need a reason.
- [ ] The audit runs in development only; the production bundle was checked for it.
- [ ] Every route change moves focus or announces the change (201.09).
- [ ] The manual checklist is attached to the release template, with an owner.
- [ ] There is a feedback channel and a severity table with deadlines.

## Try it
**Rung 1, guided.** Overlay `exercise/starter/src/TaskPanel.tsx` onto your project and run `npm run lint`. It lists problems marked `TODO 1` to `TODO 3`. Fix them one by one (a label tied to its input, a real button with an accessible name, a link that goes nowhere replaced by what it should be). Goal: `npm run lint` prints nothing and the page behaves as before.

No download? Start from the Step 6 file and replace three regions so they read exactly like this. The form label and input:
```tsx
        {/* TODO 1: connect this label to the input (htmlFor and id). */}
        <label>New task</label>{' '}
        <input value={title} onChange={(event) => setTitle(event.target.value)} />{' '}
```
The remove control inside the `li`:
```tsx
            {/* TODO 2: a div is not a button. Use a real button with an accessible name. */}
            <div onClick={() => remove(task)}>×</div>
```
And, after the closing `</ul>`:
```tsx
      {/* TODO 3: this link goes nowhere. Make it a button or give it a real address. */}
      <a href="#" onClick={() => announce('Help is not written yet')}>
        Help
      </a>
```
Then fix the three regions again without looking at Step 6.

**Rung 2, change.** Add an "Undo" action: after a removal, announce "Task removed: X. Press Undo to restore it." and show an Undo button that restores the task and returns focus to the restored item's remove button. Keep lint clean and test it by keyboard.

**Rung 3, stretch (no single answer).** Write the severity table for your team (what is a blocker, what can wait, how many days each gets) and name who owns accessibility triage. Justify in two sentences why that role should not be "the last developer who touched it".

<details><summary>Solution (rung 1)</summary>

**File: `src/TaskPanel.tsx`** (changed parts of the starter)
```tsx
        <label htmlFor="new-task">New task</label>{' '}
        <input id="new-task" value={title} onChange={(event) => setTitle(event.target.value)} />{' '}
```
```tsx
            <button type="button" aria-label={`Remove ${task.title}`} onClick={() => remove(task)}>
              <span aria-hidden="true">×</span>
            </button>
```
```tsx
      <button type="button" onClick={() => announce('Help is not written yet')}>
        Help
      </button>
```
A control that performs an action is a `button`; a control that navigates is a link with a real address. The starter's `div` is neither focusable nor operable by keyboard; the `#` link claims to navigate but does not.
</details>

## Check yourself
1. Which layer catches `<div onClick>`, and which layer catches a contrast problem from a CSS variable? <details><summary>Answer</summary>Lint catches the `div`; the runtime audit catches contrast (it needs computed styles).</details>
2. Predict: you delete `aria-hidden="true"` from the `×` span. What does a screen reader announce for the button? <details><summary>Answer</summary>The `aria-label` still wins as the accessible name, so the name is unchanged; but this pattern is fragile and `aria-hidden` on decorative text is still correct.</details>
3. Why is `role="status"` rendered even when `message` is empty? <details><summary>Answer</summary>The live region must already exist when its text changes.</details>
4. How do you prove `axe-core` is not in production? <details><summary>Answer</summary>Build, then search the output files (or compare sizes with and without the audit); the audit import is behind `import.meta.env.DEV`.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| Lint is clean but the page fails keyboard use | Lint cannot see runtime behaviour or custom components | Run the manual checklist; configure the plugin for your components |
| Typical TypeScript message: cannot find module `axe-core` | It was not installed (or `npm install` was skipped) | Run `npm install` |
| No `axe:` line in the console | You are on the production build (`npm run preview`) or the console filter hides Info | Use `npm run dev`; clear console filters |
| The skip link is never visible | `top: -4rem` is not overridden on focus | Check the `.skip-link:focus` rule and that the link is the first focusable element |
| `npm.ps1 cannot be loaded` (Windows) | Execution policy | Use `npm.cmd` |

## Best practice
Combine automated checks (lint and runtime) with manual testing, and never use an automated pass as proof of conformance. Source: W3C WAI, Web Accessibility Evaluation Tools overview and "Easy Checks" https://www.w3.org/WAI/test-evaluate/

## Going further
- WCAG 2.2 quick reference: https://www.w3.org/WAI/WCAG22/quickref/
- axe-core API documentation on GitHub (`dequelabs/axe-core`): context, options and result structure.
- Capstone connection: [capstones/web-react chapter 04](../../../../capstones/web-react/tutorials/phase-4-errors/04-errors-and-accessibility.md) applies the checklist to the real app.

## Summary
- You designed layers (types, lint, runtime audit, manual checks) and said what each misses.
- You configured `jsx-a11y`, ran `axe-core` in development only and planned a proof that it is absent from production.
- You built a live-region announcer and a focus rule for deletions, and wrote a manual checklist and an ADR.

## Next lesson
04. Micro-frontends: split an app into independently built parts with Module Federation, and learn when not to.

---
track: react
level: 301
phase: 1
phase_name: architecture-and-systems
lesson: "02"
title: "Design tokens and a shared component library"
time: "80-95 min"
prerequisites: [react.301.1.01]
versions: { node: "26.13.1", npm: "11.20.0", react: "19.3.1", vite: "8.3.8", typescript: "5.9.3" }
verified: not yet run
source: source/react/301-super-hero-to-legendary/phase-1-architecture-and-systems/02-design-tokens-and-components/
assets: []
---

# 02. Design tokens and a shared component library

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
- Build a small design system as an npm workspace: a tokens package that generates CSS custom properties, and a UI package whose `exports` map is the only way in.
- Implement light, dark and user-chosen themes with CSS variables, without a flash of the wrong theme being the default behaviour.
- Check text and border contrast from the token values with a script, so a bad colour fails a command instead of an audit.
- Decide, in an ADR, when a design system is worth its cost and when an existing library is the better choice.

## Recap
1. Lesson 01: why does a block in the ESLint config repeat all its patterns? <details><summary>Answer</summary>A later block that sets `no-restricted-imports` replaces the earlier setting; it does not merge with it.</details>
2. Lesson 01: what makes a package boundary harder than a folder boundary? <details><summary>Answer</summary>Only the names in the package's `exports` can be imported, and the module system enforces it, not a lint rule. This lesson builds one.</details>
3. 201.09: what is an accessible name? <details><summary>Answer</summary>The text assistive technology reads for a control, for example from a `label`.</details>

## Why it matters
In lesson 01 `shared/ui` was a folder. When three apps or two teams need the same button, a folder becomes a package, and "same colour" becomes a decision recorded in one file. A design system is two things at once: a **vocabulary** (tokens such as `color-primary`, `space-3`) and **components** that speak it. Done well, it makes accessibility the default (a text field that cannot be rendered without a label). Done badly, it is an expensive second product that nobody asked for.

## What you will build
Workspace `design-system-lab`:
```mermaid
flowchart LR
    T["packages/tokens<br/>tokens.json, build.mjs, contrast.mjs"] -->|"dist/tokens.css"| W["apps/web"]
    U["packages/ui<br/>Button, TextField"] -->|"exports: only index.ts"| W
    T -. "CSS variables used by" .-> U
```
A tokens package (JSON, a build script that writes `dist/tokens.css`, and a contrast checker), a UI package with `Button` and `TextField`, and a web app with a theme switch (system, light, dark) and a form.

## Before you start
- Prerequisites: [lesson 01](01-feature-slices-and-boundaries.md). Node 26.13.1, npm 11.20.0. Versions are **teaching versions** (read from the npm registry on 2026-12-01), not a claim that they are newest or advisory-free.
- Time: 80-95 minutes. Folder `code101/react301/lesson02`.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/react/301-super-hero-to-legendary/phase-1-architecture-and-systems/02-design-tokens-and-components/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- No `package-lock.json` is supplied; run `npm install` once in the **workspace root** and it is created there (one lockfile for the whole workspace). Do not run `npm install` inside a package.
- Tests are not part of this track; a command that exits with an error (the contrast check) is the check here.

## Steps

### Step 1. Folders
Windows PowerShell, any folder:
```powershell
New-Item -ItemType Directory -Force "$HOME/code101/react301/lesson02/packages/tokens", "$HOME/code101/react301/lesson02/packages/ui/src", "$HOME/code101/react301/lesson02/apps/web/src"
Set-Location "$HOME/code101/react301/lesson02"
```
macOS/Linux:
```bash
mkdir -p "$HOME/code101/react301/lesson02/packages/tokens" "$HOME/code101/react301/lesson02/packages/ui/src" "$HOME/code101/react301/lesson02/apps/web/src"
cd "$HOME/code101/react301/lesson02"
```

### Step 2. The workspace root
**File: `package.json`**
```json
{
  "name": "design-system-lab",
  "private": true,
  "version": "1.0.0",
  "type": "module",
  "workspaces": ["packages/*", "apps/*"],
  "scripts": {
    "tokens": "npm run build -w @code101/tokens",
    "contrast": "npm run contrast -w @code101/tokens",
    "dev": "npm run tokens && npm run dev -w @code101/web",
    "build": "npm run tokens && npm run build -w @code101/web"
  }
}
```
- `"workspaces"` tells npm that every folder matching these globs is a package of this repository. `npm install` at the root installs all of them into one `node_modules` and **links** the workspace packages to each other.
- `-w @code101/tokens` runs a script in one workspace. `private: true` stops anyone publishing the root by accident.
- **Security note (dependency confusion):** `@code101` is only a name here. If a workspace link fails and npm falls back to the public registry, a package with the same name published by someone else could be installed. For real packages use a scope you own on the registry, or keep the packages `private: true` and reserve the scope.

**File: `.gitignore`**
```text
node_modules
dist
.env
*.log
*.tsbuildinfo
```
`dist` includes the generated `packages/tokens/dist/tokens.css`: generated files are not committed.

### Step 3. The tokens package
Tokens are named design decisions. This lesson uses two layers: the **values** in `tokens.json` and the **CSS variables** generated from them. A larger system adds a third layer, component tokens such as `button-padding`; add it only when two components must change together.

**File: `packages/tokens/package.json`**
```json
{
  "name": "@code101/tokens",
  "version": "1.0.0",
  "private": true,
  "type": "module",
  "exports": {
    "./tokens.css": "./dist/tokens.css"
  },
  "scripts": {
    "build": "node build.mjs",
    "contrast": "node contrast.mjs"
  }
}
```
The `exports` field is the public API of the package: only `@code101/tokens/tokens.css` can be imported. Node and Vite refuse other paths from outside the package.

**File: `packages/tokens/tokens.json`**
```json
{
  "color": {
    "surface": { "light": "#ffffff", "dark": "#14181f" },
    "text": { "light": "#14181f", "dark": "#f2f4f7" },
    "muted": { "light": "#4a5563", "dark": "#aab4c3" },
    "primary": { "light": "#0b5cad", "dark": "#7ab7ff" },
    "on-primary": { "light": "#ffffff", "dark": "#0b1220" },
    "danger": { "light": "#b3261e", "dark": "#ff8a80" },
    "warning": { "light": "#8a5a00", "dark": "#ffd166" },
    "border": { "light": "#6b7785", "dark": "#8b98a8" },
    "focus": { "light": "#0b5cad", "dark": "#ffd166" }
  },
  "space": { "1": "0.25rem", "2": "0.5rem", "3": "1rem", "4": "1.5rem" },
  "radius": { "1": "0.25rem", "2": "0.5rem" },
  "font": { "size-1": "0.875rem", "size-2": "1rem", "size-3": "1.25rem" }
}
```
Colour tokens have a `light` and a `dark` value. Names describe **purpose** (`on-primary` is "text on a primary background"), not appearance (`blue-500`), so a rebrand changes values, not names. Sizes use `rem` so they follow the user's font-size setting.

**File: `packages/tokens/build.mjs`**
```javascript
import { mkdir, readFile, writeFile } from 'node:fs/promises';

const tokens = JSON.parse(await readFile(new URL('./tokens.json', import.meta.url), 'utf8'));

const plain = [];
const light = [];
const dark = [];

for (const [name, value] of Object.entries(tokens.color)) {
  light.push(`--color-${name}: ${value.light};`);
  dark.push(`--color-${name}: ${value.dark};`);
}
for (const group of ['space', 'radius', 'font']) {
  for (const [name, value] of Object.entries(tokens[group])) {
    plain.push(`--${group}-${name}: ${value};`);
  }
}

function indent(lines, pad) {
  return lines.map((line) => pad + line).join('\n');
}

const css = `/* Generated by build.mjs from tokens.json. Do not edit by hand. */
:root {
  color-scheme: light dark;
${indent([...plain, ...light], '  ')}
}

@media (prefers-color-scheme: dark) {
  :root:not([data-theme='light']) {
${indent(dark, '    ')}
  }
}

:root[data-theme='light'] {
  color-scheme: light;
}

:root[data-theme='dark'] {
  color-scheme: dark;
${indent(dark, '  ')}
}
`;

const outDir = new URL('./dist/', import.meta.url);
await mkdir(outDir, { recursive: true });
await writeFile(new URL('tokens.css', outDir), css);
console.log(`wrote dist/tokens.css (${plain.length + light.length} variables)`);
```
How it works: it reads the JSON, makes one CSS line per token, and writes three rules.
- `:root` holds the light values (and the sizes) and `color-scheme: light dark`, which lets the browser draw form controls and scrollbars in the matching style.
- The `@media (prefers-color-scheme: dark)` rule switches to dark values **unless** the page has `data-theme="light"` (the user's explicit choice wins over the operating system).
- `:root[data-theme='dark']` forces dark. The dark values appear twice in the output on purpose: CSS has no way to say "this media query or this attribute" in one rule.
- Top-level `await` works because `package.json` says `"type": "module"`.

**File: `packages/tokens/contrast.mjs`**
```javascript
import { readFile } from 'node:fs/promises';

const tokens = JSON.parse(await readFile(new URL('./tokens.json', import.meta.url), 'utf8'));

function channel(value) {
  const c = value / 255;
  return c <= 0.03928 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4;
}

function luminance(hex) {
  const n = Number.parseInt(hex.slice(1), 16);
  return 0.2126 * channel((n >> 16) & 255) + 0.7152 * channel((n >> 8) & 255) + 0.0722 * channel(n & 255);
}

function ratio(a, b) {
  const [high, low] = [luminance(a), luminance(b)].sort((x, y) => y - x);
  return (high + 0.05) / (low + 0.05);
}

// [foreground token, background token, minimum ratio]: 4.5 for text, 3 for borders and focus rings.
const pairs = [
  ['text', 'surface', 4.5],
  ['muted', 'surface', 4.5],
  ['primary', 'surface', 4.5],
  ['on-primary', 'primary', 4.5],
  ['danger', 'surface', 4.5],
  ['warning', 'surface', 4.5],
  ['border', 'surface', 3],
  ['focus', 'surface', 3],
];

let failed = false;
for (const mode of ['light', 'dark']) {
  for (const [foreground, background, minimum] of pairs) {
    const value = ratio(tokens.color[foreground][mode], tokens.color[background][mode]);
    const ok = value >= minimum;
    if (!ok) failed = true;
    console.log(`${ok ? 'PASS' : 'FAIL'} ${mode} ${foreground} on ${background}: ${value.toFixed(2)} (needs ${minimum})`);
  }
}
process.exitCode = failed ? 1 : 0;
```
This implements the relative-luminance and contrast-ratio formulas from WCAG 2.2 (success criterion 1.4.3 asks for at least 4.5:1 for normal text, 1.4.11 asks for at least 3:1 for user-interface boundaries and focus indicators). `process.exitCode = 1` makes the command fail, so CI can block a bad palette.

### Step 4. The UI package
**File: `packages/ui/package.json`**
```json
{
  "name": "@code101/ui",
  "version": "1.0.0",
  "private": true,
  "type": "module",
  "exports": {
    ".": "./src/index.ts"
  },
  "peerDependencies": {
    "react": "^19.0.0"
  }
}
```
- `exports: { ".": "./src/index.ts" }` is the hard boundary promised in lesson 01: `import { Button } from '@code101/ui'` works; `import ... from '@code101/ui/src/Button'` does not resolve.
- This package ships **source** (no build step). That is simple and fast inside one repository because the app's bundler compiles it. It does not work for publishing to the public registry; a published library needs a build and `.d.ts` files.
- `react` is a **peer dependency**: the library uses the app's copy of React. Two copies of React in one page cause "invalid hook call" errors.

**File: `packages/ui/src/index.ts`**
```typescript
export { Button } from './Button';
export { TextField } from './TextField';
```

**File: `packages/ui/src/Button.tsx`**
```tsx
import type { ButtonHTMLAttributes } from 'react';
import './button.css';

type ButtonProps = ButtonHTMLAttributes<HTMLButtonElement> & {
  variant?: 'primary' | 'secondary';
};

export function Button({ variant = 'primary', type = 'button', className, ...rest }: ButtonProps) {
  const classes = ['ds-button', `ds-button--${variant}`, className].filter(Boolean).join(' ');
  return <button type={type} className={classes} {...rest} />;
}
```
`type` defaults to `"button"`, not the HTML default `"submit"`, so a button inside a form does not submit by accident (the form's submit button asks for `type="submit"`). Props from `ButtonHTMLAttributes` flow through `...rest`, so `aria-pressed`, `disabled` and `onClick` just work.

**File: `packages/ui/src/button.css`**
```css
.ds-button {
  font: inherit;
  font-size: var(--font-size-2);
  min-block-size: 2.5rem;
  padding: var(--space-2) var(--space-3);
  border: 2px solid var(--color-primary);
  border-radius: var(--radius-2);
  cursor: pointer;
}

.ds-button--primary {
  background: var(--color-primary);
  color: var(--color-on-primary);
}

.ds-button--secondary {
  background: transparent;
  color: var(--color-primary);
}

.ds-button[aria-pressed='true'] {
  text-decoration: underline;
}

.ds-button:focus-visible {
  outline: 3px solid var(--color-focus);
  outline-offset: 2px;
}

.ds-button:disabled {
  opacity: 0.6;
  cursor: not-allowed;
}
```
Every colour, space and size is a token variable; there is not one hex colour here. `min-block-size: 2.5rem` keeps the touch target large (WCAG 2.2 target size, criterion 2.5.8, asks for at least 24 by 24 CSS pixels). The pressed state uses an underline as well as the variant, so it does not rely on colour alone.

**File: `packages/ui/src/TextField.tsx`**
```tsx
import { useId, type InputHTMLAttributes } from 'react';
import './text-field.css';

type TextFieldProps = Omit<InputHTMLAttributes<HTMLInputElement>, 'id'> & {
  label: string;
  hint?: string;
  error?: string;
};

export function TextField({ label, hint, error, ...rest }: TextFieldProps) {
  const id = useId();
  const hintId = `${id}-hint`;
  const errorId = `${id}-error`;
  const describedBy =
    [hint ? hintId : null, error ? errorId : null].filter(Boolean).join(' ') || undefined;

  return (
    <div className="ds-field">
      <label htmlFor={id}>{label}</label>
      {hint ? (
        <p id={hintId} className="ds-field__hint">
          {hint}
        </p>
      ) : null}
      <input
        id={id}
        aria-invalid={error ? true : undefined}
        aria-describedby={describedBy}
        {...rest}
      />
      {error ? (
        <p id={errorId} className="ds-field__error">
          Error: {error}
        </p>
      ) : null}
    </div>
  );
}
```
**Predict before you run:** what does a screen reader announce when the field is focused and has a hint and an error? Answer after Step 8.

The accessibility contract is in the **type**: `label` is a required `string`, so a `TextField` without a label does not compile. `useId` creates an id that is unique and stable, also when the component is rendered on the server (lesson 07). `aria-describedby` links the hint and the error to the input; `aria-invalid` marks it; the error text starts with "Error:" so the message does not depend on colour. The `id` prop is omitted from the type because the component owns it.

**File: `packages/ui/src/text-field.css`**
```css
.ds-field {
  display: grid;
  gap: var(--space-1);
  margin-block: var(--space-3);
}

.ds-field input {
  font: inherit;
  font-size: var(--font-size-2);
  padding: var(--space-2);
  border: 2px solid var(--color-border);
  border-radius: var(--radius-1);
  background: var(--color-surface);
  color: var(--color-text);
}

.ds-field input[aria-invalid='true'] {
  border-color: var(--color-danger);
}

.ds-field input:focus-visible {
  outline: 3px solid var(--color-focus);
  outline-offset: 2px;
}

.ds-field__hint {
  margin: 0;
  font-size: var(--font-size-1);
  color: var(--color-muted);
}

.ds-field__error {
  margin: 0;
  font-size: var(--font-size-1);
  color: var(--color-danger);
}
```

### Step 5. The web app
Files that are the same as in lesson 01 Step 3 (copy them, nothing changes): `apps/web/tsconfig.json`, `apps/web/tsconfig.app.json` (the `paths` entry is harmless here), `apps/web/tsconfig.node.json` and `apps/web/src/main.tsx`. They sit in `apps/web/` instead of the project root.

**File: `apps/web/package.json`**
```json
{
  "name": "@code101/web",
  "private": true,
  "version": "1.0.0",
  "type": "module",
  "scripts": {
    "dev": "vite",
    "build": "tsc -b && vite build",
    "preview": "vite preview"
  },
  "dependencies": {
    "@code101/tokens": "1.0.0",
    "@code101/ui": "1.0.0",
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
`"@code101/ui": "1.0.0"` matches the workspace package's version, so npm links the local folder instead of downloading anything.

**File: `apps/web/index.html`**
```html
<!doctype html>
<html lang="en">
  <head>
    <meta charset="UTF-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>Design system lab</title>
  </head>
  <body>
    <div id="root"></div>
    <script type="module" src="/src/main.tsx"></script>
  </body>
</html>
```

**File: `apps/web/vite.config.ts`**
```typescript
import react from '@vitejs/plugin-react';
import { defineConfig } from 'vite';

export default defineConfig({
  plugins: [react()],
  server: { host: 'localhost', port: 5173, strictPort: true },
});
```

**File: `apps/web/src/styles.css`**
```css
body {
  margin: 0;
  background: var(--color-surface);
  color: var(--color-text);
  font-family: system-ui, sans-serif;
  font-size: var(--font-size-2);
}

main {
  max-width: 36rem;
  margin: 0 auto;
  padding: var(--space-3);
}

.theme-buttons {
  display: flex;
  gap: var(--space-2);
  border: 0;
  padding: 0;
}

ul {
  padding-inline-start: var(--space-4);
}
```

**File: `apps/web/src/App.tsx`**
```tsx
import { useState, type FormEvent } from 'react';
import '@code101/tokens/tokens.css';
import { Button, TextField } from '@code101/ui';

type Theme = 'system' | 'light' | 'dark';

const themes: Theme[] = ['system', 'light', 'dark'];

export default function App() {
  const [theme, setTheme] = useState<Theme>('system');
  const [title, setTitle] = useState('');
  const [tasks, setTasks] = useState<string[]>([]);
  const error = title.length > 40 ? 'Use at most 40 characters.' : undefined;

  function chooseTheme(next: Theme) {
    setTheme(next);
    if (next === 'system') {
      document.documentElement.removeAttribute('data-theme');
    } else {
      document.documentElement.dataset.theme = next;
    }
  }

  function addTask(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setTasks((current) => [...current, title.trim()]);
    setTitle('');
  }

  return (
    <main>
      <h1>Design system lab</h1>
      <fieldset className="theme-buttons">
        <legend>Theme</legend>
        {themes.map((name) => (
          <Button
            key={name}
            variant={theme === name ? 'primary' : 'secondary'}
            aria-pressed={theme === name}
            onClick={() => chooseTheme(name)}
          >
            {name}
          </Button>
        ))}
      </fieldset>
      <form onSubmit={addTask}>
        <TextField
          label="Task title"
          hint="At most 40 characters."
          error={error}
          value={title}
          onChange={(event) => setTitle(event.target.value)}
        />
        <Button type="submit" disabled={title.trim() === '' || error !== undefined}>
          Add task
        </Button>
      </form>
      <ul>
        {tasks.map((task, index) => (
          <li key={`${index}-${task}`}>{task}</li>
        ))}
      </ul>
    </main>
  );
}
```
The app imports the tokens CSS once, at the top, and the components from the package's single entry. Choosing a theme sets `data-theme` on `<html>`, which switches the CSS rules from Step 3; "system" removes the attribute so the operating system decides again. The task list is append-only and tasks are plain strings that can repeat, so the `key` combines the index and the text; with reorderable or deletable data you would key by a real id (lesson 01 shows tasks with ids).

### Step 6. Install, generate tokens, check contrast
In `lesson02` (the root):
```powershell
npm install
npm run tokens
```
Expected result (not yet run): `npm install` creates one `node_modules` and one `package-lock.json` in the root and links the three workspace packages (look for `node_modules/@code101/ui` as a link). `npm run tokens` prints two npm echo lines for each script and then:
```text
wrote dist/tokens.css (18 variables)
```
The generated `packages/tokens/dist/tokens.css` contains (derived from the code):
```css
/* Generated by build.mjs from tokens.json. Do not edit by hand. */
:root {
  color-scheme: light dark;
  --space-1: 0.25rem;
  --space-2: 0.5rem;
  --space-3: 1rem;
  --space-4: 1.5rem;
  --radius-1: 0.25rem;
  --radius-2: 0.5rem;
  --font-size-1: 0.875rem;
  --font-size-2: 1rem;
  --font-size-3: 1.25rem;
  --color-surface: #ffffff;
  --color-text: #14181f;
  --color-muted: #4a5563;
  --color-primary: #0b5cad;
  --color-on-primary: #ffffff;
  --color-danger: #b3261e;
  --color-warning: #8a5a00;
  --color-border: #6b7785;
  --color-focus: #0b5cad;
}

@media (prefers-color-scheme: dark) {
  :root:not([data-theme='light']) {
    --color-surface: #14181f;
    --color-text: #f2f4f7;
    --color-muted: #aab4c3;
    --color-primary: #7ab7ff;
    --color-on-primary: #0b1220;
    --color-danger: #ff8a80;
    --color-warning: #ffd166;
    --color-border: #8b98a8;
    --color-focus: #ffd166;
  }
}

:root[data-theme='light'] {
  color-scheme: light;
}

:root[data-theme='dark'] {
  color-scheme: dark;
  --color-surface: #14181f;
  --color-text: #f2f4f7;
  --color-muted: #aab4c3;
  --color-primary: #7ab7ff;
  --color-on-primary: #0b1220;
  --color-danger: #ff8a80;
  --color-warning: #ffd166;
  --color-border: #8b98a8;
  --color-focus: #ffd166;
}
```
Now the contrast check:
```powershell
npm run contrast
```
Expected output (not yet run; the ratios below were computed from the hex values with the WCAG formula, so your output should agree to two decimals): sixteen lines, light mode first, then dark, in the order of the `pairs` list.
```text
PASS light text on surface: 17.79 (needs 4.5)
PASS light muted on surface: 7.58 (needs 4.5)
PASS light primary on surface: 6.67 (needs 4.5)
PASS light on-primary on primary: 6.67 (needs 4.5)
PASS light danger on surface: 6.54 (needs 4.5)
PASS light warning on surface: 5.93 (needs 4.5)
PASS light border on surface: 4.56 (needs 3)
PASS light focus on surface: 6.67 (needs 3)
PASS dark text on surface: 16.15 (needs 4.5)
PASS dark muted on surface: 8.50 (needs 4.5)
PASS dark primary on surface: 8.51 (needs 4.5)
PASS dark on-primary on primary: 8.96 (needs 4.5)
PASS dark danger on surface: 7.79 (needs 4.5)
PASS dark warning on surface: 12.34 (needs 4.5)
PASS dark border on surface: 6.06 (needs 3)
PASS dark focus on surface: 12.34 (needs 3)
```
The command exits with code 0 because every line says `PASS`. The pair with the least headroom over its minimum is light `warning` (5.93 against 4.5): that is the line to watch when someone edits a colour.

### Step 7. Run the app
```powershell
npm run dev
```
Expected result: the terminal prints `http://localhost:5173/`. The page shows the heading, a "Theme" group with three buttons (system is the filled one), a labelled "Task title" field with the hint "At most 40 characters." and a disabled "Add task" button. Type a task and press Enter or the button: it appears in the list. Type more than 40 characters: the field border changes, the text "Error: Use at most 40 characters." appears and the button is disabled. Choose "dark": the page switches to the dark palette; choose "system": it follows your operating system again. Stop with Ctrl+C.

### Step 8. Answer the prediction
Focus the field with a screen reader running (NVDA on Windows, VoiceOver on macOS) and expect it to read the label "Task title", then the type (edit text), then the descriptions from `aria-describedby` (the hint and, when invalid, the error), and "invalid entry" for `aria-invalid`. The exact wording is the screen reader's, so describe what you hear instead of expecting this text.

## How it works
Three mechanisms make the system. (1) **Tokens as data**: one JSON file is the source; CSS is generated, so a designer's change is a one-line pull request and the generator cannot forget a variable. (2) **CSS custom properties** cascade: the component CSS says `var(--color-primary)`; which value it gets depends on `:root` rules, so a theme switch needs no JavaScript beyond setting an attribute, and no re-render. (3) **The package `exports` map** decides what apps may import; the rest is private.

The misconception to correct: "dark mode is just inverted colours". Dark palettes are chosen separately and checked for contrast separately, which is why `contrast.mjs` loops over both modes.

## Decision record (ADR)
| | |
|---|---|
| **Context** | Two apps and three teams need consistent controls, themes and accessibility behaviour. |
| **Options** | (A) copy components between apps; (B) an internal package of tokens and components (this lesson); (C) adopt an existing headless library (for example React Aria Components or Radix) for behaviour and style it with the tokens; (D) a complete third-party kit (for example PrimeReact, MUI). |
| **Decision** | Tokens (B) always: they are cheap and portable. For components, prefer C for complex widgets (combobox, dialog, menu) because focus handling and keyboard behaviour are hard to get right; write only simple components yourself. |
| **Consequences** | You own versioning, documentation and migration for what you write. Every component you add needs an accessibility review and a place in the docs. |

## When not to use this
- One app, one team: a `components` folder and a CSS file of variables are enough; a workspace adds install and release work.
- When the design is still changing weekly: you would publish version churn that no team wants to adopt.
- Never build your own date picker, combobox or modal dialog unless that is your product.

## Failure modes to review
| Failure | What it looks like | Mitigation |
|---|---|---|
| Token sprawl | 200 tokens, five that mean the same | Names by purpose; a review for every new token |
| Flash of the wrong theme | A stored dark preference shows light for a moment on load | Set `data-theme` from an inline script in `<head>` before the first paint (needs a CSP nonce or hash; lesson 09), not from a React effect |
| Two copies of React | "Invalid hook call" from a library | Peer dependency plus one root install; check with `npm ls react` |
| CSS order and specificity | An app rule overrides a component by accident | Prefix class names (`ds-`), keep specificity flat, avoid `!important` |
| Scope squatting | A workspace package name is free on the public registry | Reserve the scope; mark packages `private`; install with a lockfile (lesson 09) |
| Breaking changes spread silently | A prop rename breaks three apps | Semantic versioning, a changelog and codemods for renames (lesson 10) |

## Measurements to take (do not invent numbers)
- Run `npm run contrast` in CI and keep the output; the number to watch is the smallest ratio in each mode.
- Count raw hex colours and pixel sizes in app code (`grep` for `#` followed by hex digits in `apps/*/src`); the count should fall as adoption rises.
- Compare the gzip size of `dist/assets/*.css` before and after you add a component (the production build prints it).
- Track adoption: how many screens still use a local button instead of `Button`.

## Production checklist
- [ ] Every colour pair that carries text or a control boundary is in `contrast.mjs`.
- [ ] Components cannot be rendered inaccessibly by type (`label` required, name for icon buttons).
- [ ] `exports` lists every public entry; nothing else is importable.
- [ ] The workspace has one lockfile at the root and CI installs with `npm ci`.
- [ ] Theme choice is applied before first paint if you persist it.

## Try it
**Rung 1, guided.** Overlay `exercise/starter/packages/tokens/tokens.json` onto your project (same path). It gives the `warning` colour the same light value as the dark one (`#ffd166`). Run `npm run contrast`, read which line says `FAIL`, and change **only** the light value of `warning` until the whole command passes again. Goal: exit code 0 and no `FAIL` line.

If you have no download, change the `warning` line in `packages/tokens/tokens.json` first, so that it reads (inside the `color` object, indented as before):
```json
    "warning": { "light": "#ffd166", "dark": "#ffd166" },
```
The original line to replace is `"warning": { "light": "#8a5a00", "dark": "#ffd166" },`.

**Rung 2, change.** Add a `Badge` component to `packages/ui` (export it from `index.ts`) that shows a short text on a `--color-warning` outline, not as a fill. Render it next to each task in the app. Keep `npm run contrast` green.

**Rung 3, stretch (no single answer).** Persist the chosen theme without a flash: write the plan (where the inline script lives, what Content Security Policy it needs, what happens when storage is blocked) and list two things that can go wrong.

<details><summary>Solution (rung 1)</summary>

The failing line is `FAIL light warning on surface: 1.44 (needs 4.5)` (the ratio of `#ffd166` on `#ffffff` by the WCAG formula, rounded to two decimals; your output should agree); a pale yellow on white has a very low contrast ratio. A darker amber such as `#8a5a00` passes on white (about 5.93:1). **File: `packages/tokens/tokens.json`** (one line changes back):
```json
    "warning": { "light": "#8a5a00", "dark": "#ffd166" },
```
The dark value was never the problem: light-on-dark and dark-on-light need different values, which is why each token has both.
</details>

## Check yourself
1. Why is `label` a required prop in `TextField`? <details><summary>Answer</summary>So a field without an accessible name cannot be written; the type system enforces the accessibility rule.</details>
2. Predict: you import `@code101/ui/src/Button` from the app. What happens? <details><summary>Answer</summary>It fails to resolve, because `exports` only lists `.`. (The exact error text depends on the tool.)</details>
3. Why are the dark values written twice in `tokens.css`? <details><summary>Answer</summary>One copy is for "dark when the system prefers dark and the user did not force light", the other for "the user forced dark". CSS cannot join a media query and an attribute selector in one rule.</details>
4. What does `process.exitCode = failed ? 1 : 0` give you? <details><summary>Answer</summary>A command that fails in CI when a pair is below its minimum ratio.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| The page has no colours; variables are undefined | `npm run tokens` was not run, so `dist/tokens.css` does not exist; typical Vite message: failed to resolve import `@code101/tokens/tokens.css` | Run `npm run dev` from the root (it runs `tokens` first) |
| `npm run dev` stops with `'vite' is not recognized as an internal or external command` (Windows) or `sh: vite: command not found` (macOS/Linux) | `npm install` was not run in the root, so `vite` is not installed | Run `npm install` once in the workspace root, then `npm run dev` |
| Typical message: `Missing script: "tokens"` | You ran the command inside `apps/web` | Run it in the root folder |
| `Invalid hook call` | Two copies of React installed | Run `npm ls react` and keep one version in the root |
| `npm.ps1 cannot be loaded` (Windows) | Execution policy | Use `npm.cmd` |

## Best practice
Make colour decisions testable and keep component APIs small, accessible by construction and exported through one entry point. Source: W3C WCAG 2.2, Understanding SC 1.4.3 Contrast (Minimum) https://www.w3.org/WAI/WCAG22/Understanding/contrast-minimum.html

## Going further
- Read the npm docs on workspaces: https://docs.npmjs.com/cli/using-npm/workspaces
- Component documentation and visual review (Storybook or an equivalent) are the next step for a shared library; they are a tool decision, not a React feature.
- Capstone connection: the Angular and React capstones share names for screens; a shared token package is how both could look alike.

## Summary
- You built a tokens package that generates CSS variables for light, dark and user-chosen themes.
- You checked contrast from the token values with a command that fails on a bad pair.
- You wrote components whose types enforce accessibility, behind a package `exports` map.
- You recorded when to build, buy or adopt headless components in an ADR.

## Next lesson
03. Accessibility at scale: keep accessibility from eroding as the app grows, with lint rules, a runtime audit in development and a manual checklist.

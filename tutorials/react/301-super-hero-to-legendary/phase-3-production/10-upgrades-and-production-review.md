---
track: react
level: 301
phase: 3
phase_name: production
lesson: "10"
title: "Upgrades and the production review"
time: "100-130 min"
prerequisites: [react.301.3.09]
versions: { node: "26.13.1", npm: "11.20.0", react: "19.3.1" }
verified: not yet run
source: source/react/301-super-hero-to-legendary/phase-3-production/10-upgrades-and-production-review/
assets: []
---

# 10. Upgrades and the production review

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
- Plan a React major upgrade as a sequence of small, reversible steps (warnings first, codemods second, types third, rollout last).
- Scan a code base for APIs that React 19 removed or deprecated, and write your own scan rule.
- Review a flawed project against the checklists of lessons 01 to 09 and write a go/no-go decision with conditions.
- Explain what an automated review cannot see.

## Recap
1. Lesson 05: what did the compiler do with a component that mutated its props? <details><summary>Answer</summary>It skipped that component; ESLint reported why.</details>
2. Lesson 09: why is `npm ci` used in CI? <details><summary>Answer</summary>It installs exactly the lockfile and fails on a mismatch.</details>
3. Lesson 08: which two numbers would tell you, after an upgrade, whether the release is worse? <details><summary>Answer</summary>Error rate per release and field Web Vitals (p75) per release.</details>

## Why it matters
Frameworks age. React 19 removed APIs that were deprecated for years; the next major will remove more. A team that postpones upgrades does not avoid the cost; it turns a sequence of small changes into one large risky one, and stays on versions that no longer get security fixes (lesson 07's RSC vulnerability is a reminder that "patch quickly" is a skill). A **production review** is the other half of the same discipline: before a release, someone who did not write the code reads it against a list. Both are useful only if they are routine, written down, and cheap.

## What you will build
Project `review-lab`: no React install. It is a small Node tool, `scripts/scan.mjs`, with two rule sets, run over two sample folders:
- `samples/legacy`: React 18 style code that React 19 will not accept (an **upgrade scan**);
- `samples/flawed`: a small app that breaks the rules of lessons 01, 03, 08 and 09 (a **review scan**).
You read the findings, plan the upgrade with the official codemods, write the review record, and add one rule of your own.

## Before you start
- Prerequisites: [lesson 09](09-security-and-supply-chain.md) and lessons 01 to 08 (the review uses all of them). Node 26.13.1 only (the tool uses built-in modules).
- Time: 100-130 minutes, **two sittings**: break after Step 5.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/react/301-super-hero-to-legendary/phase-3-production/10-upgrades-and-production-review/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- There is no `package.json` dependency and so **no lockfile** to create. Nothing in this lesson installs a package; the codemod commands in Step 5 are shown for your real project, not for this lab folder.

## Steps

### Step 1. The upgrade ladder
```mermaid
flowchart TD
    A["1. Read the upgrade guide and the changelog"] --> B["2. Go to the last minor of the old major (React 18.3 warns about what 19 removes)"]
    B --> C["3. Fix the warnings; run the scan"]
    C --> D["4. Run the codemods; review every diff"]
    D --> E["5. Update the types (TypeScript)"]
    E --> F["6. Upgrade React in a branch; check third-party libraries"]
    F --> G["7. Canary: small share of users, watch errors and Web Vitals (lesson 08)"]
    G --> H["8. Full rollout; keep the rollback ready for a defined time"]
```
| Step | Rule |
|---|---|
| One thing at a time | Never combine "React major", "bundler major" and "redesign" in one release: you cannot tell which broke what |
| Warnings before versions | The React team published `react@18.3`, identical to 18.2 but with warnings for APIs that React 19 removes; upgrade to it first and read the console |
| Codemods, then diff review | A codemod is a script that rewrites code. Run it on a clean branch and read the diff; a codemod can be wrong |
| Libraries are the long pole | Check every library's React peer range (`npm ls react`, each README): a library that imports React internals or `findDOMNode` can block you |
| Measure | Error rate and p75 Web Vitals per release, before and after |
| Reversible | Know how to roll back the **deploy** (lockfile, build) and the data (nothing in a front-end upgrade should need a migration) |

**Cadence policy (write it in your ADR):** for example "patch updates within a week, minor within a month, majors within a quarter of the stable release, security fixes immediately". The numbers are yours to choose from your risk and team size; the point is that the rule exists and is automated (Dependabot, lesson 09).

### Step 2. Folders and project files
Windows PowerShell:
```powershell
New-Item -ItemType Directory -Force "$HOME/code101/react301/lesson10/scripts", "$HOME/code101/react301/lesson10/samples/legacy", "$HOME/code101/react301/lesson10/samples/flawed/src/features/tasks"
Set-Location "$HOME/code101/react301/lesson10"
```
macOS/Linux:
```bash
mkdir -p "$HOME/code101/react301/lesson10/scripts" "$HOME/code101/react301/lesson10/samples/legacy" "$HOME/code101/react301/lesson10/samples/flawed/src/features/tasks"
cd "$HOME/code101/react301/lesson10"
```

**File: `package.json`**
```json
{
  "name": "review-lab",
  "private": true,
  "version": "1.0.0",
  "type": "module",
  "engines": {
    "node": ">=22.12.0"
  },
  "scripts": {
    "scan": "node scripts/scan.mjs",
    "scan:legacy": "node scripts/scan.mjs samples/legacy --rules upgrade",
    "scan:flawed": "node scripts/scan.mjs samples/flawed --rules review"
  }
}
```

**File: `.gitignore`**
```text
node_modules
dist
.env
*.log
```

**File: `scripts/extra-rules.mjs`**
```javascript
// Add your own rules here. A rule is { id, severity, set, message, test(line, file) }.
// severity: 'error', 'warn' or 'info'. set: 'upgrade' or 'review'.
export const extraRules = [];
```

### Step 3. The scanner
**Predict before you run:** the scanner reads each line independently with a regular expression. Name one kind of problem it will **miss** and one kind of **false alarm** it can produce. Write them down; the answers are in "How it works".

**File: `scripts/scan.mjs`**
```javascript
import { readdir, readFile } from 'node:fs/promises';
import { extname, join } from 'node:path';
import { extraRules } from './extra-rules.mjs';

const has = (pattern) => (line) => pattern.test(line);

const upgradeRules = [
  {
    id: 'react19-render',
    severity: 'error',
    set: 'upgrade',
    message: 'ReactDOM.render and ReactDOM.hydrate were removed in React 19: use createRoot or hydrateRoot',
    test: has(/\bReactDOM\.(render|hydrate)\(/),
  },
  {
    id: 'react19-default-props',
    severity: 'error',
    set: 'upgrade',
    message: 'defaultProps on function components was removed: use default parameter values',
    test: has(/\.defaultProps\s*=/),
  },
  {
    id: 'react19-prop-types',
    severity: 'error',
    set: 'upgrade',
    message: 'propTypes are ignored in React 19: use TypeScript types',
    test: has(/from ['"]prop-types['"]|\.propTypes\s*=/),
  },
  {
    id: 'react19-find-dom-node',
    severity: 'error',
    set: 'upgrade',
    message: 'findDOMNode was removed: use a ref',
    test: has(/\bfindDOMNode\(/),
  },
  {
    id: 'react19-string-ref',
    severity: 'error',
    set: 'upgrade',
    message: 'String refs were removed: use a ref object or a callback ref',
    test: has(/\bref=["']/),
  },
  {
    id: 'react19-test-utils',
    severity: 'error',
    set: 'upgrade',
    message: "act moved: import { act } from 'react' (the other test-utils functions were removed)",
    test: has(/from ['"]react-dom\/test-utils['"]/),
  },
  {
    id: 'react19-forward-ref',
    severity: 'info',
    set: 'upgrade',
    message: 'ref is a normal prop in React 19: forwardRef still works, plan to remove it',
    test: has(/\bforwardRef\(/),
  },
];

const reviewRules = [
  {
    id: 'L01-deep-import',
    severity: 'error',
    set: 'review',
    message: 'Import a feature only through its index.ts (lesson 01)',
    test: has(/from ['"]@\/features\/[^/'"]+\/[^'"]+['"]/),
  },
  {
    id: 'L01-cross-feature',
    severity: 'error',
    set: 'review',
    message: 'Features must not import each other (lesson 01)',
    test: (line, file) => {
      const imported = /from ['"]@\/features\/([^/'"]+)/.exec(line)?.[1];
      const owner = /(?:^|\/)features\/([^/]+)\//.exec(file)?.[1];
      return Boolean(imported && owner && imported !== owner);
    },
  },
  {
    id: 'L03-clickable-div',
    severity: 'error',
    set: 'review',
    message: 'A div with onClick is not keyboard accessible: use a button (lesson 03)',
    test: has(/<div[^>]*\bonClick=/),
  },
  {
    id: 'L03-img-alt',
    severity: 'error',
    set: 'review',
    message: 'An img needs an alt attribute, empty if decorative (lesson 03)',
    test: has(/<img\b(?![^>]*\balt=)[^>]*>/),
  },
  {
    id: 'L08-swallowed-error',
    severity: 'warn',
    set: 'review',
    message: 'An empty catch hides errors: report or handle them (lesson 08)',
    test: has(/catch\s*(\([^)]*\))?\s*\{\s*\}/),
  },
  {
    id: 'L09-raw-html',
    severity: 'error',
    set: 'review',
    message: 'dangerouslySetInnerHTML without a sanitizer in the file (lesson 09)',
    unlessFile: /sanitize/i,
    test: has(/dangerouslySetInnerHTML/),
  },
  {
    id: 'L09-token-storage',
    severity: 'error',
    set: 'review',
    message: 'A token in web storage can be read by any injected script (lesson 09)',
    test: has(/(localStorage|sessionStorage)\.setItem\(\s*['"][^'"]*(token|jwt|secret)[^'"]*['"]/i),
  },
  {
    id: 'L09-token-in-url',
    severity: 'error',
    set: 'review',
    message: 'A token in a URL ends up in history and logs (lesson 09)',
    test: has(/[?&](access_)?token=/),
  },
  {
    id: 'L09-secret-in-env',
    severity: 'error',
    set: 'review',
    message: 'VITE_ variables are shipped to every visitor: no secrets (lesson 09)',
    test: has(/VITE_[A-Z0-9_]*(SECRET|PRIVATE|PASSWORD|API_KEY|TOKEN)/),
  },
  {
    id: 'L09-unsafe-inline',
    severity: 'error',
    set: 'review',
    message: "A CSP with 'unsafe-inline' or 'unsafe-eval' weakens script protection (lesson 09)",
    test: has(/'unsafe-inline'|"unsafe-inline"|unsafe-eval/),
  },
  {
    id: 'L09-unpinned-dependency',
    severity: 'error',
    set: 'review',
    message: 'Dependencies must be exact versions (lesson 09)',
    files: /(^|\/)package\.json$/,
    test: has(/^\s*"[^"]+":\s*"(?:[\^~*]|latest)/),
  },
];

const args = process.argv.slice(2);
const folder = args[0];
const optionAt = args.indexOf('--rules');
const selected = optionAt === -1 ? 'all' : args[optionAt + 1];

if (!folder || !['upgrade', 'review', 'all'].includes(selected)) {
  console.error('Usage: node scripts/scan.mjs <folder> [--rules upgrade|review|all]');
  process.exit(2);
}

const rules = [...upgradeRules, ...reviewRules, ...extraRules].filter(
  (rule) => selected === 'all' || rule.set === selected,
);
const extensions = new Set(['.js', '.jsx', '.ts', '.tsx', '.mjs', '.json']);
const names = (await readdir(folder, { recursive: true }))
  .map((name) => name.replaceAll('\\', '/'))
  .filter((name) => extensions.has(extname(name)) && !name.includes('node_modules/'))
  .sort();

const findings = [];
for (const name of names) {
  const text = await readFile(join(folder, name), 'utf8');
  const lines = text.split(/\r?\n/);
  lines.forEach((line, index) => {
    for (const rule of rules) {
      if (rule.files && !rule.files.test(name)) continue;
      if (rule.unlessFile && rule.unlessFile.test(text)) continue;
      if (rule.test(line, name)) findings.push({ name, line: index + 1, rule });
    }
  });
}

const counts = {};
for (const finding of findings) {
  const { id, severity, message } = finding.rule;
  console.log(`${finding.name}:${finding.line} [${severity}] ${id}: ${message}`);
  counts[severity] = (counts[severity] ?? 0) + 1;
}

if (findings.length === 0) {
  console.log('No findings.');
} else {
  const files = new Set(findings.map((finding) => finding.name));
  const parts = ['error', 'warn', 'info'].filter((level) => counts[level]).map((level) => `${level}: ${counts[level]}`);
  console.log(`${findings.length} findings in ${files.size} files (${parts.join(', ')})`);
}
process.exitCode = counts.error ? 1 : 0;
```
How it reads, top to bottom:
- A **rule** has an `id`, a `severity`, a `set` (which scan it belongs to), a `message` and a `test(line, file)` function. `has(pattern)` is a helper that makes a test from a regular expression. A rule may also have `files` (only these file names) or `unlessFile` (skip files whose text matches; used so a file that mentions a sanitizer is not reported for raw HTML).
- The command line is `scan.mjs <folder> [--rules upgrade|review|all]`; a missing folder prints a usage line and exits with code 2.
- `readdir(folder, { recursive: true })` lists every file below the folder; the code keeps source and JSON files, ignores `node_modules`, and sorts the names, so the output order is always the same.
- For each file, each line and each rule it collects findings; then prints one line per finding and a summary. **The exit code is 1 only if there is at least one `error`**; `warn` and `info` are reported but do not fail the run. That is the CI contract: errors block, warnings inform.

### Step 4. The legacy sample (React 18 style)
**File: `samples/legacy/index.jsx`**
```jsx
import React from 'react';
import ReactDOM from 'react-dom';
import App from './App';

ReactDOM.render(<App />, document.getElementById('root'));
```

**File: `samples/legacy/Greeting.jsx`**
```jsx
import React from 'react';
import PropTypes from 'prop-types';

function Greeting({ name }) {
  return <p>Hello, {name}</p>;
}

Greeting.propTypes = { name: PropTypes.string };
Greeting.defaultProps = { name: 'friend' };

export default Greeting;
```

**File: `samples/legacy/FancyInput.jsx`**
```jsx
import React, { forwardRef } from 'react';

const FancyInput = forwardRef(function FancyInput(props, ref) {
  return <input ref={ref} {...props} />;
});

export default FancyInput;
```

**File: `samples/legacy/Focus.jsx`**
```jsx
import React from 'react';
import ReactDOM from 'react-dom';

export default class Focus extends React.Component {
  componentDidMount() {
    ReactDOM.findDOMNode(this).focus();
  }

  render() {
    return <input ref="field" />;
  }
}
```

**File: `samples/legacy/flush.js`**
```javascript
import { act } from 'react-dom/test-utils';

export function flush() {
  return act(async () => {});
}
```

**File: `samples/legacy/Factory.jsx`**
```jsx
import React from 'react';

const div = React.createFactory('div');

export default function Box() {
  return div({ className: 'box' }, 'Hello');
}
```
These files are only text for the scanner; they are never compiled or run, so they do not need React installed. `Factory.jsx` uses `createFactory`, which React 19 removed, but no rule looks for it yet: that is the exercise.

### Step 5. Run the upgrade scan
```powershell
node scripts/scan.mjs samples/legacy --rules upgrade
```
Expected output (derived from the code, not yet run; the exit code is 1 because there are errors):
```text
FancyInput.jsx:3 [info] react19-forward-ref: ref is a normal prop in React 19: forwardRef still works, plan to remove it
Focus.jsx:6 [error] react19-find-dom-node: findDOMNode was removed: use a ref
Focus.jsx:10 [error] react19-string-ref: String refs were removed: use a ref object or a callback ref
Greeting.jsx:2 [error] react19-prop-types: propTypes are ignored in React 19: use TypeScript types
Greeting.jsx:8 [error] react19-prop-types: propTypes are ignored in React 19: use TypeScript types
Greeting.jsx:9 [error] react19-default-props: defaultProps on function components was removed: use default parameter values
flush.js:1 [error] react19-test-utils: act moved: import { act } from 'react' (the other test-utils functions were removed)
index.jsx:5 [error] react19-render: ReactDOM.render and ReactDOM.hydrate were removed in React 19: use createRoot or hydrateRoot
8 findings in 5 files (error: 7, info: 1)
```
(`Factory.jsx` produces no line: no rule knows it yet. File order is the sorted order: upper-case names before lower-case ones.) `npm run scan:legacy` runs the same command; npm adds its own lines and reports the failing exit code.

**How you would fix these in a real project** (commands from the React 19 upgrade guide, shown, not run here). First on the old major, upgrade to the warning release:
```bash
npm install --save-exact react@18.3.1 react-dom@18.3.1
```
(18.3.1 is the last 18.x patch at the time of the guide; check the registry.) Run the app and tests, read the new console warnings, then in a clean git branch run the official recipe, which applies several codemods:
```bash
npx codemod@latest react/19/migration-recipe
```
It runs, among others, `replace-reactdom-render`, `replace-string-ref`, `replace-act-import` and `prop-types-typescript`. Individual codemods exist too, for example `npx codemod@latest react/19/replace-reactdom-render`. Then the TypeScript types:
```bash
npm install --save-exact @types/react@^19.0.0 @types/react-dom@^19.0.0
npx types-react-codemod@latest preset-19 ./src
```
Review every diff. What the codemods do **not** do: remove `forwardRef` (still supported), migrate `findDOMNode` calls (replace by a ref by hand), rewrite class components with legacy context (move to `contextType`), or fix third-party libraries.

What `Greeting.jsx` becomes by hand (from the guide: `propTypes` to a TypeScript type, `defaultProps` to a default parameter):
```tsx
type GreetingProps = { name?: string };

export default function Greeting({ name = 'friend' }: GreetingProps) {
  return <p>Hello, {name}</p>;
}
```
(This snippet is for your own project; it is not a file of this lab.)

**Break point: you can stop here (end of the first sitting).**

### Step 6. The flawed project
These files stand for "the app that is about to ship".

**File: `samples/flawed/package.json`**
```json
{
  "name": "flawed-app",
  "private": true,
  "dependencies": {
    "react": "^19.3.1",
    "react-dom": "19.3.1",
    "some-ui-kit": "latest"
  }
}
```

**File: `samples/flawed/vite.config.ts`**
```typescript
const csp = "default-src 'self'; script-src 'self' 'unsafe-inline'";

export default { preview: { headers: { 'Content-Security-Policy': csp } } };
```

**File: `samples/flawed/src/Notes.tsx`**
```tsx
export function Notes({ html }: { html: string }) {
  return <div dangerouslySetInnerHTML={{ __html: html }} />;
}
```

**File: `samples/flawed/src/Row.tsx`**
```tsx
export function Row({ title, onOpen }: { title: string; onOpen: () => void }) {
  return (
    <div className="row" onClick={onOpen}>
      {title}
      <img src="/chevron.svg" />
    </div>
  );
}
```

**File: `samples/flawed/src/auth.ts`**
```typescript
export function saveSession(accessToken: string): void {
  localStorage.setItem('access_token', accessToken);
}

export function loadWithToken(url: string): string {
  return `${url}?token=${localStorage.getItem('access_token') ?? ''}`;
}
```

**File: `samples/flawed/src/config.ts`**
```typescript
export const apiKey = import.meta.env.VITE_PAYMENT_API_KEY;
```

**File: `samples/flawed/src/swallow.ts`**
```typescript
export async function loadTasks(): Promise<unknown> {
  try {
    const response = await fetch('/api/tasks');
    return await response.json();
  } catch {}
  return [];
}
```

**File: `samples/flawed/src/features/tasks/TaskList.tsx`**
```tsx
import { teamName } from '@/features/teams/internal/names';
import { Card } from '@/shared/ui/Card';

export function TaskList() {
  return <Card title={teamName} />;
}
```

**Predict before you run:** write down how many findings you expect and which of lessons 01 to 09 each belongs to. Then run:
```powershell
node scripts/scan.mjs samples/flawed --rules review
```
Expected output (derived from the code, not yet run; exit code 1):
```text
package.json:5 [error] L09-unpinned-dependency: Dependencies must be exact versions (lesson 09)
package.json:7 [error] L09-unpinned-dependency: Dependencies must be exact versions (lesson 09)
src/Notes.tsx:2 [error] L09-raw-html: dangerouslySetInnerHTML without a sanitizer in the file (lesson 09)
src/Row.tsx:3 [error] L03-clickable-div: A div with onClick is not keyboard accessible: use a button (lesson 03)
src/Row.tsx:5 [error] L03-img-alt: An img needs an alt attribute, empty if decorative (lesson 03)
src/auth.ts:2 [error] L09-token-storage: A token in web storage can be read by any injected script (lesson 09)
src/auth.ts:6 [error] L09-token-in-url: A token in a URL ends up in history and logs (lesson 09)
src/config.ts:1 [error] L09-secret-in-env: VITE_ variables are shipped to every visitor: no secrets (lesson 09)
src/features/tasks/TaskList.tsx:1 [error] L01-deep-import: Import a feature only through its index.ts (lesson 01)
src/features/tasks/TaskList.tsx:1 [error] L01-cross-feature: Features must not import each other (lesson 01)
src/swallow.ts:5 [warn] L08-swallowed-error: An empty catch hides errors: report or handle them (lesson 08)
vite.config.ts:1 [error] L09-unsafe-inline: A CSP with 'unsafe-inline' or 'unsafe-eval' weakens script protection (lesson 09)
12 findings in 8 files (error: 11, warn: 1)
```

### Step 7. What the scanner cannot see: the manual review
The scan covered what a regular expression can see. Now read the project as a reviewer and walk the production checklist. Copy this table into a document and fill the last column for **your own project** (for the flawed sample, write what you would ask the author).

| Lesson | Question | Evidence to ask for |
|---|---|---|
| 01 | Does every slice have an `index.ts`, and does `npm run lint` enforce the boundaries in CI? | Lint config, CI log |
| 02 | Are tokens the single source of colours; does the contrast command pass in both modes? | `npm run contrast` output |
| 03 | Can the main flows be done by keyboard; is there a manual accessibility checklist per release and an owner? | Checklist with dates, screen-reader notes |
| 04 | If remotes exist: what happens when one is down; who owns its contract and CSP origin? | Failure test, contract document |
| 05 | Is the compiler (or manual memoization) verified with a profile; can it be switched off? | Profiler recordings, rollback switch |
| 06 | Is there a bundle budget in CI based on measurements; are long lists virtualized or paged with an accessible alternative? | Budget file and last report |
| 07 | If server rendering is used: is every Server Function authorized and validated; are framework and React patched? | Code review of each action, version and advisory log |
| 08 | Are errors reported from all four doors, with redaction; are field Web Vitals tracked per release; do alerts have owners? | Dashboard, alert rules, runbook |
| 09 | CSP, headers, token storage, sanitizing, `npm ci`, signatures, audit gating, update pull requests? | Headers from `curl`, workflow, audit log |
| 10 | Is there an upgrade cadence and a written rollback plan; did the upgrade scan run clean? | ADR, rollback steps, scan output |

Then write the **review record**. Use this template:
```text
Review record
Project / release:
Date and reviewers:
Scope (what was read, what was not):
Automated results: <scan output, lint, budget, audit>
Findings: <id, severity, owner, due date>
Risks accepted (with the person who accepted each):
Decision: GO / GO WITH CONDITIONS / NO-GO
Conditions and re-review date:
Rollback plan (who, how, how long it takes):
```
For the flawed sample the decision is **NO-GO**: the token in `localStorage` and in a URL, the raw HTML without sanitizing, the secret in a `VITE_` variable and the `unsafe-inline` CSP each break a lesson-09 rule that protects users; the scan gives the file and line, the record gives the owner and the date.

## How it works
The scanner is a **pattern matcher**, not a parser. That makes it small, fast and easy to extend, and it explains its limits:
- **It misses** anything that is not on one line or not in a pattern: a token stored through a helper function, a `dangerouslySetInnerHTML` built across lines, a Server Function without authorization, a label that says "Item 1", a design that is simply wrong. It also cannot see runtime behaviour (does the page work by keyboard?).
- **It raises false alarms**: a comment that contains the text `ReactDOM.render(`, a test file that deliberately uses a bad pattern, `forwardRef` inside a library you vendor.
- Real projects should use the proper tools for the same jobs: **TypeScript** (type errors after the types codemod), **ESLint** rules (lessons 01, 03, 05), `npm audit` (lesson 09), the compiler's own diagnostics, and a **codemod** for mechanical rewrites. A scanner like this one is for **triage** and for teaching the team the list; as a gate it needs a cleaned baseline and an owner.

The misconception to correct: "an upgrade is a version bump". It is a project with a scope (what changes), an exit test (the scan, the build, the profile, the error rate), a rollout plan and a rollback plan. The version bump is one line of it.

## Decision record (ADR)
| | |
|---|---|
| **Context** | The product runs React 18 in some areas and 19 in others; releases are reviewed informally. |
| **Options** | (A) upgrade everything in one release; (B) upgrade area by area behind the 18.3 warning step, with scan and codemods; (C) freeze until a rewrite. |
| **Decision** | B. Every area passes the upgrade scan with zero errors, then gets the major bump in its own release with a canary. The review record of this lesson is required for every release that touches security, auth or data. |
| **Consequences** | A period with two React versions is not allowed inside **one** page (a singleton, lesson 04): the order of areas follows the page composition. A person owns the cadence document and the scan rules. |

## When not to use this
- Do not use regex scans as a substitute for ESLint and TypeScript where those tools can express the rule.
- Do not run codemods on a dirty working tree or without reviewing the diff.
- Do not review only before the first release: review at every release that changes risk.
- Do not upgrade the day before a feature freeze or a launch.

## Failure modes to review
| Failure | What it looks like | Mitigation |
|---|---|---|
| Big-bang upgrade | A year of changes land at once; nobody can bisect | Small steps, one dependency class at a time |
| Library blocks the major | A library pins React 18 or uses removed APIs | Check peer ranges early; replace, fork or wait with a documented deadline |
| Codemod changed behaviour | A subtle logic change in a rewritten file | Review the diff; run the app flows; canary |
| Types broke silently | `any` hides errors after `@types/react` 19 | Run the types codemod and fix compile errors, do not add casts |
| Review becomes a ritual | A checklist ticked without evidence | Ask for evidence per line (Step 7 table); rotate reviewers |
| Accepted risk with no owner | "We know" with no name or date | The record names who accepted each risk and when it is re-reviewed |
| Rollback never rehearsed | The plan fails during the incident | Rehearse it on staging once per quarter |
| Security patch delayed by the process | An advisory waits for the next release train | A fast path: patch-only releases with the shortened checklist |

## Measurements to take (do not invent numbers)
- Findings per scan by severity over time and the median age of an open finding.
- Share of areas on the current React major, and the age (in days) of the oldest dependency that is more than one major behind.
- Error rate and p75 LCP/INP per release across an upgrade (lesson 08), compared with the previous release over the same hours.
- Time from a security advisory to the deployed fix (lesson 09), measured on your last two advisories.
- Lead time of the review itself: from "ready for review" to the signed record.

## Production checklist
- [ ] An upgrade cadence document and an owner; Dependabot or equivalent opens the pull requests.
- [ ] Before a major: the last minor of the old major, warnings read, scan clean, codemods reviewed, types updated.
- [ ] Library compatibility table with deadlines for blockers.
- [ ] Canary rollout with error and Web Vitals comparison; rollback rehearsed.
- [ ] Review record filed for every release that touches auth, data or security headers; conditions have owners and dates.
- [ ] Lessons 01 to 09 production checklists are linked from the pull-request template.

## Try it
**Rung 1, guided.** Overlay `exercise/starter/scripts/extra-rules.mjs`. It defines a rule `react19-create-factory` that never matches (`TODO 1`). Run the upgrade scan and see that `Factory.jsx` is not reported. Make the rule's `test` return true for lines that call `createFactory(`. Goal: the output gains one line, `Factory.jsx:3 [error] react19-create-factory: createFactory was removed: use JSX`, and the summary becomes `9 findings in 6 files (error: 8, info: 1)`.

No download? Replace the content of `scripts/extra-rules.mjs` with the starter, which has one rule that never matches:
```javascript
export const extraRules = [
  {
    id: 'react19-create-factory',
    severity: 'error',
    set: 'upgrade',
    message: 'createFactory was removed: use JSX',
    // TODO 1: return true for lines that call createFactory(...).
    test: () => false,
  },
];
```
Run the upgrade scan to see that `Factory.jsx` is still not reported, then change the `test`.

**Rung 2, change.** Write a review rule `L09-target-blank`: an `<a ... target="_blank">` without `rel="noopener noreferrer"` (hint: a negative lookahead like the one in `L03-img-alt`). Add a sample file that triggers it. Is this rule still worth having in a project where every modern browser implies `noopener` for `_blank`?

**Rung 3, stretch (no single answer).** Write the upgrade ADR for **your** real project: current versions, target versions, the order of areas, the canary size and duration, the metrics that stop the rollout, the rollback and who decides. Add two risks you cannot reduce and name who accepts them.

<details><summary>Solution (rung 1)</summary>

**File: `scripts/extra-rules.mjs`**
```javascript
export const extraRules = [
  {
    id: 'react19-create-factory',
    severity: 'error',
    set: 'upgrade',
    message: 'createFactory was removed: use JSX',
    test: (line) => /\bcreateFactory\(/.test(line),
  },
];
```
`Factory.jsx` sorts first (`Fac` before `Fan`), so the new line is the first line of the output. The rule is a `RegExp` test on one line, so it also matches a comment that mentions `createFactory(`: a known false alarm.
</details>

## Check yourself
1. Why upgrade to React 18.3 before 19? <details><summary>Answer</summary>18.3 is identical to 18.2 but logs warnings for the APIs React 19 removes, so you can fix them while still on the old major.</details>
2. Predict: you change `severity: 'error'` of `react19-render` to `'warn'`. What happens to the exit code of the legacy scan? <details><summary>Answer</summary>Other errors remain, so it is still 1; if that was the only error it would become 0.</details>
3. Name one thing a codemod does not do for you. <details><summary>Answer</summary>Replace `findDOMNode` with a ref, migrate legacy context, fix third-party libraries, or decide your rollout order (any one).</details>
4. Why does the review record name who accepted each risk? <details><summary>Answer</summary>A risk with no owner and no date is a surprise waiting to happen; naming the person makes the trade-off explicit and reviewable.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| Typical: `Cannot find module` for `extra-rules.mjs` | You ran `node` from a folder other than the project root, or the file is missing | `cd` to `lesson10` and check `scripts/extra-rules.mjs` |
| `Usage: node scripts/scan.mjs <folder> ...` | No folder or a wrong `--rules` value | Use `upgrade`, `review` or `all` |
| `No findings.` on a folder you expected to fail | The file extension is not in the `extensions` set, or the files sit in a folder the scan does not read (`node_modules`) | Check the file names and the `extensions` set |
| Typical: `ENOENT: no such file or directory, scandir 'samples/legacy'` | Wrong working directory | Run from the project root |
| The exit code is 0 but there are warnings | Only `error` fails the run | By design (Step 3) |
| Codemod changed files you did not expect | You ran it on a dirty tree or the whole repository | Reset, commit first, run on one folder, review the diff |

## Best practice
Treat a major upgrade as a staged project: move to the last minor, read the warnings, run codemods on a clean branch, review the diffs, roll out gradually and measure. Source: React, React 19 Upgrade Guide https://react.dev/blog/2024/04/25/react-19-upgrade-guide

## Going further
- React 19 release notes: https://react.dev/blog/2024/12/05/react-19
- The `react-codemod` repository (full list of codemods): https://github.com/reactjs/react-codemod
- `types-react-codemod` for the `@types/react` 19 changes: https://github.com/eps1lon/types-react-codemod
- OWASP Application Security Verification Standard, for a structured production security review: https://owasp.org/www-project-application-security-verification-standard/
- Capstone connection: use the Step 7 table on [capstones/web-react](../../../../capstones/web-react/README.md) before treating it as production-ready; its README already lists the human-only acceptance items that no scanner covers.

## Summary
- You planned a React major upgrade as small, reversible steps and listed the official codemod commands.
- You scanned legacy code for removed React 19 APIs and extended the scanner with your own rule.
- You reviewed a flawed project against lessons 01 to 09, wrote a review record with a NO-GO decision, and named what no scanner can see.
- You finished the level with a repeatable, evidence-based release routine.

## Next lesson
This is the last lesson of React 301. Continue with the capstones (`capstones/web-react`), or return to a lesson whose "Measurements to take" you have not run on a real project.

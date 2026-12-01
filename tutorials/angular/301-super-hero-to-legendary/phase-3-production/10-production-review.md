---
track: angular
level: 301
phase: 3
phase_name: production
lesson: "10"
title: "The production review: a release gate, evidence and a go/no-go"
time: "90-120 min (two sittings, break after Step 5)"
prerequisites: ["angular-301-01", "angular-301-02", "angular-301-03", "angular-301-04", "angular-301-05", "angular-301-06", "angular-301-07", "angular-301-08", "angular-301-09"]
versions: { node: "26.13.1", angular: "22.3.0", typescript: "6.0.3", rxjs: "7.8.2" }
verified: not yet run
source: source/angular/301-super-hero-to-legendary/phase-3-production/10-production-review/
assets: []
---

# 10. The production review: a release gate, evidence and a go/no-go

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
- Turn the controls of lessons 01 to 09 into one automated **release gate** that fails the build, and say what a gate cannot see.
- Run a production review: collect evidence per area, record accepted risks and decide go or no-go with a named rollback.
- Apply the nine-lesson checklist as a review of an existing application (here: the Angular capstone) and write findings with severity.
- Fix a deliberately flawed project until the gate is green, and extend the gate with a check of your own.

## Recap (a mixed review of the level)
1. Lesson 01: what makes `@tasks/domain/src/task` a boundary violation? <details><summary>Answer</summary>It bypasses the public `index.ts`; the check rejects deep imports.</details>
2. Lessons 03 and 07: why report `location.pathname` and not the full URL? <details><summary>Answer</summary>Query strings and fragments can carry personal data or tokens.</details>
3. Lesson 04: which render mode fits a personal page, and which fits a page identical for everyone? <details><summary>Answer</summary>Client (or Server with private caching) for personal pages; Prerender for pages identical for everyone.</details>
4. Lesson 05: why `aria-disabled` for a button the user just pressed? <details><summary>Answer</summary>A `disabled` control leaves the Tab order and can lose focus (browsers differ), so a keyboard user loses their place.</details>
5. Lesson 08: which header value forbids inline scripts and which makes a nonce necessary for styles? <details><summary>Answer</summary>`script-src 'self'` forbids inline scripts; a strict `style-src` needs the per-response nonce for Angular's run-time `<style>` elements.</details>
6. Lesson 09: how long may a deprecated Angular API live? <details><summary>Answer</summary>At least through the next major release (at least about 12 months), removed only in a major.</details>

## Why it matters
Most outages do not come from clever bugs. They come from a missing source map nobody uploaded, a budget nobody enforced, a `localStorage` line that slipped in during a hurry, a header changed at the proxy, an upgrade nobody scheduled. A production review is a **small, repeatable ritual that makes the dull checks happen** every time, by machine where possible and by people where not. The aim is not paperwork; it is that the person who says "ship it" can point at evidence, and that the person on call at 03:00 has a rollback that was tried before.

## What you will build
`release-gate-demo`: a tiny, hardened Angular app plus
- `tools/release-gate.mjs`: 13 checks, each tagged with the lesson it comes from, wired into `prebuild` so a failing gate stops `npm run build`;
- `docs/release-review.md`: the review record (evidence per area, accepted risks, sign-off);
- a flawed variant in `exercise/starter` that the gate rejects, and your task to repair it.

Then you use the same checklist, as a human, on `capstones/web-angular`.

```mermaid
flowchart LR
    C["Code change"] --> G["Release gate (script)<br/>13 checks, fast, in CI and prebuild"]
    G -->|"all green"| R["Human review<br/>evidence table, risks, rollback"]
    G -->|"any FAIL"| X["Fix first"]
    R -->|"go"| D["Staged rollout + watch error rate"]
    R -->|"no-go"| X
    D --> B["Rollback (rehearsed)"]
```

## Before you start
- Lessons 01 to 09 finished (you can do the build part without them, but the checklist will mean little). Node 26.13.1, Angular 22.3.0, TypeScript 6.0.3, RxJS 7.8.2 (teaching versions).
- Time: 90 to 120 minutes in two sittings; break after Step 5. Allow extra time for the capstone review in "Review an existing application".
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/angular/301-super-hero-to-legendary/phase-3-production/10-production-review/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- No `package-lock.json` is supplied: `npm install` creates it, and the gate then requires it.

## Steps
### Step 1. Create the folders
**File: `terminal in any folder (Windows PowerShell)`**
```powershell
$root = "$HOME/code101/angular301/lesson10"
New-Item -ItemType Directory -Force -Path "$root/src/app", "$root/tools", "$root/docs" | Out-Null
Set-Location $root
```

**File: `terminal in any folder (macOS/Linux)`**
```bash
mkdir -p "$HOME/code101/angular301/lesson10"/{src/app,tools,docs}
cd "$HOME/code101/angular301/lesson10"
```

### Step 2. Configuration (everything the gate inspects)
**File: `package.json`**
```json
{
  "name": "release-gate-demo",
  "version": "1.0.0",
  "private": true,
  "scripts": {
    "ng": "ng",
    "start": "ng serve --host localhost --port 4200",
    "gate": "node tools/release-gate.mjs",
    "prebuild": "npm run gate",
    "build": "ng build"
  },
  "dependencies": {
    "@angular/common": "22.3.0",
    "@angular/compiler": "22.3.0",
    "@angular/core": "22.3.0",
    "@angular/platform-browser": "22.3.0",
    "@angular/router": "22.3.0",
    "rxjs": "7.8.2",
    "tslib": "2.8.1"
  },
  "devDependencies": {
    "@angular/build": "22.3.0",
    "@angular/cli": "22.3.0",
    "@angular/compiler-cli": "22.3.0",
    "typescript": "6.0.3"
  }
}
```
`prebuild` makes the gate run before every build, locally and in CI: nobody can build a release without it. There is no `zone.js` (lesson 03) and every version is exact (lesson 08).

**File: `.npmrc`**
```ini
save-exact=true
fund=false
audit-level=high
```

**File: `angular.json`**
```json
{
  "$schema": "./node_modules/@angular/cli/lib/config/schema.json",
  "version": 1,
  "cli": {
    "packageManager": "npm",
    "analytics": false
  },
  "newProjectRoot": "projects",
  "projects": {
    "tasks-app": {
      "projectType": "application",
      "root": "",
      "sourceRoot": "src",
      "prefix": "app",
      "architect": {
        "build": {
          "builder": "@angular/build:application",
          "options": {
            "browser": "src/main.ts",
            "tsConfig": "tsconfig.app.json",
            "styles": [
              "src/styles.css"
            ]
          },
          "configurations": {
            "production": {
              "budgets": [
                {
                  "type": "initial",
                  "maximumWarning": "300kB",
                  "maximumError": "500kB"
                },
                {
                  "type": "anyComponentStyle",
                  "maximumWarning": "2kB",
                  "maximumError": "4kB"
                }
              ],
              "outputHashing": "all",
              "optimization": {
                "scripts": true,
                "styles": {
                  "minify": true,
                  "inlineCritical": false
                }
              },
              "sourceMap": {
                "scripts": true,
                "styles": false,
                "hidden": true
              }
            },
            "development": {
              "optimization": false,
              "extractLicenses": false,
              "sourceMap": true
            }
          },
          "defaultConfiguration": "production"
        },
        "serve": {
          "builder": "@angular/build:dev-server",
          "configurations": {
            "production": {
              "buildTarget": "tasks-app:build:production"
            },
            "development": {
              "buildTarget": "tasks-app:build:development"
            }
          },
          "defaultConfiguration": "development"
        }
      }
    }
  }
}
```
This one file carries four decisions from earlier lessons: **budgets** with an error limit (lesson 03; 300 kB and 500 kB are placeholders, replace them from your measured baseline), **no inline critical CSS** so a strict CSP is possible (lesson 08), **hidden source maps** (lesson 07), and hashed output file names for long caching (lesson 04).

**File: `tsconfig.json`**
```json
/* To learn more about Typescript configuration file: https://www.typescriptlang.org/docs/handbook/tsconfig-json.html. */
/* To learn more about Angular compiler options: https://angular.dev/reference/configs/angular-compiler-options. */
{
  "compileOnSave": false,
  "compilerOptions": {
    "strict": true,
    "noImplicitOverride": true,
    "noPropertyAccessFromIndexSignature": true,
    "noImplicitReturns": true,
    "noFallthroughCasesInSwitch": true,
    "skipLibCheck": true,
    "isolatedModules": true,
    "experimentalDecorators": true,
    "importHelpers": true,
    "target": "ES2022",
    "module": "preserve"
  },
  "angularCompilerOptions": {
    "enableI18nLegacyMessageIdFormat": false,
    "strictInjectionParameters": true,
    "strictInputAccessModifiers": true,
    "strictTemplates": true
  },
  "files": [],
  "references": [
    {
      "path": "./tsconfig.app.json"
    }
  ]
}
```

**File: `tsconfig.app.json`**
```json
/* To learn more about Typescript configuration file: https://www.typescriptlang.org/docs/handbook/tsconfig-json.html. */
/* To learn more about Angular compiler options: https://angular.dev/reference/configs/angular-compiler-options. */
{
  "extends": "./tsconfig.json",
  "compilerOptions": {
    "types": []
  },
  "include": [
    "src/**/*.ts"
  ],
  "exclude": [
    "src/**/*.spec.ts"
  ]
}
```

**File: `.gitignore`**
```
node_modules/
dist/
.angular/
.env
*.log
```

**File: `src/index.html`**
```html
<!doctype html>
<html lang="en">
<head>
  <meta charset="utf-8">
  <title>Release gate demo</title>
  <base href="/">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <link rel="icon" href="data:,">
</head>
<body>
  <app-root ngCspNonce="__CSP_NONCE__"></app-root>
</body>
</html>
```

**File: `src/styles.css`**
```css
:root {
  color-scheme: light dark;
  font-family: system-ui, sans-serif;
}

body {
  margin: 0;
  padding: 1rem;
  line-height: 1.5;
}

button {
  min-block-size: 2.75rem;
  padding-inline: 1rem;
  margin-inline-end: 0.5rem;
}
```
Install (this creates `package-lock.json`):
```bash
npm install --no-audit --no-fund
```

### Step 3. The application
**File: `src/main.ts`**
```ts
import { bootstrapApplication } from '@angular/platform-browser';
import { appConfig } from './app/app.config';
import { App } from './app/app';

bootstrapApplication(App, appConfig)
  .catch((err) => console.error(err));
```

**File: `src/app/app-error-handler.ts`**
```ts
import { ErrorHandler, Injectable } from '@angular/core';

// A stub: log the kind of error without its message or stack, which can contain personal data.
// In a real release, replace it with the redacting, rate-limited reporter of lesson 07.
@Injectable()
export class AppErrorHandler implements ErrorHandler {
  handleError(error: unknown): void {
    console.error('Unhandled error:', error instanceof Error ? error.name : typeof error);
  }
}
```

**File: `src/app/app.config.ts`**
```ts
import { ApplicationConfig, ErrorHandler, provideBrowserGlobalErrorListeners } from '@angular/core';
import { AppErrorHandler } from './app-error-handler';

export const appConfig: ApplicationConfig = {
  providers: [provideBrowserGlobalErrorListeners(), { provide: ErrorHandler, useClass: AppErrorHandler }]
};
```

**File: `src/app/session.ts`**
```ts
import { Injectable, computed, signal } from '@angular/core';

// The demo token lives only in memory (lesson 08). Nothing is written to any browser storage.
@Injectable({ providedIn: 'root' })
export class SessionStore {
  private readonly token = signal<string | null>(null);
  readonly signedIn = computed(() => this.token() !== null);

  signIn(): void {
    this.token.set('demo-token-not-a-secret');
  }

  signOut(): void {
    this.token.set(null);
  }
}
```

**File: `src/app/app.ts`**
```ts
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { SessionStore } from './session';

@Component({
  selector: 'app-root',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <main>
      <h1>Release gate demo</h1>
      <p aria-live="polite">Signed in: {{ session.signedIn() ? 'yes' : 'no' }}</p>
      <button type="button" (click)="session.signIn()">Sign in</button>
      <button type="button" (click)="session.signOut()">Sign out</button>
    </main>
  `
})
export class App {
  protected readonly session = inject(SessionStore);
}
```
The app is small on purpose: the lesson is about the review, not the features.

### Step 4. The gate
**File: `tools/release-gate.mjs`**
```js
// A release gate: automated checks for controls taught in Angular 301. Passing is necessary, never sufficient:
// the human review in docs/release-review.md covers what a script cannot see.
import { existsSync, readdirSync, readFileSync } from 'node:fs';
import { join } from 'node:path';

const readJson = (file) => JSON.parse(readFileSync(file, 'utf8'));
const readText = (file) => (existsSync(file) ? readFileSync(file, 'utf8') : '');

function listFiles(dir) {
  const found = [];
  for (const entry of readdirSync(dir, { withFileTypes: true })) {
    const full = join(dir, entry.name);
    if (entry.isDirectory()) {
      found.push(...listFiles(full));
    } else {
      found.push(full);
    }
  }
  return found;
}

const manifest = readJson('package.json');
const workspace = existsSync('angular.json') ? readJson('angular.json') : {};
const indexHtml = readText(join('src', 'index.html'));
const sources = listFiles('src')
  .filter((file) => file.endsWith('.ts'))
  .map((path) => ({ path: path.split('\\').join('/'), text: readFileSync(path, 'utf8') }));
const build = Object.values(workspace.projects ?? {})[0]?.architect?.build ?? {};
const production = build.configurations?.production ?? {};
const dependencies = ['dependencies', 'devDependencies', 'optionalDependencies'].flatMap((group) =>
  Object.entries(manifest[group] ?? {})
);

const pass = (detail) => ({ status: 'PASS', detail });
const fail = (detail) => ({ status: 'FAIL', detail });
const skip = (detail) => ({ status: 'SKIP', detail });
const filesMatching = (pattern) => sources.filter(({ text }) => pattern.test(text)).map(({ path }) => path);

// [id, lesson number, check]
const checks = [
  ['pinned-deps', '08', () => {
    const loose = dependencies.filter(([, range]) => !/^\d+\.\d+\.\d+(?:-[0-9A-Za-z.-]+)?$/.test(range));
    return loose.length === 0
      ? pass(`${dependencies.length} dependencies are exact versions`)
      : fail(`not exact: ${loose.map(([name]) => name).join(', ')}`);
  }],
  ['lockfile', '08', () =>
    existsSync('package-lock.json') ? pass('package-lock.json is present') : fail('package-lock.json is missing')],
  ['angular-aligned', '09', () => {
    const angular = dependencies.filter(([name]) => name.startsWith('@angular/'));
    const versions = new Set(angular.map(([, version]) => version));
    return versions.size === 1 ? pass(`${[...versions][0]} (${angular.length} packages)`) : fail(`found ${[...versions].join(', ')}`);
  }],
  ['no-zonejs', '03', () => {
    const polyfills = JSON.stringify(build.options?.polyfills ?? []);
    return manifest.dependencies?.['zone.js'] || polyfills.includes('zone.js')
      ? fail('zone.js is still part of the build')
      : pass('zoneless build');
  }],
  ['budgets', '03', () =>
    (production.budgets ?? []).some((budget) => budget.type === 'initial' && budget.maximumError)
      ? pass('initial budget has an error limit')
      : fail('no initial budget with maximumError')],
  ['hidden-source-maps', '07', () => {
    const maps = production.sourceMap;
    return maps === undefined || maps === false || maps.hidden === true
      ? pass('production maps are off or hidden')
      : fail('production source maps are public');
  }],
  ['csp-nonce', '08', () =>
    indexHtml.includes('ngCspNonce=') ? pass('index.html carries ngCspNonce') : fail('index.html has no ngCspNonce attribute')],
  ['no-inline-critical', '08', () =>
    production.optimization?.styles?.inlineCritical === false
      ? pass('critical CSS is not inlined (no inline script)')
      : fail('set optimization.styles.inlineCritical to false')],
  ['language-and-title', '05', () =>
    /<html[^>]*\slang="[a-z]/i.test(indexHtml) && /<title>[^<]+<\/title>/i.test(indexHtml)
      ? pass('lang and title are set')
      : fail('index.html needs a lang attribute and a title')],
  ['error-handler', '07', () =>
    sources.some(({ text }) => /provide:\s*ErrorHandler/.test(text))
      ? pass('a custom ErrorHandler is provided')
      : fail('no ErrorHandler provider found')],
  ['no-bypass', '08', () => {
    const hits = filesMatching(/bypassSecurityTrust/);
    return hits.length === 0 ? pass('no bypassSecurityTrust calls') : fail(`bypassSecurityTrust in ${hits.join(', ')}`);
  }],
  ['no-token-storage', '08', () => {
    const hits = filesMatching(/(?:local|session)Storage\.setItem\(\s*['"`][^'"`]*(?:token|jwt|secret|password)/i);
    return hits.length === 0 ? pass('no token written to web storage') : fail(`token in web storage: ${hits.join(', ')}`);
  }],
  ['ssr-allowed-hosts', '04', () => {
    if (!build.options?.ssr) {
      return skip('not a server-rendered app');
    }
    const hosts = build.options?.security?.allowedHosts ?? [];
    return hosts.length > 0 ? pass(`${hosts.length} allowed host(s)`) : fail('security.allowedHosts is empty');
  }]
];

let passed = 0;
let failed = 0;
let skipped = 0;
for (const [id, lesson, run] of checks) {
  const { status, detail } = run();
  if (status === 'PASS') {
    passed += 1;
  } else if (status === 'FAIL') {
    failed += 1;
  } else {
    skipped += 1;
  }
  console.log(`${status}  ${id.padEnd(20)} L${lesson}  ${detail}`);
}

console.log(`Release gate: ${passed} passed, ${failed} failed, ${skipped} skipped.`);
process.exit(failed > 0 ? 1 : 0);
```
How to read it:
- Top: load `package.json`, `angular.json`, `src/index.html` and every `.ts` file under `src` once; pick the first project's `build` target and its `production` configuration.
- `checks` is a list of `[id, lesson, function]`. Each function returns `pass`, `fail` or `skip` with a one-line **detail that tells you what to fix**. Adding a check means adding one entry.
- The final loop prints one line per check and the totals, and exits with code 1 if anything failed, which is what makes `prebuild` stop the build.
- **Honest limits.** The checks are text and configuration matches, not proofs: `no-bypass` finds the **word**, not a call hidden behind an alias; `no-token-storage` finds a literal key containing `token`, not a key built from a variable; `budgets` checks that a limit **exists**, not that it is **sensible**. A gate catches careless regressions cheaply; it does not replace review, and a determined developer can defeat it. Keep it fast (this one reads a few files) so nobody is tempted to skip it.

### Step 5. The review record
**File: `docs/release-review.md`**
```markdown
# Release review record

Copy this file into the release pull request and fill every row. An empty row is a finding.

| Field | Entry |
|---|---|
| Release and date | |
| Release owner | |
| Rollback owner and rollback command | |
| Gate output (`npm run gate`) | paste here |

## Evidence per area (attach a link or a measured value, never a feeling)

| Lesson | Area | Evidence to attach | Owner | Accepted? |
|---|---|---|---|---|
| 01 | Architecture | Boundary check output, list of libraries with owners | | |
| 02 | Design system | Contrast ratios of changed token pairs, gallery screenshots for light, dark and forced colours | | |
| 03 | Performance | Initial size against budget, lab run before and after, 75th percentile LCP, INP and CLS from the field | | |
| 04 | Rendering | Render mode per route, allowed hosts, cache headers of personal routes | | |
| 05 | Accessibility | Keyboard pass, screen reader pass notes, axe results, open issues by severity | | |
| 06 | Micro frontends | Contract versions of every remote, fallback tested with a remote stopped | | |
| 07 | Observability | Error rate by release, redaction check, source maps uploaded and not deployed, alert test | | |
| 08 | Security | Response headers of the release candidate, `npm audit` result, dependency diff | | |
| 09 | Upgrades | Support end dates of Angular and Node, deprecations added or removed in this release | | |

## Risks accepted

| Risk | Why we accept it | Review date |
|---|---|---|
| | | |

## Sign-off

Engineering, security and accessibility sign here only after the gate is green and the table above has no empty row.
```
The record has **no numbers filled in**: that is deliberate. A number appears only when someone measured it for this release.

**Break point.** All files exist. Run the gate.

## Run it
```bash
npm run gate
```
**Predict first:** how many checks pass, fail and are skipped on this finished project, and why is one skipped?

Expected output (derived by reading the code, not yet run; npm prints two header lines first):
```text
PASS  pinned-deps          L08  11 dependencies are exact versions
PASS  lockfile             L08  package-lock.json is present
PASS  angular-aligned      L09  22.3.0 (8 packages)
PASS  no-zonejs            L03  zoneless build
PASS  budgets              L03  initial budget has an error limit
PASS  hidden-source-maps   L07  production maps are off or hidden
PASS  csp-nonce            L08  index.html carries ngCspNonce
PASS  no-inline-critical   L08  critical CSS is not inlined (no inline script)
PASS  language-and-title   L05  lang and title are set
PASS  error-handler        L07  a custom ErrorHandler is provided
PASS  no-bypass            L08  no bypassSecurityTrust calls
PASS  no-token-storage     L08  no token written to web storage
SKIP  ssr-allowed-hosts    L04  not a server-rendered app
Release gate: 12 passed, 0 failed, 1 skipped.
```
Twelve pass; `ssr-allowed-hosts` is skipped because `angular.json` has no `ssr` option (this is not a server-rendered app, lesson 04). Now build; the gate runs first:
```bash
npm run build
```
Expected: the same gate output, then a successful production build with the bundle tables. If your initial size is above the 300 kB warning, that is data for your baseline (lesson 03), not a failure of the lesson.

## Review an existing application: `capstones/web-angular`
The capstone is the same Task and Teams app that Angular 201 prepared you for. Review it **as a stranger would**, using the table of `docs/release-review.md`. Write findings (area, evidence, severity, recommendation); this lesson does **not** claim what you will find. Where to look:
| Area | Where in the capstone | Questions to answer |
|---|---|---|
| 01 Architecture | `capstones/web-angular/TDD.md` section 8 (project structure), `source/phase-5-ship/05-build-run-ship/code/src/app` | Where are the slices and boundaries? What stops a screen from importing another screen's internals? Could a boundary check like lesson 01's be added, and what would its first run report? |
| 03 Performance | TDD section 3.3 (the 250 kB gzip target), `angular.json` budgets, the build output | Does the build enforce the stated target? Is every route except login lazy? |
| 04 Rendering | TDD section 4 | The app is client-rendered by design: which of its pages would justify server rendering, and what would that cost? |
| 05 Accessibility | TDD section 7.5, chapter 04 (WCAG) | Which of the WCAG 2.2 items of lesson 05 are covered by automated means, and which are only manual? |
| 07 Observability | Chapter 04 (error handling) | Is there an error reporting path with redaction and release tagging? |
| 08 Security | TDD sections 7.3 and 7.4 (token storage, CSP), nginx configuration of phase 5 | The CSP allows `'unsafe-inline'` for styles as a documented exception: what would the nonce approach of lesson 08 need from its nginx? Is the token ever outside memory? |
| 09 Upgrades | `VERSIONS.md` | Which versions are pinned, what are their support end dates, who owns the next upgrade? |
Run your own copy of the gate (copy `tools/release-gate.mjs` into the capstone's final code folder; it reads `package.json`, `angular.json` and `src`) and record which checks pass, fail or skip **and** whether each result is a true or a false positive.

## How it works
1. **Layered verification.** Machines check what is cheap and exact (versions, configuration, forbidden calls); people check what needs judgement (is this accessible, is this risk acceptable, is the rollback realistic).
2. **Evidence over opinion.** Each row of the review record asks for an artefact: output, link or measurement. A "yes" without evidence is recorded as unknown.
3. **Go/no-go is a decision, with an owner.** The record names the release owner, the rollback owner and the accepted risks with review dates, so a later incident can be traced to a decision and a person, not a mood.
4. **Rollback is part of the release.** The previous build is kept, the data and API changes of the release are backward compatible, and the rollback command was run at least once before it was needed.

### Why this, not that (ADR 10: gate in the build, in CI only, or by review?)
| Option | For | Against |
|---|---|---|
| In `prebuild` and in CI (this lesson) | Cannot be forgotten; fast feedback on a laptop; same command everywhere | Developers can edit the script or skip `prebuild` locally (CI is the real enforcement) |
| In CI only | Not skippable by one developer; heavier checks possible | Feedback comes later; local builds differ from CI |
| By human review only | Handles judgement | Slow, inconsistent, forgets the dull checks |
| A policy engine or a dedicated tool for each concern (dependency scanners, header scanners, accessibility runners, bundle analysis services) | More depth per concern | Many tools and reports; someone must integrate and own them |
**Decision:** a small script for the cheap, exact checks in `prebuild` **and** CI, specialised tools where depth matters (dependency scanning, accessibility audits), and the human record for everything else.

## When not to use this
- A gate with dozens of checks nobody understands: each check must point to a lesson, an owner and a fix; delete checks that always pass for the wrong reason.
- Blocking merges on a check with frequent false positives: make it a warning until it is accurate, otherwise people learn to bypass the gate.
- Treating a green gate as approval. It is a precondition for the review, not the review.
- Reviews with no authority to say no: if go/no-go is always "go", stop the ritual and fix the organisation.

## Failure modes to review
| Failure | What it looks like | Guard |
|---|---|---|
| Gate gaming | A check passes because of a comment or a renamed variable | Review changes to `tools/release-gate.mjs` like security changes (code owners) |
| Gate rot | The project layout changes, checks silently skip | A test project in this repository that **must** fail specific checks (the flawed starter does this) |
| Evidence theatre | The table is filled with links nobody opens | Sample two rows at every review and ask the owner to explain the evidence |
| Unowned rollback | "We can roll back" but nobody has done it | Rehearse in a staging environment each quarter; record the time taken |
| The checklist grows forever | Release day becomes a day of paperwork | Move proven checks into the gate or into CI; remove rows that never find anything |
| Accepted risks forgotten | A risk accepted "for now" is still there two years later | Review date on every accepted risk; report overdue ones |
| Releasing on Friday afternoon | Problems appear while nobody is around | A release calendar and a freeze rule; staged rollouts |

## Measurements to take
1. **Gate health:** how often the gate fails on a pull request, how often the failure was real, and how long it takes to run.
2. **Release outcomes:** failed or rolled-back releases per quarter, time to detect (from deploy to first alert) and time to recover.
3. **Escaped defects:** production incidents that a gate check or a review row should have caught: each one becomes a new check or row.
4. **Review cost:** hours per release spent on the human review, and the fraction of rows that found something.
5. **Coverage of areas:** number of the nine areas that have an owner and a recorded measurement in the last release.

## Production checklist (the nine lessons on one page)
- [ ] **01** Libraries have public APIs, an owner and an enforced boundary check.
- [ ] **02** Components read tokens; every colour pair has a measured contrast; the gallery is reviewed.
- [ ] **03** Budgets fail the build; zoneless code updates the UI through signals; field Core Web Vitals are reviewed.
- [ ] **04** Every route has a deliberate render mode; allowed hosts are set; personal pages are never shared-cached.
- [ ] **05** Route focus, announcements and dialogs are shared code; keyboard and screen reader passes are recorded.
- [ ] **06** Remote contracts are versioned; every remote has a fallback; Angular is aligned across applications.
- [ ] **07** Errors are redacted, rate limited and tagged with the release; source maps are uploaded, not deployed.
- [ ] **08** CSP with a nonce, Trusted Types, tokens in memory, exact origin allow-lists, pinned and reviewed dependencies.
- [ ] **09** Support end dates are on a calendar; deprecations have the four stages; an upgrade slot is booked.
- [ ] **10** The gate is green; the review record is complete; rollback was rehearsed; go/no-go has a named owner.

## Try it
Starter file: `exercise/starter/src/app/session.ts` (copy it over the project file, or replace the content of your `session.ts` with this text).

**File: `exercise/starter/src/app/session.ts`**
```ts
import { Injectable, computed, inject, signal } from '@angular/core';
import { DomSanitizer, SafeHtml } from '@angular/platform-browser';

@Injectable({ providedIn: 'root' })
export class SessionStore {
  private readonly sanitizer = inject(DomSanitizer);
  private readonly token = signal<string | null>(localStorage.getItem('access_token'));
  readonly signedIn = computed(() => this.token() !== null);

  // TODO 1: run "npm run gate" and read the two FAIL lines.
  // TODO 2: keep the token in memory only: remove the localStorage calls (here and in signOut).
  signIn(): void {
    const value = 'demo-token-not-a-secret';
    localStorage.setItem('access_token', value);
    this.token.set(value);
  }

  signOut(): void {
    localStorage.removeItem('access_token');
    this.token.set(null);
  }

  // TODO 3: delete this method and the DomSanitizer import. Nothing calls it, and trusting HTML is a security decision.
  greeting(name: string): SafeHtml {
    return this.sanitizer.bypassSecurityTrustHtml(`<b>${name}</b>`);
  }
}
```
1. **Guided:** the starter breaks two rules. Run `npm run gate` and read the two `FAIL` lines. Predict the totals line before you run it. Then follow the TODOs until the gate prints `Release gate: 12 passed, 0 failed, 1 skipped.`
2. **Change:** add a thirteenth real check of your own to `tools/release-gate.mjs`: for example "index.html contains no inline `<script>` element without a `src`". Write the check, then **add a flaw that makes it fail** to prove it works, and remove the flaw.
3. **Stretch (optional):** decide which checks must **block** a release and which only **warn**, and write the ADR: who may change the list, and how an exception is granted and expires.

<details><summary>Solution</summary>

Rung 1. The starter run prints (derived by reading the code, not yet run) these two lines among the others:
```text
FAIL  no-bypass            L08  bypassSecurityTrust in src/app/session.ts
FAIL  no-token-storage     L08  token in web storage: src/app/session.ts
Release gate: 10 passed, 2 failed, 1 skipped.
```
and exits with code 1, so `npm run build` stops at `prebuild`. The repaired file is:

**File: `exercise/solution/src/app/session.ts`**
```ts
import { Injectable, computed, signal } from '@angular/core';

// The demo token lives only in memory (lesson 08). Nothing is written to any browser storage.
@Injectable({ providedIn: 'root' })
export class SessionStore {
  private readonly token = signal<string | null>(null);
  readonly signedIn = computed(() => this.token() !== null);

  signIn(): void {
    this.token.set('demo-token-not-a-secret');
  }

  signOut(): void {
    this.token.set(null);
  }
}
```
Rung 2, one possible check to add to the `checks` list:
```js
  ['no-inline-script', '08', () =>
    /<script(?![^>]*\ssrc=)[^>]*>/i.test(indexHtml)
      ? fail('index.html contains an inline script')
      : pass('index.html has no inline script')],
```
Prove it by adding `<script>console.log(1)</script>` to `src/index.html`: the gate must report `FAIL  no-inline-script` and exit 1; then remove it. Remember that adding a check changes the totals line (13 passed). Rung 3: block on security and correctness checks with no false positives (pins, lockfile, bypass, token storage); warn on heuristics; exceptions are written in the review record with an owner and an expiry date.

</details>

## Check yourself
1. Why is the gate wired into `prebuild` **and** CI? <details><summary>Answer</summary>`prebuild` gives fast local feedback and cannot be forgotten; CI is the enforcement a single developer cannot skip.</details>
2. Name two things a green gate does not tell you. <details><summary>Answer</summary>Whether the budgets are sensible, whether the app is accessible, whether a risk is acceptable, whether the rollback works.</details>
3. What does the review record do with a missing measurement? <details><summary>Answer</summary>An empty row is a finding; it is not filled with a guess.</details>
4. Find the bug: a check passes because a developer renamed `localStorage` to a variable. <details><summary>Answer</summary>Text-matching gates can be evaded by indirection; that is why review and a security-focused code owner remain part of the process.</details>
5. Why does the repository keep a deliberately flawed starter project? <details><summary>Answer</summary>It tests the gate itself: the gate must fail on it, otherwise the checks have silently stopped working.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| `FAIL lockfile ... package-lock.json is missing` | `npm install` was not run, or the lockfile is git-ignored | Run `npm install` and commit the lockfile |
| `FAIL pinned-deps ... not exact: <names>` | A dependency has `^` or `~` (for example after `npm install <pkg>` without `.npmrc`) | Pin the version; keep `.npmrc` with `save-exact=true` |
| `FAIL angular-aligned ... found 22.3.0, 22.2.4` (typical form) | One Angular package was changed alone | Set all `@angular/*` packages to the same version, or run `ng update` |
| `FAIL no-inline-critical` | `optimization.styles.inlineCritical` is missing or `true` in `angular.json` | Set it to `false` under `optimization.styles` of the production configuration |
| The gate prints nothing and exits at once | Not run from the project folder (it reads `package.json` in the current folder) | `cd` into the project and run `npm run gate` |
| Typical message: `SyntaxError ... Unexpected token` in `angular.json` | A trailing comma or comment slipped in; the gate reads strict JSON | Fix the JSON |
| `npm run build` stops with `npm ERR!` after the gate output | Exit code 1 from the gate is reported as a script failure; the FAIL lines above it are the real reason | Read the FAIL lines |

## Best practice
Make the dull checks automatic and cheap, keep the judgement checks human and evidenced, name the owner of every go decision and every rollback, and test the gate with a project that must fail. Source: Angular, Best practices https://angular.dev/best-practices , OWASP, Application Security Verification Standard https://owasp.org/www-project-application-security-verification-standard/ and web.dev, Web Vitals https://web.dev/articles/vitals

## Going further
- Google SRE book, release engineering and launch checklists: https://sre.google/sre-book/table-of-contents/
- Run the gate in CI by calling `npm run gate` as its own pipeline step, before the build, so the failure is named in the pipeline UI.
- Turn the nine-lesson checklist into your team's definition of done, and add the first escaped defect of the next quarter as a new check.

## Summary
- You turned nine lessons of controls into a 13-check release gate wired into the build, and listed what it cannot see.
- You built the evidence record for a go/no-go decision with named owners, accepted risks and a rehearsed rollback.
- You applied the checklist to an existing application as a reviewer, and repaired a flawed project until the gate was green.

## Next lesson
This is the last lesson of Angular 301. Next: apply the review to your own application, and compare it with the capstones for the other stacks.

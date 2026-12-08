---
track: web
level: 301
phase: 4
phase_name: production
lesson: "16"
title: "Upgrades and the production review"
time: "Angular track about 3.5 hours in three sittings (part A, upgrades, 90 to 110 min; part B, the release gate, 90 to 120 min); React track 100 to 130 min in two sittings"
prerequisites: [web-301.07, web-301.12, web-301.13, web-301.14, angular-201.08, react-201.08]
versions: { node: "26.13.1", npm: "11.20.0", angular: "22.3.0", "typescript (Angular)": "6.0.3", rxjs: "7.8.2", react: "19.3.1" }
verified: 2026-12-07 on Windows 11, Node 26.13.1
source: source/web/301-super-hero-to-legendary/phase-4-production/16-upgrades-and-production-review/
assets: []
---

# 16. Upgrades and the production review


## What you will be able to do
By the end of this lesson you will be able to:
- plan a framework upgrade as a routine: a runbook, one major at a time, a deprecation policy, evidence before and after
- Angular: ship a deprecation with a migration schematic and run it with `ng update`, and guard the version alignment of the Angular packages
- Angular: build a release gate that checks the controls of this level in one script, and fill in a review record. React: scan a code base for React 19 removals and for review findings, and write the review record
- review an application as a stranger would, with a checklist, evidence and a named owner for every go decision and every rollback

## Recap (a mixed review of the level)
1. Lesson 07: what makes `@tasks/domain/src/task` (or `@/features/tasks/model`) a boundary violation? <details><summary>Answer</summary>It bypasses the public `index.ts`; the check rejects deep imports.</details>
2. Lesson 10: which render mode fits a personal page, and which a page identical for everyone? <details><summary>Answer</summary>Client (or server with private caching) for personal pages; prerender for pages identical for everyone.</details>
3. Lesson 11: why `aria-disabled` for a button the user just pressed? <details><summary>Answer</summary>A `disabled` control leaves the Tab order and can lose focus, so a keyboard user loses their place.</details>
4. Lesson 12: why report `location.pathname` and not the full URL? <details><summary>Answer</summary>Query strings and fragments can carry personal data or tokens.</details>
5. Lesson 13: why are dependency versions pinned exactly, and why does CI use `npm ci`? <details><summary>Answer</summary>Pins make installs reproducible, and `npm ci` installs exactly the lockfile and fails on a mismatch; upgrades become deliberate, reviewed changes.</details>
6. Lesson 15: why should the shell and its remotes use the same framework major and minor? <details><summary>Answer</summary>Shared singletons must be the same build, or you get two copies of the framework in one page.</details>

## Why it matters
Software you do not upgrade does not stand still: browsers, Node, TypeScript, operating systems and security advisories move on, and the gap grows. The cost of an upgrade grows faster than the gap: two majors at once is not twice as hard as one, it is a different, much harder job. Teams that treat an upgrade as a rare project spend weeks and break things; teams that treat it as a **routine** (small, scheduled, automated, measured) spend hours. For a library or design system the same logic applies to **your consumers**: rename an input and tell nobody, and you have shipped a breaking change; rename it and ship a migration that fixes their templates, and you have shipped a feature.

A **production review** is the other half of the same discipline. Most outages do not come from clever bugs. They come from a source map nobody uploaded, a budget nobody enforced, a `localStorage` line that slipped in during a hurry, a header changed at the proxy, an upgrade nobody scheduled. Think of the pre-flight checklist of a pilot: the pilot knows every item, and still reads the list, because the dull checks are the ones that get skipped. A review is a small, repeatable ritual that makes the dull checks happen every time, by machine where possible and by people where not, so that the person who says "ship it" can point at evidence and the person on call at 03:00 has a rollback that was tried before.

## What you will build
| | Angular track | React track |
|---|---|---|
| Part 1: upgrades | `upgrade-lab`: a `kit-badge` that accepts the old input (`status`) and the new one (`state`), a `deprecate()` helper that warns once in development, a version guard `check-versions.mjs`, and a migration package `@code101/ui-kit-migrations` with a schematic run by `ng update --migrate-only` | `review-lab`: a scanner `scripts/scan.mjs` with an **upgrade** rule set, run over `samples/legacy` (React 18 style code that React 19 does not accept) |
| Part 2: the review | `release-gate-demo`: a small hardened app, `tools/release-gate.mjs` with 13 checks wired into `prebuild`, the review record `docs/release-review.md`, and a flawed starter the gate must reject | the same scanner with a **review** rule set, run over `samples/flawed` (breaks the rules of lessons 07, 11, 12 and 13), the review record, and one rule of your own |
| Then | a human review of `capstones/web-angular` | the manual review of Step 7 |

## Before you start
- Follow **one** track, **Angular** or **React**; the other is there to compare. The Angular track has two parts, A (upgrades) and B (the release gate); take a break between them. The React track is one project and needs **no `npm install`**: the scanner uses only built-in Node modules.
- Prerequisite lessons: 07 to 15 of this level are helpful (the review uses all of them), and the 201 level of your framework. Versions are exact teaching versions, not a claim that they are the newest.
- Work folders (created in the first step of each part): Angular part A `$HOME/code101/web301/lesson16-angular-upgrade`, Angular part B `$HOME/code101/web301/lesson16-angular-review`, React `$HOME/code101/web301/lesson16-react`. Nothing is installed globally.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/web/301-super-hero-to-legendary/phase-4-production/16-upgrades-and-production-review/` (folders `code/angular/upgrade`, `code/angular/review` and `code/react`; on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).

### What to install
| Tool | Version | Why you need it | Check it works | How to install |
|---|---|---|---|---|
| **Node.js with npm** | Node **26.13.1**, npm **11.20.0** (the React scanner itself needs only Node 22.12 or newer) | Runs the Angular CLI, the gate and the scanner | `node --version` prints `v26.13.1`; `npm --version` prints `11.20.0` | [Web 101 lesson 01, Step 3 and Step 4](../../101-zero-to-hero/phase-1-html-and-css/01-first-html-page.md#step-3-install-nodejs-it-includes-npm): Windows `winget install --id OpenJS.NodeJS.LTS --version 26.13.1 -e`; macOS and Linux: [nodejs.org/en/download/archive/v26.13.1](https://nodejs.org/en/download/archive/v26.13.1) |
| **VS Code** (any current release) | not pinned | Edit the files, open the terminal | **Help > About** shows a version | [Web 101 lesson 01, Step 1](../../101-zero-to-hero/phase-1-html-and-css/01-first-html-page.md#step-1-install-vs-code) |
| **A browser** (Angular track only) | Any current Chrome, Edge or Firefox | Shows the upgrade lab page and its console | `chrome://version`, `edge://version` or `about:support` shows a version | [Web 101 lesson 01, Step 2](../../101-zero-to-hero/phase-1-html-and-css/01-first-html-page.md#step-2-install-or-check-a-browser) |
| **Git** (Angular part A only) | any current release | `ng update` refuses to run on a working tree with uncommitted changes, and you read the migration as a `git diff` | `git --version` prints `git version 2.x.y` | Windows `winget install --id Git.Git -e`; macOS `brew install git` (or the Xcode command line tools: `xcode-select --install`); Ubuntu/Debian `sudo apt install git`; other systems: [git-scm.com/downloads](https://git-scm.com/downloads) |
| **npm packages** (Angular track, project-local) | `@angular/*` and `@angular/cli` 22.3.0, `rxjs` 7.8.2, `typescript` 6.0.3 | The framework, the CLI (`ng update`) and the compiler. **Do not** install the Angular CLI globally | After install: `npx ng version` lists `Angular CLI: 22.3.0` | `npm install --no-audit --no-fund` in each Angular project folder |

Port (Angular only): **4200** (`npm start`). If it is busy, find the process and stop it: Windows PowerShell `Get-NetTCPConnection -LocalPort 4200 | Select-Object OwningProcess` then `Stop-Process -Id <that number>`; macOS/Linux `lsof -i :4200` then `kill <PID>`. No `package-lock.json` is supplied for the Angular projects: `npm install` creates it, and the release gate then requires it. If PowerShell reports `npm.ps1 cannot be loaded`, write `npm.cmd` and `npx.cmd` instead of `npm` and `npx` (see Web 101 lesson 01, Step 4).

## Follow the Angular track: part A, upgrades
Skip this part if you follow React. The `code` folder is the project **before** the migration runs: the old attribute is still in `app.html` on purpose.

### Angular upgrade step 1. Create the folders
Where: a terminal (VS Code: **Terminal > New Terminal**).

**File: `terminal in any folder (Windows PowerShell)`**
```powershell
$root = "$HOME/code101/web301/lesson16-angular-upgrade"
New-Item -ItemType Directory -Force -Path "$root/src/app/kit", "$root/tools", "$root/packages/ui-kit-migrations/migrations/rename-badge-status" | Out-Null
Set-Location $root
```

**File: `terminal in any folder (macOS/Linux)`**
```bash
mkdir -p "$HOME/code101/web301/lesson16-angular-upgrade"/{src/app/kit,tools,packages/ui-kit-migrations/migrations/rename-badge-status}
cd "$HOME/code101/web301/lesson16-angular-upgrade"
```
Expected: no output. Check: `Get-Location` (PowerShell) or `pwd` shows a path ending in `lesson16-angular-upgrade`. In VS Code choose **File > Open Folder...**, open that folder, then **Terminal > New Terminal**: it starts in the project folder, where every later command of part A runs. Create each file below at the exact path shown (Explorer panel, right-click, **New File**) and save it.

### Angular upgrade step 2. Configuration
**File: `package.json`**
```json
{
  "name": "upgrade-lab",
  "version": "1.0.0",
  "private": true,
  "scripts": {
    "ng": "ng",
    "start": "ng serve --host localhost --port 4200",
    "check:versions": "node tools/check-versions.mjs",
    "prebuild": "npm run check:versions",
    "build": "ng build",
    "migrate": "ng update @code101/ui-kit-migrations --migrate-only --from=1.0.0 --to=2.0.0"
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
    "@code101/ui-kit-migrations": "file:packages/ui-kit-migrations",
    "typescript": "6.0.3"
  }
}
```
- `"@code101/ui-kit-migrations": "file:packages/ui-kit-migrations"` installs the migration package from a folder in this repository (npm links it into `node_modules`). A real library would publish it, usually **inside the library's own package**, so a consumer gets the migrations together with the new version.
- `migrate` runs the CLI's update command in **migrate-only** mode: do not change versions, just run the migrations of the named package between two versions. For a published package you would run `ng update @code101/ui-kit` and the CLI would install the new version first and then run its migrations.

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
                  "maximumWarning": "500kB",
                  "maximumError": "1MB"
                },
                {
                  "type": "anyComponentStyle",
                  "maximumWarning": "4kB",
                  "maximumError": "8kB"
                }
              ],
              "outputHashing": "all"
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
  <title>Upgrade lab</title>
  <base href="/">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <link rel="icon" href="data:,">
</head>
<body>
  <app-root></app-root>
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
```

**File: `src/main.ts`**
```ts
import { bootstrapApplication } from '@angular/platform-browser';
import { appConfig } from './app/app.config';
import { App } from './app/app';

bootstrapApplication(App, appConfig)
  .catch((err) => console.error(err));
```
Do **not** run `npm install` yet: `package.json` points at the migration package folder (`file:packages/ui-kit-migrations`), which step 6 creates. The install is at the end of step 6.

### Angular upgrade step 3. The version guard
**File: `tools/check-versions.mjs`**
```js
// Upgrade hygiene check: every Angular package in package.json must have the same exact version.
// Angular's CLI, build and compiler packages must match @angular/core; mixing versions causes confusing build errors.
import { readFileSync } from 'node:fs';

const manifest = JSON.parse(readFileSync('package.json', 'utf8'));
const versions = new Map();

for (const group of ['dependencies', 'devDependencies']) {
  for (const [name, version] of Object.entries(manifest[group] ?? {})) {
    if (name.startsWith('@angular/')) {
      versions.set(name, version);
    }
  }
}

const expected = versions.get('@angular/core');
const mismatches = [...versions].filter(([, version]) => version !== expected);

if (!expected || mismatches.length > 0) {
  console.error('Angular packages are not aligned:');
  for (const [name, version] of versions) {
    console.error(`  ${name} ${version}${version === expected ? '' : '  <-- differs from @angular/core'}`);
  }
  process.exit(1);
}

console.log(`Angular packages are aligned at ${expected} (${versions.size} packages).`);
```
`ng update` moves all Angular packages together. A hand edit (or an automated pull request that bumps only one package) leaves them apart and the build fails later with confusing errors. This guard fails early and says which package is out of line. It is **not** a semver engine: it compares exact strings, which is what your pinned manifest contains.

### Angular upgrade step 4. The library code, with a deprecation
**File: `src/app/kit/deprecate.ts`**
```ts
import { isDevMode } from '@angular/core';

const warned = new Set<string>();

// One console warning per deprecated feature, in development only: loud enough to be seen, quiet enough to be ignored in production.
export function deprecate(feature: string, advice: string): void {
  if (!isDevMode() || warned.has(feature)) {
    return;
  }
  warned.add(feature);
  console.warn(`[deprecated] ${feature}: ${advice}`);
}
```

**File: `src/app/kit/badge.ts`**
```ts
import { ChangeDetectionStrategy, Component, computed, effect, input } from '@angular/core';
import { deprecate } from './deprecate';

export type BadgeState = 'info' | 'success' | 'danger';

// Version 2.0.0 of the kit renamed the "status" input to "state". The old name still works for one major version.
@Component({
  selector: 'kit-badge',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: '<span class="badge" [attr.data-state]="effective()"><ng-content /></span>',
  styles: `
    .badge {
      display: inline-block;
      padding: 0.125rem 0.75rem;
      border: 2px solid CanvasText;
      border-radius: 0.5rem;
      font-weight: 600;
    }

    .badge[data-state='danger'] {
      border-style: dashed;
    }

    .badge[data-state='success'] {
      border-style: double;
    }
  `
})
export class KitBadge {
  readonly state = input<BadgeState>();

  /** @deprecated Use `state`. Removed in 3.0.0. */
  readonly status = input<BadgeState>();

  protected readonly effective = computed(() => this.state() ?? this.status() ?? 'info');

  constructor() {
    effect(() => {
      if (this.status() !== undefined) {
        deprecate('kit-badge [status]', 'use [state] instead; "status" is removed in 3.0.0.');
      }
    });
  }
}
```
This is the **four-part deprecation** every library should do together:
1. **The new API exists** (`state`) and the old one still works (`status`): a consumer can migrate on their own schedule.
2. **A `@deprecated` JSDoc tag** with the replacement and the removal version: editors strike through the old name and show the message at the call site.
3. **A run-time warning in development only**, once per feature (`warned`), naming the replacement. Not in production: users cannot act on it.
4. A **changelog entry and a migration** (next step), so the cost of moving is close to zero.
The three states are shown with border styles (solid, dashed, double) rather than colour alone: meaning must not rely on colour (lesson 04).

### Angular upgrade step 5. The app (still using the old API)
**File: `src/app/app.config.ts`**
```ts
import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';

export const appConfig: ApplicationConfig = {
  providers: [provideBrowserGlobalErrorListeners()]
};
```

**File: `src/app/app.ts`**
```ts
import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { BadgeState, KitBadge } from './kit/badge';

@Component({
  selector: 'app-root',
  imports: [KitBadge],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './app.html'
})
export class App {
  protected readonly current = signal<BadgeState>('info');
}
```

**File: `src/app/app.html`**
```html
<main>
  <h1>Upgrade lab</h1>
  <p>Task one: <kit-badge status="success">Done</kit-badge></p>
  <p>Task two: <kit-badge [status]="current()">In review</kit-badge></p>
  <p>Task three: <kit-badge state="danger">Blocked</kit-badge></p>
</main>
```
Two usages of the old name (one static attribute, one property binding), one of the new name. Notice that `status="success"` is a static string that is accepted only because it is one of the literals of `BadgeState` (`'done'` would be a compile error: the compiler checks the literal against the type).

### Angular upgrade step 6. The migration package
**File: `packages/ui-kit-migrations/package.json`**
```json
{
  "name": "@code101/ui-kit-migrations",
  "version": "2.0.0",
  "private": true,
  "description": "Migrations for the code101 UI kit (teaching package)",
  "ng-update": {
    "migrations": "./migrations/migration-collection.json"
  }
}
```
The `ng-update.migrations` field is how a package tells the CLI "I have migrations": it points at a **collection** file. There is no `type: module`: the schematic below is written as CommonJS, the format the schematics loader of the CLI expects for a plain JavaScript factory.

**File: `packages/ui-kit-migrations/migrations/migration-collection.json`**
```json
{
  "$schema": "../../../node_modules/@angular-devkit/schematics/collection-schema.json",
  "schematics": {
    "rename-badge-status": {
      "version": "2.0.0",
      "description": "Rename the status input of kit-badge to state in HTML templates",
      "factory": "./rename-badge-status/index#renameBadgeStatus"
    }
  }
}
```
Each migration has a `version`: `ng update` runs the migrations whose version is **greater than the `from` version and not greater than the `to` version**. `factory` is `path#exportedFunctionName`.

**File: `packages/ui-kit-migrations/migrations/rename-badge-status/index.js`**
```js
'use strict';

// Rename the deprecated "status" input of <kit-badge> to "state" in every HTML template of the project.
// A schematic is a function that receives a virtual copy of the project (the Tree) and edits it; the CLI writes the result.
const TAG = /<kit-badge\b[^>]*>/g;
const ATTRIBUTE = /(\s)(\[?)status(\]?=)/g;

function renameBadgeStatus() {
  return (tree, context) => {
    let changed = 0;
    tree.visit((path) => {
      if (!path.endsWith('.html') || path.includes('/node_modules/')) {
        return;
      }
      const buffer = tree.read(path);
      if (!buffer) {
        return;
      }
      const before = buffer.toString('utf-8');
      const after = before.replace(TAG, (tag) => tag.replace(ATTRIBUTE, '$1$2state$3'));
      if (after !== before) {
        tree.overwrite(path, after);
        changed += 1;
        context.logger.info(`kit-badge: renamed status to state in ${path}`);
      }
    });
    context.logger.info(`kit-badge migration finished: ${changed} file(s) changed.`);
  };
}

exports.renameBadgeStatus = renameBadgeStatus;
```
How the schematic works:
- A schematic is a function returning a **rule**: `(tree, context) => ...`. The `tree` is an in-memory copy of the project files; the CLI applies your edits to disk afterwards, so a failing migration leaves the files untouched.
- `tree.visit` walks every file; we select templates and skip `node_modules`.
- `TAG` finds each `<kit-badge ...>` opening tag (`[^>]*` also spans line breaks). `ATTRIBUTE` finds whitespace, an optional `[`, the word `status`, an optional `]` and `=` **inside that tag only** and replaces the word. `\s` before the name and `=` after it prevent matching `statusLabel` or `[attr.status]`.
- `context.logger.info` prints to the terminal where `ng update` runs.
- **Limits you must document** (a regular expression is not a parser): a `>` inside an attribute value ends the tag early; inline templates in `.ts` files are not visited (the exercise); usage through `ViewChild` or in TypeScript code is not seen. For a harder migration use the TypeScript or Angular template AST. Codemods are reviewed through `git diff` like any other change.

**Install the packages.** All files of steps 2 to 6 now exist. In the terminal in `lesson16-angular-upgrade` (Windows PowerShell, macOS and Linux):
```bash
npm install --no-audit --no-fund
```
Expected: a line like `added 3xx packages in 1m` (your count and time differ), a new `node_modules/` folder, `package-lock.json`, and a link `node_modules/@code101/ui-kit-migrations` that points at your `packages/ui-kit-migrations` folder. Check: `npx ng version` lists `Angular CLI: 22.3.0`. If npm fails with `ENOENT` and mentions `packages/ui-kit-migrations`, step 6 is incomplete: compare the folder with step 6.

### Angular upgrade step 7. Run it
In the terminal in `lesson16-angular-upgrade` (Windows PowerShell, macOS and Linux):
```bash
npm run check:versions
```
Expected output (npm prints two header lines first):
```text
Angular packages are aligned at 22.3.0 (8 packages).
```
(The 8 are the five `@angular/*` dependencies and the three `@angular/*` development packages.)

Start the app (the terminal stays busy while the server runs; stop it with **Ctrl+C**):
```bash
npm start
```
Expected: a build summary and a line like `Local: http://localhost:4200/` (typical text). Open http://localhost:4200/ with the browser console open (F12). **Predict first:** two `kit-badge` elements use the deprecated `status`. How many `[deprecated]` warnings appear in the console?

Expected: one page with the heading "Upgrade lab" and three lines, each with a bordered badge: "Done" (double border), "In review" (solid), "Blocked" (dashed). The console shows **one** line (typical form): `[deprecated] kit-badge [status]: use [state] instead; "status" is removed in 3.0.0.` The `warned` set suppresses the second warning for the same feature, so the answer is one, not two. Stop the server with Ctrl+C before the next section.

### Run the migration (Angular upgrade)
`ng update` expects a clean git working tree. In the same terminal, commit the starting point (the `.gitignore` of step 2 keeps `node_modules/` out of the commit):
```bash
git init
git add -A
git commit -m "before migration"
```
Expected: `Initialized empty Git repository ...`, then a summary such as `[main (root-commit) 1a2b3c4] before migration` and a list of created files (the hash and the branch name `main` or `master` differ). If git stops with `Please tell me who you are`, run these two commands (use your own name and address; they apply to this repository only) and repeat the `git commit` line:
```bash
git config user.name "Your Name"
git config user.email "you@example.com"
```
Then run the migration:
```bash
npm run migrate
```
Expected output (typical): the CLI prints its own header for executing migrations of the package, then our lines:
```text
kit-badge: renamed status to state in /src/app/app.html
kit-badge migration finished: 1 file(s) changed.
```
Check what happened:
```bash
git diff
```
Expected: two changed lines in `src/app/app.html` (git may open a pager; press **q** to leave it):
```diff
-  <p>Task one: <kit-badge status="success">Done</kit-badge></p>
-  <p>Task two: <kit-badge [status]="current()">In review</kit-badge></p>
+  <p>Task one: <kit-badge state="success">Done</kit-badge></p>
+  <p>Task two: <kit-badge [state]="current()">In review</kit-badge></p>
```
The third line was already using `state` and is untouched. Start `npm start` again and reload the page: the `[deprecated]` warning is gone (stop the server with Ctrl+C). Run `npm run build`: it succeeds (the version guard runs first).

## Follow the Angular track: part B, the release gate
Skip this part if you follow React. Allow extra time for the capstone review at the end.

### Angular review step 1. Create the folders
Where: a terminal (VS Code: **Terminal > New Terminal**). This is a **new** project folder, separate from part A.

**File: `terminal in any folder (Windows PowerShell)`**
```powershell
$root = "$HOME/code101/web301/lesson16-angular-review"
New-Item -ItemType Directory -Force -Path "$root/src/app", "$root/tools", "$root/docs" | Out-Null
Set-Location $root
```

**File: `terminal in any folder (macOS/Linux)`**
```bash
mkdir -p "$HOME/code101/web301/lesson16-angular-review"/{src/app,tools,docs}
cd "$HOME/code101/web301/lesson16-angular-review"
```
Expected: no output. Check: `Get-Location` (PowerShell) or `pwd` shows a path ending in `lesson16-angular-review`. Open it in VS Code (**File > Open Folder...**) and use **Terminal > New Terminal**; every later command of part B runs there. Create each file below at the exact path shown and save it.

### Angular review step 2. Configuration (everything the gate inspects)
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
`prebuild` makes the gate run before every build, locally and in CI: nobody can build a release without it. There is no `zone.js` (lesson 09) and every version is exact (lesson 13).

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
This one file carries four decisions from earlier lessons: **budgets** with an error limit (lesson 09; 300 kB and 500 kB are placeholders, replace them from your measured baseline), **no inline critical CSS** so a strict CSP is possible (lesson 13), **hidden source maps** (lesson 12), and hashed output file names for long caching (lesson 10).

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
Install the packages (this creates `package-lock.json`, which the gate requires). In the terminal in `lesson16-angular-review` (Windows PowerShell, macOS and Linux):
```bash
npm install --no-audit --no-fund
```
Expected: a line like `added 3xx packages in 1m` (your count and time differ), `node_modules/` and `package-lock.json` appear. Check: `npx ng version` lists `Angular CLI: 22.3.0`. `.npmrc` (`save-exact`, `fund`, `audit-level`) is read from this folder: `save-exact=true` makes any package you add later an exact pin, which the gate checks.

### Angular review step 3. The application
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
// In a real release, replace it with the redacting, rate-limited reporter of lesson 12.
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

// The demo token lives only in memory (lesson 13). Nothing is written to any browser storage.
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

### Angular review step 4. The gate
**File: `tools/release-gate.mjs`**
```js
// A release gate: automated checks for controls taught in Web 301. Passing is necessary, never sufficient:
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
  ['pinned-deps', '13', () => {
    const loose = dependencies.filter(([, range]) => !/^\d+\.\d+\.\d+(?:-[0-9A-Za-z.-]+)?$/.test(range));
    return loose.length === 0
      ? pass(`${dependencies.length} dependencies are exact versions`)
      : fail(`not exact: ${loose.map(([name]) => name).join(', ')}`);
  }],
  ['lockfile', '13', () =>
    existsSync('package-lock.json') ? pass('package-lock.json is present') : fail('package-lock.json is missing')],
  ['angular-aligned', '16', () => {
    const angular = dependencies.filter(([name]) => name.startsWith('@angular/'));
    const versions = new Set(angular.map(([, version]) => version));
    return versions.size === 1 ? pass(`${[...versions][0]} (${angular.length} packages)`) : fail(`found ${[...versions].join(', ')}`);
  }],
  ['no-zonejs', '09', () => {
    const polyfills = JSON.stringify(build.options?.polyfills ?? []);
    return manifest.dependencies?.['zone.js'] || polyfills.includes('zone.js')
      ? fail('zone.js is still part of the build')
      : pass('zoneless build');
  }],
  ['budgets', '09', () =>
    (production.budgets ?? []).some((budget) => budget.type === 'initial' && budget.maximumError)
      ? pass('initial budget has an error limit')
      : fail('no initial budget with maximumError')],
  ['hidden-source-maps', '12', () => {
    const maps = production.sourceMap;
    return maps === undefined || maps === false || maps.hidden === true
      ? pass('production maps are off or hidden')
      : fail('production source maps are public');
  }],
  ['csp-nonce', '13', () =>
    indexHtml.includes('ngCspNonce=') ? pass('index.html carries ngCspNonce') : fail('index.html has no ngCspNonce attribute')],
  ['no-inline-critical', '13', () =>
    production.optimization?.styles?.inlineCritical === false
      ? pass('critical CSS is not inlined (no inline script)')
      : fail('set optimization.styles.inlineCritical to false')],
  ['language-and-title', '11', () =>
    /<html[^>]*\slang="[a-z]/i.test(indexHtml) && /<title>[^<]+<\/title>/i.test(indexHtml)
      ? pass('lang and title are set')
      : fail('index.html needs a lang attribute and a title')],
  ['error-handler', '12', () =>
    sources.some(({ text }) => /provide:\s*ErrorHandler/.test(text))
      ? pass('a custom ErrorHandler is provided')
      : fail('no ErrorHandler provider found')],
  ['no-bypass', '13', () => {
    const hits = filesMatching(/bypassSecurityTrust/);
    return hits.length === 0 ? pass('no bypassSecurityTrust calls') : fail(`bypassSecurityTrust in ${hits.join(', ')}`);
  }],
  ['no-token-storage', '13', () => {
    const hits = filesMatching(/(?:local|session)Storage\.setItem\(\s*['"`][^'"`]*(?:token|jwt|secret|password)/i);
    return hits.length === 0 ? pass('no token written to web storage') : fail(`token in web storage: ${hits.join(', ')}`);
  }],
  ['ssr-allowed-hosts', '10', () => {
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

### Angular review step 5. The review record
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
| 07 | Architecture | Boundary check output, list of libraries with owners | | |
| 04 | Design system | Contrast ratios of changed token pairs, gallery screenshots for light, dark and forced colours | | |
| 09 | Performance | Initial size against budget, lab run before and after, 75th percentile LCP, INP and CLS from the field | | |
| 10 | Rendering | Render mode per route, allowed hosts, cache headers of personal routes | | |
| 11 | Accessibility | Keyboard pass, screen reader pass notes, axe results, open issues by severity | | |
| 15 | Micro frontends | Contract versions of every remote, fallback tested with a remote stopped | | |
| 12 | Observability | Error rate by release, redaction check, source maps uploaded and not deployed, alert test | | |
| 13 | Security | Response headers of the release candidate, `npm audit` result, dependency diff | | |
| 16 | Upgrades | Support end dates of Angular and Node, deprecations added or removed in this release | | |

## Risks accepted

| Risk | Why we accept it | Review date |
|---|---|---|
| | | |

## Sign-off

Engineering, security and accessibility sign here only after the gate is green and the table above has no empty row.
```
The record has **no numbers filled in**: that is deliberate. A number appears only when someone measured it for this release.

**Break point.** All files exist. Run the gate.

### Run it (Angular review)
In the terminal in `lesson16-angular-review` (Windows PowerShell, macOS and Linux):
```bash
npm run gate
```
**Predict first:** how many checks pass, fail and are skipped on this finished project, and why is one skipped?

Expected output (typical; npm prints two header lines first):
```text
PASS  pinned-deps          L13  11 dependencies are exact versions
PASS  lockfile             L13  package-lock.json is present
PASS  angular-aligned      L16  22.3.0 (8 packages)
PASS  no-zonejs            L09  zoneless build
PASS  budgets              L09  initial budget has an error limit
PASS  hidden-source-maps   L12  production maps are off or hidden
PASS  csp-nonce            L13  index.html carries ngCspNonce
PASS  no-inline-critical   L13  critical CSS is not inlined (no inline script)
PASS  language-and-title   L11  lang and title are set
PASS  error-handler        L12  a custom ErrorHandler is provided
PASS  no-bypass            L13  no bypassSecurityTrust calls
PASS  no-token-storage     L13  no token written to web storage
SKIP  ssr-allowed-hosts    L10  not a server-rendered app
Release gate: 12 passed, 0 failed, 1 skipped.
```
Twelve pass; `ssr-allowed-hosts` is skipped because `angular.json` has no `ssr` option (this is not a server-rendered app, lesson 10). Now build; the gate runs first:
```bash
npm run build
```
Expected: the same gate output, then a successful production build with the bundle tables. If your initial size is above the 300 kB warning, that is data for your baseline (lesson 09), not a failure of the lesson.

### Review an existing application: `capstones/web-angular` (Angular review)
The capstone is the same Task and Teams app that Angular 201 prepared you for. Review it **as a stranger would**, using the table of `docs/release-review.md`. Write findings (area, evidence, severity, recommendation); this lesson does **not** claim what you will find. Where to look:
| Area | Where in the capstone | Questions to answer |
|---|---|---|
| 07 Architecture | `capstones/web-angular/TDD.md` section 8 (project structure), `source/phase-5-ship/05-build-run-ship/code/src/app` | Where are the slices and boundaries? What stops a screen from importing another screen's internals? Could a boundary check like lesson 07's be added, and what would its first run report? |
| 09 Performance | TDD section 3.3 (the 250 kB gzip target), `angular.json` budgets, the build output | Does the build enforce the stated target? Is every route except login lazy? |
| 10 Rendering | TDD section 4 | The app is client-rendered by design: which of its pages would justify server rendering, and what would that cost? |
| 11 Accessibility | TDD section 7.5, chapter 04 (WCAG) | Which of the WCAG 2.2 items of lesson 11 are covered by automated means, and which are only manual? |
| 12 Observability | Chapter 04 (error handling) | Is there an error reporting path with redaction and release tagging? |
| 13 Security | TDD sections 7.3 and 7.4 (token storage, CSP), nginx configuration of phase 5 | The CSP allows `'unsafe-inline'` for styles as a documented exception: what would the nonce approach of lesson 13 need from its nginx? Is the token ever outside memory? |
| 16 Upgrades | `VERSIONS.md` | Which versions are pinned, what are their support end dates, who owns the next upgrade? |
Run your own copy of the gate. In the repository (not in your lab folder), create the folder `capstones/web-angular/source/phase-5-ship/05-build-run-ship/code/tools/`, copy your `tools/release-gate.mjs` into it, open a terminal in `capstones/web-angular/source/phase-5-ship/05-build-run-ship/code` and run `node tools/release-gate.mjs` (the script reads `package.json`, `angular.json`, `src` and `package-lock.json` of the folder you run it in; it needs no `npm install`). Delete the copied file afterwards if you do not want to keep it. Record which checks pass, fail or skip **and** whether each result is a true or a false positive.

## Follow the React track
Skip this part if you follow Angular. Nothing in this track installs a package; the codemod commands in Step 5 are shown for your real project, not for this lab folder.

### React step 1. The upgrade ladder
```mermaid
flowchart TD
    A["1. Read the upgrade guide and the changelog"] --> B["2. Go to the last minor of the old major (React 18.3 warns about what 19 removes)"]
    B --> C["3. Fix the warnings; run the scan"]
    C --> D["4. Run the codemods; review every diff"]
    D --> E["5. Update the types (TypeScript)"]
    E --> F["6. Upgrade React in a branch; check third-party libraries"]
    F --> G["7. Canary: small share of users, watch errors and Web Vitals (lesson 12)"]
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

**Cadence policy (write it in your ADR):** for example "patch updates within a week, minor within a month, majors within a quarter of the stable release, security fixes immediately". The numbers are yours to choose from your risk and team size; the point is that the rule exists and is automated (Dependabot, lesson 13).

### React step 2. Folders and project files
Where: a terminal (VS Code: **Terminal > New Terminal**). The only tool needed is Node (check: `node --version` prints `v26.13.1`).

Windows PowerShell:
```powershell
New-Item -ItemType Directory -Force "$HOME/code101/web301/lesson16-react/scripts", "$HOME/code101/web301/lesson16-react/samples/legacy", "$HOME/code101/web301/lesson16-react/samples/flawed/src/features/tasks"
Set-Location "$HOME/code101/web301/lesson16-react"
```
macOS/Linux:
```bash
mkdir -p "$HOME/code101/web301/lesson16-react/scripts" "$HOME/code101/web301/lesson16-react/samples/legacy" "$HOME/code101/web301/lesson16-react/samples/flawed/src/features/tasks"
cd "$HOME/code101/web301/lesson16-react"
```
Expected: no output from `mkdir`/`cd` (PowerShell lists the folders it created). Open `lesson16-react` in VS Code (**File > Open Folder...**) and use **Terminal > New Terminal**: every later command runs in this folder. Create each file below at the exact path shown and save it.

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

### React step 3. The scanner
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
    id: 'L07-deep-import',
    severity: 'error',
    set: 'review',
    message: 'Import a feature only through its index.ts (lesson 07)',
    test: has(/from ['"]@\/features\/[^/'"]+\/[^'"]+['"]/),
  },
  {
    id: 'L07-cross-feature',
    severity: 'error',
    set: 'review',
    message: 'Features must not import each other (lesson 07)',
    test: (line, file) => {
      const imported = /from ['"]@\/features\/([^/'"]+)/.exec(line)?.[1];
      const owner = /(?:^|\/)features\/([^/]+)\//.exec(file)?.[1];
      return Boolean(imported && owner && imported !== owner);
    },
  },
  {
    id: 'L11-clickable-div',
    severity: 'error',
    set: 'review',
    message: 'A div with onClick is not keyboard accessible: use a button (lesson 11)',
    test: has(/<div[^>]*\bonClick=/),
  },
  {
    id: 'L11-img-alt',
    severity: 'error',
    set: 'review',
    message: 'An img needs an alt attribute, empty if decorative (lesson 11)',
    test: has(/<img\b(?![^>]*\balt=)[^>]*>/),
  },
  {
    id: 'L12-swallowed-error',
    severity: 'warn',
    set: 'review',
    message: 'An empty catch hides errors: report or handle them (lesson 12)',
    test: has(/catch\s*(\([^)]*\))?\s*\{\s*\}/),
  },
  {
    id: 'L13-raw-html',
    severity: 'error',
    set: 'review',
    message: 'dangerouslySetInnerHTML without a sanitizer in the file (lesson 13)',
    unlessFile: /sanitize/i,
    test: has(/dangerouslySetInnerHTML/),
  },
  {
    id: 'L13-token-storage',
    severity: 'error',
    set: 'review',
    message: 'A token in web storage can be read by any injected script (lesson 13)',
    test: has(/(localStorage|sessionStorage)\.setItem\(\s*['"][^'"]*(token|jwt|secret)[^'"]*['"]/i),
  },
  {
    id: 'L13-token-in-url',
    severity: 'error',
    set: 'review',
    message: 'A token in a URL ends up in history and logs (lesson 13)',
    test: has(/[?&](access_)?token=/),
  },
  {
    id: 'L13-secret-in-env',
    severity: 'error',
    set: 'review',
    message: 'VITE_ variables are shipped to every visitor: no secrets (lesson 13)',
    test: has(/VITE_[A-Z0-9_]*(SECRET|PRIVATE|PASSWORD|API_KEY|TOKEN)/),
  },
  {
    id: 'L13-unsafe-inline',
    severity: 'error',
    set: 'review',
    message: "A CSP with 'unsafe-inline' or 'unsafe-eval' weakens script protection (lesson 13)",
    test: has(/'unsafe-inline'|"unsafe-inline"|unsafe-eval/),
  },
  {
    id: 'L13-unpinned-dependency',
    severity: 'error',
    set: 'review',
    message: 'Dependencies must be exact versions (lesson 13)',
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

### React step 4. The legacy sample (React 18 style)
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

### React step 5. Run the upgrade scan
In the terminal in `lesson16-react` (Windows PowerShell, macOS and Linux):
```bash
node scripts/scan.mjs samples/legacy --rules upgrade
```
Expected output (typical; the exit code is 1 because there are errors: PowerShell `$LASTEXITCODE`, macOS/Linux `echo $?`):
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

### React step 6. The flawed project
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

**Predict before you run:** write down how many findings you expect and which of lessons 07, 11, 12 and 13 each belongs to. Then run, in the terminal in `lesson16-react` (Windows PowerShell, macOS and Linux):
```bash
node scripts/scan.mjs samples/flawed --rules review
```
Expected output (typical; exit code 1):
```text
package.json:5 [error] L13-unpinned-dependency: Dependencies must be exact versions (lesson 13)
package.json:7 [error] L13-unpinned-dependency: Dependencies must be exact versions (lesson 13)
src/Notes.tsx:2 [error] L13-raw-html: dangerouslySetInnerHTML without a sanitizer in the file (lesson 13)
src/Row.tsx:3 [error] L11-clickable-div: A div with onClick is not keyboard accessible: use a button (lesson 11)
src/Row.tsx:5 [error] L11-img-alt: An img needs an alt attribute, empty if decorative (lesson 11)
src/auth.ts:2 [error] L13-token-storage: A token in web storage can be read by any injected script (lesson 13)
src/auth.ts:6 [error] L13-token-in-url: A token in a URL ends up in history and logs (lesson 13)
src/config.ts:1 [error] L13-secret-in-env: VITE_ variables are shipped to every visitor: no secrets (lesson 13)
src/features/tasks/TaskList.tsx:1 [error] L07-deep-import: Import a feature only through its index.ts (lesson 07)
src/features/tasks/TaskList.tsx:1 [error] L07-cross-feature: Features must not import each other (lesson 07)
src/swallow.ts:5 [warn] L12-swallowed-error: An empty catch hides errors: report or handle them (lesson 12)
vite.config.ts:1 [error] L13-unsafe-inline: A CSP with 'unsafe-inline' or 'unsafe-eval' weakens script protection (lesson 13)
12 findings in 8 files (error: 11, warn: 1)
```

### React step 7. What the scanner cannot see: the manual review
The scan covered what a regular expression can see. Now read the project as a reviewer and walk the production checklist. Copy this table into a document and fill the last column for **your own project** (for the flawed sample, write what you would ask the author).

| Lesson | Question | Evidence to ask for |
|---|---|---|
| 07 | Does every slice have an `index.ts`, and does `npm run lint` enforce the boundaries in CI? | Lint config, CI log |
| 04 | Are tokens the single source of colours; does the contrast command pass in both modes? | `npm run contrast` output |
| 11 | Can the main flows be done by keyboard; is there a manual accessibility checklist per release and an owner? | Checklist with dates, screen-reader notes |
| 15 | If remotes exist: what happens when one is down; who owns its contract and CSP origin? | Failure test, contract document |
| 09 | Is the compiler (or manual memoization) verified with a profile; can it be switched off? | Profiler recordings, rollback switch |
| 08 | Is there a bundle budget in CI based on measurements; are long lists virtualized or paged with an accessible alternative? | Budget file and last report |
| 10 | If server rendering is used: is every Server Function authorized and validated; are framework and React patched? | Code review of each action, version and advisory log |
| 12 | Are errors reported from all four doors, with redaction; are field Web Vitals tracked per release; do alerts have owners? | Dashboard, alert rules, runbook |
| 13 | CSP, headers, token storage, sanitizing, `npm ci`, signatures, audit gating, update pull requests? | Headers from `curl`, workflow, audit log |
| 16 | Is there an upgrade cadence and a written rollback plan; did the upgrade scan run clean? | ADR, rollback steps, scan output |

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
For the flawed sample the decision is **NO-GO**: the token in `localStorage` and in a URL, the raw HTML without sanitizing, the secret in a `VITE_` variable and the `unsafe-inline` CSP each break a lesson-13 rule that protects users; the scan gives the file and line, the record gives the owner and the date.

## How it works
**Upgrades (both frameworks).**
1. **A framework gives you promises.** Angular: from version 22 a **major release comes about every 12 months** (before that every 6); every major is supported for **24 months**, 12 months **active** and 12 months **long-term support** (critical and security fixes only). A deprecated API stays for **at least the next major release** and is removed only in a major; minors are backward compatible; the compiler ABI is stable across patch versions of one minor. Dates in the documentation are guidance and can change. React: React 19 removed APIs that were deprecated for years, and React 18.3 is identical to 18.2 except that it logs warnings for exactly those APIs, so you can fix them while still on the old major.
2. **Tools do the mechanical part.** Angular's `ng update` installs the new version and then runs each package's **migrations** (schematics listed under `ng-update.migrations`) for the version range you crossed; the interactive guide at https://angular.dev/update-guide lists the manual steps no migration can do. React publishes codemods for the same job. Update **one major at a time**: migrations and codemods are written for adjacent versions. Always run them on a clean branch and review the diff.
3. **Your own promises** should be at least as clear: every API that other teams use goes through the same four stages: announce, warn, migrate, remove (in a major). Ship the new API first, the warning second, and a migration with both.
4. **A scanner or a schematic is a pattern matcher, not a parser.** It is small and easy to extend, and it **misses** what is not on one line or not in a pattern, and **raises false alarms** (a comment that contains `ReactDOM.render(`, a vendored library). Use the proper tools for the same jobs where they exist (TypeScript, ESLint, the compiler's `strictTemplates`, `npm audit`); use a scanner for triage and for teaching the team the list, and as a gate only with a cleaned baseline and an owner. A regular expression is fine for renames, not for structural changes.

**Misconception:** "an upgrade is a version bump" or "if the tests pass after `ng update`, the upgrade is done." The tool changes code; behaviour, performance, bundle size, accessibility and third-party libraries still have to be verified. An upgrade is a project with a scope, an exit test (the scan, the build, the profile, the error rate), a rollout plan and a rollback plan.

### The upgrade runbook
| Step | What | Evidence to keep |
|---|---|---|
| 0. Baseline | Build and key journeys green; record bundle sizes, Core Web Vitals and build time | Numbers from lesson 09 |
| 1. Read | The update guide or release notes for from and to versions; the support table (is your current major still supported?) | Notes in the pull request |
| 2. Prepare | The Node and TypeScript versions the new major requires; third-party libraries for a compatible release (`npm outdated`, peer ranges); the last minor of the old major with warnings read | Compatibility table |
| 3. Branch | One branch, one major version; no refactoring mixed in | Branch name and scope |
| 4. Run | `ng update` or the codemods, then each other package; review `git diff` | One commit per step |
| 5. Fix | Compile errors, deprecated-API warnings, manual guide steps | List of manual changes |
| 6. Verify | Build, journeys, accessibility pass, bundle and vitals against the baseline | Before and after numbers |
| 7. Roll out | Canary or staged release; watch the error rate (lesson 12) | Dashboard links |
| 8. Roll back | The previous artifact is kept and redeployable; data and API contracts did not change in this release | Rollback tested once |

### Why this, not that (ADR 16a: how far behind may we be?)
| Policy | For | Against |
|---|---|---|
| Always the newest major within weeks | Smallest steps; security fixes at once; migration tooling freshest | Constant work; early adopters meet bugs and lagging libraries |
| Each major within about a quarter, never later than the end of active support | Predictable cadence; help and fixes available; one major per step | A standing budget every year |
| Stay on LTS and jump when support ends | Fewest upgrades | Skipping a major is not supported by the tools; big risky jumps; only security fixes meanwhile |
| Never upgrade | Zero work today | Unpatched security issues, unsupported browsers and Node, eventually a rewrite |

**Decision:** upgrade each major within one quarter of its release, area by area (a page cannot hold two framework versions, so the order follows page composition), schedule it like a feature, and treat "support ends within six months" as an incident-level warning.

**The production review (both frameworks).**
1. **Layered verification.** Machines check what is cheap and exact (versions, configuration, forbidden calls); people check what needs judgement (is this accessible, is this risk acceptable, is the rollback realistic).
2. **Evidence over opinion.** Each row of the review record asks for an artefact: output, link or measurement. A "yes" without evidence is recorded as unknown; an empty row is a finding, not a guess.
3. **Go/no-go is a decision with an owner.** The record names the release owner, the rollback owner and every accepted risk with a review date, so a later incident traces to a decision and a person, not a mood.
4. **Rollback is part of the release.** The previous build is kept, the data and API changes of the release are backward compatible, and the rollback command was run at least once before it was needed.

### Why this, not that (ADR 16b: gate in the build, in CI only, or by review?)
| Option | For | Against |
|---|---|---|
| A script in `prebuild` and in CI | Cannot be forgotten; fast local feedback; same command everywhere | A developer can edit the script or skip `prebuild` locally (CI is the real enforcement) |
| CI only | Not skippable by one developer; heavier checks possible | Feedback arrives later; local builds differ from CI |
| Human review only | Handles judgement | Slow, inconsistent, forgets the dull checks |
| A dedicated tool per concern (dependency scanners, header scanners, accessibility runners, bundle services) | More depth per concern | Many tools and reports; someone must integrate and own them |

**Decision:** a small script for the cheap, exact checks in `prebuild` **and** CI, specialised tools where depth matters, and the human record for everything else.

## When not to use this
- A migration schematic for a library with one consumer: a message in the pull request is cheaper. Write schematics when many repositories depend on you.
- Automatic upgrade pull requests for **majors**: bots are good at minors and patches; a major is planned work. And never `--force` or `--legacy-peer-deps` to silence peer errors you do not understand.
- Codemods on a dirty working tree or without reviewing the diff; an upgrade the day before a feature freeze or a launch.
- A gate with dozens of checks nobody understands: each check must point to a lesson, an owner and a fix; delete checks that pass for the wrong reason, and keep a check a warning until it is accurate, or people learn to bypass the gate.
- Treating a green gate or a clean scan as approval. It is a precondition for the review, not the review. Reviews with no authority to say no: if go/no-go is always "go", stop the ritual and fix the organisation.

## Failure modes to review
| Failure | What it looks like | Guard |
|---|---|---|
| Big-bang upgrade or skipped major | A year of changes lands at once and nobody can bisect; `ng update` refuses | Small steps, one major at a time |
| Half-updated packages, wrong Node or TypeScript | Odd compile errors; the build fails in CI but not locally | Version guard in CI (`check:versions`), exact pins, Node pinned in CI and `engines` |
| A library blocks the major | A library pins the old major or uses removed APIs | Check peer ranges early; replace, fork or wait with a documented deadline and an owner per dependency |
| Migration or codemod changed too much, too little or behaviour | A usage was missed (inline template, TypeScript code) or unrelated text changed | Review the diff; the compiler finds missed usages after the old API is removed; run the flows; canary |
| Deprecation without a path, or a surprise removal | Consumers see a warning they cannot fix, or break on a minor release | New API first, warning second, migration with both; removal only in a major, announced a major before |
| No rollback | A bad deploy cannot be reverted because the data format changed | Backward-compatible API and storage changes across the release boundary; rehearse the rollback each quarter |
| Gate gaming or rot | A check passes because of a renamed variable, or the layout changes and checks silently skip | Review changes to the gate like security changes (code owners); keep a project that **must** fail specific checks |
| Evidence theatre, a checklist that grows forever | Links nobody opens; release day becomes paperwork | Sample two rows at every review; move proven checks into the gate; remove rows that never find anything |
| Accepted risks forgotten, Friday releases | A risk accepted "for now" is still there two years later; problems appear while nobody is around | A review date on every accepted risk; a release calendar and a freeze rule; staged rollouts |
| A security patch waits for the release train | An advisory sits for weeks | A fast path: patch-only releases with a shortened checklist |

## Measurements to take
1. **Currency:** how many majors behind the newest each application is, the number of days until the current major leaves support, and the age of the oldest dependency more than one major behind.
2. **Upgrade cost:** hours and manual fixes per upgrade; trend them, they should shrink. Deprecated-API usages per application, and how many repositories still use each API you deprecated one major after the announcement.
3. **Effect on users:** bundle size, build time, error rate and field Web Vitals (p75) per release across an upgrade, compared with the previous release over the same hours.
4. **Gate and review health:** how often the gate or scan fails a pull request and how often the failure was real; findings by severity and the median age of an open finding; hours per release spent on the human review.
5. **Release outcomes:** failed or rolled-back releases per quarter, time to detect and time to recover, the time from a security advisory to the deployed fix, and production incidents a check or row should have caught (each one becomes a new check or row).

## Production checklist (the level on one page)
- [ ] **Upgrades:** the current framework major, Node and TypeScript are inside their support windows, with end dates on a calendar; a named owner and a quarterly slot; the runbook is in the repository; the version guard runs in CI; majors are scheduled work; a rollback was rehearsed.
- [ ] **Types and tooling (lessons 01 to 06):** strict TypeScript at the boundaries, runtime validation of network data, a pinned workspace with an affected-only CI, a generated and checked API client.
- [ ] **07 Boundaries:** every slice has a public API, an owner and an enforced boundary check.
- [ ] **04 Design system, 08 and 09 performance:** components read tokens with measured contrast; budgets fail the build; the UI updates through signals (Angular) or the compiler is pinned and the app runs without it (React); field Core Web Vitals are reviewed.
- [ ] **10 Rendering:** every route has a deliberate render mode, allowed hosts are set, personal pages are never shared-cached.
- [ ] **11 Accessibility:** focus, announcements and dialogs are shared code; keyboard and screen reader passes are recorded.
- [ ] **12 Observability:** errors are redacted, rate limited and tagged with the release; source maps are uploaded, not deployed.
- [ ] **13 Security:** a CSP with a nonce, Trusted Types where supported, tokens in memory, exact origin allow-lists, pinned and reviewed dependencies.
- [ ] **14 and 15 Release and micro-frontends:** contracts are versioned, every remote has a fallback, the framework is aligned across applications, the release is staged with stop conditions.
- [ ] **The review itself:** the gate or scan is green, the review record is complete, go/no-go has a named owner, accepted risks have owners and dates.

## Try it
Do the exercise of your track.

### Try it (Angular, part A)
Starter file: `exercise/starter/angular/upgrade/packages/ui-kit-migrations/migrations/rename-badge-status/index.js` (copy it over the project file, or edit your Angular upgrade step 6 file to match). The starter differs from Angular upgrade step 6 in exactly one place, inside the `tree.visit` callback:

**File: `exercise/starter/angular/upgrade/packages/ui-kit-migrations/migrations/rename-badge-status/index.js` (the changed lines)**
```js
      // TODO: templates can also be written inline in a component's .ts file. Accept those files too.
      if (!path.endsWith('.html') || path.includes('/node_modules/')) {
        return;
      }
```
1. **Guided:** the schematic only visits `.html` files. Create `src/app/inline.ts` with a component whose inline `template` contains `<kit-badge status="info">x</kit-badge>`:

**File: `src/app/inline.ts`**
```ts
import { Component } from '@angular/core';
import { KitBadge } from './kit/badge';

@Component({
  selector: 'app-inline',
  imports: [KitBadge],
  template: '<kit-badge status="info">x</kit-badge>'
})
export class Inline {}
```
`ng update` needs a clean working tree, so commit first (in the terminal in `lesson16-angular-upgrade`: `git add -A`, then `git commit -m "inline template"`), then run `npm run migrate` and see that `inline.ts` stays unchanged (the log says `0 file(s) changed.`; restore the tree with `git restore .` if the run changed anything). Then follow the TODO in `index.js` to include `.ts` files (the changed lines are shown above) and run `npm run migrate` again. Predict the number in the final log line.
2. **Change:** write the **changelog entry** for 2.0.0 and the plan for 3.0.0: what is announced, where, how consumers find usages (`@deprecated` strikethrough, the dev warning, the migration), and what must be true before `status` can be deleted.
3. **Stretch (optional):** decide your organisation's rule for how many majors a deprecated API may live, and what happens to a consumer team that has not migrated by then.

<details><summary>Solution</summary>

The solution changes only the condition inside the `tree.visit` callback of `index.js` (the rest of the file is Angular upgrade step 6):
```js
      // Templates live in .html files or inline in a component's .ts file.
      const hasTemplate = path.endsWith('.html') || path.endsWith('.ts');
      if (!hasTemplate || path.includes('/node_modules/')) {
        return;
      }
```
With the solution and the `inline.ts` file, a run on the original project (neither file migrated yet) reports `2 file(s) changed.` (`app.html` and `inline.ts`); if `app.html` was already migrated and committed by the first run, it reports `1`. The `.ts` rule is broader: it also sees TypeScript strings that merely contain the text, which is why the diff must be reviewed. Rung 2: the changelog says what was added (`state`), what was deprecated (`status`), the removal version, the command to migrate and the date; the 3.0.0 plan lists the readiness measure (no consumers left in your repositories, or an agreed exception) and the major version it ships in. Rung 3: for example "one major, then removal; teams that miss it pin the old major and own the consequences".

</details>

### Try it (Angular, part B)
Starter file: `exercise/starter/angular/review/src/app/session.ts` (copy it over the project file, or replace the content of your `session.ts` with this text).

**File: `exercise/starter/angular/review/src/app/session.ts`**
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

Rung 1. The starter run prints (derived by reading the code) these two lines among the others:
```text
FAIL  no-bypass            L13  bypassSecurityTrust in src/app/session.ts
FAIL  no-token-storage     L13  token in web storage: src/app/session.ts
Release gate: 10 passed, 2 failed, 1 skipped.
```
and exits with code 1, so `npm run build` stops at `prebuild`. The repaired file is:

**File: `exercise/solution/angular/review/src/app/session.ts`**
```ts
import { Injectable, computed, signal } from '@angular/core';

// The demo token lives only in memory (lesson 13). Nothing is written to any browser storage.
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
  ['no-inline-script', '13', () =>
    /<script(?![^>]*\ssrc=)[^>]*>/i.test(indexHtml)
      ? fail('index.html contains an inline script')
      : pass('index.html has no inline script')],
```
Prove it by adding `<script>console.log(1)</script>` to `src/index.html`: the gate must report `FAIL  no-inline-script` and exit 1; then remove it. Remember that adding a check changes the totals line (13 passed). Rung 3: block on security and correctness checks with no false positives (pins, lockfile, bypass, token storage); warn on heuristics; exceptions are written in the review record with an owner and an expiry date.

</details>

### Try it (React)
**Rung 1, guided.** Replace the content of `scripts/extra-rules.mjs` with the starter below (it is also `exercise/starter/react/scripts/extra-rules.mjs` in the source pack). It defines a rule `react19-create-factory` that never matches (`TODO 1`). Run the upgrade scan and see that `Factory.jsx` is not reported. Make the rule's `test` return true for lines that call `createFactory(`. Goal: the output gains one line, `Factory.jsx:3 [error] react19-create-factory: createFactory was removed: use JSX`, and the summary becomes `9 findings in 6 files (error: 8, info: 1)`.

**File: `scripts/extra-rules.mjs`** (starter)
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
Run `node scripts/scan.mjs samples/legacy --rules upgrade` first to see that `Factory.jsx` is still not reported, then change the `test` and run it again.

**Rung 2, change.** Write a review rule `L13-target-blank`: an `<a ... target="_blank">` without `rel="noopener noreferrer"` (hint: a negative lookahead like the one in `L11-img-alt`). Add a sample file that triggers it. Is this rule still worth having in a project where every modern browser implies `noopener` for `_blank`?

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
1. How long may a deprecated Angular API live, and when can it be removed? <details><summary>Answer</summary>At least through the next major release (at least about 12 months); removal happens only in a major release.</details>
2. Why does `ng update` need a clean git working tree, and why do codemods? <details><summary>Answer</summary>So every change the tool makes is isolated in the diff and can be reverted; an uncommitted tree mixes your work with the migration.</details>
3. React: why upgrade to React 18.3 before 19? <details><summary>Answer</summary>18.3 is identical to 18.2 but logs warnings for the APIs React 19 removes, so you can fix them while still on the old major.</details>
4. Find the bug: a migration regular expression replaces `status` anywhere in the file. <details><summary>Answer</summary>It would also rename unrelated words and attributes of other components; limit it to the `kit-badge` tag and the exact attribute forms.</details>
5. Why is the gate wired into `prebuild` **and** CI, and what does a green gate not tell you? <details><summary>Answer</summary>`prebuild` gives fast local feedback and cannot be forgotten; CI is the enforcement a single developer cannot skip. A green gate does not tell you whether budgets are sensible, whether the app is accessible, whether a risk is acceptable or whether the rollback works.</details>
6. Why does the review record name who accepted each risk, and why keep a deliberately flawed project? <details><summary>Answer</summary>A risk with no owner and no date is a surprise waiting to happen. The flawed project tests the gate itself: the gate must fail on it, otherwise the checks have silently stopped working.</details>

## Common mistakes

### Common mistakes (Angular, part A)
| Symptom or error text | Cause | Fix |
|---|---|---|
| Typical message: `Repository is not clean. Please commit or stash any changes before updating.` | `ng update` found uncommitted changes | Commit or stash, or use `--allow-dirty` on a throw-away copy |
| Typical message that the package or migrations cannot be found | `npm install` was not run, so the `file:` package is not in `node_modules`, or the `ng-update` field is misspelled | Run `npm install`; check `packages/ui-kit-migrations/package.json` |
| The migration runs but changes 0 files | The version range does not include 2.0.0, or the templates were already migrated | Use `--from=1.0.0 --to=2.0.0`; look at `git diff` |
| Typical error that a schematic factory cannot be found | The `factory` path or the exported name is wrong | The path is relative to the collection file; the name after `#` must be exported with `exports.<name>` |
| `check:versions` reports `differs from @angular/core` | One package was bumped alone | Set all `@angular/*` packages to the same version, or run `ng update` |
| After migration the template fails to compile on `[state]` | The component still lacks the `state` input (older kit version) | Install the kit version that has it before running the migration |
| `git` says it needs your identity | `user.name` and `user.email` are not set | `git config user.name "Your Name"` and `git config user.email "you@example.com"` |

### Common mistakes (Angular, part B)
| Symptom or error text | Cause | Fix |
|---|---|---|
| `FAIL lockfile ... package-lock.json is missing` | `npm install` was not run, or the lockfile is git-ignored | Run `npm install` and commit the lockfile |
| `FAIL pinned-deps ... not exact: <names>` | A dependency has `^` or `~` (for example after `npm install <pkg>` without `.npmrc`) | Pin the version; keep `.npmrc` with `save-exact=true` |
| `FAIL angular-aligned ... found 22.3.0, 22.2.4` (typical form) | One Angular package was changed alone | Set all `@angular/*` packages to the same version, or run `ng update` |
| `FAIL no-inline-critical` | `optimization.styles.inlineCritical` is missing or `true` in `angular.json` | Set it to `false` under `optimization.styles` of the production configuration |
| The gate prints nothing and exits at once | Not run from the project folder (it reads `package.json` in the current folder) | `cd` into the project and run `npm run gate` |
| Typical message: `SyntaxError ... Unexpected token` in `angular.json` | A trailing comma or comment slipped in; the gate reads strict JSON | Fix the JSON |
| `npm run build` stops with `npm ERR!` after the gate output | Exit code 1 from the gate is reported as a script failure; the FAIL lines above it are the real reason | Read the FAIL lines |

### Common mistakes (React)
| Symptom or error text | Cause | Fix |
|---|---|---|
| Typical: `Cannot find module` for `extra-rules.mjs` | You ran `node` from a folder other than the project root, or the file is missing | `cd` to `lesson16-react` and check `scripts/extra-rules.mjs` |
| `Usage: node scripts/scan.mjs <folder> ...` | No folder or a wrong `--rules` value | Use `upgrade`, `review` or `all` |
| `No findings.` on a folder you expected to fail | The file extension is not in the `extensions` set, or the files sit in a folder the scan does not read (`node_modules`) | Check the file names and the `extensions` set |
| Typical: `ENOENT: no such file or directory, scandir 'samples/legacy'` | Wrong working directory | Run from the project root |
| The exit code is 0 but there are warnings | Only `error` fails the run | By design (React step 3) |
| Codemod changed files you did not expect | You ran it on a dirty tree or the whole repository | Reset, commit first, run on one folder, review the diff |

## Best practice
Treat upgrades as routine work with a runbook: upgrade one major at a time, never remove an API without a deprecation period, a warning and a migration, and measure before and after. Make the dull checks automatic and cheap, keep the judgement checks human and evidenced, name the owner of every go decision and every rollback, and test the gate with a project that must fail. Source: Angular, Versioning and releases https://angular.dev/reference/releases and Update guide https://angular.dev/update-guide ; React, React 19 Upgrade Guide https://react.dev/blog/2024/04/25/react-19-upgrade-guide ; OWASP, Application Security Verification Standard https://owasp.org/www-project-application-security-verification-standard/

## Summary
- You planned an upgrade as a routine with a runbook, a deprecation policy and evidence.
- You automated the cheap checks (a migration, a version guard, a scan, a release gate) and kept the judgement checks human.
- You wrote a review record with owners, evidence and a rehearsed rollback, and reviewed an application as a stranger would.

## Next lesson
This is the last lesson of Web 301. Continue with the capstones, use `PRODUCTION-READINESS.md` from lesson 14 for the next release you review, and return to any lesson whose "Measurements to take" you have not run on a real project.

---
track: angular
level: 301
phase: 3
phase_name: production
lesson: "09"
title: "Upgrade strategy: ng update, migration schematics and a deprecation policy"
time: "90-110 min"
prerequisites: ["angular-301-01", "angular-301-02", "angular-201-08"]
versions: { node: "26.13.1", angular: "22.3.0", typescript: "6.0.3", rxjs: "7.8.2" }
verified: not yet run
source: source/angular/301-super-hero-to-legendary/phase-3-production/09-upgrade-strategy-and-schematics/
assets: []
---

# 09. Upgrade strategy: ng update, migration schematics and a deprecation policy

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
- Plan and run a framework upgrade as a repeatable process (baseline, one major at a time, `ng update`, verification, rollout, rollback) and say how far behind you can safely be.
- Explain Angular's release, support and deprecation policy and use it to set your own.
- Write a migration schematic that `ng update` runs for the consumers of your library or design system.
- Run a deprecation policy for your own APIs: announce, warn, migrate, remove.

## Recap
1. From lesson 02: which kinds of change to the design system are major, minor and patch? <details><summary>Answer</summary>Renaming or removing a token, input or selector is major; adding an optional one is minor; a fix that changes no contract is patch.</details>
2. From lesson 06: why should shell and remotes use the same Angular major and minor? <details><summary>Answer</summary>Shared singletons must be the same build; Angular only guarantees compiler ABI compatibility across patch versions of the same minor.</details>
3. From lesson 08: why are dependency versions pinned exactly, and what makes upgrading safe despite pins? <details><summary>Answer</summary>Pins make installs reproducible; upgrades are deliberate, reviewed changes of the manifest and lockfile.</details>

## Why it matters
Software you do not upgrade does not stand still: browsers, Node, TypeScript, operating systems and security advisories move on, and the gap grows. The cost of an upgrade grows faster than the gap: two majors at once is not twice as hard as one, it is a different, much harder job. Teams that treat an upgrade as a rare project spend weeks and break things; teams that treat it as a **routine** (small, scheduled, automated, measured) spend hours. For a library or design system the same logic applies to **your consumers**: if you rename an input and tell nobody, you have shipped a breaking change; if you rename it and ship a migration that fixes their templates, you have shipped a feature.

## What you will build
`upgrade-lab`:
- an app that uses a small component, `kit-badge`, in its **old** form (`status`) and its **new** form (`state`);
- a `deprecate()` helper and a badge that accepts both inputs, warns once in development, and documents removal in 3.0.0;
- `tools/check-versions.mjs`, a guard that fails the build when Angular packages are not on the same version;
- a **migration package** `@code101/ui-kit-migrations` with a schematic that rewrites `status` to `state` in templates, run with `ng update --migrate-only`.

```mermaid
flowchart LR
    A["Library 2.0.0 released<br/>state added, status deprecated"] --> B["Dev-mode warning + @deprecated JSDoc + changelog"]
    B --> C["Consumers run: ng update (migration schematic rewrites templates)"]
    C --> D["Library 3.0.0: status removed"]
    A -. "deprecation period: at least one major" .-> D
```

## Before you start
- Lessons 01, 02 and 08 helpful. Node 26.13.1, Angular 22.3.0, TypeScript 6.0.3, RxJS 7.8.2 (teaching versions). **Git** is used in the run step: `ng update` refuses to run on a working tree with uncommitted changes (you can override with `--allow-dirty`, which you should not do on real code).
- Time: 90 to 110 minutes.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/angular/301-super-hero-to-legendary/phase-3-production/09-upgrade-strategy-and-schematics/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- No `package-lock.json` is supplied: `npm install` creates it.
- The `code/` folder is the project **before** the migration runs: the old attribute is still in `app.html` on purpose.

## Steps
### Step 1. Create the folders
**File: `terminal in any folder (Windows PowerShell)`**
```powershell
$root = "$HOME/code101/angular301/lesson09"
New-Item -ItemType Directory -Force -Path "$root/src/app/kit", "$root/tools", "$root/packages/ui-kit-migrations/migrations/rename-badge-status" | Out-Null
Set-Location $root
```

**File: `terminal in any folder (macOS/Linux)`**
```bash
mkdir -p "$HOME/code101/angular301/lesson09"/{src/app/kit,tools,packages/ui-kit-migrations/migrations/rename-badge-status}
cd "$HOME/code101/angular301/lesson09"
```

### Step 2. Configuration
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
Install:
```bash
npm install --no-audit --no-fund
```

### Step 3. The version guard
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

### Step 4. The library code, with a deprecation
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
The three states are shown with border styles (solid, dashed, double) rather than colour alone: meaning must not rely on colour (lesson 02).

### Step 5. The app (still using the old API)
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

### Step 6. The migration package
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

### Step 7. Run it
```bash
npm run check:versions
```
Expected output (npm prints two header lines first):
```text
Angular packages are aligned at 22.3.0 (8 packages).
```
(The 8 are the five `@angular/*` dependencies and the three `@angular/*` development packages.)

Start the app:
```bash
npm start
```
Open http://localhost:4200/ with the browser console open. **Predict first:** two `kit-badge` elements use the deprecated `status`. How many `[deprecated]` warnings appear in the console?

Expected: one page with the heading "Upgrade lab" and three lines, each with a bordered badge: "Done" (double border), "In review" (solid), "Blocked" (dashed). The console shows **one** line (typical form): `[deprecated] kit-badge [status]: use [state] instead; "status" is removed in 3.0.0.` The `warned` set suppresses the second warning for the same feature, so the answer is one, not two.

## Run the migration
`ng update` expects a clean git working tree. Commit the starting point:
```bash
git init
git add -A
git commit -m "before migration"
```
(If git asks who you are, set `git config user.name` and `git config user.email` first.) Then:
```bash
npm run migrate
```
Expected output (not yet run): the CLI prints its own header for executing migrations of the package, then our lines:
```text
kit-badge: renamed status to state in /src/app/app.html
kit-badge migration finished: 1 file(s) changed.
```
Check what happened:
```bash
git diff
```
Expected: two changed lines in `src/app/app.html`:
```diff
-  <p>Task one: <kit-badge status="success">Done</kit-badge></p>
-  <p>Task two: <kit-badge [status]="current()">In review</kit-badge></p>
+  <p>Task one: <kit-badge state="success">Done</kit-badge></p>
+  <p>Task two: <kit-badge [state]="current()">In review</kit-badge></p>
```
The third line was already using `state` and is untouched. Reload the page: the `[deprecated]` warning is gone. Run `npm run build`: it succeeds (the version guard runs first).

## How it works
1. **What `ng update` does.** For each package it updates, it installs the new version, then runs that package's **migrations** (schematics listed under `ng-update.migrations`) for the version range you crossed. Angular's own packages ship migrations that rewrite your code for removed or renamed APIs. Third-party libraries can do the same (Angular Material does).
2. **The order of work.** `ng update @angular/core@<next major> @angular/cli@<next major>` is the core step (replace the placeholder by the real number from the update guide). The interactive guide at https://angular.dev/update-guide lists, for your current and target versions, the manual steps that no migration can do. Update **one major at a time**: migrations are written and tested for adjacent versions.
3. **The vendor's promises.** Per the Angular documentation: from version 22 a **major release comes about every 12 months** (before that, every 6); every major is supported for **24 months**, 12 months **active** and 12 months **long-term support** (only critical and security fixes). A deprecated API stays for **at least the next major release** (at least about 12 months) and is removed only in a major. Minor releases are backward compatible and expand the supported ranges of peer dependencies without requiring you to move. The compiler ABI is stable across patch versions of one minor version, not across minors. Dates in the documentation are guidance and can change.
4. **Your own promises** should be at least as clear: the same four stages for every API that other teams use.

**Misconception:** "if tests pass after `ng update`, the upgrade is done." `ng update` changes code; behaviour, performance, bundle size, accessibility and third-party libraries still have to be verified (lesson 03's measurements, lesson 05's keyboard pass).

### The upgrade runbook
| Step | What | Evidence to keep |
|---|---|---|
| 0. Baseline | Build and key journeys are green; record bundle sizes, Core Web Vitals, build time | Numbers from lesson 03 |
| 1. Read | The update guide for from and to versions; release notes; the support table (is your current major still supported?) | Notes in the pull request |
| 2. Prepare | Update the Node version and TypeScript range the new Angular requires; check third-party libraries for a compatible release (`npm outdated`, peer dependency ranges) | Compatibility table |
| 3. Branch | One branch, one major version. Do not mix refactoring with the upgrade | Branch name and scope |
| 4. Run | `ng update` for `@angular/core` and `@angular/cli`, then for each other package; review `git diff` | Commits per step (`--create-commits` asks the CLI to create git commits for you) |
| 5. Fix | Compile errors, deprecated-API warnings, manual guide steps | List of manual changes |
| 6. Verify | Build, the labs and journeys, accessibility pass, bundle and vitals compared with the baseline | Before and after numbers |
| 7. Roll out | Canary or staged release; watch error rate (lesson 07) | Dashboard links |
| 8. Roll back | The previous artifact is kept and redeployable; data and API contracts did not change in this release | Rollback tested once |

### Why this, not that (ADR 09: how far behind may we be?)
| Policy | For | Against |
|---|---|---|
| Always the newest major within a few weeks of release | Smallest steps; security fixes immediately; migration tooling is freshest | Constant work; early adopters meet bugs and lagging libraries |
| Within the active window: upgrade to each major within about 3 months, never later than the end of active support (this lesson) | Predictable cadence; fixes and community help available; one major per step | Needs a standing budget each year |
| Stay on LTS and jump when support ends | Fewest upgrades | Skipping a major is not supported by the tools; big risky jumps; only critical and security fixes during LTS |
| Never upgrade | Zero work today | Unpatched security issues, unsupported browsers and Node, eventually a rewrite |
**Decision:** upgrade each major within one quarter of its release, schedule it like a feature, and treat "support ends within six months" as an incident-level warning.

## When not to use this
- A migration schematic for a library with one consumer: a message in the pull request is cheaper. Write schematics when many repositories depend on you.
- A regular expression for structural changes (moving inputs between components, changing template structure): use the Angular compiler or TypeScript AST; regexes are for renames.
- Automatic upgrade pull requests for **majors**: bots are good at minors and patches; a major is a planned piece of work.
- `--force` or `--legacy-peer-deps` to silence peer dependency errors without understanding them: they hide real incompatibilities.

## Failure modes to review
| Failure | What it looks like | Guard |
|---|---|---|
| Skipping a major | `ng update` refuses, or migrations are missing | One major at a time |
| Half-updated Angular packages | Odd compile errors | `check:versions` (this lesson) and pinned exact versions |
| Third-party library lags | Peer dependency error; the library breaks at run time | Check before starting; plan replacement or a fork; keep an owner per dependency |
| Wrong Node or TypeScript version | Build fails in CI but not locally | Pin Node in CI and `engines`; read the supported ranges in the update guide |
| Migration rewrites too much or too little | A usage was missed (inline template, TypeScript code) or something unrelated changed | Review the diff; the compiler's `strictTemplates` finds missed usages after the old API is removed |
| Deprecation without a path | Consumers see a warning but cannot fix it | Ship the new API first, the warning second, the migration with both |
| Surprise removal | Consumers break on a minor release | Removal only in a major, announced at least one major before |
| Upgrade mixed with features | A regression cannot be assigned | Separate pull requests and release trains |
| No rollback | A bad deploy cannot be reverted because the data format changed | Keep API and storage changes backward compatible across the release boundary |

## Measurements to take
1. **Currency:** how many majors behind the newest each application is, and the number of days until the current major leaves support.
2. **Upgrade cost:** hours and number of manual fixes per upgrade (the log of Step 5); trend them: they should shrink.
3. **Deprecation debt:** the count of usages of deprecated APIs (compiler warnings, search for the names flagged `@deprecated`), per application.
4. **Effect on users:** the bundle size, build time, and Core Web Vitals before and after each upgrade (lesson 03).
5. **Your library's consumers:** how many repositories still use each deprecated API one major after the announcement (your removal readiness).

## Production checklist
- [ ] The current Angular major, Node and TypeScript are inside their support windows; the end dates are on a calendar.
- [ ] A named owner and a quarterly slot exist for upgrades; the runbook above is in the repository.
- [ ] All `@angular/*` packages are pinned to one version and checked in CI.
- [ ] Each library you publish has a written deprecation policy (announce, warn, migrate, remove), a changelog, `@deprecated` tags with the removal version and a migration schematic for non-trivial renames.
- [ ] Dependency update automation exists for minors and patches; majors are scheduled work.
- [ ] A rollback was rehearsed for the last upgrade.

## Try it
Starter file: `exercise/starter/packages/ui-kit-migrations/migrations/rename-badge-status/index.js` (copy it over the project file, or edit your Step 6 file to match). The starter differs from Step 6 in exactly one place, inside the `tree.visit` callback:

**File: `exercise/starter/packages/ui-kit-migrations/migrations/rename-badge-status/index.js` (the changed lines)**
```js
      // TODO: templates can also be written inline in a component's .ts file. Accept those files too.
      if (!path.endsWith('.html') || path.includes('/node_modules/')) {
        return;
      }
```
1. **Guided:** the schematic only visits `.html` files. Create `src/app/inline.ts` with a component whose inline `template` contains `<kit-badge status="info">x</kit-badge>`. `ng update` needs a clean working tree, so commit first (`git add -A` and `git commit -m "inline template"`), then run `npm run migrate` and see that `inline.ts` stays unchanged (commit or `git restore .` the result of this run). Then follow the TODO to include `.ts` files and run again. Predict the number in the final log line.
2. **Change:** write the **changelog entry** for 2.0.0 and the plan for 3.0.0: what is announced, where, how consumers find usages (`@deprecated` strikethrough, the dev warning, the migration), and what must be true before `status` can be deleted.
3. **Stretch (optional):** decide your organisation's rule for how many majors a deprecated API may live, and what happens to a consumer team that has not migrated by then.

<details><summary>Solution</summary>

**File: `exercise/solution/packages/ui-kit-migrations/migrations/rename-badge-status/index.js`**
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
      // Templates live in .html files or inline in a component's .ts file.
      const hasTemplate = path.endsWith('.html') || path.endsWith('.ts');
      if (!hasTemplate || path.includes('/node_modules/')) {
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
With the solution and the `inline.ts` file, a run on the original project (neither file migrated yet) reports `2 file(s) changed.` (`app.html` and `inline.ts`); if `app.html` was already migrated and committed by the first run, it reports `1`. The `.ts` rule is broader: it also sees TypeScript strings that merely contain the text, which is why the diff must be reviewed. Rung 2: the changelog says what was added (`state`), what was deprecated (`status`), the removal version, the command to migrate and the date; the 3.0.0 plan lists the readiness measure (no consumers left in your repositories, or an agreed exception) and the major version it ships in. Rung 3: for example "one major, then removal; teams that miss it pin the old major and own the consequences".

</details>

## Check yourself
1. How long may a deprecated Angular API live, and when can it be removed? <details><summary>Answer</summary>At least through the next major release (at least about 12 months); removal happens only in a major release.</details>
2. Why does `ng update` need a clean git working tree? <details><summary>Answer</summary>So every change it makes is isolated in the diff and can be reverted; an uncommitted tree mixes your work with the migration.</details>
3. What does the `version` of a migration decide? <details><summary>Answer</summary>It runs when it is newer than the `from` version and not newer than the `to` version of the update.</details>
4. Find the bug: the regular expression replaces `status` anywhere in the file. <details><summary>Answer</summary>It would also rename unrelated words and attributes of other components; limit it to the `kit-badge` tag and the exact attribute forms.</details>
5. Why warn only in development and only once? <details><summary>Answer</summary>Users cannot act on it, and repeated warnings drown the console and slow the page; once per feature is enough for developers.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| Typical message: `Repository is not clean. Please commit or stash any changes before updating.` | `ng update` found uncommitted changes | Commit or stash, or use `--allow-dirty` on a throw-away copy |
| Typical message that the package or migrations cannot be found | `npm install` was not run, so the `file:` package is not in `node_modules`, or the `ng-update` field is misspelled | Run `npm install`; check `packages/ui-kit-migrations/package.json` |
| The migration runs but changes 0 files | The version range does not include 2.0.0, or the templates were already migrated | Use `--from=1.0.0 --to=2.0.0`; look at `git diff` |
| Typical error that a schematic factory cannot be found | The `factory` path or the exported name is wrong | The path is relative to the collection file; the name after `#` must be exported with `exports.<name>` |
| `check:versions` reports `differs from @angular/core` | One package was bumped alone | Set all `@angular/*` packages to the same version, or run `ng update` |
| After migration the template fails to compile on `[state]` | The component still lacks the `state` input (older kit version) | Install the kit version that has it before running the migration |
| `git` says it needs your identity | `user.name` and `user.email` are not set | `git config user.name "Your Name"` and `git config user.email "you@example.com"` |

## Best practice
Treat upgrades as routine work with a runbook, upgrade one major at a time, never remove an API without a deprecation period, a warning and a migration, and measure before and after. Source: Angular, Versioning and releases https://angular.dev/reference/releases , Angular, Update guide https://angular.dev/update-guide and Angular CLI, `ng update` https://angular.dev/cli/update

## Going further
- Schematics for libraries (including `ng-update` migrations): https://angular.dev/tools/cli/schematics-for-libraries
- Semantic Versioning 2.0.0: https://semver.org/
- Capstone link: apply the runbook to `capstones/web-angular` (it pins Angular 22.3.0) in lesson 10; the deprecation policy applies to the design system of lesson 02.

## Summary
- You wrote down an upgrade runbook and a policy for how far behind to stay, based on Angular's published support and deprecation rules.
- You deprecated an input properly (new API, `@deprecated` tag, one development warning) and shipped a migration schematic that `ng update` ran.
- You added a guard against half-updated Angular packages, and listed the failure modes and measurements of upgrades.

## Next lesson
10. The production review: a release gate that checks the lessons' controls in one script, an ADR and runbook set, and a review of a deliberately flawed app.

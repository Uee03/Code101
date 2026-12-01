---
track: angular
level: 301
phase: 2
phase_name: rendering-and-delivery
lesson: "06"
title: "Micro frontends with Native Federation"
time: "100-120 min (two sittings, break after Step 3)"
prerequisites: ["angular-301-01", "angular-301-03"]
versions: { node: "26.13.1", angular: "22.3.0", typescript: "6.0.3", rxjs: "7.8.2", native-federation: "22.3.0", orchestrator: "4.10.2", es-module-shims: "2.8.4" }
verified: not yet run
source: source/angular/301-super-hero-to-legendary/phase-2-rendering-and-delivery/06-micro-frontends-with-native-federation/
assets: []
---

# 06. Micro frontends with Native Federation

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
- Explain what a micro frontend is, what problem it solves (independent deployment by independent teams) and what it costs.
- Set up a host (the *shell*) and a remote with Native Federation, share Angular as a singleton and load a remote component at run time.
- Make the host survive a remote that is down, slow or incompatible.
- Decide, with measurements, between a modular monolith (lesson 01) and micro frontends, and write the ADR.

## Recap
1. From lesson 01: which tool stops one slice from importing another slice's internals? <details><summary>Answer</summary>The boundary check (public `index.ts`, alias paths and `boundaries.json`).</details>
2. From lesson 03: what does the build's "Initial chunk files" table tell you, and why does it matter more with several applications? <details><summary>Answer</summary>The JavaScript needed before the app starts; with several applications, any dependency each one bundles on its own is paid for again by the user.</details>
3. From Angular 201 lesson 08: what does `loadComponent` accept besides a plain `import()`? <details><summary>Answer</summary>Any function returning a Promise (or Observable) of a component class, so it can load a remote module.</details>

## Why it matters
Imagine a large shopping centre. Each shop is run by a different company: it chooses its own opening hours, refits its own windows and can close for repairs without closing the centre. The centre only provides the corridors and the signs. A **micro frontend** architecture does the same for a web application: separate teams build and deploy separate Angular applications, and a **shell** application assembles them in the browser. The prize is **independent releases**: the tasks team ships on Tuesday without a new build of the shell. The price is everything a distributed system costs: version skew, network failures at the seams, duplicated dependencies, a harder local setup, and a security boundary you must now defend. Most teams that adopt micro frontends because it sounded modern regret it; most that adopt them because of an organisational scaling problem do not. This lesson teaches the mechanism and, as importantly, the decision.

## What you will build
A workspace with two Angular applications: `shell` (port 4200) and `mfe-tasks` (port 4201). The tasks application **exposes** one component, `TasksPage`. The shell reads a manifest file, loads the remote's `remoteEntry.json` at run time and shows the component on the `/tasks` route; if the remote cannot be loaded, the shell shows its own "not available" page.

```mermaid
flowchart LR
    U["Browser"] --> SH["shell :4200<br/>routes, navigation, federation.manifest.json"]
    SH -- "initFederation reads the manifest" --> M["manifest: mfe-tasks -> http://localhost:4201/remoteEntry.json"]
    SH -- "route /tasks: loadRemoteModule('mfe-tasks', './TasksPage')" --> R["mfe-tasks :4201<br/>remoteEntry.json + TasksPage chunk"]
    SH -. "Angular, RxJS: one shared copy (singleton)" .- R
    R -. "down or incompatible" .-> F["shell shows RemoteUnavailable"]
```

## Before you start
- Lessons 01 and 03 finished. Node 26.13.1 (Angular 22.3 accepts Node `^22.22.3`, `^24.15.0` and `^26.0.0`), Angular and CLI 22.3.0, TypeScript 6.0.3, `@angular-architects/native-federation` 22.3.0, `@softarc/native-federation-orchestrator` 4.10.2, `es-module-shims` 2.8.4 (teaching versions read from the npm registry on 2026-12-01; the adapter's major and minor version must match your Angular version).
- Time: 100 to 120 minutes in two sittings; break after Step 3 (the remote is finished). Two terminals.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/angular/301-super-hero-to-legendary/phase-2-rendering-and-delivery/06-micro-frontends-with-native-federation/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- No `package-lock.json` is supplied: `npm install` creates it.
- **Honesty note.** The adapter has a schematic (`ng add` or `ng g @angular-architects/native-federation:init --project <name> --port <port> --type remote|dynamic-host`) that generates most of the federation files from an existing project. This lesson writes them **by hand** so you can see every line; they follow the adapter's documentation for version 22. If you run the schematic on your own project, compare its output with these files and trust the tool.

## Steps
### Step 1. Create the folders
**File: `terminal in any folder (Windows PowerShell)`**
```powershell
$root = "$HOME/code101/angular301/lesson06"
New-Item -ItemType Directory -Force -Path "$root/projects/shell/src/app", "$root/projects/shell/public", "$root/projects/mfe-tasks/src/app" | Out-Null
Set-Location $root
```

**File: `terminal in any folder (macOS/Linux)`**
```bash
mkdir -p "$HOME/code101/angular301/lesson06"/projects/{shell/src/app,shell/public,mfe-tasks/src/app}
cd "$HOME/code101/angular301/lesson06"
```

### Step 2. The workspace files
**File: `package.json`**
```json
{
  "name": "federation-workspace",
  "version": "1.0.0",
  "private": true,
  "scripts": {
    "ng": "ng",
    "start:tasks": "ng serve mfe-tasks",
    "start:shell": "ng serve shell",
    "build": "ng build mfe-tasks && ng build shell"
  },
  "dependencies": {
    "@angular/common": "22.3.0",
    "@angular/compiler": "22.3.0",
    "@angular/core": "22.3.0",
    "@angular/platform-browser": "22.3.0",
    "@angular/router": "22.3.0",
    "es-module-shims": "2.8.4",
    "rxjs": "7.8.2",
    "tslib": "2.8.1"
  },
  "devDependencies": {
    "@angular-architects/native-federation": "22.3.0",
    "@angular/build": "22.3.0",
    "@angular/cli": "22.3.0",
    "@angular/compiler-cli": "22.3.0",
    "@softarc/native-federation-orchestrator": "4.10.2",
    "typescript": "6.0.3"
  }
}
```
- Both applications share **one** `package.json` and one `node_modules`: this is a workspace with two projects. Native Federation shares the packages listed in `dependencies` between the applications at run time.
- `es-module-shims` is a small polyfill that lets the browser use import maps for the shared packages; the adapter's `init` schematic adds it, and it is listed in each project's `polyfills` below.
- `@softarc/native-federation-orchestrator` is the run-time loader the adapter builds on.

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
  }
}
```
Same compiler options as in the other lessons; the `files` and `references` entries are gone because each project has its own `tsconfig.app.json` that extends this file.

**File: `.gitignore`**
```
node_modules/
dist/
.angular/
.env
*.log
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
    "shell": {
      "projectType": "application",
      "root": "projects/shell",
      "sourceRoot": "projects/shell/src",
      "prefix": "app",
      "architect": {
        "build": {
          "builder": "@angular-architects/native-federation:build",
          "options": {
            "projectName": "shell",
            "tsConfig": "projects/shell/tsconfig.federation.json",
            "cacheExternalArtifacts": true,
            "entryPoints": [
              "projects/shell/src/main.ts"
            ]
          },
          "configurations": {
            "production": {
              "target": "shell:esbuild:production"
            },
            "development": {
              "target": "shell:esbuild:development",
              "dev": true
            }
          },
          "defaultConfiguration": "production"
        },
        "serve": {
          "builder": "@angular-architects/native-federation:build",
          "options": {
            "projectName": "shell",
            "tsConfig": "projects/shell/tsconfig.federation.json",
            "target": "shell:serve-original:development",
            "rebuildDelay": 500,
            "cacheExternalArtifacts": true,
            "dev": true,
            "devServer": true,
            "port": 0,
            "entryPoints": [
              "projects/shell/src/main.ts"
            ]
          }
        },
        "esbuild": {
          "builder": "@angular/build:application",
          "options": {
            "browser": "projects/shell/src/main.ts",
            "polyfills": [
              "es-module-shims"
            ],
            "tsConfig": "projects/shell/tsconfig.app.json",
            "assets": [
              {
                "glob": "**/*",
                "input": "projects/shell/public"
              }
            ],
            "styles": [
              "projects/shell/src/styles.css"
            ]
          },
          "configurations": {
            "production": {
              "budgets": [
                {
                  "type": "initial",
                  "maximumWarning": "500kB",
                  "maximumError": "1MB"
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
        "serve-original": {
          "builder": "@angular/build:dev-server",
          "options": {
            "port": 4200
          },
          "configurations": {
            "production": {
              "buildTarget": "shell:esbuild:production"
            },
            "development": {
              "buildTarget": "shell:esbuild:development"
            }
          },
          "defaultConfiguration": "development"
        }
      }
    },
    "mfe-tasks": {
      "projectType": "application",
      "root": "projects/mfe-tasks",
      "sourceRoot": "projects/mfe-tasks/src",
      "prefix": "mfe",
      "architect": {
        "build": {
          "builder": "@angular-architects/native-federation:build",
          "options": {
            "projectName": "mfe-tasks",
            "tsConfig": "projects/mfe-tasks/tsconfig.federation.json",
            "cacheExternalArtifacts": true,
            "entryPoints": [
              "projects/mfe-tasks/src/main.ts"
            ]
          },
          "configurations": {
            "production": {
              "target": "mfe-tasks:esbuild:production"
            },
            "development": {
              "target": "mfe-tasks:esbuild:development",
              "dev": true
            }
          },
          "defaultConfiguration": "production"
        },
        "serve": {
          "builder": "@angular-architects/native-federation:build",
          "options": {
            "projectName": "mfe-tasks",
            "tsConfig": "projects/mfe-tasks/tsconfig.federation.json",
            "target": "mfe-tasks:serve-original:development",
            "rebuildDelay": 500,
            "cacheExternalArtifacts": true,
            "dev": true,
            "devServer": true,
            "port": 0,
            "entryPoints": [
              "projects/mfe-tasks/src/main.ts"
            ]
          }
        },
        "esbuild": {
          "builder": "@angular/build:application",
          "options": {
            "browser": "projects/mfe-tasks/src/main.ts",
            "polyfills": [
              "es-module-shims"
            ],
            "tsConfig": "projects/mfe-tasks/tsconfig.app.json"
          },
          "configurations": {
            "production": {
              "budgets": [
                {
                  "type": "initial",
                  "maximumWarning": "500kB",
                  "maximumError": "1MB"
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
        "serve-original": {
          "builder": "@angular/build:dev-server",
          "options": {
            "port": 4201
          },
          "configurations": {
            "production": {
              "buildTarget": "mfe-tasks:esbuild:production"
            },
            "development": {
              "buildTarget": "mfe-tasks:esbuild:development"
            }
          },
          "defaultConfiguration": "development"
        }
      }
    }
  }
}
```
Each project has **four** targets, and this is the part to understand:
- `esbuild` is the ordinary Angular application build (`@angular/build:application`), exactly as in every earlier lesson. `polyfills` adds `es-module-shims`.
- `serve-original` is the ordinary dev server. This is where the port is set: 4200 for the shell, 4201 for the remote (the manifest below points at 4201).
- `build` and `serve` are the **federation** targets: the Native Federation builder first builds the shared packages and the exposed modules and writes `remoteEntry.json`, then hands over to the `esbuild` or `serve-original` target. `projectName` names the project in the federation cache, `tsConfig` points at the small federation tsconfig, `entryPoints` is where the builder starts looking for which shared packages are really used, and `target` says which ordinary target to run. `port: 0` on `serve` leaves the real port to `serve-original`.
- The ordinary `budgets` stay; they apply to each application's initial bundle.

### Step 3. The remote: `mfe-tasks`
**File: `projects/mfe-tasks/tsconfig.app.json`**
```json
{
  "extends": "../../tsconfig.json",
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

**File: `projects/mfe-tasks/tsconfig.federation.json`**
```json
{
  "extends": "./tsconfig.app.json",
  "include": [
    "src/**/*.d.ts"
  ]
}
```
A deliberately small configuration for the federation builder: it only needs the declaration files, not your source (the exposed modules are named in `federation.config.mjs`).

**File: `projects/mfe-tasks/federation.config.mjs`**
```js
import { fromPackageJson, withNativeFederation } from '@angular-architects/native-federation/config';

export default withNativeFederation({
  name: 'mfe-tasks',

  exposes: {
    './TasksPage': './projects/mfe-tasks/src/app/tasks-page.ts'
  },

  shared: fromPackageJson().patch(['@angular/*'], { includeSecondaries: { keepAll: true } }),

  skip: ['rxjs/ajax', 'rxjs/fetch', 'rxjs/testing', 'rxjs/webSocket'],

  features: {
    denseChunking: true,
    denseExternals: true,
    strictImports: false
  }
});
```
This is the **contract** of the remote:
- `name` is the identity other applications use (`'mfe-tasks'`).
- `exposes` maps a public key (`'./TasksPage'`) to a file. Only what is listed here can be loaded by others; the rest of the application stays private. The key and the exported class name are part of the API: renaming them is a breaking change.
- `shared: fromPackageJson()` shares **every dependency** from `package.json` as a strict singleton (the same version rule for all). `.patch(['@angular/*'], { includeSecondaries: { keepAll: true } })` keeps all of Angular's secondary entry points (for example `@angular/core/rxjs-interop`) in the shared set. Why it matters: if the host serves one build of `@angular/core` and the remote imports an entry point that build omitted, the remote would load a **second copy** of Angular, and components then fail with errors such as `NG0203`.
- `skip` keeps these RxJS entry points out of the shared set. A skipped package is **not removed**: if the application imports it, it is still bundled into that application, it is just not de-duplicated across applications.
- `features`: `denseChunking` and `denseExternals` make the generated `remoteEntry.json` smaller; `strictImports: false` means an import that cannot be resolved is not a build failure (set it to `true` to make such an import fail the build).

**File: `projects/mfe-tasks/src/index.html`**
```html
<!doctype html>
<html lang="en">
<head>
  <meta charset="utf-8">
  <title>Tasks micro frontend (standalone)</title>
  <base href="/">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <link rel="icon" href="data:,">
</head>
<body>
  <app-root></app-root>
</body>
</html>
```

**File: `projects/mfe-tasks/src/main.ts`**
```ts
import { initFederation } from '@angular-architects/native-federation';

initFederation({}, {
  hostRemoteEntry: { url: './remoteEntry.json' }
})
  .catch((err) => console.error(err))
  .then(() => import('./bootstrap'))
  .catch((err) => console.error(err));
```
The application start is **split in two** files. `main.ts` first sets up federation (the import map that makes shared packages resolve to a single copy), and only then loads `bootstrap.ts` with a dynamic `import()`. If Angular were imported at the top of `main.ts`, it would be evaluated before the import map exists and each application would bring its own copy. A remote passes `{}` (it knows no other remotes) and registers its own `remoteEntry.json` as `hostRemoteEntry`.

**File: `projects/mfe-tasks/src/bootstrap.ts`**
```ts
import { bootstrapApplication } from '@angular/platform-browser';
import { appConfig } from './app/app.config';
import { App } from './app/app';

bootstrapApplication(App, appConfig)
  .catch((err) => console.error(err));
```
This is the usual `main.ts` of an Angular application, moved here.

**File: `projects/mfe-tasks/src/app/app.config.ts`**
```ts
import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';

export const appConfig: ApplicationConfig = {
  providers: [provideBrowserGlobalErrorListeners()]
};
```

**File: `projects/mfe-tasks/src/app/app.ts`**
```ts
import { ChangeDetectionStrategy, Component } from '@angular/core';
import { TasksPage } from './tasks-page';

// Only used when this application runs on its own (npm run start:tasks); the shell loads TasksPage directly.
@Component({
  selector: 'app-root',
  imports: [TasksPage],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <main>
      <mfe-tasks-page />
    </main>
  `
})
export class App {}
```

**File: `projects/mfe-tasks/src/app/tasks-page.ts`**
```ts
import { ChangeDetectionStrategy, Component } from '@angular/core';

// This class is the public contract of the remote: renaming it or its file breaks every shell that loads it.
@Component({
  selector: 'mfe-tasks-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1>Tasks (from the tasks micro frontend)</h1>
    <ul>
      @for (task of tasks; track task) {
        <li>{{ task }}</li>
      }
    </ul>
  `
})
export class TasksPage {
  protected readonly tasks = ['Write the OpenAPI file', 'Seed the database', 'Build the board'];
}
```
The remote can be developed, run and tested **alone** on its own port: `App` just renders `TasksPage`.

**Break point.** The remote is finished. The shell is next.

### Step 4. The shell (host)
**File: `projects/shell/tsconfig.app.json`**
```json
{
  "extends": "../../tsconfig.json",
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

**File: `projects/shell/tsconfig.federation.json`**
```json
{
  "extends": "./tsconfig.app.json",
  "include": [
    "src/**/*.d.ts"
  ]
}
```

**File: `projects/shell/federation.config.mjs`**
```js
import { fromPackageJson, withNativeFederation } from '@angular-architects/native-federation/config';

export default withNativeFederation({
  name: 'shell',

  shared: fromPackageJson().patch(['@angular/*'], { includeSecondaries: { keepAll: true } }),

  skip: ['rxjs/ajax', 'rxjs/fetch', 'rxjs/testing', 'rxjs/webSocket'],

  features: {
    denseChunking: true,
    denseExternals: true,
    strictImports: false
  }
});
```
The shell exposes nothing; it only shares. Its shared set must match the remote's, which here is automatic because both read the same `package.json`. With separately versioned repositories this match is **your** job (see "Failure modes").

**File: `projects/shell/public/federation.manifest.json`**
```json
{
  "mfe-tasks": "http://localhost:4201/remoteEntry.json"
}
```
The **manifest** is a plain JSON file that maps a remote's name to the address of its `remoteEntry.json`. Because it is just a file next to `index.html`, you can deploy a different one per environment (a different address for test and production) **without rebuilding the shell**. That is the "dynamic host" pattern.

**File: `projects/shell/src/index.html`**
```html
<!doctype html>
<html lang="en">
<head>
  <meta charset="utf-8">
  <title>Shell</title>
  <base href="/">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <link rel="icon" href="data:,">
</head>
<body>
  <app-root></app-root>
</body>
</html>
```

**File: `projects/shell/src/main.ts`**
```ts
import { initFederation, NativeFederationResult } from '@angular-architects/native-federation';

initFederation('federation.manifest.json', {
  hostRemoteEntry: { url: './remoteEntry.json' }
})
  .then((federation: NativeFederationResult) => import('./bootstrap').then((module) => module.bootstrap(federation)))
  .catch((err) => console.error(err));
```
`initFederation` resolves to a `NativeFederationResult`: the **runtime handle** that contains `loadRemoteModule`. The shell hands it to `bootstrap`, which passes it on to the router configuration (next files). The adapter keeps a deprecated top-level `loadRemoteModule` export for old code; it reaches the same runtime through a hidden module-level variable, which is brittle in tests and with several hosts, so this lesson uses the explicit handle. If the **manifest** cannot be read, `initFederation` rejects, the error is logged and the shell does not start: the shell cannot work without its own deployment file. A remote entry that is broken or unreachable is different: by default the orchestrator logs and skips that remote (its `strict` flags default to `false`) and the shell still starts; the failed remote then shows up only when a route tries to load it (the fallback in `app.routes.ts`).

**File: `projects/shell/src/bootstrap.ts`**
```ts
import { bootstrapApplication } from '@angular/platform-browser';
import { NativeFederationResult } from '@angular-architects/native-federation';
import { appConfig } from './app/app.config';
import { App } from './app/app';

export const bootstrap = (federation: NativeFederationResult) =>
  bootstrapApplication(App, appConfig(federation)).catch((err) => console.error(err));
```
The usual Angular bootstrap, now a function that receives the federation handle.

**File: `projects/shell/src/styles.css`**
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

nav a {
  margin-right: 1rem;
}

nav a.active {
  font-weight: 700;
}
```

**File: `projects/shell/src/app/app.config.ts`**
```ts
import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideRouter } from '@angular/router';
import { NativeFederationResult } from '@angular-architects/native-federation';
import { routes } from './app.routes';

// Routes are built before the injector exists, so the federation result is passed in as a parameter.
export const appConfig = (federation: NativeFederationResult): ApplicationConfig => ({
  providers: [provideBrowserGlobalErrorListeners(), provideRouter(routes(federation))]
});
```

**File: `projects/shell/src/app/app.ts`**
```ts
import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';

@Component({
  selector: 'app-root',
  imports: [RouterLink, RouterLinkActive, RouterOutlet],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './app.html'
})
export class App {}
```

**File: `projects/shell/src/app/app.html`**
```html
<header>
  <nav aria-label="Main">
    <a routerLink="/" routerLinkActive="active" ariaCurrentWhenActive="page" [routerLinkActiveOptions]="{ exact: true }">Home</a>
    <a routerLink="/tasks" routerLinkActive="active" ariaCurrentWhenActive="page">Tasks</a>
  </nav>
</header>
<main>
  <router-outlet />
</main>
```

**File: `projects/shell/src/app/home.ts`**
```ts
import { ChangeDetectionStrategy, Component } from '@angular/core';

@Component({
  selector: 'app-home',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1>Shell</h1>
    <p>This page belongs to the shell. The Tasks page is loaded at run time from another application.</p>
  `
})
export class Home {}
```

**File: `projects/shell/src/app/remote-unavailable.ts`**
```ts
import { ChangeDetectionStrategy, Component } from '@angular/core';

// Shown when the remote cannot be loaded: it is down, its address changed, or the network failed.
@Component({
  selector: 'app-remote-unavailable',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1>Tasks are not available right now</h1>
    <p>The tasks module could not be loaded. The rest of the application still works. Please try again in a moment.</p>
  `
})
export class RemoteUnavailable {}
```

**File: `projects/shell/src/app/app.routes.ts`**
```ts
import { Type } from '@angular/core';
import { Routes } from '@angular/router';
import { NativeFederationResult } from '@angular-architects/native-federation';
import { Home } from './home';
import { RemoteUnavailable } from './remote-unavailable';

// The contract with the remote: the name in its federation.config.mjs, the key under "exposes", and the class it exports.
interface TasksPageModule {
  readonly TasksPage: Type<unknown>;
}

export const routes = ({ loadRemoteModule }: NativeFederationResult): Routes => [
  { path: '', title: 'Home', component: Home },
  {
    path: 'tasks',
    title: 'Tasks',
    loadComponent: () =>
      loadRemoteModule<TasksPageModule>('mfe-tasks', './TasksPage')
        .then((module) => module.TasksPage)
        .catch(() => RemoteUnavailable)
  },
  { path: '**', redirectTo: '' }
];
```
`loadRemoteModule` is the federated version of a dynamic `import()`: it asks the orchestrator for the module `./TasksPage` of the remote `mfe-tasks` and returns whatever that module exports. Its type parameter, `TasksPageModule`, is the shape **you agreed** with the remote (the compiler cannot check it: it is a contract, not a type derived from the remote). `routes` is now a function because the route table needs the handle that only exists after `initFederation` has finished. The `.catch` is the **resilience seam**: whatever goes wrong at the network or version level, the shell shows its own page.

### Step 5. Install and build
```bash
npm install --no-audit --no-fund
```
Expected: `npm` installs the packages and creates `package-lock.json` (output depends on npm). Then check that both applications build, remote first:
```bash
npm run build
```
Expected (not yet run): two builds, each printing the application builder's bundle tables, and each output folder (`dist/mfe-tasks/browser`, `dist/shell/browser`) containing a `remoteEntry.json` next to the application files. The first build may be slower: the federation builder also bundles the shared packages once and caches them.

## Run it
Terminal 1 (the remote on its own):
```bash
npm run start:tasks
```
Open http://localhost:4201/. Expected: the page "Tasks (from the tasks micro frontend)" with three list items.

Terminal 2 (the shell):
```bash
npm run start:shell
```
Open http://localhost:4200/.

**Predict first:** the remote is running. You click **Tasks** in the shell. Which application serves the JavaScript of the list, and how many copies of Angular does the browser download for the shell and the remote together?

Expected behaviour (derived from the docs and the code; not seen in a browser):
1. Home shows "Shell" and the paragraph.
2. **Tasks** shows the same heading and three list items as the standalone remote page, but inside the shell's navigation. In the browser's Network tab, a request to `http://localhost:4201/remoteEntry.json` appears first, followed by a chunk from port 4201 containing `TasksPage`. The answer: port 4201 serves the list's code, and Angular is downloaded **once** (shared singleton), not twice.
3. Stop terminal 1 (Ctrl+C). Reload the shell and click **Tasks**: the heading "Tasks are not available right now" appears and Home keeps working. The browser console typically shows a failed request to port 4201 (the orchestrator logs nothing by default: its logger is a no-op unless you pass `logger: consoleLogger` in the `initFederation` options).
4. Start the remote again and reload: the Tasks page works again, without rebuilding the shell.

## How it works
1. **Build time.** For each application the federation builder (a) builds the **shared** packages once and lists them with their versions in `remoteEntry.json`, (b) builds each **exposed** module into its own file and lists it there, then (c) the normal Angular build runs with the shared packages marked external, so they are not bundled into the application.
2. **Start-up.** `initFederation` reads the manifest, downloads each `remoteEntry.json`, decides for each shared package **which version wins** (with `strictVersion` and `singleton`, one version or an error), and builds an **import map**: a browser feature that maps a bare name like `@angular/core` to a URL. `es-module-shims` provides that (the adapter runs it in "shim mode" by default, which is why it is in `polyfills`).
3. **Run time.** The router calls `loadRemoteModule`; the orchestrator loads the exposed file from the remote's origin and, because of the import map, its `import ... from '@angular/core'` resolves to the same copy the shell uses.
4. **Why one copy of Angular matters.** Angular keeps state in module-level variables (the injection context, the current view). Two copies in one page cannot see each other's state; components of one fail inside the tree of the other.

**Misconception:** "micro frontends are independent, so teams never need to talk." They share the browser, the page, the CSS cascade, the Angular version, the authentication session and the performance budget. Independence is in *deployment*; the **contracts** between shell and remotes (exposed names, routes, events, shared package ranges, design tokens) need owners and versioning like any public API.

### Why this, not that (ADR 06: modular monolith or micro frontends)
| Option | For | Against |
|---|---|---|
| Modular monolith: libraries and boundaries inside one application (lesson 01) | One build, one version of everything, simplest debugging, best performance | One pipeline: every team ships together; a long build or release train |
| Native Federation (this lesson) | Independent builds and deploys; the shell loads remotes at run time; no webpack | Run-time coupling; version skew; duplicated dependencies when versions diverge; adapter and builder versions move with Angular |
| Module Federation (webpack/Rspack) | Most mature ecosystem and tooling | Tied to those bundlers; Angular's own builder is esbuild-based, so the CLI route differs |
| Separate applications on separate URLs or subdomains with plain links | Strongest isolation; zero shared run time | No shared navigation or state; full page loads; duplicated login |
| Web Components or iframes | Technology-neutral isolation | iframes: sizing, focus, accessibility and deep-link problems; web components: you still need to load and version them |
**Decision rule used in this course:** stay a modular monolith until you can name **at least two teams that need independent release schedules** and show that a shared pipeline is the bottleneck (lead time, deploy frequency, blocked releases). Then choose federation, and write the ADR with the measurements.

**Security note: a remote is code that runs with the full privileges of the shell.** It can read the page, the storage and the tokens in memory. Treat the manifest as a **trust boundary**: serve it over HTTPS from your own origin, restrict who can change it, allow only your known remote origins in the Content-Security-Policy `script-src` (lesson 08), and keep tokens out of any storage the remote could read. The orchestrator can verify Subresource Integrity hashes when the manifest entry is written as `{ "url": "...", "integrity": "sha384-..." }`; and when you enforce Trusted Types (lesson 08), its own policy (named `nfo` by default) must be allowed in the `trusted-types` directive too.

## When not to use this
- One team, or several teams that ship together anyway. You would pay the full price for a benefit you do not use.
- To fix a slow build. Use caching and `affected`-style builds first.
- When the pages are tightly coupled by shared state (a board and a detail panel that update each other constantly). Every interaction becomes a cross-application message.
- When your users' first load is already near its performance budget: each remote adds a manifest request, a remote entry request and its chunks (a request waterfall), and duplicated packages if versions diverge.
- Server-side rendering is possible but is a separate, harder topic (the adapter documents a Node preload and an SSR-aware host); it is out of scope here.

## Failure modes to review
| Failure | What it looks like | Guard |
|---|---|---|
| Remote down or slow | Blank or broken page for that route | `.catch` with a fallback page (as in `app.routes.ts`); timeouts; monitoring of the remote's availability |
| Version skew in a shared package | An error that the required version is not available, or two copies of Angular and `NG0203` errors | The same Angular major and minor in every project (`autoShareScope` of the adapter can isolate by version); `strictVersion`; one upgrade train (lesson 09) |
| Breaking change in an exposed module | The shell loads the remote but the component is missing or has different inputs | Version the contract, keep old keys until consumers migrated, contract checks in the remote's pipeline |
| CORS or mixed-content failure | The remote's files are blocked by the browser | Serve remotes with the right `Access-Control-Allow-Origin`, over HTTPS in production |
| Stale cache | Users see an old remote after a deploy | Content-hashed file names; a short cache lifetime for `remoteEntry.json` and the manifest |
| CSS leakage | A remote's global styles change the shell | Component styles only; design tokens (lesson 02) instead of global CSS in remotes |
| Duplicated bytes | Initial JavaScript grows with every remote | Share packages; measure; do not expose big libraries from remotes |
| Broken deep links and focus | A remote's routes do not integrate with the shell's router | Agree on route ownership (the shell owns the top-level path); reuse `provideRouteFocus` (lesson 05) in the shell |
| Hard to debug | An error cannot be traced to a team | Tag logs and traces with the remote name (lesson 07) |
| Supply chain and trust | A compromised remote host serves malicious code to every user of the shell | Own origins only, CSP, integrity checks where supported, access control on deployments |

## Measurements to take
1. **Organisation first:** for the last quarter, how many releases were delayed because another team's change was not ready, and the lead time from merge to production per team. Federation must improve these.
2. **Performance:** initial JavaScript and Largest Contentful Paint of the shell with and without the remote (lesson 03), the number of requests before the remote is visible, and the bytes of any package loaded twice (look in the Network tab for two copies of Angular).
3. **Reliability:** availability and 95th percentile load time of every `remoteEntry.json` and exposed chunk; error rate of `loadRemoteModule` (lesson 07).
4. **Cost:** build minutes and hosting for N pipelines versus one; number of integration bugs per release.

## Production checklist
- [ ] Every remote has a named owner, an on-call path, a version of its contract and a deprecation policy for exposed keys.
- [ ] The shell survives a failed remote on every route that loads one; the fallback is tested by stopping the remote.
- [ ] The manifest is deployed per environment, served over HTTPS from your own origin, cached briefly and changed only through a reviewed pipeline.
- [ ] Angular and the adapter share the same major and minor version everywhere; a compatibility matrix is checked in CI.
- [ ] CSP `script-src` allows only the known remote origins; no inline script is needed (lesson 08).
- [ ] Authentication tokens are not readable by remotes beyond what they need; remotes call APIs through the shell's HTTP layer or their own scoped clients.
- [ ] Logs, errors and traces carry the remote name and version.

## Try it
Starter file: `exercise/starter/projects/shell/src/app/app.routes.ts` (copy it over the project file, or replace the content of your `app.routes.ts` with this text).

**File: `exercise/starter/projects/shell/src/app/app.routes.ts`**
```ts
import { Type } from '@angular/core';
import { Routes } from '@angular/router';
import { NativeFederationResult } from '@angular-architects/native-federation';
import { Home } from './home';
import { RemoteUnavailable } from './remote-unavailable';

// The contract with the remote: the name in its federation.config.mjs, the key under "exposes", and the class it exports.
interface TasksPageModule {
  readonly TasksPage: Type<unknown>;
}

export const routes = ({ loadRemoteModule }: NativeFederationResult): Routes => [
  { path: '', title: 'Home', component: Home },
  {
    path: 'tasks',
    title: 'Tasks',
    // TODO: stop the remote's failure from breaking the whole navigation. Add a .catch() after .then(...)
    // that returns RemoteUnavailable (already imported) so the shell shows its own page instead.
    loadComponent: () =>
      loadRemoteModule<TasksPageModule>('mfe-tasks', './TasksPage').then((module) => module.TasksPage)
  },
  { path: '**', redirectTo: '' }
];
```
1. **Guided:** the starter loads the remote without a fallback. Predict what the user sees if the remote is stopped, then follow the TODO to add the `.catch` that returns `RemoteUnavailable`.
2. **Change:** expose a second component from the remote: `./TaskCount` (a new `TaskCount` component in `mfe-tasks` that shows the number of tasks). Load it in the shell on a new route `count` with a second `loadRemoteModule` call and the same fallback, and open http://localhost:4200/count. Which **three files** change?
3. **Stretch (optional):** write the compatibility policy for remotes: which versions of Angular may a remote be built with when the shell is on 22.3.0, who upgrades first, and how does the pipeline stop a remote built with a different major version from being deployed?

<details><summary>Solution</summary>

**File: `exercise/solution/projects/shell/src/app/app.routes.ts`**
```ts
import { Type } from '@angular/core';
import { Routes } from '@angular/router';
import { NativeFederationResult } from '@angular-architects/native-federation';
import { Home } from './home';
import { RemoteUnavailable } from './remote-unavailable';

// The contract with the remote: the name in its federation.config.mjs, the key under "exposes", and the class it exports.
interface TasksPageModule {
  readonly TasksPage: Type<unknown>;
}

export const routes = ({ loadRemoteModule }: NativeFederationResult): Routes => [
  { path: '', title: 'Home', component: Home },
  {
    path: 'tasks',
    title: 'Tasks',
    loadComponent: () =>
      loadRemoteModule<TasksPageModule>('mfe-tasks', './TasksPage')
        .then((module) => module.TasksPage)
        .catch(() => RemoteUnavailable)
  },
  { path: '**', redirectTo: '' }
];
```
Without the `.catch`, a rejected promise makes the router **navigation fail**: the URL may not change, the page stays as it was, and an unhandled error appears in the console, which a user experiences as a link that does nothing. Rung 2: the three files are the new component file in `mfe-tasks`, its entry under `exposes` in `projects/mfe-tasks/federation.config.mjs`, and the shell's `app.routes.ts` (the new route). If the shell cannot find the new key, restart the remote's `serve` (typical remedy: the federation configuration is read when the build starts). Rung 3: the policy should say "same major and minor of Angular in shell and remotes, upgraded in one coordinated window, with the shell last to adopt and first to be checked in CI".

</details>

## Check yourself
1. What is the purpose of splitting `main.ts` and `bootstrap.ts`? <details><summary>Answer</summary>Federation (the import map) must be set up before any Angular code is evaluated, otherwise each application loads its own copy of Angular.</details>
2. What is in the manifest, and why is it a separate file? <details><summary>Answer</summary>The addresses of the remotes' `remoteEntry.json`; being a plain file it can differ per environment without rebuilding the shell.</details>
3. What happens in the shell if the remote's server is down and there is no `.catch`? <details><summary>Answer</summary>The navigation fails, the user sees no new page and an unhandled error is logged.</details>
4. Find the bug: the remote exposes `./TasksPage` but the shell calls `loadRemoteModule('mfe-tasks', './Tasks')`. <details><summary>Answer</summary>The key must match `exposes` exactly; the load fails (and, with the fallback, shows the unavailable page).</details>
5. Name two things shell and remotes still share even though they deploy independently. <details><summary>Answer</summary>The Angular version and the singleton packages, the page and its CSS, the browser's performance budget, the authentication session, and the design tokens.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| The shell shows "Tasks are not available right now" even though the remote is running | The manifest address does not match the remote's real port, or the browser blocks the cross-origin request (CORS) | Open http://localhost:4201/remoteEntry.json in the browser; check the manifest; in the console look for a CORS message and make the remote's server allow the shell's origin |
| Typical message: `NG0203: inject() must be called from an injection context` after loading a remote | Two copies of Angular: a package is not shared, or a secondary entry point is missing from the shared set | Keep `includeSecondaries: { keepAll: true }` for `@angular/*`; check the Network tab for two copies |
| The remote builds but `ng serve shell` cannot start (builder not found) | The adapter is not installed, or its version does not match Angular's `22.3` line | `npm install`; use the same major and minor as `@angular/build` |
| The shell page is blank and the console shows an error about the manifest | `federation.manifest.json` is missing from the shell's `public` folder or is not valid JSON | Check the `assets` entry in `angular.json` and the file |
| Both applications start on the same port | `serve-original` ports were changed or removed | Keep 4200 for the shell and 4201 for the remote, and keep the manifest in sync |
| `Cannot find module '@angular-architects/native-federation'` in the editor | `npm install` was not run | Run it in the workspace root |
| Changes in the remote do not show up in the shell | The shell cached the remote entry, or you rebuilt only one side | Reload with the cache disabled; restart the remote's `serve` |

## Best practice
Adopt micro frontends to solve an organisational scaling problem, write the contracts between shell and remotes down, share packages as strict singletons, and make every seam fail gracefully. Source: Native Federation, Angular adapter documentation https://native-federation.com/docs/v4/angular-adapter/ and Angular, Build system and builders https://angular.dev/tools/cli/build

## Going further
- Native Federation getting started and SSR: https://native-federation.com/docs/v4/angular-adapter/getting-started/
- A deployable example: https://github.com/native-federation/playground
- The decision framework for splitting a frontend (team topologies and release cadence) belongs in your ADR repository; this lesson's table is the starting point.

## Summary
- You built a shell and a remote with Native Federation and loaded a remote component at run time.
- You kept Angular as a single shared copy and wrote the contract (name, exposed key, class) down.
- You made the shell survive a failing remote, listed the failure modes and wrote the decision rule between a modular monolith and micro frontends.

## Next lesson
07. Observability: error reporting, structured logging, trace context and OpenTelemetry-compatible spans from the browser, with privacy and cost controls.

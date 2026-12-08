---
track: web
level: 301
phase: 4
phase_name: production
lesson: "15"
title: "Micro-frontends with Angular and React: Native Federation and Module Federation"
time: "Angular track 100 to 120 min (break after Angular step 3); React track 80 to 100 min; following both about 3.5 hours"
prerequisites: [web-301.07, web-301.14, angular-201.08, react-201.05]
versions: { node: "26.13.1", npm: "11.20.0", angular: "22.3.0", "typescript (Angular)": "6.0.3", rxjs: "7.8.2", native-federation: "22.3.0", orchestrator: "4.10.2", es-module-shims: "2.8.4", react: "19.3.1", vite: "8.3.8", "typescript (React)": "5.9.3", "@module-federation/vite": "1.25.1" }
verified: 2026-12-07 on Windows 11, Node 26.13.1
source: source/web/301-super-hero-to-legendary/phase-4-production/15-micro-frontends-angular-react/
assets: []
---

# 15. Micro-frontends with Angular and React: Native Federation and Module Federation


## What you will be able to do
By the end of this lesson you will be able to:
- decide, on paper and with measurements, whether micro-frontends solve your problem, and write the ADR
- explain how a shell loads a remote at run time: a manifest, a remote entry, a shared scope and singleton packages
- build a shell and a remote with Native Federation (Angular) or Module Federation for Vite (React), and make the shell survive a failed remote
- name the failure modes and the security duty of loading another team's code into your page

## Recap
1. In lesson 14 the loader checked a contract and used a timeout before it trusted a remote. Why both? <details><summary>Answer</summary>The contract check catches a remote that loads but has the wrong shape; the timeout catches one that never answers. A seam fails in both ways.</details>
2. In lesson 07 what is the public API of a slice? <details><summary>Answer</summary>Its `index.ts`. A remote's exposed modules are a public API too, with a version and an owner.</details>

## Why it matters
Imagine a large shopping centre. Each shop is run by a different company: it chooses its own opening hours, refits its own windows and can close for repairs without closing the centre. The centre only provides the corridors and the signs. A **micro-frontend** architecture does the same for a web application: separate teams build and deploy separate front-end applications, and a **shell** (the host) assembles them in the browser. The prize is **independent releases**: the tasks team ships on Tuesday without a new build of the shell. The price is everything a distributed system costs: version skew, network failures at the seams, duplicated dependencies, a harder local setup, an inconsistent user experience and a security boundary you must now defend.

Micro-frontends are an **organisational** tool wearing a technical coat. One team that owns the whole front end adds moving parts for no benefit; twelve teams on one release train may ship quarterly instead of weekly. Most teams that adopt them because they sounded modern regret it; most that adopt them to solve an organisational scaling problem do not. Lesson 14 taught the decision and a framework-neutral loader. This lesson uses the real tools of each framework.

## What you will build
| | Angular track | React track |
|---|---|---|
| Tool | Native Federation (`@angular-architects/native-federation`, the orchestrator and `es-module-shims`) | `@module-federation/vite` |
| Projects | a workspace with two Angular apps: `shell` (port 4200) and `mfe-tasks` (port 4201) | two Vite projects: `host` (port 5173) and `remote` (port 5174) |
| The remote exposes | the `TasksPage` component | a `TaskWidget` (it also runs standalone) |
| How the shell finds it | a manifest (`federation.manifest.json`) with the address of `remoteEntry.json`; `loadRemoteModule` on the `/tasks` route | the remote's `remoteEntry.js`, loaded by the host's plugin; the address is configuration |
| If the remote fails | the shell shows its own `RemoteUnavailable` page | the host shows a message instead of a blank page (a loading text and an error boundary) |
| Shared singletons | Angular and RxJS | `react` and `react-dom` |

## Before you start
- Follow **one** track, **Angular** or **React**; the other is there to compare. Do the steps of your track, then continue at "How it works".
- Prerequisite lessons: 07 (feature slices) and 14 (loader and contracts), and the 201 level of your framework (Angular 201 lesson 08, React 201 lesson 05). Two terminals are needed.
- Work folder: you create it in step 1 (`$HOME/code101/web301/lesson15-angular`) or step 2 (`$HOME/code101/web301/lesson15-react`). Nothing is installed globally. Versions are exact teaching versions read from the npm registry on 2026-12-01 (the Angular adapter's major and minor version must match your Angular version), not a claim that they are the newest.
- **Note (Angular).** The adapter has a schematic (`ng add` or `ng g @angular-architects/native-federation:init --project <name> --port <port> --type remote|dynamic-host`) that generates most of the federation files. This lesson writes them **by hand** so you can see every line, following the adapter's documentation for version 22. If you run the schematic on your own project, compare its output with these files and trust the tool.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/web/301-super-hero-to-legendary/phase-4-production/15-micro-frontends-angular-react/` (folders `code/angular` and `code/react`; on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).

### What to install
| Tool | Version | Why you need it | Check it works | How to install |
|---|---|---|---|---|
| **Node.js with npm** | Node **26.13.1**, npm **11.20.0** | Runs the Angular CLI or Vite and `npm install` | `node --version` prints `v26.13.1`; `npm --version` prints `11.20.0` | [Web 101 lesson 01, Step 3 and Step 4](../../101-zero-to-hero/phase-1-html-and-css/01-first-html-page.md#step-3-install-nodejs-it-includes-npm): Windows `winget install --id OpenJS.NodeJS.LTS --version 26.13.1 -e`; macOS and Linux: [nodejs.org/en/download/archive/v26.13.1](https://nodejs.org/en/download/archive/v26.13.1) |
| **VS Code** (any current release) | not pinned | Edit the files, open two terminals | **Help > About** shows a version | [Web 101 lesson 01, Step 1](../../101-zero-to-hero/phase-1-html-and-css/01-first-html-page.md#step-1-install-vs-code) |
| **A browser** | Any current Chrome, Edge or Firefox | Shows the shell and its Network tab | `chrome://version`, `edge://version` or `about:support` shows a version | [Web 101 lesson 01, Step 2](../../101-zero-to-hero/phase-1-html-and-css/01-first-html-page.md#step-2-install-or-check-a-browser) |
| **npm packages** (project-local, installed by `npm install`) | Angular track: `@angular/*` and `@angular/cli` 22.3.0, `@angular-architects/native-federation` 22.3.0, `@softarc/native-federation-orchestrator` 4.10.2, `es-module-shims` 2.8.4, `rxjs` 7.8.2, `typescript` 6.0.3. React track: `react` and `react-dom` 19.3.1, `vite` 8.3.8, `@module-federation/vite` 1.25.1, `typescript` 5.9.3 | The framework, the federation tool and the compiler. **Do not** install the Angular CLI globally | After install: Angular `npx ng version` lists `Angular CLI: 22.3.0`; React `npx vite --version` prints `vite/8.3.8` (typical format) | `npm install --no-audit --no-fund` in the project folder (React: once in `remote`, once in `host`) |

Ports: **4200** (Angular shell) and **4201** (Angular remote); **5173** (React host) and **5174** (React remote). The React servers refuse to start on another port (`strictPort`); the manifest and the `entry` URL assume these numbers. If a port is busy, find the process and stop it: Windows PowerShell `Get-NetTCPConnection -LocalPort 4201 | Select-Object OwningProcess` then `Stop-Process -Id <that number>`; macOS/Linux `lsof -i :4201` then `kill <PID>` (replace 4201 with the busy port). No `package-lock.json` is supplied: `npm install` creates it (in the React track, one in each of the two projects). If PowerShell reports `npm.ps1 cannot be loaded`, write `npm.cmd` and `npx.cmd` instead of `npm` and `npx` (see Web 101 lesson 01, Step 4).

## Follow the Angular track
Skip this part if you follow React.

### Angular step 1. Create the folders
Where: a terminal (VS Code: **Terminal > New Terminal**).

**File: `terminal in any folder (Windows PowerShell)`**
```powershell
$root = "$HOME/code101/web301/lesson15-angular"
New-Item -ItemType Directory -Force -Path "$root/projects/shell/src/app", "$root/projects/shell/public", "$root/projects/mfe-tasks/src/app" | Out-Null
Set-Location $root
```

**File: `terminal in any folder (macOS/Linux)`**
```bash
mkdir -p "$HOME/code101/web301/lesson15-angular"/projects/{shell/src/app,shell/public,mfe-tasks/src/app}
cd "$HOME/code101/web301/lesson15-angular"
```
Expected: no output. Check: `Get-Location` (PowerShell) or `pwd` shows a path ending in `lesson15-angular`. In VS Code choose **File > Open Folder...**, open `lesson15-angular`, then **Terminal > New Terminal**: it starts in the workspace root, where every later command runs. Create each file below at the exact path shown (Explorer panel, right-click, **New File**) and save it.

### Angular step 2. The workspace files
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

### Angular step 3. The remote: `mfe-tasks`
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

### Angular step 4. The shell (host)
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

### Angular step 5. Install and build
In the terminal in `lesson15-angular` (Windows PowerShell, macOS and Linux), install the packages of both projects (they share one `package.json`):
```bash
npm install --no-audit --no-fund
```
Expected: the command ends with a line like `added 4xx packages in 1m` (your count and time differ) and creates `node_modules/` and `package-lock.json`. Check: `npx ng version` lists `Angular CLI: 22.3.0`. Then check that both applications build, remote first:
```bash
npm run build
```
Expected: two builds, each printing the application builder's bundle tables, and each output folder (`dist/mfe-tasks/browser`, `dist/shell/browser`) containing a `remoteEntry.json` next to the application files (check: `Get-ChildItem dist/shell/browser/remoteEntry.json` in PowerShell, `ls dist/shell/browser/remoteEntry.json` on macOS/Linux, prints the file). The first build may be slower: the federation builder also bundles the shared packages once and caches them. If the build stops with a TypeScript or "file not found" error, compare the file named in the message with its step above.

### Run it (Angular)
You need two terminals, both in `lesson15-angular`: open the first with **Terminal > New Terminal** and the second with the **+** button of the terminal panel.

Terminal 1 (the remote on its own):
```bash
npm run start:tasks
```
Expected: a build summary and a line like `Local: http://localhost:4201/` (typical text). Open http://localhost:4201/. Expected: the page "Tasks (from the tasks micro frontend)" with three list items.

Terminal 2 (the shell):
```bash
npm run start:shell
```
Expected: a build summary and a line like `Local: http://localhost:4200/` (typical text). Open http://localhost:4200/. Stop a server with **Ctrl+C** in its terminal; if a start fails because the port is busy, free it (see "Before you start").

**Predict first:** the remote is running. You click **Tasks** in the shell. Which application serves the JavaScript of the list, and how many copies of Angular does the browser download for the shell and the remote together?

Expected behaviour (derived from the docs and the code; ids and timings differ on your machine):
1. Home shows "Shell" and the paragraph.
2. **Tasks** shows the same heading and three list items as the standalone remote page, but inside the shell's navigation. In the browser's Network tab, a request to `http://localhost:4201/remoteEntry.json` appears first, followed by a chunk from port 4201 containing `TasksPage`. The answer: port 4201 serves the list's code, and Angular is downloaded **once** (shared singleton), not twice.
3. Stop terminal 1 (Ctrl+C). Reload the shell and click **Tasks**: the heading "Tasks are not available right now" appears and Home keeps working. The browser console typically shows a failed request to port 4201 (the orchestrator logs nothing by default: its logger is a no-op unless you pass `logger: consoleLogger` in the `initFederation` options).
4. Start the remote again and reload: the Tasks page works again, without rebuilding the shell.

## Follow the React track
Skip this part if you follow Angular. Tests are not part of this track; running the two apps together is the check.

### React step 1. Decide whether you need it
| Option | Independent deploys | Runtime sharing | Main cost |
|---|---|---|---|
| **Route-level split** (several SPAs behind one reverse proxy, links between them) | Yes | None | Full page loads between areas; shared header must be duplicated or fetched |
| **Build-time packages** (workspaces, lesson 05) | No, one release | Perfect | Releases are coupled |
| **Module Federation** (this lesson) | Yes | Shared dependencies at run time | Version skew, runtime failures, more tooling |
| **iframes** | Yes | None | Weak accessibility, sizing and deep-link problems; strongest isolation |
| **Web components** as the contract | Yes | None needed (framework-neutral) | Weaker React integration (events, props as attributes) |
| **Server-side composition** (edge or server includes fragments) | Yes | None | New infrastructure |

**Rule of thumb for the ADR:** try the route-level split first. It is the only option with no new runtime code. Choose federation when you need to compose several teams' parts **inside one page** and release them independently.

### React step 2. Folders
Where: a terminal (VS Code: **Terminal > New Terminal**).

Windows PowerShell:
```powershell
New-Item -ItemType Directory -Force "$HOME/code101/web301/lesson15-react/remote/src", "$HOME/code101/web301/lesson15-react/host/src"
Set-Location "$HOME/code101/web301/lesson15-react"
```
macOS/Linux:
```bash
mkdir -p "$HOME/code101/web301/lesson15-react/remote/src" "$HOME/code101/web301/lesson15-react/host/src"
cd "$HOME/code101/web301/lesson15-react"
```
Expected: no output from `mkdir`/`cd` (PowerShell lists the folders it created). In VS Code choose **File > Open Folder...**, open `lesson15-react` (it holds the two projects), and use the **+** button of the terminal panel when you need a second terminal. Each project has its own `package.json`; there is no workspace.

Five files are identical in the remote and the host. Create each of them **twice**, once under `remote/` and once under `host/`, with the same content (for example `remote/.gitignore` and `host/.gitignore`). `src/styles.css` is also the same in both; it is shown in the steps that follow.

**File: `.gitignore`**
```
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
`tsconfig.json` only points at the two real configurations: `tsconfig.app.json` checks the browser code in `src` (strict mode, JSX, Vite's client types) and `tsconfig.node.json` checks `vite.config.ts`, which runs in Node. `src/main.tsx` mounts `App` into `<div id="root">`.

### React step 3. The remote: package and HTML
**File: `remote/package.json`**
```json
{
  "name": "tasks-remote",
  "private": true,
  "version": "1.0.0",
  "type": "module",
  "scripts": {
    "dev": "vite",
    "build": "tsc -b && vite build",
    "preview": "vite preview"
  },
  "dependencies": {
    "react": "19.3.1",
    "react-dom": "19.3.1"
  },
  "devDependencies": {
    "@module-federation/vite": "1.25.1",
    "@types/node": "26.6.6",
    "@types/react": "19.3.0",
    "@types/react-dom": "19.3.0",
    "@vitejs/plugin-react": "6.3.0",
    "typescript": "5.9.3",
    "vite": "8.3.8"
  }
}
```

**File: `remote/index.html`**
```html
<!doctype html>
<html lang="en">
  <head>
    <meta charset="UTF-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>Tasks remote (standalone)</title>
  </head>
  <body>
    <div id="root"></div>
    <script type="module" src="/src/main.tsx"></script>
  </body>
</html>
```

### React step 4. The remote: federation configuration
**File: `remote/vite.config.ts`**
```typescript
import { federation } from '@module-federation/vite';
import react from '@vitejs/plugin-react';
import { defineConfig } from 'vite';

const origin = 'http://localhost:5174';
const hostOrigin = 'http://localhost:5173';

export default defineConfig({
  base: origin,
  plugins: [
    react({ reactRefreshHost: hostOrigin }),
    federation({
      name: 'tasksRemote',
      filename: 'remoteEntry.js',
      exposes: { './TaskWidget': './src/TaskWidget.tsx' },
      shared: {
        react: { singleton: true },
        'react/': { singleton: true },
        'react-dom': { singleton: true },
        'react-dom/': { singleton: true },
      },
    }),
  ],
  server: {
    host: 'localhost',
    port: 5174,
    strictPort: true,
    origin,
    cors: { origin: hostOrigin },
  },
  preview: { host: 'localhost', port: 5174, strictPort: true, cors: { origin: hostOrigin } },
  build: { target: 'chrome89' },
});
```
Line by line:
- `base: origin`: asset URLs in the remote's build are **absolute**, pointing at the remote's own address. Without it, the host would try to load the remote's chunks from the host's origin and get 404 errors. (The plugin documentation uses the same pattern.)
- `reactRefreshHost`: in development, one hot-reload runtime must serve both apps; this tells the React plugin to take it from the host (documented in the `@vitejs/plugin-react` README for federation).
- `name`: the remote's identity, used by hosts. Keep it a valid JavaScript identifier.
- `filename: 'remoteEntry.js'`: the small manifest file the host fetches first.
- `exposes`: the **public API** of this micro-frontend, just like `index.ts` in lesson 07 and `exports` in lesson 03. Only `./TaskWidget` can be imported.
- `shared`: dependencies the host and the remote must use **one copy** of. `singleton: true` forces one instance even if versions differ. React must be a singleton: two copies break hooks. The entries with a trailing slash cover sub-paths such as `react/jsx-runtime`.
- `server.cors: { origin: hostOrigin }`: the host's page may fetch the remote's files; nobody else's page may. Do not use `cors: true` or `*` outside a throwaway demo.
- `build.target: 'chrome89'`: the plugin documentation sets this for builds because the runtime uses features that older targets do not support.

### React step 5. The remote: the widget
**File: `remote/src/TaskWidget.tsx`**
```tsx
import { useEffect, useState } from 'react';
import './task-widget.css';

export type TaskWidgetProps = {
  teamName: string;
  onCountChange?: (openCount: number) => void;
};

type Task = { id: number; title: string; done: boolean };

const initialTasks: Task[] = [
  { id: 1, title: 'Review the release plan', done: false },
  { id: 2, title: 'Update the runbook', done: false },
  { id: 3, title: 'Close last sprint', done: true },
];

export default function TaskWidget({ teamName, onCountChange }: TaskWidgetProps) {
  const [tasks, setTasks] = useState(initialTasks);
  const openCount = tasks.filter((task) => !task.done).length;

  useEffect(() => {
    onCountChange?.(openCount);
  }, [onCountChange, openCount]);

  function toggle(id: number) {
    setTasks((current) =>
      current.map((task) => (task.id === id ? { ...task, done: !task.done } : task)),
    );
  }

  return (
    <section className="tasks-widget" aria-label={`Tasks of ${teamName}`}>
      <h2>Tasks of {teamName}</h2>
      <ul>
        {tasks.map((task) => (
          <li key={task.id}>
            <label>
              <input type="checkbox" checked={task.done} onChange={() => toggle(task.id)} />{' '}
              {task.title}
            </label>
          </li>
        ))}
      </ul>
    </section>
  );
}
```
The component's **props are the contract** between the two teams: a `teamName` going in and an `onCountChange` callback coming out. Keep the contract small and serialisable; do not pass stores, router objects or React elements across the boundary.

**File: `remote/src/task-widget.css`**
```css
.tasks-widget {
  border: 1px solid #6b7785;
  border-radius: 0.5rem;
  padding: 0.5rem 1rem;
}

.tasks-widget ul {
  list-style: none;
  padding: 0;
}

.tasks-widget li {
  margin: 0.4rem 0;
}
```
Every selector starts with `.tasks-widget`: the plugin adds a CSS file imported by an exposed module to the host's `<head>`, where it would style the host's elements as well. A prefix per micro-frontend is the minimum protection (shadow DOM or CSS modules are stronger).

**File: `remote/src/App.tsx`**
```tsx
import TaskWidget from './TaskWidget';

export default function App() {
  return (
    <main>
      <h1>Tasks remote, standalone</h1>
      <TaskWidget teamName="Standalone" />
    </main>
  );
}
```

**File: `remote/src/styles.css`**
```css
:root {
  color-scheme: light dark;
  font-family: system-ui, sans-serif;
}

main {
  max-width: 36rem;
  margin: 0 auto;
  padding: 1rem;
}

:focus-visible {
  outline: 3px solid light-dark(#0759aa, #8ec5ff);
  outline-offset: 2px;
}
```
Install the remote's packages. In a terminal in `lesson15-react/remote` (Windows PowerShell: `Set-Location remote` from `lesson15-react`; macOS/Linux: `cd remote`):
```bash
npm install --no-audit --no-fund
```
Expected: a line like `added 1xx packages in 20s` (your count and time differ), a `node_modules/` folder and `package-lock.json` inside `remote/`. Go back to `lesson15-react` afterwards (`Set-Location ..` or `cd ..`).

### React step 6. The host
**File: `host/package.json`**
```json
{
  "name": "shell-host",
  "private": true,
  "version": "1.0.0",
  "type": "module",
  "scripts": {
    "dev": "vite",
    "build": "tsc -b && vite build",
    "preview": "vite preview"
  },
  "dependencies": {
    "react": "19.3.1",
    "react-dom": "19.3.1"
  },
  "devDependencies": {
    "@module-federation/vite": "1.25.1",
    "@types/node": "26.6.6",
    "@types/react": "19.3.0",
    "@types/react-dom": "19.3.0",
    "@vitejs/plugin-react": "6.3.0",
    "typescript": "5.9.3",
    "vite": "8.3.8"
  }
}
```

**File: `host/index.html`**
```html
<!doctype html>
<html lang="en">
  <head>
    <meta charset="UTF-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>Shell host</title>
  </head>
  <body>
    <div id="root"></div>
    <script type="module" src="/src/main.tsx"></script>
  </body>
</html>
```

**File: `host/vite.config.ts`**
```typescript
import { federation } from '@module-federation/vite';
import react from '@vitejs/plugin-react';
import { defineConfig } from 'vite';

export default defineConfig({
  plugins: [
    react(),
    federation({
      name: 'shellHost',
      remotes: {
        tasksRemote: {
          type: 'module',
          name: 'tasksRemote',
          entry: 'http://localhost:5174/remoteEntry.js',
        },
      },
      shared: {
        react: { singleton: true },
        'react/': { singleton: true },
        'react-dom': { singleton: true },
        'react-dom/': { singleton: true },
      },
    }),
  ],
  server: { host: 'localhost', port: 5173, strictPort: true, origin: 'http://localhost:5173' },
  build: { target: 'chrome89' },
});
```
`remotes` maps a local alias (`tasksRemote`) to where the remote's entry file lives. `type: 'module'` says the remote is an ES module build (the plugin documentation warns that an object without a `type` falls back to the older `var` format). `server.origin` makes the URLs of the dev server's generated modules absolute, as the plugin documentation shows for both host and remote. The entry URL is **baked into the host build** here. Real systems usually resolve it at run time (a configuration file or the Module Federation runtime API) so a remote can move without rebuilding the host; that is a separate decision (see ADR).

**File: `host/src/remotes.d.ts`**
```typescript
declare module 'tasksRemote/TaskWidget' {
  import type { ComponentType } from 'react';

  const TaskWidget: ComponentType<{
    teamName: string;
    onCountChange?: (openCount: number) => void;
  }>;
  export default TaskWidget;
}
```
TypeScript cannot see across a run-time boundary, so the host **declares** what it expects. This is the contract written twice: if the remote changes its props, the host's type still compiles and fails at run time. Contract tests or generated types (the plugin can download remote types) reduce this risk.

**File: `host/src/RemoteBoundary.tsx`**
```tsx
import { Component, type ErrorInfo, type ReactNode } from 'react';

type RemoteBoundaryProps = { name: string; children: ReactNode };
type RemoteBoundaryState = { failed: boolean };

export class RemoteBoundary extends Component<RemoteBoundaryProps, RemoteBoundaryState> {
  state: RemoteBoundaryState = { failed: false };

  static getDerivedStateFromError(): RemoteBoundaryState {
    return { failed: true };
  }

  componentDidCatch(error: Error, info: ErrorInfo) {
    console.error(`Remote "${this.props.name}" failed`, error, info.componentStack);
  }

  render() {
    if (this.state.failed) {
      return (
        <p role="alert">
          The {this.props.name} part is not available right now. The rest of the page still works.
        </p>
      );
    }
    return this.props.children;
  }
}
```
**Predict before you run:** if the remote server is not running and you open the host, what happens without this component? Write it down. (Answer in React step 8.)

**File: `host/src/App.tsx`**
```tsx
import { lazy, Suspense, useState } from 'react';
import { RemoteBoundary } from './RemoteBoundary';

const TaskWidget = lazy(() => import('tasksRemote/TaskWidget'));

export default function App() {
  const [openCount, setOpenCount] = useState(0);

  return (
    <main>
      <h1>Shell host</h1>
      <p>Open tasks reported by the remote: {openCount}</p>
      <RemoteBoundary name="tasks">
        <Suspense fallback={<p>Loading tasks...</p>}>
          <TaskWidget teamName="Platform" onCountChange={setOpenCount} />
        </Suspense>
      </RemoteBoundary>
    </main>
  );
}
```
`import('tasksRemote/TaskWidget')` looks like a normal dynamic import; the plugin turns it into "fetch `remoteEntry.js`, then the chunk". `lazy` plus `Suspense` shows the fallback while it loads (201.08); the boundary catches a failure.

**File: `host/src/styles.css`**
```css
:root {
  color-scheme: light dark;
  font-family: system-ui, sans-serif;
}

main {
  max-width: 36rem;
  margin: 0 auto;
  padding: 1rem;
}

:focus-visible {
  outline: 3px solid light-dark(#0759aa, #8ec5ff);
  outline-offset: 2px;
}
```
Install the host's packages. In a terminal in `lesson15-react/host` (`Set-Location host` or `cd host` from `lesson15-react`):
```bash
npm install --no-audit --no-fund
```
Expected: the same kind of `added ... packages` line, a `node_modules/` folder and `package-lock.json` inside `host/`.

### React step 7. Run both
Start the remote first: the host's entry URL points at it. You need two terminals: terminal 1 in `lesson15-react/remote`, terminal 2 in `lesson15-react/host` (open the second with the **+** button of the terminal panel, then `cd` into `host`).

Terminal 1, folder `lesson15-react/remote` (Windows PowerShell, macOS and Linux):
```bash
npm run dev
```
Expected result: Vite prints a ready banner with `http://localhost:5174/` (typical). Open it: "Tasks remote, standalone" with the widget "Tasks of Standalone" and three checkboxes (two unchecked, "Close last sprint" checked). Also open `http://localhost:5174/remoteEntry.js`: typically the browser shows JavaScript text (the dev server generates this file).

Terminal 2, folder `lesson15-react/host` (Windows PowerShell, macOS and Linux):
```bash
npm run dev
```
Open `http://localhost:5173/`. Expected: heading "Shell host"; for a moment "Loading tasks..."; then the widget "Tasks of Platform" with the same three tasks, and the paragraph "Open tasks reported by the remote: 2". Tick "Review the release plan": the paragraph says 1. The host never contained the widget's source code: open the browser's Network tab and find `remoteEntry.js` loaded from port 5174. If either server says its port is in use, stop the other program (see "Before you start").

### React step 8. Break it on purpose
Stop the remote (Ctrl+C in terminal 1) and reload `http://localhost:5173/`. Expected: "Loading tasks...", then the line "The tasks part is not available right now. The rest of the page still works." (with `role="alert"`, so a screen reader announces it) and a console error starting `Remote "tasks" failed` with the underlying fetch error (typical text: `Failed to fetch dynamically imported module`, or a Module Federation runtime error code). The heading and the counter still render.

Answer to the prediction: without the boundary, the error escapes to the root and React unmounts the whole tree: a blank page. One broken remote must not take down the shell.

The boundary has no "Try again" button on purpose: `lazy` remembers a rejected import, so re-rendering the same `TaskWidget` would fail again without a new request. A real retry needs a new `lazy(...)` call (for example created on a button click and stored in state) or a page reload; try it as an extra after the exercise.

## How it works
**Diagram 1: what loads from where when the shell opens the Tasks route (Angular names).** Open [301-15-federation-runtime.drawio](../../diagrams/301-15-federation-runtime.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it:
- Three boxes are three places: the **shell server** (port 4200: the shell's files and `federation.manifest.json`), the **browser page** (the shell running, with `loadRemoteModule`, the one shared copy of Angular and RxJS, and the `RemoteUnavailable` fallback) and the **remote server** (port 4201: `remoteEntry.json` and the exposed `TasksPage` chunk).
- Solid arrows are the normal path, in order: the browser reads the manifest (1), reads the remote's `remoteEntry.json` (2) and loads the `TasksPage` chunk (3); that chunk imports Angular and RxJS from the shared copy instead of bringing its own. The dashed arrow is the failure path: if 2 or 3 fails, the shell shows `RemoteUnavailable`.
- React names: the host's own files stand for the shell; there is no manifest file (the remote's address is in `host/vite.config.ts`); `remoteEntry.json` is `remoteEntry.js`, `TasksPage` is `TaskWidget`, the plugin runtime does the loading and `RemoteBoundary` is the fallback.

**Both tools do the same three things.**
1. **Build time.** The remote's build lists its **exposed** modules and its **shared** packages (with versions) in a small entry file (`remoteEntry.json` for Native Federation, `remoteEntry.js` for Module Federation) and builds each exposed module into its own chunk. The shared packages are marked external, so they are not bundled into the application.
2. **Start-up.** The shell loads the remote's entry (Angular: `initFederation` reads the manifest first and builds a browser **import map**, which maps a bare name like `@angular/core` to a URL; `es-module-shims` provides it) and decides for each shared package **which version wins**: with `singleton` and `strictVersion`, one version or an error.
3. **Run time.** The router (Angular's `loadRemoteModule`) or the host's runtime (React) loads the exposed chunk from the remote's origin; its `import` of the shared package resolves to the **same copy** the shell uses.

**Why one copy of the framework matters.** Angular keeps state in module-level variables (the injection context, the current view); React keeps hooks and context in its own module. Two copies in one page cannot see each other's state: you get `NG0203` in Angular and "Invalid hook call" in React. That is why Angular's `main.ts` only starts `bootstrap.ts` after federation is initialised.

**Misconception:** "micro-frontends are independent, so teams never need to talk", or "they isolate failures". They isolate **deployments**, not **runtimes**. They still share the browser, the page, the CSS cascade, the framework version, the authentication session and the performance budget, and a remote can throw, leak memory, block the main thread, add global CSS or read the shell's storage. The **contracts** between shell and remotes (exposed names, props, routes, events, shared package ranges, design tokens) need owners and versioning like any public API.

**Security: a remote is code that runs with the full privileges of the shell.** It can read the page, the storage and the tokens in memory. Treat the manifest or the remote entry URL as a **trust boundary**: serve it over HTTPS from your own origin, restrict who can deploy a remote, read remote origins from run-time configuration, allow only those origins in the CSP `script-src` (lesson 13), and keep tokens out of any storage a remote could read. The Native Federation orchestrator can verify Subresource Integrity hashes when a manifest entry is written as `{ "url": "...", "integrity": "sha384-..." }`; when you enforce Trusted Types, its own policy (named `nfo` by default) must be allowed in the `trusted-types` directive too. For a Module Federation remote entry there is no integrity hash.

### Why this, not that (ADR 15: modular monolith or micro-frontends)
| Option | For | Against |
|---|---|---|
| Modular monolith: slices and boundaries inside one application (lesson 07) | One build, one version of everything, simplest debugging, best performance | One pipeline: every team ships together |
| A route-level split behind a reverse proxy | Strong isolation, separate deploys, no shared run time | Full page loads between areas; duplicated login and navigation |
| Native Federation or Module Federation for Vite (this lesson) | Independent builds and deploys; a widget can appear inside another team's page | Run-time coupling, version skew, duplicated dependencies when versions diverge, adapter versions move with the framework |
| webpack or Rspack Module Federation | Most mature ecosystem | Tied to those bundlers |
| Web components or iframes | Technology-neutral isolation | iframes: sizing, focus, accessibility and deep links; web components: you still load and version them |

**Decision rule used in this course:** stay a modular monolith until you can name **at least two teams that need independent release schedules** and show that a shared pipeline is the bottleneck (lead time, deploy frequency, blocked releases). Use a route-level split for areas on different routes, and federation only for a widget that must appear inside another team's page. Write the ADR with the measurements and the trigger for going back.

## When not to use this
- One team, or several teams that ship together anyway: you pay the full price for a benefit you do not use.
- To fix a slow build. Use caching and `affected`-style builds first (lesson 05).
- When the parts are tightly coupled by shared state (a board and a detail panel that update each other constantly): every interaction becomes a cross-application message.
- When strong consistency of the page matters more than independent releases (checkout, payment), or when you cannot afford a shared design system and a version policy for shared libraries.
- When the first load is already near its performance budget: each remote adds a manifest request, a remote entry request and its chunks (a waterfall), and duplicated packages if versions diverge.
- Server-side rendering with remotes is possible but a separate, harder topic, out of scope here.

## Failure modes to review
| Failure | What it looks like | Guard |
|---|---|---|
| Remote down or slow | Blank or broken area for that route | A `.catch` or an error boundary with a fallback, a timeout, monitoring of the remote's availability; test it by stopping the remote |
| Version skew in a shared package | "Required version not available", `NG0203`, "Invalid hook call", a remote built for another React major | Same framework major (and minor, for Angular) everywhere; singleton and `strictVersion` or `requiredVersion`; a compatibility matrix in CI; one upgrade train (lesson 16) |
| Contract drift | The shell loads the remote but the component is missing or a prop was renamed; the shell still compiles | A versioned contract, old keys kept until consumers migrated, contract tests or generated types in the remote's pipeline |
| CORS or mixed content | The browser blocks the remote's files | The right `Access-Control-Allow-Origin` (host origins only, never `*` for a remote that serves private data), HTTPS in production |
| Stale cache | Users see an old remote after a deploy | Content-hashed file names; a short cache lifetime for the manifest and the entry file |
| CSS leakage | A remote's global styles change the shell | Component styles, prefixes, CSS modules or shadow DOM; design tokens (lesson 04) instead of global CSS |
| Duplicated bytes, slow page | Initial JavaScript grows with every remote; a waterfall of host, entry, chunk, data | Share packages, do not expose big libraries, preload the entry, measure per remote (lesson 08) |
| Broken deep links and focus | A remote's routes do not fit the shell's router | The shell owns the top-level path; reuse the shell's focus management (lesson 11) |
| Hard to debug | An error cannot be traced to a team | Tag logs and traces with the remote name and version (lesson 12) |
| Supply chain and trust | A compromised remote host serves malicious code to every user of the shell | Own origins only, CSP, integrity where supported, access control on deployments, review remote changes like first-party code |

## Measurements to take
1. **Organisation first:** releases delayed in the last quarter because another team's change was not ready, the lead time from merge to production per team, and the number of cross-team coordination meetings per release. Federation must improve these.
2. **Performance:** initial JavaScript and LCP of the shell with and without the remote, the number of requests before the remote is visible, the time from navigation to the remote's first render, and any package loaded twice (two copies of the framework in the Network tab).
3. **Reliability:** availability and 95th percentile load time of every remote entry and exposed chunk, and the error rate of remote loading (lesson 12).
4. **Cost:** build minutes and hosting for N pipelines versus one, and integration bugs per release.

## Production checklist
- [ ] An ADR exists, with the trigger for going back to a monolith.
- [ ] Every remote has a named owner, an on-call path, a versioned contract and a deprecation policy for exposed keys.
- [ ] The shell survives a failed remote on every route that loads one; the fallback has an accessible message and is tested by stopping the remote.
- [ ] Remote addresses are per-environment configuration, served over HTTPS from your own origin, cached briefly, and changed only through a reviewed pipeline.
- [ ] The framework and the federation tool share the same versions everywhere; a compatibility matrix is checked in CI, and CI builds host and remotes together before a release.
- [ ] The CSP lists exactly the known remote origins and no inline script is needed; CORS on remotes lists host origins only.
- [ ] CSS is scoped; accessibility is checked on the composed page, not per part; tokens are not readable by remotes beyond what they need.
- [ ] Logs, errors and traces carry the remote name and version.

## Try it
Do the exercise of your track.

### Try it (Angular)
Starter file: `exercise/starter/angular/projects/shell/src/app/app.routes.ts` (copy it over the project file, or replace the content of your `app.routes.ts` with this text).

**File: `exercise/starter/angular/projects/shell/src/app/app.routes.ts`**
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
1. **Guided:** the starter loads the remote without a fallback. Predict what the user sees if the remote is stopped, then follow the TODO to add the `.catch` that returns `RemoteUnavailable`. Check: with both servers running **Tasks** still shows the list; stop terminal 1 (Ctrl+C), reload the shell and click **Tasks**: the heading "Tasks are not available right now" appears.
2. **Change:** expose a second component from the remote: `./TaskCount` (a new `TaskCount` component in `mfe-tasks` that shows the number of tasks). Load it in the shell on a new route `count` with a second `loadRemoteModule` call and the same fallback, and open http://localhost:4200/count. Which **three files** change?
3. **Stretch (optional):** write the compatibility policy for remotes: which versions of Angular may a remote be built with when the shell is on 22.3.0, who upgrades first, and how does the pipeline stop a remote built with a different major version from being deployed?

<details><summary>Solution</summary>

The solved `projects/shell/src/app/app.routes.ts` is exactly the file of Angular step 4 (the `.catch(() => RemoteUnavailable)` after `.then(...)`).

Without the `.catch`, a rejected promise makes the router **navigation fail**: the URL may not change, the page stays as it was, and an unhandled error appears in the console, which a user experiences as a link that does nothing. Rung 2: the three files are the new component file in `mfe-tasks`, its entry under `exposes` in `projects/mfe-tasks/federation.config.mjs`, and the shell's `app.routes.ts` (the new route). If the shell cannot find the new key, restart the remote's `serve` (typical remedy: the federation configuration is read when the build starts). Rung 3: the policy should say "same major and minor of Angular in shell and remotes, upgraded in one coordinated window, with the shell last to adopt and first to be checked in CI".

</details>

### Try it (React)
**Rung 1, guided.** Replace `host/src/App.tsx` with the starter below (it is also `exercise/starter/react/host/src/App.tsx` in the source pack). It loads the widget without a boundary and without `Suspense`. Do `TODO 1` and `TODO 2`. Test it: with the remote running the page must look as in React step 7; with the remote stopped it must show the message of React step 8 and **not** a blank page. Goal: both situations behave correctly.

**File: `host/src/App.tsx`** (starter)
```tsx
import { lazy, useState } from 'react';

// TODO 1: import RemoteBoundary from './RemoteBoundary' and Suspense from 'react'.
const TaskWidget = lazy(() => import('tasksRemote/TaskWidget'));

export default function App() {
  const [openCount, setOpenCount] = useState(0);

  return (
    <main>
      <h1>Shell host</h1>
      <p>Open tasks reported by the remote: {openCount}</p>
      {/* TODO 2: wrap the widget in RemoteBoundary (name "tasks") and in Suspense with a loading text. */}
      <TaskWidget teamName="Platform" onCountChange={setOpenCount} />
    </main>
  );
}
```

**Rung 2, change.** Expose a second module `./TeamBadge` from the remote (a small component that shows a team name), declare it in `host/src/remotes.d.ts`, and use it in the host. Which two files change in the remote, and which two in the host?

**Rung 3, stretch (no single answer).** The widget needs the signed-in user. Compare three designs: (a) the host passes the user as a prop, (b) the remote reads a token from storage, (c) both talk to a shared module. Which one lets you replace the identity provider without touching the remote? Write the contract as a TypeScript type and list who owns it.

<details><summary>Solution (rung 1)</summary>

**File: `host/src/App.tsx`**
```tsx
import { lazy, Suspense, useState } from 'react';
import { RemoteBoundary } from './RemoteBoundary';

const TaskWidget = lazy(() => import('tasksRemote/TaskWidget'));

export default function App() {
  const [openCount, setOpenCount] = useState(0);

  return (
    <main>
      <h1>Shell host</h1>
      <p>Open tasks reported by the remote: {openCount}</p>
      <RemoteBoundary name="tasks">
        <Suspense fallback={<p>Loading tasks...</p>}>
          <TaskWidget teamName="Platform" onCountChange={setOpenCount} />
        </Suspense>
      </RemoteBoundary>
    </main>
  );
}
```
The `RemoteBoundary` wraps the `Suspense` element (and so the lazy component): `Suspense` alone only handles waiting, not failure, so the error from a failed import has to reach a boundary above it.
</details>

## Check yourself
1. Angular: what is the purpose of splitting `main.ts` and `bootstrap.ts`? <details><summary>Answer</summary>Federation (the import map) must be set up before any Angular code is evaluated, otherwise each application loads its own copy of Angular.</details>
2. What does `singleton` guarantee, and why does a framework need it? <details><summary>Answer</summary>One instance of the package is used by host and remote; two copies break injection context, hooks and context.</details>
3. Angular: the remote exposes `./TasksPage` but the shell calls `loadRemoteModule('mfe-tasks', './Tasks')`. What happens? <details><summary>Answer</summary>The key must match `exposes` exactly; the load fails (and, with the fallback, the shell shows the unavailable page).</details>
4. React: the remote renames the prop `teamName` to `team`. What do the host's build and the page do? <details><summary>Answer</summary>The host still compiles (its hand-written declaration is unchanged); at run time the widget shows no team name. Contract drift is a run-time failure.</details>
5. Name two things shell and remotes still share although they deploy independently, and two things an error boundary does not protect against. <details><summary>Answer</summary>They share the framework version and singleton packages, the page and its CSS, the performance budget, the authentication session and the design tokens. A boundary does not catch errors in event handlers or asynchronous code, nor a remote that blocks the main thread or leaks CSS.</details>

## Common mistakes

### Common mistakes (Angular)
| Symptom or error text | Cause | Fix |
|---|---|---|
| The shell shows "Tasks are not available right now" even though the remote is running | The manifest address does not match the remote's real port, or the browser blocks the cross-origin request (CORS) | Open http://localhost:4201/remoteEntry.json in the browser; check the manifest; in the console look for a CORS message and make the remote's server allow the shell's origin |
| Typical message: `NG0203: inject() must be called from an injection context` after loading a remote | Two copies of Angular: a package is not shared, or a secondary entry point is missing from the shared set | Keep `includeSecondaries: { keepAll: true }` for `@angular/*`; check the Network tab for two copies |
| The remote builds but `ng serve shell` cannot start (builder not found) | The adapter is not installed, or its version does not match Angular's `22.3` line | `npm install`; use the same major and minor as `@angular/build` |
| The shell page is blank and the console shows an error about the manifest | `federation.manifest.json` is missing from the shell's `public` folder or is not valid JSON | Check the `assets` entry in `angular.json` and the file |
| Both applications start on the same port | `serve-original` ports were changed or removed | Keep 4200 for the shell and 4201 for the remote, and keep the manifest in sync |
| `Cannot find module '@angular-architects/native-federation'` in the editor | `npm install` was not run | Run it in the workspace root |
| Changes in the remote do not show up in the shell | The shell cached the remote entry, or you rebuilt only one side | Reload with the cache disabled; restart the remote's `serve` |

### Common mistakes (React)
| Symptom or error text | Cause | Fix |
|---|---|---|
| Typical message: `Failed to fetch dynamically imported module` | The remote server is not running, or the entry URL is wrong | Start the remote first; compare `entry` with the remote's address |
| A CORS error in the browser console | `server.cors` does not list the host's origin (for example you opened `127.0.0.1` instead of `localhost`) | Use `localhost`; keep the origin in `cors` identical to the host's address |
| `Invalid hook call` | React is not shared as a singleton, or two versions load | Check both `shared` blocks and `npm ls react` in both projects |
| Typical TypeScript message: cannot find module `tasksRemote/TaskWidget` | `remotes.d.ts` is missing or not under `src` | Create it exactly as in React step 6 |
| The host styles change after the widget loads | Unscoped CSS in the remote | Prefix selectors |
| `npm.ps1 cannot be loaded` (Windows) | Execution policy | Use `npm.cmd` |

## Best practice
Adopt micro-frontends to solve an organisational scaling problem, write the contracts between shell and remotes down, share the framework as a strict singleton, and make every seam fail gracefully. Treat every remote as an external dependency: wrap it, time-box it, scope its styles and list its origin in your security policy. Source: Native Federation, Angular adapter documentation https://native-federation.com/docs/v4/angular-adapter/ ; Module Federation documentation, Vite integration https://module-federation.io/integrations/build-tool/vite

## Summary
- You decided with an ADR and measurements, not with fashion.
- You built a shell and a remote that share one copy of the framework, and made the shell survive a failed remote.
- You named the contracts, the failure modes and the security duty that come with loading another team's code.

## Next lesson
16. Upgrades and production review: plan framework upgrades with a runbook and migrations, then review a whole application against the level's controls.

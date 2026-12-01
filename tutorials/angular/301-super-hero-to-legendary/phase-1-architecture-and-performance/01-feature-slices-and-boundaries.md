---
track: angular
level: 301
phase: 1
phase_name: architecture-and-performance
lesson: "01"
title: "Feature slices, boundaries and workspace libraries"
time: "90-110 min (two sittings, break after Step 6)"
prerequisites: ["angular-201-03", "angular-201-08"]
versions: { node: "26.13.1", angular: "22.3.0", typescript: "6.0.3", rxjs: "7.8.2" }
verified: not yet run
source: source/angular/301-super-hero-to-legendary/phase-1-architecture-and-performance/01-feature-slices-and-boundaries/
assets: []
---

# 01. Feature slices, boundaries and workspace libraries

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
- Split an Angular app into feature slices and typed libraries (`domain`, `data-access`, `ui`, `feature`) that each expose one public API.
- Write down boundary rules as data and enforce them with a small script that fails the build on a violation.
- Explain, with measurements you take yourself, when a plain folder-and-alias workspace is enough and when Nx (or another build orchestrator) earns its cost.
- Decide where code goes by asking "who is allowed to depend on whom", and record the decision as an ADR.

## Recap
1. From Angular 201 lesson 08: what does `loadComponent` change about the build output? <details><summary>Answer</summary>The component (and what only it imports) moves into its own lazy chunk that is downloaded on first navigation.</details>
2. From Angular 201 lesson 03: why does a store service expose read-only signals and methods instead of writable signals? <details><summary>Answer</summary>So the only way to change state is through methods that own the rules; consumers cannot bypass them.</details>
3. From Angular 201 lesson 08: how does a resolver result reach a component without the component injecting anything? <details><summary>Answer</summary>`withComponentInputBinding()` binds the resolved value to an input with the same name as the `resolve` key.</details>

## Why it matters
Every app starts as a tidy `src/app` folder. After two years and four teams it is a bowl of spaghetti: a "team" screen imports the task service, the task service imports a dialog, the dialog imports the team screen. Nothing is wrong with any single import; the damage is that **everything can reach everything**, so a change anywhere can break anywhere, builds cannot be split, and nobody can say who owns what. A 301 engineer makes the allowed dependencies explicit, small and checkable, **before** the tangle exists. Architecture that lives only in a wiki page decays; architecture that fails the build does not.

## What you will build
A single Angular 22 app, `slices-workspace`, organised as **two feature slices** (`tasks`, `teams`) and one `shared` slice. Each slice is made of small libraries in `src/libs/<slice>/<type>`, each with one `index.ts` public API and a path alias such as `@tasks/domain`. A 90-line Node script reads every import in the project and checks it against `tools/boundaries.json`. The app has two lazy pages: a board that advances tasks and a team list that shows how many tasks are still open.

```mermaid
flowchart TD
    APP["app (shell, routes)"]
    TF["@tasks/feature-board"]
    TU["@tasks/ui"]
    TD["@tasks/data-access"]
    TDOM["@tasks/domain"]
    MF["@teams/feature-list"]
    MD["@teams/domain"]
    SH["@shared/ui"]
    APP --> TF
    APP --> MF
    TF --> TU
    TF --> TD
    TU --> SH
    TU --> TDOM
    TD --> TDOM
    MF --> MD
    MF --> TDOM
    MF --> SH
    TF -.->|"forbidden: feature to feature"| MF
    MF -.->|"forbidden: another slice's data-access"| TD
```

## Before you start
- Angular 201 finished (lessons 03 and 08 matter most). Node 26.13.1 (Angular 22 also accepts Node `^22.22.3` and `^24.15.0`) and npm 11. Packages are exact teaching versions: Angular and CLI 22.3.0, TypeScript 6.0.3, RxJS 7.8.2, tslib 2.8.1. They are not a claim that these are the newest releases.
- Time: 90 to 110 minutes in two sittings. There are about 30 files; most are 5 to 30 lines. Break after Step 6 (all libraries written).
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/angular/301-super-hero-to-legendary/phase-1-architecture-and-performance/01-feature-slices-and-boundaries/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- No `package-lock.json` is supplied: `npm install` creates it.

## Steps
### Step 1. Create the folders
Run in any folder. This builds the whole tree once, so every later "create file" step has a place to go.

**File: `terminal in any folder (Windows PowerShell)`**
```powershell
$root = "$HOME/code101/angular301/lesson01"
New-Item -ItemType Directory -Force -Path "$root/src/app", "$root/tools", "$root/src/libs/shared/ui/src", "$root/src/libs/tasks/domain/src", "$root/src/libs/tasks/data-access/src", "$root/src/libs/tasks/ui/src", "$root/src/libs/tasks/feature-board/src", "$root/src/libs/teams/domain/src", "$root/src/libs/teams/feature-list/src" | Out-Null
Set-Location $root
```

**File: `terminal in any folder (macOS/Linux)`**
```bash
mkdir -p "$HOME/code101/angular301/lesson01"/{src/app,tools,src/libs/shared/ui/src,src/libs/tasks/{domain,data-access,ui,feature-board}/src,src/libs/teams/{domain,feature-list}/src}
cd "$HOME/code101/angular301/lesson01"
```
Expected result: no output. The prompt shows `lesson01`. If you are lost later, run `cd "$HOME/code101/angular301/lesson01"` (macOS/Linux) or `Set-Location "$HOME/code101/angular301/lesson01"` (PowerShell). Open this folder (alone) in your editor.

### Step 2. The manifest
**File: `package.json`**
```json
{
  "name": "slices-workspace",
  "version": "1.0.0",
  "private": true,
  "scripts": {
    "ng": "ng",
    "start": "ng serve --host localhost --port 4200",
    "check:boundaries": "node tools/check-boundaries.mjs",
    "prebuild": "npm run check:boundaries",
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
- Versions are exact (no `^`): a reproducible install is the first line of defence in lesson 08. There is no `zone.js`: Angular 22 is zoneless by default.
- `prebuild` is an npm lifecycle script: npm runs it automatically before `build`. Result: **a boundary violation fails `npm run build`**, so it also fails CI. A rule nobody is forced to obey is a suggestion.
- The CLI is a local dev dependency; you never install it globally.

Install now (creates `package-lock.json` and `node_modules`):
```bash
npm install --no-audit --no-fund
```
Expected: npm prints a line such as `added N packages` (the number depends on npm). The output may mention PowerShell's `npm.ps1` problem on Windows: if you see `npm.ps1 cannot be loaded because running scripts is disabled`, run `npm.cmd install --no-audit --no-fund` instead (and `npm.cmd run ...` below).

### Step 3. Workspace configuration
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
This is the smallest workspace file the application builder needs: one project `tasks-app`, entry `src/main.ts`, global styles, two build configurations. The two `budgets` fail or warn the production build when the initial JavaScript or any component style grows; lesson 03 tightens them with measurements. There is no `assets` entry and no `polyfills`: the page needs neither.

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
    "module": "preserve",
    "paths": {
      "@shared/ui": ["./src/libs/shared/ui/src/index.ts"],
      "@tasks/domain": ["./src/libs/tasks/domain/src/index.ts"],
      "@tasks/data-access": ["./src/libs/tasks/data-access/src/index.ts"],
      "@tasks/ui": ["./src/libs/tasks/ui/src/index.ts"],
      "@tasks/feature-board": ["./src/libs/tasks/feature-board/src/index.ts"],
      "@teams/domain": ["./src/libs/teams/domain/src/index.ts"],
      "@teams/feature-list": ["./src/libs/teams/feature-list/src/index.ts"]
    }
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
The new part is `paths`. Each alias maps to **one file**, the library's `index.ts`. That is the whole trick: because the alias points at the public API file, `import { Task } from '@tasks/domain'` can only see what `index.ts` exports. Paths are relative to this file; no `baseUrl` is needed.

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
  <title>Slices</title>
  <base href="/">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <link rel="icon" href="data:,">
</head>
<body>
  <app-root></app-root>
</body>
</html>
```
`lang="en"` is required for screen readers (lesson 05). `href="data:,"` is an empty icon so the browser does not request a missing `favicon.ico`.

**File: `src/main.ts`**
```ts
import { bootstrapApplication } from '@angular/platform-browser';
import { appConfig } from './app/app.config';
import { App } from './app/app';

bootstrapApplication(App, appConfig)
  .catch((err) => console.error(err));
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

nav a {
  margin-right: 1rem;
}

nav a.active {
  font-weight: 700;
}
```

### Step 4. The domain libraries (no framework, no dependencies)
`domain` is the innermost layer: plain types and pure functions. Nothing in it imports Angular or another library, so it is the cheapest code to share and to test.

**File: `src/libs/tasks/domain/src/task.ts`**
```ts
export type TaskStatus = 'todo' | 'in_progress' | 'done' | 'blocked';

export interface Task {
  readonly id: string;
  readonly teamId: string;
  readonly title: string;
  readonly status: TaskStatus;
}

export const STATUS_LABEL: Record<TaskStatus, string> = {
  todo: 'To do',
  in_progress: 'In progress',
  done: 'Done',
  blocked: 'Blocked'
};

// A blocked task is unblocked by a person, never advanced by the board.
export function nextStatus(status: TaskStatus): TaskStatus {
  switch (status) {
    case 'todo':
      return 'in_progress';
    case 'in_progress':
      return 'done';
    default:
      return status;
  }
}

export function countOpen(tasks: readonly Task[]): number {
  return tasks.filter((task) => task.status !== 'done').length;
}
```

**File: `src/libs/tasks/domain/src/index.ts`**
```ts
export { STATUS_LABEL, countOpen, nextStatus } from './task';
export type { Task, TaskStatus } from './task';
```
`index.ts` is the **public API**: only names listed here exist for other libraries. `export type` is needed for types because the project uses `isolatedModules`. Anything you leave out of the list (a helper in `task.ts`, say) is private by convention **and** by the script in Step 9, which rejects deep imports.

**File: `src/libs/teams/domain/src/team.ts`**
```ts
export interface Team {
  readonly id: string;
  readonly name: string;
}

export const TEAMS: readonly Team[] = [
  { id: 'platform', name: 'Platform' },
  { id: 'web', name: 'Web' }
];
```

**File: `src/libs/teams/domain/src/index.ts`**
```ts
export { TEAMS } from './team';
export type { Team } from './team';
```

### Step 5. The data-access library (a port and one adapter)
`data-access` talks to the outside world. The rest of the slice depends on an **abstract class** (the port); the concrete class (the adapter) is chosen once in the app's providers. Swapping the in-memory adapter for an HTTP one later changes no feature.

**File: `src/libs/tasks/data-access/src/tasks-api.ts`**
```ts
import { Task, TaskStatus } from '@tasks/domain';

// The port: features depend on this class, never on a concrete implementation.
export abstract class TasksApi {
  abstract list(): Promise<readonly Task[]>;
  abstract setStatus(id: string, status: TaskStatus): Promise<Task>;
}
```

**File: `src/libs/tasks/data-access/src/in-memory-tasks-api.ts`**
```ts
import { Injectable } from '@angular/core';
import { Task, TaskStatus } from '@tasks/domain';
import { TasksApi } from './tasks-api';

const SEED: readonly Task[] = [
  { id: 't1', teamId: 'platform', title: 'Write the OpenAPI file', status: 'done' },
  { id: 't2', teamId: 'platform', title: 'Seed the database', status: 'in_progress' },
  { id: 't3', teamId: 'web', title: 'Build the board', status: 'todo' },
  { id: 't4', teamId: 'web', title: 'Fix focus after navigation', status: 'blocked' }
];

@Injectable()
export class InMemoryTasksApi extends TasksApi {
  private tasks: readonly Task[] = SEED;

  override async list(): Promise<readonly Task[]> {
    return this.tasks;
  }

  override async setStatus(id: string, status: TaskStatus): Promise<Task> {
    const current = this.tasks.find((task) => task.id === id);
    if (!current) {
      throw new Error(`Unknown task ${id}`);
    }
    const updated: Task = { ...current, status };
    this.tasks = this.tasks.map((task) => (task.id === id ? updated : task));
    return updated;
  }
}
```
`@Injectable()` without `providedIn`: this class is **not** available until someone provides it, which is the point. Data is immutable (`readonly`, new arrays), so signals and `OnPush` in the features see every change by reference.

**File: `src/libs/tasks/data-access/src/provide-tasks-data.ts`**
```ts
import { Provider } from '@angular/core';
import { InMemoryTasksApi } from './in-memory-tasks-api';
import { TasksApi } from './tasks-api';

export function provideTasksData(): Provider[] {
  return [{ provide: TasksApi, useClass: InMemoryTasksApi }];
}
```

**File: `src/libs/tasks/data-access/src/index.ts`**
```ts
export { TasksApi } from './tasks-api';
export { provideTasksData } from './provide-tasks-data';
```
The adapter `InMemoryTasksApi` is **not exported**. Other libraries can only get the port and the provider function.

### Step 6. The ui and feature libraries
`ui` components are "dumb": data in through inputs, events out through outputs, no services. `feature` components are "smart": they inject services and compose `ui`.

**File: `src/libs/shared/ui/src/panel.ts`**
```ts
import { ChangeDetectionStrategy, Component, input } from '@angular/core';

@Component({
  selector: 'shared-panel',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section>
      <h2>{{ heading() }}</h2>
      <ng-content />
    </section>
  `,
  styles: `
    section {
      border: 1px solid CanvasText;
      border-radius: 0.5rem;
      padding: 1rem;
      margin-block: 1rem;
    }

    h2 {
      margin-top: 0;
      font-size: 1.25rem;
    }
  `
})
export class Panel {
  readonly heading = input.required<string>();
}
```

**File: `src/libs/shared/ui/src/index.ts`**
```ts
export { Panel } from './panel';
```

**File: `src/libs/tasks/ui/src/task-card.ts`**
```ts
import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { Panel } from '@shared/ui';
import { STATUS_LABEL, Task } from '@tasks/domain';

@Component({
  selector: 'tasks-task-card',
  imports: [Panel],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <shared-panel [heading]="task().title">
      <p>Status: {{ label() }}</p>
      <button type="button" (click)="advance.emit(task().id)" [attr.aria-label]="'Advance ' + task().title">
        Advance
      </button>
    </shared-panel>
  `
})
export class TaskCard {
  readonly task = input.required<Task>();
  readonly advance = output<string>();

  protected readonly label = computed(() => STATUS_LABEL[this.task().status]);
}
```
Each "Advance" button gets an accessible name that includes the task title; four identical "Advance" buttons would be indistinguishable to a screen reader user.

**File: `src/libs/tasks/ui/src/index.ts`**
```ts
export { TaskCard } from './task-card';
```

**File: `src/libs/tasks/feature-board/src/board.ts`**
```ts
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { TasksApi } from '@tasks/data-access';
import { Task, nextStatus } from '@tasks/domain';
import { TaskCard } from '@tasks/ui';

@Component({
  selector: 'tasks-board',
  imports: [TaskCard],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @for (task of tasks(); track task.id) {
      <tasks-task-card [task]="task" (advance)="advance($event)" />
    } @empty {
      <p>No tasks yet.</p>
    }
  `
})
export class Board {
  private readonly api = inject(TasksApi);
  protected readonly tasks = signal<readonly Task[]>([]);

  constructor() {
    void this.api.list().then((tasks) => this.tasks.set(tasks));
  }

  protected async advance(id: string): Promise<void> {
    const current = this.tasks().find((task) => task.id === id);
    if (!current) {
      return;
    }
    const updated = await this.api.setStatus(id, nextStatus(current.status));
    this.tasks.update((list) => list.map((task) => (task.id === id ? updated : task)));
  }
}
```

**File: `src/libs/tasks/feature-board/src/index.ts`**
```ts
export { Board } from './board';
```

**File: `src/libs/teams/feature-list/src/team-list.ts`**
```ts
import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { Panel } from '@shared/ui';
import { Task, countOpen } from '@tasks/domain';
import { TEAMS } from '@teams/domain';

@Component({
  selector: 'teams-team-list',
  imports: [Panel],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @for (row of rows(); track row.id) {
      <shared-panel [heading]="row.name">
        <p>Open tasks: {{ row.open }}</p>
      </shared-panel>
    }
  `
})
export class TeamList {
  // Bound from the route's resolver (withComponentInputBinding). This slice never calls the tasks API itself.
  readonly tasks = input.required<readonly Task[]>();

  protected readonly rows = computed(() =>
    TEAMS.map((team) => ({
      id: team.id,
      name: team.name,
      open: countOpen(this.tasks().filter((task) => task.teamId === team.id))
    }))
  );
}
```
Look at the comment: the **teams** slice needs task data, but it receives it through an input. It may use the tasks slice's `domain` (types and pure functions) but not its `data-access`. Who supplies the data? The app shell, in the next step. That is the usual pattern: slices stay ignorant of each other and the **composition root** wires them.

**File: `src/libs/teams/feature-list/src/index.ts`**
```ts
export { TeamList } from './team-list';
```

**Break point.** All libraries are written. The shell is next.

### Step 7. The app shell (the composition root)
**File: `src/app/app.ts`**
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

**File: `src/app/app.html`**
```html
<header>
  <h1>Tasks and Teams</h1>
  <nav aria-label="Main">
    <a routerLink="/board" routerLinkActive="active" ariaCurrentWhenActive="page">Board</a>
    <a routerLink="/teams" routerLinkActive="active" ariaCurrentWhenActive="page">Teams</a>
  </nav>
</header>
<main>
  <router-outlet />
</main>
```

**File: `src/app/app.routes.ts`**
```ts
import { inject } from '@angular/core';
import { Routes } from '@angular/router';
import { TasksApi } from '@tasks/data-access';
import { Task } from '@tasks/domain';

const teamTasks = (): Promise<readonly Task[]> => inject(TasksApi).list();

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'board' },
  {
    path: 'board',
    title: 'Board',
    loadComponent: () => import('@tasks/feature-board').then((m) => m.Board)
  },
  {
    path: 'teams',
    title: 'Teams',
    resolve: { tasks: teamTasks },
    loadComponent: () => import('@teams/feature-list').then((m) => m.TeamList)
  }
];
```
`teamTasks` is the glue: the shell is the only place that knows "the team page needs the tasks list". The result is bound to the `tasks` input of `TeamList`. A dynamic `import('@tasks/feature-board')` through an alias still makes a lazy chunk, and the script in Step 9 reads it as an import of that library.

**File: `src/app/app.config.ts`**
```ts
import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { provideTasksData } from '@tasks/data-access';
import { routes } from './app.routes';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes, withComponentInputBinding()),
    provideTasksData()
  ]
};
```

### Step 8. The rules, as data
**File: `tools/boundaries.json`**
```json
{
  "app": { "type": "app", "slice": "app" },
  "libs": {
    "@shared/ui": { "type": "ui", "slice": "shared" },
    "@tasks/domain": { "type": "domain", "slice": "tasks" },
    "@tasks/data-access": { "type": "data-access", "slice": "tasks" },
    "@tasks/ui": { "type": "ui", "slice": "tasks" },
    "@tasks/feature-board": { "type": "feature", "slice": "tasks" },
    "@teams/domain": { "type": "domain", "slice": "teams" },
    "@teams/feature-list": { "type": "feature", "slice": "teams" }
  },
  "typeRules": {
    "app": ["feature", "ui", "data-access", "domain"],
    "feature": ["ui", "data-access", "domain"],
    "ui": ["ui", "domain"],
    "data-access": ["domain"],
    "domain": []
  },
  "sliceRules": {
    "app": ["tasks", "teams", "shared"],
    "tasks": ["shared"],
    "teams": ["tasks", "shared"],
    "shared": []
  },
  "crossSliceTypes": ["domain"]
}
```
Read it as a table of three rules:
1. **Type rule** (`typeRules`): a `feature` may use `ui`, `data-access` and `domain`; a `ui` library may use `ui` and `domain`; `data-access` only `domain`; `domain` nothing. Features never import other features.
2. **Slice rule** (`sliceRules`): `tasks` may use only `shared`; `teams` may use `tasks` and `shared`; `shared` uses nobody. Note that there is **no arrow from tasks to teams**: dependencies between slices go one way, so there is no cycle.
3. **Cross-slice type rule** (`crossSliceTypes`): when a slice uses another (not `shared`) slice, it may only use that slice's `domain`.
The `app` entry is everything outside `src/libs`; it may use all libraries because it is the composition root.

### Step 9. The check
**File: `tools/check-boundaries.mjs`**
```js
// An architecture test without a test framework: read every import, apply tools/boundaries.json.
import { readFileSync, readdirSync } from 'node:fs';
import { dirname, join, relative, resolve, sep } from 'node:path';

const root = process.cwd();
const config = JSON.parse(readFileSync(join(root, 'tools', 'boundaries.json'), 'utf8'));
const srcDir = join(root, 'src');
const libsDir = join(srcDir, 'libs');

function listTypeScript(dir) {
  const found = [];
  for (const entry of readdirSync(dir, { withFileTypes: true })) {
    const full = join(dir, entry.name);
    if (entry.isDirectory()) {
      found.push(...listTypeScript(full));
    } else if (entry.name.endsWith('.ts')) {
      found.push(full);
    }
  }
  return found;
}

// The alias "@tasks/domain" lives in the folder src/libs/tasks/domain.
const libFolders = Object.keys(config.libs).map((alias) => ({
  alias,
  folder: join(libsDir, ...alias.slice(1).split('/'))
}));

function libOf(path) {
  const hit = libFolders.find(({ folder }) => path.startsWith(folder + sep));
  return hit ? hit.alias : 'app';
}

const infoOf = (alias) => (alias === 'app' ? config.app : config.libs[alias]);

function ruleProblem(fromAlias, toAlias) {
  const from = infoOf(fromAlias);
  const to = infoOf(toAlias);
  if (fromAlias === toAlias) {
    return 'a library must not import itself through its alias';
  }
  if (!config.typeRules[from.type].includes(to.type)) {
    return `type "${from.type}" may not depend on type "${to.type}"`;
  }
  if (from.slice !== to.slice) {
    if (!config.sliceRules[from.slice].includes(to.slice)) {
      return `slice "${from.slice}" may not depend on slice "${to.slice}"`;
    }
    if (from.type !== 'app' && to.slice !== 'shared' && !config.crossSliceTypes.includes(to.type)) {
      return `another slice may only use the "${config.crossSliceTypes.join('", "')}" libraries of slice "${to.slice}"`;
    }
  }
  return null;
}

function problemFor(fromAlias, specifier, file) {
  if (specifier.startsWith('.')) {
    const targetAlias = libOf(resolve(dirname(file), specifier));
    return targetAlias === fromAlias ? null : `relative import reaches into ${targetAlias}; import its alias instead`;
  }
  if (config.libs[specifier]) {
    return ruleProblem(fromAlias, specifier);
  }
  const deep = Object.keys(config.libs).find((alias) => specifier.startsWith(`${alias}/`));
  return deep ? `deep import into ${deep}; import the public API (index.ts) only` : null;
}

const importPattern = /(?:import|export)\s[^'"`;]*?from\s*['"]([^'"]+)['"]|import\(\s*['"]([^'"]+)['"]\s*\)/g;
const files = listTypeScript(srcDir);
const violations = [];

for (const file of files) {
  const fromAlias = libOf(file);
  const text = readFileSync(file, 'utf8');
  for (const match of text.matchAll(importPattern)) {
    const specifier = match[1] ?? match[2];
    const problem = problemFor(fromAlias, specifier, file);
    if (problem) {
      violations.push(`${relative(root, file).split(sep).join('/')}: "${specifier}": ${problem}`);
    }
  }
}

if (violations.length > 0) {
  console.error(`${violations.length} boundary violation(s):`);
  for (const line of violations) {
    console.error(`  ${line}`);
  }
  process.exit(1);
}

console.log(`Checked ${files.length} files in ${libFolders.length} libraries: 0 violations.`);
```
How it works, top to bottom:
- `listTypeScript` collects every `.ts` file under `src`.
- `libFolders` turns each alias in the JSON into its folder; `libOf(path)` says which library a path belongs to, or `app` for everything else.
- `importPattern` finds `import ... from '...'`, `export ... from '...'` and dynamic `import('...')`. It is a **regular expression, not a parser**: it can be fooled by an import inside a comment or a string. That is acceptable for a guard rail and one reason large teams use a parser-based tool (Nx's lint rule, or `dependency-cruiser`, see "Going further").
- `problemFor` handles three cases: a relative import that leaves the current library (forbidden: use the alias), an alias import (check the three rules in `ruleProblem`), and a **deep import** such as `@tasks/domain/src/task` (forbidden: only `index.ts` is public). Everything else (`@angular/core`) is an external package and is ignored.
- Exit code 1 makes `npm run build` stop because of `prebuild`.

## Run it
Run in the project folder.
```bash
npm run check:boundaries
```
**Predict first:** how many files and libraries will the script report, and how many violations? (Count the `.ts` files you created under `src`, and the entries in `libs`.)

Expected output (derived by reading the code, not yet run). npm first prints two header lines with the script name, then:
```text
Checked 20 files in 7 libraries: 0 violations.
```
Now build and serve:
```bash
npm run build
npm start
```
`npm run build` runs the check first, then `ng build`. The CLI prints an **Initial chunk files** table and a **Lazy chunk files** table; the board and the team list must appear as lazy chunks (their names and sizes are yours to read, not mine to promise). `npm start` prints a local address, `http://localhost:4200/`. Open it. Expected appearance (described from the code, not seen): the heading "Tasks and Teams", two links "Board" and "Teams", and on `/board` four bordered panels titled "Write the OpenAPI file" (Status: Done), "Seed the database" (In progress), "Build the board" (To do) and "Fix focus after navigation" (Blocked), each with an **Advance** button. Pressing Advance on "Build the board" changes its status to "In progress"; pressing it on the blocked task changes nothing (`nextStatus` returns the same status). On `/teams`: "Platform" with "Open tasks: 1" and "Web" with "Open tasks: 2".

## How it works
1. **A library is a folder plus a public API plus an alias.** Nothing more. The alias in `tsconfig.json` points at `index.ts`, so TypeScript and the bundler cannot see other files through it.
2. **Layers (type)** answer "what kind of code is this": `domain` (pure), `data-access` (I/O), `ui` (presentational), `feature` (a screen that composes the others). The arrows only point inwards towards `domain`.
3. **Slices (vertical cuts)** answer "which product area owns this". The point of a slice is that a developer can change `tasks` without reading `teams`.
4. **The composition root** (`src/app`) is the only place allowed to know everything: it chooses the adapter (`provideTasksData()`), declares the routes and resolves cross-slice data.
5. **The check turns the diagram into a failing build.** Reviews catch violations only when the reviewer remembers the rule.

**Misconception:** "libraries are for sharing code between apps". Sharing is a side effect. The main benefit even in a one-app repository is the **boundary**: a smaller surface to understand, an owner per folder, and build tools that can cache or skip unchanged libraries.

### Why this, not that (ADR 01: how to enforce boundaries)
| Option | For | Against |
|---|---|---|
| Folders, path aliases and a 90-line script (this lesson) | No new tool; you see every line; works in any Angular CLI workspace; runs in seconds | A regular expression, not a parser; no dependency graph, no "affected" builds, no caching; you maintain it |
| Nx with tags and its `enforce-module-boundaries` lint rule | Parser-based; project graph; `affected` commands and computation caching; generators | A second build system to learn and upgrade; config in `nx.json` and `project.json`; its version must match your Angular major |
| Several npm packages in a monorepo (ng-packagr libraries) | Real versioning and publishing; strongest isolation | Slowest feedback loop: build libraries before the app; version skew between packages |
| Only a wiki page and code review | Zero cost | Fails silently; the first rushed Friday breaks it |
**Decision for this course:** option 1 first, option 2 when you can show the measurements below. How the same rules look in Nx (illustration, not part of the project; check the Nx docs for the current rule name and options):
```json
{
  "depConstraints": [
    { "sourceTag": "type:feature", "onlyDependOnLibsWithTags": ["type:ui", "type:data-access", "type:domain"] },
    { "sourceTag": "type:data-access", "onlyDependOnLibsWithTags": ["type:domain"] },
    { "sourceTag": "slice:tasks", "onlyDependOnLibsWithTags": ["slice:tasks", "slice:shared"] }
  ]
}
```

## When not to use this
- A prototype, a throw-away tool or an app with one team and under about a dozen screens. A `features/` folder is enough; seven libraries would be ceremony.
- When the boundaries are not yet known. Cutting slices too early produces wrong slices that are expensive to move. Start with folders, and split when a second team, a second app or a measured build cost asks for it.
- Do not turn **every** component into a library. A library is a unit of ownership, not a folder per file.

## Failure modes to review
| Failure | What it looks like | Guard |
|---|---|---|
| Barrel files that re-export everything | Importing one function pulls a whole library into a lazy chunk; circular imports between barrels | Keep `index.ts` short; export what other libraries need, nothing else |
| A "shared" dumping ground | `shared` grows until everything depends on it and it depends on everything | `shared` may use nobody (see `sliceRules`); review every addition: is it really used by two slices? |
| Circular dependencies between slices | `tasks` imports `teams` and `teams` imports `tasks` | One-way `sliceRules`; the script rejects what the table does not list |
| Deep imports that bypass the API | `@tasks/domain/src/task` works in the editor | The script reports a deep import |
| The adapter leaking into features | A feature injects `InMemoryTasksApi` directly | It is not exported; features only see `TasksApi` |
| Rule drift | New library not added to `boundaries.json` | An unknown alias is treated as external and ignored, so **add the new alias to `tsconfig.json` and `boundaries.json` in the same change** (rung 2 of the exercise) |

## Measurements to take
Do not adopt Nx (or abandon libraries) on feeling. Write down, for your own repository:
1. Time of a cold `npm run build` and of a rebuild after changing one file in `tasks/domain` (the CLI prints the elapsed time).
2. Number of files a typical feature pull request touches, and how many of those are outside its slice (a high number means the slices are cut in the wrong place).
3. Number of boundary violations the check finds the first time you run it on an existing app (this is your debt).
4. How often a pull request is blocked only by a boundary rule, and how often the rule was wrong. Both numbers feed the next ADR.

## Production checklist
- [ ] Every library has exactly one `index.ts`, and every alias in `tsconfig.json` points at it.
- [ ] `tools/boundaries.json` is reviewed like code (CODEOWNERS entry), and every new library is added in the same pull request.
- [ ] The check runs in CI **and** locally (`prebuild`), with the same command.
- [ ] Each library has a named owner (a team or a person), written in the repository.
- [ ] Cross-slice data flows through the composition root or through `domain`, never through another slice's `data-access`.
- [ ] You can name the measurement that would make you adopt Nx.

## Try it
Starter file: `exercise/starter/src/libs/teams/feature-list/src/team-list.ts`. Copy it over the file of the same name in your project, or, without the source pack, replace the content of `src/libs/teams/feature-list/src/team-list.ts` with this text:

**File: `exercise/starter/src/libs/teams/feature-list/src/team-list.ts`**
```ts
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { Panel } from '@shared/ui';
import { TasksApi } from '@tasks/data-access';
import { Task, countOpen } from '@tasks/domain';
import { TEAMS } from '@teams/domain';

@Component({
  selector: 'teams-team-list',
  imports: [Panel],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @for (row of rows(); track row.id) {
      <shared-panel [heading]="row.name">
        <p>Open tasks: {{ row.open }}</p>
      </shared-panel>
    }
  `
})
export class TeamList {
  // TODO 1: run "npm run check:boundaries" and read the violation for the TasksApi import.
  // TODO 2: delete the TasksApi import, the "inject" and "signal" imports, the "api" field, the "tasks" signal and the constructor.
  // TODO 3: add "readonly tasks = input.required<readonly Task[]>();" (and import "input") so the route's resolver can supply the tasks.
  private readonly api = inject(TasksApi);
  protected readonly tasks = signal<readonly Task[]>([]);

  constructor() {
    void this.api.list().then((tasks) => this.tasks.set(tasks));
  }

  protected readonly rows = computed(() =>
    TEAMS.map((team) => ({
      id: team.id,
      name: team.name,
      open: countOpen(this.tasks().filter((task) => task.teamId === team.id))
    }))
  );
}
```

1. **Guided:** the starter breaks the rules on purpose. Run `npm run check:boundaries` and read the message. Follow the three TODO comments to repair the file: the `teams` slice must receive tasks through an input instead of calling `TasksApi`. Predict the exact violation text before you run it.
2. **Change:** add a new library `@teams/ui` (type `ui`, slice `teams`) with a component `TeamBadge` and use it from `TeamList`. Which **three files** must change besides the new library? (Hint: where do aliases and rules live?) Then try importing `@tasks/ui` from `TeamList` and read the message.
3. **Stretch (optional):** write a short ADR: should the `Panel` in `@shared/ui` be allowed to import `STATUS_LABEL` from `@tasks/domain` so it can show a status chip? Decide using `sliceRules`, and say what you would extract instead.

<details><summary>Solution</summary>

Rung 1. Before the fix the script prints (typical wording, derived from the code):
```text
1 boundary violation(s):
  src/libs/teams/feature-list/src/team-list.ts: "@tasks/data-access": another slice may only use the "domain" libraries of slice "tasks"
```
The type rule passes (`feature` may use `data-access`) and the slice rule passes (`teams` may use `tasks`), but the cross-slice rule fails because `data-access` is not in `crossSliceTypes`. The repaired file is `exercise/solution/src/libs/teams/feature-list/src/team-list.ts`:

**File: `exercise/solution/src/libs/teams/feature-list/src/team-list.ts`**
```ts
import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { Panel } from '@shared/ui';
import { Task, countOpen } from '@tasks/domain';
import { TEAMS } from '@teams/domain';

@Component({
  selector: 'teams-team-list',
  imports: [Panel],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @for (row of rows(); track row.id) {
      <shared-panel [heading]="row.name">
        <p>Open tasks: {{ row.open }}</p>
      </shared-panel>
    }
  `
})
export class TeamList {
  // Bound from the route's resolver (withComponentInputBinding). This slice never calls the tasks API itself.
  readonly tasks = input.required<readonly Task[]>();

  protected readonly rows = computed(() =>
    TEAMS.map((team) => ({
      id: team.id,
      name: team.name,
      open: countOpen(this.tasks().filter((task) => task.teamId === team.id))
    }))
  );
}
```
Rung 2. Besides the new folder `src/libs/teams/ui/src` (with `index.ts` and `team-badge.ts`) you change three files: the `paths` entry in `tsconfig.json`, the `libs` entry in `tools/boundaries.json` (`"@teams/ui": { "type": "ui", "slice": "teams" }`), and the importing file. Importing `@tasks/ui` from `TeamList` is reported as `another slice may only use the "domain" libraries of slice "tasks"` (a `feature` may use `ui`, and `teams` may use `tasks`, but `ui` is not a cross-slice type). Rung 3: no: `shared` has an empty list in `sliceRules`, so it cannot know `tasks`. Move the label into the `tasks` slice, or pass the label as an input.

</details>

## Check yourself
1. What makes `@tasks/domain/src/task` a violation even though the file exists? <details><summary>Answer</summary>It is a deep import: only the library's `index.ts` is public API. The script rejects any specifier that starts with an alias plus `/`.</details>
2. Why does the team list receive its tasks through an input instead of injecting `TasksApi`? <details><summary>Answer</summary>`teams` may only use the `domain` of the `tasks` slice. The app shell, as composition root, resolves the data and passes it in.</details>
3. A colleague adds `"@teams/ui"` to `tsconfig.json` but not to `boundaries.json`. What does the script do with imports of it? <details><summary>Answer</summary>It treats the alias as an external package and ignores it, so the new library is unchecked until it is added to the rules.</details>
4. Find the bug: `tasks/data-access` imports `{ Board } from '@tasks/feature-board'`. Which rule reports it? <details><summary>Answer</summary>The type rule: `data-access` may only use `domain` (`type "data-access" may not depend on type "feature"`).</details>
5. Why is `prebuild` better than a README rule? <details><summary>Answer</summary>`npm run build` runs it automatically, so CI and every local build fail on a violation.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| Typical message: `Could not resolve "@tasks/domain"` or `TS2307: Cannot find module '@tasks/domain'` | The alias is missing or misspelled in `tsconfig.json`, or the path points at a missing `index.ts` | Check `paths`; every alias maps to `./src/libs/<slice>/<name>/src/index.ts` |
| The script prints `0 violations` but you broke a rule | The import is inside a comment or a template string the regex cannot judge, or the new library is not in `boundaries.json` | Add the alias to the rules; for dynamic specifiers (computed strings) review by hand |
| `npm run build` fails before Angular starts, with `boundary violation(s)` | `prebuild` found a violation | Read the first line of the report; it names the file, the specifier and the rule |
| `npm.ps1 cannot be loaded because running scripts is disabled` (Windows PowerShell) | Execution policy blocks the npm script wrapper | Use `npm.cmd` instead of `npm`, or change the policy for your user |
| The page is blank and the console shows `NG0201: No provider found for TasksApi` (typical message) | `provideTasksData()` is missing from `app.config.ts` | Add it to `providers` |
| You edit a file but `npm run check:boundaries` says `Cannot find module` for `tools/boundaries.json` (typical message, `ENOENT`) | The terminal is not in the project folder | `cd` to `lesson01` and run again |

## Best practice
Make architecture rules executable: explicit public APIs per library, dependency rules written as data, and a check that fails the build. Source: Angular, Style guide (project structure and "single responsibility") https://angular.dev/style-guide and TypeScript, `paths` mapping https://www.typescriptlang.org/tsconfig#paths . For the Nx variant: Nx, Enforce module boundaries https://nx.dev/features/enforce-module-boundaries

## Going further
- `dependency-cruiser` and Nx's lint rule are parser-based alternatives to the script; compare their reports with this script's on your own repository.
- Capstone link: `capstones/web-angular` uses feature folders and lazy routes (TDD section 8); apply this lesson's rules to it as a review exercise in lesson 10.

## Summary
- You cut an app into slices and typed libraries, each with one public API.
- You wrote the dependency rules as data and enforced them with a build-time check.
- You compared three enforcement options, wrote down the measurements that would change the decision, and listed the failure modes.

## Next lesson
02. Design system and tokens: a shared UI library that other slices consume, with design tokens as CSS custom properties, light and dark themes, and a living gallery page.

<details>
<summary>Files that are repeated unchanged in later lessons (this lesson is their first appearance, so nothing is omitted here)</summary>

Every file of this project was shown above in full. Later lessons reuse `.gitignore`, `tsconfig.app.json`, `src/main.ts` and the structure of `angular.json` and `package.json`, and always show every file they use.

</details>

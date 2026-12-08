---
track: web
level: 301
phase: 2
phase_name: systems
lesson: "07"
title: "Feature slices and boundaries"
time: "Angular track 90 to 110 min (break after Angular step 6); React track 70 to 85 min; following both about 3 hours"
prerequisites: [web-301.05, angular-201.03, angular-201.08, react-201.03, react-201.08]
versions: { node: "26.13.1", npm: "11.20.0", angular: "22.3.0", rxjs: "7.8.2", "typescript (Angular)": "6.0.3", react: "19.3.1", vite: "8.3.8", "typescript (React)": "5.9.3", eslint: "9.39.5", typescript-eslint: "8.74.0" }
verified: 2026-12-07 on Windows 11, Node 26.13.1
source: source/web/301-super-hero-to-legendary/phase-2-systems/07-feature-slices-and-boundaries/
assets: []
---

# 07. Feature slices and boundaries

## What you will be able to do
By the end of this lesson you will be able to:
- split a front-end app into feature slices with one public API each, and explain the layer rules between app, features and shared code
- write the boundary rules down as data or configuration and enforce them with a command that fails the build (a small script in Angular, ESLint in React)
- compare folders, path aliases, a build orchestrator such as Nx, and separate packages, and record the decision as an ADR
- name the failure modes of this approach: barrel files, relative-path escapes, a `shared` folder that grows without limit

## Recap
1. In lesson 03 an `exports` map decided what other packages may import. How is that like a slice's `index.ts`? <details><summary>Answer</summary>Both define the one public surface. Everything else is private and may change without asking anyone.</details>
2. In lesson 05 workspaces gave you packages. What does a package give you that a plain folder does not? <details><summary>Answer</summary>A hard boundary (only what `exports` lists can be imported) plus its own scripts, tests and cache.</details>

## Why it matters
Picture a shop where every employee may walk into every room and rearrange the shelves. It works for three people. With four teams, nobody knows who moved what, and a change in one room breaks another. A front-end app behaves the same way. Every app starts as one tidy `src` folder. After two years and four teams, a "team" screen imports the task service, the task service imports a dialog, and the dialog imports the team screen. No single import is wrong; the damage is that **everything can reach everything**, so a change anywhere can break anywhere, builds cannot be split, and nobody can say who owns what.

A 301 engineer makes the allowed dependencies explicit, small and checkable **before** the tangle exists. Architecture that lives only in a wiki page decays; architecture that fails the build does not. The three ideas are the same in every framework:
- A **slice** is a vertical cut of the product (`tasks`, `teams`). A developer can change `tasks` without reading `teams`.
- A **public API** is the one file (`index.ts`) through which a slice may be used. Everything else in the folder is private.
- The **composition root** (the app shell) is the only place allowed to know every slice. It wires them together.

## What you will build
The same small app in each track, with two feature slices (`tasks` and `teams`), a `shared` layer and a shell that composes them:

| | Angular track | React track |
|---|---|---|
| Project | `slices-workspace` (Angular 22) | `slices-lab` (Vite, React 19) |
| Units | small libraries `src/libs/<slice>/<type>` with aliases such as `@tasks/domain` | folders `src/features/<slice>` with a public `index.ts` |
| The rule check | a 90-line Node script reads every import and checks it against `tools/boundaries.json` | an ESLint configuration generated from a list of feature names (`no-restricted-imports`) |
| It fails | `npm run build` (through `prebuild`) and `npm run check:boundaries` | `npm run lint` |

## Before you start
- Time and tracks: follow **one** track, **Angular** or **React**; the other is there to compare. Do the steps of your track, then continue at "How it works". Each track is complete: its own folder, install, configuration, run and exercise.
- Prerequisite lessons: [Web 301 lesson 05](05-monorepos-build-tooling.md) and the 201 level of the framework you follow: [Angular 201](../../../angular/README.md) lessons 03 and 08 matter most; [React 201](../../../react/README.md) lessons 03 and 08. The package versions are exact teaching versions, not a claim that they are the newest.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/web/301-super-hero-to-legendary/phase-2-systems/07-feature-slices-and-boundaries/` (folders `code/angular` and `code/react`; on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- No `package-lock.json` is supplied: `npm install` creates it (commit it in a real application).

### What to install
Nothing beyond Node, npm, VS Code and a browser, installed once in [Web 101 lesson 01](../../101-zero-to-hero/phase-1-html-and-css/01-first-html-page.md) (Node: [Step 3](../../101-zero-to-hero/phase-1-html-and-css/01-first-html-page.md#step-3-install-nodejs-it-includes-npm)). Windows PowerShell installs: `winget install --id OpenJS.NodeJS.LTS --version 26.13.1 -e` and `winget install --id Microsoft.VisualStudioCode -e`. Every framework tool below is installed **inside your project** by `npm install`; install nothing globally, not even the Angular CLI.

| Tool | Version | Why you need it | Check (terminal) | Expected output |
|---|---|---|---|---|
| Node.js with npm | 26.13.1 / 11.20.0 | Runs npm scripts, the boundary script and the dev servers | `node --version`, `npm --version` | `v26.13.1`, `11.20.0` |
| VS Code | any current release | Editor and built-in terminal | **Help > About** | a version number |
| A browser | current Chrome, Edge or Firefox | Opens the dev server page | its about page ([101 lesson 01, Step 2](../../101-zero-to-hero/phase-1-html-and-css/01-first-html-page.md#step-2-install-or-check-a-browser)) | a version number |
| **Angular track:** Angular CLI, Angular, TypeScript | 22.3.0 / 22.3.0 / 6.0.3 | The framework and its build (installed by Angular step 2) | `npx ng version` after Angular step 2 | a list that contains `22.3.0` |
| **React track:** Vite, React, TypeScript | 8.3.8 / 19.3.1 / 5.9.3 | Dev server, framework, compiler (installed by React step 2) | `npx vite --version` after React step 2 | a line containing `8.3.8` |
| **React track:** ESLint with typescript-eslint | 9.39.5 / 8.74.0 | The boundary check | `npx eslint --version` after React step 2 | a line containing `9.39.5` |

If PowerShell prints `npm.ps1 cannot be loaded`, write `npm.cmd` and `npx.cmd` instead of `npm` and `npx` everywhere (do not change the execution policy).

**Ports.** The Angular dev server uses port **4200**; the React dev server (Vite) uses **5173** and refuses to start on another port (`strictPort: true`). If a port is busy the server prints an error such as `Port 4200 is already in use` (Angular) or `Port 5173 is already in use` (Vite). Find what holds it: Windows PowerShell `Get-NetTCPConnection -LocalPort 5173 | Select-Object OwningProcess` then `Stop-Process -Id <that number>`; macOS and Linux `lsof -i :5173`, then `kill <PID>`. Usually it is an earlier dev server you forgot to stop: stop it with **Ctrl+C** in its terminal.

## Follow the Angular track
Skip this part if you follow React. You will create about 30 small files; most are 5 to 30 lines.

### Angular step 1. Create the folders and open the project
This builds the whole tree once, so every later "create file" step has a place to go. The project lives in `code101/web301/lesson07-angular` inside your home folder (`$HOME`).

**Where: any terminal folder. Shell: Windows PowerShell**
```powershell
$root = "$HOME/code101/web301/lesson07-angular"
New-Item -ItemType Directory -Force -Path "$root/src/app", "$root/tools", "$root/src/libs/shared/ui/src", "$root/src/libs/tasks/domain/src", "$root/src/libs/tasks/data-access/src", "$root/src/libs/tasks/ui/src", "$root/src/libs/tasks/feature-board/src", "$root/src/libs/teams/domain/src", "$root/src/libs/teams/feature-list/src" | Out-Null
Set-Location $root
code .
```

**Where: any terminal folder. Shell: macOS or Linux (bash or zsh)**
```bash
mkdir -p "$HOME/code101/web301/lesson07-angular"/{src/app,tools,src/libs/shared/ui/src,src/libs/tasks/{domain,data-access,ui,feature-board}/src,src/libs/teams/{domain,feature-list}/src}
cd "$HOME/code101/web301/lesson07-angular"
code .
```
Expected result: no output, and VS Code opens on the empty folder (if the `code` command is not found, use **File > Open Folder...** and choose `lesson07-angular`). Open **Terminal > New Terminal** in VS Code: its prompt ends in `lesson07-angular`; use this terminal for every Angular command. If you lose the folder later, run `Set-Location "$HOME/code101/web301/lesson07-angular"` (PowerShell) or `cd "$HOME/code101/web301/lesson07-angular"` (macOS/Linux). Check the tree with `ls src/libs`: it lists `shared`, `tasks` and `teams`. To create a file, click the **New File** icon in the Explorer on the right folder, type the name, paste the content, and save with **Ctrl+S** (macOS: **Cmd+S**). Files whose names start with a dot (`.gitignore`) are shown by VS Code like any other file.

### Angular step 2. The manifest
Create `package.json` in `lesson07-angular` (the folder that holds `src` and `tools`).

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
- Versions are exact (no `^`): a reproducible install is the first line of defence in lesson 13. There is no `zone.js`: Angular 22 is zoneless by default.
- `prebuild` is an npm lifecycle script: npm runs it automatically before `build`. Result: **a boundary violation fails `npm run build`**, so it also fails CI. A rule nobody is forced to obey is a suggestion.
- The CLI is a local dev dependency; you never install it globally.

Install now, in the VS Code terminal, folder `lesson07-angular` (creates `package-lock.json` and `node_modules`):
```bash
npm install --no-audit --no-fund
npx ng version
```
Expected: npm prints a line such as `added N packages` (the number depends on npm); `npx ng version` prints an Angular banner and a package table in which `Angular CLI` and the `@angular/*` packages show `22.3.0`. If `npm.ps1 cannot be loaded because running scripts is disabled` appears, run `npm.cmd install --no-audit --no-fund` instead (and `npm.cmd run ...` below).

### Angular step 3. Workspace configuration
Create these files in `lesson07-angular`: `angular.json`, `tsconfig.json`, `tsconfig.app.json`, `.gitignore`; then `src/index.html`, `src/main.ts`, `src/styles.css` inside `src`.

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
This is the smallest workspace file the application builder needs: one project `tasks-app`, entry `src/main.ts`, global styles, two build configurations. The two `budgets` fail or warn the production build when the initial JavaScript or any component style grows; lesson 09 tightens them with measurements. There is no `assets` entry and no `polyfills`: the page needs neither.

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
`lang="en"` is required for screen readers (lesson 11). `href="data:,"` is an empty icon so the browser does not request a missing `favicon.ico`.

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

### Angular step 4. The domain libraries (no framework, no dependencies)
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
`index.ts` is the **public API**: only names listed here exist for other libraries. `export type` is needed for types because the project uses `isolatedModules`. Anything you leave out of the list (a helper in `task.ts`, say) is private by convention **and** by the script in Angular step 9, which rejects deep imports.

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

### Angular step 5. The data-access library (a port and one adapter)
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

### Angular step 6. The ui and feature libraries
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

### Angular step 7. The app shell (the composition root)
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
`teamTasks` is the glue: the shell is the only place that knows "the team page needs the tasks list". The result is bound to the `tasks` input of `TeamList`. A dynamic `import('@tasks/feature-board')` through an alias still makes a lazy chunk, and the script in Angular step 9 reads it as an import of that library.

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

### Angular step 8. The rules, as data
Create `tools/boundaries.json` (inside the `tools` folder). First the picture of the result.

**Diagram 1: Angular libraries and their allowed imports.** Open [301-07-angular-slices.drawio](../../diagrams/301-07-angular-slices.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it:
- Five horizontal lanes are the library **types** from `typeRules`: app, feature, ui, data-access, domain. Arrows point downwards: a library may import only libraries in a lane below it (ui may also import ui).
- Boxes are the aliases of `tsconfig.json` (`@tasks/feature-board`, `@shared/ui`, ...); the yellow box is the app shell, the only place that knows every slice.
- An arrow `A -> B` means "A imports B's public `index.ts`". Labels say why (`lazy route`, `renders`, `calls port`, `types`, `team names`, `provides adapter`).
- Not drawn: imports of a domain library by a feature (always allowed by `typeRules`). Not allowed anywhere: an arrow from `tasks` to `teams`, or from `@shared/ui` to a slice.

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

### Angular step 9. The check
Create `tools/check-boundaries.mjs` (inside the `tools` folder).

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

### Run it (Angular)
In the VS Code terminal, folder `lesson07-angular`:
```bash
npm run check:boundaries
```
**Predict first:** how many files and libraries will the script report, and how many violations? (Count the `.ts` files you created under `src`, and the entries in `libs`.)

Expected output (typical). npm first prints two header lines with the script name, then:
```text
Checked 20 files in 7 libraries: 0 violations.
```
Now build and serve:
```bash
npm run build
npm start
```
`npm run build` runs the check first, then `ng build`. The CLI prints an **Initial chunk files** table and a **Lazy chunk files** table; the board and the team list must appear as lazy chunks (names and sizes vary: read them from your own output). `npm start` prints a local address, `http://localhost:4200/`; open it in your browser. Expected appearance (described from the code): the heading "Tasks and Teams", two links "Board" and "Teams", and on `/board` four bordered panels titled "Write the OpenAPI file" (Status: Done), "Seed the database" (In progress), "Build the board" (To do) and "Fix focus after navigation" (Blocked), each with an **Advance** button. Pressing Advance on "Build the board" changes its status to "In progress"; pressing it on the blocked task changes nothing (`nextStatus` returns the same status). On `/teams`: "Platform" with "Open tasks: 1" and "Web" with "Open tasks: 2". Stop the server with **Ctrl+C** in its terminal (answer `Y` if the terminal asks to terminate the batch job). If the port is busy, see "Ports" under Before you start.

Break a rule on purpose, to see the guard work: in `src/libs/tasks/feature-board/src/board.ts` add the line `import { TEAMS } from '@teams/domain';` after the first import and run `npm run check:boundaries`. Expected: `1 boundary violation(s):` followed by a line naming `board.ts`, `"@teams/domain"` and `slice "tasks" may not depend on slice "teams"`, and exit code 1 (the build would stop too). Delete the line again and re-run the check: `0 violations`.

## Follow the React track
Skip this part if you follow Angular. The linter is the only check in this track; there are no tests.

### React step 1. Decide the rules first
```mermaid
flowchart TD
    App["App layer: src/App.tsx, src/main.tsx<br/>composes features"] --> Tasks["features/tasks<br/>(public API: index.ts)"]
    App --> Teams["features/teams<br/>(public API: index.ts)"]
    App --> Shared["shared/ui, shared/lib"]
    Tasks --> Shared
    Teams --> Shared
    Tasks -. "forbidden" .-> Teams
    Shared -. "forbidden" .-> Tasks
```
| Rule | Why |
|---|---|
| Layers point down: app, then features, then shared | A change in `shared` can break everything; a change in a feature breaks only the app that composes it |
| A feature is used only through its `index.ts` | Everything else in the folder can be renamed or deleted without asking anyone |
| Features never import each other | Two features that need each other are really one feature, or the app layer must pass data between them |
| Inside a feature use relative imports; across slices use the `@/` alias | The linter can tell "inside" from "outside" by the path form |

**Why this, not that.** Folders by type (`components/`, `hooks/`, `utils/`) put unrelated code side by side and force a change to a feature to touch five folders. Folders by feature keep what changes together close together. The price is a decision for every new file ("is this shared yet?") and an enforcement tool, which is what you build now.

### React step 2. Create the project folder and the package file
The project lives in `code101/web301/lesson07-react` inside your home folder (`$HOME`).

**Where: any terminal folder. Shell: Windows PowerShell**
```powershell
New-Item -ItemType Directory -Force "$HOME/code101/web301/lesson07-react/src/features/tasks", "$HOME/code101/web301/lesson07-react/src/features/teams", "$HOME/code101/web301/lesson07-react/src/shared/ui" | Out-Null
Set-Location "$HOME/code101/web301/lesson07-react"
code .
```
**Where: any terminal folder. Shell: macOS or Linux**
```bash
mkdir -p "$HOME/code101/web301/lesson07-react/src/features/tasks" "$HOME/code101/web301/lesson07-react/src/features/teams" "$HOME/code101/web301/lesson07-react/src/shared/ui"
cd "$HOME/code101/web301/lesson07-react"
code .
```
Expected result: no output, and VS Code opens on the folder (if the `code` command is not found, use **File > Open Folder...** and choose `lesson07-react`). Open **Terminal > New Terminal** in VS Code: its prompt ends in `lesson07-react`; use this terminal for every React command. If you lose the folder later, run the `Set-Location` or `cd` line again. To create a file, click the **New File** icon in the Explorer on the right folder, type the name, paste the content, and save with **Ctrl+S** (macOS: **Cmd+S**).

Create `package.json` directly in `lesson07-react`.

**File: `package.json`**
```json
{
  "name": "slices-lab",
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
    "eslint": "9.39.5",
    "eslint-plugin-react-hooks": "7.1.1",
    "globals": "17.14.0",
    "typescript": "5.9.3",
    "typescript-eslint": "8.74.0",
    "vite": "8.3.8"
  }
}
```
Exact versions (no `^`) make the install repeatable; the lockfile (created by `npm install`) records the transitive packages. ESLint is pinned to the 9.x maintenance line because `eslint-plugin-jsx-a11y` 6.10.2 (lesson 11) declares a peer range that ends at ESLint 9, while `eslint-plugin-react-hooks` 7.1.1 already lists 10. Check each plugin's peer range (`peerDependencies` on its npm page) before you jump to a newer ESLint major.

Install, in the VS Code terminal, folder `lesson07-react`:
```bash
npm install --no-audit --no-fund
npx vite --version
npx eslint --version
```
Expected result: a `node_modules` folder and a `package-lock.json` appear; `vite --version` prints a line containing `8.3.8` and `eslint --version` prints a line containing `9.39.5`. If `npm.ps1 cannot be loaded` appears, use `npm.cmd install --no-audit --no-fund`, `npx.cmd vite --version` and `npx.cmd eslint --version`.

### React step 3. The project configuration
These files are the 201 project skeleton ([React 201 lesson 08](../../../react/README.md) builds the same one), shown here in full. What is new compared with that skeleton: `vite.config.ts` gets the `@` alias, `tsconfig.app.json` gets `paths`, and the folder has `eslint.config.js` and a `lint` script. Create these files in `lesson07-react`: `.gitignore`, `tsconfig.json`, `tsconfig.app.json`, `tsconfig.node.json`, `vite.config.ts`, `index.html`; then `src/main.tsx` and `src/styles.css` inside `src`.

**File: `.gitignore`**
```text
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
`"paths": { "@/*": ["./src/*"] }` tells TypeScript that `@/features/tasks` means `src/features/tasks`. The `@/` form is how code **outside** a slice names a slice.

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

**File: `vite.config.ts`**
```typescript
import { fileURLToPath } from 'node:url';
import react from '@vitejs/plugin-react';
import { defineConfig } from 'vite';

export default defineConfig({
  plugins: [react()],
  resolve: { alias: { '@': fileURLToPath(new URL('./src', import.meta.url)) } },
  server: { host: 'localhost', port: 5173, strictPort: true },
});
```
TypeScript's `paths` only helps the type checker; Vite needs its own `resolve.alias` to find the files at run time. Both must say the same thing.

**File: `index.html`**
```html
<!doctype html>
<html lang="en">
  <head>
    <meta charset="UTF-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>Slices lab</title>
  </head>
  <body>
    <div id="root"></div>
    <script type="module" src="/src/main.tsx"></script>
  </body>
</html>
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

.card {
  border: 1px solid #6b7785;
  border-radius: 0.5rem;
  padding: 0.5rem 1rem;
  margin: 1rem 0;
}

ul {
  list-style: none;
  padding: 0;
}

button,
select,
textarea {
  font: inherit;
}

:focus-visible {
  outline: 3px solid light-dark(#0759aa, #8ec5ff);
  outline-offset: 2px;
}
```

### React step 4. The shared layer
**File: `src/shared/ui/Card.tsx`**
```tsx
import type { ReactNode } from 'react';

type CardProps = { title: string; children: ReactNode };

export function Card({ title, children }: CardProps) {
  return (
    <section className="card">
      <h2>{title}</h2>
      {children}
    </section>
  );
}
```
`Card` knows nothing about tasks or teams. That is what makes it safe to share.

### React step 5. The `teams` slice
**File: `src/features/teams/teams.ts`**
```typescript
export type Team = { id: string; name: string };

export const teams: Team[] = [
  { id: 'platform', name: 'Platform' },
  { id: 'growth', name: 'Growth' },
];
```

**File: `src/features/teams/TeamSwitcher.tsx`**
```tsx
import type { Team } from './teams';

type TeamSwitcherProps = {
  teams: Team[];
  selectedId: string;
  onSelect: (id: string) => void;
};

export function TeamSwitcher({ teams, selectedId, onSelect }: TeamSwitcherProps) {
  return (
    <label>
      Team{' '}
      <select value={selectedId} onChange={(event) => onSelect(event.target.value)}>
        {teams.map((team) => (
          <option key={team.id} value={team.id}>
            {team.name}
          </option>
        ))}
      </select>
    </label>
  );
}
```
The component receives the teams as a prop and reports the choice with `onSelect`; it does not know who is listening. Note the relative import `./teams`: inside a slice you use relative paths.

**File: `src/features/teams/index.ts`**
```typescript
export { TeamSwitcher } from './TeamSwitcher';
export { teams } from './teams';
export type { Team } from './teams';
```
This file is the **public API** of the slice: three names. Everything else in the folder is private.

### React step 6. The `tasks` slice
**Predict before you run:** `TaskList` needs the team name for its heading. Where does the name come from, given that `tasks` may not import `teams`? Write down your answer, then read on.

**File: `src/features/tasks/model.ts`**
```typescript
export type Task = { id: string; teamId: string; title: string; done: boolean };

export const seedTasks: Task[] = [
  { id: 't1', teamId: 'platform', title: 'Upgrade the build image', done: false },
  { id: 't2', teamId: 'platform', title: 'Rotate the signing key', done: true },
  { id: 't3', teamId: 'growth', title: 'Review the sign-up funnel', done: false },
];
```

**File: `src/features/tasks/useTasks.ts`**
```typescript
import { useState } from 'react';
import { seedTasks, type Task } from './model';

export function useTasks(teamId: string) {
  const [tasks, setTasks] = useState<Task[]>(seedTasks);
  const visible = tasks.filter((task) => task.teamId === teamId);

  function toggle(id: string) {
    setTasks((current) =>
      current.map((task) => (task.id === id ? { ...task, done: !task.done } : task)),
    );
  }

  return { visible, toggle };
}
```

**File: `src/features/tasks/TaskList.tsx`**
```tsx
import { useTasks } from './useTasks';

type TaskListProps = { teamId: string; teamName: string };

export function TaskList({ teamId, teamName }: TaskListProps) {
  const { visible, toggle } = useTasks(teamId);

  return (
    <section aria-label={`Tasks of ${teamName}`}>
      <ul>
        {visible.map((task) => (
          <li key={task.id}>
            <label>
              <input type="checkbox" checked={task.done} onChange={() => toggle(task.id)} />{' '}
              {task.title}
            </label>
          </li>
        ))}
      </ul>
      <p>
        {visible.length} tasks for {teamName}
      </p>
    </section>
  );
}
```
The answer to the prediction: the name arrives as the prop `teamName`. The **app layer** knows both slices and passes data from one to the other.

**File: `src/features/tasks/index.ts`**
```typescript
export { TaskList } from './TaskList';
export type { Task } from './model';
```
`seedTasks` and `useTasks` are not exported: no other code can depend on them.

### React step 7. The app layer
**File: `src/App.tsx`**
```tsx
import { useState } from 'react';
import { TaskList } from '@/features/tasks';
import { TeamSwitcher, teams } from '@/features/teams';
import { Card } from '@/shared/ui/Card';

export default function App() {
  const [teamId, setTeamId] = useState('platform');
  const team = teams.find((candidate) => candidate.id === teamId);

  return (
    <main>
      <h1>Slices lab</h1>
      <TeamSwitcher teams={teams} selectedId={teamId} onSelect={setTeamId} />
      <Card title="Tasks">
        <TaskList teamId={teamId} teamName={team?.name ?? 'Unknown team'} />
      </Card>
    </main>
  );
}
```
`App` owns the state that two slices share (the selected team). This is "lifting state up" (101 lesson 12) applied to architecture.

### React step 8. The boundary rules
**File: `eslint.config.js`**
```javascript
import js from '@eslint/js';
import { defineConfig, globalIgnores } from 'eslint/config';
import reactHooks from 'eslint-plugin-react-hooks';
import globals from 'globals';
import tseslint from 'typescript-eslint';

const features = ['tasks', 'teams'];

const deepImport = {
  group: ['@/features/*/*'],
  message: 'Import a feature only through its index.ts. Inside a feature use relative paths.',
};
const noApp = { group: ['@/App'], message: 'Lower layers must not import the app layer.' };

function otherFeatures(name) {
  return features
    .filter((feature) => feature !== name)
    .flatMap((feature) => [`@/features/${feature}`, `@/features/${feature}/*`]);
}

function restrict(...patterns) {
  return { 'no-restricted-imports': ['error', { patterns }] };
}

export default defineConfig([
  globalIgnores(['dist']),
  js.configs.recommended,
  tseslint.configs.recommended,
  reactHooks.configs.flat.recommended,
  {
    files: ['src/**/*.{ts,tsx}'],
    languageOptions: { globals: globals.browser },
    rules: restrict(deepImport),
  },
  {
    files: ['src/shared/**/*.{ts,tsx}'],
    rules: restrict(deepImport, noApp, {
      group: ['@/features', '@/features/*'],
      message: 'Shared code must not depend on features.',
    }),
  },
  ...features.map((name) => ({
    files: [`src/features/${name}/**/*.{ts,tsx}`],
    rules: restrict(deepImport, noApp, {
      group: otherFeatures(name),
      message: 'Features must not import each other. Compose them in src/App.tsx.',
    }),
  })),
]);
```
How to read it, top to bottom:
- `defineConfig`, `globalIgnores`: helpers from `eslint/config` (ESLint 9.22 and later). `globalIgnores(['dist'])` skips build output.
- `js.configs.recommended`, `tseslint.configs.recommended`, `reactHooks.configs.flat.recommended`: the base rule sets for JavaScript, TypeScript and the Rules of Hooks (version 7 of the hooks plugin also includes the React Compiler rules you meet in lesson 09).
- `features`: the one list you edit when you add a slice.
- `deepImport`: `@/features/*/*` matches two path segments after `features`, for example `@/features/tasks/model`. The patterns of `no-restricted-imports` use the same matching style as `.gitignore`.
- `restrict(...)`: builds the rule object. **Important:** a later config block that sets `no-restricted-imports` **replaces** the earlier setting, it does not add to it. That is why every block lists all its patterns.
- The generated blocks: for each feature name, a block that applies to files under `src/features/<name>/` and forbids every other feature.

### React step 9. Run it and lint it
In the VS Code terminal, folder `lesson07-react`:
```powershell
npm run lint
```
Expected output (typical): the two npm echo lines `> slices-lab@1.0.0 lint` and `> eslint src`, then nothing. ESLint prints nothing when it finds no problems, and the exit code is 0 (check: Windows PowerShell `echo $LASTEXITCODE`, macOS and Linux `echo $?` prints `0`).
```powershell
npm run dev
```
Expected result: the terminal prints a local address `http://localhost:5173/`. Open it in a browser (use `localhost`, as in the capstone). You see the heading "Slices lab", a team selector, a "Tasks" card with two checkboxes ("Upgrade the build image" unchecked, "Rotate the signing key" checked) and the text "2 tasks for Platform". Choose "Growth": one checkbox "Review the sign-up funnel" and "1 tasks for Growth" (the lesson keeps the text simple on purpose). Stop the server with **Ctrl+C** in its terminal. If Vite prints `Port 5173 is already in use`, see "Ports" under Before you start.

### React step 10. Break a rule on purpose
Open `src/features/tasks/TaskList.tsx` and add this line after the first import:
```tsx
import { teams } from '@/features/teams';
```
Run `npm run lint` in the VS Code terminal, folder `lesson07-react`. Typical message (typical; the layout and wording come from the ESLint and typescript-eslint documentation):
```text
<project>/src/features/tasks/TaskList.tsx
  2:1   error  '@/features/teams' import is restricted from being used by a pattern. Features must not import each other. Compose them in src/App.tsx.  no-restricted-imports
  2:10  error  'teams' is defined but never used  @typescript-eslint/no-unused-vars

✖ 2 problems (2 errors, 0 warnings)
```
The second line is expected: you imported `teams` and did not use it, so the TypeScript rule complains too. The first line is the boundary rule you care about. Now try `import { seedTasks } from '@/features/tasks/model';` in `src/App.tsx`: you get the `deepImport` text (plus the same unused-variable line). Remove both lines again.

## How it works
Both tracks turn a diagram into a failing command, in three layers of rule:
1. **A unit is a folder plus a public API.** In Angular the alias in `tsconfig.json` points at `index.ts`, so the compiler and the bundler cannot see other files through it. In React the slice is used as `@/features/tasks`, and the linter treats any longer path as a deep import.
2. **Layers (type)** answer "what kind of code is this": `domain` (pure), `data-access` (I/O), `ui` (presentational), `feature` (a screen). The arrows only point towards `domain`. In the React track the layers are simpler: app, then features, then shared.
3. **The check is the rule.** The Angular script reads the imports and applies the rules in `tools/boundaries.json` (type rules, slice rules, cross-slice rules, deep imports). ESLint's `no-restricted-imports` looks at the text of every `import` and matches it against patterns. Neither knows anything about the framework, which makes them fast and dependency-free, and also limits them: **a boundary rule is a guard rail, not a proof.** A relative import such as `../teams/teams` that climbs out of a slice, and a dynamic `import()` built from a variable, can slip past a text-based check.

**Misconception 1:** "libraries are for sharing code between apps". Sharing is a side effect. The main benefit even in a one-app repository is the **boundary**: a smaller surface to understand, an owner per folder, and tools that can cache or skip what did not change.

**Misconception 2:** "a barrel file (`index.ts`) is free". Importing one name from a barrel can pull the whole slice into a module graph (a slower dev server, circular imports) and a bundler can only drop unused exports when the code has no side effects. Keep barrels small, list names explicitly, and keep one per slice, never one for a whole `shared` folder with 60 exports.

### Why this, not that (ADR 07: how to enforce boundaries)
| Option | For | Against |
|---|---|---|
| Folders, aliases and a check you own (the script in the Angular track, `no-restricted-imports` in the React track) | No new tool; you see every line; runs in seconds in any CLI or Vite project | Text-based, not a parser; no dependency graph, no "affected" builds, no cache; you maintain it |
| Nx tags (`enforce-module-boundaries`), `eslint-plugin-boundaries` or dependency-cruiser | Parser-based; also reports cycles; Nx adds a project graph, `affected` commands and caching | Another tool to learn and upgrade; Nx must match your framework major |
| One npm package per slice (workspaces, as in lesson 05) | Hard boundary: only `exports` can be imported; real versioning | Slowest feedback loop; version skew between packages |
| A wiki page and code review | Zero cost | Fails silently; the first rushed Friday breaks it |

**Decision:** option 1 now. Move a slice to option 3 when two teams need separate release schedules; move to option 2 when you can show the measurements below.

## When not to use this
- A prototype, a throw-away tool, or one team with fewer than about 30 components. A single `features/` folder is enough; seven libraries would be ceremony.
- When the boundaries are not yet known. Slices cut too early are wrong guesses that are expensive to move. Start with folders, and split when a second team, a second app or a measured build cost asks for it.
- Do not turn every component into a library. A unit is a unit of ownership, not a folder per file.

## Failure modes to review
| Failure | What it looks like | Guard |
|---|---|---|
| `shared` becomes a junk drawer | Everything nobody can place lands there; it ends up depending on everything | Code enters `shared` only when two slices already use it; `shared` may use no slice |
| Barrel explosion | `index.ts` re-exports `*` from 40 files | Export names explicitly |
| Circular dependencies between slices | `tasks` imports `teams` and `teams` imports `tasks` | One-way slice rules; features are composed in the shell, never imported by each other |
| Relative escape | `../../teams/teams` passes a text-based check | A second tool (dependency-cruiser) or a review habit |
| Deep imports that bypass the API | `@tasks/domain/src/task` works in the editor | The check reports the deep import |
| Rule drift | A new slice or library is not added to the rules, so nothing protects it | Add the new alias or folder to the rules in the same change (rung 2 of the Angular exercise, TODO 1 of the React exercise) |

## Measurements to take
Do not adopt Nx (or abandon slices) on feeling. Write down, for your own repository:
1. Time of a cold build and of a rebuild after one change in a core library.
2. Files a typical feature pull request touches, and how many are outside its slice (a high share means the slices are cut in the wrong place).
3. Violations found the first time you run the check on an existing app: this is your debt.
4. Boundary errors per week in CI. A number trending to zero shows the rule is respected; a number that is always zero may mean nobody turned the rule on for new slices.

## Production checklist
- [ ] Every slice has exactly one public `index.ts`, with explicit names.
- [ ] The rule file (`tools/boundaries.json` or the `features` list in `eslint.config.js`) is reviewed like code and lists every slice.
- [ ] The check runs in CI **and** locally with the same command (`prebuild` or `npm run lint`).
- [ ] Every slice has a named owner, written in the repository.
- [ ] Cross-slice data flows through the composition root or through `domain`, never through another slice's data layer.
- [ ] You can name the measurement that would make you adopt Nx.

## Try it
Do the exercise of your track. Both exercises start from a file that breaks a rule on purpose.

### Try it (Angular)
Work in your `lesson07-angular` project, in the VS Code terminal, folder `lesson07-angular`. Starter file: replace the content of `src/libs/teams/feature-list/src/team-list.ts` with the text below (it is also in the optional source pack at `exercise/starter/angular/src/libs/teams/feature-list/src/team-list.ts`). Expected after the replacement: `npm run check:boundaries` fails.

**File: `exercise/starter/angular/src/libs/teams/feature-list/src/team-list.ts`**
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
The type rule passes (`feature` may use `data-access`) and the slice rule passes (`teams` may use `tasks`), but the cross-slice rule fails because `data-access` is not in `crossSliceTypes`. The repaired file is exactly the `team-list.ts` of Angular step 6: paste that file's content over your starter file (the solution file in the source pack, `exercise/solution/angular/src/libs/teams/feature-list/src/team-list.ts`, is identical). Then `npm run check:boundaries` prints `Checked 20 files in 7 libraries: 0 violations.`

Rung 2. Besides the new folder `src/libs/teams/ui/src` (with `index.ts` and `team-badge.ts`) you change three files: the `paths` entry in `tsconfig.json`, the `libs` entry in `tools/boundaries.json` (`"@teams/ui": { "type": "ui", "slice": "teams" }`), and the importing file. Importing `@tasks/ui` from `TeamList` is reported as `another slice may only use the "domain" libraries of slice "tasks"` (a `feature` may use `ui`, and `teams` may use `tasks`, but `ui` is not a cross-slice type). Rung 3: no: `shared` has an empty list in `sliceRules`, so it cannot know `tasks`. Move the label into the `tasks` slice, or pass the label as an input.

</details>

### Try it (React)
Work in your `lesson07-react` project, in the VS Code terminal, folder `lesson07-react`. Create the folder `src/features/notes` (VS Code: **New Folder** icon in the Explorer on `features`; or `mkdir src/features/notes`).

**Rung 1, guided.** Follow the four `TODO` comments: (1) register `notes`, then run `npm run lint` and read the error; (2) fix `NoteBox` so it receives `teamName` as a prop instead of importing `teams`; (3) export `NoteBox` from the slice's `index.ts`; (4) render it in `App.tsx`. Goal: `npm run lint` prints nothing and the page (`npm run dev`, then http://localhost:5173/) shows a "Notes for Platform" card with a text area and "0 characters". The starter, step by step (the optional source pack has the same files in `exercise/starter`):
1. `eslint.config.js` is React step 8 with one extra comment line above `const features` (`// TODO 1: add 'notes' to this list so the new slice is protected too.`).
2. `src/App.tsx` is React step 7 with one comment added before `</main>`:
```tsx
      <Card title="Tasks">
        <TaskList teamId={teamId} teamName={team?.name ?? 'Unknown team'} />
      </Card>
      {/* TODO 4: render the NoteBox from '@/features/notes' here and pass the team name. */}
    </main>
```
3. The two new files are:

**File: `src/features/notes/NoteBox.tsx`** (starter)
```tsx
import { useState } from 'react';
// TODO 2: once lint rejects this import, receive teamName as a prop (the app layer knows both slices).
import { teams } from '@/features/teams';
import { Card } from '@/shared/ui/Card';

type NoteBoxProps = { teamId: string };

export function NoteBox({ teamId }: NoteBoxProps) {
  const [note, setNote] = useState('');
  const teamName = teams.find((team) => team.id === teamId)?.name ?? 'Unknown team';

  return (
    <Card title={`Notes for ${teamName}`}>
      <label>
        Note <textarea value={note} onChange={(event) => setNote(event.target.value)} rows={3} />
      </label>
      <p>{note.length} characters</p>
    </Card>
  );
}
```

**File: `src/features/notes/index.ts`** (starter)
```typescript
// TODO 3: export NoteBox here. This file is the public API of the notes feature.
export {};
```

**Rung 2, change.** Add a fourth slice `audit` with a component `AuditLog` that shows a list of strings it receives as a prop, and render it from `App.tsx` with a fixed array of three strings of your choice (the done tasks are private to `useTasks`; rung 3 asks how to expose them). Register `audit` in the `features` list first, then try to import `@/features/teams` from `AuditLog` to see the rule fire, remove that line, and keep `npm run lint` clean.

**Rung 3, stretch (no single answer).** The `useTasks` hook keeps its own state, so `App` cannot see the finished tasks. Decide and write two sentences on each: (a) lift the state to `App`, (b) keep the hook and add an `onChange` prop to `TaskList`, (c) a shared store. Which rule of this lesson does (c) put under pressure?

<details><summary>Solution (rung 1)</summary>

**File: `eslint.config.js`** (only this line changes)
```javascript
const features = ['tasks', 'teams', 'notes'];
```

**File: `src/features/notes/NoteBox.tsx`**
```tsx
import { useState } from 'react';
import { Card } from '@/shared/ui/Card';

type NoteBoxProps = { teamName: string };

export function NoteBox({ teamName }: NoteBoxProps) {
  const [note, setNote] = useState('');

  return (
    <Card title={`Notes for ${teamName}`}>
      <label>
        Note <textarea value={note} onChange={(event) => setNote(event.target.value)} rows={3} />
      </label>
      <p>{note.length} characters</p>
    </Card>
  );
}
```

**File: `src/features/notes/index.ts`**
```typescript
export { NoteBox } from './NoteBox';
```

**File: `src/App.tsx`** (rung 1 solution, full file)
```tsx
import { useState } from 'react';
import { NoteBox } from '@/features/notes';
import { TaskList } from '@/features/tasks';
import { TeamSwitcher, teams } from '@/features/teams';
import { Card } from '@/shared/ui/Card';

export default function App() {
  const [teamId, setTeamId] = useState('platform');
  const team = teams.find((candidate) => candidate.id === teamId);
  const teamName = team?.name ?? 'Unknown team';

  return (
    <main>
      <h1>Slices lab</h1>
      <TeamSwitcher teams={teams} selectedId={teamId} onSelect={setTeamId} />
      <Card title="Tasks">
        <TaskList teamId={teamId} teamName={teamName} />
      </Card>
      <NoteBox teamName={teamName} />
    </main>
  );
}
```
The starter's `NoteBox` imported `teams` to find the name; once `notes` is registered that import is exactly the error of React step 10. Passing `teamName` from the app layer removes the dependency. Expected: `npm run lint` prints nothing.
</details>

## Check yourself
1. Why is `@tasks/domain/src/task` (Angular) or `@/features/tasks/model` (React) a violation even though the file exists? <details><summary>Answer</summary>It is a deep import: only the slice's `index.ts` is public API. The Angular script rejects any specifier that starts with an alias plus `/`; the React `deepImport` pattern does the same.</details>
2. Why does the Angular team list receive its tasks through an input instead of injecting `TasksApi`? <details><summary>Answer</summary>`teams` may only use the `domain` of the `tasks` slice. The shell, as composition root, resolves the data and passes it in. The React exercise solves the same problem with a `teamName` prop.</details>
3. React: a block for `src/features/tasks/**` lists only one pattern. What happens to the deep-import rule for those files? <details><summary>Answer</summary>It stops applying, because a later block replaces the whole `no-restricted-imports` setting. Every block must list all its patterns.</details>
4. Angular: a colleague adds `"@teams/ui"` to `tsconfig.json` but not to `boundaries.json`. What does the script do with imports of it? <details><summary>Answer</summary>It treats the alias as an external package and ignores it, so the library is unchecked until it is added to the rules.</details>
5. Name one import that escapes a text-based rule. <details><summary>Answer</summary>A relative path that leaves the slice, such as `../teams/teams`, or a dynamic `import()` with a computed string.</details>

## Common mistakes
Both tracks share one cause behind most of the rows below: the rule file does not know about the new unit.

### Common mistakes (Angular)
| Symptom or error text | Cause | Fix |
|---|---|---|
| Typical message: `Could not resolve "@tasks/domain"` or `TS2307: Cannot find module '@tasks/domain'` | The alias is missing or misspelled in `tsconfig.json`, or the path points at a missing `index.ts` | Check `paths`; every alias maps to `./src/libs/<slice>/<name>/src/index.ts` |
| The script prints `0 violations` but you broke a rule | The import is inside a comment or a template string the regex cannot judge, or the new library is not in `boundaries.json` | Add the alias to the rules; for dynamic specifiers (computed strings) review by hand |
| `npm run build` fails before Angular starts, with `boundary violation(s)` | `prebuild` found a violation | Read the first line of the report; it names the file, the specifier and the rule |
| `npm.ps1 cannot be loaded because running scripts is disabled` (Windows PowerShell) | Execution policy blocks the npm script wrapper | Use `npm.cmd` instead of `npm`, or change the policy for your user |
| The page is blank and the console shows `NG0201: No provider found for TasksApi` (typical message) | `provideTasksData()` is missing from `app.config.ts` | Add it to `providers` |
| You edit a file but `npm run check:boundaries` says `Cannot find module` for `tools/boundaries.json` (typical message, `ENOENT`) | The terminal is not in the project folder | `cd` to `lesson07-angular` and run again |

### Common mistakes (React)
| Symptom or error text | Cause | Fix |
|---|---|---|
| `npm run lint` prints nothing after you added a forbidden import | The new slice is not in `features`, or the file is outside `src` | Add the name to the `features` list; check the path under `src/` |
| Typical message: `Failed to resolve import "@/features/tasks"` from Vite | `resolve.alias` is missing or has a typo | Compare `vite.config.ts` with React step 3 |
| TypeScript reports it cannot find module `@/features/tasks` | `paths` is missing in `tsconfig.app.json` | Add `"paths": { "@/*": ["./src/*"] }` |
| The rule fires inside a slice on `@/features/tasks/model` | You used the alias inside the slice | Use `./model` inside the slice |
| `npm.ps1 cannot be loaded` (Windows) | PowerShell execution policy | Use `npm.cmd`, as in 101 lesson 07 |

## Best practice
Make architecture rules executable: explicit public APIs, dependency rules written as data, and a check that fails the build. Source: Angular, Style guide https://angular.dev/style-guide ; ESLint, `no-restricted-imports` https://eslint.org/docs/latest/rules/no-restricted-imports ; Nx, Enforce module boundaries https://nx.dev/features/enforce-module-boundaries

## Summary
- You cut an app into slices, each with one public API, and wrote the dependency rules as data or configuration.
- You enforced the rules with a check that fails the build and read the message each violation produces.
- You compared four enforcement options, listed the failure modes and the measurements that would change the decision.

## Next lesson
08. Performance budgets and browser internals: measure what the user feels, and put a limit on it in CI.

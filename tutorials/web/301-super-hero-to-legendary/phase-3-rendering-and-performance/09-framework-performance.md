---
track: web
level: 301
phase: 3
phase_name: rendering-and-performance
lesson: "09"
title: "Framework performance: Angular zoneless and defer, React Compiler and transitions"
time: "Angular track 90 to 110 min; React track 75 to 95 min; following both about 3 hours"
prerequisites: [web-301.08, angular-201.08, react-201.08]
versions: { node: "26.13.1", npm: "11.20.0", angular: "22.3.0", "typescript (Angular)": "6.0.3", rxjs: "7.8.2", web-vitals: "6.2.3", react: "19.3.1", vite: "8.3.8", "typescript (React)": "5.9.3", babel-plugin-react-compiler: "1.0.0", "@rolldown/plugin-babel": "0.3.2" }
verified: 2026-12-07 on Windows 11, Node 26.13.1
source: source/web/301-super-hero-to-legendary/phase-3-rendering-and-performance/09-framework-performance/
assets: []
---

# 09. Framework performance: Angular zoneless and defer, React Compiler and transitions


## What you will be able to do
By the end of this lesson you will be able to:
- explain, for your framework, what tells the UI that something changed and how to make an update touch less
- Angular: run an app without Zone.js, defer a heavy block with `@defer`, set production budgets and report Core Web Vitals from real users
- React: turn on React Compiler, predict which components it skips, and use a transition to keep typing fast
- decide with measurements, not with feeling, which optimisation to keep

## Recap
1. In lesson 08 a budget failed a build. What is the difference between a budget and a measurement? <details><summary>Answer</summary>A measurement tells you where you are; a budget is a limit that stops a change from making it worse.</details>
2. Angular 201 lesson 08: which three events refresh an `OnPush` component in a zoneless app? <details><summary>Answer</summary>A signal read in its template changed, an event handler bound in its template ran, or an input changed.</details>
3. React 201 lesson 08: what counts as "the same props" for `memo`? <details><summary>Answer</summary>Each prop is compared with `Object.is`; a new object, array or function on every render counts as a change.</details>

## Why it matters
"The app feels slow" is not a bug report. Performance work without numbers is superstition: you move code around and hope. Think of a restaurant kitchen: it is slow when the cook re-cooks every dish whenever any order changes, or when one huge order blocks the stove while small orders wait. A front-end framework has the same two problems. It may **redo work nobody asked for** (checking or re-rendering components whose data did not change), and it may **do slow work at the wrong moment** (a heavy screen loaded before the user needs it, a long render that blocks typing).

Each framework has its own answer, and you will meet it in your track:

| Problem | Angular | React |
|---|---|---|
| Who says "something changed"? | Without Zone.js, only signals read in a template, template events and inputs | State and props; a new object or function counts as a change |
| Skip work that did not change | `OnPush` and `computed` signals | React Compiler (automatic memoization), `memo` by hand |
| Do heavy work later | `@defer` blocks (lazy chunk with a trigger) | `startTransition` and `useDeferredValue` (keep urgent input fast) |
| Prove it | Build budgets and a field reporter for Core Web Vitals | The React DevTools Profiler, the console and the build output |

**This lesson prints no performance numbers on purpose.** They depend on your machine, browser, network and background load. The build output, the Profiler and your collector give you yours.

## What you will build
| | Angular track | React track |
|---|---|---|
| Project | `perf-lab` (Angular 22) | `compiler-lab` (Vite, React 19) |
| The slow parts | a Dashboard of 2000 tasks with a deferred SVG chart, and a timer that updates a plain field | 2000 artificially slow rows, a click counter unrelated to the list, a switch between urgent update and transition |
| Tooling | tight production budgets, a Vitals reporter (`sendBeacon` to `/telemetry/vitals`), a dev proxy, a 35-line Node collector | two builds of the same source, with and without the compiler, and a rollback switch |
| You observe | the budget fail, the zoneless page, LCP, INP and CLS lines in the collector | a 2 by 2 table of behaviours (compiler on or off, urgent or transition) |

## Before you start
- Follow **one** track, **Angular** or **React**; the other is there to compare. Do the steps of your track, then continue at "How it works".
- Prerequisite lessons: Web 301 lesson 08 (budgets and Web Vitals vocabulary) and the 201 performance lesson of your framework (see the front matter).
- Time: Angular about 90 to 110 minutes, React about 75 to 95 minutes.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/web/301-super-hero-to-legendary/phase-3-rendering-and-performance/09-framework-performance/` (folders `code/angular` and `code/react`; on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- No `package-lock.json` is supplied: `npm install` creates it.

### What to install
Both tracks need the first two rows; the last row only the React track. Node.js install steps per operating system are in Web 101 lesson 01, [section What to install](../../101-zero-to-hero/phase-1-html-and-css/01-first-html-page.md#what-to-install). Angular, React, Vite and TypeScript are installed **inside each project** by `npm install`, never globally; the Angular CLI runs through the project's own `npm` scripts, so you do not install `ng`.

| Tool | Version | Why you need it | Install | Check (expected output) |
|---|---|---|---|---|
| Node.js with npm | Node 26.13.1, npm 11.20.0 | Runs every `npm` command, the Angular CLI, Vite and the collector | Windows: `winget install --id OpenJS.NodeJS.LTS --version 26.13.1 -e`; macOS and Linux: [nodejs.org/en/download/archive/v26.13.1](https://nodejs.org/en/download/archive/v26.13.1) | `node --version` prints `v26.13.1`; `npm --version` prints `11.20.0` |
| Chrome or Edge | a current release | DevTools (Network, Performance, Console) | [google.com/chrome](https://www.google.com/chrome/); Edge is preinstalled on Windows | `chrome://version` or `edge://version` shows a version number |
| React Developer Tools (React track only) | current extension | Shows the "Memo ✨" badge and the Profiler | Chrome or Edge: install from the links on [react.dev/learn/react-developer-tools](https://react.dev/learn/react-developer-tools) | Open DevTools on any React page: **Components** and **Profiler** tabs appear |

Use a terminal inside your editor (VS Code: **Terminal > New Terminal**) or any terminal. Commands are the same on Windows PowerShell, macOS and Linux unless the text gives separate forms. On Windows, if `npm.ps1 cannot be loaded`, write `npm.cmd` and `npx.cmd` instead of `npm` and `npx`.

**Ports used.** Angular: 4200 (dev server) and 4318 (collector). React: 5173 (Vite dev server, `strictPort`, so it fails instead of choosing another port) and 4173 (`vite preview`). If a port is busy, find the process and stop it:
- Windows PowerShell: `netstat -ano | findstr :4200`, then `Stop-Process -Id <PID>` with the last number of the line.
- macOS and Linux: `lsof -i :4200`, then `kill <PID>`.

Stop any server in this lesson with **Ctrl+C** in its terminal. Nothing else keeps running.

## Follow the Angular track
Skip this part if you follow React.

### Angular step 1. Create the folders
Open PowerShell (Windows) or a terminal (macOS/Linux); the folder you start in does not matter, because the commands use full paths.

**Windows PowerShell**
```powershell
$root = "$HOME/code101/web301/lesson09-angular"
New-Item -ItemType Directory -Force -Path "$root/src/app/dashboard", "$root/src/app/data", "$root/src/app/vitals", "$root/src/app/zoneless", "$root/server" | Out-Null
Set-Location $root
```

**macOS/Linux**
```bash
mkdir -p "$HOME/code101/web301/lesson09-angular"/{src/app/{dashboard,data,vitals,zoneless},server}
cd "$HOME/code101/web301/lesson09-angular"
```
Expected result: no output, and the prompt now ends in `lesson09-angular`. Open this folder alone in your editor (VS Code: `code .`, or **File > Open Folder**). Create each file below in the Explorer with **New File**, type the path shown, paste the listing and save with Ctrl+S (macOS Command+S). All later commands run in this folder.

### Angular step 2. Configuration
**File: `package.json`**
```json
{
  "name": "perf-lab",
  "version": "1.0.0",
  "private": true,
  "scripts": {
    "ng": "ng",
    "start": "ng serve --host localhost --port 4200",
    "build": "ng build",
    "build:stats": "ng build --stats-json",
    "collector": "node server/collector.mjs"
  },
  "dependencies": {
    "@angular/common": "22.3.0",
    "@angular/compiler": "22.3.0",
    "@angular/core": "22.3.0",
    "@angular/platform-browser": "22.3.0",
    "@angular/router": "22.3.0",
    "rxjs": "7.8.2",
    "tslib": "2.8.1",
    "web-vitals": "6.2.3"
  },
  "devDependencies": {
    "@angular/build": "22.3.0",
    "@angular/cli": "22.3.0",
    "@angular/compiler-cli": "22.3.0",
    "typescript": "6.0.3"
  }
}
```
`build:stats` adds `--stats-json`, which makes the build write a `stats.json` file in the build's output folder under `dist`; you can drag it onto the esbuild bundle analyzer at https://esbuild.github.io/analyze/ to see what is in each chunk. `web-vitals` is a normal dependency, but the code imports it **dynamically** so it never lands in the initial bundle.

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
          "options": {
            "proxyConfig": "proxy.conf.json"
          },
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
- **There is no `polyfills` entry and no `zone.js` package.** In Angular 21 and later, new apps are zoneless by default; there is nothing to enable. (On Angular 20 you would add `provideZonelessChangeDetection()`.)
- `budgets` are quality gates for the **production** build. `initial` is the size of the code the browser must download before the app can start. `anyComponentStyle` limits one component's CSS. **Treat 300 kB and 500 kB as placeholders**: the right numbers come from your own baseline (Measurements to take, item 1). Budgets are measured on the raw output sizes the build prints, not on compressed transfer sizes.
- `serve.options.proxyConfig` makes the dev server forward some paths to another server (next file), so the browser sees one origin and no CORS configuration is needed.

**File: `proxy.conf.json`**
```json
{
  "/telemetry": {
    "target": "http://localhost:4318",
    "secure": false
  }
}
```
Every request to `/telemetry/...` on port 4200 is forwarded to the collector on 4318. `secure: false` only matters for HTTPS targets; ours is plain HTTP on your own machine. In production the same path would be routed by your reverse proxy or CDN.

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

**File: `src/index.html`**
```html
<!doctype html>
<html lang="en">
<head>
  <meta charset="utf-8">
  <title>Perf lab</title>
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

nav a {
  margin-right: 1rem;
}

nav a.active {
  font-weight: 700;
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
Lists what Git must not commit: installed packages, build output, the Angular cache, local environment files and logs.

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
`angular.json` points at this file (`tsConfig`): it extends `tsconfig.json`, loads no global type packages (`types: []`) and compiles every `.ts` file under `src` except tests.

Now install, in the project folder (all the files above must be saved first):
```bash
npm install --no-audit --no-fund
```
Expected result: after a minute or so a line like `added 300 packages in 40s` (typical; the number varies), a `node_modules` folder and a `package-lock.json`. If you see `ENOENT ... package.json`, your terminal is not in `lesson09-angular`.

### Angular step 3. Shell and routes
**File: `src/main.ts`**
```ts
import { bootstrapApplication } from '@angular/platform-browser';
import { appConfig } from './app/app.config';
import { App } from './app/app';

bootstrapApplication(App, appConfig)
  .then(() => import('./app/vitals/report-vitals'))
  .then((module) => module.reportWebVitals())
  .catch((err) => console.error(err));
```
The reporter starts **after** the app has bootstrapped, from a lazy chunk. Measuring performance must not make performance worse: the library's own README says to load it after the code that users are waiting for.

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
  <nav aria-label="Main">
    <a routerLink="/" routerLinkActive="active" ariaCurrentWhenActive="page" [routerLinkActiveOptions]="{ exact: true }">Dashboard</a>
    <a routerLink="/zoneless" routerLinkActive="active" ariaCurrentWhenActive="page">Zoneless check</a>
  </nav>
</header>
<main>
  <router-outlet />
</main>
```

**File: `src/app/app.routes.ts`**
```ts
import { Routes } from '@angular/router';

export const routes: Routes = [
  {
    path: '',
    title: 'Dashboard',
    loadComponent: () => import('./dashboard/dashboard').then((m) => m.Dashboard)
  },
  {
    path: 'zoneless',
    title: 'Zoneless check',
    loadComponent: () => import('./zoneless/zoneless-demo').then((m) => m.ZonelessDemo)
  }
];
```

**File: `src/app/app.config.ts`**
```ts
import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideRouter } from '@angular/router';
import { routes } from './app.routes';

export const appConfig: ApplicationConfig = {
  providers: [provideBrowserGlobalErrorListeners(), provideRouter(routes)]
};
```

### Angular step 4. The data and the heavy page
**File: `src/app/data/make-tasks.ts`**
```ts
export const STATUSES = ['todo', 'in_progress', 'done', 'blocked'] as const;

export type Status = (typeof STATUSES)[number];

export interface Task {
  readonly id: number;
  readonly title: string;
  readonly status: Status;
}

// Deterministic demo data: the same count always gives the same list.
export function makeTasks(count: number): Task[] {
  return Array.from({ length: count }, (_, index) => ({
    id: index + 1,
    title: `Task ${index + 1}`,
    status: STATUSES[index % STATUSES.length]
  }));
}
```

**File: `src/app/dashboard/status-chart.ts`**
```ts
import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { STATUSES, Status } from '../data/make-tasks';

@Component({
  selector: 'app-status-chart',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <figure>
      <svg viewBox="0 0 320 160" role="img" [attr.aria-label]="summary()">
        @for (bar of bars(); track bar.status) {
          <rect [attr.x]="bar.x" [attr.y]="bar.y" width="60" [attr.height]="bar.height" fill="currentColor" />
          <text [attr.x]="bar.x + 30" y="152" text-anchor="middle" font-size="10" fill="currentColor">{{ bar.status }}</text>
        }
      </svg>
      <figcaption>{{ summary() }}</figcaption>
    </figure>
  `,
  styles: `
    figure {
      margin: 0;
      min-block-size: 12rem;
    }

    svg {
      inline-size: 100%;
      max-inline-size: 24rem;
    }
  `
})
export class StatusChart {
  readonly counts = input.required<Record<Status, number>>();

  protected readonly bars = computed(() => {
    const counts = this.counts();
    const largest = Math.max(...STATUSES.map((status) => counts[status]), 1);
    return STATUSES.map((status, index) => {
      const height = (counts[status] / largest) * 120;
      return { status, x: index * 80 + 10, y: 130 - height, height };
    });
  });

  // The picture is not readable by a screen reader, so the same numbers are also written as text.
  protected readonly summary = computed(() =>
    STATUSES.map((status) => `${status}: ${this.counts()[status]}`).join(', ')
  );
}
```
This stands for "a component that is expensive to load" (a real one would import a charting library). `min-block-size: 12rem` reserves the space; the placeholder in the dashboard reserves the **same** height so that nothing jumps when the chart arrives (a layout shift is exactly what the CLS metric counts).

**File: `src/app/dashboard/dashboard.ts`**
```ts
import { ChangeDetectionStrategy, Component, computed, signal } from '@angular/core';
import { STATUSES, Status, makeTasks } from '../data/make-tasks';
import { StatusChart } from './status-chart';

@Component({
  selector: 'app-dashboard',
  imports: [StatusChart],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './dashboard.html',
  styleUrl: './dashboard.css'
})
export class Dashboard {
  protected readonly statuses = STATUSES;
  protected readonly tasks = signal(makeTasks(2000));
  protected readonly filter = signal<Status | 'all'>('all');

  protected readonly visible = computed(() => {
    const filter = this.filter();
    return filter === 'all' ? this.tasks() : this.tasks().filter((task) => task.status === filter);
  });

  protected readonly counts = computed(() => {
    const counts: Record<Status, number> = { todo: 0, in_progress: 0, done: 0, blocked: 0 };
    for (const task of this.tasks()) {
      counts[task.status] += 1;
    }
    return counts;
  });

  protected select(value: string): void {
    const match = this.statuses.find((status) => status === value);
    this.filter.set(match ?? 'all');
  }
}
```
`visible` and `counts` are `computed`: each runs once per change of its inputs and is cached, not once per change detection pass. `select` takes a `string` and **finds** the matching `Status` instead of casting: the compiler then knows the filter is always valid.

**File: `src/app/dashboard/dashboard.html`**
```html
<h1>Task dashboard</h1>

<label for="status-filter">Show</label>
<select id="status-filter" #statusFilter (change)="select(statusFilter.value)">
  <option value="all">All tasks</option>
  @for (status of statuses; track status) {
    <option [value]="status">{{ status }}</option>
  }
</select>
<p aria-live="polite">Showing {{ visible().length }} of {{ tasks().length }} tasks.</p>

<ul class="task-list">
  @for (task of visible(); track task.id) {
    <li>{{ task.id }}: {{ task.title }} ({{ task.status }})</li>
  }
</ul>

@defer (on viewport; prefetch on idle) {
  <app-status-chart [counts]="counts()" />
} @placeholder (minimum 200ms) {
  <div class="chart-placeholder">The chart loads when this box scrolls into view.</div>
} @loading (minimum 300ms) {
  <div class="chart-placeholder">Loading the chart...</div>
}
```
- `track task.id` lets Angular reuse the existing `<li>` elements when the list changes, instead of destroying and recreating 2000 of them. Without a stable `track` expression the list is rebuilt on every filter change.
- `@defer (on viewport; prefetch on idle)`: render the chart when the placeholder scrolls into view, but **download** its code earlier, when the browser is idle, so the swap is instant. Triggers are separated by semicolons; `prefetch` triggers only download.
- `@placeholder (minimum 200ms)` keeps the placeholder visible at least 200 ms so a fast load does not flicker; `@loading (minimum 300ms)` does the same for the loading state. Both reserve the chart's height (the CSS below).
- The `aria-live="polite"` paragraph tells a screen reader how many tasks match after the filter changes.

**File: `src/app/dashboard/dashboard.css`**
```css
.task-list {
  max-block-size: 20rem;
  overflow: auto;
  margin-block: 1rem;
  padding: 0.5rem 1.5rem;
  border: 1px solid CanvasText;
}

.task-list li {
  content-visibility: auto;
  contain-intrinsic-size: auto 1.5rem;
}

.chart-placeholder {
  display: grid;
  place-items: center;
  min-block-size: 12rem;
  border: 1px dashed CanvasText;
}
```
`content-visibility: auto` lets the browser skip layout and painting work for rows that are scrolled out of view; `contain-intrinsic-size` gives each skipped row an estimated height so the scrollbar stays stable. It is a rendering optimisation, not a Angular one, and it has trade-offs (see "Failure modes").

### Angular step 5. The zoneless check
**File: `src/app/zoneless/zoneless-demo.ts`**
```ts
import { ChangeDetectionStrategy, Component, signal } from '@angular/core';

@Component({
  selector: 'app-zoneless-demo',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1>Zoneless check</h1>
    <p>Plain field: {{ plain }}</p>
    <p>Signal: {{ counter() }}</p>
    <button type="button" (click)="plainLater()">Add 1 to the plain field after half a second</button>
    <button type="button" (click)="increment()">Add 1 to the signal</button>
  `
})
export class ZonelessDemo {
  protected plain = 0;
  protected readonly counter = signal(0);

  // A timer callback tells Angular nothing: without Zone.js nobody asks the view to refresh.
  protected plainLater(): void {
    setTimeout(() => {
      this.plain += 1;
    }, 500);
  }

  protected increment(): void {
    this.counter.update((value) => value + 1);
  }
}
```
This is the bug class that migrating to zoneless creates. The timer changes a **plain field** and nothing tells Angular to refresh the view.

### Angular step 6. The Vitals reporter and the collector
**File: `src/app/vitals/report-vitals.ts`**
```ts
import type { Metric } from 'web-vitals';

const ENDPOINT = '/telemetry/vitals';

// 1 reports every page load. Lower it (for example to 0.1) when volume or cost matters; the dice are rolled once per page load.
export const SAMPLE_RATE = 1;

function send(metric: Metric): void {
  const body = JSON.stringify({
    name: metric.name,
    value: metric.value,
    rating: metric.rating,
    id: metric.id,
    navigationType: metric.navigationType,
    path: location.pathname
  });
  // sendBeacon survives the page being closed; fetch with keepalive is the fallback when the browser refuses the beacon.
  if (!navigator.sendBeacon(ENDPOINT, new Blob([body], { type: 'application/json' }))) {
    void fetch(ENDPOINT, { method: 'POST', body, keepalive: true, headers: { 'Content-Type': 'application/json' } });
  }
}

export async function reportWebVitals(): Promise<void> {
  if (Math.random() >= SAMPLE_RATE) {
    return;
  }
  const { onCLS, onINP, onLCP } = await import('web-vitals');
  onCLS(send);
  onINP(send);
  onLCP(send);
}
```
- `onLCP`, `onINP` and `onCLS` register observers and call `send` with a `Metric` object (`name`, `value`, `rating`, `id`, `navigationType`, ...) when the value is final or when the page is hidden. Some metrics are reported only after the user interacts, switches tabs or leaves the page; INP is not reported at all if the user never interacts.
- `path: location.pathname` sends **only the path**, never the query string or fragment: those can carry search terms, tokens or personal data.
- `sendBeacon` queues a small POST that the browser sends even while the page is unloading; `keepalive: true` gives `fetch` the same property.
- `SAMPLE_RATE` decides whether this page load reports at all. It is the cheapest cost control in a telemetry pipeline.

**File: `server/collector.mjs`**
```js
// A tiny local collector for the lesson: it prints each Core Web Vitals report as one JSON line.
import { createServer } from 'node:http';

const port = 4318;
const maxBytes = 8 * 1024;

const server = createServer((request, response) => {
  if (request.method !== 'POST' || request.url !== '/telemetry/vitals') {
    response.writeHead(404).end();
    return;
  }
  const chunks = [];
  let size = 0;
  request.on('data', (chunk) => {
    size += chunk.length;
    if (size > maxBytes) {
      response.writeHead(413).end();
      request.destroy();
      return;
    }
    chunks.push(chunk);
  });
  request.on('end', () => {
    try {
      const metric = JSON.parse(Buffer.concat(chunks).toString('utf8'));
      // JSON.stringify escapes newlines, so a client cannot forge extra log lines.
      console.log(JSON.stringify({ name: metric.name, value: metric.value, rating: metric.rating, path: metric.path }));
      response.writeHead(204).end();
    } catch {
      response.writeHead(400).end();
    }
  });
});

server.listen(port, 'localhost', () => {
  console.log(`Vitals collector on http://localhost:${port}`);
});
```
A telemetry endpoint is a public, unauthenticated door, so even the toy has three defences: it accepts one method and one path, caps the body at 8 kB (the `413` branch), and never prints raw client text (JSON-escaped, fields chosen by name). A production collector would also validate each field's type and length, rate-limit by client, and reject unknown names.

### Run it (Angular)
**Terminal 1** (folder `lesson09-angular`):
```bash
npm run collector
```
Expected output (typical):
```text
Vitals collector on http://localhost:4318
```
Leave it running. Open **Terminal 2** (in VS Code click the **+** at the top right of the terminal panel; the prompt must end in `lesson09-angular`):
```bash
npm start
```
Expected output: Angular prints a line like `Application bundle generation complete.` and `Local: http://localhost:4200/` (typical wording). Open http://localhost:4200/ in Chrome or Edge. If `npm start` says the port is in use, see "Ports used" in Before you start.

**Predict first** (write the answers down before you try):
1. On **Zoneless check**, you press "Add 1 to the plain field after half a second" three times in quick succession (all three presses within half a second) and wait. What does "Plain field" show? Then you press "Add 1 to the signal" once. What do both lines show?
2. On **Dashboard**, you choose `done` in the select. What does the status line say?

Expected behaviour (derived by reading the code; not seen in a browser):
1. "Plain field: 0" stays at 0 after the three quick presses, because the timer callbacks change a plain field and no signal, event or `markForCheck` tells Angular to refresh. (If you press slowly, a later press runs its click handler, which refreshes the view and shows the earlier timer results: that is why the test says "quick".) After "Add 1 to the signal", the click handler marks the view dirty and the view is refreshed: it shows "Plain field: 3" and "Signal: 1".
2. "Showing 500 of 2000 tasks." (2000 tasks, four statuses assigned round-robin, so 500 each).
3. The page shows a bordered, scrollable list (about 20 rem high) and under it a dashed box "The chart loads when this box scrolls into view." If the box is already in the viewport the chart replaces it after a short delay (at least 200 ms for the placeholder), showing four bars of equal height and the caption `todo: 500, in_progress: 500, done: 500, blocked: 500`.
4. In the collector terminal, after you switch to another tab or close the page, up to three JSON lines appear, for example `{"name":"CLS","value":...,"rating":"good"...,"path":"/"}`. The values and ratings are yours; the names are `CLS`, `INP` (only if you clicked or typed) and `LCP`.

Production build and the budgets:
```bash
npm run build
```
Expected: a successful build with an **Initial chunk files** table, a **Lazy chunk files** table (dashboard, chart, zoneless page and the `web-vitals` reporter appear as separate files; I do not promise names or sizes) and **no warning** only if your initial size stays under 300 kB. If a budget warning appears, that is data, not a failure of the lesson: set your own numbers as described in "Measurements to take", item 1. Stop both terminals with Ctrl+C when you are done.

## Follow the React track
Skip this part if you follow Angular. Tests are not part of this track; the Profiler, the console and the build output are the checks.

### React step 1. What the compiler does, in one picture
You write plain components. The compiler rewrites each one so that every value and every piece of JSX is cached until the inputs that produced it change. From the React documentation, the compiled shape of `function MyApp() { return <div>Hello World</div>; }` is:
```javascript
import { c as _c } from "react/compiler-runtime";
export default function MyApp() {
  const $ = _c(1);
  let t0;
  if ($[0] === Symbol.for("react.memo_cache_sentinel")) {
    t0 = <div>Hello World</div>;
    $[0] = t0;
  } else {
    t0 = $[0];
  }
  return t0;
}
```
`_c(1)` asks React for a cache with one slot; the code computes the JSX once and reuses it. Because React skips a component whose JSX element object is **the same object** as last time, a parent that re-renders for an unrelated reason no longer forces this child to render.

Two rules follow. (1) The compiler only trusts code that follows the Rules of React (pure render, no mutation of props and state, hooks at the top level). When it finds a violation it **skips that component** and leaves it as written; the ESLint rules tell you which ones. (2) It is an optimisation, not a contract: your app must work with and without it (you will test exactly that).

### React step 2. Folders and the package file
Open PowerShell (Windows) or a terminal (macOS/Linux); the starting folder does not matter.

**Windows PowerShell**
```powershell
New-Item -ItemType Directory -Force "$HOME/code101/web301/lesson09-react/src"
Set-Location "$HOME/code101/web301/lesson09-react"
```
**macOS/Linux**
```bash
mkdir -p "$HOME/code101/web301/lesson09-react/src"
cd "$HOME/code101/web301/lesson09-react"
```
Expected result: the prompt ends in `lesson09-react`. Open this folder alone in your editor (VS Code: `code .`) and create every file below there (Explorer **New File**, type the path, paste, save with Ctrl+S or macOS Command+S). All later commands run in this folder.

**File: `package.json`**
```json
{
  "name": "compiler-lab",
  "private": true,
  "version": "1.0.0",
  "type": "module",
  "scripts": {
    "dev": "vite",
    "dev:nocompiler": "vite --mode nocompiler",
    "build": "tsc -b && vite build",
    "build:nocompiler": "tsc -b && vite build --mode nocompiler --outDir dist-nocompiler",
    "lint": "eslint src",
    "preview": "vite preview"
  },
  "dependencies": {
    "react": "19.3.1",
    "react-dom": "19.3.1"
  },
  "devDependencies": {
    "@babel/core": "7.29.16",
    "@eslint/js": "9.39.5",
    "@rolldown/plugin-babel": "0.3.2",
    "@types/babel__core": "7.20.5",
    "@types/node": "26.6.6",
    "@types/react": "19.3.0",
    "@types/react-dom": "19.3.0",
    "@vitejs/plugin-react": "6.3.0",
    "babel-plugin-react-compiler": "1.0.0",
    "eslint": "9.39.5",
    "eslint-plugin-react-hooks": "7.1.1",
    "globals": "17.14.0",
    "typescript": "5.9.3",
    "typescript-eslint": "8.74.0",
    "vite": "8.3.8"
  }
}
```
A Vite **mode** is just a label. `--mode nocompiler` has no built-in meaning; `vite.config.ts` below reads it to leave the compiler out. A build with another mode is still a production build. `--outDir dist-nocompiler` keeps the two outputs apart so you can compare their sizes.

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
This root file compiles nothing itself; it points at the two real configurations below (`tsc -b` builds both).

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
Type-checks the browser code in `src` (`DOM` library, `react-jsx` for JSX, Vite's types); `noEmit` because Vite produces the output, `tsc` only checks.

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
Type-checks only `vite.config.ts`, which runs in Node (`types: ["node", ...]`).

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
The entry point: mounts `App` into `<div id="root">` of `index.html` inside `StrictMode`, and loads the stylesheet you create in React step 5.

Now install, in the project folder (all files above saved):
```bash
npm install --no-audit --no-fund
```
Expected result: after a minute or so a line like `added 250 packages in 30s` (typical; the number varies), a `node_modules` folder and a `package-lock.json`.

**File: `.gitignore`**
```text
node_modules
dist
dist-nocompiler
.env
*.log
*.tsbuildinfo
```

**File: `index.html`**
```html
<!doctype html>
<html lang="en">
  <head>
    <meta charset="UTF-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>Compiler lab</title>
  </head>
  <body>
    <div id="root"></div>
    <script type="module" src="/src/main.tsx"></script>
  </body>
</html>
```

### React step 3. Build configuration and lint
**File: `vite.config.ts`**
```typescript
import babel from '@rolldown/plugin-babel';
import react, { reactCompilerPreset } from '@vitejs/plugin-react';
import { defineConfig } from 'vite';

// `--mode nocompiler` builds the same code without React Compiler, so you can compare.
export default defineConfig(({ mode }) => ({
  plugins: [
    react(),
    ...(mode === 'nocompiler' ? [] : [babel({ presets: [reactCompilerPreset()] })]),
  ],
  server: { host: 'localhost', port: 5173, strictPort: true },
}));
```
`@vitejs/plugin-react` 6 no longer runs Babel itself (it uses a faster transformer). `@rolldown/plugin-babel` runs Babel only where you ask, and `reactCompilerPreset()` is the helper from the React plugin that applies `babel-plugin-react-compiler` to files that look like components or hooks. `reactCompilerPreset({ compilationMode: 'annotation' })` would compile only functions marked with the `"use memo"` directive: the safest way to start in an existing code base (see the rollout plan below).

**File: `eslint.config.js`**
```javascript
import js from '@eslint/js';
import { defineConfig, globalIgnores } from 'eslint/config';
import reactHooks from 'eslint-plugin-react-hooks';
import globals from 'globals';
import tseslint from 'typescript-eslint';

export default defineConfig([
  globalIgnores(['dist', 'dist-nocompiler']),
  js.configs.recommended,
  tseslint.configs.recommended,
  reactHooks.configs.flat.recommended,
  { files: ['src/**/*.{ts,tsx}'], languageOptions: { globals: globals.browser } },
]);
```
`reactHooks.configs.flat.recommended` in version 7 includes the compiler's rules (for example `react-hooks/immutability`, `react-hooks/purity`, `react-hooks/refs`). A component that breaks one of them cannot be optimised: lint shows you where compilation will be skipped.

### React step 4. The slow list
**File: `src/data.ts`**
```typescript
export type Item = { id: number; label: string };

const words = ['alpha', 'bravo', 'charlie', 'delta', 'echo', 'foxtrot', 'golf', 'hotel'];

export function makeItems(count: number): Item[] {
  return Array.from({ length: count }, (_, index) => ({
    id: index + 1,
    label: `${words[index % words.length] ?? 'item'} ${index + 1}`,
  }));
}
```
`makeItems(2000)` gives 250 items per word, labelled for example `alpha 1`, `bravo 2`.

**File: `src/slow.ts`**
```typescript
// Teaching device: makes a row artificially slow. Real cost depends on your computer.
export function burn(milliseconds: number): void {
  const start = performance.now();
  while (performance.now() - start < milliseconds) {
    // wait
  }
}
```
Each row waits 0.2 ms while rendering, so drawing all 2000 rows has a visible cost. This is a **fake** cost chosen to make the effect visible; the lesson never claims a real figure.

**File: `src/ResultList.tsx`**
```tsx
import { useEffect } from 'react';
import type { Item } from './data';
import { burn } from './slow';

type ResultListProps = { items: Item[]; query: string };

function Row({ label }: { label: string }) {
  burn(0.2);
  return <li>{label}</li>;
}

export function ResultList({ items, query }: ResultListProps) {
  const needle = query.trim().toLowerCase();
  const visible = items
    .filter((item) => item.label.toLowerCase().includes(needle))
    .sort((a, b) => a.label.localeCompare(b.label));

  useEffect(() => {
    console.info(`ResultList committed: ${visible.length} rows for "${query}"`);
  });

  return (
    <ul className="results">
      {visible.map((item) => (
        <Row key={item.id} label={item.label} />
      ))}
    </ul>
  );
}
```
There is **no** `memo`, `useMemo` or `useCallback` anywhere in this lesson's source. The `useEffect` has no dependency array on purpose: it runs after every commit of `ResultList`, so a log line means "this component really rendered and was applied". If React skips the component, nothing is logged. `.filter(...)` creates a new array, so calling `.sort` on it does not change the parent's `items`.

### React step 5. The app
**Predict before you run:** you have two builds (compiler on and off) and two update modes (transition and urgent). For each of the four combinations, answer: (a) is typing in the filter box smooth? (b) is clicking the counter smooth? Write a 2 by 2 table, then compare with React step 8.

**File: `src/App.tsx`**
```tsx
import { useState, useTransition, type ChangeEvent } from 'react';
import { makeItems } from './data';
import { ResultList } from './ResultList';

type Mode = 'transition' | 'urgent';

const items = makeItems(2000);

export default function App() {
  const [mode, setMode] = useState<Mode>('transition');
  const [text, setText] = useState('');
  const [query, setQuery] = useState('');
  const [clicks, setClicks] = useState(0);
  const [isPending, startTransition] = useTransition();

  function onChange(event: ChangeEvent<HTMLInputElement>) {
    const next = event.target.value;
    setText(next);
    if (mode === 'urgent') {
      setQuery(next);
    } else {
      startTransition(() => setQuery(next));
    }
  }

  return (
    <main>
      <h1>Compiler lab</h1>
      <fieldset>
        <legend>Update mode for the list</legend>
        <label>
          <input
            type="radio"
            name="mode"
            checked={mode === 'transition'}
            onChange={() => setMode('transition')}
          />{' '}
          Transition (low priority)
        </label>{' '}
        <label>
          <input
            type="radio"
            name="mode"
            checked={mode === 'urgent'}
            onChange={() => setMode('urgent')}
          />{' '}
          Urgent (same priority as typing)
        </label>
      </fieldset>
      <p>
        <label htmlFor="filter">Filter</label> <input id="filter" value={text} onChange={onChange} />
      </p>
      <p>
        <button type="button" onClick={() => setClicks(clicks + 1)}>
          Clicks: {clicks}
        </button>{' '}
        <span>{isPending ? 'Updating the list...' : 'List is up to date'}</span>
      </p>
      <ResultList items={items} query={query} />
    </main>
  );
}
```
The input needs **two** pieces of state. `text` is what the box shows and must update immediately (a controlled input that lags feels broken). `query` drives the slow list; in transition mode it is set inside `startTransition`, which tells React: "this update may be interrupted by more urgent work and can wait". `isPending` is true while that update is waiting. The pending text is deliberately **not** a live region: it would flip on every keystroke and a screen reader would announce each flip (the announcement spam of lesson 11). If the wait mattered to a screen-reader user, announce the outcome once, when it finishes.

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

fieldset {
  margin: 1rem 0;
}

input[type='text'],
#filter {
  font: inherit;
  padding: 0.4rem;
}

button {
  font: inherit;
  padding: 0.4rem 0.8rem;
}

.results {
  max-height: 20rem;
  overflow: auto;
  margin: 1rem 0;
  padding: 0.5rem 1rem 0.5rem 2rem;
  border: 1px solid #6b7785;
  border-radius: 0.5rem;
}

:focus-visible {
  outline: 3px solid light-dark(#0759aa, #8ec5ff);
  outline-offset: 2px;
}
```

### React step 6. Lint, then run with the compiler
In the project folder:
```bash
npm run lint
```
Expected output (typical): the npm echo lines (`> compiler-lab@1.0.0 lint`, `> eslint src`) and nothing else. Any `error` line means a file differs from this lesson.
```bash
npm run dev
```
Expected output: Vite prints `Local: http://localhost:5173/` (typical wording). If it says port 5173 is already in use, see "Ports used" in Before you start. Open `http://localhost:5173/` in Chrome or Edge, then open the browser console (F12, tab **Console**). Expected: the page shows "Compiler lab", the mode switch (transition selected), the Filter box, "Clicks: 0", "List is up to date" and a long list that starts with `alpha 1` (the list is sorted by text). The console shows `ResultList committed: 2000 rows for ""`; in development React's Strict Mode runs effects twice, so you may see that line twice.

Open React DevTools, the **Components** tab: the components compiled by React Compiler show a "Memo ✨" badge (the React documentation describes this as the check that the compiler works). If no component shows it, see Common mistakes.

### React step 7. Run the same code without the compiler
Stop the server with Ctrl+C in its terminal and start the other mode:
```bash
npm run dev:nocompiler
```
Reload the page. Same page; DevTools shows no ✨ badge.

### React step 8. The observations
For each combination, click the counter ten times and type `alpha` letter by letter. Mark the table you predicted:

| Build | Mode | Click the counter | Type in the box |
|---|---|---|---|
| compiler | transition | list is **skipped**: no log line, button reacts immediately | input updates at once; list catches up; "Updating the list..." shows while waiting |
| compiler | urgent | skipped, immediate | every keystroke renders the list in the same pass: typing stutters |
| no compiler | transition | `ResultList committed...` is logged for every click and the click feels slow | each keystroke first re-renders the whole list with the **old** query (nothing is memoized), so typing still stutters |
| no compiler | urgent | slow | slow |

This table is derived by reading the code (it is not a measurement; your machine decides how big "slow" is). In development, Strict Mode renders every component twice to expose impure code, so each `Row` waits twice and everything feels slower than in a production build (`npm run build`, then `npm run preview`, which prints `http://localhost:4173/`). Three things to notice in the console: with the compiler, clicking the counter adds **no** `ResultList committed` line, because the compiler cached `<ResultList items={items} query={query} />` and React reused the previous element. After typing `alpha` and waiting, the last line is `ResultList committed: 250 rows for "alpha"`. In transition mode some intermediate queries may never be logged: React drops renders that were interrupted by newer typing.

**The lesson in one sentence:** a transition only helps if the urgent part is cheap. In the uncompiled build the urgent render of `App` re-renders the slow list anyway; the compiler (or a manual `memo`) is what makes the urgent part cheap.

### React step 9. Compare the production builds
Stop the dev server. In the project folder:
```powershell
npm run build
npm run build:nocompiler
```
Expected result: both end with Vite's list of output files, written to `dist` and `dist-nocompiler`. Compare the two JavaScript sizes printed by Vite (raw and gzip). The compiled build usually contains extra memoization code and the runtime import; whether it is bigger, equal or smaller overall depends on your code, so **write down your own two numbers** (this lesson prints none).

Optional check that the compiler ran: count how often the cache check appears. React's own code contains the string `react.memo_cache_sentinel` (it implements the cache), so a bare "does it match" test cannot tell the builds apart; the compiled components add one occurrence per cached value, so the **count** is much higher in the compiled build. Windows PowerShell:
```powershell
(Select-String -Path dist/assets/*.js -Pattern "react.memo_cache_sentinel" -SimpleMatch -AllMatches | ForEach-Object { $_.Matches.Count } | Measure-Object -Sum).Sum
(Select-String -Path dist-nocompiler/assets/*.js -Pattern "react.memo_cache_sentinel" -SimpleMatch -AllMatches | ForEach-Object { $_.Matches.Count } | Measure-Object -Sum).Sum
```
macOS/Linux:
```bash
grep -o "react.memo_cache_sentinel" dist/assets/*.js | wc -l
grep -o "react.memo_cache_sentinel" dist-nocompiler/assets/*.js | wc -l
```
Expected: the first number is clearly larger than the second (write both down; this lesson prints none). If they are equal, the compiler did not run: check `vite.config.ts` and that you did not build in the `nocompiler` mode twice.

### React step 10. The manual alternative
In the **uncompiled** mode, add `memo` to see the same effect by hand. Edit `src/ResultList.tsx` temporarily, in three places:
1. Replace line 1, `import { useEffect } from 'react';`, with:
```tsx
import { memo, useEffect } from 'react';
```
2. Replace the line `export function ResultList({ items, query }: ResultListProps) {` with:
```tsx
export const ResultList = memo(function ResultList({ items, query }: ResultListProps) {
```
3. Replace the last line of the file, `}` (the one that closes `ResultList`), with:
```tsx
});
```
Save, stop the dev server with Ctrl+C and run `npm run dev:nocompiler`: clicking the counter now logs nothing, like the compiler build. This is what you wrote in 201.08. The compiler does the same for every component without the wrapper, including values inside components that you would have forgotten. Undo the three edits afterwards (the original lines are shown above).

## How it works
**Angular.**
1. **Zoneless.** Zone.js used to patch timers, events and promises and tell Angular "something may have changed, check everything". Without it Angular is told only by signals read in a template, events bound in a template, `markForCheck` (the `async` pipe calls it), `ComponentRef.setInput`, and attaching a dirty view. A value set from a timer, a promise, a WebSocket or a library callback must be written to a **signal**.
2. **`OnPush` and `computed`.** An `OnPush` component is skipped while no notification touched it; a `computed` signal recomputes only when a signal it read changed. In Angular 22 `OnPush` is the default (the old default is called `Eager`); write it explicitly in a library.
3. **`@defer`.** The compiler moves components used only inside the block into a separate chunk and generates the trigger code. The cost is a request waterfall (load, scroll, then fetch); `prefetch on idle` shortens it.

**React.**
1. **The compiler caches per component.** Every expression that depends only on props, state or earlier cached values is stored with a check of its inputs, so React gets the same element back and skips the child. You used to provide that sameness with `memo` and stable props.
2. **Skipped components.** If a component mutates its props, reads a ref while rendering or breaks the rules of hooks, the compiler leaves it alone. Nothing breaks; you just get no benefit. `"use no memo"` as the first statement of a function opts out (write the reason and a ticket).
3. **Transitions.** `startTransition` marks an update as non-urgent: React renders the urgent part (the text box) first and lets the slow part lag. It does not make work faster.

**Both.** **Budgets** fail the build when output grows; they turn "we should keep it small" into a pull request that cannot merge. **Lab versus field:** DevTools, Lighthouse and build tables are **lab** data (controlled, one device, one network). `web-vitals` reports **field** data from real users' devices. Lab data tells you why; field data tells you whether it matters.

**Misconception (React):** "with the compiler I never need `useMemo` or `useCallback` again". They stay as an escape hatch for an expensive calculation in a component the compiler skips, or for a value whose identity an effect or a library depends on.

**Core Web Vitals in one table** (thresholds published by Google at web.dev; assessed at the 75th percentile of page loads, separately for mobile and desktop):

| Metric | Measures | Good | Poor |
|---|---|---|---|
| LCP, Largest Contentful Paint | When the biggest visible element appears | 2.5 s or less | more than 4 s |
| INP, Interaction to Next Paint | How long the page takes to respond to a click, tap or key | 200 ms or less | more than 500 ms |
| CLS, Cumulative Layout Shift | How much visible content jumps | 0.1 or less | more than 0.25 |

**Very long lists.** Lesson 08 compares virtualization with pagination, `content-visibility` and code splitting. Try the cheaper options first (a stable `track` or `key`, pagination), and adopt virtualization only when a measurement shows the DOM size is the problem.

### Why this, not that (ADR 09: where to put the effort)
| Option | For | Against |
|---|---|---|
| Measure first (budgets, field vitals, Profiler), then fix the worst metric | Effort goes where users hurt; changes can be proven | Needs a collector or a profile session and a few weeks of data |
| Split state so less re-renders (colocate state, slices of lesson 07) | Free, no new tool | Needs a design change |
| Automatic memoization (Angular signals plus `OnPush`, React Compiler) | Removes forgotten-memo mistakes; less manual code | A build step to trust; code that breaks the rules is skipped silently |
| `@defer` or a lazy import for everything heavy | Smaller initial bundle | Waterfalls, flicker, harder tests; deferring above-the-fold content can **worsen** LCP |
| Server rendering (lesson 10) | Faster first paint for content pages | A server to run, hydration bugs; no help for slow interactions (INP) |

**Decision:** split state first, then budgets and measurements, then automatic memoization, then deferral for below-the-fold parts, and server rendering when first paint of content pages is the measured problem. Manual memoization stays only with a comment saying what it protects.

## When not to use this
- `@defer` or lazy loading for content above the fold or for the largest element: it delays the LCP element. Defer what the user has to scroll or click to reach.
- A collector in the browser when you already use a real-user monitoring product: add its snippet and keep the budgets.
- The React Compiler on code that breaks the Rules of React on purpose (mutating shared objects, reading mutable globals in render): fix it first. Roll out directory by directory, in annotation mode, or with a runtime flag (the `gating` option), as the React documentation describes.
- A transition to hide slow work you could remove. Use it to keep urgent input fast when the work is unavoidable.
- Micro-optimising a component nobody uses. Measure the interaction that real users perform most.

## Failure modes to review
| Failure | What it looks like | Guard |
|---|---|---|
| Zone-dependent code after the migration (Angular) | Counters, spinners or lists stop updating after a timer, promise or library callback | Write signals; search for `setTimeout`, `setInterval` and `subscribe` that assign plain fields |
| Silent compiler skips (React) | Large components never get the "Memo ✨" badge | Fix the `react-hooks/*` lint findings; track the share of compiled components |
| Hidden dependence on re-rendering (React) | A component only worked because something re-rendered every time | Test with the compiler on and off |
| Layout shift from `@defer` | The page jumps when the chart appears | Reserve the same height in `@placeholder` and `@loading` |
| Stale data in a transition (React) | The list shows the old query for a moment | Show a pending state (`isPending`) |
| A library that needs Zone.js or a stable identity | Third-party widgets stop reacting | Check support before upgrading; wrap the widget and write a signal in its callbacks |
| Budgets too loose or too tight | They never fire, or everyone raises them | Set them from the baseline plus a small margin; raise only with a note |
| Sampling bias and privacy | Only fast devices report; URLs with query strings or user ids are sent | Report on `visibilitychange`, send route patterns only, get consent, set a retention period |
| Beacon storms | Every page load sends several large requests | One small payload per metric, a sample rate, a body limit on the collector |

## Measurements to take
1. **Build:** write down the initial raw size and the lazy chunks from `npm run build` (React: also the gzip size of the main file with and without the compiler, and the build time; median of three runs). Set `maximumWarning` (Angular) to that number plus about 10 percent.
2. **Lab:** in Chrome DevTools open Performance with CPU throttling (for example 4x) and a slow network; record a page load and one interaction. Note LCP, the longest task and the scripting time. Repeat three times and keep the median.
3. **Component work:** Angular DevTools profiler (which components were checked after a filter change) or React DevTools Profiler (commit durations and the components that rendered after ten counter clicks).
4. **Field:** let the collector run for a week and compute the 75th percentile of each metric per route and device class. Compare with the lab numbers.
5. **Before and after:** save the same measurements for every optimisation, and keep a change only if the number you chose improves.

## Production checklist
- [ ] Production budgets exist from a measured baseline and the build fails on error.
- [ ] Angular: no `zone.js` in the build; UI updates from timers, promises and library callbacks write signals; every `@for` has a stable `track`; deferred blocks have placeholders with the final height and never contain the LCP element.
- [ ] React: compiler version pinned, `react-hooks` lint rules are errors in CI, the app was tested with the compiler off (rollback path), manual `memo`, `useMemo` and `useCallback` carry a comment.
- [ ] Field Core Web Vitals are collected with sampling, a size limit and no personal data, and reviewed on a schedule.
- [ ] The three slowest interactions are measured on a mid-range device, not only on a developer machine.
- [ ] A performance regression has an owner and a rollback path.

## Try it
Do the exercise of your track.

### Try it (Angular)
Starter file: `exercise/starter/angular/src/app/dashboard/dashboard.html` in the source folder. Without the source pack, edit your own `src/app/dashboard/dashboard.html` instead: it already contains a `@defer` block after the closing `</ul>`; replace **everything after the closing `</ul>`** with these lines, so that the chart is rendered eagerly (this is what the starter file contains):

**File: `exercise/starter/angular/src/app/dashboard/dashboard.html` (the part after `</ul>`)**
```html
<!-- TODO 1: wrap the chart in a @defer block that loads when it enters the viewport and prefetches when the browser is idle. -->
<!-- TODO 2: add a @placeholder (minimum 200ms) and a @loading (minimum 300ms) block, both with class "chart-placeholder", so the page does not jump when the chart appears. -->
<app-status-chart [counts]="counts()" />
```
Everything up to and including `</ul>` is the same as in Angular step 4. Save, then in the project folder run `npm run build` and read the **Lazy chunk files** table (the guided step below asks you to compare it before and after).
1. **Guided:** the starter renders the chart eagerly. Follow the two TODO comments: wrap it in `@defer (on viewport; prefetch on idle)` with a `@placeholder (minimum 200ms)` and a `@loading (minimum 300ms)` block that both use the class `chart-placeholder`. Predict how the **Lazy chunk files** table changes when you rebuild.
2. **Change:** change the trigger to `on interaction` of a button "Show chart" (a `<button type="button" #show>` above the block, with `@defer (on interaction(show))`). Which Core Web Vital could this help and which user group could it hurt?
3. **Stretch (optional):** write down your own budget numbers from your first measured build, and the experiment you would run to prove that `content-visibility: auto` helps the filter interaction on a slow device.

<details><summary>Solution</summary>

**File: `exercise/solution/angular/src/app/dashboard/dashboard.html`**
The solution is exactly the `dashboard.html` of Angular step 4: after `</ul>` it has the `@defer (on viewport; prefetch on idle)` block with its `@placeholder (minimum 200ms)` and `@loading (minimum 300ms)` blocks.
With the eager starter, the chart's code is part of the dashboard's lazy chunk (it is still lazy because of the route). After the change it moves into its **own** chunk, so you should see one more entry in the lazy table and a smaller dashboard chunk. Rung 2: deferring behind an interaction removes the chart from the page load entirely, which can help LCP and INP of the first visit when the chart is expensive; it hurts users who always need the chart (one extra click and a delay), and users of assistive technology if the trigger button is not labelled clearly.

</details>

### Try it (React)
**Rung 1, guided.** In the project folder, replace `src/ResultList.tsx` with the starter from the source folder (Windows: `Copy-Item <source-folder>\exercise\starter\react\src\ResultList.tsx src\ResultList.tsx -Force`; macOS/Linux: `cp <source-folder>/exercise/starter/react/src/ResultList.tsx src/ResultList.tsx`), or use the no-download edit below. It sorts the parent's array **in place** (`TODO 1`). Run `npm run lint` and read the finding (the rule is one of the compiler rules in `react-hooks`); fix it so the output does not change and lint is clean. Then check in DevTools (`npm run dev`) that `ResultList` has the "Memo ✨" badge again. Goal: no lint errors and a badge.

No download? In React step 4's `ResultList`, replace the `const visible = ...` statement (three lines) by exactly these lines, run lint, then restore the original:
```tsx
  // TODO 1: sort() changes the array it is called on, and `items` belongs to the parent.
  // Run `npm run lint`, read the message, then fix it without changing the output.
  items.sort((a, b) => a.label.localeCompare(b.label));
  const visible = items.filter((item) => item.label.toLowerCase().includes(needle));
```

**Rung 2, change.** Add a second component `Counter` that owns its own click state and starts with the directive `"use no memo"`. In DevTools compare its badge with the other components. Why does a component that owns its own state not need the compiler to avoid re-rendering the list?

**Rung 3, stretch (no single answer).** Write a rollout plan for a 400-component app: which directories first, which metric gates each step, when you stop, and who can switch the compiler off in production. Decide between a build-time rollback and a run-time flag and justify the cost.

<details><summary>Solution (rung 1)</summary>

**File: `src/ResultList.tsx`** (the changed part)
```tsx
  const visible = [...items]
    .sort((a, b) => a.label.localeCompare(b.label))
    .filter((item) => item.label.toLowerCase().includes(needle));
```
`[...items]` makes a **copy**, so `sort` changes the copy and the parent's array stays untouched. Typical lint message for the starter (not yet run): a finding from `react-hooks/immutability` saying that props or hook arguments must not be modified. The compiler skipped `ResultList` while the mutation was there; after the fix it compiles it.
</details>

## Check yourself
1. Angular: why does "Plain field" stay at 0 on the zoneless page until the signal button is pressed? <details><summary>Answer</summary>A timer callback is not a notification Angular listens to without Zone.js; the later click handler marks the view dirty and the refresh then shows the current value.</details>
2. Angular: the chart placeholder is 2rem high and the chart is 12rem high. Which vital suffers? <details><summary>Answer</summary>CLS: content below the chart jumps down when it appears.</details>
3. React: why does clicking the counter log nothing in the compiled build? <details><summary>Answer</summary>The compiler cached the JSX element for `ResultList` with its inputs `items` and `query`; they did not change, so React reuses the element and skips the component.</details>
4. React: what does the compiler do with a component that mutates its props? <details><summary>Answer</summary>It skips that component (leaves it as written); lint shows the reason.</details>
5. Why is "good in Lighthouse" not enough? <details><summary>Answer</summary>Lighthouse is lab data from one device and network; field data shows what real users experience (the 75th percentile).</details>

## Common mistakes

### Common mistakes (Angular)
| Symptom or error text | Cause | Fix |
|---|---|---|
| The page loads but nothing reaches the collector | The collector is not running, or you opened the page before it started; metrics also need the page to be hidden or interacted with | Start `npm run collector` first, then switch tabs or close the page |
| In the browser network tab `/telemetry/vitals` shows 404 (or the Angular index page) | The dev server was started without `proxyConfig`, or `angular.json` was edited while it ran | Stop and restart `npm start` |
| Typical message: `EADDRINUSE: address already in use` when starting the collector | Port 4318 is taken by another process (maybe an earlier collector) | Stop the other process, or change `port` in the script and in `proxy.conf.json` |
| A budget warning on the first production build | The 300 kB placeholder is below your real initial size | Replace it with your baseline plus margin (Measurements to take, item 1) |
| The chart never appears | The placeholder is not in the viewport (the page is tall enough that it never scrolls into view, or the list container was changed) | Scroll the page down to the dashed box |
| Plain field changes only after another click | Expected zoneless behaviour (see the zoneless page) | Make the field a signal |

### Common mistakes (React)
| Symptom or error text | Cause | Fix |
|---|---|---|
| No "Memo ✨" badge on any component | DevTools extension missing, or you are in `dev:nocompiler`, or the preset is not in `vite.config.ts` | Check the three; restart the dev server |
| Typical message: `Cannot find module '@rolldown/plugin-babel'` | `npm install` was skipped or failed | Run `npm install` |
| Typical TypeScript error about missing types for `@babel/core` in `vite.config.ts` | `@types/babel__core` missing | Install it as in `package.json` |
| Typing is still slow in transition mode in the uncompiled build | The urgent render re-renders the slow list | Memoize (compiler or `memo`); see React step 8 |
| The list never updates | You called `setQuery` outside `startTransition` and expected a pending state; or `mode` is stuck | Read `onChange` in React step 5 |
| `npm.ps1 cannot be loaded` (Windows) | Execution policy | Use `npm.cmd` |

## Best practice
Treat performance as a measured budget: set limits from a baseline, enforce them in the build, collect field Core Web Vitals from real users, and change one thing at a time. Source: web.dev, Web Vitals https://web.dev/articles/vitals ; Angular, Zoneless change detection https://angular.dev/guide/zoneless and Deferrable views https://angular.dev/guide/templates/defer ; React documentation, React Compiler: Installation and Incremental Adoption https://react.dev/learn/react-compiler/installation

## Summary
- You found what makes your framework redo work, and removed it with signals and `OnPush` (Angular) or the compiler (React).
- You moved heavy work out of the way with `@defer` or a transition, and saw the cost of each.
- You measured in the lab and (Angular) in the field, and kept only the changes the numbers support.

## Next lesson
10. Server rendering: render pages on the server, choose per route between client, server and prerender, and hydrate without mismatches.

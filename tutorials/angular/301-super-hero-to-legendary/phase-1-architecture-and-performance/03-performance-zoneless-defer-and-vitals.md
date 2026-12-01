---
track: angular
level: 301
phase: 1
phase_name: architecture-and-performance
lesson: "03"
title: "Performance: zoneless, OnPush, @defer, budgets and Core Web Vitals"
time: "90-110 min"
prerequisites: ["angular-301-01", "angular-201-08"]
versions: { node: "26.13.1", angular: "22.3.0", typescript: "6.0.3", rxjs: "7.8.2", web-vitals: "6.2.3" }
verified: not yet run
source: source/angular/301-super-hero-to-legendary/phase-1-architecture-and-performance/03-performance-zoneless-defer-and-vitals/
assets: []
---

# 03. Performance: zoneless, OnPush, @defer, budgets and Core Web Vitals

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
- Explain what zoneless change detection asks of your code, and spot the code that silently stops updating the screen.
- Use `@defer`, `track`, `OnPush`, signals and `content-visibility` to keep both the first load and later updates cheap, and say when each one backfires.
- Set bundle budgets from a measured baseline and read the build output to see which code is initial and which is lazy.
- Measure Core Web Vitals from real users with `web-vitals` and a beacon, and separate lab data from field data.

## Recap
1. From lesson 01: why is a lazily loaded feature library good for the initial bundle, and what must the build output show? <details><summary>Answer</summary>Its code moves out of the initial chunks; the "Lazy chunk files" table lists it.</details>
2. From Angular 201 lesson 08: what three events make an `OnPush` component refresh in a zoneless app? <details><summary>Answer</summary>A signal read in its template changed, an event handler bound in its template ran, or an input changed (also `markForCheck` and the `async` pipe).</details>
3. From Angular 201 lesson 01: what does `computed` cache, and when does it recompute? <details><summary>Answer</summary>Its last result; it recomputes only when a signal it read changed and someone reads it again.</details>

## Why it matters
"The app feels slow" is not a bug report. Performance work without numbers is superstition: you move code around and hope. This lesson builds a small **lab** with the usual suspects (a long list, a heavy component below the fold, a timer that updates plain fields) and a **field** reporter that sends the three Core Web Vitals of real page loads to a collector. You will practise the real discipline: set a budget, make one change, measure again, keep or revert. **This lesson prints no performance numbers on purpose.** They depend on your machine, browser, network and background load; the build output and your collector will give you yours.

## What you will build
`perf-lab`: an Angular 22 app with two lazy routes (a **Dashboard** of 2000 tasks with a deferred SVG chart, and a **Zoneless check** page), tight production budgets, a Vitals reporter that sends `LCP`, `INP` and `CLS` through `navigator.sendBeacon` to `/telemetry/vitals`, a dev-server proxy, and a 35-line Node collector that prints what it receives.

```mermaid
flowchart LR
    B["Browser: Angular app"] -- "web-vitals: onLCP, onINP, onCLS" --> R["report-vitals.ts<br/>sample, sendBeacon"]
    R -- "POST /telemetry/vitals<br/>(same origin)" --> P["ng serve proxy"]
    P --> C["server/collector.mjs<br/>port 4318"]
    C --> L["one JSON line per metric"]
```

## Before you start
- Lessons 01 and 02 finished is helpful but not required (this project is standalone). Node 26.13.1, Angular 22.3.0, TypeScript 6.0.3, RxJS 7.8.2, `web-vitals` 6.2.3 (the version read from the npm registry on 2026-12-01; a teaching version, not a claim that it is the newest).
- Two terminals: one for the collector, one for the dev server.
- Time: 90 to 110 minutes including your own measurements.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/angular/301-super-hero-to-legendary/phase-1-architecture-and-performance/03-performance-zoneless-defer-and-vitals/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- No `package-lock.json` is supplied: `npm install` creates it.
- Use a Chromium-based browser (Chrome or Edge) for the DevTools steps; the `web-vitals` library also works in other current browsers, but some metrics are not available everywhere.

## Steps
### Step 1. Create the folders
**File: `terminal in any folder (Windows PowerShell)`**
```powershell
$root = "$HOME/code101/angular301/lesson03"
New-Item -ItemType Directory -Force -Path "$root/src/app/dashboard", "$root/src/app/data", "$root/src/app/vitals", "$root/src/app/zoneless", "$root/server" | Out-Null
Set-Location $root
```

**File: `terminal in any folder (macOS/Linux)`**
```bash
mkdir -p "$HOME/code101/angular301/lesson03"/{src/app/{dashboard,data,vitals,zoneless},server}
cd "$HOME/code101/angular301/lesson03"
```
Open this folder alone in your editor.

### Step 2. Configuration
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
`build:stats` adds `--stats-json`, which makes the build write a `stats.json` next to the output; you can load it into a bundle analyzer (Step 9). `web-vitals` is a normal dependency, but the code imports it **dynamically** so it never lands in the initial bundle.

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
- `budgets` are quality gates for the **production** build. `initial` is the size of the code the browser must download before the app can start. `anyComponentStyle` limits one component's CSS. **Treat 300 kB and 500 kB as placeholders**: the right numbers come from your own baseline (Step 8). Budgets are measured on the raw output sizes the build prints, not on compressed transfer sizes.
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
`.gitignore` and `tsconfig.app.json` are the same as in lesson 01 (see the closing block). Install:
```bash
npm install --no-audit --no-fund
```

### Step 3. Shell and routes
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

### Step 4. The data and the heavy page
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

### Step 5. The zoneless check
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

### Step 6. The Vitals reporter and the collector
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

## Run it
Terminal 1:
```bash
npm run collector
```
Expected output (derived from the code, not yet run):
```text
Vitals collector on http://localhost:4318
```
Terminal 2:
```bash
npm start
```
Open http://localhost:4200/.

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
Expected: a successful build with an **Initial chunk files** table, a **Lazy chunk files** table (dashboard, chart, zoneless page and the `web-vitals` reporter appear as separate files; I do not promise names or sizes) and **no warning** only if your initial size stays under 300 kB. If a budget warning appears, that is data, not a failure of the lesson: go to Step 8.

## How it works
1. **Zoneless.** Zone.js used to patch timers, events and promises and tell Angular "something may have changed, check everything". Without it Angular is told only by: signals read in a template, events bound in a template, `markForCheck` (the `async` pipe calls it), `ComponentRef.setInput`, and attaching a dirty view. A setter that runs from a timer, a promise, a WebSocket or a third-party callback must write a **signal** (or call `markForCheck`).
2. **`OnPush`.** An `OnPush` component is skipped while none of those notifications touched it. In Angular 22 `OnPush` is the default and the old default is called `Eager`; keep writing it explicitly in a library, where the reader may not know the app's setting.
3. **Signals and `computed`.** The template re-runs only for the signals it read. `visible()` is recomputed once when `filter` changes, not on every pass.
4. **`@defer`.** The compiler moves the components used only inside the block into a separate chunk and generates the trigger code. The downside is the request waterfall: the page must load, scroll, then fetch. `prefetch on idle` shortens it.
5. **Budgets** fail the build when output grows. They turn "we should keep it small" into a pull request that cannot merge.
6. **Lab versus field.** DevTools, Lighthouse and the build tables are **lab** data: controlled, repeatable, one device and network. `web-vitals` reports **field** data: your real users' devices, networks and habits. Lab data tells you why; field data tells you whether it matters.

**Core Web Vitals in one table** (thresholds published by Google at web.dev; assessed at the 75th percentile of page loads, separately for mobile and desktop):
| Metric | Measures | Good | Poor |
|---|---|---|---|
| LCP, Largest Contentful Paint | When the biggest visible element appears | 2.5 s or less | more than 4 s |
| INP, Interaction to Next Paint | How long the page takes to respond to a click, tap or key | 200 ms or less | more than 500 ms |
| CLS, Cumulative Layout Shift | How much visible content jumps | 0.1 or less | more than 0.25 |

### Why this, not that (ADR 03: where to put the effort)
| Option | For | Against |
|---|---|---|
| Measure first (budgets + field vitals), then fix the worst metric | Effort goes where users hurt; changes can be proven | Needs a collector and a dashboard; a few weeks of data |
| `@defer` everything heavy | Smaller initial bundle | Waterfalls, flicker, harder tests; deferring above-the-fold content can **worsen** LCP |
| Server-side rendering (lesson 04) | Faster first paint for content pages | A server to run, hydration bugs; no help for slow interactions (INP) |
| Virtual scrolling (CDK) for long lists | Constant DOM size | Accessibility and find-in-page cost; extra dependency. Try `track` and `content-visibility` first |
**Decision:** budgets and field vitals first; `@defer` for below-the-fold and rarely used parts; SSR when the first-paint metric of content pages is the measured problem.

## When not to use this
- `@defer` for content that is above the fold or is the largest element: it delays the LCP element. Use it for things the user has to scroll or click to reach.
- A collector in the browser when you already use a real-user monitoring product: add its snippet instead and keep the budgets.
- `content-visibility: auto` on elements that must be found by the browser's find-in-page, anchored to, or measured by scripts on load; test it first.
- Micro-optimising a component nobody uses. Measure the interaction that real users perform most.

## Failure modes to review
| Failure | What it looks like | Guard |
|---|---|---|
| Zone-dependent code after the migration | Counters, spinners or lists stop updating after a timer, promise or library callback | Write signals; search for `setTimeout`, `setInterval`, `subscribe` that assign plain fields; use `ChangeDetectorRef.markForCheck` only as a bridge |
| A library that needs Zone.js | Third-party widgets stop reacting | Check its zoneless support before upgrading; wrap it and set a signal in its callbacks |
| Layout shift from `@defer` | The page jumps when the chart appears | Reserve the same height in `@placeholder` and `@loading` |
| `@defer` hides an interaction | The user clicks a button that is not there yet | Use `on interaction` or `on hover` carefully; give a visible placeholder with clear text |
| Budgets too loose | They never fire | Set them from the baseline plus a small margin and lower them as you improve |
| Budgets too tight | Everyone ignores or raises them | Raise only with a note explaining the new feature |
| Sampling bias | Only fast devices report (a slow page never finishes the metric) | Report on `visibilitychange` (the library does) and compare sample counts per device class |
| Privacy | The reporter sends URLs with query strings or user ids | Send the route pattern or path only; get consent where the law requires it; set a retention period |
| Beacon storms | Every page load sends several large requests | One small payload per metric, a sample rate, a body limit on the collector |

## Measurements to take
1. **Build:** from `npm run build`, write down the initial raw size and the list and sizes of lazy chunks. Set `maximumWarning` to that number plus about 10 percent, and `maximumError` to something you would investigate. Re-measure after every dependency upgrade.
2. **Bundle composition:** run `npm run build:stats`, then open the generated `stats.json` in the esbuild bundle analyzer (https://esbuild.github.io/analyze/), which runs in your browser; check what the largest modules are.
3. **Lab:** in Chrome DevTools, open the Performance panel with CPU throttling (for example 4x slowdown) and a slow network profile; record a page load and a filter change. Note LCP, the longest task and the scripting time of the filter interaction. Repeat three times and keep the median.
4. **Interaction cost:** with the Angular DevTools profiler, record choosing a filter and see which components were checked.
5. **Field:** let the collector run for a week of real use and compute the 75th percentile of each metric per route and per device class. Compare with the lab numbers.
6. **Before and after:** for every optimisation, save the same measurements before and after. Keep a change only if the number you chose improves.

## Production checklist
- [ ] Production budgets exist for `initial` and `anyComponentStyle`, derived from a measured baseline, and the build fails on error.
- [ ] No `zone.js` in the build; code that updates the UI from timers, promises or library callbacks writes signals.
- [ ] Every `@for` has a stable `track`; long lists are bounded (pagination, `content-visibility`, or virtual scrolling if measured).
- [ ] Deferred blocks have placeholders with the final height and never contain the LCP element.
- [ ] Field Core Web Vitals are collected with sampling, a size limit and no personal data, and reviewed on a schedule.
- [ ] A performance regression has an owner and a rollback path.

## Try it
Starter file: `exercise/starter/src/app/dashboard/dashboard.html` (copy it over the project file). Without the source pack, replace the final `@defer` block (everything after the closing `</ul>`) of your `dashboard.html` with these lines, so that the chart is rendered eagerly:

**File: `exercise/starter/src/app/dashboard/dashboard.html` (the part after `</ul>`)**
```html
<!-- TODO 1: wrap the chart in a @defer block that loads when it enters the viewport and prefetches when the browser is idle. -->
<!-- TODO 2: add a @placeholder (minimum 200ms) and a @loading (minimum 300ms) block, both with class "chart-placeholder", so the page does not jump when the chart appears. -->
<app-status-chart [counts]="counts()" />
```
Everything up to and including `</ul>` is the same as in Step 4.
1. **Guided:** the starter renders the chart eagerly. Follow the two TODO comments: wrap it in `@defer (on viewport; prefetch on idle)` with a `@placeholder (minimum 200ms)` and a `@loading (minimum 300ms)` block that both use the class `chart-placeholder`. Predict how the **Lazy chunk files** table changes when you rebuild.
2. **Change:** change the trigger to `on interaction` of a button "Show chart" (a `<button type="button" #show>` above the block, with `@defer (on interaction(show))`). Which Core Web Vital could this help and which user group could it hurt?
3. **Stretch (optional):** write down your own budget numbers from your first measured build, and the experiment you would run to prove that `content-visibility: auto` helps the filter interaction on a slow device.

<details><summary>Solution</summary>

**File: `exercise/solution/src/app/dashboard/dashboard.html`**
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
With the eager starter, the chart's code is part of the dashboard's lazy chunk (it is still lazy because of the route). After the change it moves into its **own** chunk, so you should see one more entry in the lazy table and a smaller dashboard chunk. Rung 2: deferring behind an interaction removes the chart from the page load entirely, which can help LCP and INP of the first visit when the chart is expensive; it hurts users who always need the chart (one extra click and a delay), and users of assistive technology if the trigger button is not labelled clearly.

</details>

## Check yourself
1. Why does "Plain field" stay at 0 in the zoneless page until the signal button is pressed? <details><summary>Answer</summary>A timer callback is not a notification Angular listens to without Zone.js; the later click handler marks the view dirty and the refresh then shows the current value.</details>
2. What does `track task.id` save? <details><summary>Answer</summary>It lets Angular match old and new rows by id, so the DOM of unchanged rows is reused instead of destroyed and recreated.</details>
3. Which two timings do `@placeholder (minimum 200ms)` and `@loading (minimum 300ms)` control and why? <details><summary>Answer</summary>The minimum time each state stays visible, so fast loads do not flicker.</details>
4. Find the bug: the chart placeholder is 2rem high and the chart is 12rem high. Which vital suffers? <details><summary>Answer</summary>CLS: content below the chart jumps down when it appears.</details>
5. Why is "good in Lighthouse" not enough? <details><summary>Answer</summary>Lighthouse is lab data from one device and network; the field data shows what real users experience (the 75th percentile).</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| The page loads but nothing reaches the collector | The collector is not running, or you opened the page before it started; metrics also need the page to be hidden or interacted with | Start `npm run collector` first, then switch tabs or close the page |
| In the browser network tab `/telemetry/vitals` shows 404 (or the Angular index page) | The dev server was started without `proxyConfig`, or `angular.json` was edited while it ran | Stop and restart `npm start` |
| Typical message: `EADDRINUSE: address already in use` when starting the collector | Port 4318 is taken by another process (maybe an earlier collector) | Stop the other process, or change `port` in the script and in `proxy.conf.json` |
| A budget warning on the first production build | The 300 kB placeholder is below your real initial size | Replace it with your baseline plus margin (Measurements, step 1) |
| The chart never appears | The placeholder is not in the viewport (the page is tall enough that it never scrolls into view, or the list container was changed) | Scroll the page down to the dashed box |
| Plain field changes only after another click | Expected zoneless behaviour (see the zoneless page) | Make the field a signal |

## Best practice
Treat performance as a measured budget: set limits from a baseline, enforce them in the build, collect field Core Web Vitals from real users, and change one thing at a time. Source: web.dev, Web Vitals https://web.dev/articles/vitals and Angular, Zoneless change detection https://angular.dev/guide/zoneless , Deferrable views https://angular.dev/guide/templates/defer

## Going further
- Angular, Performance best practices: https://angular.dev/best-practices/runtime-performance
- `web-vitals` attribution build (explains *why* a metric was bad): https://github.com/GoogleChrome/web-vitals#attribution
- Lesson 07 sends errors and traces with the same beacon pattern; lesson 04 improves LCP for content pages with server rendering.

## Summary
- You found the code that zoneless change detection leaves behind and fixed the pattern with signals.
- You deferred a heavy component without causing a layout shift, kept a long list cheap with `track` and `content-visibility`, and set budgets that fail the build.
- You collected Core Web Vitals from real page loads with a sampled, size-limited beacon, and separated lab from field data.

## Next lesson
04. SSR, hydration and render modes: server-render pages, choose per route between client, server and prerender, and hydrate parts of the page incrementally.

<details>
<summary>Files that are the same as in lesson 01 (listed so this page is complete)</summary>

**File: `.gitignore`**
```
node_modules/
dist/
.angular/
.env
*.log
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

</details>

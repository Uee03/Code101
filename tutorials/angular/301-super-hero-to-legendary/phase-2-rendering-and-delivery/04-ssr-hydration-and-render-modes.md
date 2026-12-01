---
track: angular
level: 301
phase: 2
phase_name: rendering-and-delivery
lesson: "04"
title: "SSR, hydration, incremental hydration and render modes"
time: "100-120 min (two sittings, break after Step 6)"
prerequisites: ["angular-301-03", "angular-201-08"]
versions: { node: "26.13.1", angular: "22.3.0", typescript: "6.0.3", rxjs: "7.8.2", ssr: "22.3.0", express: "5.3.0" }
verified: not yet run
source: source/angular/301-super-hero-to-legendary/phase-2-rendering-and-delivery/04-ssr-hydration-and-render-modes/
assets: []
---

# 04. SSR, hydration, incremental hydration and render modes

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
- Choose, per route, between client rendering, server rendering and build-time prerendering, and justify the choice.
- Explain what hydration does, what breaks it, and which code must be browser-only (`afterNextRender`).
- Use incremental hydration (`@defer (hydrate on ...)`) so a part of the page stays dehydrated until the user needs it.
- Review an SSR setup for the failures that only appear in production: state shared between requests, host header attacks, caching of personal pages.

## Recap
1. From lesson 03: which Core Web Vital does server rendering mostly improve, and which one does it not help? <details><summary>Answer</summary>LCP (first content arrives as HTML); it does not fix slow interactions (INP), which are about JavaScript running in the browser.</details>
2. From Angular 201 lesson 08: how does a resolver result reach a routed component? <details><summary>Answer</summary>`withComponentInputBinding()` binds it to the input with the same name as the `resolve` key.</details>
3. From lesson 03: why must a deferred placeholder have the same height as the real content? <details><summary>Answer</summary>Otherwise the page jumps when the content arrives: a layout shift (CLS).</details>

## Why it matters
A client-rendered app sends an empty `<app-root>` and a bundle; the user sees nothing useful until the JavaScript has downloaded, run and fetched data. Server-side rendering (SSR) sends real HTML, so content appears earlier, search crawlers and link previews see it, and slow phones do less work before first paint. The price is a server to run, a second environment where your code executes (no `window`, no `localStorage`), and a new class of bugs: pages that flash, double-fetch, mismatch, leak data between users or get cached when they must not be. **Prerendering** (SSG) moves the work to build time for pages that are identical for everyone. A 301 engineer picks the cheapest rendering per route, not one mode for the whole app.

## What you will build
`ssr-lab`: an Angular 22 app with a Node (Express 5) server that serves a small JSON API and the app. Five routes, each with a deliberate render mode:

| Route | Mode | Why |
|---|---|---|
| `/` | Prerender | identical for everyone, built once |
| `/tasks` | Server | fresh data on every request |
| `/tasks/:id` | Server | fresh data; a comments block that **hydrates only on interaction** |
| `/settings` | Client | personal, reads `localStorage` |
| anything else | Server | the router redirects it to `/` with a real HTTP redirect |

```mermaid
sequenceDiagram
    autonumber
    participant B as Browser
    participant S as Express + Angular SSR
    participant A as /api/tasks
    B->>S: GET /tasks
    S->>A: resolver calls GET /api/tasks
    A-->>S: JSON
    S-->>B: HTML with the list + serialized HTTP response (transfer cache)
    B->>B: download JavaScript
    B->>B: hydrate: attach listeners to the existing DOM, reuse cached HTTP response
    Note over B: @defer (hydrate on interaction): comments stay dehydrated until a click or key press
```

## Before you start
- Lessons 01 to 03 finished is helpful. Node 26.13.1, Angular and CLI 22.3.0, `@angular/ssr` 22.3.0, `@angular/platform-server` 22.3.0, Express 5.3.0, `@types/express` 5.0.6, `@types/node` 26.6.11, TypeScript 6.0.3 (teaching versions read from the npm registry on 2026-12-01).
- Time: 100 to 120 minutes in two sittings; break after Step 6.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/angular/301-super-hero-to-legendary/phase-2-rendering-and-delivery/04-ssr-hydration-and-render-modes/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- No `package-lock.json` is supplied: `npm install` creates it.
- You need `curl` for the checks: macOS/Linux have it; Windows 10 and 11 have `curl.exe` (type `curl.exe`, because plain `curl` in Windows PowerShell is an alias of another command).

## Steps
### Step 1. Create the folders
**File: `terminal in any folder (Windows PowerShell)`**
```powershell
$root = "$HOME/code101/angular301/lesson04"
New-Item -ItemType Directory -Force -Path "$root/src/app/home", "$root/src/app/tasks", "$root/src/app/settings" | Out-Null
Set-Location $root
```

**File: `terminal in any folder (macOS/Linux)`**
```bash
mkdir -p "$HOME/code101/angular301/lesson04"/src/app/{home,tasks,settings}
cd "$HOME/code101/angular301/lesson04"
```

### Step 2. Configuration
**File: `package.json`**
```json
{
  "name": "ssr-lab",
  "version": "1.0.0",
  "private": true,
  "scripts": {
    "ng": "ng",
    "start": "ng serve --host localhost --port 4200",
    "build": "ng build",
    "serve:ssr": "node dist/tasks-app/server/server.mjs"
  },
  "dependencies": {
    "@angular/common": "22.3.0",
    "@angular/compiler": "22.3.0",
    "@angular/core": "22.3.0",
    "@angular/platform-browser": "22.3.0",
    "@angular/platform-server": "22.3.0",
    "@angular/router": "22.3.0",
    "@angular/ssr": "22.3.0",
    "express": "5.3.0",
    "rxjs": "7.8.2",
    "tslib": "2.8.1"
  },
  "devDependencies": {
    "@angular/build": "22.3.0",
    "@angular/cli": "22.3.0",
    "@angular/compiler-cli": "22.3.0",
    "@types/express": "5.0.6",
    "@types/node": "26.6.11",
    "typescript": "6.0.3"
  }
}
```
New compared with lesson 03: `@angular/platform-server` (the renderer), `@angular/ssr` (server routes and the Node engine), `express` and its types, `@types/node` (the server file uses Node APIs). `serve:ssr` runs the built server; the path `dist/tasks-app/server/server.mjs` is where the application builder writes the server bundle for a project named `tasks-app`.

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
            "server": "src/main.server.ts",
            "outputMode": "server",
            "ssr": {
              "entry": "src/server.ts"
            },
            "security": {
              "allowedHosts": [
                "localhost"
              ]
            },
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
The four new options: `server` is the entry that renders the app on the server (`main.server.ts`); `outputMode: "server"` produces a server bundle (instead of only static files); `ssr.entry` is the Express server file; `security.allowedHosts` lists the host names the SSR engine accepts. A request whose `Host` header (or `X-Forwarded-Host`) is not in the list is rejected by the engine, which answers `400 Bad Request` and logs an error: otherwise an attacker could make your server build absolute URLs (links, redirects, cached HTML, server-side requests) from a header they control (host header injection and server-side request forgery). By default the engine also ignores the `Forwarded` and `X-Forwarded-*` headers; behind a trusted reverse proxy you opt in with `trustProxyHeaders` (see the checklist). **Add your real domain names before you deploy**; `localhost` is for this lesson.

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
    "types": ["node"]
  },
  "include": [
    "src/**/*.ts"
  ],
  "exclude": [
    "src/**/*.spec.ts"
  ]
}
```
The only change from lesson 01 is `"types": ["node"]`: the server file uses `node:path` and `process`.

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
  <title>SSR lab</title>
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
Install:
```bash
npm install --no-audit --no-fund
```

### Step 3. The two entry points and the server
**File: `src/main.ts`**
```ts
import { bootstrapApplication } from '@angular/platform-browser';
import { appConfig } from './app/app.config';
import { App } from './app/app';

bootstrapApplication(App, appConfig)
  .catch((err) => console.error(err));
```

**File: `src/main.server.ts`**
```ts
import { BootstrapContext, bootstrapApplication } from '@angular/platform-browser';
import { App } from './app/app';
import { config } from './app/app.config.server';

const bootstrap = (context: BootstrapContext) => bootstrapApplication(App, config, context);

export default bootstrap;
```
The server bootstraps the **same** `App` with a **different** config. The `BootstrapContext` argument links each render to its request, so two simultaneous requests never share an application instance.

**File: `src/server.ts`**
```ts
import {
  AngularNodeAppEngine,
  createNodeRequestHandler,
  isMainModule,
  writeResponseToNodeResponse
} from '@angular/ssr/node';
import express from 'express';
import { join } from 'node:path';

const browserDistFolder = join(import.meta.dirname, '../browser');

const app = express();
const angularApp = new AngularNodeAppEngine();

app.disable('x-powered-by');

const TASKS = [
  { id: '1', title: 'Write the OpenAPI file', status: 'done' },
  { id: '2', title: 'Seed the database', status: 'in_progress' },
  { id: '3', title: 'Build the board', status: 'todo' }
];

// The API routes come first: everything they do not answer falls through to Angular below.
app.get('/api/tasks', (_request, response) => {
  response.json(TASKS);
});

app.get('/api/tasks/:id', (request, response) => {
  const task = TASKS.find((candidate) => candidate.id === request.params.id);
  if (!task) {
    response.status(404).json({ title: 'Task not found' });
    return;
  }
  response.json(task);
});

app.use(
  express.static(browserDistFolder, {
    maxAge: '1y',
    index: false,
    redirect: false
  })
);

app.use((request, response, next) => {
  angularApp
    .handle(request)
    .then((result) => (result ? writeResponseToNodeResponse(result, response) : next()))
    .catch(next);
});

if (isMainModule(import.meta.url) || process.env['pm_id']) {
  const port = process.env['PORT'] || 4000;
  app.listen(port, (error) => {
    if (error) {
      throw error;
    }
    console.log(`Node Express server listening on http://localhost:${port}`);
  });
}

// Used by the Angular CLI dev server and by serverless hosts.
export const reqHandler = createNodeRequestHandler(app);
```
The shape (static files, then the Angular engine as the last handler, `reqHandler` export) is the one the Angular CLI generates for `ng add @angular/ssr`; the API routes and `x-powered-by` line are ours.
- `app.disable('x-powered-by')` removes the `X-Powered-By: Express` header, which only helps an attacker pick exploits.
- Static files get `maxAge: '1y'` and `index: false`: the build gives every file a content hash in its name, so a year is safe; `index.html` must **not** be served as a static file, because Angular renders it per request.
- The in-memory `TASKS` stand in for a real backend. Never put data you would not show to every visitor into a module-level constant that a request can mutate: the server process is **shared by all users**.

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
    <a routerLink="/" routerLinkActive="active" ariaCurrentWhenActive="page" [routerLinkActiveOptions]="{ exact: true }">Home</a>
    <a routerLink="/tasks" routerLinkActive="active" ariaCurrentWhenActive="page">Tasks</a>
    <a routerLink="/settings" routerLinkActive="active" ariaCurrentWhenActive="page">Settings</a>
  </nav>
</header>
<main>
  <router-outlet />
</main>
```

### Step 4. Application and server configuration
**File: `src/app/app.config.ts`**
```ts
import { provideHttpClient } from '@angular/common/http';
import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideClientHydration } from '@angular/platform-browser';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { routes } from './app.routes';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes, withComponentInputBinding()),
    provideHttpClient(),
    provideClientHydration()
  ]
};
```
- `provideHttpClient()` configures `HttpClient` explicitly (since Angular 21 the service is also injectable without it). The default backend is the `fetch` API, which works in the browser and on the server; the old `withFetch()` feature is deprecated because it is no longer needed, and `withXhr()` must not be used for server rendering (the Angular docs deprecate XHR support on the server).
- `provideClientHydration()` turns on hydration. It also turns on the **HTTP transfer cache**: responses to `GET`, `HEAD` and `QUERY` requests made on the server are serialized into the HTML and reused by the browser, so hydration does not fetch the list a second time. Requests that carry an `Authorization`, `Proxy-Authorization` or `Cookie` header, requests that send credentials, and responses with `Cache-Control: no-store`, `no-cache` or `private`, or with `Set-Cookie`, are **not** cached this way by default. The cache is used only until the app first becomes stable in the browser. Incremental hydration (`@defer (hydrate on ...)`) and event replay are on by default in this version; `withNoIncrementalHydration()` opts out.

**File: `src/app/app.config.server.ts`**
```ts
import { ApplicationConfig, mergeApplicationConfig } from '@angular/core';
import { provideServerRendering, withRoutes } from '@angular/ssr';
import { appConfig } from './app.config';
import { serverRoutes } from './app.routes.server';

const serverConfig: ApplicationConfig = {
  providers: [provideServerRendering(withRoutes(serverRoutes))]
};

export const config = mergeApplicationConfig(appConfig, serverConfig);
```
The server configuration is the browser configuration **plus** `provideServerRendering` with the table of server routes. Put server-only providers here (for example a logger) and browser-only ones in `app.config.ts`, rather than checking the platform inside services.

**File: `src/app/app.routes.server.ts`**
```ts
import { RenderMode, ServerRoute } from '@angular/ssr';

// One decision per route: who renders it, and when.
export const serverRoutes: ServerRoute[] = [
  { path: '', renderMode: RenderMode.Prerender },
  { path: 'tasks', renderMode: RenderMode.Server },
  { path: 'tasks/:id', renderMode: RenderMode.Server },
  { path: 'settings', renderMode: RenderMode.Client },
  { path: '**', renderMode: RenderMode.Server }
];
```
`RenderMode.Prerender` builds the page once at build time (a static HTML file), `RenderMode.Server` renders on every request, `RenderMode.Client` serves the app shell and renders in the browser. A prerendered route must not contain anything specific to a user or a moment, because it is built once. A route with a parameter (`tasks/:id`) can only be prerendered if you list its values with `getPrerenderParams`; here we render it per request.

**File: `src/app/app.routes.ts`**
```ts
import { Routes } from '@angular/router';
import { taskResolver, tasksResolver } from './tasks/task.resolvers';

export const routes: Routes = [
  {
    path: '',
    title: 'Home',
    loadComponent: () => import('./home/home').then((m) => m.Home)
  },
  {
    path: 'tasks',
    title: 'Tasks',
    resolve: { tasks: tasksResolver },
    loadComponent: () => import('./tasks/tasks-page').then((m) => m.TasksPage)
  },
  {
    path: 'tasks/:id',
    title: 'Task',
    resolve: { task: taskResolver },
    loadComponent: () => import('./tasks/task-detail').then((m) => m.TaskDetail)
  },
  {
    path: 'settings',
    title: 'Settings',
    loadComponent: () => import('./settings/settings').then((m) => m.Settings)
  },
  { path: '**', redirectTo: '' }
];
```
On the server, a `redirectTo` is answered with a real HTTP redirect; in a prerendered page it would become a `<meta http-equiv="refresh">` tag.

### Step 5. The data layer
**File: `src/app/tasks/task.ts`**
```ts
export interface Task {
  readonly id: string;
  readonly title: string;
  readonly status: 'todo' | 'in_progress' | 'done' | 'blocked';
}
```

**File: `src/app/tasks/task.resolvers.ts`**
```ts
import { HttpClient } from '@angular/common/http';
import { inject } from '@angular/core';
import { RedirectCommand, ResolveFn, Router } from '@angular/router';
import { catchError, of } from 'rxjs';
import { Task } from './task';

export const tasksResolver: ResolveFn<Task[]> = () => inject(HttpClient).get<Task[]>('/api/tasks');

export const taskResolver: ResolveFn<Task | RedirectCommand> = (route) => {
  const router = inject(Router);
  const id = encodeURIComponent(route.paramMap.get('id') ?? '');
  return inject(HttpClient)
    .get<Task>(`/api/tasks/${id}`)
    .pipe(catchError(() => of(new RedirectCommand(router.parseUrl('/tasks')))));
};
```
- A **resolver** is the SSR-friendly place to load data: the server waits for it before rendering the page, so the HTML already contains the list.
- The URL is **relative** (`/api/tasks`). On the server Angular resolves relative request URLs against the incoming request, so one code path works in both places.
- `encodeURIComponent` stops a crafted route parameter (`../admin`) from changing the request path: a route parameter is user input.
- A 404 (or any error) becomes a `RedirectCommand` to the list instead of an uncaught error that would make the server answer 500.

### Step 6. The pages
**File: `src/app/home/home.ts`**
```ts
import { ChangeDetectionStrategy, Component, afterNextRender, signal } from '@angular/core';

@Component({
  selector: 'app-home',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1>Welcome</h1>
    <p>This page is the same for everyone, so it is prerendered once at build time.</p>
    <p>
      @if (time()) {
        Your local time: {{ time() }}
      } @else {
        Your local time appears after the page starts in the browser.
      }
    </p>
  `
})
export class Home {
  protected readonly time = signal('');

  constructor() {
    // afterNextRender runs only in the browser: the server and the first browser render both show the @else text.
    afterNextRender(() => this.time.set(new Date().toLocaleTimeString()));
  }
}
```
The user's time is **personal** and changes every second, so it must not be in prerendered HTML. `afterNextRender` runs only in the browser, after the first render, so the server output and the first browser render are identical (both show the `@else` text) and hydration finds nothing different. If you had written `{{ now }}` with `new Date()` in the template, the server would print the server's time (or the **build** time on a prerendered page).

**File: `src/app/tasks/tasks-page.ts`**
```ts
import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Task } from './task';

@Component({
  selector: 'app-tasks-page',
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1>Tasks</h1>
    <ul>
      @for (task of tasks(); track task.id) {
        <li><a [routerLink]="['/tasks', task.id]">{{ task.title }}</a> ({{ task.status }})</li>
      }
    </ul>
  `
})
export class TasksPage {
  // Filled by the route's resolver (withComponentInputBinding), on the server and again in the browser.
  readonly tasks = input.required<Task[]>();
}
```

**File: `src/app/tasks/task-detail.ts`**
```ts
import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { Comments } from './comments';
import { Task } from './task';

@Component({
  selector: 'app-task-detail',
  imports: [Comments],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1>{{ task().title }}</h1>
    <p>Status: {{ task().status }}</p>

    @defer (hydrate on interaction) {
      <app-comments />
    } @placeholder {
      <p>Comments</p>
    }
  `
})
export class TaskDetail {
  readonly task = input.required<Task>();
}
```
This is **incremental hydration**. On the server the main block is rendered (the comments are in the HTML, visible to crawlers and to a reader before any JavaScript). In the browser the block stays **dehydrated**: its JavaScript is not downloaded and its listeners are not attached until the user clicks or presses a key inside it. Clicks that happen before are recorded (event replay) and replayed afterwards.

**File: `src/app/tasks/comments.ts`**
```ts
import { ChangeDetectionStrategy, Component, signal } from '@angular/core';

@Component({
  selector: 'app-comments',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section aria-labelledby="comments-heading">
      <h2 id="comments-heading">Comments</h2>
      <ul>
        @for (comment of comments(); track $index) {
          <li>{{ comment }}</li>
        } @empty {
          <li>No comments yet.</li>
        }
      </ul>
      <label for="new-comment">New comment</label>
      <input id="new-comment" #box />
      <button type="button" (click)="add(box)">Add</button>
    </section>
  `
})
export class Comments {
  protected readonly comments = signal<string[]>([]);

  protected add(box: HTMLInputElement): void {
    const text = box.value.trim();
    if (text) {
      this.comments.update((list) => [...list, text]);
      box.value = '';
    }
  }
}
```
Comments are written with `{{ }}`, which **escapes** them: a comment such as `<img onerror=...>` is shown as text, not run.

**File: `src/app/settings/settings.ts`**
```ts
import { ChangeDetectionStrategy, Component, afterNextRender, signal } from '@angular/core';

const STORAGE_KEY = 'compact-list';

@Component({
  selector: 'app-settings',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1>Settings</h1>
    <label>
      <input type="checkbox" [checked]="compact()" (change)="toggle()" />
      Compact lists
    </label>
  `
})
export class Settings {
  protected readonly compact = signal(false);

  constructor() {
    afterNextRender(() => this.compact.set(localStorage.getItem(STORAGE_KEY) === 'yes'));
  }

  protected toggle(): void {
    this.compact.update((value) => !value);
    localStorage.setItem(STORAGE_KEY, this.compact() ? 'yes' : 'no');
  }
}
```
`localStorage` exists only in the browser. The route is `RenderMode.Client`, so this component never runs on the server; the `afterNextRender` is still the right habit, because a later change of render mode would otherwise crash the server render.

**Break point.** All files are written.

## Run it
**Predict first:**
1. After `npm run build`, which of the five routes produces a static HTML file and which are rendered per request?
2. You run `curl` on `/tasks` and on `/settings`. In which response will the text "Write the OpenAPI file" appear?
3. You open `/tasks/1` on a slow connection, type a comment in the comment box and press **Add** before the comments block has hydrated. What happens to the click?

First the development server (it renders on the server too):
```bash
npm start
```
Open http://localhost:4200/tasks. Expected: the list of three tasks, each a link.

Then the production build and the production server:
```bash
npm run build
npm run serve:ssr
```
Expected (derived from the code, not yet run): the build prints the usual tables and, typically, a line saying that one static route was prerendered (the `/` page). The server prints:
```text
Node Express server listening on http://localhost:4000
```
In a second terminal check what the server really sends. macOS/Linux:
```bash
curl -s http://localhost:4000/tasks | grep -c "Write the OpenAPI file"
curl -s http://localhost:4000/settings | grep -c "Compact lists"
curl -s -o /dev/null -w '%{http_code}\n' http://localhost:4000/no-such-page
```
Windows PowerShell:
```powershell
(@(curl.exe -s http://localhost:4000/tasks | Select-String "Write the OpenAPI file")).Count
(@(curl.exe -s http://localhost:4000/settings | Select-String "Compact lists")).Count
curl.exe -s -o NUL -w '%{http_code}' http://localhost:4000/no-such-page
```
Expected results (derived by reading the code):
1. The first command prints a number greater than 0 (for `grep -c` it counts matching lines; on PowerShell `.Count` is the number of matching lines, and a result of 0 prints `0`): the server-rendered HTML contains the task title, and the serialized HTTP response in the page's state script contains it too.
2. The second command prints `0`: `/settings` is `RenderMode.Client`, so the server sends only the app shell and "Compact lists" does not exist until the browser renders the page.
3. The third prints a redirect status such as `302` (typical; read what you get): the `**` route redirects to `/`, and on the server that is a real HTTP redirect, not a client-side jump.

Browser checks at http://localhost:4000/ (use DevTools):
- **Network tab, disable JavaScript** (DevTools command menu, "Disable JavaScript"), reload `/tasks`: the list is still visible. That is the point of SSR. Re-enable JavaScript afterwards.
- On `/tasks/1`, the Network tab shows no request for the comments component's JavaScript until you click in the comments area. Click "Add" (after typing a comment): the comment appears. In development mode the console typically prints a line starting with "Angular hydrated" with counts of components and nodes (typical message; it is a dev-mode message only).
- In the Network tab, reload `/tasks` and look for a second request to `/api/tasks` after load: there should be none, because the transfer cache supplied the data.

Answers to the predictions: (1) `/` is a static file; `/tasks`, `/tasks/:id` and the `**` redirect are rendered per request; `/settings` is rendered in the browser. (2) Only in `/tasks`. (3) The characters you type appear because the input is a real element in the server HTML. The first click or key press inside the block starts hydration, and the browser events that Angular has recorded since then (the click on **Add**) are replayed once the block has hydrated (event replay), so the comment is added instead of the click being lost.

## How it works
1. **Server render.** For a `Server` route the engine bootstraps the app, runs the router and the resolvers, **waits until the app is stable** (pending HTTP requests and other tracked work are done), serializes the DOM to HTML and adds a state script with the HTTP responses.
2. **Hydration.** In the browser Angular does **not** rebuild the DOM; it walks the existing DOM, matches it to the component tree, attaches listeners and reuses the cached HTTP responses. Hydration only works if the server DOM and the browser's first render **agree**. Anything that differs (a different structure, DOM edited by a script before Angular started, content that depends on the platform) is a **hydration mismatch**: Angular reports an error code in the `NG05xx` family in development mode and may have to throw the server DOM away, which causes a visible flash and a layout shift. Typical culprits: `isPlatformBrowser` inside `@if` in a template, invalid HTML nesting (a `<div>` inside a `<p>`, which the browser silently rewrites), and third-party code that edits the DOM.
3. **Incremental hydration.** A `@defer` block with a `hydrate` trigger (`on interaction`, `on viewport`, `on idle`, `on hover`, `on timer`, `when`, or `never`) is rendered on the server, then stays dehydrated in the browser: its JavaScript is not loaded, which makes the initial bundle smaller. Triggers can be combined with `;`. Use `hydrate never` for content that is static forever.
4. **Render modes.** Prerender is the cheapest at run time and the least flexible; server render is flexible and costs CPU on every request; client render is the simplest and slowest to first content.

**Misconception:** "SSR makes the app interactive sooner." It makes **content visible** sooner. Until the JavaScript has loaded and hydrated, buttons can look ready but do nothing (event replay softens this). Measure Time to Interactive and INP, not only LCP.

### Why this, not that (ADR 04: render mode per route)
| Option | For | Against |
|---|---|---|
| Client rendering everywhere | One mental model; static hosting only | Slow first content; weak for crawlers and link previews |
| Server rendering everywhere | Fast first content for all pages | CPU cost on every request; personal pages need care; hardest to cache |
| Prerender where content is identical for all, server where it is fresh, client where it is personal (this lesson) | Cheapest rendering for each page | A decision per route to maintain; two environments to test |
| A framework-level static site generator in front | Great for content sites | A second tool; not needed when only a few routes are static |
**Decision:** hybrid, route by route, written down in `app.routes.server.ts` and reviewed whenever a route is added.

## When not to use this
- An application behind a login with no public pages and no SEO need (an internal dashboard): client rendering is simpler, and the user waits for data anyway.
- When nobody can operate a Node server (patching, scaling, monitoring). Prerender what you can and keep the rest client-side, hosted statically.
- When most of the page is personalised and cannot be cached: you pay the render cost on every request for a page that is only visible to one person.
- For a widget embedded in another site.

## Failure modes to review
| Failure | What it looks like | Guard |
|---|---|---|
| Browser-only API on the server | The server throws (typically `ReferenceError: window is not defined` or `localStorage is not defined`) and answers 500 | Put it in `afterNextRender`, a platform-specific provider, or the `DOCUMENT` token |
| State shared between requests | User A sees something of user B. Module-level variables and `useValue` providers set once at start live as long as the server process | Keep per-user state in services created per request; use `useFactory` providers for per-request values; never keep user data in module scope |
| Hydration mismatch | Content flashes or reloads after the page loads; a console message in the `NG05xx` family in development | Same content on both sides; `afterNextRender` for browser-only content; valid HTML; `ngSkipHydration` only as a last resort for a component that manipulates the DOM itself |
| Personal page cached by a CDN | Another user receives someone else's HTML | `Cache-Control: private` or `no-store` on personal routes; no personal data in prerendered or shared-cache pages; vary on cookies if you must cache |
| Host header attack | Absolute URLs or redirects built from an attacker's `Host` | `security.allowedHosts` set to your real domains |
| Double fetching | The same request runs on the server and again in the browser | Keep the HTTP transfer cache on; load data in resolvers or `HttpClient`, not in `fetch` calls the cache cannot see |
| Slow server render | Time to first byte grows with traffic | Set a render timeout; cache anonymous pages; prerender what you can; measure |
| Secrets in the transfer state | Data meant for the server only is serialized in the HTML | The transfer cache skips requests with `Authorization`, `Proxy-Authorization` or `Cookie` headers, credentialed requests and `no-store`/`private` responses by default; do not switch those protections off, and do not put server-only values into the page state |
| Memory growth in the server | The process grows until restarted | Avoid unbounded module-level caches; measure memory under load |

## Measurements to take
1. **TTFB and LCP** for `/tasks` with the server, and for the same page client-rendered (change its `renderMode` to `Client`), measured with the lab tools of lesson 03 and in the field.
2. **Server cost:** time to render each server route (log it around the request handler), CPU and memory of the process under a realistic request rate, 95th percentile latency.
3. **HTML size** of each route (the transfer state adds bytes) and the amount of JavaScript before and after you use `hydrate` triggers (the build tables).
4. **Error rate:** count server render failures, redirects and hydration errors from your logs (lesson 07).
5. **Cache hit ratio** of any CDN or reverse proxy in front.
Compare the numbers per route before you decide to server-render it.

## Production checklist
- [ ] Every route has a deliberate `renderMode`, reviewed with the route.
- [ ] `security.allowedHosts` lists only your domains (never `*` unless a proxy in front validates the `Host` header). `trustProxyHeaders` is enabled only when a trusted reverse proxy strictly sets or overrides `Forwarded` and `X-Forwarded-*`.
- [ ] Personal routes are `Client` or `Server` with `Cache-Control: private` or `no-store`; prerendered routes contain nothing user-specific.
- [ ] No browser globals outside `afterNextRender`, platform providers or `DOCUMENT`; no per-user data in module scope.
- [ ] The server has a health check, a request timeout, structured logs and a memory limit.
- [ ] `hydrate` triggers are chosen per block, and content that must be usable at once is not behind `hydrate never`.
- [ ] The build runs in CI with the production configuration (prerendering runs at build time and can fail it).

## Try it
Starter file: `exercise/starter/src/app/app.routes.server.ts` (copy it over the project file, or replace the content of your file with this text).

**File: `exercise/starter/src/app/app.routes.server.ts`**
```ts
import { RenderMode, ServerRoute } from '@angular/ssr';

// TODO: choose a render mode per route instead of Client everywhere.
// '' is the same for every visitor: prerender it at build time.
// 'tasks' and 'tasks/:id' show fresh data on every request: render them on the server.
// 'settings' reads localStorage and is personal: render it in the browser.
// '**' (everything else) is redirected to '' by the router: let the server answer with the redirect.
export const serverRoutes: ServerRoute[] = [
  { path: '', renderMode: RenderMode.Client },
  { path: 'tasks', renderMode: RenderMode.Client },
  { path: 'tasks/:id', renderMode: RenderMode.Client },
  { path: 'settings', renderMode: RenderMode.Client },
  { path: '**', renderMode: RenderMode.Client }
];
```
1. **Guided:** the starter uses `RenderMode.Client` for every route. Follow the comments and choose the right mode for each route. Predict, for each route, whether the first `curl` response will contain the page text.
2. **Change:** add a route `about` (a new standalone component `About` with a heading and one paragraph of static text, loaded with `loadComponent` before the `**` route) and prerender it with a matching entry in `app.routes.server.ts`. Then answer in words, without building it: if `tasks/:id` were **prerendered** too (with `getPrerenderParams` returning the ids `1`, `2` and `3` and `fallback: PrerenderFallback.Server`), what would the build need that it does not have, and what is the benefit and the risk of such pages?
3. **Stretch (optional):** design (do not build) the caching rules for these routes behind a CDN: which responses may be shared, which are private, how long, and how a task update would invalidate the cached page.

<details><summary>Solution</summary>

**File: `exercise/solution/src/app/app.routes.server.ts`**
```ts
import { RenderMode, ServerRoute } from '@angular/ssr';

// One decision per route: who renders it, and when.
export const serverRoutes: ServerRoute[] = [
  { path: '', renderMode: RenderMode.Prerender },
  { path: 'tasks', renderMode: RenderMode.Server },
  { path: 'tasks/:id', renderMode: RenderMode.Server },
  { path: 'settings', renderMode: RenderMode.Client },
  { path: '**', renderMode: RenderMode.Server }
];
```
With the solution, `curl` on `/` and `/tasks` contains the page text and `/settings` does not. Rung 2, one possible answer (the `about` route is not part of the shipped solution files):

```ts
// src/app/about/about.ts
import { ChangeDetectionStrategy, Component } from '@angular/core';

@Component({
  selector: 'app-about',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1>About</h1>
    <p>The same text for every visitor.</p>
  `
})
export class About {}
```
In `app.routes.ts` add `{ path: 'about', title: 'About', loadComponent: () => import('./about/about').then((m) => m.About) }` before the `**` entry, and in `app.routes.server.ts` add `{ path: 'about', renderMode: RenderMode.Prerender }` before the `**` entry. Prerendered `tasks/:id` pages would be fast and cheap to serve, but the build needs the task data **at build time**: this project's resolvers call a relative `/api/...` URL that only the running Express server answers, so a build would need a reachable data source (and an absolute URL) first, and the build fails when that source is down. The pages are also as old as the last build: a renamed task stays stale until the next deploy. Use prerendering for content that changes rarely, with the Server fallback for ids that were not listed. Rung 3: public anonymous pages can use a shared cache with a short lifetime and revalidation; any page that depends on a cookie or token is `private`; invalidate by purging the URL (or a tag, if your CDN has tags) in the task-update path.

</details>

## Check yourself
1. Which render mode would you give to a marketing page that never changes between deployments, and which to a page showing the signed-in user's tasks? <details><summary>Answer</summary>Prerender for the marketing page; Client (or Server with `private` caching) for the personal page.</details>
2. Why does `Home` set the time in `afterNextRender` instead of in the template with `new Date()`? <details><summary>Answer</summary>The server (or the build) and the browser would print different values, and a prerendered page would freeze the build time; `afterNextRender` runs only in the browser after the first render.</details>
3. What does the HTTP transfer cache save? <details><summary>Answer</summary>The second request: the browser reuses the response that was serialized into the HTML during server rendering.</details>
4. Find the bug: a service keeps `let currentUser: User | null` at the top of its file and sets it in a request handler. <details><summary>Answer</summary>The variable is shared by all requests handled by the same server process: users can see each other's data. Keep per-request state in request-scoped services.</details>
5. What triggers the hydration of `<app-comments />` and what happens to a click that came earlier? <details><summary>Answer</summary>`hydrate on interaction`: a click or key press inside the block. Earlier events are queued and replayed after hydration.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| Typical message: `ReferenceError: localStorage is not defined` (or `window is not defined`) in the server terminal | Browser API used outside `afterNextRender` on a route that renders on the server | Move it into `afterNextRender`, or make the route `RenderMode.Client` |
| Typical message: an error logged in the server terminal, and the browser shows `400 Bad Request` | The `Host` header is not in `security.allowedHosts` (for example you opened the app through another host name or an IP address) | Add the domain to `allowedHosts` in `angular.json` (or to the `NG_ALLOWED_HOSTS` environment variable), or use `localhost` for local runs |
| The page shows the list twice or flashes after loading | Hydration mismatch or a missing `provideClientHydration()` | Compare the server HTML with the first browser render; check the console for `NG05xx` messages |
| `Cannot GET /api/tasks` or the Angular page is returned for `/api/tasks` | The API routes are registered after the Angular handler in `server.ts` | Keep the `app.get('/api/...')` routes before `app.use(...)` |
| `npm run serve:ssr` says it cannot find `server.mjs` | The project was not built, or the project name in `angular.json` is not `tasks-app` | Run `npm run build` first; check the path in `package.json` |
| `/settings` shows an empty page with JavaScript disabled | Expected: it is a client-rendered route | Choose another mode only if the page is not personal |
| `curl` on Windows PowerShell prints a security warning or a different format | `curl` is an alias of `Invoke-WebRequest` | Use `curl.exe` |
| `EADDRINUSE` on port 4000 | A previous server is still running | Stop it, or set `PORT` to another number |

## Best practice
Choose the render mode per route, keep server and browser output identical, run browser-only code in `afterNextRender`, never keep per-user data in module scope, and restrict accepted hosts. Source: Angular, Server and hybrid rendering https://angular.dev/guide/ssr , Hydration https://angular.dev/guide/hydration and Incremental hydration https://angular.dev/guide/incremental-hydration

## Going further
- Event replay and hydration debugging: https://angular.dev/guide/hydration
- OWASP Cheat Sheet Series, HTTP Headers and Cache guidance: https://cheatsheetseries.owasp.org/
- Lesson 08 adds the Content-Security-Policy and a nonce to server-rendered pages; lesson 07 logs server errors.

## Summary
- You chose a render mode per route and saw the difference with `curl`.
- You kept browser-only code out of the server render and explained what hydration needs to succeed.
- You used `@defer (hydrate on interaction)` to leave a block dehydrated, and listed the production failure modes of SSR.

## Next lesson
05. Accessibility at scale: focus management, announcements, keyboard patterns, a dialog built on the native element, and an audit process that scales across teams.

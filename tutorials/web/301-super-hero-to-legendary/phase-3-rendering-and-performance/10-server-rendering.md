---
track: web
level: 301
phase: 3
phase_name: rendering-and-performance
lesson: "10"
title: "Server rendering: Angular SSR and hydration, React Server Components"
time: "Angular track 100 to 120 min (break after Angular step 6); React track 85 to 105 min; following both about 3.5 hours"
prerequisites: [web-301.08, web-301.09, angular-201.08, react-201.05]
versions: { node: "26.13.1", npm: "11.20.0", angular: "22.3.0", "@angular/ssr": "22.3.0", express: "5.3.0", "typescript (Angular)": "6.0.3", rxjs: "7.8.2", next: "16.4.6", react: "19.3.1", "typescript (React)": "5.9.3", server-only: "0.0.1" }
verified: 2026-12-07 on Windows 11, Node 26.13.1
source: source/web/301-super-hero-to-legendary/phase-3-rendering-and-performance/10-server-rendering/
assets: []
---

# 10. Server rendering: Angular SSR and hydration, React Server Components


## What you will be able to do
By the end of this lesson you will be able to:
- explain what server rendering and hydration do, and which Core Web Vital they improve and which they do not
- choose a rendering mode per route (prerender, server, client) and write the choice down
- find and avoid the bugs of a second runtime: browser-only APIs on the server, state shared between requests, hydration mismatches, secrets in serialized data
- Angular: use render modes, the HTTP transfer cache and incremental hydration. React: use Server Components, streaming with `Suspense` and a Server Action

## Recap
1. In lesson 09 which Core Web Vital does server rendering mostly improve, and which one does it not help? <details><summary>Answer</summary>LCP (first content arrives as HTML). It does not fix slow interactions (INP), which are about JavaScript running in the browser.</details>
2. In lesson 09 why must a deferred placeholder have the same height as the real content? <details><summary>Answer</summary>Otherwise the page jumps when the content arrives: a layout shift (CLS).</details>
3. In lesson 07 what is the public API of a module? <details><summary>Answer</summary>The names it exports on purpose; a server/client boundary is one more such line.</details>

## Why it matters
A client-rendered app is like a restaurant that hands you a box of ingredients and a recipe: you see nothing to eat until the browser has downloaded the JavaScript, run it and fetched the data. Server rendering sends the cooked dish: real HTML, so content appears earlier, crawlers and link previews see it, and slow phones do less work before the first paint. The price is a server to run, a second environment where your code executes (no `window`, no `localStorage`), and a new class of bugs: pages that flash, double-fetch, mismatch, leak data between users or get cached when they must not be.

Three words to know:
- **SSR** (server-side rendering): the server turns components into HTML for each request.
- **Prerendering** (static generation): the same, once at build time, for pages that are identical for everyone.
- **Hydration**: the browser reuses that HTML and attaches the event handlers instead of rebuilding the page.

A 301 engineer picks the cheapest rendering **per route**, not one mode for the whole app. React goes one step further than Angular: **Server Components** never reach the browser at all, so their code, dependencies and secrets stay on the server.

## What you will build
| | Angular track | React track |
|---|---|---|
| Project | `ssr-lab`: Angular 22 plus an Express 5 server and a small JSON API | `ssr-lab`: Next.js 16 (App Router) |
| Rendering | five routes with deliberate modes: `/` prerender, `/tasks` and `/tasks/:id` server, `/settings` client, anything else a real redirect | a server-rendered page that lists tasks, a slow `Stats` section that streams in after the rest, a client `Clock` that avoids a mismatch |
| Special feature | a comments block that **hydrates only on interaction** (`@defer`) | a client form that calls a **Server Action** |
| You check with | `curl` on each route | `curl` and the browser's "view source" |

## Before you start
- Follow **one** track, **Angular** or **React**; the other is there to compare. Do the steps of your track, then continue at "How it works".
- Prerequisite lessons: Web 301 lessons 08 and 09 and the 201 level of your framework (see the front matter). Versions are exact teaching versions read from the npm registry on 2026-12-01, not a claim that they are the newest.
- **Honest framework note (React).** Server Components are a React feature, but React does not ship the server, the bundler integration or the router for them: a **framework** must provide that. We use Next.js 16 (App Router) because Server Components are generally available there; it is not the only choice. Next.js collects anonymous telemetry by default; `npx next telemetry disable` turns it off.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/web/301-super-hero-to-legendary/phase-3-rendering-and-performance/10-server-rendering/` (folders `code/angular` and `code/react`; on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- No `package-lock.json` is supplied: `npm install` creates it.

### What to install
Node.js install steps per operating system are in Web 101 lesson 01, [section What to install](../../101-zero-to-hero/phase-1-html-and-css/01-first-html-page.md#what-to-install). Angular, Next.js, React, Express and TypeScript are installed **inside each project** by `npm install`, never globally; the Angular CLI and Next.js run through the project's own `npm` scripts.

| Tool | Version | Why you need it | Install | Check (expected output) |
|---|---|---|---|---|
| Node.js with npm | Node 26.13.1, npm 11.20.0 | Runs the CLI, the SSR server and Next.js | Windows: `winget install --id OpenJS.NodeJS.LTS --version 26.13.1 -e`; macOS and Linux: [nodejs.org/en/download/archive/v26.13.1](https://nodejs.org/en/download/archive/v26.13.1) | `node --version` prints `v26.13.1`; `npm --version` prints `11.20.0` |
| curl | any current release | Shows what the server really sends, without a browser | macOS and Linux: preinstalled; Windows 10 and 11: preinstalled as `curl.exe` (type `curl.exe`: plain `curl` in Windows PowerShell is an alias of another command) | `curl --version` (Windows: `curl.exe --version`) prints a version line starting with `curl` |
| Chrome or Edge | a current release | DevTools: Network tab, disabling JavaScript, "View page source" | [google.com/chrome](https://www.google.com/chrome/); Edge is preinstalled on Windows | `chrome://version` or `edge://version` shows a version number |

Commands are the same on Windows PowerShell, macOS and Linux unless the text gives separate forms. On Windows, if `npm.ps1 cannot be loaded`, write `npm.cmd` and `npx.cmd`.

**Ports used.** Angular: 4200 (`npm start`, development server) and 4000 (`npm run serve:ssr`, production server; set the `PORT` environment variable to use another). React: 3000 (`npm run dev` and `npm start`). If a port is busy, find and stop the process: Windows PowerShell `netstat -ano | findstr :4200` then `Stop-Process -Id <PID>` (last number of the line); macOS and Linux `lsof -i :4200` then `kill <PID>`. Stop any server with **Ctrl+C** in its terminal.

## Follow the Angular track
Skip this part if you follow React.

### Angular step 1. Create the folders
Open PowerShell (Windows) or a terminal (macOS/Linux); the starting folder does not matter.

**Windows PowerShell**
```powershell
$root = "$HOME/code101/web301/lesson10-angular"
New-Item -ItemType Directory -Force -Path "$root/src/app/home", "$root/src/app/tasks", "$root/src/app/settings" | Out-Null
Set-Location $root
```

**macOS/Linux**
```bash
mkdir -p "$HOME/code101/web301/lesson10-angular"/src/app/{home,tasks,settings}
cd "$HOME/code101/web301/lesson10-angular"
```
Expected result: no output, and the prompt ends in `lesson10-angular`. Open this folder alone in your editor (VS Code: `code .`) and create every file below there (Explorer **New File**, type the path, paste the listing, save with Ctrl+S or macOS Command+S). All later commands run in this folder.

### Angular step 2. Configuration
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
New compared with lesson 09: `@angular/platform-server` (the renderer), `@angular/ssr` (server routes and the Node engine), `express` and its types, `@types/node` (the server file uses Node APIs). `serve:ssr` runs the built server; the path `dist/tasks-app/server/server.mjs` is where the application builder writes the server bundle for a project named `tasks-app`.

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
The only change from lesson 09 is `"types": ["node"]` (lesson 09 has `[]`): the server file uses `node:path` and `process`.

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
Install, in the project folder (all files above saved):
```bash
npm install --no-audit --no-fund
```
Expected result: after a minute or so a line like `added 350 packages in 45s` (typical; the number varies), a `node_modules` folder and a `package-lock.json`. If you see `ENOENT ... package.json`, your terminal is not in `lesson10-angular`.

### Angular step 3. The two entry points and the server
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

### Angular step 4. Application and server configuration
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

**Diagram 1: How the Angular SSR server answers a request.** Open [301-10-angular-ssr-request-paths.drawio](../../diagrams/301-10-angular-ssr-request-paths.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it:
- The dashed box is the browser (or `curl`). The grey box "Express server" is `src/server.ts`; its three blue and yellow boxes are the handlers in the order they are registered.
- A request is tried against the API routes first (`/api/...`), then the static files in the build's `browser` folder, then the Angular engine (the last handler).
- The lower grey box is `app.routes.server.ts`: the engine looks the path up there and answers in one of three ways (green boxes): a prerendered static HTML file (`/`), HTML rendered on every request (`/tasks`, `/tasks/:id` and the `**` redirect), or only the app shell for the browser to fill in (`/settings`).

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

### Angular step 5. The data layer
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

### Angular step 6. The pages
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

### Run it (Angular)
**Predict first:**
1. After `npm run build`, which of the five routes produces a static HTML file and which are rendered per request?
2. You run `curl` on `/tasks` and on `/settings`. In which response will the text "Write the OpenAPI file" appear?
3. You open `/tasks/1` on a slow connection, type a comment in the comment box and press **Add** before the comments block has hydrated. What happens to the click?

First the development server (it renders on the server too). In the project folder:
```bash
npm start
```
Expected output: Angular prints `Application bundle generation complete.` and `Local: http://localhost:4200/` (typical wording). Open http://localhost:4200/tasks in Chrome or Edge. Expected: the list of three tasks, each a link. Stop the server with Ctrl+C.

Then the production build and the production server (same terminal and folder):
```bash
npm run build
npm run serve:ssr
```
Expected (derived from the code, not yet run): the build prints the usual tables and, typically, a line saying that one static route was prerendered (the `/` page). The server prints, and keeps running:
```text
Node Express server listening on http://localhost:4000
```
Open a **second terminal** (VS Code: the **+** at the top right of the terminal panel; any folder works) and check what the server really sends. macOS/Linux:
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
Expected results (typical):
1. The first command prints a number greater than 0 (for `grep -c` it counts matching lines; on PowerShell `.Count` is the number of matching lines, and a result of 0 prints `0`): the server-rendered HTML contains the task title, and the serialized HTTP response in the page's state script contains it too.
2. The second command prints `0`: `/settings` is `RenderMode.Client`, so the server sends only the app shell and "Compact lists" does not exist until the browser renders the page.
3. The third prints a redirect status such as `302` (typical; read what you get): the `**` route redirects to `/`, and on the server that is a real HTTP redirect, not a client-side jump.

Browser checks at http://localhost:4000/ (use DevTools):
- **Network tab, disable JavaScript** (DevTools command menu, "Disable JavaScript"), reload `/tasks`: the list is still visible. That is the point of SSR. Re-enable JavaScript afterwards.
- On `/tasks/1`, the Network tab shows no request for the comments component's JavaScript until you click in the comments area. Click "Add" (after typing a comment): the comment appears. In development mode the console typically prints a line starting with "Angular hydrated" with counts of components and nodes (typical message; it is a dev-mode message only).
- In the Network tab, reload `/tasks` and look for a second request to `/api/tasks` after load: there should be none, because the transfer cache supplied the data.

Answers to the predictions: (1) `/` is a static file; `/tasks`, `/tasks/:id` and the `**` redirect are rendered per request; `/settings` is rendered in the browser. (2) Only in `/tasks`. (3) The characters you type appear because the input is a real element in the server HTML. The first click or key press inside the block starts hydration, and the browser events that Angular has recorded since then (the click on **Add**) are replayed once the block has hydrated (event replay), so the comment is added instead of the click being lost.

When you are done, stop the server with Ctrl+C in its terminal.

## Follow the React track
Skip this part if you follow Angular. Tests are not part of this track.

### React step 1. The vocabulary
| Term | Meaning | Where it runs |
|---|---|---|
| **CSR** (client-side rendering) | The browser downloads a bundle and builds the page | Browser |
| **SSR** (server-side rendering) | The server renders your components to HTML per request; the browser shows it, then **hydrates** | Server, then browser |
| **SSG** (static generation) | Same, but HTML is made at build time | Build machine |
| **Streaming** | The server sends HTML in pieces as parts become ready (`Suspense` marks the pieces) | Server |
| **Hydration** | React attaches event handlers to the HTML and checks that its own output matches it | Browser |
| **Server Component** | A component that runs only on the server; its code never ships; it can read data directly and be `async` | Server only |
| **Client Component** | A module marked `'use client'`; rendered on the server for the first HTML **and** in the browser | Both |
| **Server Function / Server Action** | An async function marked `'use server'` that the browser can call through a network request | Server only |

**The misconception to correct first:** Server Components are **not** SSR. SSR renders client components to HTML once so the first paint is early; the same components then run again in the browser. Server Components are never sent to the browser as code; the browser receives their **output** in a serialized format (the RSC payload). You can use SSR without Server Components (React Router framework mode, Remix style, your own Express server) and Server Components with or without SSR of the client parts.

### React step 2. Choose a framework (ADR first)
| Option | SSR | RSC | Note (read on 2026-12-01) |
|---|---|---|---|
| **Next.js (App Router)** | Yes | Yes, the default model: layouts and pages are Server Components | Largest ecosystem; own build pipeline (Turbopack default in 16); runs on a Node server, containers, or platforms |
| **React Router framework mode** | Yes (stable) | **Experimental**: its documentation says RSC support "is experimental and subject to breaking changes in minor/patch releases" | The same router as the capstone; the natural next step for SSR without RSC |
| Vite SSR by hand (or `@vitejs/plugin-rsc`) | You build it | Experimental plugin | Maximum control, you own routing, bundling and security |
| Other frameworks (for example Waku, TanStack Start) | Varies | Varies | Evaluate maturity, security response and support |

| | |
|---|---|
| **Context** | Public pages need fast first paint and indexing; the team uses React 19 and the capstone's React Router. |
| **Decision** | For the part of the product that needs Server Components, use Next.js now because RSC is stable there; keep the authenticated SPA (capstone) on React Router; if only SSR is needed, prefer React Router framework mode because it adds no RSC model. Re-evaluate when React Router marks RSC stable. |
| **Consequences** | Two build systems if you run both; shared design tokens and API client (lesson 04, React 201.04) are what keep them consistent. A server is now part of your threat model (lesson 13). |

### React step 3. Folders and project files
Open PowerShell (Windows) or a terminal (macOS/Linux); the starting folder does not matter.

**Windows PowerShell**
```powershell
New-Item -ItemType Directory -Force "$HOME/code101/web301/lesson10-react/app/_components", "$HOME/code101/web301/lesson10-react/lib"
Set-Location "$HOME/code101/web301/lesson10-react"
```
**macOS/Linux**
```bash
mkdir -p "$HOME/code101/web301/lesson10-react/app/_components" "$HOME/code101/web301/lesson10-react/lib"
cd "$HOME/code101/web301/lesson10-react"
```
Expected result: the prompt ends in `lesson10-react`. Open this folder alone in your editor (VS Code: `code .`) and create every file below there (Explorer **New File**, type the path, paste, save with Ctrl+S or macOS Command+S). All later commands run in this folder.

A folder that starts with an underscore (`_components`) is a **private folder** in the App Router: it is never a URL.

**File: `package.json`**
```json
{
  "name": "ssr-lab",
  "private": true,
  "version": "1.0.0",
  "scripts": {
    "dev": "next dev",
    "build": "next build",
    "start": "next start"
  },
  "dependencies": {
    "next": "16.4.6",
    "react": "19.3.1",
    "react-dom": "19.3.1",
    "server-only": "0.0.1"
  },
  "devDependencies": {
    "@types/node": "26.6.6",
    "@types/react": "19.3.0",
    "@types/react-dom": "19.3.0",
    "typescript": "5.9.3"
  }
}
```
`next dev` and `next build` use Turbopack by default in Next.js 16 (per its installation guide). `server-only` is a tiny package that makes a **build error** if a client module imports a file that imports it.

Install, in the project folder (`package.json` saved):
```bash
npm install --no-audit --no-fund
```
Expected result: after a minute or so a line like `added 60 packages in 20s` (typical; the number varies), a `node_modules` folder and a `package-lock.json`.

**Security note:** React Server Components had a critical vulnerability in late 2025 (CVE-2025-55182, an unauthenticated remote code execution in how Server Function payloads are decoded; the React blog "Critical Security Vulnerability in React Server Components", 2025-12-03). Fixes were released for React and for Next.js release lines. Always run a version at or above the patched ones, subscribe to the framework's security advisories and treat updates of RSC packages as urgent (lesson 16).

**File: `.gitignore`**
```text
node_modules
.next
out
next-env.d.ts
.env
.env*.local
*.log
*.tsbuildinfo
```

**File: `next.config.ts`**
```typescript
import type { NextConfig } from 'next';

const config: NextConfig = {
  reactStrictMode: true,
  poweredByHeader: false,
};

export default config;
```
`poweredByHeader: false` removes the `X-Powered-By: Next.js` response header (a small step against fingerprinting; it is not a security control on its own).

**File: `tsconfig.json`**
```json
{
  "compilerOptions": {
    "target": "ES2017",
    "lib": ["dom", "dom.iterable", "esnext"],
    "allowJs": true,
    "skipLibCheck": true,
    "strict": true,
    "noEmit": true,
    "esModuleInterop": true,
    "module": "esnext",
    "moduleResolution": "bundler",
    "resolveJsonModule": true,
    "isolatedModules": true,
    "jsx": "react-jsx",
    "incremental": true,
    "plugins": [{ "name": "next" }],
    "paths": { "@/*": ["./*"] }
  },
  "include": ["next-env.d.ts", "**/*.ts", "**/*.tsx", ".next/types/**/*.ts", ".next/dev/types/**/*.ts"],
  "exclude": ["node_modules"]
}
```
This is the shape Next.js generates for a TypeScript project. **Next.js may rewrite this file** the first time you run `next dev` or `next build` (it also creates `next-env.d.ts`); accept its changes. `"@/*": ["./*"]` makes `@/lib/store` mean `lib/store` at the project root.

### React step 4. Server-only code
**File: `lib/store.ts`**
```typescript
import 'server-only';

export type Task = { id: number; title: string };

type Store = { tasks: Task[]; nextId: number };

// Kept on globalThis so the development server's hot reload does not reset the data.
const holder = globalThis as typeof globalThis & { __taskStore?: Store };
const store: Store = (holder.__taskStore ??= {
  tasks: [
    { id: 1, title: 'Read the Server Components documentation' },
    { id: 2, title: 'Check the audit log' },
  ],
  nextId: 3,
});

export async function listTasks(): Promise<Task[]> {
  return [...store.tasks];
}

export async function countTasks(): Promise<number> {
  return store.tasks.length;
}

export async function insertTask(title: string): Promise<Task> {
  const task = { id: store.nextId, title };
  store.nextId += 1;
  store.tasks.push(task);
  return task;
}
```
This stands in for a database. `import 'server-only'` is the guard: if a Client Component ever imports this module (directly or through other files), the build fails instead of shipping the data layer and its secrets to the browser. The functions are `async` because real data access is; Server Components can `await` them directly. In-memory data is shared by all users of this process and lost on restart: it is a teaching device, not a design.

**File: `lib/auth.ts`**
```typescript
import 'server-only';

// Teaching stub. A real app reads the session cookie or token here and throws when there is none.
export async function requireUser(): Promise<{ id: string }> {
  return { id: 'demo-user' };
}
```
Remember: this stub **always lets everyone in**. It exists to show where the check goes (next step).

**File: `app/actions.ts`**
```typescript
'use server';

import { revalidatePath } from 'next/cache';
import { requireUser } from '@/lib/auth';
import { insertTask } from '@/lib/store';

export type AddTaskState = { message: string; ok: boolean };

export async function addTask(_previous: AddTaskState, formData: FormData): Promise<AddTaskState> {
  await requireUser();

  const raw = formData.get('title');
  const title = typeof raw === 'string' ? raw.trim() : '';
  if (title === '' || title.length > 80) {
    return { message: 'Enter a title of 1 to 80 characters.', ok: false };
  }

  await insertTask(title);
  revalidatePath('/');
  return { message: `Added: ${title}`, ok: true };
}
```
`'use server'` at the top of the file marks every export as a Server Function. **A Server Function is a public HTTP endpoint.** The Next.js documentation warns that it can be reached by a direct POST request, not only through your form, so each one must (1) check authentication and authorization (`requireUser()` at the top), (2) validate every input (`FormData` values are `FormDataEntryValue`, a string or a file, so check the type; trim; limit length), and (3) return only what the caller may see. The first parameter `_previous` is the previous state that `useActionState` passes in. `revalidatePath('/')` tells Next.js that the page `/` is out of date so the list refreshes. Next.js also compares the `Origin` header of a Server Action request with the host as a basic defence against cross-site requests, but that is not authentication: a script on your own origin, or any non-browser client, can still call it.

### React step 5. The page, the client parts and the streamed part
**File: `app/layout.tsx`**
```tsx
import type { Metadata } from 'next';
import type { ReactNode } from 'react';
import './globals.css';

export const metadata: Metadata = {
  title: 'SSR lab',
  description: 'Server rendering, hydration and Server Components',
};

export default function RootLayout({ children }: { children: ReactNode }) {
  return (
    <html lang="en">
      <body>{children}</body>
    </html>
  );
}
```
The root layout is required and must contain `<html>` and `<body>`. It is a Server Component: no state, no handlers.

**File: `app/globals.css`**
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

input,
button {
  font: inherit;
  padding: 0.4rem 0.8rem;
}

:focus-visible {
  outline: 3px solid light-dark(#0759aa, #8ec5ff);
  outline-offset: 2px;
}
```

**Predict before you run:** in the browser's "view source" of the finished page, will the task titles be visible as text in the HTML? Will the text of `lib/store.ts` be in any JavaScript file the browser downloads? Write down both answers.

**File: `app/page.tsx`**
```tsx
import { connection } from 'next/server';
import { Suspense } from 'react';
import { listTasks } from '@/lib/store';
import { AddTaskForm } from './_components/AddTaskForm';
import { Clock } from './_components/Clock';
import { Stats } from './_components/Stats';

export default async function Page() {
  await connection();
  const tasks = await listTasks();

  return (
    <main>
      <h1>SSR lab</h1>
      <p>This text was rendered on the server at {new Date().toISOString()}.</p>
      <h2>Tasks</h2>
      <ul>
        {tasks.map((task) => (
          <li key={task.id}>{task.title}</li>
        ))}
      </ul>
      <AddTaskForm />
      <Clock />
      <Suspense fallback={<p>Loading stats...</p>}>
        <Stats />
      </Suspense>
    </main>
  );
}
```
The page is an **`async` function component**: it awaits data directly, with no `useEffect`, no loading state and no API route. `await connection()` tells Next.js "render this on each request, not at build time" (otherwise a page without request-dependent input could be generated once at build). The `Suspense` boundary lets the server send the rest of the page first and stream `Stats` when it is ready.

**Caching in this lesson.** Read the defaults of your Next.js version before you rely on them. This project does **not** set `cacheComponents` in `next.config.ts`, so it uses the "previous" caching model: a route with no request-time input is prerendered at build time and served as static HTML (that is why `connection()` is there), and `fetch` responses and `GET` route handlers are not cached unless you ask. The current Next.js documentation says new apps made with `create-next-app` have Cache Components switched on (`cacheComponents: true`, the `'use cache'` directive); with it on, reading the clock or other request-time data in the page body must happen inside a `Suspense` boundary, so this lesson's `page.tsx` would need to be reshaped. Our data comes from an in-memory store, not from `fetch`, so nothing here is cached by a framework cache.

**File: `app/_components/Stats.tsx`**
```tsx
import { countTasks } from '@/lib/store';

function sleep(milliseconds: number): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve, milliseconds));
}

export async function Stats() {
  await sleep(1500);
  const total = await countTasks();
  return <p>Tasks stored on the server: {total}</p>;
}
```
Another Server Component with an artificial delay of 1.5 seconds standing in for a slow query. It has no `'use client'`, so it is a Server Component by default.

**File: `app/_components/AddTaskForm.tsx`**
```tsx
'use client';

import { useActionState } from 'react';
import { addTask, type AddTaskState } from '../actions';

const initialState: AddTaskState = { message: '', ok: true };

export function AddTaskForm() {
  const [state, action, pending] = useActionState(addTask, initialState);

  return (
    <form action={action}>
      <label htmlFor="title">New task</label>{' '}
      <input id="title" name="title" maxLength={80} required />{' '}
      <button type="submit" disabled={pending}>
        {pending ? 'Adding...' : 'Add task'}
      </button>
      <p role="status">{state.message}</p>
    </form>
  );
}
```
`'use client'` makes this module (and what it imports) part of the browser bundle. `useActionState(action, initialState)` returns the latest state, a wrapped action for `<form action>`, and a `pending` flag. The client **imports** `addTask` but receives only a reference to it: the server code stays on the server and the browser POSTs to it. `maxLength` and `required` help users; they do **not** protect the server, which validates again.

**File: `app/_components/Clock.tsx`**
```tsx
'use client';

import { useEffect, useState } from 'react';

export function Clock() {
  const [now, setNow] = useState<string | null>(null);

  // The time is only known in the browser, so it is set after hydration.
  useEffect(() => {
    setNow(new Date().toLocaleTimeString());
  }, []);

  return <p>Browser time: {now ?? 'loading...'}</p>;
}
```
A Client Component is rendered **twice at first load**: once on the server (to make HTML) and once in the browser (hydration). The two results must match. The clock cannot match (the server and the browser do not have the same time or locale), so the first render prints a placeholder and the effect, which only runs in the browser, sets the real value.

**Diagram 2: Where each React file runs.** Open [301-10-react-server-client-boundary.drawio](../../diagrams/301-10-react-server-client-boundary.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it:
- The left grey box holds the files that run only on the server: the Server Components `app/page.tsx` and `app/_components/Stats.tsx` (blue), the two `server-only` modules `lib/store.ts` and `lib/auth.ts` (green) and the Server Function `app/actions.ts` (yellow).
- The right grey box holds the files marked `'use client'` (red): `Clock.tsx` and `AddTaskForm.tsx`. Only these ship to the browser as code.
- "imports" arrows point from a file to the module it uses; a client file can never import a `server-only` module (the build fails). "HTML + references" is what the page sends to the browser: server-rendered HTML plus references to the client modules. "POST (Server Action)" is the only way the browser reaches `actions.ts`: over the network, as a request.

### React step 6. Run it
In the project folder:
```bash
npm run dev
```
Expected (typical, not yet run): the terminal shows the Next.js version and `http://localhost:3000` (the first run may also print a telemetry notice). The first run may rewrite `tsconfig.json` and create `next-env.d.ts`. Open `http://localhost:3000/` in Chrome or Edge:
- heading "SSR lab", the line "This text was rendered on the server at 2026-..." with an ISO timestamp, a list with "Read the Server Components documentation" and "Check the audit log";
- a form "New task" with an "Add task" button;
- "Browser time: loading..." that becomes a time right away;
- "Loading stats..." for about a second and a half, then "Tasks stored on the server: 2".

### React step 7. Look at what the server sent
Choose "View page source" in the browser (not the DevTools Elements tab, which shows the live DOM). Expected: the task titles appear as **text in the HTML** (that is SSR output); the "Browser time: loading..." paragraph is there too; and near the end you find `<script>` tags that push strings into a global array (typical: `self.__next_f.push(...)`): that is the **RSC payload**, the serialized output of the Server Components plus references to client code. Answer to the prediction: yes for the titles; no for `lib/store.ts`.

Prove the second claim. Stop the server with Ctrl+C, then:
```bash
npm run build
```
Expected output (typical): `next build` compiles, type-checks and prints a route table where `/` is marked dynamic (it was rendered on demand because of `await connection()`). Then search the **browser** files for text that exists only in `lib/store.ts`.

Windows PowerShell:
```powershell
Get-ChildItem .next/static -Recurse -File | Select-String -Pattern "Check the audit log" -SimpleMatch
```
macOS/Linux:
```bash
grep -r "Check the audit log" .next/static
```
Expected: no match. The string lives only in server files (`.next/server`), never in `.next/static`, which is what browsers can download.

### React step 8. A Server Action
In the project folder (after `npm run build` of step 7):
```bash
npm run start
```
(`next start` serves the production build on port 3000; stop it with Ctrl+C when done.) In the page: click "Add task" with an empty box. The browser's `required` stops it. Remove the `required` attribute in DevTools (tab **Elements**, double-click the word `required` on the `<input id="title" ...>` line and press Delete), click again: the message "Enter a title of 1 to 80 characters." appears. That message came from the **server's** validation. Now type "Write the ADR" and press the button: the status line says "Added: Write the ADR", the list shows three tasks, and after the stats delay it says 3. The title box is empty again afterwards, because React resets an uncontrolled form after its action finishes (this also happens after a failed validation, so a real form would return the typed value in its state to refill the field).

### React step 9. A hydration mismatch on purpose
Stop the production server (Ctrl+C), then replace `app/_components/Clock.tsx` with the starter (it prints `new Date().toLocaleTimeString()` directly): copy `exercise/starter/react/app/_components/Clock.tsx` from the source folder over it (Windows: `Copy-Item <source-folder>\exercise\starter\react\app\_components\Clock.tsx app\_components\Clock.tsx -Force`; macOS/Linux: `cp <source-folder>/exercise/starter/react/app/_components/Clock.tsx app/_components/Clock.tsx`), or paste the listing from "Try it (React)". Run `npm run dev` and open the page with the browser console visible (F12, tab **Console**). Expected (typical): a console error such as "Hydration failed because the server rendered text didn't match the client" (the exact wording belongs to React and Next.js; the point is that text rendered at two times differs). The mismatch only appears when the server's text differs from the browser's text, which is very likely (the clock moved on, the time zone or locale may differ) but not guaranteed; reload once or twice if the console stays quiet. Restore the React step 5 file to fix it.

## How it works
**Both.** The request reaches the server, the framework renders the page to HTML and sends it. The browser shows it at once, downloads the JavaScript, then **hydrates**. Hydration only works if the server's HTML and the browser's first render **agree**; anything that differs (`Date.now()`, `Math.random()`, `window` checks, locale formatting, invalid HTML nesting such as a `<div>` inside a `<p>`, a script editing the DOM) is a **hydration mismatch**: a console error, a flash and a layout shift. The cure is the same in both: render the same thing on both sides, and set browser-only values after the first render (`afterNextRender` in Angular, an effect in React).

**Misconception:** "SSR makes the app interactive sooner." It makes **content visible** sooner. Until the JavaScript has loaded and hydrated, buttons can look ready but do nothing. Measure INP and Time to Interactive, not only LCP.

**Angular.**
1. **Server render.** For a `Server` route the engine bootstraps the app, runs the router and the resolvers, **waits until the app is stable**, serializes the DOM and adds a state script with the HTTP responses (the **transfer cache**, so the browser does not fetch again).
2. **Incremental hydration.** A `@defer` block with a `hydrate` trigger (`on interaction`, `on viewport`, `on idle`, `on hover`, `on timer`, `when`, or `never`) is rendered on the server and stays dehydrated in the browser: its JavaScript is not loaded. Earlier events are queued and replayed after hydration.
3. **Render modes.** Prerender is cheapest at run time and least flexible; server render is flexible and costs CPU on every request; client render is simplest and slowest to first content.

**React.**
1. React renders the **Server Components** (`Page`, `Stats`) on the server. For the Client Components (`AddTaskForm`, `Clock`) the server creates a **reference** (module id, export name) and renders them once to HTML so the first paint has content.
2. Because `Stats` is inside `Suspense`, the server sends everything else first, then the finished `Stats` part with a small script that swaps it in (**streaming**).
3. A Server Action call is an HTTP POST: the server runs the function and, because of `revalidatePath`, sends a fresh render.
4. What crosses the server/client boundary must be **serializable** (strings, numbers, plain objects, arrays, dates, promises, Server Functions). `'use client'` marks the **edge of the browser's module graph**: everything that module imports ships to the browser. A Server Component is **not** the same as SSR: SSR components run again in the browser; a Server Component runs only on the server.

### Why this, not that (ADR 10: where to render)
| Option | For | Against |
|---|---|---|
| Client rendering everywhere | One mental model; static hosting only | Slow first content; weak for crawlers and link previews |
| Server rendering everywhere | Fast first content for all pages | CPU cost on every request; personal pages need care; hardest to cache |
| Hybrid per route: prerender what is identical for all, server where fresh, client where personal (the Angular track) | Cheapest rendering for each page | A decision per route to maintain; two environments to test |
| Server Components in a framework (the React track) | Less JavaScript, secrets stay on the server | A framework to adopt, a new mental model, a bigger attack surface, frequent upgrades |

**Decision:** hybrid, route by route, written down next to the routes (`app.routes.server.ts` in Angular) and reviewed whenever a route is added.

## When not to use this
- An application behind a login with no public pages and no SEO need: client rendering is simpler, and the user waits for data anyway.
- A team that cannot run, patch and monitor a Node server. Prerender what you can and host the rest statically.
- A page that is mostly personal or mostly interactive: you pay the render cost on every request (or ship the same JavaScript plus a server) for little gain.
- A widget embedded in another site.

## Failure modes to review
| Failure | What it looks like | Guard |
|---|---|---|
| Browser-only API on the server | The server answers 500 (`window is not defined`, `localStorage is not defined`) | `afterNextRender` or an effect, a platform provider, the `DOCUMENT` token |
| State shared between requests | User A sees something of user B: module-level variables live as long as the server process | Keep per-user state in per-request services; never keep user data in module scope |
| Hydration mismatch | Content flashes or reloads after load; a console message | Same content on both sides; valid HTML; `ngSkipHydration` only as a last resort |
| Personal page cached by a CDN | Another user receives someone else's HTML | `Cache-Control: private` or `no-store` on personal routes; nothing user-specific in prerendered pages |
| Host header attack | Absolute URLs or redirects built from an attacker's `Host` | `security.allowedHosts` set to your real domains (Angular) |
| Secrets in serialized data | Server-only values appear in the HTML state, or a token is passed as a prop to a Client Component | Pass only what the browser may see; `server-only` modules for secrets; leave the transfer cache protections on |
| Server waterfalls and double fetching | `await a(); await b();` in sequence; the same request runs on server and in the browser | `Promise.all` or one `Suspense` per slow part; keep the HTTP transfer cache on |
| Server Function without authorization | Anyone can POST to it | Authenticate, authorize and validate in **every** function; the form's `required` attribute is not validation |
| `'use client'` too high | A layout marked client moves its whole subtree to the browser | Mark the smallest interactive leaf as client |
| Slow server render, memory growth | Time to first byte grows with traffic; the process grows until restarted | A render timeout; cache anonymous pages; no unbounded module-level caches; measure |
| Framework cadence and protocol flaws | Frequent majors; a critical flaw in server decoding (CVE-2025-55182) | Pin versions, read advisories, patch at once, schedule upgrade time (lesson 16) |

## Measurements to take
1. **TTFB and LCP** for one route with the server and for the same page client-rendered, with the lab tools of lesson 09 and in the field.
2. **Server cost:** time to render each server route, CPU and memory under a request rate you can reproduce, 95th percentile latency.
3. **Bytes:** HTML size per route (the transfer state adds bytes) and JavaScript downloaded (Angular: before and after `hydrate` triggers; React: client form only versus everything as a Client Component).
4. **Errors:** server render failures, redirects and hydration errors from your logs (lesson 12); the target for hydration warnings in a normal session is zero.
5. **Cache hit ratio** of any CDN or reverse proxy in front.

## Production checklist
- [ ] Every route has a deliberate render mode, reviewed with the route.
- [ ] The accepted hosts are listed (never `*` unless a proxy in front validates the `Host` header); forwarded headers are trusted only from a reverse proxy you control.
- [ ] Personal routes are client-rendered or server-rendered with `private` or `no-store`; prerendered pages contain nothing user-specific.
- [ ] No browser globals outside `afterNextRender`, effects or platform providers; no per-user data in module scope.
- [ ] No secret, token or internal id is passed to the browser as a prop or in the state script; modules that touch secrets import `server-only` (React).
- [ ] Every Server Function authenticates, authorizes and validates.
- [ ] Security headers and a CSP are set at the server or proxy (lesson 13; in Next.js 16 a per-request nonce is added in `proxy.ts`, which was `middleware.ts` before version 16).
- [ ] The server has a health check, a request timeout, structured logs, a memory limit, and runs as a non-root user.
- [ ] Framework and React packages are patched for all published advisories, and the build runs in CI with the production configuration.

## Try it
Do the exercise of your track.

### Try it (Angular)
Starter file: `exercise/starter/angular/src/app/app.routes.server.ts` (copy it over the project file, or replace the content of your file with this text).

**File: `exercise/starter/angular/src/app/app.routes.server.ts`**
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
1. **Guided:** the starter uses `RenderMode.Client` for every route. Follow the comments and choose the right mode for each route. Predict, for each route, whether the first `curl` response will contain the page text. Then stop any running server, run `npm run build` and `npm run serve:ssr` in the project folder, and run the `curl` checks of "Run it (Angular)" again from a second terminal.
2. **Change:** add a route `about` (a new standalone component `About` with a heading and one paragraph of static text, loaded with `loadComponent` before the `**` route) and prerender it with a matching entry in `app.routes.server.ts`. Then answer in words, without building it: if `tasks/:id` were **prerendered** too (with `getPrerenderParams` returning the ids `1`, `2` and `3` and `fallback: PrerenderFallback.Server`), what would the build need that it does not have, and what is the benefit and the risk of such pages?
3. **Stretch (optional):** design (do not build) the caching rules for these routes behind a CDN: which responses may be shared, which are private, how long, and how a task update would invalidate the cached page.

<details><summary>Solution</summary>

**File: `exercise/solution/angular/src/app/app.routes.server.ts`**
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

### Try it (React)
**Rung 1, guided.** Starter in place (React step 9), run `npm run dev`, find the hydration warning in the console, then fix the component so the first render prints a placeholder and the browser sets the time afterwards. Goal: no hydration warning and the clock still shows the time.

No download? Replace `app/_components/Clock.tsx` with this starter, reproduce the warning, then restore the React step 5 version:
```tsx
'use client';

export function Clock() {
  // TODO 1: the server and the browser print different times, so hydration can fail.
  // Show the time only after hydration (state set in an effect) and print a placeholder first.
  return <p>Browser time: {new Date().toLocaleTimeString()}</p>;
}
```

**Rung 2, change.** Move the `Stats` delay out of the page's critical path differently: add a second `Suspense` section "Recent activity" with its own 3000 ms delay as a new Server Component. Does the first section appear when it is ready or only when both are? Then change the page so both sections start their (fake) work at the same time and explain what a waterfall would have cost.

**Rung 3, stretch (no single answer).** The `addTask` action returns the user's text in a message. Argue whether that is safe, how React escapes it, and what you would change if the message were inserted with `dangerouslySetInnerHTML` (lesson 13). Then design the authorization rule for "delete a task": who may call it, and how does the server know?

<details><summary>Solution (rung 1)</summary>

**File: `app/_components/Clock.tsx`**
```tsx
'use client';

import { useEffect, useState } from 'react';

export function Clock() {
  const [now, setNow] = useState<string | null>(null);

  // The time is only known in the browser, so it is set after hydration.
  useEffect(() => {
    setNow(new Date().toLocaleTimeString());
  }, []);

  return <p>Browser time: {now ?? 'loading...'}</p>;
}
```
The server and the browser both render "loading..." first, so hydration matches; the effect (which never runs on the server) then updates the text. A linter with the React Compiler rules may suggest alternatives for setting state in an effect (for example `useSyncExternalStore` for external values); for a one-time browser-only value this pattern is the documented fallback.
</details>

## Check yourself
1. Which render mode would you give to a marketing page that never changes between deployments, and which to a page showing the signed-in user's tasks? <details><summary>Answer</summary>Prerender for the marketing page; client rendering (or server rendering with `private` caching) for the personal page.</details>
2. Why do the examples set the time in `afterNextRender` (Angular) or in an effect (React) instead of printing `new Date()` in the markup? <details><summary>Answer</summary>The server (or the build) and the browser would print different values, which is a hydration mismatch, and a prerendered page would freeze the build time.</details>
3. A service keeps `let currentUser: User | null` at the top of its file and sets it in a request handler. What is wrong? <details><summary>Answer</summary>The variable is shared by every request handled by the same server process: users can see each other's data. Keep per-request state in request-scoped services.</details>
4. React: why does `addTask` validate although the input has `required` and `maxLength`? <details><summary>Answer</summary>A Server Function is a public endpoint; requests can bypass the form entirely.</details>
5. Angular: what triggers the hydration of `<app-comments />` and what happens to a click that came earlier? <details><summary>Answer</summary>`hydrate on interaction`: a click or key press inside the block. Earlier events are queued and replayed after hydration.</details>

## Common mistakes

### Common mistakes (Angular)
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

### Common mistakes (React)
| Symptom or error text | Cause | Fix |
|---|---|---|
| Typical: a Server Component error about using `useState` or `useEffect` in a Server Component | Missing `'use client'` at the top of a file that needs state | Add the directive to the smallest interactive file |
| Typical: error that a function cannot be passed from a Client Component to a Server Component (or the other way) | Non-serializable prop across the boundary | Pass data, or a Server Function, not a plain function |
| `Module not found: Can't resolve '@/lib/store'` | `paths` missing in `tsconfig.json` | Compare with React step 3 |
| Task list does not update after adding | `revalidatePath('/')` missing, or the page is cached | Check `actions.ts`; check `await connection()` in `page.tsx` |
| Port 3000 already in use | Another dev server is running | Stop it or run `npx next dev -p 3001` |
| `npm.ps1 cannot be loaded` (Windows) | Execution policy | Use `npm.cmd` |

## Best practice
Choose the render mode per route, keep server and browser output identical, run browser-only code after the first render, never keep per-user data in module scope, treat every server function as a public endpoint, and restrict accepted hosts. Source: Angular, Server and hybrid rendering https://angular.dev/guide/ssr , Hydration https://angular.dev/guide/hydration and Incremental hydration https://angular.dev/guide/incremental-hydration ; Next.js, Server and Client Components https://nextjs.org/docs/app/getting-started/server-and-client-components

## Summary
- You rendered pages on the server and hydrated them in the browser, and chose a mode per route.
- You avoided the bugs of a second runtime: browser globals, shared state, mismatches and leaked secrets.
- You saw the two framework answers: render modes with incremental hydration, and Server Components with streaming.

## Next lesson
11. Accessibility at scale: focus management, announcements, keyboard patterns and an audit process that scales across teams.

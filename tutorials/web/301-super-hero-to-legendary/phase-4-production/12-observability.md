---
track: web
level: 301
phase: 4
phase_name: production
lesson: "12"
title: "Observability: errors, logs, traces and privacy"
time: "Angular track 100 to 120 min (break after Angular step 6); React track 80 to 100 min; following both about 3.5 hours"
prerequisites: [web-301.08, web-301.09, angular-201.04, react-201.05]
versions: { node: "26.13.1", npm: "11.20.0", angular: "22.3.0", "typescript (Angular)": "6.0.3", rxjs: "7.8.2", react: "19.3.1", vite: "8.3.8", "typescript (React)": "5.9.3", web-vitals: "6.2.3" }
verified: 2026-12-07 on Windows 11, Node 26.13.1
source: source/web/301-super-hero-to-legendary/phase-4-production/12-observability/
assets: []
---

# 12. Observability: errors, logs, traces and privacy


## What you will be able to do
By the end of this lesson you will be able to:
- explain the signals a front end can emit (errors, logs, traces, field performance) and the three hazards of browser telemetry: untrusted clients, personal data and cost
- build one reporting funnel with redaction, de-duplication and a rate limit, and keep it from ever breaking the app (the funnel is also the place where a kill switch goes)
- propagate the W3C `traceparent` header to your own API so one user action can be followed across services
- produce readable stack traces without publishing your source (hidden source maps)

## Recap
1. In lesson 09 the Web Vitals reporter sent only the path of the page. Why not the full address? <details><summary>Answer</summary>Query strings and fragments can contain personal data or tokens.</details>
2. In lesson 08 why measure budgets in CI **and** users in the field? <details><summary>Answer</summary>A build size is only a proxy; users' devices and networks decide the real experience.</details>

## Why it matters
Your test devices are not your users' devices. A bug that appears on one browser version, one slow network or one rare click order never shows up in development, and you learn about it from a support ticket three weeks later, if at all. When something breaks on a user's device you have no terminal and no debugger: only what the application chose to tell you. **Observability** is the ability to ask new questions about a running system from the data it emits: **errors** (what broke), **logs** (what happened), **traces** (where the time went across services) and **performance in the field** (what users felt).

In the browser this comes with three hazards that servers do not have. The data comes from **untrusted, anonymous clients** (anyone can post garbage to your collector). It can contain **personal data** (a user's e-mail in an error message is a legal problem, not just a bug). And it **costs the user's battery and bandwidth** and your money. A 301 engineer designs the pipeline with limits on all three.

## What you will build
| | Angular track | React track |
|---|---|---|
| Project | `observe-lab` (Angular 22) | `observe-lab` (Vite, React 19) |
| Errors | `GlobalErrorHandler`: redaction, a fingerprint, de-duplication, at most 5 reports a minute | `report(event)` in `src/telemetry/report.ts`: sampling, de-duplication, at most 20 events a minute, redacted page URL; `ErrorBoundary` and React's root callbacks |
| Logs | a structured `Logger` service, remote only for `warn` and above, redacted | global `error` and `unhandledrejection` handlers, in `install.ts` |
| Traces | `traceInterceptor`: a client span per `/api/` call, a `traceparent` header, spans exported in the OTLP/HTTP JSON shape | `tracedFetch`: adds `traceparent` and reports duration and status |
| Field performance | (lesson 09 reports Vitals) | Web Vitals (LCP, INP, CLS) through `web-vitals` |
| Collector | a 70-line Node collector that also fakes the API | a demo backend inside `vite.config.ts` |
| Source maps | production **hidden** source maps | not built here; in Vite, `build.sourcemap: 'hidden'` writes maps without linking them (see the checklist) |

## Before you start
- Follow **one** track, **Angular** or **React**; the other is there to compare. Do the steps of your track, then continue at "How it works".
- Lessons first: 08 (performance budgets), 09 (framework performance) and the 201 error-handling lesson of your framework (Angular 201 lesson 04, React 201 lesson 05). The Angular track builds the reporter by hand on purpose (see the ADR); the React track adds only `web-vitals`.
- Work folder: you create it in step 1 of your track (`$HOME/code101/web301/lesson12-angular` or `lesson12-react`). Nothing is installed globally.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/web/301-super-hero-to-legendary/phase-4-production/12-observability/` (folders `code/angular` and `code/react`; on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).

### What to install
| Tool | Version | Why you need it | Check it works | How to install |
|---|---|---|---|---|
| **Node.js with npm** | Node **26.13.1**, npm **11.20.0** | Runs the collector (Angular), Vite (React), the Angular CLI and `npm install` | `node --version` prints `v26.13.1`; `npm --version` prints `11.20.0` | [Web 101 lesson 01, Step 3 and Step 4](../../101-zero-to-hero/phase-1-html-and-css/01-first-html-page.md#step-3-install-nodejs-it-includes-npm): Windows `winget install --id OpenJS.NodeJS.LTS --version 26.13.1 -e`; macOS and Linux: the installer or archive from [nodejs.org/en/download/archive/v26.13.1](https://nodejs.org/en/download/archive/v26.13.1) |
| **VS Code** (any current release) | not pinned | Edit the files and open the terminals | **Help > About** shows a version | [Web 101 lesson 01, Step 1](../../101-zero-to-hero/phase-1-html-and-css/01-first-html-page.md#step-1-install-vs-code) |
| **A browser** | Angular track: any current browser. React track: Chrome or Edge (the Web Vitals part is checked there) | Shows the lab page and its developer tools | `chrome://version` or `edge://version` shows a version | [Web 101 lesson 01, Step 2](../../101-zero-to-hero/phase-1-html-and-css/01-first-html-page.md#step-2-install-or-check-a-browser) |
| **npm packages** (project-local, installed by `npm install` in the track's step) | Angular track: `@angular/*` 22.3.0, `@angular/cli` 22.3.0, `typescript` 6.0.3, `rxjs` 7.8.2. React track: `react` and `react-dom` 19.3.1, `web-vitals` 6.2.3, `vite` 8.3.8, `typescript` 5.9.3 | The framework, its build tool and the compiler. **Do not** install the Angular CLI globally: the project carries its own | After install, Angular: `npx ng version` lists `Angular CLI: 22.3.0`; React: `npx vite --version` prints `vite/8.3.8` (typical format) | `npm install --no-audit --no-fund` in the project folder |

Ports this lesson uses: **4318** (Angular: collector and fake API), **4200** (Angular dev server), **5173** (React dev server, fixed: the server refuses to start on another port) and **4173** (React `npm run preview`). If a port is busy, find the process and stop it: Windows PowerShell `Get-NetTCPConnection -LocalPort 4318 | Select-Object OwningProcess` then `Stop-Process -Id <that number>`; macOS/Linux `lsof -i :4318` then `kill <PID>` (replace 4318 with the busy port). No `package-lock.json` is supplied: `npm install` creates it. On Windows, if PowerShell says `npm.ps1 cannot be loaded`, write `npm.cmd` and `npx.cmd` in place of `npm` and `npx` (the cause and the permanent fix are in Web 101 lesson 01, Step 4).

## Follow the Angular track
Skip this part if you follow React.

### Angular step 1. Create the folders
Where: a terminal (VS Code: **Terminal > New Terminal**). The folder is created under your home folder.

**File: `terminal in any folder (Windows PowerShell)`**
```powershell
$root = "$HOME/code101/web301/lesson12-angular"
New-Item -ItemType Directory -Force -Path "$root/src/app/telemetry", "$root/server" | Out-Null
Set-Location $root
```

**File: `terminal in any folder (macOS/Linux)`**
```bash
mkdir -p "$HOME/code101/web301/lesson12-angular"/{src/app/telemetry,server}
cd "$HOME/code101/web301/lesson12-angular"
```
Expected: no output. Check with `Get-Location` (PowerShell) or `pwd` (macOS/Linux): the path ends in `lesson12-angular`. Open this folder in VS Code (**File > Open Folder...**, choose `lesson12-angular`) and use **Terminal > New Terminal** from now on: it starts in the project folder. Create every file below with the exact name and path shown (right-click in the Explorer panel > **New File**, type the path such as `src/app/telemetry/config.ts`, paste the content, save with Ctrl+S).

### Angular step 2. Configuration
**File: `package.json`**
```json
{
  "name": "observe-lab",
  "version": "1.0.0",
  "private": true,
  "scripts": {
    "ng": "ng",
    "start": "ng serve --host localhost --port 4200",
    "build": "ng build",
    "collector": "node server/collector.mjs"
  },
  "dependencies": {
    "@angular/common": "22.3.0",
    "@angular/compiler": "22.3.0",
    "@angular/core": "22.3.0",
    "@angular/platform-browser": "22.3.0",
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
Every version is **exact** (no `^`), so your install matches this text. Scripts: `start` runs the Angular dev server on `localhost:4200`; `build` makes the production build; `collector` starts the Node collector of step 7 (`node server/collector.mjs`). `@angular/cli` is a project dependency, so no global `ng` is needed.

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
              "outputHashing": "all",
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
The production `sourceMap` object is the new part. Production code is minified, so a stack trace such as `at e.t (main-3FGH2K.js:1:48211)` is useless. A **source map** translates it back to `file.ts:line`. `"scripts": true` builds maps for JavaScript; `"hidden": true` builds them **without** the `//# sourceMappingURL` comment that tells browsers where to find them, so visitors' developer tools do not load them. You upload the `.map` files to your error service (keyed by release) and **do not deploy them with the site**: published maps hand your readable source to anyone.

**File: `proxy.conf.json`**
```json
{
  "/telemetry": {
    "target": "http://localhost:4318",
    "secure": false
  },
  "/api": {
    "target": "http://localhost:4318",
    "secure": false
  }
}
```
The dev server forwards `/telemetry/...` and `/api/...` to the collector, so the browser sees a single origin and no cross-origin (CORS) settings are needed. In production the same effect comes from your reverse proxy or gateway.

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
`strict` and the extra flags turn on the strictest TypeScript checks; `strictTemplates` makes Angular type-check the HTML templates too; `files: []` plus the `references` entry hands the real compilation to `tsconfig.app.json` (created below).

**File: `src/index.html`**
```html
<!doctype html>
<html lang="en">
<head>
  <meta charset="utf-8">
  <title>Observability lab</title>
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

.row {
  display: flex;
  flex-wrap: wrap;
  gap: 0.75rem;
}

button {
  min-block-size: 2.75rem;
  padding-inline: 1rem;
}
```
`.gitignore` and `tsconfig.app.json` come next, then the install.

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
`.gitignore` keeps `node_modules/`, build output, Angular's cache and `.env` out of Git. `tsconfig.app.json` builds only `src/**/*.ts` and loads no ambient type packages (`"types": []`).

**Install the packages.** In the terminal, in the project folder (`lesson12-angular`), for Windows PowerShell, macOS and Linux:
```bash
npm install --no-audit --no-fund
```
Expected: after some seconds to a few minutes the command ends with a line like `added 2xx packages in 40s` (your count and time differ) and the folder now has `node_modules/` and `package-lock.json`. Check: `npx ng version` prints a block containing `Angular CLI: 22.3.0`. If `npm install` fails with `ETARGET` or `notarget`, the exact version in `package.json` was mistyped: compare it with step 2.

### Angular step 3. Settings, redaction and transport
**File: `src/app/telemetry/config.ts`**
```ts
export const TELEMETRY = {
  service: 'tasks-web',
  release: '1.0.0',
  errorsUrl: '/telemetry/errors',
  logsUrl: '/telemetry/logs',
  tracesUrl: '/telemetry/v1/traces',
  // Only same-origin API calls under this prefix get a trace header and a span.
  tracedPathPrefix: '/api/',
  maxErrorsPerMinute: 5,
  dedupeWindowMs: 60_000,
  // 1 traces every page load. The decision is made once per page load.
  traceSampleRate: 1
} as const;
```
Every number here is a **budget**: how many reports a user may cause, how long a repeated error is suppressed, what share of page loads are traced. `release` is set from your build pipeline in real life (a commit hash): without it, you cannot tell whether an error is new.

**File: `src/app/telemetry/redact.ts`**
```ts
const PATTERNS: readonly (readonly [RegExp, string])[] = [
  [/eyJ[\w-]+\.[\w-]+\.[\w-]+/g, '[token]'],
  [/[\w.+-]+@[\w-]+\.[\w.-]+/g, '[email]'],
  [/\b\d{9,}\b/g, '[number]'],
  [/([?&][^=\s&]+)=[^&\s]*/g, '$1=[value]']
];

// Remove what must never leave the browser: tokens that look like JWTs, e-mail addresses, long numbers and query values.
export function redact(text: string): string {
  return PATTERNS.reduce((result, [pattern, replacement]) => result.replace(pattern, replacement), text);
}

export function redactFields(fields: Record<string, unknown>): Record<string, unknown> {
  return Object.fromEntries(
    Object.entries(fields).map(([key, value]) => [key, typeof value === 'string' ? redact(value) : value])
  );
}
```
Redaction happens **in the browser, before sending**: a pattern list is the last line of defence, not the first (the first is not putting secrets into messages and fields at all). The patterns are applied in order. Example, worked by hand: `redact('GET /api?token=abc&user=bob@example.com')` first replaces the e-mail, giving `GET /api?token=abc&user=[email]`, then the query rule replaces every value, giving `GET /api?token=[value]&user=[value]`. Patterns find **forms**, not meaning: a name, an address or an order number in free text passes through. `redactFields` only cleans string values, so log **flat primitives**, never whole objects.

**File: `src/app/telemetry/transport.ts`**
```ts
// Telemetry must never break the application: every failure here is swallowed.
export function sendJson(url: string, payload: unknown): void {
  try {
    const body = JSON.stringify(payload);
    if (!navigator.sendBeacon(url, new Blob([body], { type: 'application/json' }))) {
      void fetch(url, {
        method: 'POST',
        body,
        keepalive: true,
        headers: { 'Content-Type': 'application/json' }
      }).catch(() => undefined);
    }
  } catch {
    // Nothing to do: losing one report is better than throwing from inside the error handler.
  }
}
```
`navigator.sendBeacon` queues a small POST that the browser delivers even while the page unloads, and it returns `false` if the browser refused to queue it (for example the payload is over the browser's limit, typically 64 kilobytes); then `fetch` with `keepalive` is the fallback. The `try/catch` is not decoration: an error handler that throws creates a loop.

### Angular step 4. Logs and errors
**File: `src/app/telemetry/logger.ts`**
```ts
import { Injectable, isDevMode } from '@angular/core';
import { TELEMETRY } from './config';
import { redact, redactFields } from './redact';
import { sendJson } from './transport';

export type LogLevel = 'debug' | 'info' | 'warn' | 'error';

const ORDER: Record<LogLevel, number> = { debug: 0, info: 1, warn: 2, error: 3 };
const MINIMUM_REMOTE_LEVEL: LogLevel = 'warn';

// Structured logging: a short constant message plus flat fields. Never put secrets or whole objects in either.
@Injectable({ providedIn: 'root' })
export class Logger {
  debug(message: string, fields?: Record<string, unknown>): void {
    this.log('debug', message, fields);
  }

  info(message: string, fields?: Record<string, unknown>): void {
    this.log('info', message, fields);
  }

  warn(message: string, fields?: Record<string, unknown>): void {
    this.log('warn', message, fields);
  }

  error(message: string, fields?: Record<string, unknown>): void {
    this.log('error', message, fields);
  }

  private log(level: LogLevel, message: string, fields: Record<string, unknown> = {}): void {
    if (isDevMode()) {
      console[level](message, fields);
    }
    if (ORDER[level] >= ORDER[MINIMUM_REMOTE_LEVEL]) {
      sendJson(TELEMETRY.logsUrl, {
        service: TELEMETRY.service,
        release: TELEMETRY.release,
        level,
        message: redact(message),
        fields: redactFields(fields),
        path: location.pathname,
        time: new Date().toISOString()
      });
    }
  }
}
```
The level decides **where** a line goes: everything to the developer console in development, only `warn` and `error` over the network. A constant message (`'request failed'`) with variable data in `fields` lets a server group and count lines; a message built with `${...}` makes every line unique and unsearchable.

**File: `src/app/telemetry/error-handler.ts`**
```ts
import { ErrorHandler, Injectable } from '@angular/core';
import { TELEMETRY } from './config';
import { redact } from './redact';
import { sendJson } from './transport';

interface NormalisedError {
  readonly name: string;
  readonly message: string;
  readonly stack: string;
}

function normalise(error: unknown): NormalisedError {
  if (error instanceof Error) {
    return { name: error.name, message: error.message, stack: error.stack ?? '' };
  }
  return { name: 'NonError', message: String(error), stack: '' };
}

// A small stable hash (djb2): the same error from the same place gets the same fingerprint, so a server can group them.
function fingerprintOf(text: string): string {
  let value = 5381;
  for (let index = 0; index < text.length; index += 1) {
    value = ((value << 5) + value + text.charCodeAt(index)) | 0;
  }
  return (value >>> 0).toString(16);
}

@Injectable()
export class GlobalErrorHandler implements ErrorHandler {
  private readonly lastSent = new Map<string, number>();
  private windowStart = 0;
  private sentInWindow = 0;

  handleError(error: unknown): void {
    // Keep Angular's default behaviour: the error stays visible in the developer console.
    console.error(error);
    try {
      this.report(error);
    } catch {
      // The error handler must never throw.
    }
  }

  private report(error: unknown): void {
    const { name, message, stack } = normalise(error);
    const safeMessage = redact(message);
    const firstFrame = stack.split('\n')[1]?.trim() ?? '';
    const fingerprint = fingerprintOf(`${name}|${safeMessage}|${firstFrame}`);
    const now = Date.now();

    const last = this.lastSent.get(fingerprint);
    if (last !== undefined && now - last < TELEMETRY.dedupeWindowMs) {
      return;
    }
    this.lastSent.set(fingerprint, now);

    if (now - this.windowStart > 60_000) {
      this.windowStart = now;
      this.sentInWindow = 0;
    }
    if (this.sentInWindow >= TELEMETRY.maxErrorsPerMinute) {
      return;
    }
    this.sentInWindow += 1;

    sendJson(TELEMETRY.errorsUrl, {
      service: TELEMETRY.service,
      release: TELEMETRY.release,
      name,
      message: safeMessage,
      stack: redact(stack),
      fingerprint,
      path: location.pathname,
      time: new Date(now).toISOString()
    });
  }
}
```
How this behaves, in order:
1. `handleError` is called by Angular for errors in templates, event handlers, lifecycle hooks and (through `provideBrowserGlobalErrorListeners()`) for uncaught window errors and unhandled promise rejections.
2. `normalise` handles things people `throw` that are not `Error` objects (strings, objects).
3. The **fingerprint** hashes the name, the redacted message and the first stack frame. Two errors with the same fingerprint are the same bug.
4. **De-duplication:** the same fingerprint is not sent twice within `dedupeWindowMs` (one minute). A render loop that throws 60 times a second must not turn into 3,600 requests a minute.
5. **Rate limit:** at most `maxErrorsPerMinute` different errors per minute per tab.
6. `redact` is applied to the message and the stack (stack traces can contain URLs with query values).

**Break point.** Errors and logs are done. Tracing is next.

### Angular step 5. Traces
**File: `src/app/telemetry/trace.ts`**
```ts
import { TELEMETRY } from './config';
import { sendJson } from './transport';

export interface FinishedSpan {
  readonly traceId: string;
  readonly spanId: string;
  readonly name: string;
  readonly startMs: number;
  readonly endMs: number;
  readonly attributes: Record<string, string | number>;
  readonly error: boolean;
}

// Decided once per page load, so a trace is either complete or absent.
export const tracingEnabled = Math.random() < TELEMETRY.traceSampleRate;

function randomHex(bytes: number): string {
  const data = crypto.getRandomValues(new Uint8Array(bytes));
  return Array.from(data, (byte) => byte.toString(16).padStart(2, '0')).join('');
}

export const newTraceId = (): string => randomHex(16);
export const newSpanId = (): string => randomHex(8);

// W3C Trace Context: version-traceid-parentid-flags. Flags 01 means "sampled".
export const traceparent = (traceId: string, spanId: string): string => `00-${traceId}-${spanId}-01`;

const pending: FinishedSpan[] = [];

export function recordSpan(span: FinishedSpan): void {
  pending.push(span);
  if (pending.length >= 10) {
    flushSpans();
  }
}

export function flushSpans(): void {
  if (pending.length === 0) {
    return;
  }
  sendJson(TELEMETRY.tracesUrl, toOtlpJson(pending.splice(0, pending.length)));
}

export function startTracing(): void {
  setInterval(flushSpans, 5000);
  document.addEventListener('visibilitychange', () => {
    if (document.visibilityState === 'hidden') {
      flushSpans();
    }
  });
}

type AnyValue = { stringValue: string } | { intValue: string };

function attribute(key: string, value: string | number): { key: string; value: AnyValue } {
  return { key, value: typeof value === 'number' ? { intValue: String(value) } : { stringValue: value } };
}

const toUnixNano = (ms: number): string => (BigInt(Math.round(ms)) * 1_000_000n).toString();

// The OTLP/HTTP JSON shape: resource, scope, spans. Ids are hex strings, times are nanoseconds as decimal strings,
// kind 3 is CLIENT; status code 0 is unset (instrumentation leaves a successful call unset) and 2 is ERROR.
function toOtlpJson(spans: FinishedSpan[]): unknown {
  return {
    resourceSpans: [
      {
        resource: {
          attributes: [attribute('service.name', TELEMETRY.service), attribute('service.version', TELEMETRY.release)]
        },
        scopeSpans: [
          {
            scope: { name: 'tasks-web.http' },
            spans: spans.map((span) => ({
              traceId: span.traceId,
              spanId: span.spanId,
              name: span.name,
              kind: 3,
              startTimeUnixNano: toUnixNano(span.startMs),
              endTimeUnixNano: toUnixNano(span.endMs),
              attributes: Object.entries(span.attributes).map(([key, value]) => attribute(key, value)),
              status: { code: span.error ? 2 : 0 }
            }))
          }
        ]
      }
    ]
  };
}
```
Vocabulary: a **trace** is the story of one user action across systems; a **span** is one timed step of it; a span has a **trace id** (shared by the whole story, 16 random bytes as 32 hex characters) and a **span id** (8 bytes, 16 hex characters). The `traceparent` header (W3C Trace Context) hands the trace id and the caller's span id to the server, which creates its spans **as children of ours**; the backend and the browser then show up in one trace. Spans are buffered and sent in batches (10 spans, or every 5 seconds, or when the page is hidden) so that a busy page does not send one request per call. Times are converted with `BigInt` because nanoseconds since 1970 exceed the exact integer range of a JavaScript `number`.

**File: `src/app/telemetry/trace.interceptor.ts`**
```ts
import { HttpErrorResponse, HttpInterceptorFn, HttpResponse } from '@angular/common/http';
import { tap } from 'rxjs';
import { TELEMETRY } from './config';
import { newSpanId, newTraceId, recordSpan, traceparent, tracingEnabled } from './trace';

// One client span per same-origin API call, and a traceparent header so the server can join the same trace.
// Cross-origin and third-party URLs are left alone: they must not learn your trace ids.
export const traceInterceptor: HttpInterceptorFn = (request, next) => {
  if (!tracingEnabled || !request.url.startsWith(TELEMETRY.tracedPathPrefix)) {
    return next(request);
  }

  const traceId = newTraceId();
  const spanId = newSpanId();
  const startMs = Date.now();
  const path = request.url.split('?')[0];

  const finish = (error: boolean, status: number): void => {
    recordSpan({
      traceId,
      spanId,
      name: `${request.method} ${path}`,
      startMs,
      endMs: Date.now(),
      attributes: { 'http.request.method': request.method, 'url.path': path, 'http.response.status_code': status },
      error
    });
  };

  return next(request.clone({ setHeaders: { traceparent: traceparent(traceId, spanId) } })).pipe(
    tap({
      next: (event) => {
        if (event instanceof HttpResponse) {
          finish(false, event.status);
        }
      },
      error: (error: unknown) => finish(true, error instanceof HttpErrorResponse ? error.status : 0)
    })
  );
};
```
The span name is `GET /api/tasks`, built **without the query string**: span names must have low cardinality (a bounded set of values), otherwise your tracing backend fills with millions of unique names. The attribute names (`http.request.method`, `url.path`, `http.response.status_code`) follow OpenTelemetry's semantic conventions for HTTP. An error response (4xx or 5xx) or a network failure marks the span as an error with status 0 for "no response".

### Angular step 6. The page and the application configuration
**File: `src/main.ts`**
```ts
import { bootstrapApplication } from '@angular/platform-browser';
import { appConfig } from './app/app.config';
import { App } from './app/app';

bootstrapApplication(App, appConfig)
  .catch((err) => console.error(err));
```

**File: `src/app/app.ts`**
```ts
import { HttpErrorResponse, HttpClient } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { Logger } from './telemetry/logger';

@Component({
  selector: 'app-root',
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './app.html'
})
export class App {
  private readonly http = inject(HttpClient);
  private readonly logger = inject(Logger);
  protected readonly result = signal('Nothing requested yet.');

  protected load(path: string): void {
    this.http.get<unknown>(path).subscribe({
      next: (body) => {
        this.result.set(`OK: ${JSON.stringify(body)}`);
        this.logger.info('request ok', { path });
      },
      error: (error: HttpErrorResponse) => {
        this.result.set(`Failed with status ${error.status}`);
        this.logger.error('request failed', { path, status: error.status });
      }
    });
  }

  protected crash(): void {
    throw new Error('Demo failure in a click handler for user bob@example.com');
  }
}
```

**File: `src/app/app.html`**
```html
<main>
  <h1>Observability lab</h1>
  <p>Press a button, then look at the collector terminal.</p>
  <div class="row">
    <button type="button" (click)="load('/api/tasks')">Load tasks</button>
    <button type="button" (click)="load('/api/slow')">Slow request</button>
    <button type="button" (click)="load('/api/fail')">Failing request</button>
    <button type="button" (click)="crash()">Throw an error</button>
  </div>
  <p aria-live="polite">{{ result() }}</p>
</main>
```

**File: `src/app/app.config.ts`**
```ts
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { ApplicationConfig, ErrorHandler, provideAppInitializer, provideBrowserGlobalErrorListeners } from '@angular/core';
import { GlobalErrorHandler } from './telemetry/error-handler';
import { startTracing } from './telemetry/trace';
import { traceInterceptor } from './telemetry/trace.interceptor';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    { provide: ErrorHandler, useClass: GlobalErrorHandler },
    provideHttpClient(withInterceptors([traceInterceptor])),
    provideAppInitializer(startTracing)
  ]
};
```
`{ provide: ErrorHandler, useClass: GlobalErrorHandler }` replaces Angular's default handler. `provideBrowserGlobalErrorListeners()` routes uncaught browser errors and unhandled promise rejections **into** `ErrorHandler`, which is what makes one handler enough.

### Angular step 7. The collector
**File: `server/collector.mjs`**
```js
// A tiny local collector and fake API for the lesson. It prints one JSON line per request it understands.
import { createServer } from 'node:http';

const port = 4318;
const maxBytes = 64 * 1024;

function summarise(path, data) {
  if (path === '/telemetry/errors') {
    return { kind: 'error', name: data.name, message: data.message, fingerprint: data.fingerprint, path: data.path };
  }
  if (path === '/telemetry/logs') {
    return { kind: 'log', level: data.level, message: data.message, fields: data.fields };
  }
  const spans = data.resourceSpans?.[0]?.scopeSpans?.[0]?.spans ?? [];
  return {
    kind: 'trace',
    spans: spans.map((span) => ({ name: span.name, traceId: span.traceId, status: span.status?.code }))
  };
}

function receive(request, response, path) {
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
      const data = JSON.parse(Buffer.concat(chunks).toString('utf8'));
      // JSON.stringify escapes newlines, so a client cannot forge extra log lines.
      console.log(JSON.stringify(summarise(path, data)));
      response.writeHead(204).end();
    } catch {
      response.writeHead(400).end();
    }
  });
}

function api(request, response, path) {
  console.log(JSON.stringify({ kind: 'api', path, traceparent: request.headers['traceparent'] ?? null }));
  const send = (status, body) => {
    response.writeHead(status, { 'Content-Type': 'application/json' }).end(JSON.stringify(body));
  };
  if (path === '/api/tasks') {
    send(200, [{ id: 1, title: 'Write the OpenAPI file' }, { id: 2, title: 'Seed the database' }]);
  } else if (path === '/api/slow') {
    setTimeout(() => send(200, { ok: true }), 1200);
  } else if (path === '/api/fail') {
    send(500, { title: 'Simulated failure' });
  } else {
    send(404, { title: 'Not found' });
  }
}

const receivers = new Set(['/telemetry/errors', '/telemetry/logs', '/telemetry/v1/traces']);

createServer((request, response) => {
  const { pathname } = new URL(request.url ?? '/', 'http://localhost');
  if (request.method === 'POST' && receivers.has(pathname)) {
    receive(request, response, pathname);
  } else if (request.method === 'GET' && pathname.startsWith('/api/')) {
    api(request, response, pathname);
  } else {
    response.writeHead(404).end();
  }
}).listen(port, 'localhost', () => {
  console.log(`Collector and fake API on http://localhost:${port}`);
});
```
Everything the browser sends is **untrusted input**: the collector accepts three exact paths, caps the body at 64 kB, parses defensively (a bad body gives 400, not a crash) and prints only chosen fields as escaped JSON. A real collector adds authentication of the *application* (not the user), rate limits per client and schema validation. In production you would run an OpenTelemetry Collector (which accepts exactly this `/v1/traces` JSON on port 4318) or send to a vendor.

### Run it (Angular)
You need two terminals, both in the project folder `lesson12-angular`. Open terminal 1 with **Terminal > New Terminal**; later open terminal 2 with the **+** button of the terminal panel (or **Terminal > New Terminal** again), which also starts in the project folder.

Terminal 1, start the collector:
```bash
npm run collector
```
Expected:
```text
Collector and fake API on http://localhost:4318
```
Terminal 2, start the dev server:
```bash
npm start
```
Expected: a build summary ending with a line like `Application bundle generation complete.` and `Local: http://localhost:4200/` (typical text; Angular's wording may vary). Open http://localhost:4200/ in your browser and keep the browser and terminal 1 visible side by side. Stop either server later with **Ctrl+C** in its terminal. If `npm start` reports that port 4200 is in use (typical message), stop the other program (see the ports note in "Before you start") and start it again.

**Predict first:** you press **Throw an error** twice in a row within a few seconds. How many `"kind":"error"` lines appear in terminal 1, and what does the `message` field contain?

Expected behaviour (derived from the code; ids and times differ on your machine):
1. **Load tasks:** the page shows `OK: [{"id":1,"title":"Write the OpenAPI file"},{"id":2,"title":"Seed the database"}]`. Terminal 1 prints an `api` line whose `traceparent` is a string like `00-<32 hex characters>-<16 hex characters>-01` (the trace id and the span id of this request). Within about five seconds (or at once if you switch tabs) a `trace` line appears with one span named `GET /api/tasks` and `"status":0` (unset: the instrumentation does not claim success), and the span's `traceId` equals the middle part of that `traceparent`.
2. **Slow request:** the same, but the page answers after about 1.2 seconds; the span covers that time.
3. **Failing request:** the page shows `Failed with status 500`; terminal 1 prints an `api` line, at once a `log` line `{"kind":"log","level":"error","message":"request failed","fields":{"path":"/api/fail","status":500}}`, and, after up to five seconds, a `trace` line with `"status":2`. `info` messages ("request ok") are **not** sent: below the `warn` threshold.
4. **Throw an error:** the browser console shows the error; terminal 1 prints one `error` line whose `message` is `Demo failure in a click handler for user [email]` (the address was redacted before it left the browser) and whose `fingerprint` is a short hexadecimal string. Pressing the button again within a minute prints **nothing new**: same fingerprint, de-duplicated. The answer to the prediction is therefore one line.

Production build with hidden source maps. In a terminal in the project folder (stop the dev server with Ctrl+C first or use a third terminal):
```bash
npm run build
```
Expected: a successful build that ends with an output location line (`Output location: .../dist/tasks-app`; typical). In the output folder you should find `.js.map` files next to the JavaScript, and the JavaScript files should **not** end with a `//# sourceMappingURL=` comment. Check on macOS/Linux:
```bash
ls dist/tasks-app/browser | grep -c "\.map$"
tail -c 120 dist/tasks-app/browser/main-*.js
```
Windows PowerShell:
```powershell
(Get-ChildItem dist/tasks-app/browser -Filter *.map).Count
Select-String -Path dist/tasks-app/browser/main-*.js -Pattern 'sourceMappingURL'
```
The count is greater than 0 (exact names and numbers are yours); the `tail` output does not contain `sourceMappingURL`, and `Select-String` prints nothing. Upload these maps to your error service and **exclude them from the deployed web root**. Stop the collector with Ctrl+C when you are done.

## Follow the React track
Skip this part if you follow Angular. Tests are not part of this track.

### React step 1. Decide what to collect (and what not)
| Signal | Collect | Never collect |
|---|---|---|
| Errors | Error name, message (truncated), stack (truncated), component stack, app version, redacted page, time | User input, form values, tokens, full URLs with query strings, cookies |
| Web Vitals | Metric name, value, rating (`good`, `needs-improvement`, `poor`), page, app version | Anything identifying a person |
| Requests | Method and path, status, duration, trace id | Request or response bodies, headers other than the trace id |

Rules for every event: **minimise** (only what you will act on), **redact** (URLs lose query and hash), **limit** (rate, size, retention), **inform** (privacy notice and, where the law requires it, consent: ask your legal contact; this lesson sends no user identifier and no cookies). In production, buying a service (an error-reporting SaaS, or OpenTelemetry plus your own backend) is usually better than building a collector; building a tiny one here shows the data model and the risks.

### React step 2. Folders and project files
Where: a terminal (VS Code: **Terminal > New Terminal**).

Windows PowerShell:
```powershell
New-Item -ItemType Directory -Force "$HOME/code101/web301/lesson12-react/src/telemetry"
Set-Location "$HOME/code101/web301/lesson12-react"
```
macOS/Linux:
```bash
mkdir -p "$HOME/code101/web301/lesson12-react/src/telemetry"
cd "$HOME/code101/web301/lesson12-react"
```
Expected: no output from `mkdir`/`cd` (PowerShell prints the folder it created). Open the folder in VS Code (**File > Open Folder...**, choose `lesson12-react`) and open its terminal (**Terminal > New Terminal**). Create each file below at the exact path shown and save it.

Four TypeScript and Git configuration files first.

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
`tsconfig.json` only points at the two real configurations: `tsconfig.app.json` checks the browser code in `src` (strict mode, JSX, Vite's client types) and `tsconfig.node.json` checks `vite.config.ts`, which runs in Node (hence the `node` types). `"noEmit": true` means `tsc` only checks; Vite produces the output. The `@/*` path alias is declared but not used in this lesson.

**File: `package.json`**
```json
{
  "name": "observe-lab",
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
    "react-dom": "19.3.1",
    "web-vitals": "6.2.3"
  },
  "devDependencies": {
    "@types/node": "26.6.6",
    "@types/react": "19.3.0",
    "@types/react-dom": "19.3.0",
    "@vitejs/plugin-react": "6.3.0",
    "typescript": "5.9.3",
    "vite": "8.3.8"
  }
}
```
Every version is **exact** (no `^`). `"type": "module"` makes `.js`/`.ts` config files ES modules; `build` runs the TypeScript check (`tsc -b`) before Vite builds. `@types/node` is there for the `node:http` types used in `vite.config.ts`.

**Install the packages.** In the terminal, in the project folder (`lesson12-react`), for Windows PowerShell, macOS and Linux:
```bash
npm install --no-audit --no-fund
```
Expected: the command ends with a line like `added 1xx packages in 20s` (your count and time differ) and creates `node_modules/` and `package-lock.json`. Check: `npx vite --version` prints a line starting `vite/8.3.8` (typical format). If it fails with `ETARGET`, compare the versions with this `package.json`.

**File: `index.html`**
```html
<!doctype html>
<html lang="en">
  <head>
    <meta charset="UTF-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>Observability lab</title>
  </head>
  <body>
    <div id="root"></div>
    <script type="module" src="/src/main.tsx"></script>
  </body>
</html>
```

### React step 3. The stand-in backend
**File: `vite.config.ts`**
```typescript
import type { IncomingMessage, ServerResponse } from 'node:http';
import react from '@vitejs/plugin-react';
import { defineConfig, type Connect, type Plugin } from 'vite';

const maxBody = 10_000;

// Receives telemetry events and prints one line per event. A stand-in for a real collector.
function collect(request: IncomingMessage, response: ServerResponse): void {
  if (request.method !== 'POST') {
    response.statusCode = 405;
    response.end();
    return;
  }
  const chunks: Buffer[] = [];
  let size = 0;
  request.on('data', (chunk: Buffer) => {
    size += chunk.length;
    if (size <= maxBody) chunks.push(chunk);
  });
  request.on('end', () => {
    if (size > maxBody) {
      response.statusCode = 413;
      response.end();
      return;
    }
    try {
      // Parsing and printing again keeps one event on one line, whatever the client sent.
      const event: unknown = JSON.parse(Buffer.concat(chunks).toString('utf8'));
      console.log(`[telemetry] ${JSON.stringify(event)}`);
      response.statusCode = 204;
    } catch {
      response.statusCode = 400;
    }
    response.end();
  });
}

function ping(request: IncomingMessage, response: ServerResponse): void {
  const header = request.headers.traceparent;
  console.log(`[api] /api/ping traceparent=${JSON.stringify(header ?? 'none')}`);
  setTimeout(() => {
    response.setHeader('content-type', 'application/json');
    response.end(JSON.stringify({ ok: true }));
  }, 150);
}

function fail(request: IncomingMessage, response: ServerResponse): void {
  const header = request.headers.traceparent;
  console.log(`[api] /api/fail traceparent=${JSON.stringify(header ?? 'none')}`);
  response.statusCode = 500;
  response.end();
}

function register(middlewares: Connect.Server): void {
  middlewares.use('/telemetry', collect);
  middlewares.use('/api/ping', ping);
  middlewares.use('/api/fail', fail);
}

function demoBackend(): Plugin {
  return {
    name: 'demo-backend',
    configureServer(server) {
      register(server.middlewares);
    },
    configurePreviewServer(server) {
      register(server.middlewares);
    },
  };
}

export default defineConfig({
  plugins: [react(), demoBackend()],
  server: { host: 'localhost', port: 5173, strictPort: true },
});
```
This plugin adds three routes to Vite's dev and preview servers. It is only a teaching tool: it is **not** how to build a collector. But look at what even this toy does, because a real one must do it too: it accepts only POST; it **caps the body at 10,000 bytes** (answer 413) so one client cannot send gigabytes; it parses JSON and prints it again with `JSON.stringify` so a crafted message with line breaks cannot forge extra log lines (**log injection**); and it quotes the header value it logs. A production collector additionally needs rate limiting per client, retention rules and access control to the stored data.

### React step 4. Send events safely
**Predict before you run:** you will click "Throw while rendering", then "Try again", then "Throw while rendering" again within a minute. The same message is reported twice. How many lines should reach the collector, and what in the code makes it so? Write it down, then read `report`.

**File: `src/telemetry/report.ts`**
```typescript
export const telemetry = {
  endpoint: '/telemetry',
  appVersion: '1.0.0',
  sampleRate: 1,
};

export type TelemetryEvent = {
  type: 'error' | 'web-vital' | 'request';
  name: string;
  message?: string;
  stack?: string;
  componentStack?: string;
  value?: number;
  rating?: string;
  status?: number;
  durationMs?: number;
  traceId?: string;
};

const maxPerMinute = 20;
const sessionSampled = Math.random() < telemetry.sampleRate;
const seenErrors = new Set<string>();
let windowStart = Date.now();
let sentInWindow = 0;

// Keep the address but drop the query string and the hash: they can carry tokens and personal data.
export function redactUrl(raw: string): string {
  try {
    const url = new URL(raw, window.location.origin);
    return `${url.origin}${url.pathname}`;
  } catch {
    return 'invalid-url';
  }
}

export function truncate(value: string, max = 500): string {
  return value.length > max ? `${value.slice(0, max)}...` : value;
}

export function report(event: TelemetryEvent): void {
  if (event.type !== 'error' && !sessionSampled) return;

  const now = Date.now();
  if (now - windowStart > 60_000) {
    windowStart = now;
    sentInWindow = 0;
    seenErrors.clear();
  }
  if (event.type === 'error') {
    const key = event.message ?? event.name;
    if (seenErrors.has(key)) return;
    seenErrors.add(key);
  }
  if (sentInWindow >= maxPerMinute) return;
  sentInWindow += 1;

  const body = JSON.stringify({
    ...event,
    appVersion: telemetry.appVersion,
    page: redactUrl(window.location.href),
    at: new Date().toISOString(),
  });
  const queued = navigator.sendBeacon(
    telemetry.endpoint,
    new Blob([body], { type: 'application/json' }),
  );
  if (!queued) {
    void fetch(telemetry.endpoint, {
      method: 'POST',
      headers: { 'content-type': 'application/json' },
      body,
      keepalive: true,
    }).catch(() => undefined);
  }
}
```
Reading it in order: **sampling** decides once per page load whether this session sends vitals and requests (errors are always eligible; `sampleRate: 1` means everyone while you are learning, a real app lowers it for high-volume signals). **Windowing** resets a counter and the set of seen errors every minute. **De-duplication** keys an error by its message, so the same failure reported by two paths (or by a render loop) is sent once a minute: without this a render error in a loop can send thousands of events and become a denial of service against your own collector. **Rate limit**: at most 20 events a minute. **Redaction**: `redactUrl` keeps origin and path but drops `?query` and `#hash`. **Sending**: `navigator.sendBeacon` queues a POST that survives page unload (the moment Web Vitals are ready); if the browser refuses it, `fetch` with `keepalive: true` is the fallback.

Why not `console.error` plus a log service reading the console? Browsers' consoles live on the user's machine. Telemetry must leave it deliberately.

**File: `src/telemetry/install.ts`**
```typescript
import { onCLS, onINP, onLCP, type Metric } from 'web-vitals';
import { report, truncate } from './report';

export function reportError(source: string, error: unknown, componentStack?: string): void {
  const problem = error instanceof Error ? error : new Error(String(error));
  report({
    type: 'error',
    name: `${source}:${problem.name}`,
    message: truncate(problem.message),
    stack: truncate(problem.stack ?? ''),
    componentStack: componentStack ? truncate(componentStack) : undefined,
  });
}

export function installGlobalHandlers(): void {
  window.addEventListener('error', (event) => {
    reportError('window.error', event.error ?? event.message);
  });
  window.addEventListener('unhandledrejection', (event) => {
    reportError('unhandledrejection', event.reason);
  });
}

function reportVital(metric: Metric): void {
  report({
    type: 'web-vital',
    name: metric.name,
    value: Math.round(metric.value * 1000) / 1000,
    rating: metric.rating,
  });
}

export function installWebVitals(): void {
  onCLS(reportVital);
  onINP(reportVital);
  onLCP(reportVital);
}
```
- JavaScript can throw anything (a string, an object); `reportError` turns it into an `Error` so the shape is always the same.
- `error` events cover uncaught exceptions (including those in event handlers); `unhandledrejection` covers promises nobody handled.
- `onCLS`, `onINP`, `onLCP` come from the Google `web-vitals` library. Each calls your function when its value is ready; some only report when the user leaves or hides the page. The library's own documentation lists the metrics and thresholds.

**File: `src/telemetry/trace.ts`**
```typescript
import { report } from './report';

function randomHex(bytes: number): string {
  const values = new Uint8Array(bytes);
  crypto.getRandomValues(values);
  return Array.from(values, (value) => value.toString(16).padStart(2, '0')).join('');
}

// W3C Trace Context: version "00", 16-byte trace id, 8-byte span id, flags "01" (sampled).
export function newTraceparent(): { traceId: string; header: string } {
  const traceId = randomHex(16);
  return { traceId, header: `00-${traceId}-${randomHex(8)}-01` };
}

// Only paths on our own origin: a trace header must not be sent to third parties.
export async function tracedFetch(path: string, init: RequestInit = {}): Promise<Response> {
  if (!path.startsWith('/')) throw new Error('tracedFetch only accepts same-origin paths');

  const { traceId, header } = newTraceparent();
  const headers = new Headers(init.headers);
  headers.set('traceparent', header);
  const name = `${init.method ?? 'GET'} ${path}`;
  const started = performance.now();

  try {
    const response = await fetch(path, { ...init, headers });
    report({
      type: 'request',
      name,
      status: response.status,
      durationMs: Math.round(performance.now() - started),
      traceId,
    });
    return response;
  } catch (error) {
    report({
      type: 'request',
      name,
      status: 0,
      durationMs: Math.round(performance.now() - started),
      traceId,
    });
    throw error;
  }
}
```
The `traceparent` header (W3C Trace Context) has four dash-separated parts: version `00`, a 32-hex-digit trace id, a 16-hex-digit span id, and flags (`01` means "sampled"). Any backend that understands the standard (OpenTelemetry's default propagator does) will continue the same trace id in its own logs and spans. Two details matter: random bytes come from `crypto.getRandomValues`, not `Math.random`; and `tracedFetch` refuses absolute URLs, because sending a trace header to a third-party origin leaks your trace ids and, cross-origin, forces an extra permission check (a CORS preflight) that the third party may reject.

### React step 5. UI for errors
**File: `src/ErrorBoundary.tsx`**
```tsx
import { Component, type ReactNode } from 'react';

type ErrorBoundaryProps = { children: ReactNode; onReset?: () => void };
type ErrorBoundaryState = { failed: boolean };

// Shows a fallback. Reporting happens once, in the root options (see main.tsx).
export class ErrorBoundary extends Component<ErrorBoundaryProps, ErrorBoundaryState> {
  state: ErrorBoundaryState = { failed: false };

  static getDerivedStateFromError(): ErrorBoundaryState {
    return { failed: true };
  }

  reset = () => {
    this.setState({ failed: false });
    this.props.onReset?.();
  };

  render() {
    if (this.state.failed) {
      return (
        <div role="alert">
          <p>Something went wrong in this part of the page. The problem was reported.</p>
          <button type="button" onClick={this.reset}>
            Try again
          </button>
        </div>
      );
    }
    return this.props.children;
  }
}
```
The boundary has **one job**: show a fallback and offer a way back. It does not report; React 19 does that through the root callbacks below. Keeping the two apart means a boundary can be reused anywhere without sending an event each time. The fallback has `role="alert"` so assistive technology announces it, and the message does not blame the user.

**File: `src/App.tsx`**
```tsx
import { useState } from 'react';
import { ErrorBoundary } from './ErrorBoundary';
import { tracedFetch } from './telemetry/trace';

function Bomb({ armed }: { armed: boolean }) {
  if (armed) throw new Error('Render failed on purpose');
  return <p>The widget is fine.</p>;
}

export default function App() {
  const [armed, setArmed] = useState(false);
  const [result, setResult] = useState('No request yet.');

  async function call(path: string) {
    const response = await tracedFetch(path);
    setResult(`${path} answered ${response.status}`);
  }

  return (
    <main>
      <h1>Observability lab</h1>
      <ErrorBoundary onReset={() => setArmed(false)}>
        <Bomb armed={armed} />
      </ErrorBoundary>
      <p className="buttons">
        <button type="button" onClick={() => setArmed(true)}>
          Throw while rendering
        </button>
        <button
          type="button"
          onClick={() => {
            throw new Error('Click handler failed on purpose');
          }}
        >
          Throw in a click handler
        </button>
        <button
          type="button"
          onClick={() => {
            void Promise.reject(new Error('Promise rejected on purpose'));
          }}
        >
          Reject a promise
        </button>
        <button type="button" onClick={() => void call('/api/ping')}>
          Call /api/ping
        </button>
        <button type="button" onClick={() => void call('/api/fail')}>
          Call /api/fail
        </button>
      </p>
      <p role="status">{result}</p>
    </main>
  );
}
```

**File: `src/main.tsx`**
```tsx
import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import App from './App';
import { installGlobalHandlers, installWebVitals, reportError } from './telemetry/install';
import './styles.css';

installGlobalHandlers();
installWebVitals();

createRoot(document.getElementById('root')!, {
  onCaughtError: (error, info) => reportError('react.caught', error, info.componentStack),
  onUncaughtError: (error, info) => reportError('react.uncaught', error, info.componentStack),
  onRecoverableError: (error, info) => reportError('react.recoverable', error, info.componentStack),
}).render(
  <StrictMode>
    <App />
  </StrictMode>,
);
```
`createRoot(container, options)` accepts three callbacks (documented on react.dev): `onCaughtError` for errors an error boundary caught, `onUncaughtError` for errors nothing caught, and `onRecoverableError` for problems React fixed by itself (for example by re-rendering after a hydration mismatch). The second argument carries the `componentStack`, the chain of components that were rendering.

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

.buttons {
  display: flex;
  flex-wrap: wrap;
  gap: 0.5rem;
}

button {
  font: inherit;
  padding: 0.4rem 0.8rem;
}

:focus-visible {
  outline: 3px solid light-dark(#0759aa, #8ec5ff);
  outline-offset: 2px;
}
```

### React step 6. Run it and watch the terminal
In the terminal in the project folder (Windows PowerShell, macOS and Linux):
```bash
npm run dev
```
Expected in the terminal: a Vite banner with `Local:   http://localhost:5173/` (typical text). Open `http://localhost:5173/` in Chrome or Edge. Keep the **terminal** and the page visible; the collector prints there. Expected in the page: "Observability lab", "The widget is fine.", five buttons and "No request yet.". If the terminal says port 5173 is already in use, stop the other program (ports note in "Before you start"); Vite will not pick another port (`strictPort`).

| Action | What you see in the page | Line printed in the terminal |
|---|---|---|
| "Throw while rendering" | The text "Something went wrong in this part of the page. The problem was reported." and "Try again" | One line `[telemetry] {"type":"error","name":"react.caught:Error","message":"Render failed on purpose","stack":"...","componentStack":"...","appVersion":"1.0.0","page":"http://localhost:5173/","at":"..."}` (the stack text is your browser's) |
| "Try again", then the same button again within a minute | The same fallback | **No second line**: the message was already reported this minute |
| "Throw in a click handler" | Nothing visible (the error is uncaught) | One error line with the name `window.error:Error` and the message "Click handler failed on purpose" |
| "Reject a promise" | Nothing visible | One error line with `unhandledrejection:Error` |
| "Call /api/ping" | After about 150 ms: "/api/ping answered 200" | A line `[api] /api/ping traceparent="00-<32 hex digits>-<16 hex digits>-01"` and a line `[telemetry] {"type":"request","name":"GET /api/ping","status":200,"durationMs":<n>,"traceId":"<the same 32 hex digits>",...}` |
| "Call /api/fail" | "/api/fail answered 500" | A `[api] /api/fail traceparent=...` line and a request event with `"status":500` |

The trace id in the `[api]` line equals the `traceId` in the `[telemetry]` line: the browser event and the server log line can be joined on it. That is the whole idea of distributed tracing in one comparison. (In a real system the server would also create its own span with its own id.)

Answer to the prediction: **one** line. The de-duplication key is the message, so the second report of "Render failed on purpose" is dropped (the source prefix in `name` is not part of the key).

Web Vitals: switch to another browser tab and back. Expected: lines with `"type":"web-vital"` and the names `LCP` (and `CLS`) appear, each with a `value` and a `rating`. `INP` appears only after you have interacted with the page and then hidden it. Your values belong to your machine; this lesson prints none.

### React step 7. Check the redaction
Open `http://localhost:5173/?token=demo-secret-do-not-use#section` (a fake value) and click "Throw in a click handler". Expected: the printed `page` value is `http://localhost:5173/` with **no** `?token=...` and no `#section`.

### React step 8. Production build
Stop the dev server with **Ctrl+C**, then in the same terminal:
```bash
npm run build
npm run preview
```
Expected: the build succeeds (no TypeScript errors, a `dist/` folder appears) and `preview` serves `http://localhost:4173/` (Vite's default preview port) with the same stand-in backend (`configurePreviewServer`). Open it and press the buttons as in step 6. The in-page telemetry works the same; in production you would point `telemetry.endpoint` at your real collector and add its origin to the `connect-src` of your Content Security Policy (lesson 13). Stop the preview server with Ctrl+C.

## How it works
1. **One funnel.** Errors, logs and spans all leave through one small, defensive, replaceable function (`sendJson` in Angular, `report` in React). That is where you add a consent check, a kill switch or a queue, and where a vendor can be swapped in.
2. **Doors for errors.** Angular has one door, the `ErrorHandler`, plus `Logger` calls. React has four: render errors inside a boundary (`onCaughtError`), render errors with no boundary (`onUncaughtError`), errors in event handlers and timers (`window` `error` events) and unhandled promise rejections (`unhandledrejection`). Missing a door means missing a class of bugs. **An error boundary only displays a fallback; reporting is a separate decision**, made in the root callbacks or in the boundary, not in both. Passing `onCaughtError` or `onUncaughtError` *replaces* React's default console logging, so call `console.error` in the callback if you want it while developing.
3. **Limits protect you, not the user.** A bug in a render loop can emit one error per frame. De-duplication and a per-minute limit in the client, plus size and rate limits in the collector, keep the network and the disk from filling. Errors are rate limited rather than sampled, because a missed error costs more than a missed span; high-volume signals (vitals, spans) are sampled **once per page load**, so a trace is complete or absent, never half. Record the sample rate with the event so rates are not mixed.
4. **Context propagation** (`traceparent`: version, trace id, parent span id, trace flags) is what turns separate logs into one story. It is a standard (W3C Trace Context); the server only has to read the header and start its spans with that parent. Send it only to your own origins.
5. **Redaction at the source.** Data that is never sent cannot leak from your telemetry vendor: strip query strings, never include form input, keep messages constant.
6. **Field versus lab.** Lighthouse is one device on one network; `web-vitals` reports your real users, judged at the 75th percentile of page loads (LCP up to 2.5 s, INP up to 200 ms, CLS up to 0.1 is "good").

**Misconception:** "more telemetry is safer." Every field is a liability: legal (personal data), financial (volume pricing), operational (an outage of the collector must not slow the app) and cognitive (nobody reads 10,000 identical errors). Collect what you will use to make a decision.

### Why this, not that (ADR 12: how do we get telemetry out of the browser?)
| Option | For | Against |
|---|---|---|
| A small in-house reporter behind one function (both tracks) | No dependency; you see every byte; you control privacy | You maintain batching, retries, sampling and the schema; no auto-instrumentation |
| OpenTelemetry for JavaScript in the browser (SDK, OTLP exporter, instrumentations) | Standard API and wire format, vendor neutral | Its documentation describes browser client instrumentation as experimental and its browser packages changed API between major versions (read on 2026-12-01); pin versions and read the current docs |
| A vendor SDK (error and performance monitoring, session replay) | Fast to start; grouping, release tracking and source map handling included | Cost grows with traffic; data leaves your control; bundle size; you still configure scrubbing |
| Server-side logs only | Simplest | Blind to errors that never reach the server (script errors, rendering failures, offline use) |

**Decision:** a thin interface (`sendJson` or `report`) that can point at an OpenTelemetry Collector today, and be replaced by the OpenTelemetry SDK or a vendor SDK behind the same call sites if the maintenance cost exceeds the benefit. Consequences: a privacy review, a retention rule, source maps uploaded to the vendor and **not** served publicly, and an on-call owner for alerts.

## When not to use this
- A tiny internal tool with ten users: a shared channel and DevTools are enough.
- A hand-written trace exporter when you need automatic instrumentation of page loads, resource timing and interactions: use the OpenTelemetry browser instrumentation or a vendor SDK.
- Collecting before you have a question, remote logging of `info` and `debug` from every user, or tracing every request on a page that makes hundreds of calls: sample.
- Telemetry before consent where the law requires consent for the data you collect: gate the funnel behind the consent state.
- Errors you cannot act on (extension errors, cancelled requests): filter them.
- Do not use these collectors as production code: no authentication, per-client rate limiting, storage or retention.

## Failure modes to review
| Failure | What it looks like | Guard |
|---|---|---|
| Personal data in events | An e-mail, id or token appears in an error line | Redaction patterns, constant messages, review every `logger.*` call and every thrown message; never include inputs or full URLs |
| Error storm | Thousands of identical reports after a bad deploy | De-duplication and a per-minute limit in the client, quotas on the collector, a kill switch (a remote or build-time flag) |
| The reporter breaks the page | The collector is down and requests pile up, or the reporter itself throws | Beacons, a `try/catch` around everything, no retries without back-off, never `await` telemetry |
| Unreadable stack traces | `main-3FGH2K.js:1:48211` | Hidden source maps uploaded per release, release id in every report |
| Published source maps | Anyone can read your source | `hidden` maps; exclude `.map` files from the deployed folder |
| High-cardinality span names | The tracing backend slows or the bill explodes | Names from route templates, never raw URLs, ids or query strings |
| Trace ids leaked to third parties | An outside site learns your ids; failing preflights | `traceparent` only to your own API origins |
| A forged flood or forged log lines | Anyone posts junk; line breaks fake log lines | Body limit, schema validation, per-IP limits; print `JSON.stringify` of the parsed event; a write-only key identifies the app, not a user, and is not a secret |
| Blind spots and bias | Errors before the app starts, in other tabs or workers; ad blockers or CSP block the beacon | Report boot failures from the entry point's `catch`; send to your own origin and list it in `connect-src`; expect survivorship bias |
| Alert fatigue | Pages at night for harmless spikes | Alert on user-facing symptoms (error rate, p75 LCP) with reviewed thresholds |

## Measurements to take
1. **Error budget:** the share of sessions without an error per release, the top ten fingerprints by affected users, and the time from a bad release to the first alert; events per 1,000 sessions grouped by app version.
2. **Cost:** requests and bytes per session spent on telemetry, the percentage of page loads that are traced, the share dropped by de-duplication and the rate limit, and the monthly bill at the current sampling rates.
3. **Performance impact:** the effect of telemetry on the lab measurements of lesson 09 (initial bundle size, main-thread time).
4. **Latency by endpoint:** median and 95th percentile of each span name per release, compared with the server's own spans for the same trace ids.
5. **Data hygiene:** a monthly scan of stored messages for e-mail addresses, tokens and long digit sequences; the count should be zero.
6. **An objective of your own,** written as a sentence ("95 percent of page loads have INP of 200 ms or less over 28 days") with the number chosen from your measurements.

## Production checklist
- [ ] One funnel; the vendor or collector sits behind it. Reports carry service name and release, and the release matches the uploaded source maps.
- [ ] All error doors are covered; boundaries only render fallbacks.
- [ ] Redaction is tested with realistic bad inputs; guidelines forbid secrets and personal data in messages and fields; a privacy notice and, where required, consent exist.
- [ ] Sampling, de-duplication and rate limits in the client; size and rate limits and validation in the collector.
- [ ] Hidden source maps are produced, uploaded and **not** deployed.
- [ ] `traceparent` is sent only to your own origins; the server reads it and logs the trace id with every request.
- [ ] A kill switch can turn off tracing and remote logging without a redeploy.
- [ ] CSP `connect-src` allows the collector origin and nothing else new (lesson 13); retention is documented; alerts exist for error rate and collector health, each with an owner and a runbook.

## Try it
Do the exercise of your track.

### Try it (Angular)
Starter file: `exercise/starter/angular/src/app/telemetry/redact.ts` (copy it over the project file, or replace the content of your `redact.ts` with this text).

**File: `exercise/starter/angular/src/app/telemetry/redact.ts`**
```ts
// TODO 1: add a pattern that replaces JWT-looking tokens (three base64url parts separated by dots, the first starting with "eyJ") by '[token]'.
// TODO 2: add a pattern that replaces the value of every query parameter (the text after "=" up to "&" or a space) by '[value]'.
//         Keep the parameter name: "?token=abc" becomes "?token=[value]".
const PATTERNS: readonly (readonly [RegExp, string])[] = [
  [/[\w.+-]+@[\w-]+\.[\w.-]+/g, '[email]'],
  [/\b\d{9,}\b/g, '[number]']
];

// Remove what must never leave the browser: tokens that look like JWTs, e-mail addresses, long numbers and query values.
export function redact(text: string): string {
  return PATTERNS.reduce((result, [pattern, replacement]) => result.replace(pattern, replacement), text);
}

export function redactFields(fields: Record<string, unknown>): Record<string, unknown> {
  return Object.fromEntries(
    Object.entries(fields).map(([key, value]) => [key, typeof value === 'string' ? redact(value) : value])
  );
}
```
1. **Guided:** the starter knows only two patterns. Follow the two TODOs to add the token and the query-value patterns (the order matters: think about where each belongs). Predict the output of `redact('GET /api?token=abc&user=bob@example.com')` with the starter, and with your finished file. Check: save the file, keep `npm start` running (it rebuilds), press **Throw an error** and read terminal 1: the message still ends in `[email]`; then run `npm run build` in a third terminal: it must succeed.
2. **Change:** the reports carry `path: location.pathname`. A path such as `/users/jane.doe@example.com` contains personal data. Pass the path through `redact` in `error-handler.ts` and in `logger.ts`, and decide whether route parameters such as a task id are safe to send. What would you send instead of the concrete path?
3. **Stretch (optional):** design a sampling policy: what share of traces, which routes always trace, and how does a developer turn on full tracing for one session?

<details><summary>Solution</summary>

**File: `exercise/solution/angular/src/app/telemetry/redact.ts`**
```ts
const PATTERNS: readonly (readonly [RegExp, string])[] = [
  [/eyJ[\w-]+\.[\w-]+\.[\w-]+/g, '[token]'],
  [/[\w.+-]+@[\w-]+\.[\w.-]+/g, '[email]'],
  [/\b\d{9,}\b/g, '[number]'],
  [/([?&][^=\s&]+)=[^&\s]*/g, '$1=[value]']
];

// Remove what must never leave the browser: tokens that look like JWTs, e-mail addresses, long numbers and query values.
export function redact(text: string): string {
  return PATTERNS.reduce((result, [pattern, replacement]) => result.replace(pattern, replacement), text);
}

export function redactFields(fields: Record<string, unknown>): Record<string, unknown> {
  return Object.fromEntries(
    Object.entries(fields).map(([key, value]) => [key, typeof value === 'string' ? redact(value) : value])
  );
}
```
With the starter the result is `GET /api?token=abc&user=[email]` (only the e-mail is replaced); with the finished file it is `GET /api?token=[value]&user=[value]`. Rung 2: change `path: location.pathname` to `path: redact(location.pathname)` in both files; the example path then becomes `/users/[email]`. A task id such as `42` is usually safe but a numeric account id or an e-mail in a path is not: the better answer is to send the **route template** (`/users/:id`) from the router's configuration instead of the concrete path. Rung 3: for example 10 percent of page loads, 100 percent on checkout routes, and a `?trace=1` style switch that sets a session flag only for internal users.

</details>

### Try it (React)
**Rung 1, guided.** Overlay `exercise/starter/react/src/telemetry/report.ts`. It sends `window.location.href` unredacted and has no rate limit or de-duplication (`TODO 1` and `TODO 2`). First reproduce the problem: open `http://localhost:5173/?token=demo-secret-do-not-use`, click "Throw in a click handler" and read the `page` field in the terminal. Then fix both TODOs. Goal: `page` has no query string, and clicking "Throw in a click handler" ten times in a row prints one error line.

No download? Start from React step 4's file and make it match the starter: delete `maxPerMinute`, `seenErrors`, `windowStart`, `sentInWindow` and the whole `redactUrl` function, and replace everything in `report` between the sampling line and `const body` so that the function reads like this:
```typescript
export function report(event: TelemetryEvent): void {
  if (event.type !== 'error' && !sessionSampled) return;

  // TODO 1: add a redactUrl(raw) function that keeps origin + pathname and drops query and hash,
  // and use it for `page` below.
  // TODO 2: allow at most 20 events per minute and send the same error message only once per minute.
  const body = JSON.stringify({
    ...event,
    appVersion: telemetry.appVersion,
    page: window.location.href,
    at: new Date().toISOString(),
  });
```
The rest of the function (the `sendBeacon` call and the `fetch` fallback) stays as in React step 4. Reproduce the problem, then restore the React step 4 version.

**Rung 2, change.** Add an optional `area` field to every event (a short label such as `tasks` or `settings` chosen by the code that reports; never a user name or id) and set `telemetry.sampleRate` to 0.5 (it applies to vitals and requests, never to errors). Which field must travel with each event so that analysis stays correct when only half of the sessions send vitals?

**Rung 3, stretch (no single answer).** Write the alert rule and the runbook for "error rate doubled after a deploy": the signal, the threshold, who is paged, the first three diagnostic steps and the rollback decision. Which of this lesson's fields do you need in the event to do step one?

<details><summary>Solution (rung 1)</summary>

**File: `src/telemetry/report.ts`** (the pieces to add; the file is React step 4's)
```typescript
const maxPerMinute = 20;
const seenErrors = new Set<string>();
let windowStart = Date.now();
let sentInWindow = 0;

export function redactUrl(raw: string): string {
  try {
    const url = new URL(raw, window.location.origin);
    return `${url.origin}${url.pathname}`;
  } catch {
    return 'invalid-url';
  }
}
```
and inside `report`, after the sampling line, the window reset, the de-duplication for `error` events and the rate limit exactly as in React step 4; `page: redactUrl(window.location.href)` in the body. The click handler throws the same message ten times, so the first one is sent and the next nine hit `seenErrors`.
</details>

## Check yourself
1. Why does the error handler (or `report`) wrap everything in `try/catch`? <details><summary>Answer</summary>An exception inside the error handler would raise another error, possibly looping; telemetry must never break the application.</details>
2. What does the `hidden` source map option do, and what must you still do with the files? <details><summary>Answer</summary>It builds the maps without the comment that points browsers at them; you upload them to the error service and keep them out of the deployed folder.</details>
3. Why is a span named `GET /api/tasks` and not the full URL with its query string? <details><summary>Answer</summary>Span names must have low cardinality, and query strings can hold personal data.</details>
4. Find the bug: the interceptor adds `traceparent` to every request, including calls to `https://api.third-party.example`. <details><summary>Answer</summary>It leaks your trace ids to a third party and may trigger cross-origin preflights; only your own API origins should get the header.</details>
5. React: which of the four doors catches a rejected promise nobody handled? <details><summary>Answer</summary>The `unhandledrejection` event on `window`.</details>

## Common mistakes

### Common mistakes (Angular)
| Symptom or error text | Cause | Fix |
|---|---|---|
| Nothing appears in the collector terminal | The collector is not running, or the dev server was started before `proxy.conf.json` existed | Start `npm run collector`; restart `npm start` |
| Typical message: `EADDRINUSE: address already in use` for port 4318 | Another process (an earlier collector or a real OpenTelemetry Collector) uses the port | Stop it, or change the port in the script and in `proxy.conf.json` |
| The page shows `Failed with status 0` on **Load tasks** | The collector is not reachable through the proxy | Start the collector first, then reload |
| No `trace` lines even though requests worked | Spans are batched: they are sent after about five seconds, at ten spans or when the tab is hidden | Wait, press a few more buttons, or switch tabs |
| The error line is missing the second time | De-duplication: same fingerprint within one minute | Expected; wait a minute or change the message |
| Stack traces in production are minified | The source maps were not uploaded, or the release id does not match | Upload the `.map` files for exactly this build |
| `Cannot find module` errors on `./telemetry/...` | A file is in the wrong folder | All telemetry files live in `src/app/telemetry/` |

### Common mistakes (React)
| Symptom or error text | Cause | Fix |
|---|---|---|
| No `[telemetry]` lines | You opened the page from a different server than `npm run dev` or `preview` (the collector lives in them) | Use `http://localhost:5173/` from this project's dev server |
| Typical: `404` on `/telemetry` in the Network tab | The plugin is missing from `vite.config.ts` | Compare with React step 3 |
| Only one line for several clicks | De-duplication working as designed | Wait a minute or change the message |
| `INP` never appears | No interaction followed by a page hide | Click something, then switch tabs |
| TypeScript: `Connect` is not exported by `vite` | A very different Vite version | Use the pinned `8.3.8` |
| `npm.ps1 cannot be loaded` (Windows) | Execution policy | Use `npm.cmd` |
| Vite prints that port 5173 is already in use and exits | Another dev server runs (`strictPort` is on) | Stop it with Ctrl+C in its terminal, or free the port (see "Before you start") |

## Best practice
Treat telemetry as a product with budgets for volume, privacy and cost; use standard formats (W3C Trace Context, OTLP) so the destination can change; report errors from every door with redaction and limits; and never let reporting code throw. Source: OpenTelemetry, OTLP specification https://opentelemetry.io/docs/specs/otlp/ ; W3C, Trace Context https://www.w3.org/TR/trace-context/ ; web.dev, Web Vitals https://web.dev/articles/vitals ; Angular, Error handling https://angular.dev/best-practices/error-handling

## Summary
- You built one reporting funnel with redaction, de-duplication and rate limits, and saw where a kill switch belongs.
- You covered the doors errors come through and followed one user action across services with `traceparent`.
- You kept source readable for you and private from everyone else, and wrote down what telemetry costs.

## Next lesson
13. Security hardening: Content-Security-Policy with a nonce, Trusted Types, where tokens live, and a supply-chain policy.

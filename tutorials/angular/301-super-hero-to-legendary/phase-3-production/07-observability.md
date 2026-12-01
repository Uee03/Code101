---
track: angular
level: 301
phase: 3
phase_name: production
lesson: "07"
title: "Observability: errors, logs, traces and privacy"
time: "100-120 min (two sittings, break after Step 6)"
prerequisites: ["angular-301-03", "angular-201-04"]
versions: { node: "26.13.1", angular: "22.3.0", typescript: "6.0.3", rxjs: "7.8.2" }
verified: not yet run
source: source/angular/301-super-hero-to-legendary/phase-3-production/07-observability/
assets: []
---

# 07. Observability: errors, logs, traces and privacy

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
- Report uncaught errors from the browser with a custom `ErrorHandler`, with redaction, de-duplication and a rate limit.
- Write structured logs with levels, and decide which levels leave the browser.
- Create a client span for each API call, propagate it with the W3C `traceparent` header and export it in the OTLP/HTTP JSON format that OpenTelemetry collectors accept.
- Decide between a hand-written reporter, the OpenTelemetry browser SDK and a vendor SDK, and set privacy, sampling and cost controls.

## Recap
1. From lesson 03: why does the Core Web Vitals reporter send only `location.pathname` and not the full address? <details><summary>Answer</summary>Query strings and fragments can contain personal data or tokens.</details>
2. From Angular 201 lesson 04: what does an `HttpInterceptorFn` see, and where is it registered? <details><summary>Answer</summary>Every request and response of `HttpClient`; it is registered with `provideHttpClient(withInterceptors([...]))`.</details>
3. From lesson 06: why must a seam between two applications be observable? <details><summary>Answer</summary>Otherwise a failure there cannot be assigned to a team; logs and traces must carry the remote name and version.</details>

## Why it matters
When something breaks on a user's device, you have no terminal and no debugger: only what the application chose to tell you. **Observability** is the ability to ask new questions about a running system from the data it emits: errors (what broke), logs (what happened), traces (where the time went across services) and metrics (how often, how fast). In the browser it comes with three hazards that servers do not have: the data comes from **untrusted, anonymous clients** (anyone can post garbage to your collector), it can contain **personal data** (a user's e-mail in an error message is a legal problem, not just a bug), and it **costs the user's battery and bandwidth** and your money. A 301 engineer designs the pipeline with limits on all three.

## What you will build
`observe-lab`: an Angular 22 app with
- a `GlobalErrorHandler` (redaction, a fingerprint, de-duplication, at most 5 reports a minute);
- a `Logger` service (structured, levels, remote only for `warn` and above, redacted);
- a `traceInterceptor` that creates a client span per `/api/` call, adds a `traceparent` header and exports spans in the OTLP/HTTP JSON shape;
- production **hidden source maps** for readable stack traces without publishing your source;
- a 70-line Node collector that also fakes the API (`/api/tasks`, `/api/slow`, `/api/fail`) and prints one JSON line for everything it receives.

```mermaid
flowchart LR
    subgraph Browser
        A["Component error"] --> EH["GlobalErrorHandler<br/>redact, fingerprint, dedupe, limit"]
        L["Logger.warn / error"] --> TR["sendJson (sendBeacon)"]
        H["HttpClient"] --> TI["traceInterceptor<br/>span + traceparent header"] --> BUF["span buffer"] --> TR
        EH --> TR
    end
    TR -- "/telemetry/errors, /logs, /v1/traces" --> C["collector :4318<br/>(an OpenTelemetry Collector or vendor in production)"]
    TI -- "GET /api/... with traceparent" --> C
```

## Before you start
- Lessons 03 and 04 finished is helpful. Node 26.13.1, Angular 22.3.0, TypeScript 6.0.3, RxJS 7.8.2. No extra npm packages: this lesson builds a minimal reporter by hand on purpose (see the ADR).
- Two terminals. Time: 100 to 120 minutes in two sittings; break after Step 6.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/angular/301-super-hero-to-legendary/phase-3-production/07-observability/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- No `package-lock.json` is supplied: `npm install` creates it.

## Steps
### Step 1. Create the folders
**File: `terminal in any folder (Windows PowerShell)`**
```powershell
$root = "$HOME/code101/angular301/lesson07"
New-Item -ItemType Directory -Force -Path "$root/src/app/telemetry", "$root/server" | Out-Null
Set-Location $root
```

**File: `terminal in any folder (macOS/Linux)`**
```bash
mkdir -p "$HOME/code101/angular301/lesson07"/{src/app/telemetry,server}
cd "$HOME/code101/angular301/lesson07"
```

### Step 2. Configuration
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
`.gitignore` and `tsconfig.app.json` are the same as in earlier lessons (closing block). Install:
```bash
npm install --no-audit --no-fund
```

### Step 3. Settings, redaction and transport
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

### Step 4. Logs and errors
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

### Step 5. Traces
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

### Step 6. The page and the application configuration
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

### Step 7. The collector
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

## Run it
Terminal 1:
```bash
npm run collector
```
Expected:
```text
Collector and fake API on http://localhost:4318
```
Terminal 2:
```bash
npm start
```
Open http://localhost:4200/ and keep both windows visible.

**Predict first:** you press **Throw an error** twice in a row within a few seconds. How many `"kind":"error"` lines appear in terminal 1, and what does the `message` field contain?

Expected behaviour (derived from the code; ids and times differ on your machine):
1. **Load tasks:** the page shows `OK: [{"id":1,"title":"Write the OpenAPI file"},{"id":2,"title":"Seed the database"}]`. Terminal 1 prints an `api` line whose `traceparent` is a string like `00-<32 hex characters>-<16 hex characters>-01` (the trace id and the span id of this request). Within about five seconds (or at once if you switch tabs) a `trace` line appears with one span named `GET /api/tasks` and `"status":0` (unset: the instrumentation does not claim success), and the span's `traceId` equals the middle part of that `traceparent`.
2. **Slow request:** the same, but the page answers after about 1.2 seconds; the span covers that time.
3. **Failing request:** the page shows `Failed with status 500`; terminal 1 prints an `api` line, at once a `log` line `{"kind":"log","level":"error","message":"request failed","fields":{"path":"/api/fail","status":500}}`, and, after up to five seconds, a `trace` line with `"status":2`. `info` messages ("request ok") are **not** sent: below the `warn` threshold.
4. **Throw an error:** the browser console shows the error; terminal 1 prints one `error` line whose `message` is `Demo failure in a click handler for user [email]` (the address was redacted before it left the browser) and whose `fingerprint` is a short hexadecimal string. Pressing the button again within a minute prints **nothing new**: same fingerprint, de-duplicated. The answer to the prediction is therefore one line.

Production build with hidden source maps:
```bash
npm run build
```
Expected: a successful build. In the output folder you should find `.js.map` files next to the JavaScript, and the JavaScript files should **not** end with a `//# sourceMappingURL=` comment. Check (macOS/Linux):
```bash
ls dist/tasks-app/browser | grep -c "\.map$"
tail -c 120 dist/tasks-app/browser/main-*.js
```
Windows PowerShell:
```powershell
(Get-ChildItem dist/tasks-app/browser -Filter *.map).Count
```
The count is greater than 0 (exact names and numbers are yours). Upload these maps to your error service and **exclude them from the deployed web root**.

## How it works
1. **One funnel.** Errors, logs and spans all leave through `sendJson`, which is small, defensive and replaceable. That is where you add a consent check, a kill switch or a queue.
2. **Sampling decisions are made once per page load** (`tracingEnabled`), so a trace is complete or absent, never half. Errors are not sampled but rate limited, because a missed error is more expensive than a missed span.
3. **Context propagation** (`traceparent`) is what turns separate logs into one story. The format is a standard (W3C Trace Context); the server side needs only to read the header and start its spans with that parent.
4. **Redaction at the source.** Data that is never sent cannot leak from your telemetry vendor.

**Misconception:** "more telemetry is safer." Every field is a liability: legal (personal data), financial (volume-based pricing), operational (an outage of the collector must not slow the app) and cognitive (nobody reads 10,000 identical errors). Collect what you will use to make a decision.

### Why this, not that (ADR 07: how do we get telemetry out of the browser?)
| Option | For | Against |
|---|---|---|
| Hand-written reporter (this lesson) | No dependency; you see every byte; tiny; you control privacy | You maintain batching, retries, sampling and schema; no auto-instrumentation of page loads, user interactions or `fetch` outside Angular |
| OpenTelemetry for JavaScript in the browser (the SDK, a tracer provider, an OTLP exporter and instrumentations) | Standard API and wire format, instrumentations, vendor neutral | The OpenTelemetry documentation itself describes browser client instrumentation as experimental and mostly unspecified, and its browser packages have changed their API between major versions; pin versions and read the current docs before adopting |
| A vendor SDK (error and performance monitoring products) | Fast to start; grouping, release tracking, session replay, source map handling included | Cost grows with traffic; data leaves your control; bundle size; you must still configure scrubbing |
| Server-side logs only | Simplest | Blind to errors that never reach the server (script errors, rendering failures, offline use) |
**Decision:** a thin interface (`sendJson`, the `Logger`, the error handler) that can be pointed at an OpenTelemetry Collector today, and replaced by the OpenTelemetry SDK or a vendor SDK behind the same call sites if the maintenance cost exceeds the benefit.

## When not to use this
- A hand-written trace exporter when you need automatic instrumentation of page loads, resource timing and user interactions: use the OpenTelemetry browser instrumentation or a vendor SDK instead of re-implementing it.
- Remote logging of `info` and `debug` from every user: it is noise and cost. Use sampling or a debug flag for a single session.
- Tracing every request on a page that makes hundreds of calls: sample.
- Telemetry before consent where the law requires consent for the data you collect: gate `sendJson` behind the consent state.
- Reporting errors that you cannot act on (extension errors, cancelled requests): filter them.

## Failure modes to review
| Failure | What it looks like | Guard |
|---|---|---|
| Personal data in messages | An e-mail or id appears in an error line | Redaction patterns, constant messages, review of every `logger.*` call; treat the collector as holding personal data until proven otherwise |
| Error storm | Thousands of identical reports after a bad deploy | De-duplication and a per-minute limit in the client, rate limits and quotas on the collector |
| Collector outage slows or breaks the page | Requests pile up, errors loop | Beacons, a `try/catch` around everything, no retries without back-off, never `await` telemetry |
| Unreadable stack traces | `main-3FGH2K.js:1:48211` | Hidden source maps uploaded per release; keep the release id in every report |
| Published source maps | Anyone can read your source | `hidden: true` and exclude `.map` files from the deployed folder |
| High-cardinality span names or labels | The tracing backend slows or the bill explodes | Names from route templates, never raw URLs, ids or query strings |
| Trace ids leaked to third parties | An outside site learns your internal ids | Add `traceparent` only to your own API origins (as the interceptor does) |
| A forged flood | Anyone posts junk to the collector | Body limit, schema validation, per-IP limits; a write-only key identifies the app, not a user, and is not a secret |
| Clock skew | Spans from different machines do not line up | Rely on durations; use the server's clock for ordering where it matters |
| Blind spots | Errors in other tabs, web workers or before Angular starts | `window.onerror` set early in `index.html` is blocked by a strict CSP (lesson 08); report boot failures from `main.ts`'s `.catch` |

## Measurements to take
1. **Error budget:** the share of sessions without an error (per release), the top ten fingerprints by affected users, and the time from a bad release to the first alert.
2. **Cost:** requests and bytes per session spent on telemetry; the percentage of page loads that are traced; the monthly bill at the current sampling rates.
3. **Performance impact:** the effect of telemetry on the lab measurements of lesson 03 (initial bundle size, main-thread time).
4. **Latency by endpoint:** the median and 95th percentile of each span name, per release, compared with the server's own spans for the same trace ids.
5. **Data hygiene:** run a monthly scan of stored messages for e-mail addresses, tokens and long digit sequences; the count should be zero.

## Production checklist
- [ ] Errors, logs and spans carry service name and release; the release matches the uploaded source maps.
- [ ] Redaction is tested with realistic bad inputs; logging guidelines forbid secrets and personal data in messages and fields.
- [ ] Rate limits and de-duplication exist in the client and the collector; the collector validates and bounds every body.
- [ ] Hidden source maps are produced, uploaded and **not** deployed.
- [ ] `traceparent` is sent only to your own origins; the server reads it and logs the trace id with every request.
- [ ] A kill switch (a remote or build-time flag) can turn off tracing and remote logging without a redeploy.
- [ ] Consent and retention are documented; alerts exist for error rate and collector health.

## Try it
Starter file: `exercise/starter/src/app/telemetry/redact.ts` (copy it over the project file, or replace the content of your `redact.ts` with this text).

**File: `exercise/starter/src/app/telemetry/redact.ts`**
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
1. **Guided:** the starter knows only two patterns. Follow the two TODOs to add the token and the query-value patterns (the order matters: think about where each belongs). Predict the output of `redact('GET /api?token=abc&user=bob@example.com')` with the starter, and with your finished file.
2. **Change:** the reports carry `path: location.pathname`. A path such as `/users/jane.doe@example.com` contains personal data. Pass the path through `redact` in `error-handler.ts` and in `logger.ts`, and decide whether route parameters such as a task id are safe to send. What would you send instead of the concrete path?
3. **Stretch (optional):** design a sampling policy: what share of traces, which routes always trace, and how does a developer turn on full tracing for one session?

<details><summary>Solution</summary>

**File: `exercise/solution/src/app/telemetry/redact.ts`**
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

## Check yourself
1. Why does the error handler have a `try/catch` around `report`? <details><summary>Answer</summary>An exception inside the error handler would raise another error, possibly looping; telemetry must never break the application.</details>
2. What does the `hidden` option of `sourceMap` do, and what must you still do with the files? <details><summary>Answer</summary>It builds the maps without the comment that points browsers at them; you upload them to the error service and keep them out of the deployed folder.</details>
3. Why is the span named `GET /api/tasks` and not the full URL with its query string? <details><summary>Answer</summary>Span names must have low cardinality, and query strings can hold personal data.</details>
4. Find the bug: the interceptor adds `traceparent` to every request, including calls to `https://api.third-party.example`. <details><summary>Answer</summary>It leaks your trace ids to a third party and may trigger cross-origin preflights; only your own API origins should get the header.</details>
5. Which standard header carries the trace id to the server, and what are its four parts? <details><summary>Answer</summary>`traceparent`: version, trace id, parent span id, trace flags.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| Nothing appears in the collector terminal | The collector is not running, or the dev server was started before `proxy.conf.json` existed | Start `npm run collector`; restart `npm start` |
| Typical message: `EADDRINUSE: address already in use` for port 4318 | Another process (an earlier collector or a real OpenTelemetry Collector) uses the port | Stop it, or change the port in the script and in `proxy.conf.json` |
| The page shows `Failed with status 0` on **Load tasks** | The collector is not reachable through the proxy | Start the collector first, then reload |
| No `trace` lines even though requests worked | Spans are batched: they are sent after about five seconds, at ten spans or when the tab is hidden | Wait, press a few more buttons, or switch tabs |
| The error line is missing the second time | De-duplication: same fingerprint within one minute | Expected; wait a minute or change the message |
| Stack traces in production are minified | The source maps were not uploaded, or the release id does not match | Upload the `.map` files for exactly this build |
| `Cannot find module` errors on `./telemetry/...` | A file is in the wrong folder | All telemetry files live in `src/app/telemetry/` |

## Best practice
Treat telemetry as a product with budgets for volume, privacy and cost; use standard formats (W3C Trace Context, OTLP) so the destination can change; and never let reporting code throw. Source: OpenTelemetry, Specification and OTLP https://opentelemetry.io/docs/specs/otlp/ , W3C, Trace Context https://www.w3.org/TR/trace-context/ and Angular, Error handling https://angular.dev/best-practices/error-handling

## Going further
- OpenTelemetry JavaScript in the browser (read the current status first): https://opentelemetry.io/docs/languages/js/getting-started/browser/
- OWASP, Logging Cheat Sheet: https://cheatsheetseries.owasp.org/cheatsheets/Logging_Cheat_Sheet.html
- Lesson 04 shows server rendering; there, server-side errors need the same funnel in Node. Lesson 10 uses this lesson in its production review.

## Summary
- You reported errors with redaction, a fingerprint, de-duplication and a rate limit.
- You wrote structured logs, created and propagated trace context, and exported spans as OTLP JSON.
- You produced hidden source maps and wrote down the privacy, sampling and cost controls, plus the decision between a hand-written reporter, the OpenTelemetry SDK and a vendor.

## Next lesson
08. Security: Content-Security-Policy with a per-request nonce, Trusted Types, safe token handling and a dependency policy.

<details>
<summary>Files that are the same as in earlier lessons (listed so this page is complete)</summary>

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

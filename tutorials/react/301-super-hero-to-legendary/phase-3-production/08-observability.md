---
track: react
level: 301
phase: 3
phase_name: production
lesson: "08"
title: "Observability: errors, Web Vitals and traces"
time: "80-100 min"
prerequisites: [react.201.2.05, react.301.2.06]
versions: { node: "26.13.1", npm: "11.20.0", react: "19.3.1", vite: "8.3.8", typescript: "5.9.3", web-vitals: "6.2.3" }
verified: not yet run
source: source/react/301-super-hero-to-legendary/phase-3-production/08-observability/
assets: []
---

# 08. Observability: errors, Web Vitals and traces

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
- Report errors from the four places they escape: error boundaries, React's root error callbacks, `window` error events and unhandled promise rejections.
- Measure Core Web Vitals in the field with the `web-vitals` library and send them with a beacon.
- Tie a click in the browser to a line in a server log with a W3C `traceparent` header.
- Design telemetry that is safe: redacted, sampled, rate-limited and size-limited at the collector.

## Recap
1. 201.05: which errors does an error boundary catch, and which not? <details><summary>Answer</summary>Errors thrown while rendering (in children); not errors in event handlers, async code or the boundary itself.</details>
2. Lesson 06: why measure budgets in CI **and** users in the field? <details><summary>Answer</summary>A build size is only a proxy; users' devices and networks decide the real experience.</details>
3. Lesson 04: what must a host do when a remote fails? <details><summary>Answer</summary>Catch it (error boundary), show a fallback and report it.</details>

## Why it matters
Your test devices are not your users' devices. A bug that happens on one browser version, one slow network or one rare click order never shows up in development, and you learn about it from a support ticket three weeks later, if at all. Observability is the ability to ask "what happened to this user?" and "is the app getting worse?" from outside. For the front end it has three signals: **errors** (what broke), **performance** (what users felt: Web Vitals) and **traces** (how a user action flowed through the services). Each signal is also a risk: more data collected means more privacy duty and a new endpoint to defend.

## What you will build
Project `observe-lab`:
- `src/telemetry/report.ts`: one function `report(event)` that samples, de-duplicates errors, limits to 20 events a minute, redacts the page URL and sends with `navigator.sendBeacon`.
- `src/telemetry/install.ts`: global handlers and Web Vitals.
- `src/telemetry/trace.ts`: `tracedFetch`, which adds a `traceparent` header and reports duration and status.
- `src/ErrorBoundary.tsx` and `src/main.tsx` (React's `onCaughtError`, `onUncaughtError`, `onRecoverableError` root options).
- A **demo backend** inside `vite.config.ts` (a collector at `/telemetry` and two fake APIs) so there is something to send to without installing anything.
```mermaid
flowchart LR
    A["Error boundary / root callbacks"] --> R["report()"]
    B["window error, unhandledrejection"] --> R
    C["web-vitals: LCP, INP, CLS"] --> R
    D["tracedFetch"] --> R
    R -->|"sendBeacon (sampled, de-duplicated, rate-limited)"| K["/telemetry collector: size limit, one line per event"]
    D -->|"traceparent header"| P["/api/ping: logs the same trace id"]
```

## Before you start
- Prerequisites: [lesson 07](../phase-2-performance-and-rendering/07-server-rendering-and-server-components.md) (or at least lesson 06) and 201.05. Node 26.13.1, npm 11.20.0, Chrome or Edge.
- Teaching version read from the npm registry on 2026-12-01: `web-vitals` 6.2.3.
- Time: 80-100 minutes. Folder `code101/react301/lesson08`.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/react/301-super-hero-to-legendary/phase-3-production/08-observability/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- No `package-lock.json` is supplied; `npm install` creates it. Tests are not part of this track.

## Steps

### Step 1. Decide what to collect (and what not)
| Signal | Collect | Never collect |
|---|---|---|
| Errors | Error name, message (truncated), stack (truncated), component stack, app version, redacted page, time | User input, form values, tokens, full URLs with query strings, cookies |
| Web Vitals | Metric name, value, rating (`good`, `needs-improvement`, `poor`), page, app version | Anything identifying a person |
| Requests | Method and path, status, duration, trace id | Request or response bodies, headers other than the trace id |

Rules for every event: **minimise** (only what you will act on), **redact** (URLs lose query and hash), **limit** (rate, size, retention), **inform** (privacy notice and, where the law requires it, consent: ask your legal contact; this lesson sends no user identifier and no cookies). In production, buying a service (an error-reporting SaaS, or OpenTelemetry plus your own backend) is usually better than building a collector; building a tiny one here shows the data model and the risks.

### Step 2. Folders and project files
Windows PowerShell:
```powershell
New-Item -ItemType Directory -Force "$HOME/code101/react301/lesson08/src/telemetry"
Set-Location "$HOME/code101/react301/lesson08"
```
macOS/Linux:
```bash
mkdir -p "$HOME/code101/react301/lesson08/src/telemetry"
cd "$HOME/code101/react301/lesson08"
```
Files **identical to lesson 01 Step 3** (copy them): `.gitignore`, `tsconfig.json`, `tsconfig.app.json`, `tsconfig.node.json`. This lesson writes its own `src/main.tsx` (Step 6).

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
Run `npm install`.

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

### Step 3. The stand-in backend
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

### Step 4. Send events safely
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

### Step 5. UI for errors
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

### Step 6. Run it and watch the terminal
```powershell
npm run dev
```
Open `http://localhost:5173/`. Keep the **terminal** and the page visible; the collector prints there. Expected (typical, not yet run): the page shows "Observability lab", "The widget is fine.", five buttons and "No request yet.".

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

### Step 7. Check the redaction
Open `http://localhost:5173/?token=demo-secret-do-not-use#section` (a fake value) and click "Throw in a click handler". Expected: the printed `page` value is `http://localhost:5173/` with **no** `?token=...` and no `#section`.

### Step 8. Production build
```powershell
npm run build
npm run preview
```
Expected: the build succeeds and `preview` serves `http://localhost:4173/` (typical default port) with the same stand-in backend (`configurePreviewServer`). Note that the in-page telemetry works the same; in production you would point `telemetry.endpoint` at your real collector and add its origin to the `connect-src` of your Content Security Policy (lesson 09). Stop the preview server with Ctrl+C.

## How it works
- **Four doors for errors.** (1) Render errors inside a boundary reach the boundary and React calls `onCaughtError`. (2) Render errors with no boundary reach `onUncaughtError`. (3) Errors in event handlers and timers become `window` `error` events. (4) Rejected promises nobody handled become `unhandledrejection` events. Missing one door means missing a class of bugs.
- **De-duplication and limits protect you, not the user.** A bug in a render loop can emit one error per frame; without limits the browser fills the network and your collector fills the disk.
- **Sampling** lowers cost for high-volume signals. Always send errors; sample vitals and requests when traffic grows.
- **Field data vs lab data.** A Lighthouse run is one device on one network. Field data (from `web-vitals`) is the distribution of your real users. Google's thresholds, measured at the **75th percentile** of page loads, are: LCP up to 2.5 seconds, INP up to 200 milliseconds, CLS up to 0.1 for a "good" experience (see the web.dev Web Vitals page).

The misconception to correct: "an error boundary reports errors". It only displays a fallback. Reporting is a separate decision you must make on purpose, in the root callbacks or inside the boundary, but not in both. One more consequence: when you pass `onCaughtError` or `onUncaughtError`, they **replace** React's default handling (which logs to the console and, for uncaught errors, reports to `window`). The terminal line of the collector is then your evidence in this lab; if you also want the red console message while developing, call `console.error` inside the callback.

## Decision record (ADR)
| | |
|---|---|
| **Context** | Production defects are found by users, and nobody can say whether the last release made the app slower. |
| **Options** | (A) a hosted error-reporting and RUM service with its SDK; (B) OpenTelemetry in the browser plus a collector and backend; (C) a small in-house reporter like this lesson; (D) nothing. |
| **Decision** | A or B for production (retention, grouping, source-map handling and alerting are real work). C only as a thin wrapper (`report()`) that hides the vendor behind one function, which is the structure used here. OpenTelemetry's own documentation marks its browser instrumentation as experimental at the time of writing (read on 2026-12-01), so evaluate maturity before choosing B. |
| **Consequences** | A privacy review; a data-retention rule; source maps uploaded to the vendor (not served publicly: Vite's `build.sourcemap: 'hidden'` writes maps without linking them); an on-call owner for alerts. |

## When not to use this
- A tiny internal tool with ten users: a shared channel and browser DevTools are enough.
- Collecting before you have a question: telemetry nobody reads is cost and risk.
- Do not log in the browser what you cannot justify to the user: form contents, identifiers, full URLs.
- Do not use this lesson's collector as production code: it has no authentication, rate limiting per client, storage or retention.

## Failure modes to review
| Failure | What it looks like | Mitigation |
|---|---|---|
| Error storm | 100,000 identical events after one bad deploy | De-duplication, rate limit, server-side limit per client, a kill switch (remote config) |
| PII in events | Messages contain e-mail addresses or tokens | Truncate, redact, never include inputs; review messages thrown by your own code |
| Source maps public | Anyone can read your original code | `hidden` maps uploaded to the vendor; do not deploy `.map` files to the public server |
| Observer effect | The reporter itself throws or blocks | Wrap in try/catch, use `sendBeacon`, no synchronous work on the critical path |
| Blocked by ad blockers or CSP | No data from some users | Send to your own origin; list the endpoint in `connect-src`; expect survivorship bias |
| Wrong denominators | A rate computed on sampled vitals but unsampled errors | Record the sample rate with the event; do not mix |
| Trace header to third parties | Leaks ids and triggers failing preflights | Only same-origin or allow-listed API origins |
| Alert fatigue | Pages at night for harmless spikes | Alert on user-facing symptoms (error rate, p75 LCP) with thresholds that you reviewed |

## Measurements to take (do not invent numbers)
- **Error rate per release:** events per 1,000 sessions, grouped by `appVersion`. Compare the new release with the previous one over the same hours.
- **Field Web Vitals:** p75 of LCP, INP and CLS per page type and device class, per release.
- **Request health:** share of 5xx and the slowest endpoints by `durationMs`, from the `request` events.
- **Telemetry cost:** events per day, bytes per day, and the share dropped by de-duplication and the rate limit.
- A service-level objective of your own, written as a sentence ("95 percent of page loads have INP of 200 ms or less over 28 days") with the number chosen from your measurements and your users' needs.

## Production checklist
- [ ] A single `report()` function; the vendor or collector sits behind it.
- [ ] Errors from all four doors are reported; boundaries only render fallbacks.
- [ ] URLs are redacted; no inputs, tokens or identifiers in events; a privacy notice and, where required, consent.
- [ ] Sampling, de-duplication and rate limits in the client; size and rate limits in the collector.
- [ ] `traceparent` only goes to your own origins; servers log the trace id.
- [ ] Source maps are uploaded to the vendor and not served publicly.
- [ ] Alerts are tied to user-facing symptoms; every alert has an owner and a runbook link.
- [ ] CSP `connect-src` allows the collector origin and nothing else new (lesson 09).

## Try it
**Rung 1, guided.** Overlay `exercise/starter/src/telemetry/report.ts`. It sends `window.location.href` unredacted and has no rate limit or de-duplication (`TODO 1` and `TODO 2`). First reproduce the problem: open `http://localhost:5173/?token=demo-secret-do-not-use`, click "Throw in a click handler" and read the `page` field in the terminal. Then fix both TODOs. Goal: `page` has no query string, and clicking "Throw in a click handler" ten times in a row prints one error line.

No download? Start from Step 4's file and make it match the starter: delete `maxPerMinute`, `seenErrors`, `windowStart`, `sentInWindow` and the whole `redactUrl` function, and replace everything in `report` between the sampling line and `const body` so that the function reads like this:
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
The rest of the function (the `sendBeacon` call and the `fetch` fallback) stays as in Step 4. Reproduce the problem, then restore the Step 4 version.

**Rung 2, change.** Add an optional `area` field to every event (a short label such as `tasks` or `settings` chosen by the code that reports; never a user name or id) and set `telemetry.sampleRate` to 0.5 (it applies to vitals and requests, never to errors). Which field must travel with each event so that analysis stays correct when only half of the sessions send vitals?

**Rung 3, stretch (no single answer).** Write the alert rule and the runbook for "error rate doubled after a deploy": the signal, the threshold, who is paged, the first three diagnostic steps and the rollback decision. Which of this lesson's fields do you need in the event to do step one?

<details><summary>Solution (rung 1)</summary>

**File: `src/telemetry/report.ts`** (the pieces to add; the file is Step 4's)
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
and inside `report`, after the sampling line, the window reset, the de-duplication for `error` events and the rate limit exactly as in Step 4; `page: redactUrl(window.location.href)` in the body. The click handler throws the same message ten times, so the first one is sent and the next nine hit `seenErrors`.
</details>

## Check yourself
1. Which of the four "doors" catches a rejected promise nobody handled? <details><summary>Answer</summary>The `unhandledrejection` event on `window`.</details>
2. Predict: you click "Call /api/ping" and read both the browser event and the server line. What do they share? <details><summary>Answer</summary>The 32-hex-digit trace id.</details>
3. Why are query strings removed from `page`? <details><summary>Answer</summary>They can contain tokens, search terms or personal data; the path is enough for grouping.</details>
4. Why does the collector print `JSON.stringify` of the parsed event instead of the raw body? <details><summary>Answer</summary>To keep each event on one line and prevent forged log lines through line breaks.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| No `[telemetry]` lines | You opened the page from a different server than `npm run dev` or `preview` (the collector lives in them) | Use `http://localhost:5173/` from this project's dev server |
| Typical: `404` on `/telemetry` in the Network tab | The plugin is missing from `vite.config.ts` | Compare with Step 3 |
| Only one line for several clicks | De-duplication working as designed | Wait a minute or change the message |
| `INP` never appears | No interaction followed by a page hide | Click something, then switch tabs |
| TypeScript: `Connect` is not exported by `vite` | A very different Vite version | Use the pinned `8.3.8` |
| `npm.ps1 cannot be loaded` (Windows) | Execution policy | Use `npm.cmd` |

## Best practice
Measure real users, report errors from every door with redaction and limits, and propagate the W3C trace context so one user action can be followed across services. Source: web.dev, Web Vitals https://web.dev/articles/vitals and W3C Trace Context https://www.w3.org/TR/trace-context/

## Going further
- The `web-vitals` README (attribution build, `reportAllChanges`, soft navigations): https://github.com/GoogleChrome/web-vitals
- OpenTelemetry for JavaScript in the browser (experimental, as its page says): https://opentelemetry.io/docs/languages/js/getting-started/browser/. The `traceparent` header you built by hand is what its propagators produce.
- React: `createRoot` options https://react.dev/reference/react-dom/client/createRoot
- Capstone connection: [capstones/web-react chapter 04](../../../../capstones/web-react/tutorials/phase-4-errors/04-errors-and-accessibility.md) covers user-facing error handling.

## Summary
- You reported errors from error boundaries, React root callbacks, `window` errors and unhandled rejections through one function.
- You measured Web Vitals in the field and sent them with `sendBeacon`.
- You propagated `traceparent` and joined a browser event to a server log line.
- You made the telemetry safe: redacted, sampled, de-duplicated, rate-limited and size-limited.

## Next lesson
09. Security and the supply chain: Content Security Policy, XSS and `dangerouslySetInnerHTML`, where to keep tokens, and a lockfile-first install policy.

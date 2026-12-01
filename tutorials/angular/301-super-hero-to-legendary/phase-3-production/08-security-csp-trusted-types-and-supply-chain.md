---
track: angular
level: 301
phase: 3
phase_name: production
lesson: "08"
title: "Security: CSP, Trusted Types, token handling and the supply chain"
time: "100-120 min (two sittings, break after Step 5)"
prerequisites: ["angular-301-04", "angular-201-06"]
versions: { node: "26.13.1", angular: "22.3.0", typescript: "6.0.3", rxjs: "7.8.2" }
verified: not yet run
source: source/angular/301-super-hero-to-legendary/phase-3-production/08-security-csp-trusted-types-and-supply-chain/
assets: []
---

# 08. Security: CSP, Trusted Types, token handling and the supply chain

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
- Explain how Angular stops cross-site scripting (XSS) by default, and which single call turns that protection off.
- Add a strict Content-Security-Policy with a per-request nonce, and Trusted Types enforcement, and show the browser blocking an attack that got past the framework.
- Handle bearer tokens safely: in memory only, sent only to an exact allow-list of origins.
- Enforce a dependency policy (exact versions, lockfile, reviewed install scripts) and list the supply-chain controls a team needs.

## Recap
1. From Angular 201 lesson 06: where does the capstone keep the access token, and what survives a reload? <details><summary>Answer</summary>In memory only; only transient PKCE values use `sessionStorage` and a non-secret hint flag in `localStorage`. A reload costs a silent sign-in.</details>
2. From lesson 04: what is the risk of building absolute URLs from the `Host` header, and which setting guards against it? <details><summary>Answer</summary>An attacker controls the header; `security.allowedHosts` accepts only your own domains.</details>
3. From lesson 07: why is `traceparent` added only to your own API origins? <details><summary>Answer</summary>Third parties must not learn your ids; the same exact-origin idea protects tokens in this lesson.</details>

## Why it matters
A web application runs other people's code (every npm package, every third-party script) in the same page as your user's session, and it takes text from strangers and shows it to other users. Two kinds of failure matter most: **attacker code runs in your page** (XSS), which can read anything the page can, including tokens, and **attacker code runs in your build** (supply chain), which puts the attacker's script in your page for every user. Defence is layered: Angular escapes and sanitizes by default (layer 1); a Content-Security-Policy tells the browser which scripts and styles may run at all (layer 2); Trusted Types stops dangerous DOM writes even if code tries them (layer 3); and token handling plus a dependency policy limit what an attacker gets and how they get in. **No layer is enough alone; each assumes the previous one failed.** This lesson does not replace a security review; it gives the controls and the reasons.

## What you will build
`security-lab`:
- an app page that shows one hostile string three ways (interpolation, `[innerHTML]`, `bypassSecurityTrustHtml`), plus a token demo;
- an in-memory `TokenStore` and a `bearerInterceptor` with an **exact origin allow-list**;
- a production build with **no inline scripts** (`inlineCritical: false`) and a nonce placeholder in `index.html`;
- a 90-line Node server (`server/serve.mjs`) that serves the build with a fresh nonce, a strict CSP, Trusted Types and other headers on every response;
- a **dependency policy check** (`tools/check-dependencies.mjs`) that runs before every build, and an `.npmrc`.

```mermaid
flowchart TD
    A["Hostile text from a user"] --> L1["Layer 1: Angular escapes / sanitizes"]
    L1 -->|"developer calls bypassSecurityTrustHtml"| L3["Layer 3: Trusted Types blocks the write"]
    L3 -->|"policy missing or too wide"| L2["Layer 2: CSP script-src 'self' (no inline handlers, no inline scripts)"]
    L2 --> D["Damage limited: a stolen token is in memory only and sent only to the API origin"]
    S["npm install"] --> P["Layer 4: exact versions, lockfile, reviewed scripts, audit"]
```

## Before you start
- Lessons 04 and 07 finished is helpful. Node 26.13.1, Angular 22.3.0, TypeScript 6.0.3, RxJS 7.8.2 (teaching versions). A Chromium-based browser: Trusted Types is not available in every browser (Angular keeps working where it is not; only the extra protection is missing).
- Time: 100 to 120 minutes in two sittings; break after Step 5.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/angular/301-super-hero-to-legendary/phase-3-production/08-security-csp-trusted-types-and-supply-chain/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- `package-lock.json` is **not** supplied: `npm install` creates it, and the policy check then insists that you commit it.
- No real secrets appear in this lesson. The "token" is the visible string `demo-token-not-a-secret`.

## Steps
### Step 1. Create the folders
**File: `terminal in any folder (Windows PowerShell)`**
```powershell
$root = "$HOME/code101/angular301/lesson08"
New-Item -ItemType Directory -Force -Path "$root/src/app/security", "$root/server", "$root/tools" | Out-Null
Set-Location $root
```

**File: `terminal in any folder (macOS/Linux)`**
```bash
mkdir -p "$HOME/code101/angular301/lesson08"/{src/app/security,server,tools}
cd "$HOME/code101/angular301/lesson08"
```

### Step 2. Configuration and the supply-chain files
**File: `.npmrc`**
```ini
save-exact=true
fund=false
audit-level=high
```
- `save-exact=true`: `npm install <package>` writes `1.2.3` instead of `^1.2.3`, so a fresh install cannot silently pick a newer release that was published after you reviewed.
- `fund=false` removes the funding banner (noise in CI logs).
- `audit-level=high`: `npm audit` fails only for findings at `high` or above; it does not stop a build for a low-severity advisory. Decide this level with your security team.
You will see the file listed as hidden on some systems because it starts with a dot; in VS Code it appears in the explorer.

**File: `package.json`**
```json
{
  "name": "security-lab",
  "version": "1.0.0",
  "private": true,
  "scripts": {
    "ng": "ng",
    "start": "ng serve --host localhost --port 4200",
    "check:deps": "node tools/check-dependencies.mjs",
    "prebuild": "npm run check:deps",
    "build": "ng build",
    "serve:prod": "node server/serve.mjs"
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
There is no `postinstall`, `preinstall` or `install` script of our own: anything in those runs on every developer machine and CI worker the moment someone installs the project, which is why the policy check forbids them. `prebuild` makes the check part of every build, as in lesson 01.

Install (this creates `package-lock.json`, which you **commit**):
```bash
npm install --no-audit --no-fund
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
              "optimization": {
                "scripts": true,
                "styles": {
                  "minify": true,
                  "inlineCritical": false
                }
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
            "headers": {
              "Content-Security-Policy": "require-trusted-types-for 'script'; trusted-types angular angular#bundler"
            }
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
Two changes to understand:
- `optimization.styles.inlineCritical: false` (production). By default the build inlines the "critical" CSS into `index.html` and loads the rest with a small **inline script**, which a strict CSP (`script-src 'self'`) would block. Turning it off means `index.html` contains no inline script, so we can forbid inline scripts completely. The cost: the first render waits for one more stylesheet request (measure it, Measurements 3). Leaving `subresourceIntegrity` at its default (off) also avoids an inline import map.
- `serve.options.headers`: sends the Trusted Types part of the policy even from `ng serve`, so you meet violations while developing, not in production. The development server needs more CSP freedom for its own live-reload code, which is why the full policy is only applied by `server/serve.mjs`.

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
  <title>Security lab</title>
  <base href="/">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <link rel="icon" href="data:,">
</head>
<body>
  <app-root ngCspNonce="__CSP_NONCE__"></app-root>
</body>
</html>
```
Angular adds `<style>` elements at run time for component styles. A strict `style-src` blocks them unless they carry the page's **nonce**: a random value, new for every response, that appears both in the CSP header and in the element. The `ngCspNonce` attribute on the root element is how Angular learns the nonce. The text `__CSP_NONCE__` is a **placeholder**: the server replaces it on each response. (Never hard-code a fixed value: an attacker who can read it once could reuse it.)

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

button {
  min-block-size: 2.75rem;
  padding-inline: 1rem;
  margin-inline-end: 0.5rem;
}
```
`.gitignore` and `tsconfig.app.json` are the same as in earlier lessons (closing block).

### Step 3. The application
**File: `src/main.ts`**
```ts
import { bootstrapApplication } from '@angular/platform-browser';
import { appConfig } from './app/app.config';
import { App } from './app/app';

bootstrapApplication(App, appConfig)
  .catch((err) => console.error(err));
```

**File: `src/app/app.config.ts`**
```ts
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { bearerInterceptor } from './security/bearer.interceptor';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideHttpClient(withInterceptors([bearerInterceptor]))
  ]
};
```

**File: `src/app/app.ts`**
```ts
import { ChangeDetectionStrategy, Component } from '@angular/core';
import { TokenDemo } from './token-demo';
import { XssDemo } from './xss-demo';

@Component({
  selector: 'app-root',
  imports: [XssDemo, TokenDemo],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <main>
      <h1>Security lab</h1>
      <app-xss-demo />
      <app-token-demo />
    </main>
  `
})
export class App {}
```

**File: `src/app/xss-demo.ts`**
```ts
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { DomSanitizer } from '@angular/platform-browser';

@Component({
  selector: 'app-xss-demo',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section aria-labelledby="xss-heading">
      <h2 id="xss-heading">Untrusted text</h2>
      <label for="payload">Text from "the user"</label>
      <input id="payload" #box [value]="payload()" (input)="payload.set(box.value)" size="60" />

      <h3>Interpolation (escaped)</h3>
      <p>{{ payload() }}</p>

      <h3>innerHTML (sanitized by Angular)</h3>
      <p [innerHTML]="payload()"></p>

      <h3>bypassSecurityTrustHtml (dangerous)</h3>
      <button type="button" (click)="trustIt.set(true)">Trust it</button>
      @if (trusted(); as html) {
        <p [innerHTML]="html"></p>
      }
    </section>
  `
})
export class XssDemo {
  private readonly sanitizer = inject(DomSanitizer);

  protected readonly payload = signal(`<img src="x" onerror="document.title='pwned'"><b>bold</b>`);
  protected readonly trustIt = signal(false);

  // Marking user text as trusted HTML is the one line that turns Angular's protection off. This lesson shows the browser stopping it.
  protected readonly trusted = computed(() => (this.trustIt() ? this.sanitizer.bypassSecurityTrustHtml(this.payload()) : null));
}
```
Three ways to show the same hostile text:
1. `{{ payload() }}` **escapes** it: the browser displays the characters `<img ...>` as text. Safe, and the default for all interpolation.
2. `[innerHTML]` is treated as HTML, so Angular's **sanitizer** parses it and removes what is dangerous (the `onerror` attribute) while keeping harmless markup (`<b>`). Angular prints a development-mode warning when it removed something.
3. `bypassSecurityTrustHtml` is a promise to Angular that **you** checked the text. Nobody checked it. This is the call to search for in code review (`grep -r "bypassSecurityTrust" src`): every use needs a written justification and a security reviewer.

**File: `src/app/token-demo.ts`**
```ts
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { isApiRequest } from './security/bearer.interceptor';
import { TokenStore } from './security/token-store';

@Component({
  selector: 'app-token-demo',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section aria-labelledby="token-heading">
      <h2 id="token-heading">Where the bearer token may go</h2>
      <p>Signed in: {{ store.signedIn() ? 'yes' : 'no' }}</p>
      <button type="button" (click)="store.set('demo-token-not-a-secret', 300)">Sign in (demo token)</button>
      <button type="button" (click)="store.clear()">Sign out</button>
      <ul>
        @for (url of urls; track url) {
          <li>{{ url }}: {{ attached(url) ? 'token attached' : 'no token' }}</li>
        }
      </ul>
    </section>
  `
})
export class TokenDemo {
  protected readonly store = inject(TokenStore);
  protected readonly urls = [
    'http://localhost:8000/v1/tasks',
    'https://evil.example/steal',
    '/assets/logo.svg',
    'http://localhost.evil.example:8000/v1/tasks'
  ];

  protected attached(url: string): boolean {
    return this.store.signedIn() && isApiRequest(url);
  }
}
```

**File: `src/app/security/token-store.ts`**
```ts
import { Injectable, computed, signal } from '@angular/core';

interface Session {
  readonly token: string;
  readonly expiresAt: number;
}

// The token lives only in this object's memory: not in localStorage, sessionStorage, a cookie readable by scripts, or the URL.
// A reload forgets it; the sign-in flow (Angular 201 lesson 06) gets a new one without asking the user again.
@Injectable({ providedIn: 'root' })
export class TokenStore {
  private readonly session = signal<Session | null>(null);
  readonly signedIn = computed(() => this.session() !== null);

  set(token: string, expiresInSeconds: number): void {
    this.session.set({ token, expiresAt: Date.now() + expiresInSeconds * 1000 });
  }

  get(): string | null {
    const current = this.session();
    if (!current || Date.now() >= current.expiresAt) {
      return null;
    }
    return current.token;
  }

  clear(): void {
    this.session.set(null);
  }
}
```

**File: `src/app/security/bearer.interceptor.ts`**
```ts
import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { TokenStore } from './token-store';

// An exact allow-list of origins that may receive the token. Never a prefix check on the URL text.
const API_ORIGINS: readonly string[] = ['http://localhost:8000'];

export function isApiRequest(url: string): boolean {
  try {
    return API_ORIGINS.includes(new URL(url, location.origin).origin);
  } catch {
    return false;
  }
}

export const bearerInterceptor: HttpInterceptorFn = (request, next) => {
  const token = inject(TokenStore).get();
  if (!token || !isApiRequest(request.url)) {
    return next(request);
  }
  return next(request.clone({ setHeaders: { Authorization: `Bearer ${token}` } }));
};
```
`new URL(url, location.origin).origin` turns any URL (absolute, relative, tricky) into `scheme://host:port` the way the browser itself will interpret it, and then **exact equality** with the list decides. The classic bug is `url.startsWith('http://localhost')`, which also matches `http://localhost.evil.example`. The `try/catch` makes an unparsable URL "not an API request". The stored session also has an **expiry**, so an old token is not sent.

### Step 4. The dependency policy check
**File: `tools/check-dependencies.mjs`**
```js
// A dependency policy check without extra tools: every dependency pinned to an exact version, a committed lockfile,
// save-exact in .npmrc, and no install-time scripts of our own.
import { existsSync, readFileSync } from 'node:fs';

const manifest = JSON.parse(readFileSync('package.json', 'utf8'));
const npmrc = existsSync('.npmrc') ? readFileSync('.npmrc', 'utf8') : '';
const exactVersion = /^\d+\.\d+\.\d+(?:-[0-9A-Za-z.-]+)?$/;
const problems = [];
let count = 0;

for (const group of ['dependencies', 'devDependencies', 'optionalDependencies']) {
  for (const [name, range] of Object.entries(manifest[group] ?? {})) {
    count += 1;
    if (!exactVersion.test(range)) {
      problems.push(`${group}.${name}: "${range}" is not an exact version (ranges, tags, git and file sources are not allowed)`);
    }
  }
}

if (!/^save-exact\s*=\s*true$/m.test(npmrc)) {
  problems.push('.npmrc must contain save-exact=true');
}
if (!existsSync('package-lock.json')) {
  problems.push('package-lock.json is missing: run "npm install" once and commit the file');
}
for (const script of ['preinstall', 'install', 'postinstall']) {
  if (manifest.scripts?.[script]) {
    problems.push(`scripts.${script} runs code at install time: remove it or review it as a security change`);
  }
}

if (problems.length > 0) {
  console.error(`${problems.length} dependency policy problem(s):`);
  for (const problem of problems) {
    console.error(`  ${problem}`);
  }
  process.exit(1);
}

console.log(`Checked ${count} dependencies: all pinned, lockfile present.`);
```
This checks only **your own manifest**. The packages you depend on have their own dependencies (hundreds of them); the lockfile pins those, and `npm audit` and your review process look at them. A policy script is a guard against *accidental* drift, not a defence against a malicious package.

### Step 5. The production-like server
**File: `server/serve.mjs`**
```js
// A production-like static server for the built app: per-request CSP nonce and security headers.
// For the lesson only. In production the same headers are set by your reverse proxy, CDN edge function or SSR server.
import { randomBytes } from 'node:crypto';
import { createReadStream, existsSync, readFileSync, statSync } from 'node:fs';
import { createServer } from 'node:http';
import { extname, resolve, sep } from 'node:path';

const root = resolve('dist', 'tasks-app', 'browser');
const port = Number(process.env.PORT ?? 8080);
const indexTemplate = readFileSync(resolve(root, 'index.html'), 'utf8');

const types = {
  '.html': 'text/html; charset=utf-8',
  '.js': 'text/javascript',
  '.css': 'text/css',
  '.json': 'application/json',
  '.svg': 'image/svg+xml',
  '.txt': 'text/plain'
};

const baseHeaders = {
  'X-Content-Type-Options': 'nosniff',
  'Referrer-Policy': 'strict-origin-when-cross-origin',
  'Permissions-Policy': 'camera=(), microphone=(), geolocation=()',
  'Cross-Origin-Opener-Policy': 'same-origin'
};

function policy(nonce) {
  return [
    "default-src 'self'",
    "script-src 'self'",
    `style-src 'self' 'nonce-${nonce}'`,
    "img-src 'self' data:",
    "connect-src 'self' http://localhost:8000",
    "base-uri 'self'",
    "object-src 'none'",
    "form-action 'self'",
    "frame-ancestors 'none'",
    "require-trusted-types-for 'script'",
    'trusted-types angular angular#bundler'
  ].join('; ');
}

function serveFile(pathname, request, response) {
  let decoded;
  try {
    decoded = decodeURIComponent(pathname);
  } catch {
    response.writeHead(400, baseHeaders).end();
    return;
  }
  const file = resolve(root, `.${decoded}`);
  const type = types[extname(file)];
  if (!file.startsWith(root + sep) || !type || !existsSync(file) || !statSync(file).isFile()) {
    response.writeHead(404, baseHeaders).end();
    return;
  }
  response.writeHead(200, { ...baseHeaders, 'Content-Type': type, 'Cache-Control': 'public, max-age=31536000, immutable' });
  if (request.method === 'HEAD') {
    response.end();
    return;
  }
  createReadStream(file).pipe(response);
}

createServer((request, response) => {
  if (request.method !== 'GET' && request.method !== 'HEAD') {
    response.writeHead(405, { ...baseHeaders, Allow: 'GET, HEAD' }).end();
    return;
  }
  const { pathname } = new URL(request.url ?? '/', 'http://localhost');
  if (pathname === '/' || pathname === '/index.html') {
    // A new, unpredictable nonce for every response, so the HTML must never be cached.
    const nonce = randomBytes(16).toString('base64');
    response.writeHead(200, {
      ...baseHeaders,
      'Content-Type': types['.html'],
      'Content-Security-Policy': policy(nonce),
      'Cache-Control': 'no-store'
    });
    response.end(request.method === 'HEAD' ? undefined : indexTemplate.replaceAll('__CSP_NONCE__', nonce));
    return;
  }
  serveFile(pathname, request, response);
}).listen(port, 'localhost', () => {
  console.log(`Production-like server on http://localhost:${port}`);
});
```
**The policy, directive by directive:**
| Directive | Meaning | If you remove it |
|---|---|---|
| `default-src 'self'` | Anything not listed below may only come from our own origin | Other resource types (fonts, media, workers) may load from anywhere |
| `script-src 'self'` | Scripts only from our files. **No inline scripts, no `eval`, no `onerror="..."` attributes** | Injected `<script>` or event-handler attributes would run |
| `style-src 'self' 'nonce-...'` | Our stylesheets, plus style elements that carry this response's nonce (Angular's component styles) | Without the nonce, Angular's styles are blocked; with `'unsafe-inline'` instead, injected styles are allowed |
| `img-src 'self' data:` | Images from us or inline `data:` images | Tracking pixels from other sites are blocked (keep it that way) |
| `connect-src 'self' http://localhost:8000` | `fetch`, XHR and WebSocket targets: us and the API. Replace with your real API and identity-provider origins | Stolen data could be sent to any host (this directive limits **exfiltration**) |
| `base-uri 'self'` | A `<base>` tag injected by an attacker cannot redirect relative URLs | Relative script paths could be redirected |
| `object-src 'none'` | No plugins | Legacy plugin content |
| `form-action 'self'` | Forms can only submit to us | An injected form could post credentials elsewhere |
| `frame-ancestors 'none'` | Nobody may put the page in a frame (clickjacking). Works only as an HTTP header, not in a `<meta>` tag | Clickjacking |
| `require-trusted-types-for 'script'` | Dangerous DOM sinks (`innerHTML`, `eval`, script URLs) accept only **Trusted Types** objects | Strings could be assigned to dangerous sinks |
| `trusted-types angular angular#bundler` | Only these two policy names may be created. `angular` is Angular's reviewed internal policy, `angular#bundler` is used for lazy chunks | A new policy name such as `angular#unsafe-bypass` is refused (this is what blocks the demo button) |
Other headers: `X-Content-Type-Options: nosniff` (the browser must not guess a type), `Referrer-Policy` (limits what leaks in the `Referer` header), `Permissions-Policy` (switches off powerful features we do not use), `Cross-Origin-Opener-Policy: same-origin` (isolates the page from windows that opened it).

**The server code:** `indexTemplate` is read once; for `/` it creates 16 random bytes (`randomBytes`), base64-encodes them as the nonce, replaces **every** `__CSP_NONCE__` in the HTML with it, and sends the same value in the `style-src` directive. `Cache-Control: no-store` keeps proxies from serving one nonce to many people (the Angular security guide warns against generating nonces at an origin behind a caching CDN and suggests generating them at the edge). `serveFile` is a minimal static file server written defensively: `resolve` plus a `startsWith(root + sep)` check blocks `../` path traversal, a file extension must be on the list (so a `.map` source map file is never served), only `GET` and `HEAD` are allowed.

**Break point.** All files exist. Build and run.

## Run it
```bash
npm run check:deps
```
Expected output (derived from the code; npm prints two header lines first):
```text
Checked 11 dependencies: all pinned, lockfile present.
```
The count 11 is the 7 `dependencies` plus the 4 `devDependencies`. Now try the failure: change `"rxjs": "7.8.2"` to `"rxjs": "^7.8.2"` and run it again. Expected (not yet run): exit code 1 and
```text
1 dependency policy problem(s):
  dependencies.rxjs: "^7.8.2" is not an exact version (ranges, tags, git and file sources are not allowed)
```
Put the exact version back. Then:
```bash
npm run build
npm run serve:prod
```
`npm run build` runs the check first. Expected from `serve:prod`:
```text
Production-like server on http://localhost:8080
```
**Predict first:** you request the home page twice. What will be different between the two `Content-Security-Policy` headers, and what will `ngCspNonce="..."` contain in the HTML?

Check the headers in a second terminal. macOS/Linux:
```bash
curl -s -D - -o /dev/null http://localhost:8080/
curl -s http://localhost:8080/ | grep -o 'ngCspNonce="[^"]*"'
curl -s -o /dev/null -w '%{http_code}\n' http://localhost:8080/main.js.map
```
Windows PowerShell:
```powershell
curl.exe -s -D - -o NUL http://localhost:8080/
(curl.exe -s http://localhost:8080/ | Select-String -Pattern 'ngCspNonce="[^"]*"').Matches.Value
curl.exe -s -o NUL -w '%{http_code}' http://localhost:8080/main.js.map
```
Expected (derived from the code, not yet run):
1. A status `200` and the headers from the table: `Content-Security-Policy: default-src 'self'; script-src 'self'; style-src 'self' 'nonce-<random base64>'; ...`, `Cache-Control: no-store`, `X-Content-Type-Options: nosniff` and the rest. **Each request shows a different nonce**, and the same value appears in `ngCspNonce="..."`. The placeholder text `__CSP_NONCE__` never appears.
2. `404` for `main.js.map` (there is no such file, and maps are never served).

Now the browser. Open http://localhost:8080/ with DevTools open (Console tab):
- The page shows "Security lab", the hostile text in the input, and three headings. **Interpolation** shows the raw characters `<img src="x" onerror="document.title='pwned'"><b>bold</b>`. **innerHTML** shows **bold** text (and maybe a broken-image icon; the `onerror` attribute is gone, and the tab title does **not** change to "pwned").
- Press **Trust it**. Expected: the browser **refuses** the write and the console shows a Trusted Types or CSP violation (typical wording: "Refused to create a TrustedTypePolicy named 'angular#unsafe-bypass' because it violates the following Content Security Policy directive: trusted-types angular angular#bundler" or "This document requires 'TrustedHTML' assignment"). The tab title still does not change. Two independent layers (Trusted Types, and the CSP that forbids inline event handlers) each stop this attack.
- Press **Sign in (demo token)**. Expected list: `http://localhost:8000/v1/tasks: token attached`; `https://evil.example/steal: no token`; `/assets/logo.svg: no token`; `http://localhost.evil.example:8000/v1/tasks: no token`. After **Sign out**, all four say "no token".
- The console should show **no** CSP violation for the page's own scripts and styles on load (if you see one mentioning a blocked inline style or script, read it: it names the directive and the source).

Development server for contrast: `npm start` and open http://localhost:4200/. The Trusted Types header is sent, so **Trust it** also fails there, but the full policy is not applied.

## How it works
1. **Layer 1, Angular.** Interpolation escapes; property bindings to dangerous sinks (`innerHTML`, `href`, `src`) are sanitized by context. Templates themselves are trusted code: never build a template from user input, and use the ahead-of-time compiler (the default).
2. **Layer 2, CSP.** The browser reads the header and refuses anything not allowed. `script-src 'self'` removes the largest class of XSS impact: injected inline script and handler attributes simply do not run. A nonce lets known-good inline `<style>` elements through without allowing all inline styles.
3. **Layer 3, Trusted Types.** With `require-trusted-types-for 'script'`, a string assigned to a dangerous sink throws; only objects made by a **named policy** are accepted. The named policies are the **list of code you must review**: `angular` (Angular's internals) and `angular#bundler` (lazy chunks). `angular#unsafe-bypass` is needed only if you call the `bypassSecurityTrust*` methods, and not listing it makes any such call fail at run time.
4. **Tokens.** In memory, a token can be used only by code that runs in the live page; in `localStorage` any injected script reads it at once, and it survives for months. The in-memory approach costs a silent sign-in on every reload.
5. **The supply chain.** Your build installs code written by thousands of strangers and may run their scripts. Pins and a lockfile make the installed tree reproducible and reviewable; review of **changes** to the lockfile is the real control.

**Misconception:** "Angular is safe from XSS, so a CSP is optional." Angular protects the paths it controls. Bugs, `bypassSecurityTrust*`, third-party libraries that write to the DOM, and compromised dependencies bypass it. The CSP and Trusted Types are the net.

### Why this, not that (ADR 08a: where does the access token live?)
| Option | For | Against |
|---|---|---|
| In memory only (this lesson, and the capstone) | A script that runs later (after an XSS) cannot read a token from storage; nothing persists | A reload loses it: silent re-authentication needed; an XSS **can** still use the running app's token while the page is open |
| `sessionStorage` | Survives reload in a tab | Readable by any script on the origin; copied to new tabs opened from it in some cases |
| `localStorage` | Persistent and shared across tabs | Readable by any script on the origin, forever, by every tab. Not acceptable for access or refresh tokens |
| An `HttpOnly`, `Secure`, `SameSite` cookie set by a **backend-for-frontend** (BFF) | Scripts cannot read it at all; the browser attaches it | Needs a server component, CSRF protection and a different deployment; the strongest option for a high-risk app |
**Decision:** memory plus silent re-entry for the capstone's single-page app; a BFF when the data is sensitive or the identity provider cannot do silent sign-in. See the capstone TDD (section 7.3) and RFC 9700.

### Why this, not that (ADR 08b: the style nonce or `'unsafe-inline'`?)
The web-angular capstone allows `style-src 'unsafe-inline'` as a documented exception because it serves static files without a per-response nonce, and lists nonce-based styles as a stretch goal: this lesson is that stretch goal. The nonce needs a server or edge function that rewrites `index.html` per response; on a purely static host without edge logic, the choices are `'unsafe-inline'` for styles only (scripts stay strict), or the build option `security.autoCsp` (it hashes inline **scripts**; it does not cover styles and cannot be combined with server-side rendering).

## When not to use this
- The development server for a full policy: it needs inline code for live reload. Test the policy against the production build.
- A static `'nonce-...'` baked into the HTML, or a nonce generated at the origin and cached by a CDN: it is then public and reusable. Generate the nonce at the edge, or use hashes.
- Trusted Types enforcement before you inventory third-party code that writes `innerHTML` (analytics tags, widgets, older libraries): turn it on in **report-only** mode first.
- `ignore-scripts=true` on every install without testing: some packages need their install scripts (native modules). Try `npm ci --ignore-scripts` in a throw-away folder and allow-list what breaks.
- Any of this as a substitute for server-side authorization. A client can always be modified; the server decides what a token may do.

## Failure modes to review
| Failure | What it looks like | Guard |
|---|---|---|
| `'unsafe-inline'` creeping into `script-src` | A "temporary" fix to make a widget work disables the policy | CSP changes are security changes (code owners); keep a test that fetches the headers |
| Policy breaks the app in production only | Blank page, console full of "Refused to ..." | Deploy `Content-Security-Policy-Report-Only` first with a report endpoint, read the reports, then enforce |
| Cached nonce | Many users share one nonce | `Cache-Control: no-store` on the HTML; nonce at the edge |
| Inline `style="..."` attributes | Styles missing under CSP | Use classes, or Angular style bindings (`[style.width]`), which use the CSS object model and are allowed |
| Third-party script added later | A new tag manager needs `unsafe-inline` or new origins | A review process for every new origin in the policy |
| Token sent to the wrong origin | An open redirect or a lookalike host gets the token | Exact origin allow-list (as here); no tokens in URLs |
| Token in logs or error reports | The token appears in telemetry (lesson 07) | Redaction of `eyJ...` patterns; never log request headers |
| Install-time attack | A new dependency version runs a malicious script on every machine | Exact pins, lockfile review, `npm ci` in CI, `--ignore-scripts` where possible, a delay before adopting brand-new releases |
| Typosquatting and confusion | A package named like a popular one | Review new dependency names in pull requests; use a registry proxy with an allow-list |
| Abandoned or compromised maintainer | Advisory arrives months later | `npm audit` on a schedule, `npm audit signatures`, automated update pull requests, an owner for every dependency |

## Measurements to take
1. **Policy health:** the number of CSP violation reports per day in report-only mode, grouped by directive and blocked source (a stable zero before you enforce).
2. **Cost of strictness:** the first render time with `inlineCritical: false` versus `true` (lesson 03's lab tools): write the difference down before you decide it is acceptable.
3. **Dependency surface:** the number of packages in `package-lock.json` (`npm ls --all` lists them), the number with install scripts (`npm query ":attr(scripts, [postinstall])"` is one way to list them), and the age of the oldest one.
4. **Audit status:** `npm audit --omit=dev` findings by severity, with time to remediation; the percentage of dependencies updated in the last quarter.
5. **Review coverage:** the number of `bypassSecurityTrust`, `innerHTML`, `eval` and `Function(` occurrences in your source (`grep -rn`); it should be zero or each one should have a ticket.

## Production checklist
- [ ] CSP is delivered as an HTTP header with a per-response nonce (or hashes), `script-src` without `'unsafe-inline'` or `'unsafe-eval'`, `frame-ancestors`, `base-uri`, `object-src` and a precise `connect-src`.
- [ ] Trusted Types enforced with a list of named policies you can explain; the report-only trial is finished.
- [ ] No `bypassSecurityTrust*` without a security-reviewed justification; no `eval`, `new Function`, or dynamic template compilation.
- [ ] Tokens are held in memory or in `HttpOnly` cookies, sent only to exact origins, never in URLs, logs or storage readable by scripts.
- [ ] All dependencies are exact; `package-lock.json` is committed; CI uses `npm ci`; install scripts are reviewed; `npm audit` and `npm audit signatures` run on a schedule with an owner.
- [ ] Source maps are not deployed (lesson 07); security headers are verified by an automated request in the release pipeline.
- [ ] Cookies, CORS and CSRF protection are designed on the server side; the client cannot enforce them.

## Try it
Starter file: `exercise/starter/src/app/security/bearer.interceptor.ts` (copy it over the project file, or replace the content of your `bearer.interceptor.ts` with this text).

**File: `exercise/starter/src/app/security/bearer.interceptor.ts`**
```ts
import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { TokenStore } from './token-store';

// TODO 1: this check is wrong. "http://localhost.evil.example:8000/v1/tasks" starts with "http://localhost", so it gets the token.
// TODO 2: replace it by an exact allow-list of origins: build the URL with new URL(url, location.origin), read its .origin,
//         and compare it with the list ['http://localhost:8000']. A URL that cannot be parsed must not get the token.
export function isApiRequest(url: string): boolean {
  return url.startsWith('http://localhost');
}

export const bearerInterceptor: HttpInterceptorFn = (request, next) => {
  const token = inject(TokenStore).get();
  if (!token || !isApiRequest(request.url)) {
    return next(request);
  }
  return next(request.clone({ setHeaders: { Authorization: `Bearer ${token}` } }));
};
```
1. **Guided:** the starter uses the prefix check. Predict what the fourth line of the token list shows after sign-in, then follow the two TODOs to compare **origins** with an exact allow-list. Read the result again.
2. **Change:** the API also exists at `https://api.example.com`. Which **two** places must change so that tokens may be sent there and the browser may connect there? (Hint: one is code, one is the policy header.) Why is adding `https:` as a whole to `connect-src` a bad idea?
3. **Stretch (optional):** write the plan to roll the CSP out on a live site: report-only period, how to collect reports, who reviews them, the exit criteria for enforcing, and the rollback path.

<details><summary>Solution</summary>

**File: `exercise/solution/src/app/security/bearer.interceptor.ts`**
```ts
import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { TokenStore } from './token-store';

// An exact allow-list of origins that may receive the token. Never a prefix check on the URL text.
const API_ORIGINS: readonly string[] = ['http://localhost:8000'];

export function isApiRequest(url: string): boolean {
  try {
    return API_ORIGINS.includes(new URL(url, location.origin).origin);
  } catch {
    return false;
  }
}

export const bearerInterceptor: HttpInterceptorFn = (request, next) => {
  const token = inject(TokenStore).get();
  if (!token || !isApiRequest(request.url)) {
    return next(request);
  }
  return next(request.clone({ setHeaders: { Authorization: `Bearer ${token}` } }));
};
```
With the starter, the fourth line says "token attached" for `http://localhost.evil.example:8000/v1/tasks`: that is the vulnerability; with the solution it says "no token". Rung 2: add `'https://api.example.com'` to `API_ORIGINS` and to the `connect-src` directive in `server/serve.mjs`. Allowing all of `https:` in `connect-src` would let injected code send stolen data to any HTTPS host, which defeats the directive's purpose. Rung 3: ship `Content-Security-Policy-Report-Only` with a `report-to` endpoint for at least a full release cycle; triage reports by blocked source; fix or allow-list each; enforce when new reports are only from known-bad sources (browser extensions); keep the report-only header running next to the enforcing one for new changes; rollback is one header change at the edge.

</details>

## Check yourself
1. Which of the three renderings is safe by default, and which call must be justified in every review? <details><summary>Answer</summary>Interpolation is escaped and safe; `[innerHTML]` is sanitized; `bypassSecurityTrustHtml` turns protection off and needs a reviewed justification.</details>
2. Why must the nonce change on every response? <details><summary>Answer</summary>If it is predictable or reused, an attacker who learns it can add their own `<style>` or script element with the same nonce.</details>
3. What does `trusted-types angular angular#bundler` do to a call of `bypassSecurityTrustHtml`? <details><summary>Answer</summary>Angular would need the policy `angular#unsafe-bypass`, which is not listed, so the browser refuses to create it and the write fails.</details>
4. Find the bug: `isApiRequest(url)` returns `url.startsWith('http://localhost')`. <details><summary>Answer</summary>It also matches `http://localhost.evil.example`; compare the parsed origin with an exact list.</details>
5. Why does `check:deps` forbid a `postinstall` script in your own manifest? <details><summary>Answer</summary>It runs arbitrary code on every machine that installs the project; adding one should be a reviewed security change.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| `npm run build` stops with `package-lock.json is missing` | You did not run `npm install`, or the lockfile is git-ignored | Run `npm install` and commit the lockfile |
| The page is blank with `Refused to apply inline style` or `Refused to execute inline script` in the console (typical wording) | The nonce is missing (you opened the build with another static server) or `inlineCritical` is still `true` | Use `npm run serve:prod`; set `inlineCritical: false`; rebuild |
| `ENOENT ... dist/tasks-app/browser/index.html` when starting `serve:prod` | The project was not built, or the project name is not `tasks-app` | Run `npm run build` first |
| Both curl nonces are identical | A proxy or an older server answers instead of `serve.mjs` | Stop other servers on port 8080 |
| `Trust it` does nothing visible on the dev server | Expected: the Trusted Types header also applies there; check the console | Read the violation message |
| `EADDRINUSE` on port 8080 | Another process uses it | Set `PORT=8081` (macOS/Linux `PORT=8081 npm run serve:prod`; PowerShell `$env:PORT=8081; npm run serve:prod`) |
| `npm install` rewrites versions with `^` | `.npmrc` is not in the project folder, so `save-exact` is not applied | Put `.npmrc` next to `package.json` |

## Best practice
Defend in layers: framework escaping, a strict CSP with a per-response nonce, Trusted Types, tokens in memory sent only to exact origins, and a pinned, reviewed dependency tree. Source: Angular, Security https://angular.dev/best-practices/security , OWASP, Content Security Policy Cheat Sheet https://cheatsheetseries.owasp.org/cheatsheets/Content_Security_Policy_Cheat_Sheet.html and MDN, Content-Security-Policy https://developer.mozilla.org/en-US/docs/Web/HTTP/Guides/CSP

## Going further
- Trusted Types: https://web.dev/articles/trusted-types
- npm, Securing your supply chain (provenance, audit signatures): https://docs.npmjs.com/about-registry-signatures
- OWASP Dependency and Software Supply Chain guidance: https://owasp.org/www-project-top-ten/
- Capstone link: `capstones/web-angular` TDD section 7 (token storage, CSP) and phase 5 (nginx headers). Lesson 10 uses this lesson's checklist as part of the production review.

## Summary
- You showed one hostile string being escaped, sanitized and finally blocked by Trusted Types and the CSP.
- You served a strict policy with a fresh nonce on every response, with no inline scripts in the build.
- You kept the token in memory, sent it only to exact origins, and enforced a dependency policy before every build.

## Next lesson
09. Upgrade strategy: how to move across Angular majors with `ng update`, how to ship your own migration schematic, and how to run a deprecation policy.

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

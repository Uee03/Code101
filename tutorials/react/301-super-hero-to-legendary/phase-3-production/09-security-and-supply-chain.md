---
track: react
level: 301
phase: 3
phase_name: production
lesson: "09"
title: "Security and the supply chain"
time: "80-100 min"
prerequisites: [react.301.3.08, react.201.2.06]
versions: { node: "26.13.1", npm: "11.20.0", react: "19.3.1", vite: "8.3.8", typescript: "5.9.3", dompurify: "3.5.0" }
verified: not yet run
source: source/react/301-super-hero-to-legendary/phase-3-production/09-security-and-supply-chain/
assets: []
---

# 09. Security and the supply chain

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
- Explain how cross-site scripting (XSS) still happens in a React app and show the difference between text, sanitized HTML and raw HTML.
- Write a Content Security Policy (CSP) and the other response headers a front-end host must send, and explain each directive.
- Compare token storage options (memory, `localStorage`, HttpOnly cookie with a backend-for-frontend) and say what each defends against.
- Build a supply-chain policy for npm: lockfile-first installs, exact versions, no install scripts by default, signature and audit checks in CI, automated update pull requests.

## Recap
1. 201.06: why is a browser app a "public client"? <details><summary>Answer</summary>It cannot keep a secret: any code or storage the page can read, an attacker script in the page can read too.</details>
2. Lesson 08: why must the collector size-limit and re-serialize what it logs? <details><summary>Answer</summary>To stop oversized bodies and forged log lines; the same "never trust input" rule applies everywhere in this lesson.</details>
3. Lesson 07: why is a Server Function a public endpoint? <details><summary>Answer</summary>It can be called with a direct POST, so it must authenticate, authorize and validate itself.</details>

## Why it matters
React escapes text by default, so a React app starts safer than most. Real incidents rarely break that default; they go around it: a `dangerouslySetInnerHTML` for "just this one rich-text field", a user-controlled URL put in an `href`, a markdown renderer, a third-party widget, a token in `localStorage`, a dependency that gets a malicious update. Security work is not one fix but layers: **prevent** (escape, sanitize), **contain** (CSP, token handling), **detect** (lesson 08) and **recover** (rotation, rollback, lesson 10). Each layer assumes the one before it will sometimes fail.

## What you will build
Project `security-lab`:
- an XSS demo: three comments, one harmless and two with attacker-style payloads that only change the page title, shown as text, sanitized, or raw;
- strict security headers on the production-like server (`vite preview`), including a CSP that blocks inline scripts;
- a token-storage demo that shows what injected script can read from web storage;
- supply-chain controls: `.npmrc`, an exact-version policy script, a GitHub Actions workflow and a Dependabot file.

## Before you start
- Prerequisites: [lesson 08](08-observability.md), 201.06 (OIDC login). Node 26.13.1, npm 11.20.0, Chrome or Edge, a terminal with `curl` (Windows 10 and later include `curl.exe`).
- Teaching version read from the npm registry on 2026-12-01: `dompurify` 3.5.0. The workflow uses the major tags `actions/checkout@v7` and `actions/setup-node@v7` (latest releases read from GitHub on 2026-12-01).
- Time: 80-100 minutes. Folder `code101/react301/lesson09`.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/react/301-super-hero-to-legendary/phase-3-production/09-security-and-supply-chain/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- No `package-lock.json` is supplied; `npm install` creates it (commit it; `npm ci` needs it). Everything in this lab is a **fake**: there are no real tokens, accounts or secrets. Tests are not part of this track.

## Steps

### Step 1. A short threat model
| Threat | How it reaches a React app | Main defences |
|---|---|---|
| **XSS** (attacker script runs in your page) | Raw HTML (`dangerouslySetInnerHTML`), `javascript:` URLs, vulnerable or malicious dependencies, markdown or CMS content, injected JSON in server-rendered pages | Escape by default; sanitize when HTML is a requirement; CSP; keep dependencies clean |
| **Token theft** | Script reading `localStorage` or `sessionStorage`; tokens in URLs or logs | Do not store long-lived tokens where script can read them; short lifetimes; rotation; BFF with HttpOnly cookies |
| **CSRF** (a foreign site makes the browser send your cookie) | Cookie-based sessions | `SameSite` cookies, anti-forgery tokens, checking `Origin`; irrelevant for bearer tokens in headers |
| **Clickjacking** | Your page framed by another site | `frame-ancestors 'none'` (CSP) |
| **Supply chain** | A dependency, an install script, a build action or a CDN script changes under you | Lockfile, pinned versions, signature checks, no unnecessary scripts, review, small dependency set |
| **Sensitive data in the bundle** | Anything in `VITE_*` variables or the source ships to every visitor | Never put a secret in a front-end build; the browser is not a safe place |

**The misconception to correct first:** "React is safe from XSS". React escapes values inserted as text. It does not protect what you hand to it as HTML or as a URL.

### Step 2. Folders and project files
Windows PowerShell:
```powershell
New-Item -ItemType Directory -Force "$HOME/code101/react301/lesson09/src", "$HOME/code101/react301/lesson09/scripts", "$HOME/code101/react301/lesson09/.github/workflows"
Set-Location "$HOME/code101/react301/lesson09"
```
macOS/Linux:
```bash
mkdir -p "$HOME/code101/react301/lesson09/src" "$HOME/code101/react301/lesson09/scripts" "$HOME/code101/react301/lesson09/.github/workflows"
cd "$HOME/code101/react301/lesson09"
```
Files **identical to lesson 01 Step 3** (copy them): `.gitignore`, `tsconfig.json`, `tsconfig.app.json`, `tsconfig.node.json`, `src/main.tsx`.

**File: `.npmrc`**
```ini
save-exact=true
ignore-scripts=true
engine-strict=true
```
Create this file **before** you install. Line by line:
- `save-exact=true`: `npm install <package>` writes `1.2.3`, not `^1.2.3`, into `package.json`.
- `ignore-scripts=true`: npm does not run `preinstall`, `install` or `postinstall` scripts of dependencies. Those scripts run arbitrary code on your machine and your CI during install, the favourite door of supply-chain attacks. The price: a few packages need their script (for example to download a native binary). If one does, run `npm rebuild <package>` on purpose, after reading what it does.
- `engine-strict=true`: npm refuses to install when a package's `engines` field does not match your Node version, instead of printing a warning nobody reads.

**File: `package.json`**
```json
{
  "name": "security-lab",
  "private": true,
  "version": "1.0.0",
  "type": "module",
  "engines": {
    "node": ">=22.12.0"
  },
  "scripts": {
    "dev": "vite",
    "build": "tsc -b && vite build",
    "preview": "vite preview",
    "check:deps": "node scripts/check-deps.mjs",
    "verify:signatures": "npm audit signatures",
    "audit:ci": "npm audit --audit-level=high",
    "ci:security": "npm run check:deps && npm run verify:signatures && npm run audit:ci"
  },
  "dependencies": {
    "dompurify": "3.5.0",
    "react": "19.3.1",
    "react-dom": "19.3.1"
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
Run `npm install`. Expected: `node_modules` and `package-lock.json` appear. (If Vite or another tool fails with a message about a missing native binary, an install script was needed: see Common mistakes.)

**File: `index.html`**
```html
<!doctype html>
<html lang="en">
  <head>
    <meta charset="UTF-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>Security lab</title>
  </head>
  <body>
    <div id="root"></div>
    <script type="module" src="/src/main.tsx"></script>
  </body>
</html>
```
Note: the page has **no inline script and no inline style**. A strict CSP depends on that.

### Step 3. Security headers
**File: `vite.config.ts`**
```typescript
import react from '@vitejs/plugin-react';
import { defineConfig } from 'vite';

// Applied to `vite preview` (the built app). The dev server needs inline scripts for hot reload,
// so a strict policy belongs to the production server; here `preview` stands in for it.
const contentSecurityPolicy = [
  "default-src 'self'",
  "script-src 'self'",
  "style-src 'self'",
  "img-src 'self' data:",
  "connect-src 'self'",
  "object-src 'none'",
  "base-uri 'none'",
  "form-action 'self'",
  "frame-ancestors 'none'",
].join('; ');

const securityHeaders = {
  'Content-Security-Policy': contentSecurityPolicy,
  'X-Content-Type-Options': 'nosniff',
  'Referrer-Policy': 'strict-origin-when-cross-origin',
  'Permissions-Policy': 'camera=(), microphone=(), geolocation=()',
  'Cross-Origin-Opener-Policy': 'same-origin',
};

export default defineConfig({
  plugins: [react()],
  server: { host: 'localhost', port: 5173, strictPort: true },
  preview: { host: 'localhost', port: 4173, strictPort: true, headers: securityHeaders },
});
```
What each directive does (see the MDN CSP guide for the full list):
| Directive | Meaning here |
|---|---|
| `default-src 'self'` | Anything not listed below may only come from the page's own origin |
| `script-src 'self'` | Scripts only from our origin. **No `'unsafe-inline'`**: inline `<script>`, `onerror="..."` attributes and `javascript:` URLs are blocked. This is the line that turns many XSS bugs into harmless console errors |
| `style-src 'self'` | Stylesheets from our origin only. (React sets `style` through the browser's object model, which this directive does not block; do not write `style="..."` as an HTML attribute string) |
| `img-src 'self' data:` | Images from our origin and `data:` URLs (small inline images) |
| `connect-src 'self'` | `fetch`, XHR, WebSocket and beacons only to our origin. Add your API and collector origins **by name** |
| `object-src 'none'` | No plug-ins |
| `base-uri 'none'` | A stray `<base>` tag cannot redirect relative URLs |
| `form-action 'self'` | Forms may only post to our origin |
| `frame-ancestors 'none'` | Nobody may put our page in a frame (clickjacking); only works as a header, not as a `<meta>` tag |

The other headers: `X-Content-Type-Options: nosniff` stops browsers guessing a file type; `Referrer-Policy` limits what a link sends in the `Referer` header; `Permissions-Policy` switches off browser features you do not use; `Cross-Origin-Opener-Policy: same-origin` isolates your window from pages that open it. Add `Strict-Transport-Security` on the HTTPS host (not on `http://localhost`, where it would be ignored or harmful).

Two honest caveats: (1) The Vite **dev** server needs inline scripts for hot reload, so this policy is attached to `vite preview`; in production the header comes from your web server, CDN or proxy (the capstone's nginx chapter shows one). (2) A real app talks to an API: add that origin to `connect-src`, and the identity provider's origin if it redirects or calls from the page. Roll a new policy out first as `Content-Security-Policy-Report-Only`, which logs violations without blocking, and read the reports before you enforce.

### Step 4. The XSS demo
**Predict before you run:** Mallory's comment is an image with a broken address and an `onerror` handler that sets the page title. In which of the three display modes, and on which server (dev or preview), does the tab title become "hacked by image"? Write your six answers (three modes by two servers), then run Steps 6 and 7.

**File: `src/comments-data.ts`**
```typescript
export type Comment = { id: number; author: string; html: string };

// Comments 2 and 3 imitate what an attacker might post. Their payloads only change the page title.
export const comments: Comment[] = [
  { id: 1, author: 'Ada', html: '<p>Nice <strong>work</strong> on the release!</p>' },
  {
    id: 2,
    author: 'Mallory',
    html: '<img src="x" alt="broken" onerror="document.title = \'hacked by image\'">',
  },
  {
    id: 3,
    author: 'Eve',
    html: '<a href="javascript:document.title = \'hacked by link\'">Click for a prize</a>',
  },
];
```

**File: `src/sanitize.ts`**
```typescript
import DOMPurify from 'dompurify';

// Allows ordinary HTML (paragraphs, bold, links) and removes scripts, event attributes and javascript: URLs.
export function sanitizeHtml(dirty: string): string {
  return DOMPurify.sanitize(dirty, { USE_PROFILES: { html: true } });
}
```
DOMPurify parses the HTML in the browser, removes everything outside an allow-list (script elements, `on...` attributes, `javascript:` URLs) and returns a string. `USE_PROFILES: { html: true }` means "ordinary HTML elements, no SVG or MathML". Always sanitize with a maintained library; never with a regular expression. Sanitize **as late as possible, once**, close to where you insert, and keep it up to date (sanitizers are patched when new bypasses are found). A server-rendered page should sanitize on the server too, because stored content reaches other clients and other renderers.

**File: `src/Comments.tsx`**
```tsx
import { useState } from 'react';
import { comments } from './comments-data';
import { sanitizeHtml } from './sanitize';

type Mode = 'text' | 'sanitized' | 'unsafe';

export function Comments() {
  const [mode, setMode] = useState<Mode>('text');

  return (
    <section aria-labelledby="comments-heading">
      <h2 id="comments-heading">Comments</h2>
      <label htmlFor="mode">How to show the comment HTML</label>{' '}
      <select id="mode" value={mode} onChange={(event) => setMode(event.target.value as Mode)}>
        <option value="text">As text (React default)</option>
        <option value="sanitized">Sanitized with DOMPurify</option>
        <option value="unsafe">Raw HTML (unsafe)</option>
      </select>
      <ul>
        {comments.map((comment) => (
          <li key={comment.id}>
            <strong>{comment.author}:</strong>{' '}
            {mode === 'text' ? <span>{comment.html}</span> : null}
            {mode === 'sanitized' ? (
              <span dangerouslySetInnerHTML={{ __html: sanitizeHtml(comment.html) }} />
            ) : null}
            {mode === 'unsafe' ? <span dangerouslySetInnerHTML={{ __html: comment.html }} /> : null}
          </li>
        ))}
      </ul>
    </section>
  );
}
```
The three branches are the three answers to "how do I show user content?". Text: React escapes the value; the characters `<` and `>` show up literally. `dangerouslySetInnerHTML`: the prop name is a warning label: the string becomes HTML. In the `unsafe` branch the attacker's `onerror` runs.

### Step 5. A token store and the app
**File: `src/tokenStore.ts`**
```typescript
export type StorageKind = 'memory' | 'localStorage';

const storageKey = 'demo-access-token';
let memoryToken: string | null = null;

export function saveToken(kind: StorageKind, token: string): void {
  if (kind === 'localStorage') {
    window.localStorage.setItem(storageKey, token);
  } else {
    memoryToken = token;
  }
}

export function hasMemoryToken(): boolean {
  return memoryToken !== null;
}

export function clearTokens(): void {
  memoryToken = null;
  window.localStorage.removeItem(storageKey);
}

// Simulates what injected script can read from web storage without any help from your code.
export function attackerReadsStorage(): string[] {
  const found: string[] = [];
  for (const store of [window.localStorage, window.sessionStorage]) {
    for (let index = 0; index < store.length; index += 1) {
      const key = store.key(index);
      if (key) found.push(`${key}=${store.getItem(key) ?? ''}`);
    }
  }
  return found;
}
```

**File: `src/TokenDemo.tsx`**
```tsx
import { useState } from 'react';
import {
  attackerReadsStorage,
  clearTokens,
  hasMemoryToken,
  saveToken,
  type StorageKind,
} from './tokenStore';

export function TokenDemo() {
  const [kind, setKind] = useState<StorageKind>('memory');
  const [message, setMessage] = useState('Nothing happened yet.');

  function signIn() {
    saveToken(kind, 'demo-token-not-a-real-secret');
    setMessage(`Signed in. The fake token is kept in: ${kind}.`);
  }

  function steal() {
    const found = attackerReadsStorage();
    setMessage(
      found.length === 0
        ? `The simulated attacker found nothing in web storage. Token in memory: ${hasMemoryToken() ? 'yes' : 'no'}.`
        : `The simulated attacker read: ${found.join(', ')}`,
    );
  }

  function signOut() {
    clearTokens();
    setMessage('Signed out. Every stored token was removed.');
  }

  return (
    <section aria-labelledby="token-heading">
      <h2 id="token-heading">Where does the token live?</h2>
      <label htmlFor="kind">Storage for the demo token</label>{' '}
      <select id="kind" value={kind} onChange={(event) => setKind(event.target.value as StorageKind)}>
        <option value="memory">Memory only</option>
        <option value="localStorage">localStorage</option>
      </select>
      <p className="buttons">
        <button type="button" onClick={signIn}>
          Sign in (demo)
        </button>
        <button type="button" onClick={steal}>
          Simulate script reading web storage
        </button>
        <button type="button" onClick={signOut}>
          Sign out
        </button>
      </p>
      <p role="status">{message}</p>
    </section>
  );
}
```

**File: `src/App.tsx`**
```tsx
import { Comments } from './Comments';
import { TokenDemo } from './TokenDemo';

export default function App() {
  return (
    <main>
      <h1>Security lab</h1>
      <Comments />
      <TokenDemo />
    </main>
  );
}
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

ul {
  list-style: none;
  padding: 0;
}

li {
  margin: 0.5rem 0;
}

.buttons {
  display: flex;
  flex-wrap: wrap;
  gap: 0.5rem;
}

select,
button {
  font: inherit;
  padding: 0.4rem 0.8rem;
}

:focus-visible {
  outline: 3px solid light-dark(#0759aa, #8ec5ff);
  outline-offset: 2px;
}
```

### Step 6. Run the demo on the dev server (no CSP)
```powershell
npm run dev
```
Open `http://localhost:5173/` and watch the **browser tab title**. Expected (not yet run):
- "As text": three lines; the second and third show the HTML source as visible text (`<img src="x" ...>`); the title stays "Security lab".
- "Sanitized with DOMPurify": Ada's comment is formatted with bold "work"; Mallory's is a broken-image placeholder (the `src` stays, the `onerror` is removed); Eve's text "Click for a prize" is not a working script link (the `javascript:` address is gone). The title stays.
- "Raw HTML (unsafe)": the broken image fires `onerror`, and the tab title becomes "hacked by image". Click Eve's link: "hacked by link". The injected code ran with the privileges of your page. A real payload would read storage, call your API as the user, or rewrite the page.

Answer to the prediction on the dev server: only the raw mode. Stop the server with Ctrl+C.

### Step 7. Run it on the production-like server (with CSP)
```powershell
npm run build
npm run preview
```
Open `http://localhost:4173/` with the browser console visible. Choose "Raw HTML (unsafe)". Expected (not yet run): the tab title **does not change**, and the console shows messages that the browser refused to execute the inline event handler because it violates the Content Security Policy directive `script-src 'self'` (typical wording; exact text depends on the browser). Click Eve's link: a similar message about the `javascript:` URL. So raw HTML is **still a bug** (the attacker could inject markup, forms or text), but the CSP removed script execution: this is "defence in depth", not permission to skip sanitizing.

Check the headers from a second terminal while the preview server runs. Windows PowerShell:
```powershell
curl.exe -s -D - -o NUL http://localhost:4173/
```
macOS/Linux:
```bash
curl -s -D - -o /dev/null http://localhost:4173/
```
Expected (not yet run): the status line `HTTP/1.1 200 OK` and the five headers of Step 3 with the exact values (header names may be printed in lower case). Stop the preview server.

### Step 8. Token storage
Run `npm run dev` again. In "Where does the token live?" choose "localStorage", click "Sign in (demo)", then "Simulate script reading web storage". Expected: "The simulated attacker read: demo-access-token=demo-token-not-a-real-secret". Click "Sign out", choose "Memory only", sign in and steal again: "The simulated attacker found nothing in web storage. Token in memory: yes."

| Option | Survives reload | Readable by injected script | Notes |
|---|---|---|---|
| `localStorage` / `sessionStorage` | yes / per tab | **Yes, directly** | Easiest and the most exposed; one XSS leaks a token that works from the attacker's own machine |
| Memory only (a module variable, as the capstone's OIDC client keeps it) | no (a silent sign-in restores it) | Not by simple storage reads, but a script running in your page can still **call your API as the user** | Needs short lifetimes and a silent re-authentication flow (201.06) |
| HttpOnly, Secure, SameSite cookie set by a **backend for frontend (BFF)** | yes | **No**: scripts cannot read an HttpOnly cookie | The server holds the real tokens; you need CSRF protection and a server to run. Strongest option for sensitive apps |

Be honest about the limit: **no browser storage choice stops an XSS attacker from acting as the user while your page is open.** What a safer choice does is prevent *stealing* the credential for later use elsewhere. That is why CSP, sanitizing and short token lifetimes are used together.

### Step 9. Supply-chain controls
**File: `scripts/check-deps.mjs`**
```javascript
import { readFile } from 'node:fs/promises';

const pkg = JSON.parse(await readFile(new URL('../package.json', import.meta.url), 'utf8'));

// Exact versions only: 1.2.3 or 1.2.3-beta.1. Ranges, tags, URLs and paths are rejected.
const exact = /^\d+\.\d+\.\d+(-[0-9A-Za-z.-]+)?$/;
const problems = [];
let count = 0;

for (const group of ['dependencies', 'devDependencies', 'optionalDependencies']) {
  for (const [name, range] of Object.entries(pkg[group] ?? {})) {
    count += 1;
    if (!exact.test(range)) {
      problems.push(`${group}.${name}: "${range}" is not an exact version`);
    }
  }
}

if (problems.length > 0) {
  console.error(`Dependency policy failed:\n- ${problems.join('\n- ')}`);
  process.exitCode = 1;
} else {
  console.log(`ok: ${count} dependencies are pinned to exact versions`);
}
```
```powershell
npm run check:deps
```
Expected output (the script prints one line; npm adds its echo lines first):
```text
ok: 9 dependencies are pinned to exact versions
```
(3 dependencies and 6 development dependencies.) Change `"react": "19.3.1"` to `"react": "^19.3.1"` in `package.json`, run it again: the output is `Dependency policy failed:` followed by `- dependencies.react: "^19.3.1" is not an exact version` and the exit code is 1. Restore the exact value.

Now the registry checks (they need network access):
```powershell
npm audit signatures
npm audit --audit-level=high
```
`npm audit signatures` verifies the registry signatures of the installed packages and, where a package published one, its **provenance attestation** (a signed statement of which source and build produced the package). The npm documentation notes that it needs a recent npm. Typical output (not yet run): a line like "audited N packages in Ns" followed by "N packages have verified registry signatures". `npm audit` asks the registry for known vulnerabilities in the lockfile's tree; with `--audit-level=high` it fails (non-zero exit) only for high or critical findings. Both depend on the registry's data **today**; a clean audit is "no known issue yet", not "safe".

**File: `.github/workflows/supply-chain.yml`**
```yaml
name: supply-chain

on:
  pull_request:
  push:
    branches: [main]
  schedule:
    - cron: '17 4 * * 1'

permissions:
  contents: read

jobs:
  checks:
    runs-on: ubuntu-latest
    timeout-minutes: 15
    steps:
      - uses: actions/checkout@v7
        with:
          persist-credentials: false
      - uses: actions/setup-node@v7
        with:
          node-version: 26
          cache: npm
      - run: npm ci --ignore-scripts
      - run: npm run ci:security
      - run: npm run build
```
Line by line: it runs on pull requests, on pushes to `main` and **weekly on a schedule** (new advisories appear for code you did not change). `permissions: contents: read` gives the job's token the least access it needs. `persist-credentials: false` stops the checkout step from leaving a write-capable token in the repository's git configuration for later steps to find. `npm ci` installs **exactly** what `package-lock.json` says and fails if the lockfile and `package.json` disagree (which `npm install` would silently "fix"). `--ignore-scripts` repeats the `.npmrc` rule explicitly. Then the three checks and the build. **For production, pin each `uses:` line to a full commit hash** (with a comment holding the version) instead of a moving tag such as `@v7`: tags can be re-pointed, hashes cannot. The hashes are not printed here because they change with every release and must be read from the action's releases page when you adopt it.

**File: `.github/dependabot.yml`**
```yaml
version: 2
updates:
  - package-ecosystem: npm
    directory: /
    schedule:
      interval: weekly
    open-pull-requests-limit: 5
  - package-ecosystem: github-actions
    directory: /
    schedule:
      interval: weekly
```
Dependabot opens pull requests for new versions of npm packages and of the actions in your workflows. An update is a change you **review** (read the changelog, the lockfile diff and new transitive packages), not a button to press.

(These two files live in the repository's `.github` folder; in this lesson they sit inside `lesson09` only so that the pack is self-contained. Copy them to the root of your real repository.)

## How it works
- **Escaping vs sanitizing.** Escaping turns characters into harmless text (`<` becomes `&lt;`): the content stays text. Sanitizing parses HTML and removes dangerous parts: the content stays HTML. Use escaping unless a requirement says users may format text; then sanitize.
- **CSP is a browser-enforced allow-list.** The server sends the policy; the browser refuses to run or load anything outside it. It does not fix the bug; it limits what the bug can do. A policy with `'unsafe-inline'` or a wildcard host in `script-src` loses most of its value. Inline scripts that you truly need can be allowed with a per-response **nonce** (a random value the server puts in the header and in the script tag) or a hash of the script text instead. A server-rendered framework injects inline scripts of its own, so it needs a fresh nonce per request: in Next.js 16 that is done in `proxy.ts` (the file was named `middleware.ts` before version 16), which also means the pages must be rendered dynamically (see the Next.js guide "Content Security Policy", linked below). This lab's Vite build has no inline script, so a plain header is enough.
- **Trusted Types** (option C in the ADR) is a browser feature switched on by the CSP directive `require-trusted-types-for 'script'`: dangerous sinks such as `innerHTML` then accept only values produced by a policy you wrote, so a forgotten raw `dangerouslySetInnerHTML` fails loudly. This lab does not use it; it is the next hardening step after sanitizing and CSP.
- **`npm ci` and the lockfile** make the install a function of a committed file; `npm install` is allowed to change the tree.
- **Signatures and provenance** answer "did this tarball come from the registry unchanged and was it built from the claimed source". They do not tell you that the maintainer is trustworthy or that the code is free of bugs.

## Decision record (ADR)
| | |
|---|---|
| **Context** | The app renders user-supplied comments, signs users in with OIDC and depends on a few hundred packages. |
| **Options** | (A) rely on React's defaults; (B) A plus sanitizing the one rich-text field, a strict CSP, in-memory tokens and a lockfile-first pipeline (this lesson); (C) B plus a BFF with HttpOnly cookies and Trusted Types. |
| **Decision** | B now; plan C for the admin area. Rich text is accepted only as sanitized HTML from the server. |
| **Consequences** | Every new third-party script or API origin needs a CSP change and a review; inline scripts are not allowed (use hashes or nonces if needed); dependency updates are a weekly review task; one person owns the policy files. |

## When not to use this
- Do not use a CSP written for production in development unchanged; hot-reload needs inline code. Test the policy against the **built** app.
- Do not add `'unsafe-inline'` to "make the error go away": find the inline script and move it to a file.
- Do not sanitize with a regular expression, or on the way **in** only: sanitize at output, with a maintained library.
- Do not store anything in a front-end build that you would not print on a billboard (API keys with write power, secrets).
- `ignore-scripts=true` can break a package that needs its install script; use `npm rebuild <package>` consciously instead of turning the policy off.

## Failure modes to review
| Failure | What it looks like | Mitigation |
|---|---|---|
| CSP too loose | `script-src 'self' 'unsafe-inline' https:` | Nonces or hashes; list hosts by name; use a CSP evaluator and the report-only mode first |
| CSP too strict at launch | Blank page or broken login after deploy | Roll out in report-only first; test the built app with all flows (login redirect, API, fonts) |
| User-controlled `href` | `javascript:` URL in a link built from user data | Validate the scheme (`https:` and `http:` only) before rendering; CSP blocks `javascript:` URLs |
| Sanitizer out of date | A newly found bypass works | Update the sanitizer promptly; track it as a security dependency |
| Token in a URL or log | Tokens in browser history and server logs | Never put tokens in query strings; the OIDC code flow with PKCE exchanges a code, not a token, in the URL |
| Dependency confusion or typosquatting | A package with a similar name or an internal name taken on the public registry | Reviews, a registry scope you own, a private registry proxy |
| Malicious update | A new version contains an install script that steals secrets | Exact pins and the lockfile, `ignore-scripts`, update delay and review, least-privilege CI tokens |
| Secrets in CI | A workflow with write permissions runs untrusted pull-request code | `permissions: contents: read`, no secrets for pull requests from forks, review workflow changes |
| Source maps and debug data in production | Internal paths and comments visible | Hidden maps uploaded to your error service only (lesson 08) |

## Measurements to take (do not invent numbers)
- Count of CSP violation reports per week (once you collect them) by directive, and the trend after each release.
- Time to patch: days from a published advisory affecting you to the deployed fix; track the worst case.
- Number of dependencies (direct and in the lockfile), the number with install scripts (`npm query ":attr(scripts, [postinstall])"` lists them), and the number of packages without provenance.
- A software bill of materials per release (`npm sbom` creates one in a standard format; store it with the build).
- Findings from `npm audit` by severity at each release, and how long each stayed open.

## Production checklist
- [ ] Rich text is sanitized with a maintained library at output; `dangerouslySetInnerHTML` appears in code review with a comment explaining where the HTML comes from.
- [ ] A CSP without `'unsafe-inline'` for scripts, enforced after a report-only period; the other headers of Step 3 are set at the real host.
- [ ] Tokens: short-lived, not in `localStorage`, never in URLs or logs; BFF considered for sensitive areas.
- [ ] `.npmrc` policy, `npm ci` in CI, exact versions checked by `check-deps`, signatures verified, `npm audit` gated at a level the team agreed.
- [ ] Workflows run with minimal permissions; third-party actions are pinned to commit hashes; Dependabot (or equivalent) pull requests are reviewed.
- [ ] An incident plan: how to rotate keys, roll back, and notify; who decides.
- [ ] `VITE_*` variables contain no secret.

## Try it
**Rung 1, guided.** Overlay `exercise/starter/src/Comments.tsx`. Its "sanitized" branch forgot to sanitize (`TODO 1`). Run `npm run dev`, choose "Sanitized with DOMPurify", and see the title change to "hacked by image": the label lies. Fix it with `sanitizeHtml` (it already exists in `src/sanitize.ts`). Goal: in the sanitized mode the title stays "Security lab" and Ada's text is still bold.

No download? In Step 4's `Comments.tsx`, delete the `import { sanitizeHtml } ...` line and replace the sanitized branch by exactly these lines, reproduce, then restore Step 4:
```tsx
            {/* TODO 1: import sanitizeHtml from './sanitize' and clean the HTML before it is inserted. */}
            {mode === 'sanitized' ? (
              <span dangerouslySetInnerHTML={{ __html: comment.html }} />
            ) : null}
```

**Rung 2, change.** Product wants avatar images from `https://images.example.test` (a made-up host). Change **only** `img-src` so the avatars load and nothing else becomes allowed. Explain why `img-src https:` would be too broad. Which other directive would you check first if the avatars came through a `fetch` call instead of an `<img>` tag?

**Rung 3, stretch (no single answer).** Write a one-page decision for your product: SPA public client with in-memory tokens, or a BFF with HttpOnly cookies. List what each protects against, what each costs to run, which one makes the CSP less critical, and what you would do first on the day an XSS is reported.

<details><summary>Solution (rung 1)</summary>

**File: `src/Comments.tsx`**
```tsx
import { sanitizeHtml } from './sanitize';
```
and the sanitized branch:
```tsx
            {mode === 'sanitized' ? (
              <span dangerouslySetInnerHTML={{ __html: sanitizeHtml(comment.html) }} />
            ) : null}
```
Both lines exist in Step 4's file. The starter's branch passed `comment.html` directly: the label said "sanitized" but the behaviour equalled the unsafe mode. Names and labels are not controls: test the behaviour.
</details>

## Check yourself
1. Which display mode is safe by default and why? <details><summary>Answer</summary>"As text": React escapes the value, so markup in it is shown, not interpreted.</details>
2. Predict: on `vite preview` with the CSP, you choose "Raw HTML (unsafe)". Does the title change? Is it therefore fine to leave the bug? <details><summary>Answer</summary>No, the inline handler is blocked. It is still a bug: markup injection remains, and one loosened CSP directive away from script execution. Fix both layers.</details>
3. Why does `npm ci` belong in CI instead of `npm install`? <details><summary>Answer</summary>It installs exactly the lockfile and fails on a mismatch; `npm install` may change the tree.</details>
4. What does a signature check not prove? <details><summary>Answer</summary>That the package's code is harmless or that its maintainer is trustworthy.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| Typical: Vite or another tool fails after install with a message about a missing native binary or an optional dependency | `ignore-scripts=true` skipped a script the package needs | Read what the script does, then run `npm rebuild <package>` for that package only |
| Typical: `npm error code EBADENGINE` | `engine-strict` found a Node version outside `engines` | Use Node 22.12 or newer (this track uses 26.13.1) |
| `npm ci` fails: "can only install with an existing package-lock.json" (typical) | No lockfile committed | Run `npm install` once and commit `package-lock.json` |
| The page is blank on `vite preview` after you add a font or API origin | CSP blocks it | Read the console message; add that origin to the matching directive, nothing broader |
| The `curl` output shows no CSP header | You called the dev server (5173) or a different port | Use `http://localhost:4173/` (preview) |
| Title changes on `preview` | The headers are not applied | Check `preview.headers` in `vite.config.ts` and restart the preview server |
| `npm.ps1 cannot be loaded` (Windows) | Execution policy | Use `npm.cmd` |

## Best practice
Prevent injection with escaping and sanitizing, contain it with a strict CSP, and treat dependencies as code you run: pinned, scanned, verified and reviewed. Source: OWASP Cross Site Scripting Prevention Cheat Sheet https://cheatsheetseries.owasp.org/cheatsheets/Cross_Site_Scripting_Prevention_Cheat_Sheet.html

## Going further
- MDN, Content Security Policy: https://developer.mozilla.org/en-US/docs/Web/HTTP/Guides/CSP
- Next.js, Content Security Policy with a nonce in `proxy.ts`: https://nextjs.org/docs/app/guides/content-security-policy
- OWASP NPM Security Cheat Sheet: https://cheatsheetseries.owasp.org/cheatsheets/NPM_Security_Cheat_Sheet.html
- npm documentation, `npm audit` and `npm audit signatures`: https://docs.npmjs.com/cli/v11/commands/npm-audit
- React documentation, `dangerouslySetInnerHTML`: https://react.dev/reference/react-dom/components/common#dangerously-setting-the-inner-html
- Capstone connection: [capstones/web-react chapter 05](../../../../capstones/web-react/tutorials/phase-5-ship/05-build-run-ship.md) ships the real nginx CSP and security headers; its OIDC client keeps tokens in memory (chapter 02).

## Summary
- You showed the difference between text, sanitized HTML and raw HTML, and saw a CSP turn script execution into a console message.
- You wrote security headers and explained each CSP directive.
- You compared token storage options and named what no option can prevent.
- You built a lockfile-first supply-chain pipeline with exact versions, no install scripts by default, signature and audit checks and update pull requests.

## Next lesson
10. Upgrades and the production review: plan a React 19 upgrade with codemods, then use the production checklist of lessons 01 to 09 on a flawed project.

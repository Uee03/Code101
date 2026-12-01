# React 301, Phase 3: Production

Source pack for lessons 08 to 10. **Status: written, not yet run.** Prepared by reading the code and the official documentation; nothing has been installed, built, scanned, audited or opened in a browser (see `tutorials/react/_STATE-301.md`). If something behaves differently from the lesson, trust what you see and report it.

| Folder | Lesson | You build |
|---|---|---|
| `08-observability` | Observability: errors, Web Vitals and traces | `report()` with redaction, de-duplication and a rate limit; React root error callbacks; `web-vitals`; `traceparent`; a stand-in collector inside `vite.config.ts` |
| `09-security-and-supply-chain` | Security and the supply chain | XSS demo (text, DOMPurify, raw), CSP and security headers on `vite preview`, token storage demo, `.npmrc`, exact-version check, GitHub Actions and Dependabot files |
| `10-upgrades-and-production-review` | Upgrades and the production review | `scan.mjs` with React 19 upgrade rules and review rules over sample folders, a review record, your own rule |

Each lesson folder has `code/` (finished project; **no `package-lock.json`**, no `node_modules`: `npm install` creates the lockfile where there are dependencies), `exercise/starter/` and `exercise/solution/` (**overlay files**: copy them over the same paths in your project) and `verify.json` (for a later run). Lesson 10 has no dependencies at all (Node built-ins only): there is nothing to install and no lockfile. The `.github` folder in lesson 09's `code/` holds a workflow and a Dependabot file: copy them to the root of a real repository; they have never been executed.

Optional files: https://github.com/Uee03/Code101 (**Code > Download ZIP** or `git clone https://github.com/Uee03/Code101.git`), folder `source/react/301-super-hero-to-legendary/phase-3-production/`. Windows: right-click the ZIP and choose Extract All; macOS: double-click; Linux: `unzip`.

Needs: phases 1 and 2 (lesson 10 uses all nine earlier lessons); Node 26.13.1, npm 11.20.0, React 19.3.1, Vite 8.3.8, TypeScript 5.9.3. **Teaching versions** read from the npm registry on 2026-12-01: `web-vitals` 6.2.3 (08); `dompurify` 3.5.0 (09); the workflow uses `actions/checkout@v7` and `actions/setup-node@v7` (major tags read from GitHub; pin commit hashes in a real repository). Lesson 09's `.npmrc` sets `ignore-scripts=true`: if a package really needs its install script, run `npm rebuild <package>` on purpose.

Honest limits: no lesson in this phase was executed. Everything in lesson 09 is a **fake** (tokens, payloads, passwords): there are no real secrets. First things to check on a real run: the `Connect` type import and the plugin routes in lesson 08's `vite.config.ts`, the headers sent by `vite preview` and the CSP console messages (09), and the exact output of `scan.mjs` (10, derived by hand). Art: none (`assets: []`).

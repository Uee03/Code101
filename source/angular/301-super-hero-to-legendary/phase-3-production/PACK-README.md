# Angular 301, Phase 3: Production

Source pack for lessons 07 to 10. Status: written, not yet run (see `tutorials/angular/_STATE-301.md`). Trust your tool's real output over the lesson text and report differences.

| Folder | Lesson | Status | You build |
|--------|--------|--------|-----------|
| `07-observability` | Observability: errors, logs, traces and privacy | written (not run) | A redacting, de-duplicating, rate-limited `ErrorHandler`, a structured `Logger`, an HTTP trace interceptor with `traceparent` and OTLP JSON export, hidden source maps and a local collector with a fake API |
| `08-security-csp-trusted-types-and-supply-chain` | Security: CSP, Trusted Types, token handling and the supply chain | written (not run) | A hostile-text demo, an in-memory token store with an exact-origin allow-list, a production-like server with a per-response CSP nonce and Trusted Types, and a dependency policy check |
| `09-upgrade-strategy-and-schematics` | Upgrade strategy: ng update, migration schematics and a deprecation policy | written (not run) | A deprecated input with a development warning, a migration package run with `ng update --migrate-only`, and an Angular version-alignment guard |
| `10-production-review` | The production review: a release gate, evidence and a go/no-go | written (not run) | A 13-check release gate wired into `prebuild`, a release review record, a flawed starter the gate must reject |

Every lesson is a separate project: `code/` is the whole project (lesson 09 is the project **before** the migration runs), `exercise/starter/` and `exercise/solution/` are overlay files, `verify.json` is not run yet. No `package-lock.json`: `npm install` creates it (lessons 08 and 10 insist on it and say so).

## Needs and how to run
Node 26.13.1 target, Angular 22.3.0, TypeScript 6.0.3, RxJS 7.8.2; no extra npm packages in this phase. Lesson 07 needs two terminals: `npm run collector` (port 4318, also fakes `/api/...`) and `npm start`. Lesson 08: `npm run build` then `npm run serve:prod` (port 8080) and `curl` for the headers. Lesson 09 needs git for the migration step (`git init`, a commit, then `npm run migrate`). Lesson 10: `npm run gate`, then `npm run build`.

## Where to get the optional files
https://github.com/Uee03/Code101, **Code > Download ZIP**, then `source/angular/301-super-hero-to-legendary/phase-3-production/`; or `git clone https://github.com/Uee03/Code101.git`.

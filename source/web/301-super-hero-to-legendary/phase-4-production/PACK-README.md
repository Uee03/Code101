# Web Foundations 301, Phase 4: Production

Source pack for lessons 12 to 16 of **Web Foundations 301, Super Hero to Legendary**. Every file is also shown in the lesson text, so the pack is optional: use it to compare with your own work.

Lessons 12, 15 and 16 serve **two frameworks**. Follow **one** track in each lesson: `code/angular` or `code/react`. The other is there to compare. Lessons 13 and 14 are framework-neutral.

| Folder | Lesson | You build |
|---|---|---|
| `12-observability` | Observability | `code/angular`: a global error handler, a structured logger, a trace interceptor and a Node collector. `code/react`: a `report()` funnel, error boundary and root callbacks, Web Vitals, `tracedFetch` and a demo backend in `vite.config.ts`. |
| `13-security-hardening` | Security hardening | A typed CSP builder and linter, security headers, a `__Host-` cookie serializer, a local "security lab" server and page (CSP and Trusted Types), a package policy check, `.npmrc`, a security workflow and a Dependabot configuration. |
| `14-micro-frontends-release-readiness` | Micro-frontends, release strategy and a production readiness checklist | A remote loader with contract check and timeout, a sticky rollout flag with a kill switch, a release readiness checker, the human checklist, a staged release workflow and a pull request review exercise. |
| `15-micro-frontends-angular-react` | Micro-frontends with Angular and React | `code/angular`: a shell and a remote with Native Federation. `code/react`: a host and a remote with Module Federation for Vite. |
| `16-upgrades-and-production-review` | Upgrades and the production review | `code/angular/upgrade`: a deprecation, a version guard and a migration schematic for `ng update`. `code/angular/review`: a release gate with 13 checks and a review record. `code/react`: a scanner with an upgrade rule set and a review rule set over two sample folders. |

## Inside each lesson folder
| Folder or file | What it is |
|---|---|
| `code/` | The finished project exactly as the lesson builds it (lessons 13 and 14), or one folder per track (`angular`, `react`; lesson 16 has `angular/upgrade`, `angular/review` and `react`). Every file is shown in the lesson. |
| `exercise/starter/` | **Overlay files** for the Try it exercise (per track in lessons 12, 15 and 16): copy your finished lesson folder first, then copy these files over it (folders keep their structure). Lesson 14's starter is a review exercise (documents and data, no code). |
| `exercise/solution/` | The same files with the exercise solved. Try before opening it. |
| `verify.json` | Machine-checkable steps for a later verification run, one set per track. |

## Where to get the optional files
Every file is shown in the lesson, so the pack is optional. Visit https://github.com/Uee03/Code101 and choose **Code > Download ZIP**, then open `Code101-main/source/web/301-super-hero-to-legendary/phase-4-production/` (the top folder name may differ), or run `git clone https://github.com/Uee03/Code101.git`. The prebuilt archive of the whole Web track is `packs/web.zip` in that repository.

## Needs
Install Node first: [Web 101 lesson 01, Step 3 and Step 4](../../../../tutorials/web/101-zero-to-hero/phase-1-html-and-css/01-first-html-page.md#step-3-install-nodejs-it-includes-npm) (Windows: `winget install --id OpenJS.NodeJS.LTS --version 26.13.1 -e`; macOS and Linux: [nodejs.org/en/download/archive/v26.13.1](https://nodejs.org/en/download/archive/v26.13.1)). Check: `node --version` prints `v26.13.1` and `npm --version` prints `11.20.0`. Each lesson's "What to install" table has the rest.
- Node 26.13.1 and npm 11.20.0 for every lesson; TypeScript 7.0.2 for lessons 13 and 14 (installed by `npm install` in the project, never globally).
- Lesson 12: Angular 22.3.0 with TypeScript 6.0.3 (no extra npm packages), or Vite 8.3.8, React 19.3.1 and `web-vitals` 6.2.3. Chrome or Edge for the React track.
- Lesson 13: a browser with Trusted Types support (all current major browsers); the server listens on `127.0.0.1:8301` only.
- Lesson 14: nothing beyond Node.
- Lesson 15: Angular 22.3.0 with `@angular-architects/native-federation` 22.3.0, or Vite 8.3.8 with `@module-federation/vite` 1.25.1. Two terminals.
- Lesson 16: Angular 22.3.0 and Git (part A: `ng update` needs a clean working tree), Angular 22.3.0 (part B), or Node only (React: the scanner has no dependencies and no lockfile).
- No `package-lock.json` is shipped. `npm install --no-audit --no-fund` creates it; commit it in your own repository (the workflows use `npm ci`, and the Angular release gate requires the lockfile).

## How to run
Open a terminal in the lesson's `code` folder (for lessons 12, 15 and 16 choose the track folder first, for example `code/angular` or `code/react/remote`) and check that the folder name at the end of the prompt (Windows PowerShell: `Get-Location`; macOS/Linux: `pwd`) is that folder. If PowerShell reports `npm.ps1 cannot be loaded`, use `npm.cmd` and `npx.cmd`.

```powershell
npm install --no-audit --no-fund
```
Then, per lesson (the lesson text has the full steps and the expected output):
- **12 Angular:** `npm run collector` and `npm start` in two terminals. **12 React:** `npm run dev`, or `npm run build` and `npm run preview`.
- **13:** `npm run policy --silent`, `npm run check:packages --silent`, and `npm run serve` (open `http://127.0.0.1:8301/`).
- **14:** `npm run demo --silent` and `npm run check --silent` (the second exits with code 1 on purpose: the sample release has a failing blocker).
- **15 Angular:** `npm run start:tasks` and `npm run start:shell` in two terminals. **15 React:** `npm run dev` in `remote` and in `host` (two terminals).
- **16 Angular, part A:** `npm run check:versions`, then `npm run migrate` (after the Git commit the lesson shows). **Part B:** `npm run gate`, then `npm run build`. **16 React:** `npm run scan:legacy` and `npm run scan:flawed` (both exit with code 1 on purpose).

## About the release workflows
The release workflows are outlines: their deployment steps print a message because the real command depends on your platform.

Previous: phase 3 (`../phase-3-rendering-and-performance/`). This is the last phase of the level.

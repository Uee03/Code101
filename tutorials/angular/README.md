# Angular: Zero to Hero and Hero to Super Hero

Two levels on one toolchain: **Angular 22.3.0** with standalone components, signals, `OnPush` and zoneless change detection. Start at the level that matches you: 101 needs only Web 101 (HTML, CSS, JavaScript, TypeScript, `npm`); 201 needs 101. The advanced Angular lessons (feature slices, performance, server rendering, accessibility at scale, observability, micro-frontends, upgrades and the production review) are the **Angular tracks of [Web 301](../web/README.md)**, which serves Angular, React and plain-web learners. Every lesson shows all files, so you can type everything yourself; the source is optional.

<!-- requirements-link -->
**What to install:** every tool, SDK, package and Docker image this track needs is listed in [REQUIREMENTS.md](REQUIREMENTS.md).

<!-- verify-status:start -->
> **Verification (generated from the verify record):** 101: 12 of 12 labs pass; 201: 10 of 10 labs pass. Last run 2026-12-02, Windows 11. A lab counts as verified when its code ran in a clean folder and printed what the lesson shows. Live state: [VERIFY-STATUS](../../docs/VERIFY-STATUS.md).
<!-- verify-status:end -->

> **Verification note.** The install and build steps of every lesson were run on one Windows 11 machine (see the generated block above). The "Expected behaviour" lists in the lessons describe what the code does in the browser and were derived from the code; if your tool prints something different, trust your tool and report it. Times are first-timer estimates from the lesson front matter.

## Prerequisites
| Level | You should already be able to |
|---|---|
| 101 | Write HTML, CSS and a little JavaScript or TypeScript, and use a terminal (the Web 101 track, `tutorials/web`) |
| 201 | Build and run a 101-level app: components, templates, control flow, forms, routing, services, `HttpClient` |
| Web 301 (Angular tracks) | Know signals in depth, RxJS interop, interceptors, a generated API client, OIDC sign-in with PKCE, reactive forms, lazy routes, accessibility basics (everything in 201), and ideally have read the [web-angular capstone](../../capstones/web-angular/README.md) |

## What to install
Install these once, in [101 lesson 01](101-zero-to-hero/phase-1-first-app/01-install-node-and-first-app.md#what-to-install) (it has the install commands for Windows, macOS and Linux, the check commands and the expected output). Every later lesson only checks them.

| Tool | Version | Why | Check |
|---|---|---|---|
| Node.js (includes npm) | 26.13.1; Angular 22 also accepts `22.x` from 22.22.3, `24.x` from 24.15.0 and any `26.x`. npm 11.x | Runs the build tools and the development server | `node --version` and `npm --version` |
| A code editor (VS Code) | current | Edit the files | `code --version` |
| A current browser | Chrome, Edge or Firefox | Runs the app | open http://localhost:4200/ while `npm start` runs |
| Angular CLI | 22.3.0, **not installed**: run through `npx` | Creates, serves and builds projects | `npm run ng -- version` inside a project |
| Git (optional) | any | Only to clone the source with `git clone`; the ZIP download needs no Git | `git --version` |

The first project needs about 1 GB of disk space and internet access for the first install. Port 4200 must be free while a lesson runs `npm start` (101 lesson 01, "Run it", shows how to find what holds it).

## Levels and lessons

### 101 Zero to Hero (12 lessons)
| Phase | Lesson | Time |
|---|---|---|
| 1 | [01. Install Node and the Angular CLI, create and run your first app](101-zero-to-hero/phase-1-first-app/01-install-node-and-first-app.md) | 75 min |
| 1 | [02. Project tour and standalone components](101-zero-to-hero/phase-1-first-app/02-project-tour-and-standalone-components.md) | 60 min |
| 1 | [03. Templates and data binding](101-zero-to-hero/phase-1-first-app/03-templates-and-data-binding.md) | 60 min |
| 1 | [04. Control flow (@if, @for, @switch) and signals basics](101-zero-to-hero/phase-1-first-app/04-control-flow-and-signals-basics.md) | 70 min |
| 2 | [05. Component inputs and outputs](101-zero-to-hero/phase-2-building/05-component-inputs-and-outputs.md) | 65 min |
| 2 | [06. Forms: template-driven first, then a reactive introduction](101-zero-to-hero/phase-2-building/06-forms-template-driven-then-reactive.md) | 75 min |
| 2 | [07. Routing](101-zero-to-hero/phase-2-building/07-routing.md) | 70 min |
| 2 | [08. Services and dependency injection](101-zero-to-hero/phase-2-building/08-services-and-dependency-injection.md) | 65 min |
| 3 | [09. HttpClient and calling an API](101-zero-to-hero/phase-3-data-and-polish/09-httpclient-and-calling-an-api.md) | 70 min |
| 3 | [10. Styling and accessibility](101-zero-to-hero/phase-3-data-and-polish/10-styling-and-accessibility.md) | 70 min |
| 3 | [11. Pipes and component lifecycle basics](101-zero-to-hero/phase-3-data-and-polish/11-pipes-and-lifecycle-basics.md) | 65 min |
| 3 | [12. Project: a task list app](101-zero-to-hero/phase-3-data-and-polish/12-project-task-list-app.md) | 150 min (two sittings) |

### 201 Hero to Super Hero (10 lessons)
| Phase | Lesson | Time |
|---|---|---|
| 1 | [01. Signals in depth](201-hero-to-super-hero/phase-1-signals-and-state/01-signals-in-depth.md) | 75 min |
| 1 | [02. RxJS essentials and signal interop](201-hero-to-super-hero/phase-1-signals-and-state/02-rxjs-essentials-and-signal-interop.md) | 75 min |
| 1 | [03. State patterns: a service with signals](201-hero-to-super-hero/phase-1-signals-and-state/03-state-patterns-service-with-signals.md) | 80 min |
| 2 | [04. HTTP interceptors and problem+json](201-hero-to-super-hero/phase-2-http-and-auth/04-http-interceptors-and-problem-json.md) | 90 min |
| 2 | [05. A typed API client from OpenAPI](201-hero-to-super-hero/phase-2-http-and-auth/05-typed-api-client-from-openapi.md) | 80 min |
| 2 | [06. OIDC login with PKCE and route guards](201-hero-to-super-hero/phase-2-http-and-auth/06-oidc-login-pkce-and-route-guards.md) | 110 min |
| 3 | [07. Reactive forms and validation](201-hero-to-super-hero/phase-3-architecture-and-quality/07-reactive-forms-and-validation.md) | 90 min |
| 3 | [08. Lazy routes, resolvers and performance](201-hero-to-super-hero/phase-3-architecture-and-quality/08-lazy-routes-resolvers-and-performance.md) | 90 min |
| 3 | [09. Accessibility and i18n basics](201-hero-to-super-hero/phase-3-architecture-and-quality/09-accessibility-and-i18n-basics.md) | 110 min |
| 3 | [10. Project: a task board](201-hero-to-super-hero/phase-3-architecture-and-quality/10-project-task-board.md) | 150 min (two sittings) |

### Next: the Angular tracks of Web 301
Angular has no 301 level of its own. The 301 lessons that have an Angular track are in [Web 301](../web/README.md); in each of them, follow the **Angular track** (the React track is there to compare).

| Lesson | Time (Angular track) |
|---|---|
| [07. Feature slices and boundaries](../web/301-super-hero-to-legendary/phase-2-systems/07-feature-slices-and-boundaries.md) | 90-110 min |
| [09. Framework performance: zoneless, OnPush, `@defer`, budgets and Core Web Vitals](../web/301-super-hero-to-legendary/phase-3-rendering-and-performance/09-framework-performance.md) | 90-110 min |
| [10. Server rendering: SSR, hydration, incremental hydration and render modes](../web/301-super-hero-to-legendary/phase-3-rendering-and-performance/10-server-rendering.md) | 100-120 min |
| [11. Accessibility at scale](../web/301-super-hero-to-legendary/phase-3-rendering-and-performance/11-accessibility-at-scale.md) | 90-110 min |
| [12. Observability](../web/301-super-hero-to-legendary/phase-4-production/12-observability.md) | 100-120 min |
| [15. Micro-frontends with Native Federation](../web/301-super-hero-to-legendary/phase-4-production/15-micro-frontends-angular-react.md) | 100-120 min |
| [16. Upgrades and the production review](../web/301-super-hero-to-legendary/phase-4-production/16-upgrades-and-production-review.md) | about 3.5 h |

The framework-neutral Web 301 lessons (design systems, monorepos, API clients, performance budgets, security hardening, release readiness) complete the picture.
The capstone that uses these skills in a full app is [capstones/web-angular](../../capstones/web-angular/README.md) (Keycloak sign-in, generated client, five phases).

## How every lesson works
Each lesson has the same shape: outcomes, a short recap, "Before you start" (tools, the project folder, the dev server), the steps with **every file in full**, "Run it" with a prediction question, how it works, a three-rung exercise (guided, change, stretch) with a starter and a solution, check-yourself questions, common mistakes, one best practice with a source link, and a summary. In the steps, a heading **File: `path`** means: make that file's content exactly as shown ([how to create and replace files](101-zero-to-hero/phase-1-first-app/01-install-node-and-first-app.md#step-6-make-your-project-identical-to-the-course-project)).

### Get the optional source
Nothing needs the source: you can type each lesson from the page. You need it only for the exercise starter files. Choose one way:
1. **ZIP (no Git needed):** open https://github.com/Uee03/Code101, click **Code**, then **Download ZIP**. Extract it: on Windows right-click the file and choose **Extract All**; on macOS double-click it; on Linux run `unzip Code101-main.zip`. You get a folder (typically `Code101-main`) that contains `source`.
2. **Git:** in a terminal run `cd ~/code101` (Windows PowerShell: `cd $HOME\code101`; the folder from 101 lesson 01, Step 3), then `git clone https://github.com/Uee03/Code101.git`. You get `code101/Code101`, which contains `source`.

The source is in `source/angular/<level-folder>/<phase-folder>/<lesson-folder>/`. Each lesson folder has `code/` (the whole finished project), `exercise/starter/` and `exercise/solution/` (overlay files, see below), and `verify.json` (the install and build steps used to check the lesson). Each phase has a `PACK-README.md`. No `package-lock.json` is shipped: `npm install` creates it.

### Apply an exercise starter
A starter is a set of files with the same relative paths as in your project, containing `TODO` comments. To apply it, copy its files over your project. **Where: the project folder** (`tasks-first`, or `task-list` for lesson 12), in a terminal. Replace the `src` value with the lesson folder named in the lesson's "Before you start" (the example uses lesson 03 and a clone in `code101/Code101`; for a ZIP use the extracted folder's name instead of `Code101`).

Windows PowerShell:
```powershell
$src = "$HOME\code101\Code101\source\angular\101-zero-to-hero\phase-1-first-app\03-templates-and-data-binding\exercise\starter"
Copy-Item -Path "$src\*" -Destination . -Recurse -Force
```
macOS and Linux:
```bash
src=~/code101/Code101/source/angular/101-zero-to-hero/phase-1-first-app/03-templates-and-data-binding/exercise/starter
cp -R "$src"/. .
```
Expected: no output. Open one of the copied files in VS Code: it now contains the `TODO` comments the lesson's Try it refers to. The copy overwrites files with the same path, so apply a starter only to the project state the lesson left you in. To check your work, compare with the files under `exercise/solution/` in the same lesson folder (also shown in the lesson's solution block).

### Working folder
Work in a fresh folder outside the download: `code101/angular` inside your user folder (101 lesson 01, Step 3 creates it with one command for Windows PowerShell and one for macOS and Linux). Each project is a subfolder: 101 uses `tasks-first` (lessons 01 to 11) and `task-list` (lesson 12); 201 and later name their own project in "Before you start" (for example `signals-lab`, `task-board`). Open one project folder alone in your editor and run every command in it.

## Toolchain note
The lessons use the versions below, **pinned exactly** as teaching versions. They were read from the Angular documentation and the npm registry; they are not a claim that these are the newest releases, and not an advisory-free guarantee.
- Node 26.13.1 (Angular 22 also accepts `^22.22.3` and `^24.15.0`) and npm 11.
- Angular and Angular CLI 22.3.0, TypeScript 6.0.3 (Angular 22 accepts `>=6.0.0 <6.1.0`), RxJS 7.8.2.
- The Angular CLI is **never installed globally**: the 101 and 201 lessons create apps with `npx --yes -p @angular/cli@22.3.0 ng new ...` and use the project's local CLI afterwards.
- Extra packages per lesson are named in each lesson's "Before you start" and in the `PACK-README.md` of its phase (for example `ng-openapi-gen`, `angular-oauth2-oidc` and `@angular/localize` in 201; `web-vitals`, `@angular/ssr`, `express`, `axe-core` and Native Federation in the Angular tracks of Web 301).
- Windows PowerShell: if `npm` prints `npm.ps1 cannot be loaded because running scripts is disabled`, run `Set-ExecutionPolicy -Scope CurrentUser -ExecutionPolicy RemoteSigned` once (answer `Y`, open a new terminal), or type `npm.cmd` and `npx.cmd` instead of `npm` and `npx` (details in 101 lesson 01, Step 2).
- `HttpClient` uses the `fetch` API by default since Angular 21: `withFetch()` is deprecated and not needed, so write `provideHttpClient()`. If you meet `provideHttpClient(withFetch(), ...)` in other code, it behaves the same as `provideHttpClient(...)`.
- No unit-test lessons: the Angular levels do not teach Karma, Jasmine, Vitest or Jest. Instead, Web 301 uses small Node scripts (a boundary check, a dependency policy check, a release gate) and the `verify.json` files in the source packs describe an install and a build.

## More
The Angular tracks of level 301 are planned in [Web 301](../web/README.md). Terms are defined in the [glossary](GLOSSARY.md).

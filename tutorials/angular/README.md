# Angular: Zero to Hero, Hero to Super Hero, Super Hero to Legendary

Three levels on one toolchain: **Angular 22.3.0** with standalone components, signals, `OnPush` and zoneless change detection. Start at the level that matches you: 101 needs only Web 101 (HTML, CSS, JavaScript, TypeScript, `npm`); 201 needs 101; 301 needs 201. Every lesson shows all files, so you can type everything yourself; the source is optional.

> **Draft: written but not yet run.** Every lesson in this track was prepared by reading the code and the official documentation. Nothing has been built or executed yet (no `ng`, npm, server or browser). If your tool prints something different, trust your tool and report it. Times are first-timer estimates from the lesson front matter; the 301 times include your own measurements.

## Prerequisites
| Level | You should already be able to |
|---|---|
| 101 | Write HTML, CSS and a little JavaScript or TypeScript, and use a terminal (the Web 101 track, `tutorials/web`) |
| 201 | Build and run a 101-level app: components, templates, control flow, forms, routing, services, `HttpClient` |
| 301 | Know signals in depth, RxJS interop, interceptors, a generated API client, OIDC sign-in with PKCE, reactive forms, lazy routes, accessibility basics (everything in 201), and ideally have read the [web-angular capstone](../../capstones/web-angular/README.md) |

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

### 301 Super Hero to Legendary (10 lessons)
| Phase | Lesson | Time |
|---|---|---|
| 1 | [01. Feature slices, boundaries and workspace libraries](301-super-hero-to-legendary/phase-1-architecture-and-performance/01-feature-slices-and-boundaries.md) | 90-110 min |
| 1 | [02. A design system with tokens and themes](301-super-hero-to-legendary/phase-1-architecture-and-performance/02-design-system-and-tokens.md) | 80-100 min |
| 1 | [03. Performance: zoneless, OnPush, @defer, budgets and Core Web Vitals](301-super-hero-to-legendary/phase-1-architecture-and-performance/03-performance-zoneless-defer-and-vitals.md) | 90-110 min |
| 2 | [04. SSR, hydration, incremental hydration and render modes](301-super-hero-to-legendary/phase-2-rendering-and-delivery/04-ssr-hydration-and-render-modes.md) | 100-120 min |
| 2 | [05. Accessibility at scale](301-super-hero-to-legendary/phase-2-rendering-and-delivery/05-accessibility-at-scale.md) | 90-110 min |
| 2 | [06. Micro frontends with Native Federation](301-super-hero-to-legendary/phase-2-rendering-and-delivery/06-micro-frontends-with-native-federation.md) | 100-120 min |
| 3 | [07. Observability](301-super-hero-to-legendary/phase-3-production/07-observability.md) | 100-120 min |
| 3 | [08. Security: CSP, Trusted Types, token handling and the supply chain](301-super-hero-to-legendary/phase-3-production/08-security-csp-trusted-types-and-supply-chain.md) | 100-120 min |
| 3 | [09. Upgrade strategy](301-super-hero-to-legendary/phase-3-production/09-upgrade-strategy-and-schematics.md) | 90-110 min |
| 3 | [10. The production review](301-super-hero-to-legendary/phase-3-production/10-production-review.md) | 90-120 min |

The capstone that uses these skills in a full app is [capstones/web-angular](../../capstones/web-angular/README.md) (Keycloak sign-in, generated client, five phases).

## How every lesson works
Each lesson has the same shape: outcomes, a short recap, the steps with **every file in full**, "Run it" with a prediction question, how it works, a three-rung exercise (guided, change, stretch) with a starter and a solution, check-yourself questions, common mistakes, one best practice with a source link, and a summary. Level 301 adds "When not to use this", "Failure modes to review", "Measurements to take" and a production checklist. Those sections never print performance numbers: they tell you which number to measure on your own machine.

### Get the optional source
Open https://github.com/Uee03/Code101 and choose **Code > Download ZIP**, or run `git clone https://github.com/Uee03/Code101.git`. The source is in `source/angular/<level-folder>/<phase-folder>/<lesson-folder>/`, each lesson with `code/` (the whole project), `exercise/starter/` and `exercise/solution/` (overlay files that you copy over the project), and each phase with a `PACK-README.md`. Extract the ZIP on Windows with right-click, **Extract All**; on macOS by double-clicking; on Linux with `unzip`. Nothing needs the source: you can type each lesson from the page.

### Working folder
Type your own work in a fresh folder outside the download, for example `$HOME/code101/angular301/lesson01` (the lesson's first step creates it with one command for Windows PowerShell and one for macOS/Linux). Open that one folder alone in your editor, and run every command in it. No `package-lock.json` is shipped: `npm install` creates it.

## Toolchain note
The lessons use the versions below, **pinned exactly** as teaching versions. They were read from the Angular documentation and the npm registry; they are not a claim that these are the newest releases, and not an advisory-free guarantee.
- Node 26.13.1 (Angular 22 also accepts `^22.22.3` and `^24.15.0`) and npm 11.
- Angular and Angular CLI 22.3.0, TypeScript 6.0.3 (Angular 22 accepts `>=6.0.0 <6.1.0`), RxJS 7.8.2.
- The Angular CLI is **never installed globally**: the 101 and 201 lessons create apps with `npx --yes -p @angular/cli@22.3.0 ng new ...` and use the project's local CLI afterwards.
- Extra packages per lesson are named in each lesson's "Before you start" and in the `PACK-README.md` of its phase (for example `ng-openapi-gen`, `angular-oauth2-oidc` and `@angular/localize` in 201; `web-vitals`, `@angular/ssr`, `express`, `axe-core` and Native Federation in 301).
- Windows PowerShell: if `npm` prints `npm.ps1 cannot be loaded because running scripts is disabled`, use `npm.cmd` instead of `npm` or change the execution policy for your user.
- `HttpClient` uses the `fetch` API by default since Angular 21 (the old `withFetch()` feature is deprecated), so the 301 lessons call `provideHttpClient()` without it.
- No unit-test lessons: the Angular levels do not teach Karma, Jasmine, Vitest or Jest. Instead, 301 uses small Node scripts (a boundary check, a dependency policy check, a release gate) and the `verify.json` files in the source packs describe an install and a build.

## Tracking files
| Level | Plan | State |
|---|---|---|
| 101 | [_BRIEF-101.md](_BRIEF-101.md) | [_STATE-101.md](_STATE-101.md) |
| 201 | [_BRIEF-201.md](_BRIEF-201.md) | [_STATE-201.md](_STATE-201.md) |
| 301 | [_BRIEF-301.md](_BRIEF-301.md) | [_STATE-301.md](_STATE-301.md) |
Terms are defined in the [glossary](GLOSSARY.md).

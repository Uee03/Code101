# Web Foundations: Zero to Hero, Hero to Super Hero, Super Hero to Legendary

HTML, CSS, JavaScript and TypeScript, with no framework. 101 builds a personal landing page and a todo list, 201 builds and ships a typed, accessible, tested task board, 301 covers type-level TypeScript, design systems, build tooling, performance budgets and security, and has Angular and React tracks for the framework-specific lessons. This track is the base for the [Angular](../angular/README.md) and [React](../react/README.md) tracks. Pick the level that fits you; the order is your choice. Every lesson shows all files, so you can type everything yourself; the source is optional.

<!-- requirements-link -->
**What to install:** every tool, SDK, package and Docker image this track needs is listed in [REQUIREMENTS.md](REQUIREMENTS.md).

<!-- verify-status:start -->
> **Verification (generated from the verify record):** 101: 12 of 12 labs pass; 201: 12 of 12 labs pass; 301: 16 of 16 labs pass. Last run 2026-12-07, Windows 11. A lab counts as verified when its code ran in a clean folder and printed what the lesson shows. Live state: [VERIFY-STATUS](../../docs/VERIFY-STATUS.md).
<!-- verify-status:end -->

## What you learn
- **101:** how the web works, HTML, forms and semantic markup, CSS, box model, Flexbox, Grid, responsive design, JavaScript, the DOM, TypeScript, a landing page and todo list.
- **201:** custom properties and theming, container queries, CSS architecture, unions and generics, Vite, `fetch`, state without a framework, accessible forms, XSS and CSP, Core Web Vitals, Vitest and a Docker image.
- **301:** advanced generics and template literal types, library-quality TypeScript, design tokens, monorepos, OpenAPI clients, feature slices, performance budgets, framework performance, server rendering, accessibility at scale, observability, security hardening, micro-frontends and release readiness, upgrades and the production review. Seven lessons have both an Angular and a React track; Angular and React have no 301 level of their own.

## Prerequisites (recommendations, not gates)
| Level | It helps if you can already |
|---|---|
| 101 | Nothing. Any field, no coding experience |
| 201 | Write HTML, CSS, JavaScript and TypeScript basics and use a terminal (everything in 101) |
| 301 | Know modern CSS, TypeScript in depth, Vite, forms and accessibility, security basics, Vitest (everything in 201); one of the web capstones helps ([Angular](../../capstones/web-angular/README.md), [React](../../capstones/web-react/README.md)); the A/R lessons also need [Angular 201](../angular/README.md) or [React 201](../react/README.md) |

## Levels and lessons

### 101 Zero to Hero (12 lessons, about 13 to 14 h)
| Phase | Lesson | Time |
|---|---|---|
| 1 | [01. How the web works + your first HTML page; installs VS Code, a browser and Node](101-zero-to-hero/phase-1-html-and-css/01-first-html-page.md) | 60 min |
| 1 | [02. Text, links, images, lists](101-zero-to-hero/phase-1-html-and-css/02-text-links-images-lists.md) | 40 min |
| 1 | [03. Forms and semantic HTML](101-zero-to-hero/phase-1-html-and-css/03-forms-and-semantic-html.md) | 40 min |
| 1 | [04. CSS basics](101-zero-to-hero/phase-1-html-and-css/04-css-basics.md) | 40 min |
| 2 | [05. Box model and spacing](101-zero-to-hero/phase-2-layout-and-javascript/05-box-model-and-spacing.md) | 45 min |
| 2 | [06. Flexbox](101-zero-to-hero/phase-2-layout-and-javascript/06-flexbox.md) | 40 min |
| 2 | [07. Grid and responsive design](101-zero-to-hero/phase-2-layout-and-javascript/07-grid-and-responsive-design.md) | 40 min |
| 2 | [08. JavaScript basics](101-zero-to-hero/phase-2-layout-and-javascript/08-javascript-basics.md) | 90 min |
| 3 | [09. The DOM and events](101-zero-to-hero/phase-3-typescript-and-project/09-dom-and-events.md) | 90 min |
| 3 | [10. TypeScript first steps](101-zero-to-hero/phase-3-typescript-and-project/10-typescript-first-steps.md) | 90-120 min |
| 3 | [11. TypeScript in the browser](101-zero-to-hero/phase-3-typescript-and-project/11-typescript-in-the-browser.md) | 90 min |
| 3 | [12. Project: personal landing page + todo list](101-zero-to-hero/phase-3-typescript-and-project/12-personal-page-and-todos.md) | 120-180 min (two sittings) |

### 201 Hero to Super Hero (12 lessons, about 13 h)
| Phase | Lesson | Time |
|---|---|---|
| 1 | [01. Custom properties and theming](201-hero-to-super-hero/phase-1-modern-css/01-custom-properties-and-theming.md) | 45 min |
| 1 | [02. Modern layout: container queries, clamp() and logical properties](201-hero-to-super-hero/phase-1-modern-css/02-modern-layout.md) | 45 min |
| 1 | [03. CSS architecture and animation](201-hero-to-super-hero/phase-1-modern-css/03-css-architecture-and-animation.md) | 50 min |
| 2 | [04. Unions, narrowing and utility types](201-hero-to-super-hero/phase-2-typescript-in-depth/04-unions-narrowing-utility-types.md) | 50 min |
| 2 | [05. Generics and type-safe API clients](201-hero-to-super-hero/phase-2-typescript-in-depth/05-generics-and-typed-api-clients.md) | 55 min |
| 2 | [06. Modules, Vite and the dev workflow](201-hero-to-super-hero/phase-2-typescript-in-depth/06-modules-vite-and-dev-workflow.md) | 60 min |
| 3 | [07. Fetching data: fetch, AbortController, loading and error states](201-hero-to-super-hero/phase-3-app-patterns/07-fetching-data.md) | 60 min |
| 3 | [08. State and events without a framework](201-hero-to-super-hero/phase-3-app-patterns/08-state-and-events-without-a-framework.md) | 60 min |
| 3 | [09. Forms and accessibility](201-hero-to-super-hero/phase-3-app-patterns/09-forms-and-accessibility.md) | 65 min |
| 4 | [10. Web security basics: XSS, CSP, CORS and safe DOM APIs](201-hero-to-super-hero/phase-4-quality-and-ship/10-web-security-basics.md) | 70 min |
| 4 | [11. Performance and Core Web Vitals](201-hero-to-super-hero/phase-4-quality-and-ship/11-performance-and-core-web-vitals.md) | 65 min |
| 4 | [12. Testing with Vitest, and a mini project: the task board](201-hero-to-super-hero/phase-4-quality-and-ship/12-testing-and-task-board-project.md) | 150 min (two sittings) |

### 301 Super Hero to Legendary (16 lessons; 9 are framework-neutral, 7 let you follow Angular or React)
Lessons marked **A/R** show a complete Angular track and a complete React track: follow one, the other is there to compare. Angular and React have no 301 level of their own; this is it.

| Phase | Lesson | Time |
|---|---|---|
| 1 | [01. Advanced generics, conditional and mapped types](301-super-hero-to-legendary/phase-1-type-level-typescript/01-advanced-generics.md) | 120 min |
| 1 | [02. Template literal types, type-safe routing and exhaustive checks](301-super-hero-to-legendary/phase-1-type-level-typescript/02-template-literal-types.md) | 120 min |
| 1 | [03. Library-quality TypeScript](301-super-hero-to-legendary/phase-1-type-level-typescript/03-library-quality-typescript.md) | 150 min |
| 2 | [04. Design systems and design tokens](301-super-hero-to-legendary/phase-2-systems/04-design-systems-tokens.md) | 150 min |
| 2 | [05. Monorepos and build tooling](301-super-hero-to-legendary/phase-2-systems/05-monorepos-build-tooling.md) | 150 min |
| 2 | [06. API clients generated from OpenAPI](301-super-hero-to-legendary/phase-2-systems/06-openapi-clients.md) | 150 min |
| 2 | [07. Feature slices and boundaries](301-super-hero-to-legendary/phase-2-systems/07-feature-slices-and-boundaries.md) **A/R** | 70 to 110 min |
| 3 | [08. Performance budgets and browser internals](301-super-hero-to-legendary/phase-3-rendering-and-performance/08-performance-budgets.md) | 150 min |
| 3 | [09. Framework performance: Angular zoneless and defer, React Compiler and transitions](301-super-hero-to-legendary/phase-3-rendering-and-performance/09-framework-performance.md) **A/R** | 75 to 110 min |
| 3 | [10. Server rendering: Angular SSR and hydration, React Server Components](301-super-hero-to-legendary/phase-3-rendering-and-performance/10-server-rendering.md) **A/R** | 85 to 120 min |
| 3 | [11. Accessibility at scale](301-super-hero-to-legendary/phase-3-rendering-and-performance/11-accessibility-at-scale.md) **A/R** | 70 to 110 min |
| 4 | [12. Observability: errors, logs, traces and privacy](301-super-hero-to-legendary/phase-4-production/12-observability.md) **A/R** | 80 to 120 min |
| 4 | [13. Security hardening](301-super-hero-to-legendary/phase-4-production/13-security-hardening.md) | 150 min |
| 4 | [14. Micro-frontends, release strategy and a production readiness checklist](301-super-hero-to-legendary/phase-4-production/14-micro-frontends-release-readiness.md) | 180 min |
| 4 | [15. Micro-frontends with Angular and React](301-super-hero-to-legendary/phase-4-production/15-micro-frontends-angular-react.md) **A/R** | 80 to 120 min |
| 4 | [16. Upgrades and the production review](301-super-hero-to-legendary/phase-4-production/16-upgrades-and-production-review.md) **A/R** | 100 to 210 min |
Times are first-timer estimates from the lesson front matter; 301 times include your own measurements.

## Get the source (optional)
The ready-made source is in ONE ZIP, [`packs/web.zip`](../../packs/web.zip): unzip it once and open `web/<level-folder>/<phase-folder>/<lesson>/`. Or open https://github.com/Uee03/Code101, choose **Code > Download ZIP**, and use `source/web/<level-folder>/...`. Each lesson has `code/`, `exercise/starter/` and `exercise/solution/`. Type your own work in a fresh folder outside the download.

## What to install
All of 101 is installed once, in [101 lesson 01](101-zero-to-hero/phase-1-html-and-css/01-first-html-page.md#what-to-install) (per OS: download link, install steps, check command and expected output). The full per-lesson list is in [REQUIREMENTS.md](REQUIREMENTS.md).

| Level | Tool | Version | Check | Installed in |
|---|---|---|---|---|
| 101 | VS Code | any current release | Help > About shows a version | [101 lesson 01 Step 1](101-zero-to-hero/phase-1-html-and-css/01-first-html-page.md#step-1-install-vs-code) |
| 101 | Browser | current Edge, Chrome or Firefox | `edge://version`, `chrome://version` or `about:support` | [101 lesson 01 Step 2](101-zero-to-hero/phase-1-html-and-css/01-first-html-page.md#step-2-install-or-check-a-browser) |
| 101 | Node.js and npm | Node 26.13.1, npm 11.20.0 | `node --version` prints `v26.13.1`, `npm --version` prints `11.20.0` | [101 lesson 01 Steps 3 and 4](101-zero-to-hero/phase-1-html-and-css/01-first-html-page.md#step-3-install-nodejs-it-includes-npm) |
| 101 | TypeScript | 7.0.2, an exact `package.json` dependency per project, never global | `npx tsc --version` prints `Version 7.0.2` inside a lesson folder | [101 lesson 10](101-zero-to-hero/phase-3-typescript-and-project/10-typescript-first-steps.md) |
| 201 | Vite 8.3.8, Vitest 5.1.1, jsdom 31.0.1; Docker for the last lesson | pinned in each lesson | each lesson's check | [201 lessons](201-hero-to-super-hero/phase-2-typescript-in-depth/06-modules-vite-and-dev-workflow.md) |
| 301 | TypeScript 7.0.2 (lesson 06 uses 5.9.3; the Angular and React parts pin their framework's TypeScript) | pinned in each lesson | each lesson's check | [301 lessons](301-super-hero-to-legendary/phase-1-type-level-typescript/01-advanced-generics.md) |

These are the versions the lessons were written against. Newer releases exist (for example Node 26.14.0); install the pinned ones so every printed output matches.

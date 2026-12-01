# Web Foundations: Zero to Hero, Hero to Super Hero, Super Hero to Legendary

HTML, CSS, JavaScript and TypeScript, with no framework. 101 builds a personal landing page and a todo list, 201 builds and ships a typed, accessible, tested task board, 301 covers type-level TypeScript, design systems, build tooling, performance budgets and security. This track is the base for the [Angular](../angular/README.md) and [React](../react/README.md) tracks. Pick the level that fits you; the order is your choice. Every lesson shows all files, so you can type everything yourself; the source is optional.

> **Status: 101 got smoke checks only, 201 and 301 were not run.** The 12 lessons of 101 carry `verified: 2026-11-23 on Windows 11; smoke checks only` in their front matter (no browser screenshots were checked). All 12 lessons of 201 and all 9 of 301 say `verified: not yet run`: they were written from the official documentation by reading the code and carry a draft notice. If your tool prints something different, trust your tool and report it. Details: [docs/VERIFIED.md](../../docs/VERIFIED.md).

## What you learn
- **101:** how the web works, HTML, forms and semantic markup, CSS, box model, Flexbox, Grid, responsive design, JavaScript, the DOM, TypeScript, a landing page and todo list.
- **201:** custom properties and theming, container queries, CSS architecture, unions and generics, Vite, `fetch`, state without a framework, accessible forms, XSS and CSP, Core Web Vitals, Vitest and a Docker image.
- **301:** advanced generics and template literal types, library-quality TypeScript, design tokens, monorepos, OpenAPI clients, performance budgets, security hardening, micro-frontends and release readiness.

## Prerequisites (recommendations, not gates)
| Level | It helps if you can already |
|---|---|
| 101 | Nothing. Any field, no coding experience |
| 201 | Write HTML, CSS, JavaScript and TypeScript basics and use a terminal (everything in 101) |
| 301 | Know modern CSS, TypeScript in depth, Vite, forms and accessibility, security basics, Vitest (everything in 201); one of the web capstones helps ([Angular](../../capstones/web-angular/README.md), [React](../../capstones/web-react/README.md)) |

## Levels and lessons

### 101 Zero to Hero (12 lessons, about 13 to 14 h)
| Phase | Lesson | Time |
|---|---|---|
| 1 | [01. How the web works + your first HTML page](101-zero-to-hero/phase-1-html-and-css/01-first-html-page.md) | 45 min |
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

### 301 Super Hero to Legendary (9 lessons, about 22 h)
| Phase | Lesson | Time |
|---|---|---|
| 1 | [01. Advanced generics, conditional and mapped types](301-super-hero-to-legendary/phase-1-type-level-typescript/01-advanced-generics.md) | 120 min |
| 1 | [02. Template literal types, type-safe routing and exhaustive checks](301-super-hero-to-legendary/phase-1-type-level-typescript/02-template-literal-types.md) | 120 min |
| 1 | [03. Library-quality TypeScript](301-super-hero-to-legendary/phase-1-type-level-typescript/03-library-quality-typescript.md) | 150 min |
| 2 | [04. Design systems and design tokens](301-super-hero-to-legendary/phase-2-systems/04-design-systems-tokens.md) | 150 min |
| 2 | [05. Monorepos and build tooling](301-super-hero-to-legendary/phase-2-systems/05-monorepos-build-tooling.md) | 150 min |
| 2 | [06. API clients generated from OpenAPI](301-super-hero-to-legendary/phase-2-systems/06-openapi-clients.md) | 150 min |
| 3 | [07. Performance budgets and browser internals](301-super-hero-to-legendary/phase-3-production-web/07-performance-budgets.md) | 150 min |
| 3 | [08. Security hardening](301-super-hero-to-legendary/phase-3-production-web/08-security-hardening.md) | 150 min |
| 3 | [09. Micro-frontends, release strategy and a production readiness checklist](301-super-hero-to-legendary/phase-3-production-web/09-micro-frontends-release-readiness.md) | 180 min |

Times are first-timer estimates from the lesson front matter; 301 times include your own measurements.

## Get the source (optional)
Ready-made ZIPs are in the repository folder [`packs/`](../../packs/): one per phase, named `web-<level>-phase-<n>-<slug>.zip`, and one per level: `web-101-all.zip`, `web-201-all.zip`, `web-301-all.zip`. Or open https://github.com/Uee03/Code101, choose **Code > Download ZIP**, and use `source/web/<level-folder>/...`. Each lesson has `code/`, `exercise/starter/` and `exercise/solution/`. Type your own work in a fresh folder outside the download.

## Toolchain note
- 101 starts with a browser and VS Code; lesson 10 installs **Node 26.13.1** (LTS, npm 11.20.0): [Node download](https://nodejs.org/en/download). TypeScript is an exact `package.json` dependency (**7.0.2**), never global: [TypeScript download](https://www.typescriptlang.org/download/).
- 201 adds Vite 8.3.8, Vitest 5.1.1 and jsdom 31.0.1; its last lesson builds a Docker image served by nginx. 301 keeps TypeScript 7.0.2 except lesson 06, which uses 5.9.3 because `openapi-typescript` expects it.
- These are teaching versions read on 2026-11-23, not a claim that they are the newest. Browsers: a current Edge, Chrome or Firefox.

## Tracking files
| Level | Plan | State |
|---|---|---|
| 101 | [_BRIEF-101.md](_BRIEF-101.md) | [_STATE-101.md](_STATE-101.md) |
| 201 | [_BRIEF-201.md](_BRIEF-201.md) | [_STATE-201.md](_STATE-201.md) |
| 301 | [_BRIEF-301.md](_BRIEF-301.md) | [_STATE-301.md](_STATE-301.md) |

Terms are defined in the [glossary](GLOSSARY.md).

# React - Zero to Legendary

Three levels, 32 lessons, one stack: React 19.3.1, TypeScript 5.9.3 and Vite 8.3.8 on Node 26.13.1 (the versions of the [web-react capstone](../../capstones/web-react/README.md)). Every lesson shows all files in full and has an exercise with a starter and a solution, so you can follow without downloading anything.

> **Draft: written but not yet run.** Every lesson in this track was prepared by reading the code and the official documentation. Nothing has been installed, built or executed yet. If your tool prints something different, trust your tool and report it.

## Who this is for
| Level | You are | You can already | Voice |
|---|---|---|---|
| **101 Zero to Hero** | New to React (HTML, CSS and JavaScript basics from Web 101 are enough) | Edit a web page and use a terminal | Small steps, plain words, every term defined |
| **201 Hero to Super Hero** | Finished 101 | Build a small React app with state, routing and `fetch` | Why, not only how; "Why this, not that" boxes; one project against a real API contract |
| **301 Super Hero to Legendary** | Finished 201, ideally also the capstone | Ship and maintain an app with a team | Trade-offs, failure modes, "when not to use this", measurements to take, ADRs, production checklists |

## Lessons
### 101 Zero to Hero (12 lessons)
| Phase | Lesson |
|---|---|
| 1 | [01. Install Node, create a Vite React app and run it](101-zero-to-hero/phase-1-first-app/01-install-node-and-run-a-vite-app.md) |
| 1 | [02. JSX and components](101-zero-to-hero/phase-1-first-app/02-jsx-and-components.md) |
| 1 | [03. Props and rendering lists](101-zero-to-hero/phase-1-first-app/03-props-and-lists.md) |
| 1 | [04. State with useState and events](101-zero-to-hero/phase-1-first-app/04-state-and-events.md) |
| 2 | [05. Forms and controlled inputs](101-zero-to-hero/phase-2-building/05-forms-and-controlled-inputs.md) |
| 2 | [06. Effects and fetching data](101-zero-to-hero/phase-2-building/06-effects-and-fetching-data.md) |
| 2 | [07. Routing with React Router](101-zero-to-hero/phase-2-building/07-routing-with-react-router.md) |
| 2 | [08. Sharing state: lifting up and context](101-zero-to-hero/phase-2-building/08-sharing-state-lifting-and-context.md) |
| 3 | [09. Calling an API with fetch (and a first look at TanStack Query)](101-zero-to-hero/phase-3-data-and-polish/09-calling-an-api-with-fetch.md) |
| 3 | [10. Styling and accessibility](101-zero-to-hero/phase-3-data-and-polish/10-styling-and-accessibility.md) |
| 3 | [11. Custom hooks](101-zero-to-hero/phase-3-data-and-polish/11-custom-hooks.md) |
| 3 | [12. Project: a task list app](101-zero-to-hero/phase-3-data-and-polish/12-project-task-list.md) |

### 201 Hero to Super Hero (10 lessons)
| Phase | Lesson |
|---|---|
| 1 | [01. Hooks in depth: useReducer, useRef, useMemo and useCallback](201-hero-to-super-hero/phase-1-hooks-and-state/01-hooks-in-depth.md) |
| 1 | [02. TanStack Query: queries, mutations and cache invalidation](201-hero-to-super-hero/phase-1-hooks-and-state/02-tanstack-query.md) |
| 1 | [03. State management options: context versus Zustand](201-hero-to-super-hero/phase-1-hooks-and-state/03-state-management-options.md) |
| 2 | [04. A typed API client: openapi-typescript and openapi-fetch](201-hero-to-super-hero/phase-2-http-and-auth/04-typed-api-client.md) |
| 2 | [05. Error handling: problem+json, status messages and error boundaries](201-hero-to-super-hero/phase-2-http-and-auth/05-error-handling.md) |
| 2 | [06. OIDC login with PKCE and protected routes](201-hero-to-super-hero/phase-2-http-and-auth/06-oidc-login-and-protected-routes.md) |
| 3 | [07. Forms and validation](201-hero-to-super-hero/phase-3-architecture-and-quality/07-forms-and-validation.md) |
| 3 | [08. Performance (memo, code splitting, Suspense)](201-hero-to-super-hero/phase-3-architecture-and-quality/08-performance.md) |
| 3 | [09. Accessibility](201-hero-to-super-hero/phase-3-architecture-and-quality/09-accessibility.md) |
| 3 | [10. Project: a task board against the platform contract](201-hero-to-super-hero/phase-3-architecture-and-quality/10-project-task-board.md) |

### 301 Super Hero to Legendary (10 lessons)
| Phase | Lesson |
|---|---|
| 1 | [01. Feature slices and enforced boundaries](301-super-hero-to-legendary/phase-1-architecture-and-systems/01-feature-slices-and-boundaries.md) |
| 1 | [02. Design tokens and a shared component library](301-super-hero-to-legendary/phase-1-architecture-and-systems/02-design-tokens-and-components.md) |
| 1 | [03. Accessibility at scale](301-super-hero-to-legendary/phase-1-architecture-and-systems/03-accessibility-at-scale.md) |
| 1 | [04. Micro-frontends with Module Federation](301-super-hero-to-legendary/phase-1-architecture-and-systems/04-micro-frontends.md) |
| 2 | [05. React Compiler, memoization and transitions](301-super-hero-to-legendary/phase-2-performance-and-rendering/05-react-compiler-and-transitions.md) |
| 2 | [06. Virtualization, code splitting and bundle budgets](301-super-hero-to-legendary/phase-2-performance-and-rendering/06-virtualization-and-bundle-budgets.md) |
| 2 | [07. Server rendering, hydration and Server Components](301-super-hero-to-legendary/phase-2-performance-and-rendering/07-server-rendering-and-server-components.md) |
| 3 | [08. Observability: errors, Web Vitals and traces](301-super-hero-to-legendary/phase-3-production/08-observability.md) |
| 3 | [09. Security and the supply chain](301-super-hero-to-legendary/phase-3-production/09-security-and-supply-chain.md) |
| 3 | [10. Upgrades and the production review](301-super-hero-to-legendary/phase-3-production/10-upgrades-and-production-review.md) |

## Prerequisites and order
- **Before 101:** Web 101 (HTML, CSS, JavaScript, TypeScript basics, `fetch`). 101 lesson 01 installs Node and creates the first project.
- **201** assumes every 101 lesson. Lessons 04 to 06 and the project need the platform stack (Keycloak and one backend) for a live run; the others need no backend.
- **301** assumes 201. Lessons are mostly standalone labs, but 02 builds on 01, 08 on 05 to 07 (measuring), 09 on 08, and 10 reviews all of them. Lesson 07 uses **Next.js** because Server Components need a framework; it is a separate app from the capstone's React Router SPA.
- Each level ends in or leads to the [web-react capstone](../../capstones/web-react/README.md), the full Task/Teams client.

## How long it takes (honest first-timer times)
These are reading plus typing plus running plus the exercise, from the `time` of each lesson. Plan to be slower in the first lesson of each level (setup) and in the projects.
| Level | Typical lesson | Longest | Total (about) |
|---|---|---|---|
| 101 | 60-80 minutes | project 12: 120 minutes | 15 hours |
| 201 | 70-90 minutes | project 10: 150 minutes | 14 hours |
| 301 | 70-105 minutes | lesson 10: 100-130 minutes, two sittings | 13 to 16 hours |

## How to get the source (optional)
Every lesson shows every file, so downloading is optional. The finished code, the exercise starters and the solutions are in the course repository https://github.com/Uee03/Code101 under `source/react/<level>/<phase>/<lesson>/` (choose **Code > Download ZIP**, or run `git clone https://github.com/Uee03/Code101.git`). Windows: right-click the ZIP and choose **Extract All**; macOS: double-click; Linux: `unzip`. Each phase folder has a `PACK-README.md`. Exercises are **overlay files**: copy the files of `exercise/starter` over the same paths in your project. Lockfiles (`package-lock.json`) are not shipped: `npm install` creates them.

## Toolchain note
Node 26.13.1 and npm 11.20.0, Vite 8.3.8 with `@vitejs/plugin-react` 6.3.0, React 19.3.1, TypeScript 5.9.3 (the capstone pins 5.9.x because its OpenAPI generator supports it). Other tools appear in single lessons with their versions stated there (TanStack Query, Zustand and react-oidc-context in 201; ESLint 9, Module Federation, React Compiler, TanStack Virtual, Next.js, web-vitals and DOMPurify in 301). All versions are **teaching versions** read from the npm registry when each level was written; they are not a promise that they are the newest or free of advisories (301 lesson 09 teaches how to check). On Windows PowerShell, if `npm.ps1 cannot be loaded` appears, use `npm.cmd` (101 lesson 01 explains why). Use `localhost`, never `127.0.0.1`, in the browser when a lesson talks to an identity provider.

## Status and more detail
Everything is **written, not run**: lessons carry the draft notice and `verified: not yet run`. There are no unit-test lessons in this track on purpose. Details, open points and what a first real run should check:
[101 brief](_BRIEF-101.md) and [101 state](_STATE-101.md); [201 brief](_BRIEF-201.md) and [201 state](_STATE-201.md); [301 brief](_BRIEF-301.md) and [301 state](_STATE-301.md). Terms are defined in the [glossary](GLOSSARY.md).

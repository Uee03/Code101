# React - Zero to Super Hero

Two levels, 22 lessons, one stack: React 19.3.1, TypeScript 5.9.3 and Vite 8.3.8 on Node 26.13.1 (the versions of the [web-react capstone](../../capstones/web-react/README.md)). Every lesson shows all files in full and has an exercise with a starter and a solution, so you can follow without downloading anything.

<!-- requirements-link -->
**What to install:** every tool, SDK, package and Docker image this track needs is listed in [REQUIREMENTS.md](REQUIREMENTS.md).

<!-- verify-status:start -->
> **Verification (generated from the verify record):** 101: 12 of 12 labs pass; 201: 10 of 10 labs pass. Last run 2026-12-06, Windows 11. A lab counts as verified when its code ran in a clean folder and printed what the lesson shows. Live state: [VERIFY-STATUS](../../docs/VERIFY-STATUS.md).
<!-- verify-status:end -->

## What to install
Install these once, before 101 lesson 01. Lesson 01, Step 1 repeats the Node steps with the expected output of each command.

| Tool | Version | Why you need it | Install | Check and expected output |
|---|---|---|---|---|
| **Node.js** (includes npm) | Node 26.13.1, npm 11.20.0 (any 26.x works) | Runs Vite, the TypeScript compiler and npm | Windows PowerShell: `winget install --id OpenJS.NodeJS.LTS --version 26.13.1 -e`<br>macOS: `node-v26.13.1.pkg` from https://nodejs.org/en/download/archive/v26.13.1 (or `brew install node@26`)<br>Linux: `node-v26.13.1-linux-x64.tar.xz` from the same page, commands in lesson 01, Step 1 | `node --version` prints `v26.13.1`; `npm --version` prints `11.20.0` |
| **VS Code** | any current release | Editor with a built-in terminal | Windows: `winget install --id Microsoft.VisualStudioCode -e`<br>macOS: `brew install --cask visual-studio-code`<br>Linux: `.deb` or `.rpm` from https://code.visualstudio.com/download | `code --version` prints a version number first |
| **A browser** | current Edge, Chrome or Firefox | Shows the app and its developer tools | Already installed on most machines | Open `http://localhost:5173/` after lesson 01, Step 8 |

Packages (React, Vite, TypeScript, React Router, TanStack Query and so on) are not installed by hand: each lesson lists them in `package.json` and `npm install` downloads them. You work in `code101/react-app` in your user folder, and in `code101/task-list` for the 101 project.

## Who this is for
| Level | You are | You can already | Voice |
|---|---|---|---|
| **101 Zero to Hero** | New to React (HTML, CSS and JavaScript basics from Web 101 are enough) | Edit a web page and use a terminal | Small steps, plain words, every term defined |
| **201 Hero to Super Hero** | Finished 101 | Build a small React app with state, routing and `fetch` | Why, not only how; "Why this, not that" boxes; one project against a real API contract |
| **Web 301 (React tracks)** | Finished 201, ideally also the capstone | Ship and maintain an app with a team | Trade-offs, failure modes, "when not to use this", measurements to take, ADRs, production checklists. The 301 level is shared with Angular and plain web: see [Web 301](../web/README.md) |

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

### Next: the React tracks of Web 301
React has no 301 level of its own. The 301 lessons that have a React track are in [Web 301](../web/README.md); in each of them, follow the **React track** (the Angular track is there to compare).

| Lesson |
|---|
| [07. Feature slices and boundaries](../web/301-super-hero-to-legendary/phase-2-systems/07-feature-slices-and-boundaries.md) |
| [09. Framework performance: React Compiler and transitions](../web/301-super-hero-to-legendary/phase-3-rendering-and-performance/09-framework-performance.md) |
| [10. Server rendering: Server Components](../web/301-super-hero-to-legendary/phase-3-rendering-and-performance/10-server-rendering.md) |
| [11. Accessibility at scale](../web/301-super-hero-to-legendary/phase-3-rendering-and-performance/11-accessibility-at-scale.md) |
| [12. Observability](../web/301-super-hero-to-legendary/phase-4-production/12-observability.md) |
| [15. Micro-frontends with Module Federation](../web/301-super-hero-to-legendary/phase-4-production/15-micro-frontends-angular-react.md) |
| [16. Upgrades and the production review](../web/301-super-hero-to-legendary/phase-4-production/16-upgrades-and-production-review.md) |

The framework-neutral Web 301 lessons (design systems and tokens, monorepos, API clients, performance budgets, security hardening, release readiness) complete the picture.
## Prerequisites and order
- **Before 101:** Web 101 (HTML, CSS, JavaScript, TypeScript basics, `fetch`), which also installs Node. 101 lesson 01 checks Node (and installs it if it is missing) and creates the first project.
- **201** assumes every 101 lesson. Lessons 04 to 06 and the project need the platform stack (Keycloak and one backend) for a live run; the others need no backend.
- **Web 301** (React tracks) assumes 201. Its lessons are mostly standalone labs. Lesson 10 uses **Next.js** because Server Components need a framework; it is a separate app from the capstone's React Router SPA.
- Each level ends in or leads to the [web-react capstone](../../capstones/web-react/README.md), the full Task/Teams client.

## How long it takes (honest first-timer times)
These are reading plus typing plus running plus the exercise, from the `time` of each lesson. Plan to be slower in the first lesson of each level (setup) and in the projects.
| Level | Typical lesson | Longest | Total (about) |
|---|---|---|---|
| 101 | 60-80 minutes | project 12: 120 minutes | 15 hours |
| 201 | 70-90 minutes | project 10: 150 minutes | 14 hours |

## How to get the source (optional)
Every lesson shows every file, so downloading is optional. The finished code, the exercise starters and the solutions are in the course repository https://github.com/Uee03/Code101 under `source/react/<level>/<phase>/<lesson>/` (choose **Code > Download ZIP**, or run `git clone https://github.com/Uee03/Code101.git`). Windows: right-click the ZIP and choose **Extract All**; macOS: double-click; Linux: `unzip`. Each phase folder has a `PACK-README.md`. Exercises are **overlay files**: copy the files of `exercise/starter` over the same paths in your project. Lockfiles (`package-lock.json`) are not shipped: `npm install` creates them.

## Toolchain note
React 19.3.1, TypeScript 5.9.3 (the capstone pins 5.9.x because its OpenAPI generator supports it), Vite 8.3.8 with `@vitejs/plugin-react` 6.3.0. Other tools appear in single lessons with their versions stated there (TanStack Query, Zustand and react-oidc-context in 201; ESLint 9, Module Federation, React Compiler, Next.js and web-vitals in the React tracks of Web 301). All versions are **teaching versions** read from the npm registry when each level was written; they are not a promise that they are the newest or free of advisories (Web 301 lesson 16 teaches how to check). On Windows PowerShell, if `npm.ps1 cannot be loaded` appears, use `npm.cmd` (101 lesson 01 explains why). Use `localhost`, never `127.0.0.1`, in the browser when a lesson talks to an identity provider.

## Status and more detail
The 101 and 201 labs ran on 2026-12-06 (generated block at the top); the lessons of Web 301 carry their own status. There are no unit-test lessons in this track on purpose. Details, open points and what a first real run should check:
[101 brief](_BRIEF-101.md) and [101 state](_STATE-101.md); [201 brief](_BRIEF-201.md) and [201 state](_STATE-201.md); the React tracks of level 301 are planned in [Web 301](../web/_BRIEF-301.md) (state: [_STATE-301.md](../web/_STATE-301.md)). Terms are defined in the [glossary](GLOSSARY.md).

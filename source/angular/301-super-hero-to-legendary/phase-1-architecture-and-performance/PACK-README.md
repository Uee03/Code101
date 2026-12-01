# Angular 301, Phase 1: Architecture and performance

Source pack for lessons 01 to 03. Status: written, not yet run (see `tutorials/angular/_STATE-301.md`). Trust your tool's real output over the lesson text and report differences.

| Folder | Lesson | Status | You build |
|--------|--------|--------|-----------|
| `01-feature-slices-and-boundaries` | Feature slices, boundaries and workspace libraries | written (not run) | An app split into slices and typed libraries with path aliases, and a Node script that enforces `tools/boundaries.json` before every build |
| `02-design-system-and-tokens` | A design system with tokens and themes | written (not run) | A token-driven component library (three token tiers, `light-dark()` themes, button, badge, card, theme switcher) and a gallery page |
| `03-performance-zoneless-defer-and-vitals` | Performance: zoneless, OnPush, @defer, budgets and Core Web Vitals | written (not run) | A lab with a long list, a deferred chart, production budgets, a zoneless check page, a `web-vitals` beacon reporter and a local collector |

Every lesson is a separate project: `code/` is the whole project, `exercise/starter/` and `exercise/solution/` are overlay files (copy them over the project), `verify.json` is not run yet. No `package-lock.json`: `npm install` creates it.

## Needs and how to run
Node 26.13.1 target (Angular 22.3 also accepts `^22.22.3` and `^24.15.0`), Angular 22.3.0, TypeScript 6.0.3, RxJS 7.8.2; lesson 03 adds `web-vitals` 6.2.3. In `code/`: `npm install --no-audit --no-fund`, then `npm start` (port 4200). Lesson 01: `npm run check:boundaries`. Lesson 03 needs a second terminal for `npm run collector` (port 4318) and uses a dev-server proxy (`proxy.conf.json`).

## Where to get the optional files
https://github.com/Uee03/Code101, **Code > Download ZIP**, then `source/angular/301-super-hero-to-legendary/phase-1-architecture-and-performance/`; or `git clone https://github.com/Uee03/Code101.git`.

# React 301, Phase 1: Architecture and systems

Source pack for lessons 01 to 04. **Status: written, not yet run.** Prepared by reading the code and the official documentation; nothing has been installed, built, linted or opened in a browser (see `tutorials/react/_STATE-301.md`). If something behaves differently from the lesson, trust what you see and report it.

| Folder | Lesson | You build |
|---|---|---|
| `01-feature-slices-and-boundaries` | Feature slices and enforced boundaries | Two slices plus `shared`, an ESLint config generated from a list of features (`no-restricted-imports`) |
| `02-design-tokens-and-components` | Design tokens and a shared component library | npm workspace: tokens (JSON, CSS generator, contrast check), `Button` and `TextField`, a web app with themes |
| `03-accessibility-at-scale` | Accessibility at scale | `jsx-a11y` lint, dev-only `axe-core` audit, live-region announcer, focus rule, skip link, manual checklist |
| `04-micro-frontends` | Micro-frontends with Module Federation | A host (5173) and a remote (5174) with `@module-federation/vite`, shared React singleton, failure boundary |

Each lesson folder has `code/` (finished project; **no `package-lock.json`**, no `node_modules`: `npm install` creates the lockfile), `exercise/starter/` and `exercise/solution/` (**overlay files**: copy them over the same paths in your project) and `verify.json` (for a later run). Lesson 02 is one workspace: run `npm install` once in its root. Lesson 04 has two projects (`code/remote`, `code/host`): install and start each one in its own terminal (remote first).

Optional files: https://github.com/Uee03/Code101 (**Code > Download ZIP** or `git clone https://github.com/Uee03/Code101.git`), folder `source/react/301-super-hero-to-legendary/phase-1-architecture-and-systems/`. Windows: right-click the ZIP and choose Extract All; macOS: double-click; Linux: `unzip`.

Needs: React 201 finished; Node 26.13.1, npm 11.20.0, React 19.3.1, Vite 8.3.8, TypeScript 5.9.3 (**teaching versions** read from the npm registry on 2026-12-01). Lesson 01 and 03 add ESLint 9.39.5 and typescript-eslint 8.74.0 (03 also `eslint-plugin-jsx-a11y` 6.10.2 and `axe-core` 4.14.1); lesson 04 adds `@module-federation/vite` 1.25.1. Use `http://localhost:5173` and `http://localhost:5174`, never `127.0.0.1`.

Honest limits: no lesson in this phase was executed. In particular, the ESLint boundary patterns (01), the generated `tokens.css` and the contrast numbers (02), the `axe-core` console output (03) and the Module Federation configuration (04) are the first things to check on a real run. Art: none (`assets: []`).

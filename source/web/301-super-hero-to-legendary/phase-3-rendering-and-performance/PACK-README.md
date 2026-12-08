# Web Foundations 301, Phase 3: Rendering and performance

Source pack for lessons 08 to 11 of **Web Foundations 301, Super Hero to Legendary**. Every file is also shown in the lesson text, so the pack is optional: use it to compare with your own work.

Lessons 09 to 11 serve **two frameworks**. Follow **one** track in each lesson: `code/angular` or `code/react`. The other is there to compare.

| Folder | Lesson | You build |
|---|---|---|
| `08-performance-budgets` | Performance budgets and browser internals | A Vite and TypeScript page with a blocking and a yielding job, long-animation-frame and Web Vitals measurement, a gzip size budget script, a Lighthouse budget file and a CI workflow. |
| `09-framework-performance` | Framework performance | `code/angular`: a zoneless Angular 22 app with `@defer`, tight budgets, a Core Web Vitals reporter and a collector. `code/react`: a React 19 app with the React Compiler, a slow list and a transition, built with and without the compiler. |
| `10-server-rendering` | Server rendering | `code/angular`: an Angular 22 SSR app with Express 5, a render mode per route and incremental hydration. `code/react`: a Next.js 16 app with Server Components, streaming and a Server Action. |
| `11-accessibility-at-scale` | Accessibility at scale | `code/angular`: route focus, a live-region announcer, a native `<dialog>` and a development axe audit. `code/react`: ESLint `jsx-a11y`, a live-region announcer, focus after deletion and a development axe audit. |

## Inside each lesson folder
| Folder or file | What it is |
|---|---|
| `code/` | The finished project exactly as the lesson builds it (lesson 08), or one folder per track (`angular`, `react`). Every file is shown in the lesson. |
| `exercise/starter/` | **Overlay files** for the Try it exercise (per track in lessons 09 to 11): copy your finished lesson folder first, then copy these files over it (folders keep their structure). |
| `exercise/solution/` | The same files with the exercise solved. Try before opening it. |
| `verify.json` | Machine-checkable steps for a later verification run, one set per track. |

## Where to get the optional files
Every file is shown in the lesson, so the pack is optional. Visit https://github.com/Uee03/Code101 and choose **Code > Download ZIP**, then open `Code101-main/source/web/301-super-hero-to-legendary/phase-3-rendering-and-performance/` (the top folder name may differ), or run `git clone https://github.com/Uee03/Code101.git`. The prebuilt archive of the whole Web track is `packs/web.zip` in that repository.

## Needs
Install Node first: [Web 101 lesson 01, Step 3 and Step 4](../../../../tutorials/web/101-zero-to-hero/phase-1-html-and-css/01-first-html-page.md#step-3-install-nodejs-it-includes-npm) (Windows: `winget install --id OpenJS.NodeJS.LTS --version 26.13.1 -e`; macOS and Linux: [nodejs.org/en/download/archive/v26.13.1](https://nodejs.org/en/download/archive/v26.13.1)). Check: `node --version` prints `v26.13.1` and `npm --version` prints `11.20.0`. Each lesson's "What to install" table has the rest.
- Node 26.13.1 and npm 11.20.0 for every lesson.
- Lesson 08: TypeScript 7.0.2, Vite 8.3.8, `web-vitals` 6.2.3 (all installed by `npm install` in the project), Chrome or Edge (DevTools and Lighthouse). Lighthouse 13.6.0 is run with `npx`, not installed.
- Lesson 09: Angular 22.3.0 with TypeScript 6.0.3, or Vite 8.3.8, React 19.3.1 and TypeScript 5.9.3; Chrome or Edge, and the React Developer Tools extension for the React track.
- Lesson 10: Angular 22.3.0 with `@angular/ssr` and Express 5.3.0, or Next.js 16.4.6; `curl` (on Windows `curl.exe`).
- Lesson 11: Angular 22.3.0 with `axe-core` 4.14.1, or React 19.3.1 with `eslint-plugin-jsx-a11y` 6.10.2 and `axe-core` 4.14.1. A keyboard; a screen reader is optional.
- No `package-lock.json` is shipped. `npm install --no-audit --no-fund` creates it; commit it in your own repository.

## How to run
Open a terminal in the track's `code` folder (for lessons 09 to 11 choose `code/angular` or `code/react` first) and check that the folder name at the end of the prompt (Windows PowerShell: `Get-Location`; macOS/Linux: `pwd`) is that folder. If PowerShell reports `npm.ps1 cannot be loaded`, use `npm.cmd` and `npx.cmd`.

```powershell
npm install --no-audit --no-fund
```
Then, per lesson (the lesson text has the full steps and the expected output):
- **08:** `npm run build`, `npm run budget`, `npm run preview` (open the printed address), then follow the measurement steps in the lesson.
- **09 Angular:** `npm run build`, `npm run collector` in one terminal and `npm start` in another. **09 React:** `npm run lint`, `npm run dev`, `npm run dev:nocompiler`, `npm run build` and `npm run build:nocompiler`.
- **10 Angular:** `npm run build`, `npm run serve:ssr`. **10 React:** `npm run dev`, or `npm run build` and `npm start`.
- **11 Angular:** `npm start`. **11 React:** `npm run lint`, `npm run dev`.

Previous: phase 2 (`../phase-2-systems/`). Next: phase 4, Production (`../phase-4-production/`).

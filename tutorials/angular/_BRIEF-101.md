# Angular 101 brief

## Audience and outcome
**101 Zero to Hero:** learners who finished Web 101 (HTML, CSS, JavaScript, TypeScript, `npm`). Outcome: install the toolchain, build and run a standalone, signal-based Angular 22 app with components, templates, control flow, forms, routing, services, HttpClient, pipes and accessible styling, ending with a task list project.
No tests, linters or unit-test lessons (user rule 2026-11-23); `verify.json` files only describe an install and a build. The 201 plan is in [_BRIEF-201.md](_BRIEF-201.md) and the Angular tracks of level 301 in the [Web 301 plan](../web/_BRIEF-301.md).

## Versions (checked 2026-11-23 against angular.dev and the web-angular capstone)
Angular and CLI 22.3.0, TypeScript 6.0.3 (Angular 22 accepts `>=6.0.0 <6.1.0`), RxJS 7.8.2, tslib 2.8.1, Node 26.13.1 (Angular 22 accepts `^22.22.3`, `^24.15.0`, `^26.0.0`), npm 11.20.0. The CLI is never installed globally: `npx --yes -p @angular/cli@22.3.0 ng new ...`. Angular 22 makes OnPush the default.

## Plan
| Level | Phase | Lesson | Project | Status |
|-------|-------|--------|---------|--------|
| 101 | 1 first-app | 01 Install Node and the Angular CLI, create and run your first app | tasks-first | written (not run) |
| 101 | 1 | 02 Project tour and standalone components | tasks-first | written (not run) |
| 101 | 1 | 03 Templates and data binding | tasks-first | written (not run) |
| 101 | 1 | 04 Control flow (@if, @for, @switch) and signals basics | tasks-first | written (not run) |
| 101 | 2 building | 05 Component inputs and outputs | tasks-first | written (not run) |
| 101 | 2 | 06 Forms (template-driven then reactive intro) | tasks-first | written (not run) |
| 101 | 2 | 07 Routing | tasks-first | written (not run) |
| 101 | 2 | 08 Services and dependency injection | tasks-first | written (not run) |
| 101 | 3 data-and-polish | 09 HttpClient and calling an API | tasks-first | written (not run) |
| 101 | 3 | 10 Styling and accessibility | tasks-first | written (not run) |
| 101 | 3 | 11 Pipes and component lifecycle basics | tasks-first | written (not run) |
| 101 | 3 | 12 Project: a task list app | task-list | written (not run) |

## Conventions
- Paths: `tutorials/angular/101-zero-to-hero/phase-N-slug/NN-slug.md`, `source/angular/101-zero-to-hero/phase-N-slug/NN-slug/{code,exercise/starter,exercise/solution,verify.json}` plus `PACK-README.md` per phase. Exercises are overlay files.
- Every file is shown in the lesson. Files unchanged since an earlier lesson are listed in a closing "did not change" block. No `package-lock.json` (`npm install` creates it).
- Icons only from `assets/art` (CC0): 101/01 `ui/check-circle` (favicon), 101/10 and 101/12 `ui/plus`, `ui/x`, `ui/alert-triangle`, `arrows/refresh-cw`.
- Tier 1 references: angular.dev (style guide, signals, HTTP, routing), RFC 9457, WCAG 2.2.

## Verification boundaries
Nothing was run: no `ng`, npm, build, server, browser or check script. Expected outputs are derived by reading code or marked "typical". Lessons 01 to 04 were assembled from draft files by a helper that expands code from the source files, so lesson text and code match by construction; lessons 05 to 12 were assembled the same way.

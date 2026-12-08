# Angular 101 state

Last updated: 2026-11-23. Status: **written (not run)** for all 12 lessons. Nothing was executed; the static check was not run either (user rule). The 201 state is in [_STATE-201.md](_STATE-201.md); the Angular tracks of level 301 are in the [Web 301 state](../web/_STATE-301.md).

| Level | Lesson | Status |
|-------|--------|--------|
| 101 | 01 Install Node and the Angular CLI, create and run your first app | written (not run) |
| 101 | 02 Project tour and standalone components | written (not run) |
| 101 | 03 Templates and data binding | written (not run) |
| 101 | 04 Control flow (@if, @for, @switch) and signals basics | written (not run) |
| 101 | 05 Component inputs and outputs | written (not run) |
| 101 | 06 Forms (template-driven then reactive intro) | written (not run) |
| 101 | 07 Routing | written (not run) |
| 101 | 08 Services and dependency injection | written (not run) |
| 101 | 09 HttpClient and calling an API | written (not run) |
| 101 | 10 Styling and accessibility | written (not run) |
| 101 | 11 Pipes and component lifecycle basics | written (not run) |
| 101 | 12 Project: a task list app | written (not run) |

Phase packs with a `PACK-README.md`: 101 phases 1 to 3.

## Known gaps and risks (for the next author or the verifier)
- No code was compiled. Risky spots to check first: `[(ngModel)]` bound to a signal in 101/06; `ng new` flags and generated-file list in 101/01 (shown as "typical"); `ariaCurrentWhenActive` and `(activate)` on the router outlet in 101/07 and 101/10.
- Packaging (`build_packs.py`) and the static check were not run.

# Angular 101, Phase 2: Building

Source pack for lessons 05 to 08. Whether a lesson's labs have been run is recorded in `docs/VERIFY-STATUS.md`; if your tool prints something different from the lesson text, trust your tool and report it.

| Folder | Lesson | You build |
|--------|--------|-----------|
| `05-component-inputs-and-outputs` | Component inputs and outputs | A reusable `TaskItem` with `input()` and `output()` |
| `06-forms-template-driven-then-reactive` | Forms | The same "new task" form with `ngModel` and with a reactive `FormGroup` |
| `07-routing` | Routing | Home, tasks, task detail, about and not-found pages |
| `08-services-and-dependency-injection` | Services and dependency injection | A `TaskStore` service shared by all pages |

Each lesson folder has `code/` (the whole project at the end of the lesson), `exercise/starter/` and `exercise/solution/` (overlay files: copy them over your project with the same relative paths; commands in the [track README](../../../../tutorials/angular/README.md#apply-an-exercise-starter)) and `verify.json` (the install and build steps the verifier runs). No `package-lock.json`: `npm install` creates it.

## Needs and how to run
Install Node first (101 lesson 01): Node 26.13.1 (or 22.22.3+, 24.15+, any 26.x), npm 11.x, a current browser; Angular 22.3.0, TypeScript 6.0.3 and RxJS 7.8.2 are pinned in `package.json`. To run a finished lesson, open a terminal in that lesson's `code/` folder and run:
```text
npm install --no-audit --no-fund
npm start
```
Wait for `Local:   http://localhost:4200/`, then open http://localhost:4200/. Stop with Ctrl+C. `npm run build` makes a production build.

## Where to get the optional files
https://github.com/Uee03/Code101, **Code > Download ZIP**, then `source/angular/101-zero-to-hero/phase-2-building/`; or `git clone https://github.com/Uee03/Code101.git`. Details: [Get the optional source](../../../../tutorials/angular/README.md#get-the-optional-source).

Next: Phase 3, data and polish (lessons 09 to 12).

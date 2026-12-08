# Angular 101, Phase 1: First app

Source pack for lessons 01 to 04. Whether a lesson's labs have been run is recorded in `docs/VERIFY-STATUS.md`; if your tool prints something different from the lesson text, trust your tool and report it.

| Folder | Lesson | You build |
|--------|--------|-----------|
| `01-install-node-and-first-app` | Install Node and the Angular CLI, create and run your first app | A project created with `npx` and the CLI, running on port 4200 |
| `02-project-tour-and-standalone-components` | Project tour and standalone components | A `Greeting` component used by `App` |
| `03-templates-and-data-binding` | Templates and data binding | Interpolation, property, attribute, class and event bindings, first signals |
| `04-control-flow-and-signals-basics` | Control flow and signals basics | A filterable task list with `@if`, `@for`, `@switch`, `computed` |

## Inside each lesson folder
| Folder or file | What it is |
|----------------|------------|
| `code/` | The whole project at the end of the lesson. No `package-lock.json`: `npm install` creates it. |
| `exercise/starter/` | **Overlay files** for the Try it exercise (copy them over your project, same relative paths; commands in the [track README](../../../../tutorials/angular/README.md#apply-an-exercise-starter)). |
| `exercise/solution/` | The same files, completed. Try the exercise first. |
| `verify.json` | The install and build steps the verifier runs. |

## Needs
Install Node first (lesson 01 has the commands for Windows, macOS and Linux): Node 26.13.1 (or 22.22.3+, 24.15+, any 26.x), npm 11.x, a current browser. Angular 22.3.0, TypeScript 6.0.3 and RxJS 7.8.2 are pinned in `package.json`. The Angular CLI is not installed globally: lesson 01 runs it with `npx -p @angular/cli@22.3.0 ng`. Windows PowerShell: if `npm.ps1` is blocked, run `Set-ExecutionPolicy -Scope CurrentUser -ExecutionPolicy RemoteSigned` once, or use `npm.cmd`.

## How to run
To run a finished lesson, open a terminal in that lesson's `code/` folder and run:
```text
npm install --no-audit --no-fund
npm start
```
Wait for `Local:   http://localhost:4200/`, then open http://localhost:4200/. Stop with Ctrl+C. `npm run build` makes a production build.

## Where to get the optional files
https://github.com/Uee03/Code101, **Code > Download ZIP**, then `source/angular/101-zero-to-hero/phase-1-first-app/`; or `git clone https://github.com/Uee03/Code101.git`. The same folder is inside the project zip `packs/angular.zip` (path `angular/101-zero-to-hero/phase-1-first-app/`). Details: [Get the optional source](../../../../tutorials/angular/README.md#get-the-optional-source).

Next: Phase 2, building (lessons 05 to 08).

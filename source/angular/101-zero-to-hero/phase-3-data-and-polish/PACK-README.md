# Angular 101, Phase 3: Data and polish

Source pack for lessons 09 to 12. Whether a lesson's labs have been run is recorded in `docs/VERIFY-STATUS.md`; if your tool prints something different from the lesson text, trust your tool and report it.

| Folder | Lesson | You build |
|--------|--------|-----------|
| `09-httpclient-and-calling-an-api` | HttpClient and calling an API | The store loads tasks from `public/api/tasks.json` with loading, ready and error states |
| `10-styling-and-accessibility` | Styling and accessibility | CSS tokens, focus ring, skip link, focus after navigation, CC0 icons (`ui/plus`, `ui/x`, `ui/alert-triangle`, `arrows/refresh-cw`) |
| `11-pipes-and-lifecycle-basics` | Pipes and lifecycle basics | Built-in and custom pipes, `ngOnInit` and `ngOnDestroy`, the `async` pipe |
| `12-project-task-list-app` | Project: a task list app | A new project, `task-list`, with everything combined and saved in `localStorage` |

Each lesson folder has `code/`, `exercise/starter/`, `exercise/solution/` (overlay files; commands in the [track README](../../../../tutorials/angular/README.md#apply-an-exercise-starter)) and `verify.json` (the install and build steps the verifier runs). Icons are CC0 files from the course art library, kept under `code/public/icons/`. No `package-lock.json`: `npm install` creates it.

## Needs and how to run
Install Node first (101 lesson 01): Node 26.13.1 (or 22.22.3+, 24.15+, any 26.x), npm 11.x, a current browser; Angular 22.3.0, TypeScript 6.0.3 and RxJS 7.8.2 are pinned in `package.json`. To run a finished lesson, open a terminal in that lesson's `code/` folder and run:
```text
npm install --no-audit --no-fund
npm start
```
Wait for `Local:   http://localhost:4200/`, then open http://localhost:4200/. Stop with Ctrl+C. If you add files under `public/` while the server runs, stop it and run `npm start` again. `npm run build` makes a production build.

## Where to get the optional files
https://github.com/Uee03/Code101, **Code > Download ZIP**, then `source/angular/101-zero-to-hero/phase-3-data-and-polish/`; or `git clone https://github.com/Uee03/Code101.git`. Details: [Get the optional source](../../../../tutorials/angular/README.md#get-the-optional-source).

Next: level 201 (`source/angular/201-hero-to-super-hero/`).

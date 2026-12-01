# Angular 301, Phase 2: Rendering and delivery

Source pack for lessons 04 to 06. Status: written, not yet run (see `tutorials/angular/_STATE-301.md`). Trust your tool's real output over the lesson text and report differences.

| Folder | Lesson | Status | You build |
|--------|--------|--------|-----------|
| `04-ssr-hydration-and-render-modes` | SSR, hydration, incremental hydration and render modes | written (not run) | An Express 5 server with a small JSON API and the app, five routes with deliberate render modes (prerender, server, client) and a comments block that hydrates on interaction |
| `05-accessibility-at-scale` | Accessibility at scale: focus, announcements, dialogs and audits | written (not run) | A route-focus provider, an announcer with live regions, a dialog on the native `<dialog>`, accessible global styles and a development-only axe-core audit panel |
| `06-micro-frontends-with-native-federation` | Micro frontends with Native Federation | written (not run) | A workspace with a shell and a remote loaded at run time, a manifest, a fallback page for a failing remote |

Every lesson is a separate project: `code/` is the whole project, `exercise/starter/` and `exercise/solution/` are overlay files, `verify.json` is not run yet. No `package-lock.json`: `npm install` creates it.

## Needs and how to run
Node 26.13.1 target, Angular 22.3.0, TypeScript 6.0.3, RxJS 7.8.2. Lesson 04 adds `@angular/ssr` and `@angular/platform-server` 22.3.0, `express` 5.3.0, `@types/express` 5.0.6 and `@types/node` 26.6.11: `npm start` (port 4200, renders on the server too), or `npm run build` then `npm run serve:ssr` (port 4000; the lesson checks it with `curl`). Lesson 05 adds `axe-core` 4.14.1 (development only): `npm start`. Lesson 06 adds `@angular-architects/native-federation` 22.3.0, `@softarc/native-federation-orchestrator` 4.10.2 and `es-module-shims` 2.8.4: two terminals, `npm run start:tasks` (port 4201) and `npm run start:shell` (port 4200), or `npm run build`.

## Where to get the optional files
https://github.com/Uee03/Code101, **Code > Download ZIP**, then `source/angular/301-super-hero-to-legendary/phase-2-rendering-and-delivery/`; or `git clone https://github.com/Uee03/Code101.git`.

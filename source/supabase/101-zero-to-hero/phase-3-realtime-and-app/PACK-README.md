# Supabase 101, Phase 3: Realtime and the app

Source pack for lessons 07 and 08. **Status: written, not yet run.** The code and the lesson text were prepared by reading the code and the official Supabase, Vite and TypeScript documentation (read 2026-12-01); nothing has been installed or executed (see `tutorials/supabase/_STATE-101.md`). If something behaves differently from the lesson, trust what you see and report it.

| Folder | Lesson | You build |
|---|---|---|
| `07-realtime-basics` | Realtime basics | A script that listens to inserts, updates and deletes of `notes` |
| `08-project-a-task-app` | Project: a task app | A Vite and TypeScript app (no framework) with sign-in, a task list and realtime refresh, over a `tasks` migration |

## Inside each lesson folder
| Folder or file | What it is |
|---|---|
| `code/` | The finished files of the lesson. Lesson 08 holds the migration (`supabase/migrations/`) and the whole `task-app/` folder. No `package-lock.json`, no `node_modules`, never a `.env` (only `.env.example`). |
| `exercise/starter/` | **Overlay files**: copy them over the same paths in your project. |
| `exercise/solution/` | The completed overlay files. Try the exercise first. |
| `verify.json` | How a maintainer would check the lesson later (needs Docker; the browser flow is checked by hand). |

## Where to get the optional files
Every file is shown in the lesson, so the pack is optional. Visit https://github.com/Uee03/Code101 and choose **Code > Download ZIP**, then open `source/supabase/101-zero-to-hero/phase-3-realtime-and-app/`. Or run `git clone https://github.com/Uee03/Code101.git`. Windows: right-click the zip, **Extract All**; macOS: double-click; Linux: `unzip`.

## Needs
- Phases 1 and 2 finished: Docker running, the stack started, `.env` in `supabase-101`.
- Node.js 22 or newer. Supabase CLI 3.5.0, `@supabase/supabase-js` 2.120.0, Vite 8.3.8, TypeScript 5.9.3 (teaching versions, pinned exactly).
- Windows PowerShell: if `npm.ps1` is blocked, use `npm.cmd` and `npx.cmd`.

## How to run lesson 08
In `supabase-101`:
```powershell
npx supabase start
npx supabase migration up
```
Then in `supabase-101/task-app` (after copying `.env.example` to `.env` and pasting the publishable key):
```powershell
npm install
npm run dev
```
Open `http://localhost:5173/`. `npm run build` type-checks and bundles into `dist/`.

## Clean up
Press Ctrl+C to stop Vite. `npx supabase stop` keeps the data; `npx supabase stop --no-backup` deletes it.

## Verification boundary
Nothing has been executed. How the page looks and behaves is described from the code, never from a screenshot.

Next: Supabase 201 (`../../201-hero-to-super-hero/`).

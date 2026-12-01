# Supabase 201, Phase 1: Local development and migrations

Source pack for lessons 01 to 03. **Status: written, not yet run.** The code and the lesson text were prepared by reading the code and the official Supabase documentation (read 2026-12-01); nothing has been installed, started in Docker or executed (see `tutorials/supabase/_STATE-201.md`). If something behaves differently from the lesson, trust what you see and report it.

| Folder | Lesson | You build |
|---|---|---|
| `01-local-development-with-the-cli` | Local development with the CLI | The project `supabase-201`, a running stack and a health script |
| `02-migrations-and-environments` | Migrations and environments | Migrations 1 and 2 (teams, members, tasks, priority), a seed and a schema check |
| `03-database-functions-triggers-and-rpc` | Database functions, triggers and RPC | Migration 3: an `updated_at` trigger and the `create_team` function |

## Inside each lesson folder
| Folder or file | What it is |
|---|---|
| `code/` | The files that lesson adds or changes. The level 201 project is **cumulative**: lesson N adds files to the folder you built in lessons 1 to N-1. No `package-lock.json`, no `node_modules`, never a `.env` (only `.env.example`). |
| `exercise/starter/` | **Overlay files**: copy them into the same paths in your project. |
| `exercise/solution/` | The completed overlay files. Try the exercise first. **Delete exercise migrations (timestamps `...0090`, `...0091`) before the next lesson**, then run `npx supabase db reset`. |
| `verify.json` | How a maintainer would check the lesson later (needs Docker). Because the project is cumulative, `replay_code_of` lists the earlier lesson folders whose `code/` must be copied into one project folder first. |

## Where to get the optional files
Every file is shown in the lesson, so the pack is optional. Visit https://github.com/Uee03/Code101 and choose **Code > Download ZIP**, then open `source/supabase/201-hero-to-super-hero/phase-1-local-development-and-migrations/`. Or run `git clone https://github.com/Uee03/Code101.git`. Windows: right-click the zip, **Extract All**; macOS: double-click; Linux: `unzip`.

## Needs
- Docker running and about 7 GB of free RAM. Stop any other local Supabase project first (ports 54321 to 54324).
- Node.js 22 or newer. Supabase CLI 3.5.0 and `@supabase/supabase-js` 2.120.0 (teaching versions, pinned in `package.json`).
- Windows PowerShell: if `npm.ps1` is blocked, use `npm.cmd` and `npx.cmd`.

## How to run
In `supabase-201`:
```powershell
npm install
npx supabase start
npx supabase db reset
node --env-file=.env scripts/03-rpc.mjs
```

## Clean up
`npx supabase stop` keeps the data; `npx supabase stop --no-backup` deletes it.

## Verification boundary
Nothing has been executed. CLI output texts are marked "typical" in the lessons where they were not captured. CLI 3 (target flags use `--remote`) was read from the official reference on 2026-12-01.

Next: phase 2, RLS and Auth (`../phase-2-rls-and-auth/`).

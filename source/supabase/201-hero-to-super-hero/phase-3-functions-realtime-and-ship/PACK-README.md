# Supabase 201, Phase 3: Functions, realtime and ship

Source pack for lessons 07 to 10. **Status: written, not yet run.** The code and the lesson text were prepared by reading the code and the official Supabase documentation (read 2026-12-01); nothing has been installed, started in Docker or executed (see `tutorials/supabase/_STATE-201.md`). If something behaves differently from the lesson, trust what you see and report it.

| Folder | Lesson | You build |
|---|---|---|
| `07-edge-functions` | Edge Functions | `team-summary` (caller's RLS) and `signed-webhook` (HMAC signature), their `deno.json`, secrets and config |
| `08-realtime-presence-and-broadcast` | Realtime: Presence and Broadcast | Migration 6: publication, topic helper and `realtime.messages` policies; a script with presence, broadcast and changes |
| `09-security-and-performance-checklist` | Security and performance checklist | Migration 7 (default privileges), a guard test, audit queries and a checklist |
| `10-project-multi-tenant-task-board` | Project: multi-tenant task board | `board-app` (Vite and TypeScript, no framework) and a demo seed script |

## Inside each lesson folder
| Folder or file | What it is |
|---|---|
| `code/` | The files that lesson adds or changes; the project is cumulative from phase 1. `scripts/lib.mjs` (from lesson 04) is repeated where scripts need it. No `package-lock.json`, no `node_modules`, never a `.env` (only `.env.example`; `supabase/functions/.env` is also never shipped). |
| `exercise/starter/` | **Overlay files**: copy them into the same paths in your project (lesson 07 copies a whole function folder). |
| `exercise/solution/` | The completed overlay files. Try the exercise first. |
| `verify.json` | How a maintainer would check the lesson later. `replay_code_of` lists the earlier lesson folders whose `code/` must be copied into one project folder first. The browser flows and the timing-based realtime scripts are checked by hand. |

## Where to get the optional files
Every file is shown in the lesson, so the pack is optional. Visit https://github.com/Uee03/Code101 and choose **Code > Download ZIP**, then open `source/supabase/201-hero-to-super-hero/phase-3-functions-realtime-and-ship/`. Or run `git clone https://github.com/Uee03/Code101.git`. Windows: right-click the zip, **Extract All**; macOS: double-click; Linux: `unzip`.

## Needs
- Phases 1 and 2 finished in the folder `supabase-201`: migrations 1 to 5, the stack running and `.env` with the publishable and secret keys.
- Docker, Node.js 22 or newer, Supabase CLI 3.5.0, `@supabase/supabase-js` 2.120.0, Vite 8.3.8, TypeScript 5.9.3 (teaching versions). Edge Functions import `npm:@supabase/server@1` through each function's `deno.json`; Deno itself runs inside the local stack.
- Windows PowerShell: if `npm.ps1` is blocked, use `npm.cmd` and `npx.cmd`.

## How to run
In `supabase-201` (stack started): `npx supabase db reset`, `npx supabase test db`, then the lesson scripts (`node --env-file=.env scripts/<file>`). Lesson 07 needs `npx supabase functions serve --env-file supabase/functions/.env` in a second terminal. Lesson 10: `node --env-file=.env scripts/seed-demo.mjs`, then `npm install` and `npm run dev` in `board-app`.

## Clean up
Press Ctrl+C in each terminal. `npx supabase stop` keeps the data; `npx supabase stop --no-backup` deletes it. Delete exercise files you copied in (migrations with `...009x` timestamps) when a lesson says so.

## Verification boundary
Nothing has been executed. The `@supabase/server` helper (`withSupabase`), the CLI 3 flags and the Realtime private-channel status text were read from the official documentation and are marked "typical" where the exact output was not captured.

This is the last phase of Supabase 201. Supabase 301 is not planned: Databases 301 and Docker 301 cover scaling, replication and operating Postgres.

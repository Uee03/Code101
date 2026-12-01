# Supabase 201, Phase 2: RLS and Auth

Source pack for lessons 04 to 06. **Status: written, not yet run.** The code and the lesson text were prepared by reading the code and the official Supabase documentation (read 2026-12-01); nothing has been executed (see `tutorials/supabase/_STATE-201.md`). If something behaves differently from the lesson, trust what you see and report it.

| Folder | Lesson | You build |
|---|---|---|
| `04-rls-design-patterns-and-performance` | RLS design patterns and performance | Migration 4: grants, helper functions in a private schema, indexes and policies; a three-user isolation script |
| `05-testing-rls-with-pgtap` | Testing RLS with pgTAP | A pgTAP file with fourteen assertions, run with `supabase test db` |
| `06-auth-deep-dive-jwt-claims-and-hooks` | Auth deep dive: JWT claims and hooks | Migration 5: `user_roles`, a Custom Access Token Hook, the config switch and a support-staff policy |

## Inside each lesson folder
| Folder or file | What it is |
|---|---|
| `code/` | The files that lesson adds or changes; the project is cumulative from phase 1. `scripts/lib.mjs` is created in lesson 04 and repeated in 06. No `package-lock.json`, no `node_modules`, never a `.env`. |
| `exercise/starter/` | **Overlay files**: copy them into the same paths in your project. |
| `exercise/solution/` | The completed overlay files. Try the exercise first. **Delete exercise migrations (`...0090`, `...0091`, `...0092`) before the next lesson**, then run `npx supabase db reset`. |
| `verify.json` | How a maintainer would check the lesson later. `replay_code_of` lists the earlier lesson folders whose `code/` must be copied into one project folder first. |

## Where to get the optional files
Every file is shown in the lesson, so the pack is optional. Visit https://github.com/Uee03/Code101 and choose **Code > Download ZIP**, then open `source/supabase/201-hero-to-super-hero/phase-2-rls-and-auth/`. Or run `git clone https://github.com/Uee03/Code101.git`. Windows: right-click the zip, **Extract All**; macOS: double-click; Linux: `unzip`.

## Needs
- Phase 1 finished: `supabase-201` with migrations 1 to 3, the stack running and `.env` holding the publishable **and** secret keys (the scripts create users with the secret key; it stays on your machine).
- Docker, Node.js 22 or newer, Supabase CLI 3.5.0, `@supabase/supabase-js` 2.120.0 (teaching versions).

## How to run
```powershell
npx supabase db reset
npx supabase test db
node --env-file=.env scripts/04-isolation.mjs
```
Lesson 06 changes `config.toml`: restart the stack (`npx supabase stop`, `npx supabase start`) before `db reset`.

## Clean up
`npx supabase stop` keeps the data; `npx supabase stop --no-backup` deletes it. Scripts create users and teams with the current time in their names; they are harmless on a local stack.

## Verification boundary
Nothing has been executed. pgTAP and CLI output texts are marked "typical" where not captured; the hook input and output shapes were read from the official documentation.

Next: phase 3, Functions, realtime and ship (`../phase-3-functions-realtime-and-ship/`).

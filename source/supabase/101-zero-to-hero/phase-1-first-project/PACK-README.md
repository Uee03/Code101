# Supabase 101, Phase 1: First project

Source pack for lessons 01 to 03. **Status: written, not yet run.** The code and the lesson text were prepared by reading the code and the official Supabase documentation (read 2026-12-01); nothing has been installed, started in Docker or executed (see `tutorials/supabase/_STATE-101.md`). If something behaves differently from the lesson, trust what you see and report it.

| Folder | Lesson | You build |
|---|---|---|
| `01-what-is-supabase-and-your-first-project` | What is Supabase, and your first project | A project folder, the local stack and a first health check |
| `02-tables-and-the-sql-editor` | Tables and the SQL editor | A protected `recipes` table with four rows |
| `03-querying-with-the-data-api` | Querying with the Data API | A script that filters, sorts and limits rows, and sees a visitor refused |

## Inside each lesson folder
| Folder or file | What it is |
|---|---|
| `code/` | The files that lesson adds or changes. Your own folder `supabase-101` grows lesson by lesson; `package.json` is repeated in each folder (and lesson 03 repeats one SQL file) so a folder runs alone. No `package-lock.json` and no `node_modules`: `npm install` creates them. |
| `exercise/starter/` | The exercise file to copy into your project and complete. |
| `exercise/solution/` | The completed exercise. Try it first. |
| `verify.json` | How a maintainer would check the lesson later (needs Docker). |

**Never commit `.env`.** Only `.env.example` is shipped. The Supabase local stack prints your own keys with `npx supabase status`.

## Where to get the optional files
Every file is shown in the lesson, so the pack is optional. Visit https://github.com/Uee03/Code101 and choose **Code > Download ZIP**, then open `source/supabase/101-zero-to-hero/phase-1-first-project/`. Or run `git clone https://github.com/Uee03/Code101.git`. Windows: right-click the zip, **Extract All**; macOS: double-click; Linux: `unzip`.

## Needs
- Docker running (Docker Desktop or compatible) and about 7 GB of free RAM for the full local stack.
- Node.js 22 or newer and npm. Supabase CLI 3.5.0 and `@supabase/supabase-js` 2.120.0 (teaching versions, pinned in `package.json`, installed by `npm install`).
- Windows PowerShell: if `npm.ps1` is blocked, use `npm.cmd` and `npx.cmd`.

## How to run
In your project folder:
```powershell
npm install
npx supabase start
node --env-file=.env scripts/03-recipes.mjs
npx supabase stop
```
Use `npx supabase stop --no-backup` to delete the local data as well.

## Verification boundary
Nothing has been executed. Expected outputs are derived from the code; CLI and Studio texts are marked "typical" where the exact words were not captured.

Next: phase 2, Auth and security (`../phase-2-auth-and-security/`).

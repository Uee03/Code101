# Supabase 101, Phase 2: Auth and security

Source pack for lessons 04 to 06. **Status: written, not yet run.** The code and the lesson text were prepared by reading the code and the official Supabase documentation (read 2026-12-01); nothing has been executed (see `tutorials/supabase/_STATE-101.md`). If something behaves differently from the lesson, trust what you see and report it.

| Folder | Lesson | You build |
|---|---|---|
| `04-auth-sign-up-and-sign-in` | Auth: sign up and sign in | A script that signs users up and in, and reads the JWT |
| `05-row-level-security-basics` | Row Level Security basics | A private `notes` table with four policies |
| `06-storage-buckets-and-policies` | Storage buckets and policies | A private `avatars` bucket with per-user folders |

## Inside each lesson folder
| Folder or file | What it is |
|---|---|
| `code/` | The files that lesson adds. `package.json` is repeated so a folder runs alone. No `package-lock.json`, no `node_modules`, never a `.env`. |
| `exercise/starter/` | The exercise file to copy into your project and complete. |
| `exercise/solution/` | The completed exercise. Try it first. |
| `verify.json` | How a maintainer would check the lesson later (needs Docker). |

You keep working in your own folder `supabase-101` from phase 1. SQL files go to `sql/`, scripts to `scripts/`. Run every script with `node --env-file=.env scripts/<file>`.

## Where to get the optional files
Every file is shown in the lesson, so the pack is optional. Visit https://github.com/Uee03/Code101 and choose **Code > Download ZIP**, then open `source/supabase/101-zero-to-hero/phase-2-auth-and-security/`. Or run `git clone https://github.com/Uee03/Code101.git`. Windows: right-click the zip, **Extract All**; macOS: double-click; Linux: `unzip`.

## Needs
- Phase 1 finished: Docker running, `npx supabase start` done, `.env` with the publishable key.
- Node.js 22 or newer; Supabase CLI 3.5.0 and `@supabase/supabase-js` 2.120.0 (teaching versions, pinned in `package.json`).

## Clean up
`npx supabase stop` keeps the data; `npx supabase stop --no-backup` deletes it. Scripts create users and notes with names that contain the current time; they are harmless on a local stack.

## Verification boundary
Nothing has been executed. Error texts from Storage and Auth are marked "typical" in the lessons where they were not captured.

Next: phase 3, Realtime and the app (`../phase-3-realtime-and-app/`).

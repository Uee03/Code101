# Supabase 101 state

Updated: 2026-12-01. Status: **written (not run)**. Nothing was installed, started in Docker, built or executed; the static check, `build_packs` and `verify_labs` were NOT run (user rule). Every lesson has the draft notice and `verified: not yet run`.

| Lesson | Phase | Status |
|---|---|---|
| 01 What is Supabase, and your first project | phase-1-first-project | written (not run) |
| 02 Tables and the SQL editor | phase-1-first-project | written (not run) |
| 03 Querying with the Data API | phase-1-first-project | written (not run) |
| 04 Auth: sign up and sign in | phase-2-auth-and-security | written (not run) |
| 05 Row Level Security basics | phase-2-auth-and-security | written (not run) |
| 06 Storage buckets and policies | phase-2-auth-and-security | written (not run) |
| 07 Realtime basics | phase-3-realtime-and-app | written (not run) |
| 08 Project: a task app | phase-3-realtime-and-app | written (not run) |

PACK-READMEs exist for all three phases. Next level: [Supabase 201 state](_STATE-201.md). Supabase 301 is not planned (Databases 301 and Docker 301 cover scaling, replication and operations of Postgres).

## First-run checklist (do in this order on a machine with Docker; stop at the first surprise and fix the lesson text)
1. Install Node 22 or newer; `npm install` in a folder with the lesson-01 `package.json`; `npx supabase --version` prints 3.5.0.
2. `npx supabase init` writes `supabase/config.jsonc` (CLI 3.4 or later)? Does `npx supabase config convert --to toml` produce `config.toml` and keep a backup? Does the CLI start with only the excerpt keys edited into the generated file?
3. `npx supabase start`: first-run duration; do the printed boxes (Studio, Mailpit, APIs, Database, Authentication Keys with Publishable and Secret) match lesson 01? Does `analytics.enabled = false` avoid the Windows Docker-socket problem?
4. `scripts/01-check.mjs`: does `/auth/v1/health` answer 200 with the publishable key and is `body.name` `GoTrue`?
5. Lesson 02 SQL in the Studio SQL Editor (labels, Run shortcut) and with `npx supabase db query -f` (output format, multi-statement files).
6. Lesson 03 script output (ordering of "Cheese omelette" and "Chicken curry"; error text for the visitor insert).
7. Lesson 04: sign-up returns a session locally (confirmations off); `Invalid login credentials` text; `User already registered` text for the exercise.
8. Lesson 05: the exact errors for the forged insert and the visitor read.
9. Lesson 06: bucket insert into `storage.buckets` works as `postgres`; the three Storage error texts (typical in the lesson); signed URL fetch (HTTP 200, `image/png`); the 1x1 PNG is accepted.
10. Lesson 07: events arrive in order (INSERT, UPDATE, DELETE); `realtime.setAuth` signature; process exits.
11. Lesson 08: `npx supabase migration new` and `migration up` behaviour on a database that has non-migration tables; `npm install`, `npm run build` (type-check of `main.ts`), browser flow (sign up, add, tick, second tab realtime, sign out).

## Open points and risks (honest)
- **CLI 3 defaults** were read from the official reference on 2026-12-01 and from release notes (3.5.0 stable; 4.0.0-next prereleases exist). `config.jsonc` as the `init` default, `--remote` targeting and the `Target:` line are documented; their exact output texts were not captured.
- **Config excerpts**: the lessons say "keep your generated file and edit these keys". The pack's `supabase/config.toml` files are excerpts; whether the CLI accepts such a minimal file on its own (defaults for missing keys) is not verified.
- **Local key names**: the `Publishable` and `Secret` labels follow the official getting-started guide; older CLIs print `anon key` and `service_role key`.
- **Platform default privileges**: the docs announce that new tables will stop being granted to the API roles automatically. The lessons always `revoke` then `grant` explicitly, so they work either way.
- **Error texts marked "typical"** (Storage, Realtime, Docker, npm, Vite) were not captured; exact texts from Postgres and PostgREST (`42501 permission denied...`, `new row violates row-level security policy`) are standard.
- `supabase-js` `signUp` with duplicate e-mail, `refreshSession`, `functions.invoke` and `realtime.setAuth` were written from the reference, not run.
- `verify.json` files cover environment steps (Docker, install, start, SQL through `db query`, build). The client scripts need `.env` values printed by `supabase status` and are run by hand; keys `notes` and `cumulative` are informational.
- The capstone link `capstones/backend-supabase/README.md` is written in parallel and may not exist yet.

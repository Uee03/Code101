# Supabase: Zero to Hero and Hero to Super Hero

Build apps on Supabase, the open source platform that wraps Postgres with sign-in, file storage, live updates and server functions. Two levels on one toolchain: **101** takes you from "what is Supabase" to a TypeScript task app protected by Row Level Security; **201** builds a multi-tenant task board with migrations, database functions, tested RLS, JWT claims and hooks, Edge Functions, Realtime Presence and Broadcast and a security checklist. Everything runs **locally** with the Supabase CLI in Docker; the first lesson mentions a hosted free project as an alternative. Every lesson shows all files, so you can type everything yourself; the source is optional.

> **Draft: written but not yet run.** Every lesson in this track was prepared by reading the code and the official documentation (read 2026-12-01). Nothing has been installed, started in Docker, built or executed yet (no `supabase`, Docker, npm, Node or browser). If your tool prints something different, trust your tool and report it. Times are first-timer estimates from the lesson front matter. See [docs/VERIFIED.md](../../docs/VERIFIED.md) for what has been run across the repository.

## Prerequisites (recommendations, not gates)
| Level | It helps if you | Why |
|---|---|---|
| 101 | know HTML, CSS, TypeScript basics and npm ([Web 101](../web/README.md)); have read [Databases 101](../databases/README.md) | The app uses TypeScript and Vite; SQL and tables are explained again, but briefly |
| 201 | finished Supabase 101 and know Postgres roles, RLS and functions ([Databases 201](../databases/README.md)) | 201 explains the why and moves fast through the basics |

For every lesson you need Docker running (see [Docker 101](../docker/README.md)), about 7 GB of free RAM for the full local stack, and Node.js 22 or newer.

## Levels and lessons

### 101 Zero to Hero (8 lessons)
| Phase | Lesson | Time |
|---|---|---|
| 1 | [01. What is Supabase, and your first project](101-zero-to-hero/phase-1-first-project/01-what-is-supabase-and-your-first-project.md) | 75 min |
| 1 | [02. Tables and the SQL editor](101-zero-to-hero/phase-1-first-project/02-tables-and-the-sql-editor.md) | 40 min |
| 1 | [03. Querying with the Data API](101-zero-to-hero/phase-1-first-project/03-querying-with-the-data-api.md) | 45 min |
| 2 | [04. Auth: sign up and sign in](101-zero-to-hero/phase-2-auth-and-security/04-auth-sign-up-and-sign-in.md) | 45 min |
| 2 | [05. Row Level Security basics](101-zero-to-hero/phase-2-auth-and-security/05-row-level-security-basics.md) | 50 min |
| 2 | [06. Storage buckets and policies](101-zero-to-hero/phase-2-auth-and-security/06-storage-buckets-and-policies.md) | 50 min |
| 3 | [07. Realtime basics](101-zero-to-hero/phase-3-realtime-and-app/07-realtime-basics.md) | 40 min |
| 3 | [08. Project: a task app](101-zero-to-hero/phase-3-realtime-and-app/08-project-a-task-app.md) | 120 min (two sittings, break after Step 6) |

### 201 Hero to Super Hero (10 lessons)
| Phase | Lesson | Time |
|---|---|---|
| 1 | [01. Local development with the CLI](201-hero-to-super-hero/phase-1-local-development-and-migrations/01-local-development-with-the-cli.md) | 60 min |
| 1 | [02. Migrations and environments](201-hero-to-super-hero/phase-1-local-development-and-migrations/02-migrations-and-environments.md) | 70 min |
| 1 | [03. Database functions, triggers and RPC](201-hero-to-super-hero/phase-1-local-development-and-migrations/03-database-functions-triggers-and-rpc.md) | 75 min |
| 2 | [04. RLS design patterns and performance](201-hero-to-super-hero/phase-2-rls-and-auth/04-rls-design-patterns-and-performance.md) | 80 min |
| 2 | [05. Testing RLS with pgTAP](201-hero-to-super-hero/phase-2-rls-and-auth/05-testing-rls-with-pgtap.md) | 75 min |
| 2 | [06. Auth deep dive: JWT claims and hooks](201-hero-to-super-hero/phase-2-rls-and-auth/06-auth-deep-dive-jwt-claims-and-hooks.md) | 80 min |
| 3 | [07. Edge Functions](201-hero-to-super-hero/phase-3-functions-realtime-and-ship/07-edge-functions.md) | 85 min |
| 3 | [08. Realtime: Presence and Broadcast](201-hero-to-super-hero/phase-3-functions-realtime-and-ship/08-realtime-presence-and-broadcast.md) | 80 min |
| 3 | [09. Security and performance checklist](201-hero-to-super-hero/phase-3-functions-realtime-and-ship/09-security-and-performance-checklist.md) | 70 min |
| 3 | [10. Project: multi-tenant task board](201-hero-to-super-hero/phase-3-functions-realtime-and-ship/10-project-multi-tenant-task-board.md) | 150 min (two sittings, break after Step 6) |

**There is no 301 level.** Operating Postgres at scale (replication, partitioning, pooling, backups, high availability) is covered by [Databases 301](../databases/README.md), and running containers in production by [Docker 301](../docker/README.md). Supabase 301 is not planned, because it would repeat them.

## What you learn
- **101:** what Supabase adds around Postgres; the local stack and the difference between the publishable and the secret key; tables, constraints and the SQL editor; the Data API with `supabase-js` (select, filters, order, limit); sign-up, sign-in and JWTs; Row Level Security with grants and four policies per table; Storage buckets and per-user folders; Postgres Changes in Realtime; a Vite and TypeScript task app that signs in, lists, adds and completes tasks as the user.
- **201:** how the local stack is built and configured; forward-only migrations, seed, `db reset`, `db diff`, `db push --remote` and Branching; functions, triggers and RPC with hardened `security definer`; RLS patterns (owner, team membership, role in a team, role claim) and their performance rules; pgTAP tests run with `supabase test db`; JWT claims, `app_metadata` versus `user_metadata` and the Custom Access Token Hook; Edge Functions on Deno with `verify_jwt`, CORS, secrets and a signed webhook; Realtime Presence and Broadcast on private channels; a security and performance checklist enforced by a guard test; a multi-tenant task board.

## How every lesson works
Each lesson has the same shape: outcomes, a short recap, the steps with **every file in full**, a prediction question before "Run it", how it works, a three-rung exercise (guided, change, stretch) with starter and solution, check-yourself questions, common mistakes, one best practice with a source link and a summary. Level 201 adds "Why this, not that" boxes and Mermaid diagrams. Expected outputs are derived from the code; texts that were not captured are marked "typical".

**Security by default.** RLS on every exposed table, explicit grants, the secret key never in a browser, secrets only in `.env.example` templates, user text rendered with `textContent`.

**Cumulative projects.** In 101 you grow one folder `supabase-101`; in 201 one folder `supabase-201` (migrations 1 to 7, tests, functions and two small apps). Each lesson's source holds the files that lesson adds.

## Get the source (optional)
After the next pack build the ready-made ZIPs are in the repository folder [`packs/`](../../packs/): `supabase-101-all.zip` and `supabase-201-all.zip`, plus one ZIP per phase (for example `supabase-101-phase-1-first-project.zip` and `supabase-201-phase-3-functions-realtime-and-ship.zip`). Until then (or instead) open https://github.com/Uee03/Code101, choose **Code > Download ZIP**, and use `source/supabase/<level-folder>/<phase-folder>/<lesson-folder>/`, each with `code/`, `exercise/starter/`, `exercise/solution/` and `verify.json`, and each phase with a `PACK-README.md`. Only `.env.example` files are shipped, never `.env`.

## Toolchain note
- Teaching versions, read from official sources on 2026-12-01: Supabase CLI **3.5.0**, `@supabase/supabase-js` **2.120.0**, `@supabase/server` **1.x** (Edge Functions), Vite **8.3.8**, TypeScript **5.9.3**, Node.js **22 or newer**. The images that `supabase start` pulls are chosen by the CLI and are not pinned by the track.
- CLI 3.4 and later write `supabase/config.jsonc` on `supabase init`; the lessons convert it once to `config.toml` and show only the keys they use. Since CLI 3 the commands `db push`, `db reset`, `db diff`, `migration list` and `test db` target the **local** database unless you add `--remote`.
- Ports used by the local stack: 54321 (API gateway), 54322 (Postgres), 54323 (Studio), 54324 (Mailpit); Vite uses 5173. They do not clash with the platform capstone (8000, 8180, 5432), but only one local Supabase project can run at a time.
- Labs are temporary: each lesson ends with `npx supabase stop` or `npx supabase stop --no-backup` (deletes the data).

## Tracking files
| Plan | State | Terms |
|---|---|---|
| [_BRIEF-101.md](_BRIEF-101.md), [_BRIEF-201.md](_BRIEF-201.md) | [_STATE-101.md](_STATE-101.md), [_STATE-201.md](_STATE-201.md) | [GLOSSARY.md](GLOSSARY.md) |

## Practise it
The Tasks and Teams platform ([capstones/platform](../../capstones/platform/README.md)) is the application these lessons point at: the task board of 201 lesson 10 uses the same ideas (teams, roles, tasks). A Supabase-backed capstone, [capstones/backend-supabase](../../capstones/backend-supabase/README.md), is being written in parallel and links to these lessons.

# Supabase 101 - authoring brief

## Audience and promise
Learners with Web 101 (HTML, CSS, TypeScript basics, npm); Databases 101 is recommended, not required. They start with "what is Supabase" and finish with a TypeScript and Vite task app (no framework) that signs a user in and lists, creates and completes tasks as that user, protected by Row Level Security. Eight lessons in three phases. Prerequisites are recommendations only; learning is free choice.

## Scope and sequence
| Phase | Lessons (one main idea each) |
|---|---|
| 1 - first-project | 01 What is Supabase, and your first project (local stack, keys); 02 Tables and the SQL editor; 03 Querying with the Data API |
| 2 - auth-and-security | 04 Auth: sign up and sign in; 05 Row Level Security basics; 06 Storage buckets and policies |
| 3 - realtime-and-app | 07 Realtime basics; 08 Project: a task app |

## Teaching and delivery decisions
- Local-first: the Supabase CLI local stack (`supabase init`, `supabase start`, `supabase stop --no-backup` for clean-up) running in Docker. The hosted free project is mentioned as an alternative in lesson 01 only.
- Project-local CLI (`npx supabase ...`, pinned in `package.json`). CLI 3.4 and later write `config.jsonc` on `init`; the track converts once with `supabase config convert --to toml` and shows only the `config.toml` keys it uses (excerpts, never a replacement of the generated file).
- Security by default from the first table: RLS on in the same SQL as `create table`, `revoke all ... from anon, authenticated` then explicit grants, policies with `to <role>` and `(select auth.uid())`. The secret key never reaches a browser; `.env.example` only. `VITE_` variables hold only the URL and the publishable key.
- Analogy first, tiny steps, every term defined and added to GLOSSARY.md. Scripts are `.mjs` files run with `node --env-file=.env` (Node 22 or newer). Browser app: Vite 8.3.8, TypeScript 5.9.3, no framework; user text goes in with `textContent`.
- Exercises have three rungs (guided, change, stretch) with starter and solution. No client unit-test lessons.
- No art (`assets: []`).

## Versions (teaching versions, read 2026-12-01 from official sources)
Supabase CLI 3.5.0 (latest stable release on github.com/supabase/cli), `@supabase/supabase-js` 2.120.0 (npm registry), Vite 8.3.8 and TypeScript 5.9.3 (same pins as the React track), Node.js 22 or newer (engine of supabase-js), Docker Desktop or a Docker-compatible runtime.

## Verification and release
Written, not run (user rule 2026-11-23 and the LATEST USER RULE of docs/WRITING-BRIEF.md): every lesson has the draft notice and `verified: not yet run`; `_STATE-101.md` records the first-run checklist. Do not edit other tracks, docs, CONTEXT.md, .github, scripts or capstones.

## Approved sources (Tier 1: official)
- Local development and CLI: https://supabase.com/docs/guides/local-development ; https://supabase.com/docs/guides/local-development/cli/getting-started ; https://supabase.com/docs/guides/local-development/cli/config ; https://supabase.com/docs/guides/local-development/cli/config-formats ; https://supabase.com/docs/reference/cli/usage ; https://github.com/supabase/cli
- Data API and security: https://supabase.com/docs/guides/api ; https://supabase.com/docs/guides/api/securing-your-api ; https://supabase.com/docs/guides/getting-started/api-keys ; https://supabase.com/docs/reference/javascript/select
- Auth: https://supabase.com/docs/guides/auth ; https://supabase.com/docs/guides/auth/jwts
- RLS and Postgres: https://supabase.com/docs/guides/database/postgres/row-level-security ; https://www.postgresql.org/docs/current/ddl-rowsecurity.html
- Storage: https://supabase.com/docs/guides/storage/security/access-control ; https://supabase.com/docs/guides/storage/buckets/fundamentals
- Realtime: https://supabase.com/docs/guides/realtime ; https://supabase.com/docs/guides/realtime/postgres-changes
- supabase-js: https://www.npmjs.com/package/@supabase/supabase-js ; Vite: https://vite.dev/guide/ ; PostgREST: https://postgrest.org
- Platform examples: [capstones/platform](../../capstones/platform/README.md); a Supabase-backed capstone is planned at [capstones/backend-supabase](../../capstones/backend-supabase/README.md).

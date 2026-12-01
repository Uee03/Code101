# Supabase 201 - authoring brief

## Audience and promise
Learners who finished Supabase 101 (Databases 201 is recommended, not required). They build one project, a multi-tenant task board with teams, roles, realtime and presence, using migrations, database functions, RLS patterns tested with pgTAP, a Custom Access Token Hook, Edge Functions, and a security checklist enforced by a guard test. Ten lessons in three phases. Prerequisites are recommendations only; learning is free choice. Supabase 301 is **not planned**: Databases 301 and Docker 301 cover scaling, replication and operating Postgres.

## Scope and sequence
| Phase | Lessons |
|---|---|
| 1 - local-development-and-migrations | 01 Local development with the CLI; 02 Migrations and environments; 03 Database functions, triggers and RPC |
| 2 - rls-and-auth | 04 RLS design patterns and performance; 05 Testing RLS with pgTAP; 06 Auth deep dive: JWT claims and hooks |
| 3 - functions-realtime-and-ship | 07 Edge Functions; 08 Realtime: Presence and Broadcast; 09 Security and performance checklist; 10 Project: multi-tenant task board |

## Project spine (cumulative `supabase-201` folder)
Migrations (fixed timestamps in the pack): 000001 teams, team_members, tasks (locked); 000002 task priority; 000003 `updated_at` trigger and `create_team` RPC; 000004 private helper functions, grants, indexes and policies; 000005 `user_roles` and the Custom Access Token Hook; 000006 realtime publication and `realtime.messages` policies; 000007 default-privilege hardening. Tests: `rls_teams_tasks_test.sql` (14 assertions), `security_guard_test.sql` (4). Functions: `team-summary`, `signed-webhook`. Scripts share `scripts/lib.mjs` (secret key only for scripts on the learner's machine). Exercise migrations use timestamps `...0090` to `...0092` and are deleted by the learner afterwards.

## Teaching and delivery decisions
- The why and "Why this, not that" boxes; Mermaid diagrams for structure; every config file shown in full or as a labelled excerpt of the generated `config.toml`; every migration, seed, test, function and `deno.json` shown in full.
- Security by default: RLS on every exposed table, explicit grants (column-level `update` where possible), `to <role>`, `(select auth.uid())`, indexes on policy columns, helpers in an unexposed `private` schema, `security definer` with `set search_path = ''`, authorization only from `app_metadata` or hook claims, private Realtime channels, signed webhooks, secret key never in a browser.
- pgTAP runs with `supabase test db` (a database test lesson); no client unit-test lessons.
- CLI 3 semantics: `db push`, `db reset`, `db diff`, `migration list`, `test db` target the local database by default; `--remote` selects the linked project. Edge Functions use `withSupabase` from `npm:@supabase/server@1` as in the official docs.
- Link the Tasks and Teams platform ([capstones/platform](../../capstones/platform/README.md)) where natural; a Supabase-backed capstone is planned at [capstones/backend-supabase](../../capstones/backend-supabase/README.md).

## Versions (teaching versions, read 2026-12-01)
Supabase CLI 3.5.0, `@supabase/supabase-js` 2.120.0, `@supabase/server` 1.x (npm latest 1.10.0), Vite 8.3.8, TypeScript 5.9.3, Node.js 22 or newer, Docker. Images used by `supabase start` come from the CLI; none is pinned by the track.

## Verification and release
Written, not run: draft notice and `verified: not yet run` on every lesson; `_STATE-201.md` has the first-run checklist. `verify.json` files are cumulative (`replay_code_of` lists earlier lesson folders to copy first).

## Approved sources (Tier 1: official)
- CLI: https://supabase.com/docs/reference/cli/usage ; https://supabase.com/docs/guides/local-development/database-migrations ; https://supabase.com/docs/guides/deployment/managing-environments ; https://supabase.com/docs/guides/deployment/branching
- Functions and RLS: https://supabase.com/docs/guides/database/functions ; https://supabase.com/docs/guides/database/postgres/row-level-security ; https://supabase.com/docs/guides/api/securing-your-api
- Testing: https://supabase.com/docs/guides/local-development/testing/overview ; https://supabase.com/docs/guides/database/postgres/testing-row-level-security ; https://pgtap.org
- Auth: https://supabase.com/docs/guides/auth/auth-hooks ; https://supabase.com/docs/guides/auth/auth-hooks/custom-access-token-hook ; https://supabase.com/docs/guides/api/custom-claims-and-role-based-access-control-rbac ; https://supabase.com/docs/guides/auth/jwts
- Edge Functions: https://supabase.com/docs/guides/functions/quickstart ; https://supabase.com/docs/guides/functions/auth ; https://supabase.com/docs/guides/functions/auth-headers ; https://supabase.com/docs/guides/functions/cors ; https://supabase.com/docs/guides/functions/secrets ; https://supabase.com/docs/guides/functions/dependencies ; https://docs.deno.com
- Realtime: https://supabase.com/docs/guides/realtime/authorization ; https://supabase.com/docs/guides/realtime/postgres-changes
- Postgres: https://www.postgresql.org/docs/current/sql-createfunction.html ; https://www.postgresql.org/docs/current/ddl-rowsecurity.html ; PostgREST: https://postgrest.org

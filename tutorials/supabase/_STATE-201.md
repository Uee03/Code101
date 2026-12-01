# Supabase 201 state

Updated: 2026-12-01. Status: **written (not run)**. Nothing was installed, started in Docker, built or executed; the static check, `build_packs` and `verify_labs` were NOT run (user rule). Every lesson has the draft notice and `verified: not yet run`.

| Lesson | Phase | Status |
|---|---|---|
| 01 Local development with the CLI | phase-1-local-development-and-migrations | written (not run) |
| 02 Migrations and environments | phase-1-local-development-and-migrations | written (not run) |
| 03 Database functions, triggers and RPC | phase-1-local-development-and-migrations | written (not run) |
| 04 RLS design patterns and performance | phase-2-rls-and-auth | written (not run) |
| 05 Testing RLS with pgTAP | phase-2-rls-and-auth | written (not run) |
| 06 Auth deep dive: JWT claims and hooks | phase-2-rls-and-auth | written (not run) |
| 07 Edge Functions | phase-3-functions-realtime-and-ship | written (not run) |
| 08 Realtime: Presence and Broadcast | phase-3-functions-realtime-and-ship | written (not run) |
| 09 Security and performance checklist | phase-3-functions-realtime-and-ship | written (not run) |
| 10 Project: multi-tenant task board | phase-3-functions-realtime-and-ship | written (not run) |

PACK-READMEs exist for all three phases. Previous level: [Supabase 101 state](_STATE-101.md). Supabase 301 is not planned.

## First-run checklist (cumulative project: build `supabase-201` lesson by lesson, stopping at the first surprise)
1. 01: `init` plus `config convert --to toml`; edit `project_id` and `analytics`; `start`; `docker ps --filter name=supabase-201` container names; `scripts/check-stack.mjs` (401 without a key, `body.external.email`).
2. 02: `migration new` file naming; `db reset` output (migrations, seed); `migration up`; `db query -f sql/check-schema.sql` (JSON, `-o table`); `migration list`; the `db diff -f` flow and what pg-delta writes.
3. 03: `create_team` and the trigger; the two `db query` demos (separate transactions: `untouched` true, then `touched` true); `scripts/03-rpc.mjs` output and error texts (`permission denied for function create_team`).
4. 04: migration 4 applies (column-level `grant update (...)`, helpers in `private`); `04-isolation.mjs` output; the `explain` plan text with `set role authenticated` through `db query -f` (multi-statement session behaviour).
5. 05: `supabase test new` template and where the file goes; `supabase test db` output; all 14 assertions pass (especially `set local request.jwt.claim.sub` with `auth.uid()`, `results_eq` over `insert ... returning`, `is_empty` over `update ... returning`); the roster exercise test.
6. 06: hook config and restart; the hook output shape accepted by Auth (returning the whole event); `06-claims.mjs` prints `null`, then `support`; `refreshSession`; `user_metadata` versus claim.
7. 07: `functions serve --env-file ...`; `@supabase/server` `withSupabase` fields (`ctx.supabase`, `ctx.userClaims`, `auth: 'none'`); whether the local gateway needs `apikey` for a `verify_jwt = false` function; the 401 for the call without a user session; `bytes: 24`.
8. 08: realtime policies apply as `postgres`; private channel join statuses (`SUBSCRIBED`, `CHANNEL_ERROR` for Carol); presence `sync` timing; broadcast delivery; Postgres Changes with a `team_id` filter.
9. 09: audit queries; guard test fails at assertion 4 before the migration and passes after; `db advisors --type security` output; `[api] schemas` without `graphql_public` does not break Studio or Storage.
10. 10: `seed-demo.mjs` idempotent; `npm install` and `npm run build` in `board-app`; browser flow with Alice, Bob and Carol in two windows; the exercise `deleteTask`.

## Open points and risks (honest)
- **Cumulative verification**: each `verify.json` lists `replay_code_of` (earlier lesson folders to copy first); the current verifier does not implement it, so a Lab Verifier must replay folders in order, merge each `config.toml` excerpt into the generated file and delete exercise migrations. Keys `cumulative`, `replay_code_of` and `notes` are informational.
- **CLI 3 semantics** (`--remote`, pg-delta default diff engine, `config.jsonc` default, `supabase db advisors`, `supabase db query`) were read from the official reference on 2026-12-01; texts and flags may differ in newer builds (4.0.0-next prereleases exist).
- **`@supabase/server`** (`withSupabase`) is the pattern in the official Edge Functions docs (npm latest 1.10.0 read on 2026-12-01); field names (`ctx.supabase`, `ctx.supabaseAdmin`, `ctx.userClaims`) come from the docs and were not run.
- **Custom Access Token Hook** returns the whole event with changed claims (as in the official RBAC guide); the guide's own HTTP and `is_admin` examples were not reused because the printed one has a variable-name clash.
- **Realtime private channels**: the `CHANNEL_ERROR` status for a refused join is expected, not captured.
- **Platform default privileges** are announced to change; migrations 4 and 7 use explicit grants and revoked defaults so the project behaves the same either way. `alter default privileges for role postgres revoke execute on functions from public` is global for functions created by `postgres`; later migrations must grant `execute` explicitly.
- **`information_schema.role_table_grants`** lists table-level privileges only; column-level `update` grants are not shown (the lesson says so).
- **Dropping `graphql_public`** from `[api] schemas` is the documented way to stop exposing GraphQL; its effect on every Studio page was not checked.
- Links to `capstones/backend-supabase/README.md` point at a capstone written in parallel.

# Brief: Backend Supabase (capstone)

Level 201. Six chapters, about 10.5 hours. Audience: a learner who knows the Tasks and Teams contract (platform chapters 01 and 02) and wants the same product on Supabase. Prerequisites are recommendations, not gates; the Supabase 101 and 201 tutorials are linked, not repeated.
Scope: Supabase project as code, RLS, Auth and the token hook, one Edge Function (Hono) for the contract, a proxy for the base URL, conformance in two token modes, client presets, production hardening. **Does not edit** the platform, backend, client or tutorial files; gaps go to [CONTRACT-NOTES.md](CONTRACT-NOTES.md).
Spec: [TDD.md](TDD.md) (requirements `S-01` to `S-26`, ADR-1 to ADR-15).

## Chapters
| Phase | Chapter | Outcome |
|-------|---------|---------|
| 1 project-and-schema | 01 The project, the baseline migration and the seed | `config.toml`, migration 0100 (platform schema) and 0200, seed, `01_schema.test.sql` |
| 2 auth-and-rls | 02 Auth, the token hook and row level security | ES256 key, hook, `app_roles`, RLS and exposure (0300, 0400), fixture users, `inspect_token.py` |
| 3 api | 03 The API core | config, problems, token verification, db, http helpers, middleware, platform and team routes, proxy |
| 3 api | 04 The API resources | projects, tasks (filters, `dueDate` keyset, `complete`, `reassign`), comments, audit log |
| 4 conformance-and-clients | 05 Conformance in two token modes and the client switch | `conformance_supabase.py`, platform script in mode `oidc`, `check_clients.py`, client presets |
| 5 production | 06 Production hardening | migration 0500, `prod_check.py`, hosting checklist, limits, backups |

## Fixed values (change only together with the TDD, the lessons and the source)
- Supabase CLI **3.5.0**; Postgres **17**; project id `tasksteams-supabase`; ports 54321 (API), 54322 (database), 54323 (Studio), proxy `127.0.0.1:8000`; Compose project `tasksteams-supabase`; verify lock `"exclusive": "supabase"`.
- Migrations: `20261201000100_platform_baseline`, `...0200_api_support`, `...0300_rls_and_exposure`, `...0400_access_token_hook`, `...0500_production_hardening`.
- Function `api` (folder `supabase/functions/api`), base path `/api`, `verify_jwt = false`; Hono 4.13.23 (JSR), jose 6.2.19, postgres.js 3.4.10 (`prepare: false`), Caddy 2.11.9.
- Token modes: `supabase` (issuer `http://127.0.0.1:54321/auth/v1`, audience `authenticated`, claims `roles` and `scope` from the hook, ES256 or RS256) and `oidc` (Keycloak `http://localhost:8180/realms/tasksteams`, audience `tasks-api`, `realm_access.roles`, RS256; Authentik in the example comments).
- Fixture users (Supabase mode): `alice@tasksteams.test` (admin), `bob@...`, `carol@...` (member), ids and fake passwords of the platform realm.
- Database role `tasks_app` (fake local password `tasks_app_local_only`); app setting `app.current_user_id`.
- Phase packs: `backend-supabase-phase-N-slug.zip`, N and slug as in the table above.

## Conventions
- Nothing in this capstone may be run by authors (user rule of 2026-12-01): no Docker, no Supabase CLI, no Deno, no `verify_labs.py` (not even `--static`), no `build_packs.py`. Expected output is derived from the code; unknown exact texts say "typical".
- Every chapter has the verbatim draft notice under the H1 and `verified: not yet run`; every code file of `code/` is shown in the lesson, except files shown in earlier chapters, copies of platform files (`schema.sql`, `seed.sql`, `conformance.py`) and files whose change is a few lines (shown as a changed region): all of those are listed in `skip_lesson_check`.
- Phase snapshots are byte-identical copies of the previous chapter's `code/` plus the new or changed files.
- Art: none (`assets: []`). Secrets: only `.env.example` files with fake values; `signing_keys.json` and `functions/.env` are generated and git-ignored.
- Links to the Supabase tutorials use the folder names `phase-1-first-project`, `phase-2-auth-and-security`, `phase-3-realtime-and-app` (101) and `phase-1-local-development-and-migrations`, `phase-2-rls-and-auth`, `phase-3-functions-realtime-and-ship` (201).

## Tier 1 sources (read 2026-12-01)
See [VERSIONS.md](VERSIONS.md) and TDD section 13. Main pages: Supabase CLI getting started and config, Edge Functions (routing, auth, secrets, connect to Postgres, limits), Auth (JWTs, signing keys, custom access token hook, third-party auth), backups; the CLI repository (config template, `kong.yml.ts`, `gen signing-key`); RFC 9457, 9110, 7396, 8725.

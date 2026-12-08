# State: Backend Supabase

Status words: `written (not run)` means the lesson and its source were written by reading; nothing was executed (user rule of 2026-12-01).

| Phase | Chapter | Lesson | Source pack | verify.json | Status |
|-------|---------|--------|-------------|-------------|--------|
| 1 project-and-schema | 01 The Supabase project, the baseline migration and the seed | `tutorials/phase-1-project-and-schema/01-project-and-schema.md` | `source/phase-1-project-and-schema/01-project-and-schema/` | yes | written (not run) |
| 2 auth-and-rls | 02 Auth, the token hook and row level security | `tutorials/phase-2-auth-and-rls/02-auth-and-rls.md` | `source/phase-2-auth-and-rls/02-auth-and-rls/` | yes | written (not run) |
| 3 api | 03 The API core | `tutorials/phase-3-api/03-api-core.md` | `source/phase-3-api/03-api-core/` | yes | written (not run) |
| 3 api | 04 The API resources | `tutorials/phase-3-api/04-api-resources.md` | `source/phase-3-api/04-api-resources/` | yes | written (not run) |
| 4 conformance-and-clients | 05 Conformance in two token modes and the client switch | `tutorials/phase-4-conformance-and-clients/05-conformance-and-clients.md` | `source/phase-4-conformance-and-clients/05-conformance-and-clients/` | yes | written (not run) |
| 5 production | 06 Production hardening | `tutorials/phase-5-production/06-production-hardening.md` | `source/phase-5-production/06-production-hardening/` | yes | written (not run) |
| docs | README, TDD, GLOSSARY, VERSIONS, _BRIEF, _STATE, CONTRACT-NOTES, five PACK-READMEs | repository | | | written (not run) |

Not done on purpose: `verify_labs.py` (also `--static`), `build_packs.py` (the author did not run it; the maintainer built `packs/backend-supabase.zip`), any Docker, Supabase CLI, Deno or script run. Before sharing with learners: `python scripts/verify_labs.py --static capstones/backend-supabase`, `python scripts/verify_labs.py capstones/backend-supabase`, `python scripts/build_packs.py backend-supabase`, then the first-run checklist below. Expect the static check to need small fixes: for chapters 03, 04 and 06 a few changed regions are shown instead of whole files (listed in `skip_lesson_check`), and the `expect_stdout` texts must appear in the lessons.

Phase snapshots: `code/` of chapter N is chapter N-1's `code/` copied unchanged plus the files new or changed in chapter N. The chapter 03 pack folder and the chapter 04 pack folder both live in phase 3. If you edit an early file, copy it forward again (Windows: `Copy-Item`, others `cp`) into every later `code/` folder.

## First-run checklist (a human, once, in this order)
1. **Chapter 01.** `supabase start` accepts every key of `config.toml` (no warning about an unknown key; `[local_smtp]`, `[realtime]`, `[storage]` and `[analytics]` with `enabled = false` are valid). The migrations 0100 and 0200 apply, the seed loads. `supabase test db` prints `Result: PASS` with 23 tests. Record the first-start time and the memory Docker uses in the TDD (non-functional requirements).
2. **Chapter 02.** `make_signing_key.py` writes a file the CLI accepts (an array with one ES256 key); `supabase start` then publishes a JWKS with one key at `/auth/v1/.well-known/jwks.json`; the hook URI `pg-functions://postgres/public/custom_access_token_hook` is accepted; `create_fixture_users.py` prints `created ...` three times (the admin API accepts `id`); `inspect_token.py --user bob` prints `all parity checks passed`; `supabase test db` has 39 tests passing; the Data API calls of the lesson answer 401 or 403 as described, and the `rpc/complete_task` call is refused.
3. **Chapter 03.** The function boots: no import error for `jsr:@hono/hono`, `npm:jose`, `npm:postgres@3.4.10`; `SUPABASE_JWKS` and `SUPABASE_DB_URL` exist inside the container (log their names, never their values, if unsure); `host.docker.internal:54321` works from the Caddy container; `curl http://127.0.0.1:8000/health` answers `{"status":"ok",...}`; `/v1/me` without a token is a 401 **problem+json** produced by the function, not by the gateway; `PUT /v1/me` is a 405 with `Allow: GET`; bob's `/v1/me` and `/v1/teams?limit=1` match the lesson.
4. **Chapter 04.** All 27 routes answer; the task list with `status=todo&status=blocked&sort=dueDate&limit=1` and its cursor crosses the null-due-date boundary without repeating a row; `complete` returns version 2, a repeat with the old `If-Match` is a 412; the audit log shows bob as the actor.
5. **Chapter 05.** `python scripts/conformance_supabase.py --identity-only` prints `3 passed, 0 failed`, the full run `18 passed, 0 failed`. Switch with `use_mode.py oidc` (Keycloak running from the platform folder): `POSTGRES_PORT=54322 python scripts/conformance.py` prints `18 passed, 0 failed`. A real browser sign-in with web-angular or web-react works against port 8000 (preflight and the response headers `ETag`, `Location`, `RateLimit-*` visible in the browser's network tab). `check_clients.py` prints `12 passed, 0 failed`.
6. **Chapter 06.** `supabase db reset` applies migration 0500 (the `pg_trgm` move and, where available, `select * from cron.job` lists two jobs); the three pgTAP files pass (41 tests); `prod_check.py --file .env.production.example` prints the seven lines of the lesson and exits with 1; the 429 loop gives 200, 200, 200, 429, 429. Hosting checklist on a throwaway project: `db push --remote`, role password, signing key state, hook enabled, secrets set, `functions deploy api`, health through the hosted URL, conformance with `BASE_URL`.
7. **Pairing.** One client capstone of your choice, in mode `oidc`, against this backend; note anything that needed a change (it should be nothing) in CONTRACT-NOTES.

## Risks and open questions (also in the TDD, section 12)
| Id | Risk | First check |
|----|------|-------------|
| R-1 | CLI 3.5.0 is a rewrite; the configuration keys were copied from the template on the `develop` branch, not from the tag | checklist 1 |
| R-2 | The CLI refuses to start when `signing_keys_path` points at a missing file (read in `status-values.ts`) and `make_signing_key.py` relies on `supabase gen signing-key --workdir <scratch>` printing the key on standard output | checklist 2 |
| R-3 | The key file format is an array of JWKs (derived from the CLI's `gen signing-key --append` code); a single object may be required instead | checklist 2 |
| R-4 | The hook URI form (underscores) and that the hook may be a `STABLE` plpgsql function owned by `postgres` | checklist 2 |
| R-5 | `SUPABASE_JWKS` is injected locally when signing keys are configured; otherwise the fallback fetches the JWKS from `SUPABASE_URL` inside the container | checklist 3 |
| R-6 | `SUPABASE_DB_URL` has the form `postgresql://user:password@host:port/db` and the host is reachable with another user; `tasks_app` may log in over the network (pg_hba) | checklist 3 |
| R-7 | `host.docker.internal` and `host-gateway` (Linux needs ports published on all interfaces and no firewall blocking the docker bridge) | checklist 3 |
| R-8 | Caddy: the `header` block with `>` prefixes, `uri prefix`, `header_down -...` and the matcher syntax; the image tag `caddy:2.11.9-alpine` was not looked up | checklist 3 |
| R-9 | The local gateway intercepts CORS preflights for functions itself, so the function's own 403 for a bad origin may not be seen locally | chapter 05 Step 6 |
| R-10 | postgres.js `unsafe` with parameters: parameter types are inferred by the server (`$1::timestamptz` casts are written where inference would fail); `bigint` and `date` handling (`to_char`, `Number`) | checklist 4 |
| R-11 | Hono details: `app.routes` for the 405 check, `c.res.headers` in `errorResponse`, status code literal types (`c.json(x, cond ? 201 : 200)`), `Object.hasOwn` | checklist 3 and 4 |
| R-12 | The conformance wrapper relies on the platform script reading `POSTGRES_PORT` at import time and on `api()` finding `token_for` by module-global name (the Authentik wrapper does the same) | checklist 5 |
| R-13 | `pg_cron` availability and `cron.schedule` signature in the local image; the `ALTER EXTENSION pg_trgm SET SCHEMA` on an extension installed in `public` by the baseline | checklist 6 |
| R-14 | Hosted facts used from memory and the docs, not verified by a hosted run: `db push --remote`, `config push`, the pooler user name `tasks_app.<ref>` and port 6543, the hook switch in the dashboard | checklist 6 |
| R-15 | The Edge Function CPU limit (2 s) with `jose` and postgres.js cold starts; no measurements exist | chapter 06 timing loop |
| R-16 | Keycloak or Authentik reached as `host.docker.internal:<port>` from the function (Authentik's `iss` has a trailing slash; its JWKS is under `.../jwks/`) | checklist 5 |
| R-17 | The Supabase tutorial track was deleted on 2026-12-08; the capstone links to the official docs instead | open the docs links once |

## Decisions
ADR-1 to ADR-15 in [TDD.md](TDD.md) section 4. The main ones: one Edge Function with Hono instead of PostgREST (ADR-1), direct SQL as `tasks_app` (ADR-2), a Caddy proxy for the base URL (ADR-3), two token modes so the clients stay unchanged (ADR-4), the baseline schema untouched (ADR-7), RLS read-only for the Data API plus a trusted API role (ADR-8).

## Next
- Run the checklist; fix the lesson text where output differs; replace "typical" with captured output.
- Ask the owners of the other capstones to read [CONTRACT-NOTES.md](CONTRACT-NOTES.md).
- Add this capstone to `capstones/README.md` (the "Planned" section still lists a Supabase backend; the pair table has no Supabase column), `docs/paths` and `CONTEXT.md` (outside this task's folder).
- Decide whether to ship `openapi.yaml` copies like the other backends do (this capstone points at the platform's file).

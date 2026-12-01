# Contract and capstone notes: gaps found while writing backend-supabase

Written on 2026-12-01 by reading files only. **No other capstone was edited**; every row is a suggestion for the owner of that capstone (or for a platform v1.1 consolidation, see platform TDD section 12.1).

## Platform (`capstones/platform`)
| # | Gap | Where | Effect on Supabase | Suggested change |
|---|-----|-------|--------------------|------------------|
| P-1 | The TDD says `aud` must contain `tasks-api` (section 7) | platform TDD, R-20 | Supabase Auth tokens always have `aud: authenticated` (not configurable per project for first-party sessions); this backend accepts the audience set in `TOKEN_AUDIENCE` | Say "the configured audience (`tasks-api` for Keycloak)" |
| P-2 | The contract describes scopes chosen by the client (`tasks:admin` optional) | TDD section 7, `openapi.yaml` `securitySchemes` | Supabase Auth has no scopes for first-party sessions; the hook derives `scope` from the role, so scope and role are not independent | Document "a provider that cannot issue scopes may derive them from the role" |
| P-3 | `scripts/conformance.py` identity checks, `token_for` and `PASSWORDS` are Keycloak specific; `carol` is missing | `conformance.py` | This capstone wraps the script like platform-authentik does; `POSTGRES_PORT` is read from the environment, which makes the Keycloak mode possible against the Supabase database | v1.1: one `IDP` switch or two small functions selected by an environment variable; add carol |
| P-4 | Seed users have fixed ids equal to the Keycloak `sub` (R-18) | `seed.sql`, TDD | Works with Supabase because the admin API accepts a custom `id`; users who sign up later get random ids and are created by `ensure_user` | State the rule as "a stable `sub` per fixture user, whatever the provider" (same as platform-authentik P-3) |
| P-5 | `schema.sql` creates the login role `tasks_app` with a fixed password and installs `pg_trgm` in `public` | `db/schema.sql` | On a managed Postgres the password must be replaced out of band and Supabase's advisor flags the extension; this capstone fixes both with later migrations and instructions | v1.1: create the role without a password (or from a variable) and `CREATE EXTENSION ... WITH SCHEMA extensions` where an `extensions` schema exists |
| P-6 | Unknown JSON fields: section 12.1 says 400, the RUBRIC says 422 | platform TDD 12.1, `RUBRIC.md` | This backend answers 422 with a pointer (as backend-go) | Decide one value in v1.1 |
| P-7 | Malformed path or query values: section 12.1 says 400, backend-go answers 404 for a bad path id | 12.1, backend-go TDD | This backend answers 400 | Decide one value in v1.1 |
| P-8 | "Idempotency key still running: 409" | `openapi.yaml`, TDD section 6 | With the key and the answer stored in one transaction, a concurrent request waits for the first and then replays | Allow "wait then replay" as an alternative, or require a short lock timeout and 409 |
| P-9 | The security scheme text and `servers` name only `http://localhost:8000` and the Keycloak realm | `openapi.yaml` | Hosted use needs a base URL with a path prefix (`https://<ref>.supabase.co/functions/v1/api`); generated clients must accept a path in the base URL | Add a second server entry and say that base URLs may carry a path prefix |
| P-10 | `RateLimit-*` headers are "on every response" including `/health` (12.1) | TDD | Counted against the budget; a health probe from a load balancer can use up an anonymous bucket | Exempt `/health` in v1.1 |
| P-11 | The IETF draft header names | TDD section 6 | none | none |

## Backends and clients
| # | Gap | Where | Effect | Suggested change |
|---|-----|-------|--------|------------------|
| B-1 | The mobile capstones say they target the ASP.NET, Python and Go backends | mobile READMEs and TDDs | This backend should work with them (same contract) but is not part of their lessons | Mention the Supabase backend as "contract-compatible, not taught" |
| C-1 | Every client hard-wires the Keycloak or Authentik PKCE sign-in | client TDDs | None of them can sign in with Supabase Auth, so the function must run in mode `oidc` for them | If a Supabase sign-in is wanted, add an optional "auth provider" chapter to one client (a stretch exercise here) |
| C-2 | Generated API clients and base URLs with a path (`/functions/v1/api`) | web and mobile clients | Needs a one-time test; a custom domain avoids it | Test once and note the result |
| D-1 | The desktop clients read the issuer and client id from environment variables with different names (C and C++) | `set-env.*` | `clients/desktop/set-env.*` here sets both sets | none |

## Supabase facts that surprised the author (read 2026-12-01, not run)
| # | Fact | Source | Consequence in this capstone |
|---|------|--------|------------------------------|
| S-1 | Supabase CLI 3.x is a rewrite; `supabase init` creates `config.jsonc`; `supabase config convert --to toml` switches | CLI docs | the pack ships `config.toml` and tells the learner not to run `init` |
| S-2 | The default local signing keys are HS256; a JWKS endpoint has no keys unless `auth.signing_keys_path` is set | `local-jwt.ts`, JWT docs | chapter 02 creates an ES256 key; `conformance_supabase.py` checks for it |
| S-3 | New tables in `public` are not exposed to the Data API roles unless `auto_expose_new_tables = true` (deprecated, removed 2026-10-30) | config template | still revoke explicitly in migration 0300 (hosted projects and old defaults differ) |
| S-4 | Custom OIDC third-party auth needs an https issuer and is not available in the CLI | third-party docs | the function verifies external tokens itself (mode `oidc`) |
| S-5 | The local gateway adds a CORS plugin to function routes (`Access-Control-Allow-Origin: *`) | `kong.yml.ts` | the proxy strips and replaces it; the function's CORS covers hosted use |
| S-6 | `db push`, `db dump` and similar commands take `--remote` for the linked project in CLI 3 (`--linked` in CLI 2) | CLI reference text for `link` | lesson 06 uses `--remote` and says to confirm with `--help` |
| S-7 | Backups do not contain custom role passwords | backups docs | `tasks_app` password must be reset after a restore |
| S-8 | Secret names must not start with `SUPABASE_`; `SUPABASE_JWKS`, `SUPABASE_DB_URL`, `SUPABASE_URL` are injected | secrets docs | `config.ts` uses `TASKS_APP_*`, `TOKEN_*`, `JWKS_URL` |
| S-9 | The Edge Function CPU limit is 2 s per worker | limits docs | rules stay in SQL; measure in chapter 06 |

## Documents outside the capstone (not edited)
- `capstones/README.md`: the pair table has no Supabase column and the "Planned" section still lists a Supabase backend.
- `capstones/RUBRIC.md`: rows say "Keycloak JWKS", "port 5432", `tasks_app`; the same rows apply here with the Supabase ports and mode `oidc`; add a note for Supabase if wanted.
- `docs/paths/backend.md`, `docs/START-HERE.md`, `CONTEXT.md`, `docs/CURRICULUM.md`: do not list this capstone yet.
- `tutorials/supabase/...`: written in parallel; this capstone links to `01-what-is-supabase-and-your-first-project`, the folder `phase-2-auth-and-security`, and the 201 lessons 01, 02, 03, 04, 05, 06, 07, 09 and 10 by the folder names given in the task. Open each link once when both sets exist.

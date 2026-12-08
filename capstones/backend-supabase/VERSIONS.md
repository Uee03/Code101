# Versions: Backend Supabase

Sources read on **2026-12-01**; the CLI release, the config template at tag `v3.5.0` and the Caddy image tag were re-checked on **2026-12-08**. Install commands for every tool are in the [README](README.md#what-to-install).

| Item | Version or value | Source |
|------|------------------|--------|
| Supabase CLI | 3.5.0 (published 2026-12-01 17:05 UTC) | https://github.com/supabase/cli/releases/latest (GitHub API `releases/latest`, tag `v3.5.0`); the Scoop bucket https://github.com/supabase/scoop-bucket also lists 3.5.0 |
| CLI configuration keys | every key of `config.toml` exists in the template `apps/cli/src/shared/init/testdata/templates/config.toml` at the tag `v3.5.0`; `supabase init` creates `config.jsonc` since CLI 3.4.0, `supabase config convert --to toml` switches, `supabase config validate` needs CLI 3.2.0 | https://github.com/supabase/cli (tag `v3.5.0`), https://supabase.com/docs/guides/local-development/cli/config, https://supabase.com/docs/guides/local-development/cli/config-formats |
| CLI facts used | default local keys are HS256 (`local-jwt.ts`); `auth.signing_keys_path` switches to ES256 or RS256; `gen signing-key` prints a key (ES256 default); `status -o env` prints `API_URL`, `REST_URL`, `GRAPHQL_URL`, `FUNCTIONS_URL`, `DB_URL`, `STUDIO_URL`, `MCP_URL`, `PUBLISHABLE_KEY`, `SECRET_KEY`, `JWT_SECRET`, `ANON_KEY`, `SERVICE_ROLE_KEY` (`status-values.ts`; groups of switched-off services are not shown by `status`); the local gateway adds a CORS plugin to functions (`kong.yml.ts`); `db`/`link` flags use `--remote` | files under `apps/cli/src` at the tag `v3.5.0` |
| Local database | PostgreSQL 17 (`[db] major_version = 17`; the template default is 17) | the same template |
| Local ports | API 54321, database 54322, shadow database 54320, Studio 54323 (Mailpit 54324, analytics 54327, pooler 54329 not used) | the template and https://supabase.com/docs/guides/local-development/cli/getting-started |
| Edge Runtime | Deno 2 (`[edge_runtime] deno_version = 2`), policy `per_worker` | the template |
| Default function variables | `SUPABASE_URL`, `SUPABASE_DB_URL`, `SUPABASE_PUBLISHABLE_KEYS`, `SUPABASE_SECRET_KEYS`, `SUPABASE_JWKS` (and the legacy `SUPABASE_ANON_KEY`, `SUPABASE_SERVICE_ROLE_KEY`); secret names must not start with `SUPABASE_` | https://supabase.com/docs/guides/functions/secrets |
| Local function secrets file | `supabase/functions/.env`, loaded on `supabase start` | the same page |
| Hono | 4.13.23 from JSR (`jsr:@hono/hono@^4.13.23`); GitHub release `v4.13.23` | https://jsr.io/@hono/hono, https://github.com/honojs/hono/releases |
| jose | 6.2.19 (`npm:jose@^6.2.19`) | https://registry.npmjs.org/jose/latest |
| postgres.js | 3.4.10 pinned (`npm:postgres@3.4.10`); 4.2.0 was published 2026-11-29 and is **not** used | https://registry.npmjs.org/postgres |
| `@supabase/supabase-js` | 2.120.0 (not used by the function; named for client authors) | https://registry.npmjs.org/@supabase/supabase-js/latest |
| Deno CLI | 2.9.8 (only for the two exercises; the Edge Runtime brings its own Deno 2) | https://github.com/denoland/deno/releases |
| Caddy | 2.11.9 (`caddy:2.11.9-alpine`; the tag exists on Docker Hub, checked 2026-12-08) | https://github.com/caddyserver/caddy/releases (published 2026-11-05) |
| Supabase Auth (GoTrue) | release 2.199.0 on GitHub; the admin `POST /admin/users` accepts `id`, `password`, `email_confirm`, `user_metadata`, `app_metadata` | https://github.com/supabase/auth (`internal/api/admin.go`) |
| JWT, signing keys, JWKS | JWKS at `/auth/v1/.well-known/jwks.json`, cached by the platform edge for 10 minutes; use a JWT library; wait at least 20 minutes before revoking a key | https://supabase.com/docs/guides/auth/jwts, https://supabase.com/docs/guides/auth/signing-keys |
| Custom access token hook | signature `event jsonb returns jsonb`; grant to `supabase_auth_admin`, revoke from `authenticated`, `anon`, `public` | https://supabase.com/docs/guides/auth/auth-hooks/custom-access-token-hook |
| Third-party auth | Clerk, Firebase Auth, Auth0, AWS Cognito, WorkOS and custom OIDC; custom OIDC needs an https issuer, asymmetric keys with `kid`, a `role` claim, and is **not** available in the CLI | https://supabase.com/docs/guides/auth/third-party/overview, https://supabase.com/docs/guides/auth/third-party/custom-oidc |
| Edge Function limits (hosted) | memory 256 MB; CPU time 2 s per worker; wall clock 150 s free, 400 s paid; request idle timeout 150 s; bundle 20 MB (CLI) or 5 MB; 100 secrets of up to 48 KiB | https://supabase.com/docs/guides/functions/limits |
| Backups | daily on paid plans (7, 14, 30 days), PITR add-on, custom role passwords are not stored | https://supabase.com/docs/guides/platform/backups |
| PostgreSQL features used | RLS, `SECURITY DEFINER`, `ALTER EXTENSION ... SET SCHEMA`, `pg_cron`, `UNLOGGED` tables | https://www.postgresql.org/docs/17/ |
| pgTAP | installed by the tests with `create extension pgtap with schema extensions` (version of the local image) | https://pgtap.org |
| Docker | any current Docker Desktop or Engine with Compose v2 (the platform runs used Docker 29.9.3 and Compose 5.7.0 on 2026-11-23) | platform TDD |
| Python for the scripts | 3.10 or newer, standard library only | platform TDD |
| Keycloak (mode `oidc`) | 26.8.2, from the platform capstone | platform TDD |
| Contract | the platform `openapi.yaml` 3.1.1, 27 operations, 33 schemas (not copied here) | platform TDD |

Pinned versions must be identical in `deno.json`, `docker-compose.yml`, the lessons, the TDD and the READMEs. When you upgrade, change all of them together and read the release notes first. The CLI 3 line is new (a rewrite in TypeScript); when something in a lesson does not match the CLI's behaviour, trust the CLI's output and the current [config reference](https://supabase.com/docs/guides/local-development/cli/config).

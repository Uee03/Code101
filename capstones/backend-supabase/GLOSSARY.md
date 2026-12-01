# Glossary: Backend Supabase

| Term | Meaning |
|------|---------|
| anon, authenticated | The two Postgres roles the Data API switches to: `anon` for a request without a user token, `authenticated` for a signed-in user. Which one is chosen comes from the token's `role` claim |
| app_roles | The table that holds each user's global role (`admin` or `member`); the token hook reads it |
| audit trigger | The platform's trigger that writes an `audit_log` row for every change; it reads the acting user from the setting `app.current_user_id` |
| base URL | The address clients put before every path: `http://localhost:8000` locally, `https://<ref>.supabase.co/functions/v1/api` hosted |
| Caddy | A small web server used as the local proxy; one Caddyfile maps `/v1/...` to the function and sets the CORS allow-list |
| claim | One statement inside a token, such as `sub` or `roles` |
| config.toml | The file `supabase/config.toml` that configures the local stack (ports, Auth, functions). CLI 3 creates `config.jsonc` by default; this capstone ships TOML because it allows comments |
| CORS, preflight | The browser rule for calls between origins; before a "non-simple" call the browser sends an `OPTIONS` request (the preflight) asking what is allowed |
| cursor | An opaque text that marks where the last page ended; here base64url JSON of the sort key and the id |
| custom access token hook | A Postgres function that Supabase Auth calls before it signs a token, so you can add claims (here `roles` and `scope`) |
| Data API | PostgREST: the REST interface Supabase generates from your tables. Always on; here read only for signed-in users |
| Deno | The JavaScript and TypeScript runtime of Edge Functions (version 2 in this capstone) |
| Edge Function | A small server-side program that Supabase runs close to the user; here the whole API |
| Edge Runtime | The container (locally) or service (hosted) that runs Edge Functions |
| ES256 | The signature algorithm of the local signing key: ECDSA on curve P-256 with SHA-256; verified with a public key |
| ETag | A strong validator in a response header; here the quoted `version` of the resource, for example `"3"` |
| gateway | The single entrance of the local stack on port 54321 (Kong): it routes `/auth/v1`, `/rest/v1`, `/functions/v1` to the right service |
| Hono | A small web framework for JavaScript runtimes; routes, middleware and `Context` |
| HSTS | `Strict-Transport-Security`: tells browsers to use https only for a period |
| idempotency key | A client-chosen value that makes a create safe to retry; the same key and body replays the first answer |
| If-Match | A request header carrying the `ETag` the client read; a mismatch is a 412 |
| JWKS | JSON Web Key Set: the public keys that verify token signatures, served at `/auth/v1/.well-known/jwks.json` |
| jose | The JavaScript library that verifies JWTs and handles key sets |
| keyset pagination | Paging by "rows after this key" instead of "skip N rows"; stable when rows are inserted |
| middleware | Code that wraps every request and can run before and after the route handler |
| migration | A numbered SQL file applied once and in order; shared migrations are never edited |
| pg_cron | A Postgres extension that runs SQL on a schedule |
| pgTAP | A test framework written in SQL; `supabase test db` runs it |
| PostgREST | The server behind the Data API |
| postgres.js | The JavaScript Postgres driver used by the function |
| private schema | A schema (`private`) that the Data API does not expose; it holds the RLS helper functions |
| problem details | RFC 9457: the standard JSON shape of an HTTP error (`type`, `title`, `status`, `detail`, `instance`) |
| publishable key | A public Supabase API key (`sb_publishable_...`) that identifies the project; safe in a browser only when RLS is on |
| rate limit | A cap on requests per time window; here a fixed 60 second window kept in Postgres |
| RLS | Row level security: policies that decide which rows a role may see or change |
| secret key, service role key | Powerful Supabase keys that bypass RLS. Never in a client, a repository or the function; one script uses them locally |
| SECURITY DEFINER | A function that runs with its owner's rights instead of the caller's |
| seed | Demo data loaded after the migrations on `supabase start` and `db reset`; never part of production |
| signing key | The private key Supabase Auth signs tokens with (`supabase/signing_keys.json` locally) |
| SQLSTATE | The five-character error code of Postgres; the platform adds `TS404`, `TS409`, `TS412` and `TS422` |
| Supabase Auth | Supabase's user service (GoTrue): sign-in, tokens, admin API |
| Supavisor | The hosted connection pooler; port 6543 is the transaction mode |
| tasks_app | The limited database role the API connects as |
| token mode | The function's `AUTH_MODE`: `supabase` (tokens from Supabase Auth) or `oidc` (Keycloak or Authentik) |
| verify_jwt | A per-function setting; when true the platform rejects requests without a valid user token before your code runs. Off here, because the function verifies tokens itself |

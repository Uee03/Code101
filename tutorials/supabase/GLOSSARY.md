# Supabase glossary

First-lesson ids read `<level>.<lesson>` (for example `101.02` is Supabase 101, lesson 02).

| Term | First lesson | Meaning |
|---|---|---|
| Supabase | 101.01 | A hosted or local platform that wraps a Postgres database with Auth, Storage, Realtime and Edge Functions behind one web address |
| Postgres | 101.01 | The open source relational database underneath every Supabase project |
| API | 101.01 | A set of web addresses a program can call |
| CLI | 101.01 | The command line tool (`supabase`) that runs the local stack and manages migrations and functions |
| Container / image | 101.01 | A container is an isolated program package Docker runs; an image is the recipe it starts from |
| Project URL | 101.01 | The one address of your project (`http://127.0.0.1:54321` locally) |
| Gateway | 101.01 | The front door that checks the `apikey` header and routes to Auth, Data API, Storage, Realtime or Functions |
| Publishable key | 101.01 | The public key that names your project; safe in a browser because the database rules limit it (older name: anon key) |
| Secret key | 101.01 | The key that skips every policy; servers and local scripts only (older name: service_role key) |
| Environment variable / .env file | 101.01 | A named value a program reads from its surroundings; a text file listing such values, kept out of Git |
| Studio | 101.01 | The dashboard of a Supabase project (port 54323 locally) |
| SQL | 101.02 | The language used to talk to a database |
| Schema | 101.02 | A folder of tables inside a database; tables in `public` are published through the API |
| Primary key | 101.02 | A column whose value identifies one row and is unique |
| Check constraint | 101.02 | A rule the database enforces on every row (for example `minutes > 0`) |
| Row Level Security (RLS) | 101.02 | A table setting that hides rows from a role until a policy allows them |
| Role (`anon`, `authenticated`) | 101.02 | A database identity: `anon` is a visitor, `authenticated` a signed-in user |
| Grant | 101.02 | Permission for a role to use a table or function at all |
| Policy | 101.02 | A rule attached to a table that picks which rows a role may see or change |
| Data API (PostgREST) | 101.03 | The service that turns every table in `public` into web addresses |
| REST | 101.03 | API style where the address names the thing and the HTTP verb names the action |
| supabase-js | 101.03 | The JavaScript client library for a Supabase project |
| Session | 101.04 | "This user is signed in on this device": an access token plus a refresh token |
| Access token / refresh token | 101.04 | A short-lived wristband (JWT) sent with every request; a longer-lived voucher that gets a new one |
| JWT | 101.04 | JSON Web Token: `header.payload.signature`, signed so it cannot be forged, readable by anyone who holds it |
| `auth.users` | 101.04 | The table of users, owned by the Auth service; never edit it directly |
| `using` / `with check` | 101.05 | The policy test for existing rows / for the new row being written |
| `auth.uid()` | 101.05 | Function returning the id of the signed-in user (the `sub` claim) |
| Bucket / object | 101.06 | One storage room / one file in it |
| MIME type | 101.06 | The official name of a file kind, such as `image/png` |
| Signed URL | 101.06 | A link with a short-lived permission built in |
| Realtime | 101.07 | Pushing changes and messages to clients over a WebSocket |
| Publication | 101.07 | A named list of tables whose changes Postgres announces (`supabase_realtime`) |
| Channel / WebSocket | 101.07 | A named connection over a web connection that stays open |
| Migration | 101.08 | A timestamped SQL file that changes the database; the history can be replayed |
| Vite | 101.08 | The development server and bundler used for the browser apps |
| Event delegation | 101.08 | One listener on a parent element handles events of its children |
| Cross-site scripting | 101.08 | Running attacker text as HTML; avoided by `textContent` |
| Forward-only | 201.02 | Migrations are only ever added, never edited once applied |
| Seed | 201.02 | Development data that runs after migrations on every `db reset` |
| Shadow database | 201.02 | A scratch database built from the migration files so `db diff` can compare |
| Branching | 201.02 | A platform feature giving each Git branch its own preview database |
| Function / trigger | 201.03 | Named code stored in the database / code run automatically on a table event |
| RPC | 201.03 | A database function called through the API (`POST /rest/v1/rpc/<name>`) |
| `security definer` / `security invoker` | 201.03 | Run a function with the owner's / the caller's privileges |
| `search_path` | 201.03 | The schemas Postgres searches for unqualified names; set to empty in definer functions |
| Private schema | 201.04 | A schema that is not in `[api] schemas`, so the API cannot reach it |
| Helper function | 201.04 | A small `security definer` function a policy calls (`private.is_team_member`) |
| initPlan | 201.04 | Postgres evaluates `(select auth.uid())` once per statement instead of once per row |
| Column-level grant | 201.04 | A grant that lists the columns a role may update |
| Multi-tenant | 201.04 | One deployment serving many separate customers whose data must stay apart |
| pgTAP / TAP | 201.05 | A unit test framework in SQL / the plain-text `ok` and `not ok` test protocol |
| Fixture | 201.05 | Test data created inside the test's transaction |
| Claim | 201.06 | One field in a JWT payload (`sub`, `role`, `exp` ...) |
| `app_metadata` / `user_metadata` | 201.06 | User data only the server can change / data the user can edit; never authorize on the second |
| Custom Access Token Hook | 201.06 | A function Auth calls before issuing a token so you can change its claims |
| JWKS | 201.06 | A published set of public keys used to verify asymmetric JWTs |
| Edge Function | 201.07 | TypeScript running on Deno, close to your project, called over HTTP |
| Deno | 201.07 | A secure runtime for JavaScript and TypeScript used by Edge Functions |
| `verify_jwt` | 201.07 | The platform check that a request carries a valid JWT before the function runs |
| CORS / preflight | 201.07 | Browser rules for cross-origin calls; the `OPTIONS` request that asks permission first |
| HMAC | 201.07 | A keyed fingerprint of a message; proves who sent it and that it was not changed |
| Broadcast / Presence | 201.08 | Short client-to-client messages through a channel / the shared state of who is connected |
| Private channel | 201.08 | A Realtime channel checked against policies on `realtime.messages` |
| Guard test | 201.09 | A test that fails when a project rule (such as "every table has RLS") is broken |
| Default privileges | 201.09 | The grants new objects receive automatically; `alter default privileges` changes them |
| Advisor | 201.09 | A Supabase check that lists security and performance findings |

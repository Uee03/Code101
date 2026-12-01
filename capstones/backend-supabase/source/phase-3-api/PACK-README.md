# Backend Supabase, phase 3: API

The contract as one Edge Function (`supabase/functions/api`, Hono on Deno) behind a Caddy proxy that gives the contract's base URL `http://localhost:8000`. Chapter 03 builds the core (configuration, token verification, problem details, middleware, health, `me`, users, teams, members, idempotent creates); chapter 04 adds projects, tasks, comments and the audit log, completing all 27 operations. This phase pack holds the whole project at the end of chapter 04 (chapter 03's folder holds the project at the end of chapter 03). Status: **written (not run)**.

| Folder | Chapter | Outcome |
|--------|---------|---------|
| `03-api-core` | The API core: Hono, tokens, problem details, teams | `curl http://127.0.0.1:8000/health` answers `{"status":"ok",...}`; no token gives a 401 problem |
| `04-api-resources` | Projects, tasks, comments and the audit log | all 27 operations answer; `complete` and `reassign` call the platform's stored functions |

## Prerequisites and extraction
- Docker, Supabase CLI 3.5.0, Python 3.10+. Deno 2 only for the two small exercises.
- Extract the zip and open `04-api-resources/code` (or `03-api-core/code`).

## Run (expected, not yet run)
**Terminal (folder `04-api-resources/code`)**
```bash
python scripts/make_signing_key.py
python scripts/use_mode.py supabase
supabase start
python scripts/create_fixture_users.py
docker compose -p tasksteams-supabase up -d --wait
curl http://127.0.0.1:8000/health
```
Clean up:
```bash
docker compose -p tasksteams-supabase down -v --remove-orphans
supabase stop --no-backup
```
The 18 conformance checks come in phase 4.

## Exercises
- `03-api-core/exercise/starter/etag.ts`: the ETag and `If-Match` rules (`deno run etag.ts`).
- `04-api-resources/exercise/starter/keyset.ts`: the keyset condition for the `dueDate` sort (`deno run keyset.ts`).

## For maintainers
Both `verify.json` files need `docker`, `supabase`, `python`, `deno` and `curl`, take the lock `supabase`, start the stack, create the users, start the proxy under `docker compose -p {project}`, check health, 401 and 405, run the exercise solution and clean up (`docker compose down -v --remove-orphans`, `supabase stop --no-backup`). The function is not unit tested on purpose (no tests for the clients; the conformance script of phase 4 is the API test).

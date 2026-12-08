# Backend Supabase, phase 3: API

The contract as one Edge Function (`supabase/functions/api`, Hono on Deno) behind a Caddy proxy that gives the contract's base URL `http://localhost:8000`. Chapter 03 builds the core (configuration, token verification, problem details, middleware, health, `me`, users, teams, members, idempotent creates); chapter 04 adds projects, tasks, comments and the audit log, completing all 27 operations. This phase pack holds the whole project at the end of chapter 04 (chapter 03's folder holds the project at the end of chapter 03).

| Folder | Chapter | Outcome |
|--------|---------|---------|
| `03-api-core` | The API core: Hono, tokens, problem details, teams | `curl.exe http://127.0.0.1:8000/health` (macOS and Linux: `curl`) answers `{"status":"ok",...}`; no token gives a 401 problem |
| `04-api-resources` | Projects, tasks, comments and the audit log | all 27 operations answer; `complete` and `reassign` call the platform's stored functions |

## Prerequisites and extraction
- Install Docker, Supabase CLI 3.5.0 and Python 3.10+ (install commands: the capstone README, "What to install"). Deno 2 only for the two small exercises.
- Extract `packs/backend-supabase.zip` (this pack is the folder `backend-supabase/phase-3-api/` inside it) and open `04-api-resources/code` (or `03-api-core/code`).

## Run
**Terminal (folder `04-api-resources/code`; Windows: `py` instead of `python` if needed; macOS and Linux: `curl` instead of `curl.exe`)**
```bash
python scripts/make_signing_key.py
python scripts/use_mode.py supabase
supabase start
python scripts/create_fixture_users.py
docker compose -p tasksteams-supabase up -d --wait
curl.exe http://127.0.0.1:8000/health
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

# Backend Supabase, phase 4: Conformance and clients

The platform's conformance script (unchanged copy), its Supabase Auth token mode `conformance_supabase.py` (the 14 API checks unchanged), the client presets in `clients/` and `check_clients.py`. With tokens from Keycloak or Authentik the platform script itself is used with `POSTGRES_PORT=54322`. The pack holds the whole project at the end of this phase.

| Folder | Chapter | Outcome |
|--------|---------|---------|
| `05-conformance-and-clients` | Conformance in two token modes and the client switch | `18 passed, 0 failed` in both modes; `check_clients.py` prints `12 passed, 0 failed` |

## Prerequisites and extraction
- Install Docker, Supabase CLI 3.5.0 and Python 3.10+ (install commands: the capstone README, "What to install"). For the Keycloak mode also the platform capstone from your clone (chapter 05, Step 4).
- Extract `packs/backend-supabase.zip` (this pack is the folder `backend-supabase/phase-4-conformance-and-clients/` inside it) and open `05-conformance-and-clients/code`.

## Run
**Terminal (folder `05-conformance-and-clients/code`; Windows: `py` instead of `python` if needed)**
```bash
python scripts/make_signing_key.py
python scripts/use_mode.py supabase
supabase start
python scripts/create_fixture_users.py
docker compose -p tasksteams-supabase up -d --wait
python scripts/conformance_supabase.py
python scripts/check_clients.py
```
Keycloak mode: start Keycloak from the platform folder, then `python scripts/use_mode.py oidc`, `supabase stop`, `supabase start` and `POSTGRES_PORT=54322 python scripts/conformance.py` (PowerShell: `$env:POSTGRES_PORT = "54322"`). Clean up:
```bash
docker compose -p tasksteams-supabase down -v --remove-orphans
supabase stop --no-backup
```

## Exercise
`exercise/starter/cors_rule.py`: the CORS allow-list rule as two functions.

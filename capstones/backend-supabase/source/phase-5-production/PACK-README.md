# Backend Supabase, phase 5: Production

The hardening migration (extension schema, `pg_cron` clean-up), a third pgTAP file, HSTS for https deployments, `.env.production.example` and the pre-deployment gate `prod_check.py`. The lesson also holds the hosting checklist, the platform limits and the backup plan. The pack holds the whole project, the finished capstone.

| Folder | Chapter | Outcome |
|--------|---------|---------|
| `06-production-hardening` | Production hardening: secrets, hosting, limits and backups | `prod_check.py` fails the template on purpose (`3 passed, 4 failed`) and passes a filled file (`7 passed, 0 failed`); the 18 checks still pass |

## Prerequisites and extraction
- Install Docker, Supabase CLI 3.5.0 and Python 3.10+ (install commands: the capstone README, "What to install"). A Supabase account is only needed for the hosting checklist.
- Extract `packs/backend-supabase.zip` (this pack is the folder `backend-supabase/phase-5-production/` inside it) and open `06-production-hardening/code`.

## Run
**Terminal (folder `06-production-hardening/code`; Windows: `py` instead of `python` if needed)**
```bash
python scripts/prod_check.py --file .env.production.example
python scripts/make_signing_key.py
python scripts/use_mode.py supabase
supabase start
supabase test db
python scripts/create_fixture_users.py
docker compose -p tasksteams-supabase up -d --wait
python scripts/conformance_supabase.py
```
(The first command exits with code 1 on purpose.) Clean up:
```bash
docker compose -p tasksteams-supabase down -v --remove-orphans
supabase stop --no-backup
```

## Exercise
`exercise/starter/cors_problems.py`: the production rule for `CORS_ORIGINS` as a function that lists the problems.

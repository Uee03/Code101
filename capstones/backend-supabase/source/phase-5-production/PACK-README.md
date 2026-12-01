# Backend Supabase, phase 5: Production

The hardening migration (extension schema, `pg_cron` clean-up), a third pgTAP file, HSTS for https deployments, `.env.production.example` and the pre-deployment gate `prod_check.py`. The lesson also holds the hosting checklist, the platform limits and the backup plan. The pack holds the whole project, the finished capstone. Status: **written (not run)**.

| Folder | Chapter | Outcome |
|--------|---------|---------|
| `06-production-hardening` | Production hardening: secrets, hosting, limits and backups | `prod_check.py` fails the template on purpose (`3 passed, 4 failed`) and passes a filled file (`7 passed, 0 failed`); the 18 checks still pass |

## Prerequisites and extraction
- Docker, Supabase CLI 3.5.0, Python 3.10+. A Supabase account is only needed for the hosting checklist.
- Extract the zip and open `06-production-hardening/code`.

## Run (expected, not yet run)
**Terminal (folder `06-production-hardening/code`)**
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

## For maintainers
`verify.json` expects exit code 1 and the exact seven lines from `prod_check.py` on the template, runs the three pgTAP files and the 18 conformance checks, and cleans up. Lock `supabase`. The hosting checklist is **not** automated: it needs a hosted project and secrets.

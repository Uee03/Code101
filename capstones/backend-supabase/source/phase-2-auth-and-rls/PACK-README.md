# Backend Supabase, phase 2: Auth and RLS

Supabase Auth with an ES256 signing key and closed sign-up, the custom access token hook (`roles`, `scope`), row level security on every table, the exposure rules for the Data API, the fixture users alice, bob and carol, a token inspector and an RLS matrix in pgTAP. The pack holds the whole project at the end of this phase.

| Folder | Chapter | Outcome |
|--------|---------|---------|
| `02-auth-and-rls` | Auth, the token hook and row level security | `inspect_token.py --user bob` prints `all parity checks passed`; `supabase test db` passes two files |

## Prerequisites and extraction
- Install Docker, Supabase CLI 3.5.0 and Python 3.10+ (install commands: the capstone README, "What to install").
- Extract `packs/backend-supabase.zip` (this pack is the folder `backend-supabase/phase-2-auth-and-rls/` inside it) and open `02-auth-and-rls/code`.

## Run
**Terminal (folder `02-auth-and-rls/code`; Windows: `py` instead of `python` if needed)**
```bash
python scripts/make_signing_key.py
supabase start
python scripts/create_fixture_users.py
supabase test db
python scripts/inspect_token.py --user bob
```
(`supabase/signing_keys.json` must exist before `supabase start`; the first script creates it. After `supabase db reset`, run `create_fixture_users.py` again.) Clean up:
```bash
supabase stop --no-backup
```

## Exercise
`exercise/starter`: mirror the RLS policy `private.can_see_team` in Python (`rls_matrix.py`).

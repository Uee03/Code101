# Backend Supabase, phase 2: Auth and RLS

Supabase Auth with an ES256 signing key and closed sign-up, the custom access token hook (`roles`, `scope`), row level security on every table, the exposure rules for the Data API, the fixture users alice, bob and carol, a token inspector and an RLS matrix in pgTAP. The pack holds the whole project at the end of this phase. Status: **written (not run)**.

| Folder | Chapter | Outcome |
|--------|---------|---------|
| `02-auth-and-rls` | Auth, the token hook and row level security | `inspect_token.py --user bob` prints `all parity checks passed`; `supabase test db` passes two files |

## Prerequisites and extraction
- Docker, Supabase CLI 3.5.0, Python 3.10+.
- Extract the zip and open `02-auth-and-rls/code`.

## Run (expected, not yet run)
**Terminal (folder `02-auth-and-rls/code`)**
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

## For maintainers
`verify.json` generates the key with `make_signing_key.py`, starts the stack, runs the pgTAP tests, creates the users, inspects bob's token and runs the exercise solution; `cleanup` always runs `supabase stop --no-backup`. Lock name `supabase`. Files copied unchanged from phase 1 are in `skip_lesson_check`. `supabase/signing_keys.json` is generated, git-ignored and never part of the pack.

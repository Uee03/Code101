# Backend Supabase, phase 1: Project and schema

The Supabase project as code: `supabase/config.toml` (ports 54321, 54322, 54323; Auth is configured in phase 2; Realtime, Storage and Analytics are switched off), the platform's `schema.sql` as the unchanged migration 0100, the API support migration 0200 (rate limits, `ensure_user`), the platform seed and the first pgTAP test.

| Folder | Chapter | Outcome |
|--------|---------|---------|
| `01-project-and-schema` | The Supabase project, the baseline migration and the seed | `supabase start` works, `supabase test db` prints `Result: PASS` |

## Prerequisites and extraction
- Install Docker (Linux containers), the Supabase CLI 3.5.0 and Python 3.10+ (install commands: the capstone README, "What to install"). Ports 54320 to 54323 free.
- Extract `packs/backend-supabase.zip` once (Windows: right-click, Extract All, or `Expand-Archive`; macOS: double-click; Linux: `unzip backend-supabase.zip`). This pack is the folder `backend-supabase/phase-1-project-and-schema/` inside it (or the same folder in the repository). Open `01-project-and-schema/code`.

## Run
**Terminal (folder `01-project-and-schema/code`)**
```bash
supabase start
supabase test db
```
Clean up (also deletes the data volume):
```bash
supabase stop --no-backup
```

## Exercise
`exercise/starter`: write the migration-name checker `migration_order.py` (`python migration_order.py`).

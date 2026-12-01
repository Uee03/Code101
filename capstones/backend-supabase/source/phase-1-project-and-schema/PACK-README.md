# Backend Supabase, phase 1: Project and schema

The Supabase project as code: `supabase/config.toml` (ports 54321, 54322, 54323; Auth, Realtime, Storage and Analytics handled in later phases or switched off), the platform's `schema.sql` as the unchanged migration 0100, the API support migration 0200 (rate limits, `ensure_user`), the platform seed and the first pgTAP test. Status: **written (not run)**; nothing in this pack has been executed.

| Folder | Chapter | Outcome |
|--------|---------|---------|
| `01-project-and-schema` | The Supabase project, the baseline migration and the seed | `supabase start` works, `supabase test db` prints `Result: PASS` (to be confirmed by a first run) |

## Prerequisites and extraction
- Docker (Linux containers) and the Supabase CLI 3.5.0; Python 3.10+ for the exercise. Ports 54320 to 54323 free.
- Extract the zip and open `01-project-and-schema/code`.

## Run (expected, not yet run)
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

## For maintainers
`verify.json` needs `docker`, `supabase` and `python`, takes the exclusive lock `supabase` (all chapters of this capstone use it, because they share ports 54321 to 54323), starts the stack, runs `supabase test db` and the exercise solution, and always runs `supabase stop --no-backup`. `supabase/migrations/20261201000100_platform_baseline.sql` and `supabase/seed.sql` are copies of the platform files and are listed in `skip_lesson_check`.

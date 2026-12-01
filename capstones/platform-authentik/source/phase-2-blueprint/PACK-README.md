# Platform identity with Authentik, phase 2: Blueprint

The identity setup as one blueprint: groups, the three demo users, scope mappings (with the claims every backend reads), one public PKCE provider `tasks-clients`, the application `tasks-teams` and, only while the smoke grant is on, two app passwords. The pack holds the whole project so far (stack and blueprint). Status: **written (not run)**.

| Folder | Chapter | Outcome |
|--------|---------|---------|
| `02-blueprint-as-code` | Blueprint as code | blueprint instance Successful; `check_discovery.py` prints `5 passed, 0 failed`; alice signs in |

## Prerequisites and extraction
- Docker running; Python 3.10+; host port **9000** free. Chapter 01 knowledge; if you start here, the `code` folder is the complete stack.
- Extract the zip as in phase 1; open `02-blueprint-as-code/code`.

## Run
**Terminal (PowerShell; folder: `02-blueprint-as-code/code`)**
```powershell
python scripts/make_env.py
docker compose -p platform-authentik up -d --wait
python scripts/check_discovery.py
```
Use `python3` on macOS and Linux. With an `.env` from phase 1, `make_env.py` keeps it and adds the four new settings. Open the admin interface at `http://localhost:9000/if/admin/` once to read the blueprint status.

## Exercise
`exercise/starter/claims_for.py` is the claims logic of the scope mapping as plain Python (no Docker): finish `roles_for` and `subject_for`.

## Safety and cleanup
The demo passwords (`alice-local-fake`, `bob-local-fake`, `carol-local-fake`) are public and fake; the smoke grant (`TASKS_SMOKE_ENABLED`) is a lab feature.
```powershell
docker compose -p platform-authentik down -v --remove-orphans
```

## For maintainers
`verify.json` as in phase 1, plus `check_discovery.py` with retries (the worker needs time to apply the blueprint) and the exercise solution with an exact expected output. `code/docker-compose.yml`, `.gitignore`, `make_env.py` and `check_stack.py` are in `skip_lesson_check` (the lesson shows the changed `worker` region and the files of chapter 01 are not repeated).

# Platform identity with Authentik, phase 1: Stack

Authentik 2026.8.7 with its own PostgreSQL 16 from a pinned, loopback-only Compose file, secrets generated into a git-ignored `.env`, and a health check script. The pack holds the whole project so far (this is the first phase). Status: **written (not run)**.

| Folder | Chapter | Outcome |
|--------|---------|---------|
| `01-authentik-stack` | The Authentik stack with Compose | three containers healthy, `akadmin` created in the browser, `check_stack.py` prints two `200` lines |

## Prerequisites and extraction
- Docker running (Compose v2); Python 3.10+. Host port **9000** must be free (the Authentik 101 lesson uses it too: one at a time). The first start downloads several hundred megabytes.
- Extract the zip (Windows: right-click, Extract All; macOS: double-click; Linux: `unzip`); open `01-authentik-stack/code`.

## Run
**Terminal (PowerShell; folder: `01-authentik-stack/code`)**
```powershell
python scripts/make_env.py
docker compose -p platform-authentik up -d --wait
python scripts/check_stack.py
```
On macOS and Linux use `python3`. Then open `http://localhost:9000/if/flow/initial-setup/` (with the last slash) once and create the administrator.

## Exercise
`exercise/starter/compose_ports.py` checks that every published port of a Compose file is bound to `127.0.0.1`; finish the two TODOs. Copy the `starter` folder and rename the copy, then run it from there.

## Safety and cleanup
`.env` holds generated secrets and is git-ignored; never commit it. Nothing is published except `127.0.0.1:9000`.
```powershell
docker compose -p platform-authentik down -v --remove-orphans
```

## For maintainers
`verify.json` creates `.env`, validates and starts the stack under a throwaway project (timeout 900 s), runs `check_stack.py` with retries, runs the exercise solution and always runs `down -v --remove-orphans`. Lock name `authentik` (shared with the Authentik 101 lesson because both publish 9000). `code/.gitignore` is in `skip_lesson_check`.

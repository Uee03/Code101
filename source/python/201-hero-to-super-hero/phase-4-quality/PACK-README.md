# Python 201 - Phase 4: Quality and a notes mini-project

Lesson 11 integrates lessons 08-10 while teaching pytest fixtures, parametrization and TestClient. Allow 180 minutes in three sittings: pause before tests (Step 5), then before container setup (Step 9). Prerequisites: phases 1-3, Python 3.12 (install steps: [Python 201 lesson 01](https://github.com/Uee03/Code101/blob/main/tutorials/python/201-hero-to-super-hero/phase-1-core-skills/01-classes-in-depth.md#what-to-install)) and, for the container workflow, Docker with Compose ([install and check](https://github.com/Uee03/Code101/blob/main/tutorials/python/201-hero-to-super-hero/phase-3-apis-and-data/09-sqlalchemy-and-stored-procedures.md#new-in-this-lesson)). Full lesson: https://github.com/Uee03/Code101/blob/main/tutorials/python/201-hero-to-super-hero/phase-4-quality/11-testing-and-notes-api.md . Glossary: https://github.com/Uee03/Code101/blob/main/tutorials/python/GLOSSARY.md .

Extract first: Windows **Extract All > Extract**, macOS double-click, Linux archive-manager **Extract**. Open this pack, the folder `python/201-hero-to-super-hero/phase-4-quality/` inside the extracted project zip `packs/python.zip` (or the same folder in the repository). Work in your own copy.

## Fast application workflow - starting at the phase root
**PowerShell**
```powershell
Set-Location ./11-testing-and-notes-api/code
py -3.12 -m venv .venv
& ./.venv/Scripts/python.exe -m pip install -r requirements-dev.txt
& ./.venv/Scripts/python.exe probe.py
& ./.venv/Scripts/python.exe -m pytest -q
```
**macOS/Linux**
```bash
cd 11-testing-and-notes-api/code
python3.12 -m venv .venv
.venv/bin/python -m pip install -r requirements-dev.txt
.venv/bin/python probe.py
.venv/bin/python -m pytest -q
```
Expected probe output: `create: 201`, `owner: 200`, `other owner: 404`, `anonymous: 401`. pytest runs 16 cases using fresh SQLite files and ephemeral signing keys and ends with `16 passed`. No real `.env`, PostgreSQL, Docker or Uvicorn listener is needed for those checks; they do not prove PostgreSQL schema/locking or real identity-provider behavior.

`requirements-dev.txt` includes runtime requirements plus HTTPX/pytest. The runtime image installs only `requirements.txt`.

## Separate local container workflow - from the same code folder
Generate private configuration once:

**PowerShell**
```powershell
& ./.venv/Scripts/python.exe configure.py
```
**macOS/Linux**
```bash
.venv/bin/python configure.py
```
Expected output: `Created .env; keep it private.` It refuses to overwrite an existing file. Share `.env.example`, never `.env`. Full Dockerfile, Compose, ignore files, initialization SQL and all configuration explanations appear in the lesson.

**PowerShell or macOS/Linux - same code folder**
```shell
docker compose -p python201-notes config --quiet
docker compose -p python201-notes up -d --build --wait
docker compose -p python201-notes ps
docker compose -p python201-notes logs --tail 20 api db
docker compose -p python201-notes exec -T api python issue.py ada
```
Expected state: `config --quiet` prints nothing; both services show `(healthy)`. The final command prints a private five-minute learning JWT; do not capture it in shared logs. API: http://127.0.0.1:8011/docs ; host database port: 5543, container database hostname/port: db:5432. Follow the lesson's Authorize/create/read/Bob-denied workflow and use actual returned note IDs on a reused volume.

The local issuer is privileged tooling, not password login or production identity. The API derives owner from validated tokens, never from caller JSON. Use https://github.com/Uee03/Code101/tree/main/capstones/backend-python for Keycloak, migrations and the full application.

Finish only this lab:

**PowerShell or macOS/Linux - same code folder**
```shell
docker compose -p python201-notes stop
docker compose -p python201-notes down -v --remove-orphans
```
`down -v` **deletes this project's notes volume**. Omit `-v` to retain it. Restarting only the API does not delete database data. Initialization SQL is first-start provisioning, not a migration mechanism. The cached images may remain after cleanup; they are not running servers.

## Three-rung exercise
`exercise/starter` and `exercise/solution` each contain the full project. Their support files are identical to `code`; each additionally contains `tests/test_exercise.py`. Copy `starter` itself into your own lesson workspace and rename it `try11`, not `try11/starter`. Complete the ownership assertions, then parametrize two titles, then design a safely isolated PostgreSQL fixture as the optional stretch. All steps and the guided solution appear in the lesson.

Use the parent project's already prepared environment. From your own `lesson11/try11` folder: PowerShell `& ../.venv/Scripts/python.exe -m pytest -q`; macOS/Linux `../.venv/bin/python -m pytest -q`. The completed guided project runs 17 cases. Do not copy real dotenv files or installed environments into the exercise.

The phase mixed review closes lesson 11.

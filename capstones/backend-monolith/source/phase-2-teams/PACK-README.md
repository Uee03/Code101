# Backend modular monolith, phase 2: Teams and data ownership

One schema per module, a SQL migrator that applies each module's embedded migrations under an advisory lock, the Identity data, the Teams module (8 endpoints), a development stand-in for sign-in (`X-Dev-User`, Development only), the write side of the outbox and tests that prove each module only touches its own schema. Status: **written (not run)**.

| Folder | Chapter | Outcome |
|--------|---------|---------|
| `02-teams-and-data-ownership` | Teams module and data ownership | the Teams endpoints work against PostgreSQL; the ownership tests pass |

## Prerequisites and extraction
- .NET SDK 11.0.100 or newer, Docker (Linux containers) and Python 3.10+.
- Extract `backend-monolith-phase-2-teams.zip` and open `02-teams-and-data-ownership/code`.
- Host ports 5432 and 8000 must be free (stop other capstone backends first).

## Run
**Terminal (PowerShell; folder: `02-teams-and-data-ownership/code`)**
```powershell
Copy-Item .env.example .env
docker compose -p monolith up -d --wait db
dotnet build --nologo
dotnet test --nologo
dotnet run --project src/Host
```
(macOS and Linux: `cp .env.example .env`.) In a second terminal: `python scripts/call.py --as alice GET /v1/teams`. The lesson shows the expected answers.

## Exercise
`exercise/starter/src/Teams/Migrations/V002_reserved_team_names.sql`: write a migration that refuses reserved team names. The solution must apply cleanly.

## Safety and cleanup
The `.env` file holds fake local values only. Remove everything with:
```powershell
docker compose -p monolith down -v --remove-orphans
```
Delete `bin` and `obj` to remove build output.

## For maintainers
`verify.json` starts Postgres under the `tasksteams` lock, runs the build, tests and the Host, calls the Teams endpoints and cleans up with `docker compose -p {project} down -v --remove-orphans`. Not yet run.

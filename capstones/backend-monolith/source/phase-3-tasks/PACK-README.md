# Backend modular monolith, phase 3: Tasks

The Tasks module: projects, tasks and comments (15 endpoints), an optimistic-concurrency token with `ETag` and `If-Match`, JSON merge patch, keyset (cursor) pagination, idempotency keys and a handler for the `TeamDeleted` event. Sign-in is still the development stand-in. Status: **written (not run)**. Predicted conformance (not run): `14 passed, 4 failed` (the sign-in, 403 and audit checks need phases 4 and 5).

| Folder | Chapter | Outcome |
|--------|---------|---------|
| `03-tasks-module` | Tasks module: ETag, cursors and problem details | tasks can be created, changed with `If-Match`, listed with cursors and commented |

## Prerequisites and extraction
- .NET SDK 11.0.100 or newer, Docker and Python 3.10+.
- Extract `backend-monolith-phase-3-tasks.zip` and open `03-tasks-module/code`.
- Host ports 5432 and 8000 must be free.

## Run
**Terminal (PowerShell; folder: `03-tasks-module/code`)**
```powershell
Copy-Item .env.example .env
docker compose -p monolith up -d --wait db
dotnet test --nologo
dotnet run --project src/Host
```
In a second terminal: `python scripts/call.py --as alice GET /v1/tasks`. For `If-Match` calls use `scripts/call.py` (it avoids shell quoting problems); the lesson shows each command.

## Exercise
`exercise/starter/src/BuildingBlocks/Http/ETags.cs`: implement the strong ETag parsing and comparison the endpoints use. The solution must build and the tests pass.

## Safety and cleanup
```powershell
docker compose -p monolith down -v --remove-orphans
```
Delete `bin` and `obj` to remove build output.

## For maintainers
`verify.json` runs under the `tasksteams` lock, with a temporary Compose project removed by `docker compose -p {project} down -v --remove-orphans`. Not yet run.

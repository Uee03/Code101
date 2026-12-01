# Backend microservices, phase 3: tasks-service, ETag, pagination, problem details

The second service, and the first boundary. `tasks-service` owns projects, tasks and comments in its own database. It knows teams only through a **local copy** (`team_refs`, `member_refs`, `user_refs`) and a guarded **read-through** call to teams-service when the copy cannot answer. ETag with `If-Match`, `304`, keyset pagination, idempotency and problem details as in the platform contract. Identity is still the stand-in. Status: **written (not run)**; nothing here has been built or started.

| Folder | Chapter | Outcome |
|--------|---------|---------|
| `03-tasks-service` | The tasks database, the service, the replica and the read-through, the gateway routes | Project, task and comment flows through port 8000; audit log routed by `entityType` |

## Prerequisites and extraction
- Docker with Linux containers; .NET SDK 11.0.100 or newer 11.0.x (only to build the exercise); Python 3.10+; host ports 8000 and 5432 free.
- Extract the zip (Windows: right-click, Extract All; macOS: double-click; Linux: `unzip backend-microservices-phase-3-tasks-service.zip`) and open `03-tasks-service/code`.

## Run
**Terminal (PowerShell; folder: `03-tasks-service/code`)**
```powershell
docker compose -p code101-ms down -v --remove-orphans
Copy-Item .env.example .env
docker compose -p code101-ms up -d --build --wait
python scripts/call.py --as bob GET /v1/teams/7ea00000-0000-4000-8000-000000000001/projects
```
Expected: `HTTP 200 OK` and the projects of the Platform Team (not yet run). The `down -v` on the first line gives the new `tasks` database an empty volume to be created on.

## Exercise
Copy `exercise/starter/src/TasksService/Endpoints/ProjectStatsEndpoint.cs` into `code/src/TasksService/Endpoints/`, do the TODOs, and register the endpoint as the solution's `Program.cs` does. The solution must build.

## Safety and cleanup
```powershell
docker compose -p code101-ms down -v --remove-orphans
docker image rm code101/ms-gateway:1.0 code101/ms-teams-service:1.0 code101/ms-tasks-service:1.0
```
Fake passwords only. Each service connects with its own database role; `tasks_app` cannot connect to the `teams` database.

## For maintainers
`verify.json` builds the images, checks lists, cursors, ETag, `412`, `428`, `304`, a duplicate project key (`409`), the audit route and that the assignment was recorded in the outbox table, builds the exercise solution and always cleans up. `exclusive: tasksteams`. Written without running anything: expect small typos in the first run (see `_STATE.md`).

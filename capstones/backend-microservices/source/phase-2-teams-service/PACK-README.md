# Backend microservices, phase 2: teams-service and its database

The first real service. `teams-service` owns users, teams and members in its own PostgreSQL database (a login role that can reach no other database), with ETag and `If-Match`, idempotency keys, problem details, an audit trail and events written to an outbox table (published from phase 5). Identity is a **stand-in** (a request header) until phase 4.

| Folder | Chapter | Outcome |
|--------|---------|---------|
| `02-teams-service` | The teams database, `Kit` data and HTTP helpers, the service, the gateway route | Teams CRUD with ETag, idempotency and audit through port 8000 |

## Prerequisites and extraction
- Docker with Linux containers; .NET SDK 11.0.100 or newer 11.0.x (only to build the exercise); Python 3.10+; host ports 8000 and 5432 free.
- Extract `packs/backend-microservices.zip` once (Windows: right-click, Extract All; macOS: double-click; Linux: `unzip backend-microservices.zip`). This pack is the folder `backend-microservices/phase-2-teams-service/` inside it (or the same folder in the repository). Open `02-teams-service/code`.

## Run
**Terminal (PowerShell; folder: `02-teams-service/code`)**
```powershell
Copy-Item .env.example .env
docker compose -p code101-ms up -d --build --wait
python scripts/call.py --as alice GET /v1/teams
```
Expected: `HTTP 200 OK` and the two seed teams (not yet run). The init scripts of the database run only on an empty volume: after changing a `db/*.sql` file run `docker compose -p code101-ms down -v` first.

## Exercise
Copy `exercise/starter/src/TeamsService/Endpoints/TeamStatsEndpoint.cs` into `code/src/TeamsService/Endpoints/`, do the TODOs, and register the endpoint as the solution's `Program.cs` does. The solution must build.

## Safety and cleanup
```powershell
docker compose -p code101-ms down -v --remove-orphans
docker image rm code101/ms-gateway:1.0 code101/ms-teams-service:1.0
```
The passwords in `.env.example` are fake and for this local practice only. The database port is published on `127.0.0.1` only.


# Backend microservices, phase 6: the saga and resilience

Deleting a team now spans two databases, so it becomes a **saga** owned by teams-service: hide the team, ask tasks-service to hold the projects, delete the team (the pivot), purge, notify; a deadline and a **compensation** restore the team when tasks-service does not answer. The state is visible at `GET /v1/admin/sagas`. The one synchronous call (tasks-service to teams-service) gets timeouts, retries with jitter, a bulkhead and a circuit breaker. `scripts/saga.py` runs the scenario and the failure drill. Status: **written (not run)**; nothing here has been built or started.

| Folder | Chapter | Outcome |
|--------|---------|---------|
| `06-saga-and-resilience` | Saga state, pivot, timeout worker, handlers, resilience pipeline, `scripts/saga.py` | A deletion that completes, one that compensates after a stopped service, and a breaker drill |

## Prerequisites and extraction
- Docker with Linux containers; .NET SDK 11.0.100 or newer 11.0.x (only to build the exercise); Python 3.10+; host ports 8000, 8180, 5432 and 15672 free.
- Extract the zip (Windows: right-click, Extract All; macOS: double-click; Linux: `unzip backend-microservices-phase-6-saga-and-resilience.zip`) and open `06-saga-and-resilience/code`.

## Run
**Terminal (PowerShell; folder: `06-saga-and-resilience/code`)**
```powershell
Copy-Item .env.example .env
(Get-Content .env) -replace 'SAGA_DEADLINE_SECONDS=120', 'SAGA_DEADLINE_SECONDS=20' | Set-Content .env
docker compose -p code101-ms up -d --build --wait
python scripts/saga.py demo
python scripts/saga.py demo --stop tasks-service
```
Expected: the first demo ends `saga ended: completed`; the second ends `saga ended: compensated` after about 20 to 25 seconds and the team is visible again (not yet run). The second demo stops and restarts tasks-service by itself.

## Exercise
Copy `exercise/starter/src/TeamsService/Sagas/SagaEndpoints.cs` over `code/src/TeamsService/Sagas/SagaEndpoints.cs` and do the TODOs. The solution must build.

## Safety and cleanup
```powershell
docker compose -p code101-ms down -v --remove-orphans
docker image rm code101/ms-gateway:1.0 code101/ms-teams-service:1.0 code101/ms-tasks-service:1.0 code101/ms-notifications-service:1.0
```
`scripts/saga.py demo --stop` runs `docker compose stop` and `start` on one service of the project you name (`--compose-project`, default `code101-ms`): only use it on this practice stack.

## For maintainers
`verify.json` shortens the saga deadline to 20 seconds, runs the conformance script, the completed saga (and bob's notification), the compensated saga (and alice's notification), the early restart (the saga still completes), the dead-dependency drill (`503`, `Retry-After`, the log names `HttpRequestException` then `BrokenCircuitException`, recovery after the break duration), builds the exercise solution and always cleans up. `exclusive: tasksteams`. Written without running anything: expect small typos in the first run (see `_STATE.md`).

# Backend microservices, phase 1: Decomposition and the walking skeleton

Cut the Tasks and Teams domain by data ownership, then run the smallest end-to-end slice with the final shape: a YARP gateway and a stub `teams-service` in Docker Compose, a shared `Kit` class library (problem details, correlation id, health, telemetry), one Dockerfile for every process. Status: **written (not run)**; nothing here has been built or started.

| Folder | Chapter | Outcome |
|--------|---------|---------|
| `01-decomposition-and-skeleton` | Boundaries, gateway, stub service, Compose | `curl http://127.0.0.1:8000/health` answers; the service has no published port |

## Prerequisites and extraction
- Docker with Linux containers; .NET SDK 11.0.100 or newer 11.0.x (only to build the exercise); host port 8000 free.
- Extract the zip (Windows: right-click, Extract All; macOS: double-click; Linux: `unzip backend-microservices-phase-1-decomposition.zip`) and open `01-decomposition-and-skeleton/code`.

## Run
**Terminal (PowerShell; folder: `01-decomposition-and-skeleton/code`)**
```powershell
Copy-Item .env.example .env
docker compose -p code101-ms up -d --build --wait
curl.exe -s http://127.0.0.1:8000/health
```
Expected: `{"status":"ok","version":"1.0.0","database":"up"}` (not yet run).

## Exercise
Copy `exercise/starter/src/TeamsService/Program.cs` over `code/src/TeamsService/Program.cs`, then do the two TODOs. The solution must build.

## Safety and cleanup
```powershell
docker compose -p code101-ms down -v --remove-orphans
docker image rm code101/ms-gateway:1.0 code101/ms-teams-service:1.0
```

## For maintainers
`verify.json` builds the images, checks the gateway health, the stub list, the 404 problem details and the correlation id echo, shows that only the gateway publishes a port, builds the exercise solution and always cleans up. Run with `exclusive: tasksteams` because the host port 8000 and the network name are shared with the other capstones. Written without running anything: expect small typos in the first run (see `_STATE.md`).

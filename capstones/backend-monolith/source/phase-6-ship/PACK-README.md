# Backend modular monolith, phase 6: Observability, Docker and the path to microservices

The finished project: structured logs with a correlation id, OpenTelemetry traces and metrics (exporter `none`, `console` or `otlp`; Jaeger behind the Compose profile `observability`), health endpoints (`/health`, `/health/live`, `/health/ready`), a non-root multi-stage image, and a Compose file with Postgres, Keycloak, a one-shot `migrate` job and the API. Status: **written (not run)**. Predicted conformance (not run): `18 passed, 0 failed`.

| Folder | Chapter | Outcome |
|--------|---------|---------|
| `06-observability-and-ship` | Observability, Docker, conformance and the path to microservices | one command starts the whole stack and the conformance script passes |

## Prerequisites and extraction
- Docker (Linux containers) and Python 3.10+. The .NET SDK is needed only to run the tests or the exercise on the host.
- Extract `backend-monolith-phase-6-ship.zip` and open `06-observability-and-ship/code`.
- Host ports 5432, 8180 and 8000 must be free (the optional Jaeger UI uses `127.0.0.1:16686`).

## Run
**Terminal (PowerShell; folder: `06-observability-and-ship/code`)**
```powershell
Copy-Item .env.example .env
docker compose -p monolith up -d --build --wait
python scripts/conformance.py
```
Expected last line (predicted): `18 passed, 0 failed`. For traces: set `TELEMETRY_EXPORTER=otlp` in `.env` and add `--profile observability` to `up`.

## Exercise
`exercise/starter/src/BuildingBlocks/Messaging/OutboxMetrics.cs`: add the outbox metrics; the solution also changes `OutboxDispatcher.cs` to record them.

## Safety and cleanup
The API container runs as a non-root user with a read-only file system and no extra capabilities; ports are published on loopback only. Remove everything:
```powershell
docker compose -p monolith down -v --remove-orphans
docker image rm code101/tasksteams-backend-monolith:1.0
```

## For maintainers
`verify.json` builds the image, starts the stack under the `tasksteams` lock, runs the conformance script and cleans up with `docker compose -p {project} down -v --remove-orphans`. Not yet run.

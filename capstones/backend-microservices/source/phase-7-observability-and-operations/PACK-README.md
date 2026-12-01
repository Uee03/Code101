# Backend microservices, phase 7: observability, contract tests and operating it

The finished project. A Compose profile adds an OpenTelemetry Collector, Jaeger and Prometheus; one request is followed across the gateway, HTTP, the outbox, the broker and three consumers in a single trace; metrics show whether the outbox drains; consumer-owned **contract tests** fail in the producer's build when a payload field is renamed; the platform conformance script passes `18 passed, 0 failed`; a runbook and a measurement plan close the capstone. Status: **written (not run)**; nothing here has been built or started.

| Folder | Chapter | Outcome |
|--------|---------|---------|
| `07-observability-and-operations` | Collector, Jaeger, Prometheus, `observe.py`, contract tests, runbook, `footprint.py` | A trace across four processes; `dotnet test` fails after a rename; the stack's footprint measured on your machine |

## Prerequisites and extraction
- Docker with Linux containers; .NET SDK 11.0.100 or newer 11.0.x (the contract tests run on your machine); Python 3.10+; host ports 8000, 8180, 5432, 15672, 16686 and 9090 free.
- Extract the zip (Windows: right-click, Extract All; macOS: double-click; Linux: `unzip backend-microservices-phase-7-observability-and-operations.zip`) and open `07-observability-and-operations/code`.

## Run
**Terminal (PowerShell; folder: `07-observability-and-operations/code`)**
```powershell
Copy-Item .env.example .env
(Get-Content .env) -replace '^COMPOSE_PROFILES=$', 'COMPOSE_PROFILES=observability' -replace '^OTEL_EXPORTER_OTLP_ENDPOINT=$', 'OTEL_EXPORTER_OTLP_ENDPOINT=http://otel-collector:4317' | Set-Content .env
docker compose -p code101-ms up -d --build --wait
python scripts/conformance.py
python scripts/saga.py demo
python scripts/observe.py trace --service gateway --operation DELETE --expect teams-service,tasks-service,notifications-service
dotnet test tests/ContractTests/ContractTests.csproj --nologo
```
Expected: `18 passed, 0 failed`; a trace that lists `gateway, notifications-service, tasks-service, teams-service`; the contract tests end with `Passed!` (not yet run). Jaeger: `http://127.0.0.1:16686`; Prometheus: `http://127.0.0.1:9090`.

## Exercise
Copy `exercise/starter/tests/ContractTests/EvolutionTests.cs` over `code/tests/ContractTests/EvolutionTests.cs` (the file is new: add it) and do the TODOs, then run `dotnet test`.

## Safety and cleanup
```powershell
docker compose -p code101-ms down -v --remove-orphans
docker image rm code101/ms-gateway:1.0 code101/ms-teams-service:1.0 code101/ms-tasks-service:1.0 code101/ms-notifications-service:1.0
```
The collector's ports are not published; Jaeger and Prometheus UIs listen on `127.0.0.1` only. They have no authentication, so never publish them to a network.

## For maintainers
`verify.json` turns the profile on, runs the conformance script and the saga demo, checks the trace (four services) and two metrics, runs `dotnet test` (green), renames a payload field in a throwaway copy and expects the contract test to fail and name the field, runs `scripts/footprint.py`, runs the exercise solution tests and always cleans up. `exclusive: tasksteams`. Written without running anything: the Jaeger query API shape and the Prometheus metric names are the likeliest places for a first-run correction (see `_STATE.md`).

# Backend modular monolith: the Tasks and Teams API as one process with strict modules

You will build the whole [platform contract](../platform/TDD.md) as **one ASP.NET Core 11 process made of four strictly separated modules** (`Identity`, `Teams`, `Tasks`, `Notifications`), **one PostgreSQL database with one schema per module**, and **in-process events with a transactional outbox**. It is the "before" of the [microservices capstone](../backend-microservices/README.md): the same language, the same 27 operations, the same domain, the same Keycloak realm and the same conformance script. What changes is where the boundaries are and what enforces them. At the end you have a running stack (Postgres, Keycloak, a migration job and the API in Docker), seven architecture tests (plus five more from chapters 2, 4 and 5) that fail the build when a module reaches into another one, and `python scripts/conformance.py` printing `18 passed, 0 failed`.

<!-- requirements-link -->
**What to install:** every tool, SDK, package and Docker image this capstone needs is listed in [REQUIREMENTS.md](REQUIREMENTS.md).

<!-- verify-status:start -->
> **Verification (generated from the verify record):** 6 of 6 labs pass. Last run 2026-12-07, Windows 11. A lab counts as verified when its code ran in a clean folder and printed what the lesson shows. Live state: [VERIFY-STATUS](../../docs/VERIFY-STATUS.md).
<!-- verify-status:end -->

| Chapter | What you build | Time | Folder in the zip (`backend-monolith/`) |
|---------|----------------|------|------|
| [01 Skeleton and module layout with architecture tests](tutorials/phase-1-skeleton/01-skeleton-and-modules.md) | ten projects, contracts before logic, problem details, seven architecture tests, `/health` | 90 min | `phase-1-skeleton/01-skeleton-and-modules/` |
| [02 Teams module and data ownership](tutorials/phase-2-teams/02-teams-and-data-ownership.md) | schema per module, SQL migrator, Teams (8 endpoints), Identity data, dev sign-in, outbox write side, data tests | 150 min | `phase-2-teams/02-teams-and-data-ownership/` |
| [03 Tasks module: ETag, cursors and problem details](tutorials/phase-3-tasks/03-tasks-module.md) | projects, tasks, comments (15 endpoints), concurrency token, merge patch, keyset paging, idempotency | 150 min | `phase-3-tasks/03-tasks-module/` |
| [04 Identity and authorization](tutorials/phase-4-identity/04-identity-and-authorization.md) | Keycloak JWT, policies, provisioning, rate limits, headers, CORS | 120 min | `phase-4-identity/04-identity-and-authorization/` |
| [05 Events, outbox and the Notifications module](tutorials/phase-5-events/05-events-and-notifications.md) | dispatcher, inbox, audit trail, notifications, pluggable sender | 150 min | `phase-5-events/05-events-and-notifications/` |
| [06 Observability, Docker, conformance and the path to microservices](tutorials/phase-6-ship/06-observability-and-ship.md) | logs, OpenTelemetry, health, image, Compose, extraction guide, decision guide | 120 min | `phase-6-ship/06-observability-and-ship/` |

About 13 hours in total (first-timer estimates, not measured). **Start with [chapter 01](tutorials/phase-1-skeleton/01-skeleton-and-modules.md).** Each phase folder in the zip holds the whole project at the end of that phase, so you may start at any phase. Conformance after each chapter: chapter 3 `14 passed, 4 failed`, chapter 4 `16 passed, 2 failed`, chapters 5 and 6 `18 passed, 0 failed` (the missing checks are exactly what the next chapters add).

Other documents: the design [TDD.md](TDD.md) (requirements `M-01` to `M-32`, decisions, data ownership, event catalog, threats), [CONTRACT-NOTES.md](CONTRACT-NOTES.md) (where this backend differs from the other four), [VERSIONS.md](VERSIONS.md) (pinned versions and where they were read), [GLOSSARY.md](GLOSSARY.md).

Recommended before you start (advice, not a gate): the single-project version [backend-dotnet](../backend-dotnet/README.md) (this capstone restructures its code), the [platform contract](../platform/TDD.md), [C# 301 clean architecture and vertical slices](../../tutorials/csharp/301-super-hero-to-legendary/phase-1-architecture/01-clean-architecture-and-vertical-slices.md), [C# 301 background services, outbox and sagas](../../tutorials/csharp/301-super-hero-to-legendary/phase-3-resilience-and-messaging/07-background-services-outbox-and-sagas.md), [Design 301 events, outbox and saga](../../tutorials/design/301-super-hero-to-legendary/phase-4-scale/13-events-outbox-saga.md).

## What the finished system looks like

**Diagram 1: System context.** Open [diagrams/01-system-context.drawio](diagrams/01-system-context.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it:
- Blue box in the middle: the one process you build (`TasksTeams.Host`, port 8000). A client sends HTTP and JSON to it.
- Yellow box: Keycloak (port 8180) issues the tokens; the API only fetches its public signing keys (JWKS) once and caches them.
- Green cylinder: PostgreSQL (port 5432); the API connects as the limited role `tasks_app`.
- Dashed boxes are outside actors: the client and `scripts/conformance.py` (18 black-box checks).

**Diagram 2: Containers and ports.** Open [diagrams/02-containers-and-ports.drawio](diagrams/02-containers-and-ports.drawio).

How to read it:
- The grey frame is the Docker Compose project `monolith` on the network `tasksteams-net`; every published port is bound to `127.0.0.1` only.
- `db` (Postgres 17), `keycloak` (26.8.2) and `api` (your image) run all the time; `migrate` is a one-off job that holds the admin database credentials, applies the migrations and exits before `api` starts; `jaeger` starts only with the profile `observability`.
- Solid arrow: a connection. Dashed arrow: optional or one-off.

The module structure, data ownership and event flow are drawn in [TDD.md](TDD.md) section 4 and 5.

## 1. What to install

You need Docker, Git, Python and the .NET SDK. Docker and Python run the finished stack and the helper scripts; the .NET SDK builds and tests the code on your machine (chapters 1 to 5 run the API on the host, chapter 6 inside Docker). Host: Windows 11, macOS or Linux, with at least 8 GB RAM and hardware virtualization enabled for Docker Desktop (see [SETUP](../../docs/SETUP.md)). The commands below are for a PowerShell terminal on Windows; the macOS and Linux forms are in the same cell.

| Tool | Version used | Why you need it | Install | Check it (expected output) | Download |
|------|--------------|-----------------|---------|----------------------------|----------|
| Git | any 2.x | clone the course repository | Windows: `winget install --id Git.Git -e --source winget` (then open a new terminal). macOS: `brew install git`. Debian/Ubuntu: `sudo apt install git` | `git --version` prints `git version 2.` followed by numbers | https://git-scm.com/downloads |
| Docker Desktop (Linux containers, Compose v2) | Docker 29.9.3, Compose 5.7.0 (newer is fine) | runs Postgres, Keycloak, the migration job and the API | Windows: `wsl --install -d Ubuntu-26.04`, restart if asked, `wsl --update`, then `winget install -e --id Docker.DockerDesktop`; start Docker Desktop, choose the **WSL 2** backend when asked and wait until it says the engine is running. macOS: download the installer (Apple silicon or Intel) from the page on the right and open Docker. Linux: Docker Engine plus the Compose plugin from the page on the right | `docker --version` prints `Docker version 29.`; `docker compose version` prints `Docker Compose version v` followed by a number; `docker info` prints `Server:` and no `error during connect` | https://docs.docker.com/desktop/setup/install/windows-install/ , https://docs.docker.com/desktop/setup/install/mac-install/ , https://docs.docker.com/engine/install/ |
| Python | 3.10 or newer (standard library only) | `scripts/conformance.py` and `scripts/call.py` | Windows: `winget install -e --id Python.Python.3.12`, then open a new terminal. macOS: `brew install python`. Debian/Ubuntu: `sudo apt install python3` | Windows: `python --version`; macOS and Linux: `python3 --version`; both print `Python 3.10` or higher. If Windows opens the Microsoft Store instead, switch off the "App execution alias" for Python (explained in [Python 101 lesson 01](../../tutorials/python/101-zero-to-hero/phase-1-foundations/01-hello-python.md)) | https://www.python.org/downloads/ |
| .NET SDK | 11.0.100 (any 11.0.x) | build, test and run the API on your machine | Windows: `winget install Microsoft.DotNet.SDK.11` (if winget cannot find it, run `winget search Microsoft.DotNet.SDK` and pick the 11 entry, or use the installer on the page on the right). macOS: `brew install --cask dotnet-sdk`. Linux: the package or script for your distribution on the page on the right | `dotnet --version` prints a number that starts with `11.0` | https://dotnet.microsoft.com/download/dotnet/11.0 |
| A code editor | Visual Studio Code (any recent version) | open the files you create; chapters only need a text editor | Windows: `winget install --id Microsoft.VisualStudioCode -e`. macOS: `brew install --cask visual-studio-code` | the editor opens a folder | https://code.visualstudio.com/download |

Optional: the VS Code extension **Draw.io Integration** (id `hediet.vscode-drawio`) to open the `diagrams\*.drawio` files; every diagram is also described in words next to it. The NuGet packages and Docker images are downloaded by the first `dotnet build` and the first `docker compose up`; you install nothing else by hand. Pinned versions and the images pulled: [VERSIONS.md](VERSIONS.md) and [REQUIREMENTS.md](REQUIREMENTS.md).

## 2. Get the code

You can build the project yourself by following the chapters (every file is shown in full; start with an empty folder `monolith`), or run the finished project. The finished code, the exercise starters and the solutions live in the course repository, and also as one zip.

1. Open PowerShell (macOS and Linux: Terminal) in a folder where you keep projects, for example `C:\code`, and clone the repository (once):
   ```powershell
   git clone https://github.com/Uee03/Code101.git
   cd Code101
   ```
   You now have the folder `Code101` containing `capstones` and `packs`.
2. Take the finished project from the repository folder: `Code101\capstones\backend-monolith\source\phase-6-ship\06-observability-and-ship\code`.
3. Or take it from the zip: in the `Code101` folder, unzip `packs\backend-monolith.zip` into a new folder `work`:
   ```powershell
   Expand-Archive -Path packs\backend-monolith.zip -DestinationPath work
   ```
   macOS and Linux: `unzip packs/backend-monolith.zip -d work`. The finished project is then `work\backend-monolith\phase-6-ship\06-observability-and-ship\code`. A phase folder `phase-N-...\NN-...\` holds the project at the end of chapter N: `code` (the project), `exercise\starter` and `exercise\solution`.

The folder `code` already contains the platform files copied unchanged: `keycloak\realm-tasksteams.json`, `openapi.yaml`, `db\init\01-roles.sql`, `scripts\conformance.py`, `scripts\call.py`, `scripts\show_token.py`. Do not edit them.

## 3. Configure

All settings of the stack are in one file, `.env`, next to `docker-compose.yml`. You create it by copying the example (it holds only fake, local values; `.env` is ignored by Git; never commit it).

Folder: `code` (the finished project). Windows PowerShell:
```powershell
Copy-Item .env.example .env
```
macOS and Linux: `cp .env.example .env`. Nothing is printed. The full file and the line-by-line explanation are in [chapter 2, step 1](tutorials/phase-2-teams/02-teams-and-data-ownership.md) and [chapter 6, step 4](tutorials/phase-6-ship/06-observability-and-ship.md).

| Variable | Default | Change it? | What it does |
|----------|---------|------------|--------------|
| `POSTGRES_DB` | `tasksteams` | no | database name used by every connection string |
| `POSTGRES_USER` | `tasks_admin` | no | admin role, used only by migrations |
| `POSTGRES_PASSWORD` | `tasks_admin_local_only` | optional (local only) | admin password; `.env` and Compose agree, so changing it is safe before the first start |
| `POSTGRES_PORT` | `5432` | no | host port of Postgres; the scripts assume 5432 |
| `KEYCLOAK_ADMIN` | `kcadmin` | no | first admin user of the Keycloak console at http://localhost:8180 |
| `KEYCLOAK_ADMIN_PASSWORD` | `kcadmin_local_only` | optional (local only) | its password |
| `KEYCLOAK_PORT` | `8180` | no | host port of Keycloak; the token issuer `http://localhost:8180/realms/tasksteams` and the scripts assume it |
| `TASKS_NETWORK` | `tasksteams-net` | no | name of the Docker network |
| `API_PORT` | `8000` | no | host port of the API; if you change it, also set `BASE_URL` for the scripts |
| `TASKS_APP_PASSWORD` | `tasks_app_local_only` | no | password of the limited role `tasks_app`; it must equal the password written in `db/init/01-roles.sql`, so change both files and run `docker compose -p monolith down -v` first |
| `TELEMETRY_EXPORTER` | `none` | only for traces | `none`, `console` or `otlp` (`otlp` together with the profile `observability`) |

Every other API setting (`Auth__*`, `RateLimit__*`, `Cors__Origins__*`, `Outbox__*`, `Notifications__Sender`) is set in `docker-compose.yml` and `appsettings.json`; the table with defaults is in [TDD.md section 8](TDD.md).

Test users of the Keycloak realm (fake local passwords, used by `scripts/call.py --as <name>`): `alice` (admin and lead of Platform Team), `bob` (member), `carol` (lead).

| Port | Used by | If it is taken |
|------|---------|----------------|
| 8000 | the API | stop the other program (another capstone backend, an old `dotnet run`) |
| 8180 | Keycloak | stop the other program |
| 5432 | Postgres | stop a local PostgreSQL or another stack |
| 16686 | Jaeger UI (profile `observability` only) | stop the other program |

Find what holds a port. Windows PowerShell: `Get-NetTCPConnection -LocalPort 8000 -State Listen | Select-Object OwningProcess`, then `Get-Process -Id <that number>` and stop it with `Stop-Process -Id <that number>`. macOS and Linux: `lsof -i :8000`, then `kill <pid>`. Run one capstone backend at a time: they all share these ports and the network `tasksteams-net`.

## 4. Run it

Folder: `code` (see section 2). Shell: PowerShell on Windows (on macOS and Linux use `python3` where the text says `python`).

1. Start Docker Desktop and wait until it reports that the engine is running. Check:
   ```powershell
   docker info
   ```
   Expected: a block of text with a line starting `Server:`. If you see `error during connect`, Docker is not running yet.
2. Create `.env` (section 3).
3. Build the image and start Postgres, Keycloak, the migration job and the API. The first run downloads the images and compiles the project, so it takes several minutes; later runs are quick.
   ```powershell
   docker compose -p monolith up -d --build --wait
   ```
   Expected (typical): lines ending in `Healthy` for `monolith-db-1`, `monolith-keycloak-1` and `monolith-api-1`, and `Exited` for `monolith-migrate-1` (it finished). The command returns when everything is healthy; Keycloak is the slowest to become healthy.
4. Look at the containers:
   ```powershell
   docker compose -p monolith ps -a
   ```
   Expected: `db`, `keycloak` and `api` with status `Up ... (healthy)` and `migrate` with `Exited (0)`.
5. Check the health endpoint. On Windows use `curl.exe` (plain `curl` is a PowerShell alias of another command):
   ```powershell
   curl.exe -s http://127.0.0.1:8000/health
   ```
   Expected: `{"status":"ok","version":"1.0.0","database":"up"}`.
6. Look around. `scripts/call.py` signs in as the user, calls the API and prints the status line, the interesting headers and the JSON:
   ```powershell
   python scripts/call.py --as alice GET /v1/teams
   ```
   Expected: `HTTP 200 OK` and a JSON body with `"items"` that lists "Mobile Team" and "Platform Team".
7. Logs of the API (one JSON line per request): `docker compose -p monolith logs -f api` (stop with Ctrl+C). Traces: see [chapter 6](tutorials/phase-6-ship/06-observability-and-ship.md), section "Run it".

To run the API on your machine instead of in Docker (chapters 2 to 5), first stop the container if it is running (`docker compose -p monolith stop api`; port 8000 must be free), then in the folder with `TasksTeams.slnx` run `docker compose -p monolith up -d --wait db keycloak` and `dotnet run --project src/Host`. To run the architecture tests, run `dotnet test` in the same folder.

## 5. Check it works

Folder: `code`. With the stack from section 4 running:
```powershell
python scripts/conformance.py
```
Expected: 18 lines that start with `PASS` (for example `PASS  health (200, status ok, no token needed)` and `PASS  cleanup (team deleted, then 404)`) and the last line:
```text
18 passed, 0 failed
```
If a line starts with `FAIL`, read the reason on the same line and see section 7. The script creates a team, a project and a task and removes the team at the end (the `cleanup` check), so it is safe to run again.

## 6. Stop and clean up

Folder: `code`. This removes the containers, the network and the database volume (all data), then the image:
```powershell
docker compose -p monolith down -v --remove-orphans
docker image rm code101/tasksteams-backend-monolith:1.0
```
Expected: lines ending in `Removed` and, for the image, `Untagged: code101/tasksteams-backend-monolith:1.0`. If you started the profile `observability`, use `docker compose -p monolith --profile observability down -v --remove-orphans` as the first command. Check that nothing is left: `docker ps -a` lists no `monolith-` container.

## 7. Troubleshooting

| Symptom (typical message) | Cause | Fix |
|---------------------------|-------|-----|
| `error during connect` ... `dockerDesktopLinuxEngine` ... `The system cannot find the file specified` | Docker Desktop is not running | start Docker Desktop, wait for the engine, run `docker info` |
| `Bind for 127.0.0.1:8000 failed: port is already allocated` (or 8180, 5432); `Failed to bind to address http://127.0.0.1:8000` when you use `dotnet run` | another program or another capstone stack uses the port | find it with the commands in section 3 and stop it; `docker compose -p <other> down` for another stack |
| `dependency failed to start: container monolith-keycloak-1 is unhealthy` | Keycloak needs time at its first start (it imports the realm) or the machine is short of memory | run `docker compose -p monolith up -d --wait` again; if it repeats, read `docker compose -p monolith logs keycloak` |
| a container exits with code 137 | out of memory | give Docker Desktop more memory (WSL 2 backend: set `memory` in `%UserProfile%\.wslconfig`, then `wsl --shutdown`) and start again |
| `role "tasks_app" does not exist` or `permission denied for schema ...` in the log of `migrate` or `api` | the database volume was created before the init script existed | `docker compose -p monolith down -v --remove-orphans`, then step 3 again |
| `conformance.py` prints `FAIL` lines with `Connection refused` or `URLError` | the API or Keycloak is not up | `docker compose -p monolith ps -a`, then `docker compose -p monolith logs api` |
| `401` with `error="invalid_token"` for a token you copied | access tokens expire after a few minutes, or the token was issued for another realm or issuer | request a new one with `python scripts/call.py --as alice GET /v1/me`; the token's `iss` must be `http://localhost:8180/realms/tasksteams` |
| a browser app shows a CORS error | the API allows only the origins `http://localhost:4200` and `http://localhost:5173` | open the client at exactly that address (not `127.0.0.1`); to add an origin put `Cors__Origins__2: "http://localhost:3000"` (your address) under `api: environment:` in `docker-compose.yml` and run step 3 again |
| `NETSDK1045` or `dotnet --version` prints 10 or lower | the .NET SDK is too old | install the 11.0 SDK (section 1), open a new terminal |
| `curl` prints `Invoke-WebRequest : ...` | PowerShell's alias | type `curl.exe` |
| Windows opens the Microsoft Store when you type `python` | the Store alias is on | turn off the Python "App execution alias" ([Python 101 lesson 01](../../tutorials/python/101-zero-to-hero/phase-1-foundations/01-hello-python.md)) |
| the build stops while pulling `mcr.microsoft.com/dotnet/sdk:11.0.100-alpine3.24` | no network, a proxy, or a registry rate limit | run `docker pull mcr.microsoft.com/dotnet/sdk:11.0.100-alpine3.24` to see the real error; retry later or on another network |

## Pairing with the clients
The contract is identical, so every client works with this backend unchanged: keep `API_BASE_URL=http://localhost:8000`.

| Client | Notes |
|--------|-------|
| [Angular](../web-angular/README.md) (web) | realm client `tasks-web`, origin `http://localhost:4200` |
| [React](../web-react/README.md) (web) | realm client `tasks-web`, origin `http://localhost:5173` |
| [Flutter](../mobile-flutter/README.md) (mobile) | realm client `tasks-mobile`; the Android emulator needs `adb reverse` for ports 8000 and 8180 |
| [Desktop C](../desktop-c/README.md) and [C++](../desktop-cpp/README.md) | any backend that passes the conformance script |

One caveat for every client: after a write, `GET /v1/audit-log` is complete only because this backend drains pending events before it answers. Clients must not assume the audit trail is instantly consistent with every backend (see [CONTRACT-NOTES.md](CONTRACT-NOTES.md)).

## Choose: monolith or microservices?
| You want | Choose |
|----------|--------|
| to learn modular design, data ownership and events with one process to run, one transaction scope per module and a debugger that steps through everything | **this capstone** |
| to learn what changes when the same boundaries become network calls: service discovery, broker, eventual consistency, per-service data, distributed tracing | [backend-microservices](../backend-microservices/README.md) |
| both, in the best order | this one first: its contracts, events and schemas are the seams the microservices capstone cuts along; then read the "path to microservices" section of chapter 06 here |

A monolith is simpler to build, test, deploy and debug and has no network failure between modules; it scales and releases as one unit and relies on discipline (here: tests) to keep its modules apart. Microservices buy independent scaling, deployment and failure isolation, and charge for them in operations, consistency and complexity. Chapter 06 gives a decision guide and a measurement plan.

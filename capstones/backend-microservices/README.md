# Backend microservices: the Tasks and Teams API as a gateway and independently deployable services

You will build, run and operate the whole [platform contract](../platform/README.md) as **a YARP gateway and three ASP.NET Core 11 services** (`teams-service`, `tasks-service`, `notifications-service`), each with **its own PostgreSQL database**, talking through **RabbitMQ** with a **transactional outbox and an idempotent inbox**, a **saga** for the one workflow that crosses a service boundary (deleting a team), a **resilience pipeline** around the one synchronous call, and **OpenTelemetry** traces and metrics. It is the "after" of the [modular monolith](../backend-monolith/README.md): the same language, the same 27 operations, the same domain, the same Keycloak realm and the same conformance script. What changes is that processes and networks enforce the boundaries, and you pay for that in consistency, operations and failure modes. At the end you have a stack of seven containers (plus three optional observability containers) that answers `18 passed, 0 failed` from the platform conformance script, and you know what the split cost.

<!-- requirements-link -->
**What to install:** every tool, SDK, package and Docker image this capstone needs is listed in [REQUIREMENTS.md](REQUIREMENTS.md).

<!-- verify-status:start -->
> **Verification (generated from the verify record):** 7 of 7 labs pass. Last run 2026-12-08, Windows 11. A lab counts as verified when its code ran in a clean folder and printed what the lesson shows. Live state: [VERIFY-STATUS](../../docs/VERIFY-STATUS.md).
<!-- verify-status:end -->

## 1. The chapters
Times are first-timer estimates for reading, typing and running (not measured). Each phase folder holds the whole project at the end of its phase, so you may start at any phase.

| Phase | Chapter | What you build | Time | Folder (in the repository under `source/`, and in the zip under `backend-microservices/`) |
|-------|---------|----------------|------|------|
| 1 | [01 Decomposition and the walking skeleton](tutorials/phase-1-decomposition/01-decomposition-and-skeleton.md) | boundaries by data ownership, `Kit`, a YARP gateway, a stub service, Compose, one Dockerfile | 90 min | `phase-1-decomposition/01-decomposition-and-skeleton/` |
| 2 | [02 teams-service and its database](tutorials/phase-2-teams-service/02-teams-service.md) | database per service and least-privilege roles, teams CRUD, ETag, idempotency, audit, outbox write side | 120 min | `phase-2-teams-service/02-teams-service/` |
| 3 | [03 tasks-service: ETag, pagination, problem details](tutorials/phase-3-tasks-service/03-tasks-service.md) | projects, tasks, comments, the local copy of team facts and the read-through | 150 min | `phase-3-tasks-service/03-tasks-service/` |
| 4 | [04 Identity at the edge and between services](tutorials/phase-4-identity/04-identity.md) | Keycloak, JWT at the gateway and in every service, rate limit, headers, CORS | 90 min | `phase-4-identity/04-identity/` |
| 5 | [05 Events: broker, outbox, inbox and the notifications-service](tutorials/phase-5-events/05-events-and-notifications.md) | RabbitMQ, relay with confirms, consumer host with inbox and DLQ, notifications | 150 min | `phase-5-events/05-events-and-notifications/` |
| 6 | [06 The saga and resilience](tutorials/phase-6-saga-and-resilience/06-saga-and-resilience.md) | team deletion saga with compensation, timeouts, retries, breaker, bulkhead, failure drills | 120 min | `phase-6-saga-and-resilience/06-saga-and-resilience/` |
| 7 | [07 Observability, contract tests and operating it](tutorials/phase-7-observability-and-operations/07-observability-and-operations.md) | collector, Jaeger, Prometheus, contract tests, conformance, runbook, measurement plan | 120 min | `phase-7-observability-and-operations/07-observability-and-operations/` |

About 14 hours in total. **Read chapter 1 first** (it also gives the folder layout every other chapter assumes). The conformance script needs Keycloak, so it can only run from chapter 4 on; chapters 4 to 7 end with `18 passed, 0 failed`.

Other documents: [TDD.md](TDD.md) (requirements `X-01` to `X-27`, 16 ADRs, event catalog, threats, seven draw.io diagrams in [diagrams/](diagrams/)), [CONTRACT-NOTES.md](CONTRACT-NOTES.md) (where this backend differs from the contract), [VERSIONS.md](VERSIONS.md) (pins and sources), [GLOSSARY.md](GLOSSARY.md). Recommended, not required, before you start: the [modular monolith](../backend-monolith/README.md) of the same API (its chapter 6 explains the extraction), the [platform](../platform/README.md) (contract, realm, conformance script), [C# 301 resilience with Polly](../../tutorials/csharp/301-super-hero-to-legendary/phase-3-resilience-and-messaging/06-resilience-with-polly.md), [background services, outbox and sagas](../../tutorials/csharp/301-super-hero-to-legendary/phase-3-resilience-and-messaging/07-background-services-outbox-and-sagas.md), [observability with OpenTelemetry](../../tutorials/csharp/301-super-hero-to-legendary/phase-3-resilience-and-messaging/08-observability-with-opentelemetry.md), and [Design 301 events, outbox and saga](../../tutorials/design/301-super-hero-to-legendary/phase-4-scale/13-events-outbox-saga.md).

**Diagram 1: containers, data and keys.** Open [diagrams/01-containers.drawio](diagrams/01-containers.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it:
- Grey dashed boxes are outside the stack (a client, the conformance script). The grey frame is the Compose project `code101-ms` with the network `tasksteams-net`; no service publishes a port except the gateway on 8000.
- Blue `gateway` (YARP), green services, red Keycloak, purple PostgreSQL with one database per service. Solid arrows are requests and queries; dashed arrows are key fetches and the one service-to-service call (`tasks-service` asks `teams-service` on a replica miss).
- The broker and the host ports are in diagrams 2 and 5 of the [TDD](TDD.md#4-architecture).

## 2. What to install
Everything runs on one machine: Windows 11, macOS or Linux. Open **PowerShell** on Windows, **Terminal** on macOS, any terminal on Linux. After installing anything on Windows, close the window and open a new one so the tool is on the `PATH`.

| Tool | Version the chapters use | Why you need it | Install: Windows (PowerShell) | Install: macOS | Install: Linux | Check it (expected output) | Official download |
|------|--------------------------|-----------------|-------------------------------|----------------|----------------|----------------------------|-------------------|
| **Docker Desktop** (Linux containers, with Compose v2) | any current release; the chapters were run with the Compose 5.x CLI | builds and runs every container: gateway, three services, PostgreSQL, Keycloak, RabbitMQ, observability | `wsl --install` (restart when asked), then `winget install -e --id Docker.DockerDesktop`, start **Docker Desktop**, accept the licence, choose the **WSL 2** backend | `brew install --cask docker-desktop`, then start Docker from Applications | install Docker Engine and the Compose plugin from the official page; run Docker on the host, not inside WSL | `docker version` prints a `Client:` and a `Server:` section; `docker compose version` prints a line starting `Docker Compose version v` | https://docs.docker.com/get-started/get-docker/ |
| **Git** | any current release | gets the course repository (the platform contract files that chapters 1 and 4 copy) | `winget install -e --id Git.Git` | `brew install git` (or accept the Xcode tools prompt) | `sudo apt install git` | `git --version` prints `git version 2.` followed by digits | https://git-scm.com/downloads |
| **Python** | 3.10 or newer (standard library only, no `pip install`) | the helper scripts `scripts/conformance.py`, `call.py`, `mq.py`, `saga.py`, `observe.py`, `footprint.py` | `winget install -e --id Python.Python.3.12` | `brew install python` | `sudo apt install python3` (use `python3` for `python` below) | `python --version` prints `Python 3.10` or higher (`python3 --version` on macOS and Linux) | https://www.python.org/downloads/ |
| **.NET SDK** | 11.0.100 or newer 11.0.x | builds the exercise solutions on your machine (chapters 1 to 6) and runs the contract tests (chapter 7); the containers carry their own SDK | `winget install -e --id Microsoft.DotNet.SDK.11` (if winget cannot find it, run `winget search Microsoft.DotNet.SDK` and pick the 11 entry, or use the installer from the page in the last column) | `brew install --cask dotnet-sdk` | follow the Linux page in the last column | `dotnet --version` prints `11.0.100` or a higher `11.0.x` | https://dotnet.microsoft.com/download/dotnet/11.0 ; Linux: https://learn.microsoft.com/dotnet/core/install/linux |
| **A text editor** (optional) | any; the chapters were written for VS Code | editing files; the extension `hediet.vscode-drawio` opens the `.drawio` diagrams | `winget install -e --id Microsoft.VisualStudioCode` | `brew install --cask visual-studio-code` | https://code.visualstudio.com/download | `code --version` prints three lines | https://code.visualstudio.com/download |

Docker Desktop settings (Windows and macOS): in **Settings > General** keep **Use the WSL 2 based engine** on (Windows); the stack needs the machine's memory ([SETUP](../../docs/SETUP.md) says at least 8 GB RAM for Docker Desktop on Windows). If a build stops with `exit code 137` or Keycloak keeps restarting, Docker ran out of memory: close other programs, or on Windows raise the WSL 2 limit with a `.wslconfig` file ([Docker 101 lesson 01, Step 3](../../tutorials/docker/101-zero-to-hero/phase-1-containers/01-what-is-a-container.md)). Measure the real footprint in chapter 7, Step 9; this README quotes no figure that was not measured.

Images and packages are downloaded on the first build (Docker images: PostgreSQL 17, Keycloak 26.8.2, RabbitMQ 4.4.1, the .NET 11 SDK and ASP.NET runtime images, and with observability the collector 0.166.0, Jaeger 2.23.0 and Prometheus v3.16.0; NuGet packages are restored inside the build). The exact lists are in [REQUIREMENTS.md](REQUIREMENTS.md).

## 3. Get the code
You can follow the chapters and type every file yourself (chapter 1 starts from an empty folder), or run the finished project. For both you want the course repository next to your work folder, because chapters 1 and 4 copy the platform contract files from it.

1. Create a folder and clone the repository (folder: your home directory).
   - Windows (PowerShell): `cd $HOME ; mkdir code101 ; cd code101 ; git clone https://github.com/Uee03/Code101.git`
   - macOS and Linux: `cd ~ && mkdir -p code101 && cd code101 && git clone https://github.com/Uee03/Code101.git`

   You see `Cloning into 'Code101'...` and, at the end, `done.`. Your folders now are `code101/Code101` (the repository) and, later, `code101/microservices` (the project you type in chapter 1).
2. The finished project (chapter 7) is this folder; the rest of this README calls it **the project folder**:
   - Windows: `$HOME\code101\Code101\capstones\backend-microservices\source\phase-7-observability-and-operations\07-observability-and-operations\code`
   - macOS and Linux: `~/code101/Code101/capstones/backend-microservices/source/phase-7-observability-and-operations/07-observability-and-operations/code`
3. Without Git: the same files are in one zip, `packs/backend-microservices.zip` (open the folder `packs` on https://github.com/Uee03/Code101 and download the file). Unzip it (Windows: `Expand-Archive -Path $HOME\Downloads\backend-microservices.zip -DestinationPath $HOME\code101\unzipped`; macOS and Linux: `unzip ~/Downloads/backend-microservices.zip -d ~/code101/unzipped`). The project folder is then `backend-microservices/phase-7-observability-and-operations/07-observability-and-operations/code` inside the unzipped folder, and each phase folder holds the project as it is at the end of that phase.

Check: the project folder contains `docker-compose.yml`, `Dockerfile`, `.env.example` and the folders `src`, `db`, `scripts`, `tests`.

## 4. Configure
One file configures the whole stack: `.env` in the project folder, read by Docker Compose. You never edit `.env.example`; you copy it. Every value is a fake, local-only demo value, and `.env` is ignored by Git.

Copy command (folder: the project folder):
- Windows (PowerShell): `Copy-Item .env.example .env`
- macOS and Linux: `cp .env.example .env`

**You change nothing for a first run.** Change a value only for a port conflict (see the ports table). If you change a database or broker password after the first start, run `docker compose -p code101-ms down -v --remove-orphans` first, because the databases and the broker create their users only on an empty volume.

| Variable | Default | What it does | Change it? |
|----------|---------|--------------|------------|
| `GATEWAY_PORT` | `8000` | host port of the gateway, the only application port | only on a conflict; then also set `BASE_URL` for the scripts (see below) |
| `TASKS_NETWORK` | `tasksteams-net` | name of the Docker network | no |
| `POSTGRES_USER`, `POSTGRES_PASSWORD` | `tasks_admin`, `tasks_admin_local_only` | the database administrator (demo only) | no |
| `POSTGRES_PORT` | `5432` | host port of PostgreSQL (loopback) | only on a conflict; then set `POSTGRES_PORT` in your shell too, the conformance script reads it |
| `TEAMS_DB_PASSWORD`, `TASKS_DB_PASSWORD`, `NOTIFICATIONS_DB_PASSWORD` | `teams_app_local_only`, `tasks_app_local_only`, `notifications_app_local_only` | passwords of the three least-privilege login roles `teams_app`, `tasks_app`, `notifications_app` | no |
| `KEYCLOAK_ADMIN`, `KEYCLOAK_ADMIN_PASSWORD` | `kcadmin`, `kcadmin_local_only` | login for the Keycloak admin console at `http://localhost:8180` | no |
| `KEYCLOAK_PORT` | `8180` | host port of Keycloak; the token issuer `http://localhost:8180/realms/tasksteams` contains it | free the port instead of changing it (clients, realm and scripts expect 8180) |
| `RABBITMQ_USER`, `RABBITMQ_PASSWORD` | `tasksteams`, `tasksteams_mq_local_only` | the broker login (not `guest`) | no |
| `RABBITMQ_MANAGEMENT_PORT` | `15672` | host port of the RabbitMQ web UI; `scripts/mq.py` reads the same variable | only on a conflict |
| `SAGA_DEADLINE_SECONDS` | `120` | how long a team deletion may wait for tasks-service before it is compensated | chapter 6 sets it to `20` for the drills; set it back to `120` afterwards |
| `COMPOSE_PROFILES` | empty | `observability` starts the collector, Jaeger and Prometheus | set in step 7 of section 5 |
| `OTEL_EXPORTER_OTLP_ENDPOINT` | empty | where the four processes send telemetry; empty means "send nothing" | set to `http://otel-collector:4317` together with the line above |
| `JAEGER_PORT`, `PROMETHEUS_PORT` | `16686`, `9090` | host ports of the two web UIs | only on a conflict |

Test users of the Keycloak realm `tasksteams` (fake): `alice` (realm role `admin`), `bob` and `carol` (role `member`), with the passwords `alice-local-fake`, `bob-local-fake`, `carol-local-fake`. `scripts/call.py --as alice` signs in for you.

**Ports.** All host ports are bound to `127.0.0.1` (loopback), so other computers cannot reach them. No other platform backend (monolith, Python, Go, Rust, ...) may run at the same time: they use the same ports 8000, 8180 and 5432.

| Host port | Container | Needed by | Find what uses it | Free it |
|-----------|-----------|-----------|-------------------|---------|
| 8000 | gateway | every client and script | Windows: `Get-NetTCPConnection -LocalPort 8000 \| Select-Object OwningProcess`, then `Get-Process -Id <that number>`; macOS and Linux: `lsof -i :8000` | stop that program; if it is another stack: `docker ps`, then `docker compose -p <its project> down` |
| 8180 | Keycloak | tokens (all scripts and clients) | same command with the port 8180 | same |
| 5432 | PostgreSQL | the conformance check `postgres reachable`, `psql` | same command with the port 5432 (often a PostgreSQL installed on your computer) | stop that service |
| 15672 | RabbitMQ web UI | `scripts/mq.py`, the UI | same command with the port 15672 | same |
| 16686 | Jaeger UI | observability profile only | same command with the port 16686 | same |
| 9090 | Prometheus UI | observability profile only | same command with the port 9090 | same |

If you changed `GATEWAY_PORT` (say to 8001), tell the scripts: Windows `$env:BASE_URL = "http://127.0.0.1:8001"`; macOS and Linux `export BASE_URL=http://127.0.0.1:8001`. Check the configuration: `docker compose -p code101-ms config --quiet` prints nothing and ends without an error when `.env` and `docker-compose.yml` are valid.

## 5. Run it
Folder for every step: the project folder (section 3). Shell: PowerShell on Windows, a terminal on macOS and Linux. On macOS and Linux write `python3` where this README writes `python` if `python` is not found.

1. Make sure Docker is running (Windows and macOS: the whale icon says "Engine running"). Check: `docker version` prints both `Client:` and `Server:`.
2. Create the environment file (section 4): `Copy-Item .env.example .env` (macOS and Linux: `cp .env.example .env`). Check: the file `.env` exists next to `.env.example`.
3. Build and start everything: `docker compose -p code101-ms up -d --build --wait`. The first run downloads images and NuGet packages and takes several minutes; Keycloak needs about a minute to import its realm. You see lines like (typical, wording differs between Compose versions) `Container code101-ms-keycloak-1  Healthy` and finally `Container code101-ms-gateway-1  Healthy`, and the command returns without an error.
4. List the containers: `docker compose -p code101-ms ps`. You see seven running services, `db`, `keycloak`, `rabbitmq`, `teams-service`, `tasks-service`, `notifications-service` and `gateway`, all with the status `healthy`; only `gateway`, `keycloak`, `db` and `rabbitmq` show a port (`127.0.0.1:...`).
5. Ask the gateway if it is alive (Windows PowerShell: write `curl.exe`, because `curl` is an alias of another command; macOS and Linux: `curl`): `curl.exe -s http://127.0.0.1:8000/health`. You see exactly `{"status":"ok","version":"1.0.0","database":"up"}`.
6. Look around: `python scripts/call.py --as alice GET /v1/teams` prints `HTTP 200 OK` and a JSON page with two teams, `Mobile Team` and `Platform Team`. Broker UI: open `http://127.0.0.1:15672` and sign in with `tasksteams` / `tasksteams_mq_local_only` (the values of `RABBITMQ_USER` and `RABBITMQ_PASSWORD`). Delete a team through a saga: `python scripts/saga.py demo` prints the line `saga ended: completed` followed by `team after the saga: 404` and `project after the saga: 404`.
7. Observability (optional, adds three containers): open `.env` in an editor and change the two lines `COMPOSE_PROFILES=` to `COMPOSE_PROFILES=observability` and `OTEL_EXPORTER_OTLP_ENDPOINT=` to `OTEL_EXPORTER_OTLP_ENDPOINT=http://otel-collector:4317`. Windows one-liner: `(Get-Content .env) -replace '^COMPOSE_PROFILES=$', 'COMPOSE_PROFILES=observability' -replace '^OTEL_EXPORTER_OTLP_ENDPOINT=$', 'OTEL_EXPORTER_OTLP_ENDPOINT=http://otel-collector:4317' | Set-Content .env`; macOS and Linux: `sed -i.bak -e 's|^COMPOSE_PROFILES=$|COMPOSE_PROFILES=observability|' -e 's|^OTEL_EXPORTER_OTLP_ENDPOINT=$|OTEL_EXPORTER_OTLP_ENDPOINT=http://otel-collector:4317|' .env`. Run step 3 again. Jaeger is at `http://127.0.0.1:16686`, Prometheus at `http://127.0.0.1:9090`; `docker compose -p code101-ms ps` now lists ten services.

## 6. Check it works
The platform conformance script is the judge (folder: the project folder; it needs the stack from section 5 and Python only):

```text
python scripts/conformance.py
```
Expected output, 18 lines and a summary (the uuids differ on every run):
```text
PASS  keycloak discovery (issuer matches, PKCE S256 offered)
PASS  token for alice (iss, aud tasks-api, sub, role admin, three scopes)
PASS  token for bob (role member only)
PASS  postgres reachable (127.0.0.1:5432 answers the Postgres protocol)
PASS  health (200, status ok, no token needed)
PASS  me (alice is admin, RateLimit headers present)
PASS  create team (201, Location and ETag set, team <uuid>)
PASS  create project (201, project <uuid>)
PASS  create task with Idempotency-Key (created once, replay returned the same task, other body gave 422)
PASS  get task with ETag (ETag "1", If-None-Match gave 304)
PASS  update with If-Match (200, version 1 -> 2)
PASS  stale If-Match gives 412 (stale If-Match gave 412, missing If-Match gave 428)
PASS  cursor pagination (2 + 1 tasks, no overlap, last page has nextCursor null)
PASS  401 without token (401 problem details with a Bearer challenge)
PASS  403 for member on admin route (bob (member) gets 403 on the audit log and on creating a team)
PASS  problem details shape (422 with errors[/name], 404 with type, title and status)
PASS  audit log (task create and update are in the audit trail)
PASS  cleanup (team deleted, then 404)
18 passed, 0 failed
```
The exit code is 0 when all pass. A line starting `FAIL` names the check and what it expected; see the troubleshooting table. The contract tests (chapter 7) need the .NET SDK: `dotnet test tests/ContractTests/ContractTests.csproj --nologo` ends with a summary starting `Passed!`.

## 7. Stop and clean up
Docker is temporary on your machine: remove what you started when you are done (folder: the project folder).
1. Remove containers, network and volumes (this deletes the database and broker data): `docker compose -p code101-ms down -v --remove-orphans`. You see every container and the network `tasksteams-net` as `Removed`.
2. Remove the images built for this capstone: `docker image rm code101/ms-gateway:1.0 code101/ms-teams-service:1.0 code101/ms-tasks-service:1.0 code101/ms-notifications-service:1.0`. You see four `Untagged:` lines.
3. Optional, free the disk used by the downloaded base images: `docker image prune -a` asks for confirmation and removes every image no container uses, including images of other projects.
4. Delete the file `.env` (it only holds demo values): Windows `Remove-Item .env`; macOS and Linux `rm .env`.

To pause without losing data use `docker compose -p code101-ms stop`, and `docker compose -p code101-ms start` to continue.

## 8. Troubleshooting
| What you see (typical wording) | Cause | Fix |
|--------------------------------|-------|-----|
| `Bind for 127.0.0.1:8000 failed: port is already allocated` (or 8180, 5432, 15672) | another program or another backend stack uses the port | section 4, table "Ports": find it, stop it, run step 3 again |
| `error during connect` ... `dockerDesktopLinuxEngine` or `Cannot connect to the Docker daemon` | Docker Desktop is not running | start Docker Desktop, wait for "Engine running", run `docker version` |
| `docker: command not found` or `docker is not recognized` | the terminal was open before the install | close the terminal and open a new one |
| `up --wait` ends with `container code101-ms-keycloak-1 is unhealthy` or `dependency failed to start` | Keycloak imports its realm on the first start and a small machine is slow | run the same `up -d --build --wait` command again; follow `docker compose -p code101-ms logs -f keycloak` until `Listening on` appears |
| in PowerShell `curl` prints a security warning or an object table | `curl` is an alias of `Invoke-WebRequest` | write `curl.exe` |
| `python` opens the Microsoft Store (Windows) or `command not found` | the App execution alias or no Python | install Python (section 2), open a new terminal; on macOS and Linux use `python3` |
| `database "teams" does not exist`, `bad interpreter` or `syntax error: unexpected end of file` in the `db` log | `db/init/00-init.sh` has Windows line endings (CRLF); Linux containers need LF | convert the file to LF (commands below the table), then `docker compose -p code101-ms down -v --remove-orphans` and step 3 |
| `password authentication failed for user "teams_app"` in a service log | `.env` changed after the first start; the roles were created with the old passwords | `docker compose -p code101-ms down -v --remove-orphans`, then step 3 |
| the script says `Cannot reach` or `Connection refused` | the stack is not up, or you changed `GATEWAY_PORT` or `KEYCLOAK_PORT` | `docker compose -p code101-ms ps`; set `BASE_URL` (section 4) |
| `401` with `The access token is invalid or has expired.` | a token is valid for 5 minutes | the scripts sign in on every call; for a token you saved, sign in again |
| `429 Too Many Requests` with `Retry-After` | the gateway allows 100 requests per 60 seconds per signed-in user (30 per address without a token) | wait the seconds in `Retry-After` |
| a browser shows a CORS error from `http://localhost:3000` | the gateway allows only the origins in its `Cors:Origins` (`http://localhost:4200`, `http://localhost:5173`) | add `Cors__Origins__0: "http://localhost:3000"` and `Cors__Origins__1: "http://localhost:4200"` under `environment:` of `gateway` in `docker-compose.yml`, then `docker compose -p code101-ms up -d gateway` |
| `503` with `Retry-After: 5` | a service behind the gateway is down or its circuit breaker is open | `docker compose -p code101-ms ps`, start the service, wait 15 seconds |
| a build stops with `exit code 137` | Docker ran out of memory | section 2, Docker Desktop settings |
| `FAIL  postgres reachable` | nothing answers on `127.0.0.1:5432` (port changed, or `db` not healthy) | `docker compose -p code101-ms ps`; set `POSTGRES_PORT` in your shell to the port in `.env` |

Convert `db/init/00-init.sh` to Unix line endings (folder: the project folder):
```powershell
(Get-Content db\init\00-init.sh -Raw) -replace "`r`n", "`n" | Set-Content -NoNewline db\init\00-init.sh
```
On macOS and Linux: `sed -i.bak 's/\r$//' db/init/00-init.sh`. Check: after `down -v --remove-orphans` and step 3, `docker compose -p code101-ms logs db` has no `bad interpreter` line. A repository clone made with the shipped `.gitattributes` already has LF; the problem appears when a tool converted the file.

## 9. Pairing with the clients
The gateway serves the contract on `http://localhost:8000`, the address every platform client expects, with the same Keycloak realm `tasksteams`, issuer, audience `tasks-api` and role claims as the other backends.

| Client | How it pairs |
|--------|--------------|
| [web-angular](../web-angular/README.md) | Unchanged: `API_BASE_URL` stays `http://localhost:8000`; the gateway's CORS allows `http://localhost:4200` |
| [web-react](../web-react/README.md) | Unchanged; CORS allows `http://localhost:5173` |
| [mobile-flutter](../mobile-flutter/README.md) | Unchanged; an emulator reaches the host as `10.0.2.2` (Android) and needs `adb reverse` for port 8180, as with every backend |
| [desktop-c](../desktop-c/README.md), [desktop-cpp](../desktop-cpp/README.md) | Unchanged: they speak to the same URL |
| Authentik instead of Keycloak ([Authentik guide](../../tutorials/authentik/GUIDE.md)) | The same environment variables switch the identity provider on the gateway and every service: `Auth__Issuer`, `Auth__MetadataAddress`, `Auth__Audience` |

What a client may notice that it would not notice on the monolith: a `503` with `Retry-After` when a service is down (retry politely), `X-Saga-Id` on a team `DELETE`, the `ETag` of a project changing when a deletion saga holds and releases it, and the extra endpoints `GET /v1/notifications` and `GET /v1/admin/sagas`. A team `DELETE` answers `204` although the saga can still compensate it, and `GET /v1/audit-log` without `entityType` is answered by teams-service only. [CONTRACT-NOTES.md](CONTRACT-NOTES.md) lists every difference.

## 10. Monolith or microservices? A decision guide
Start from the question, not from the fashion. Each row compares the two capstones that implement the same contract.

| Question | If the answer is yes | Lean toward |
|----------|----------------------|-------------|
| Do separate teams need to deploy and release parts of the system on their own schedule? | The monolith forces one release train | **microservices** |
| Must one part scale, fail or be patched without the others (a very different load profile, a different SLA)? | A monolith scales and fails as one | **microservices** |
| Do parts have different security, compliance or data-residency rules that a process boundary makes easier to prove? | Separate databases and credentials | **microservices** |
| Can the whole team sit around one codebase, and does the load fit one machine and one database? | One deployable, one transaction, one log | **monolith** |
| Is a change that touches teams, tasks and notifications at once common? | In a monolith it is one commit and one transaction; here it is three services, a saga and a contract test | **monolith** |
| Do you need cross-entity queries, reports and strong read-your-writes everywhere? | A join is cheap in one database and a project in many | **monolith** |
| Can you run and watch a broker, a gateway, a collector and several databases (alerts, runbooks, someone on call)? | If not, the failure modes arrive before the skills | **monolith** |
| Are the module boundaries still moving? | Wrong boundaries are cheap to move inside one process and expensive across a network | **monolith** |

What the split costs, from this capstone (you measure the numbers yourself in chapter 7, Step 9): more processes and connections, one more network hop per request, eventual consistency between services (the team exists before tasks-service hears about it), a saga instead of a transaction for team deletion, a contract test for every message, and an operations surface that needs a runbook. What it buys: independent deployment, independent failure (tasks-service keeps serving known teams while teams-service is down), per-service credentials, and boundaries a compiler cannot erase.

A sensible path: build the [modular monolith](../backend-monolith/README.md) first, keep its module boundaries honest (its architecture tests exist for that), and cut along those seams only when a row above says yes. This capstone is what the cut looks like, with the bill attached.

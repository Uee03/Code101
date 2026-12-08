# Backend Go: the Tasks and Teams API in Go

You will build a Go service that implements the whole [platform contract](../platform/README.md): all 27 operations, RFC 9457 problem details, ETag and `If-Match`, keyset pagination, idempotency keys, Keycloak token validation with roles and scopes, rate limits and an audit trail written by the database. At the end the service runs in a small, non-root Docker container next to PostgreSQL and Keycloak and passes the platform's conformance script (`18 passed, 0 failed`), so every web client works with it, and so does the Flutter app.

<!-- requirements-link -->
**What to install:** every tool, SDK, package and Docker image this capstone needs is listed in [REQUIREMENTS.md](REQUIREMENTS.md).

<!-- verify-status:start -->
> **Verification (generated from the verify record):** 7 of 7 labs pass. Last run 2026-11-23, Windows 11. A lab counts as verified when its code ran in a clean folder and printed what the lesson shows. Live state: [VERIFY-STATUS](../../docs/VERIFY-STATUS.md).
<!-- verify-status:end -->

| Part | Where | Chapter | Time |
|------|-------|---------|------|
| Design | [TDD.md](TDD.md): requirements R-01 to R-21, diagrams, security design, phase plan | all | 25 min |
| Skeleton | config, router, problem details, validation, graceful shutdown | [01](tutorials/phase-1-skeleton/01-skeleton.md) | 90 min |
| Data | `pgxpool`, the store, teams, members, projects | [02](tutorials/phase-2-data/02-store-and-teams.md) | 120 min |
| Data | tasks, stored functions, comments, audit trail | [03](tutorials/phase-2-data/03-tasks-and-procedures.md) | 120 min |
| Data | idempotency keys | [04](tutorials/phase-2-data/04-idempotency.md) | 60 min |
| Identity | Keycloak JWT validation, JWKS cache, roles and scopes | [05](tutorials/phase-3-identity/05-jwt-and-roles.md) | 120 min |
| Run and ship | multi-stage Dockerfile, Compose override, healthcheck | [06](tutorials/phase-4-run-and-ship/06-docker.md) | 90 min |
| Hardening | rate limits, headers, CORS, body limit, logging, OWASP walk-through | [07](tutorials/phase-5-hardening/07-hardening.md) | 120 min |
| Terms | [GLOSSARY.md](GLOSSARY.md) | | |

**Diagram 1: system context.** Open [diagrams/01-system-context.drawio](diagrams/01-system-context.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it:
- Dashed grey box: the clients outside the stack (Angular on 4200, React on 5173, the Flutter app, `curl` and `scripts/conformance.py`).
- Blue box `backend-go` (port 8000): the service you build. Green: the platform's Keycloak (port 8180) and PostgreSQL 17 (port 5432).
- Solid arrow "bearer token": clients call the API with an access token. Dashed arrow "PKCE sign-in": web and mobile clients sign in at Keycloak. "JWKS keys": the API downloads Keycloak's public signing keys. "SQL as tasks_app": the API talks to PostgreSQL as the limited role `tasks_app`.

Inside the service: `cmd/api` wires `internal/http` (routes, middleware, DTOs), `internal/store` (every SQL statement), `internal/auth` (JWT and JWKS), `internal/problem` and `internal/config` (TDD section 4, diagram 3).

## What to install

Install these on your computer once. After each install close the terminal and open a new one, because an open terminal does not see new programs. Commands: Windows = PowerShell, macOS = Terminal, Linux = Debian or Ubuntu with `apt`.

| Tool and version | Why you need it | Install | Check it, expected output | Download |
|------------------|-----------------|---------|---------------------------|----------|
| **Docker Desktop** with Engine 29.9.3 and Compose v5.7.0 (any 29.x and Compose 5.x works), Linux containers | Runs PostgreSQL, Keycloak and the finished API container. Needed from chapter 02 on. | Windows: `wsl --install`, restart, then `winget install --id Docker.DockerDesktop -e`. macOS: `brew install --cask docker`. Linux: install Docker Engine and the Compose plugin from the page in the next column (not inside WSL) | `docker --version` prints `Docker version 29.9.3, build ...`; `docker compose version` prints `Docker Compose version v5.7.0`; `docker info` prints a long report and no `error` line | https://docs.docker.com/desktop/setup/install/windows-install/ , https://docs.docker.com/desktop/setup/install/mac-install/ , https://docs.docker.com/engine/install/ |
| **Git** 2.x (optional: only to clone the repository; you can download the zip instead) | Gets the repository | Windows: `winget install --id Git.Git -e --source winget`. macOS: `brew install git`. Linux: `sudo apt install git` | `git --version` prints `git version 2.` followed by numbers | https://git-scm.com/downloads |
| **Go 1.27.4** | Chapters 01 to 05 and the exercises build and run the service on your computer. The Docker route (chapters 06 and 07) builds inside the container and needs no Go on your computer. | Windows: `winget install --id GoLang.Go -e`. macOS: `brew install go`. Linux: download the archive for your CPU from https://go.dev/dl/ and follow https://go.dev/doc/install | `go version` prints `go version go1.27.4 ...`. Go 1.21 or newer also works: `go.mod` says `go 1.27.4`, so Go downloads that toolchain on first use and prints `go: downloading go1.27.4` | https://go.dev/doc/install |
| **Python 3.10 or newer** (the lessons were run with 3.15.2) | Runs `scripts/conformance.py` (standard library only; nothing to `pip install`) | Windows: `winget install --id Python.Python.3.13 -e`, or the installer from python.org with "Add python.exe to PATH" ticked. macOS: `brew install python`. Linux: `sudo apt install python3` | Windows: `python --version`. macOS and Linux: `python3 --version`. Both print `Python 3.` followed by numbers (3.10 or higher) | https://www.python.org/downloads/ |
| **curl** 8.x | Calls the API in every chapter | Windows 10 and 11 include `curl.exe`. macOS includes `curl`. Linux: `sudo apt install curl` | Windows: `curl.exe --version`. macOS and Linux: `curl --version`. Prints `curl 8.` followed by numbers | https://curl.se/download.html |

Notes:
- **PowerShell and curl.** In Windows PowerShell 5.1 type `curl.exe`, never `curl`: plain `curl` is an alias of `Invoke-WebRequest` and fails with `Cannot process command because of one or more missing mandatory parameters: Uri.` Everything below that says `curl` means `curl.exe` on Windows. On macOS and Linux type `python3` where the chapters say `python`.
- **Docker Desktop settings (Windows).** Open Docker Desktop, then Settings, General: "Use the WSL 2 based engine" must be ticked. Docker Desktop on Windows needs at least 8 GB RAM and virtualization enabled in the firmware. Start Docker Desktop before every session and wait until the whale icon says "Engine running".
- **Docker Desktop settings (macOS).** Settings, Resources: at least 4 GB of memory.
- **Editor.** No extension is required. Any editor works; if you use VS Code the Go extension (`golang.go`) adds completion, and `hediet.vscode-drawio` opens the `.drawio` diagrams.
- **Disk.** About 3 GB for the images (`postgres:17-alpine`, `quay.io/keycloak/keycloak:26.8.2`, `golang:1.27.4-alpine3.24`, `gcr.io/distroless/static-debian13:nonroot`) and the build cache.

## Get the code

The finished project of every phase is in the repository and in one zip. Pick one way.

**A. The zip (no Git needed).** The zip is `packs/backend-go.zip` in the repository (download the repository as a zip from https://github.com/Uee03/Code101 and open its `packs` folder). Unzip it once.

PowerShell (folder: the one that contains `packs`):
```powershell
Expand-Archive -Path packs\backend-go.zip -DestinationPath $HOME\code101
```
macOS or Linux (folder: the one that contains `packs`):
```bash
unzip packs/backend-go.zip -d ~/code101
```
The result is the folder `code101/backend-go/` with one folder per phase: `phase-1-skeleton`, `phase-2-data`, `phase-3-identity`, `phase-4-run-and-ship`, `phase-5-hardening`. The finished project is `backend-go/phase-5-hardening/07-hardening/code`.

**B. Clone the repository.**
```bash
git clone https://github.com/Uee03/Code101.git
cd Code101
```
The same folders are in `capstones/backend-go/source/` (so the finished project is `capstones/backend-go/source/phase-5-hardening/07-hardening/code`).

Each phase folder contains the whole project as it is at the end of that phase, including byte-identical copies of the platform files (`docker-compose.yml`, `.env.example`, `db/`, `keycloak/`, `scripts/conformance.py`). You may start at any phase; the chapters tell you which folder to open. The platform files are never edited.

## Configure

1. Open a terminal in the folder `07-hardening/code` (or in the `code` folder of the chapter you work on).
2. Create your own settings file from the template. `.env.example` is committed to Git with fake, disposable values; `.env` is ignored by Git so a real secret can never be committed by accident.

   PowerShell:
   ```powershell
   Copy-Item .env.example .env
   ```
   macOS or Linux:
   ```bash
   cp .env.example .env
   ```
3. You do not have to change anything in `.env` for local practice. The file (the same text is explained line by line in chapter 02):
   ```text
   # Disposable local practice only. Never reuse these values for a real system.
   POSTGRES_DB=tasksteams
   POSTGRES_USER=tasks_admin
   POSTGRES_PASSWORD=tasks_admin_local_only
   POSTGRES_PORT=5432
   KEYCLOAK_ADMIN=kcadmin
   KEYCLOAK_ADMIN_PASSWORD=kcadmin_local_only
   KEYCLOAK_PORT=8180
   TASKS_NETWORK=tasksteams-net
   ```

| Variable of `.env` (read by Docker Compose) | Default | Change it? |
|---------------------------------------------|---------|------------|
| `POSTGRES_DB`, `POSTGRES_USER`, `POSTGRES_PASSWORD` | `tasksteams`, `tasks_admin`, `tasks_admin_local_only` | No. The role the API uses (`tasks_app`, password `tasks_app_local_only`) is created by `db/schema.sql`, not by these |
| `POSTGRES_PORT` | `5432` | No. The conformance script and the host-run API expect 5432 |
| `KEYCLOAK_ADMIN`, `KEYCLOAK_ADMIN_PASSWORD` | `kcadmin`, `kcadmin_local_only` | No. Only the Keycloak admin console (http://localhost:8180) uses them |
| `KEYCLOAK_PORT` | `8180` | No. Tokens carry the issuer `http://localhost:8180/realms/tasksteams` |
| `TASKS_NETWORK` | `tasksteams-net` | No. Clients and the platform stack use the same network name |

Settings of the API itself are environment variables. In the container, `docker-compose.override.yml` sets them; with `go run` the defaults below apply. All are optional for local use:

| Variable | Default | Meaning | Change it? |
|----------|---------|---------|------------|
| `LISTEN_ADDR` | `127.0.0.1:8000` (`0.0.0.0:8000` in the image) | address of the API | Only if port 8000 is taken, and then clients must use the new port |
| `DATABASE_URL` | `postgres://tasks_app:tasks_app_local_only@127.0.0.1:5432/tasksteams` (host `db` in Compose) | PostgreSQL connection | No (production: a secret store) |
| `PUBLIC_URL` | `http://localhost:8000` | base of the `Location` headers | No |
| `KEYCLOAK_ISSUER` | `http://localhost:8180/realms/tasksteams` | the `iss` a token must carry | No |
| `KEYCLOAK_AUDIENCE` | `tasks-api` | the `aud` a token must contain | No |
| `KEYCLOAK_JWKS_URL` | `http://127.0.0.1:8180/realms/tasksteams/protocol/openid-connect/certs` (`http://keycloak:8080/...` in Compose) | where signing keys are downloaded | No |
| `CORS_ORIGINS` | `http://localhost:4200,http://localhost:5173` | browser origins allowed to call the API (`*` is refused at start-up) | Add your own origin if a web client runs on another port |
| `RATE_LIMIT_PER_MINUTE`, `RATE_LIMIT_ANONYMOUS_PER_MINUTE` | `100`, `30` | request budgets per user and per address | No |
| `MAX_BODY_BYTES` | `1048576` | request body limit (1 MiB) | No |
| `LOG_LEVEL`, `LOG_FORMAT` | `info`, `text` (`json` in the image) | logging | `LOG_LEVEL=debug` for more detail |

Clients choose this backend with their `API_BASE_URL` (default `http://localhost:8000`).

### Ports

These ports on your computer are all bound to `127.0.0.1` (diagram 2 in the TDD shows where they lead):

| Port | Used by | If it is taken |
|------|---------|----------------|
| 8000 | the API (one backend at a time) | find the program, stop it (below) |
| 8180 | Keycloak | find the program, stop it |
| 5432 | PostgreSQL | stop your own PostgreSQL or the Databases-track lab |

Find who uses a port. Windows PowerShell (replace 8000 with the port):
```powershell
Get-NetTCPConnection -LocalPort 8000 -State Listen | Select-Object LocalPort, OwningProcess
Get-Process -Id <the OwningProcess number>
```
macOS or Linux:
```bash
lsof -nP -iTCP:8000 -sTCP:LISTEN
```
Stop that program (Ctrl+C in its terminal, or `docker ps` and `docker stop <name>` when it is a container). If the platform capstone's stack is running, stop it first: in its folder run `docker compose -p platform down -v --remove-orphans`. It uses the same ports and the same network name `tasksteams-net`.

## Run it

All steps run in the folder `07-hardening/code`, after "Configure" above.

1. Start Docker Desktop and wait for "Engine running". Check:
   ```bash
   docker info
   ```
   Expected: a long report; no line starting with `ERROR`.
2. Build and start the whole stack (PostgreSQL, Keycloak and the API):
   ```bash
   docker compose -p tasksteams up -d --build --wait
   ```
   `-p tasksteams` names the Compose project, `-d` runs in the background, `--build` builds the API image, `--wait` returns when every container is healthy. The first run downloads the images and Keycloak takes up to a minute. Expected last lines:
   ```text
    Container tasksteams-keycloak-1 Healthy
    Container tasksteams-db-1 Healthy
    Container tasksteams-api-1 Healthy
   ```
3. Look at the containers:
   ```bash
   docker compose -p tasksteams ps
   ```
   Expected: one row per container. Compose prints more columns (`NAME`, `IMAGE`, `COMMAND`, `CREATED`); these are the three that matter, and the times differ:
   ```text
   SERVICE    STATUS                    PORTS
   api        Up 3 seconds (healthy)    127.0.0.1:8000->8000/tcp
   db         Up 29 seconds (healthy)   127.0.0.1:5432->5432/tcp
   keycloak   Up 29 seconds (healthy)   127.0.0.1:8180->8080/tcp
   ```
4. Call the API:
   ```bash
   curl -s -w "\nHTTP %{http_code}\n" http://127.0.0.1:8000/health
   ```
   (Windows: `curl.exe`.) Expected:
   ```text
   {"status":"ok","version":"1.0.0","database":"up"}
   HTTP 200
   ```

**Develop on the host instead.** Chapters 01 to 05 run the API with `go run` and only the infrastructure in Docker. In the same folder:
```bash
docker compose -p tasksteams up -d --wait db keycloak
go run ./cmd/api
```
Expected: the first command ends with the lines `Container tasksteams-db-1 Healthy` and `Container tasksteams-keycloak-1 Healthy` (in either order), then the API prints a line containing `msg=listening addr=127.0.0.1:8000`. Open a second terminal for `curl`. Stop the API with Ctrl+C: it logs `msg="shutting down"` and `msg=stopped`.

## Check it works

In a second terminal, in the same folder, with the stack from "Run it" running:
```bash
python scripts/conformance.py
```
(macOS and Linux: `python3`.) Expected: 18 lines that start with `PASS`, then the last line. The ids after `team` and `project` differ on your machine:
```text
PASS  keycloak discovery (issuer matches, PKCE S256 offered)
PASS  token for alice (iss, aud tasks-api, sub, role admin, three scopes)
PASS  token for bob (role member only)
PASS  postgres reachable (127.0.0.1:5432 answers the Postgres protocol)
PASS  health (200, status ok, no token needed)
PASS  me (alice is admin, RateLimit headers present)
PASS  create team (201, Location and ETag set, team ed596e4a-000c-4522-bac3-28d28837d8a1)
PASS  create project (201, project 00b7a534-49fd-4497-98d9-a9a39fafc54e)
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
The conformance numbers of the earlier phases (you can run the script after each phase, with PostgreSQL and Keycloak from the platform stack running; chapters 01 to 04 say how):

| Phase | Pack folder (in the zip) | Chapters | Conformance of that phase |
|-------|--------------------------|----------|---------------------------|
| 1 Skeleton | `backend-go/phase-1-skeleton/` | 01 | 6 passed, 12 failed |
| 2 Data | `backend-go/phase-2-data/` | 02, 03, 04 | 6 passed, 12 failed (the development sign-in stand-in cannot satisfy token checks) |
| 3 Identity | `backend-go/phase-3-identity/` | 05 | 17 passed, 1 failed (`me` needs the rate limit headers) |
| 4 Run and ship | `backend-go/phase-4-run-and-ship/` | 06 | 17 passed, 1 failed |
| 5 Hardening | `backend-go/phase-5-hardening/` | 07 | **18 passed, 0 failed** |

## Stop and clean up

Docker is temporary: this deletes the containers, the database volume, the network and the image built here. In the folder `07-hardening/code`:
```bash
docker compose -p tasksteams down -v --remove-orphans --rmi local
```
Expected: lines ending in `Removed` for the three containers, the volume `tasksteams_pg_data`, the image `tasksteams-api:latest` and the network `tasksteams-net`. Check that nothing is left:
```bash
docker ps -a
docker volume ls
docker network ls
```
None of the lists contains a name that starts with `tasksteams`. If you ran the API with `go run`, stop it with Ctrl+C first. You may also delete your `.env` (`Remove-Item .env` or `rm .env`); it is recreated from `.env.example`.

## Troubleshooting

| Symptom or message | Cause | Fix |
|--------------------|-------|-----|
| `ports are not available: exposing port TCP 127.0.0.1:8000 -> 127.0.0.1:0: listen tcp4 127.0.0.1:8000: bind: Only one usage of each socket address ...` (or port 5432, 8180) | Another program already listens on that port | Find and stop it (see [Ports](#ports) above); stop the platform stack if it is running |
| `fatal: listen tcp 127.0.0.1:8000: bind: ...` when you run `go run ./cmd/api` | A container `tasksteams-api-1` or an older `go run` owns port 8000 | `docker compose -p tasksteams stop api`, or Ctrl+C in the other terminal |
| Docker commands fail with `failed to connect to the docker API` or `error during connect` (typical message) | Docker Desktop is not running | Start Docker Desktop, wait for "Engine running", repeat |
| `docker compose up --wait` seems to hang, or ends with `container tasksteams-keycloak-1 is unhealthy` (typical message) | Keycloak needs up to a minute on the first start, longer on a slow disk or with too little memory | Wait; if it fails run `docker compose -p tasksteams logs keycloak`, give Docker more memory (macOS: at least 4 GB in Settings, Resources; Windows: the computer needs 8 GB RAM) and run the same `up` command again |
| `level=warning msg="The \"POSTGRES_DB\" variable is not set. Defaulting to a blank string."` | There is no `.env` next to `docker-compose.yml` | Create it: `Copy-Item .env.example .env` (PowerShell) or `cp .env.example .env` |
| Changed `db/schema.sql` has no effect | The database scripts run only on an empty volume | `docker compose -p tasksteams down -v --remove-orphans`, then `up` again |
| `Cannot process command because of one or more missing mandatory parameters: Uri.` | PowerShell 5.1 alias `curl` | Type `curl.exe` |
| `{"type":".../bad-request",...,"detail":"The request body is not valid JSON."}` although the JSON looks right | PowerShell 5.1 removes the double quotes inside `-d '{"name":""}'` | Put the body in a file and use `--data-binary @file` (the chapters ship such files in `requests/`) |
| `401` with `The access token is invalid or expired.` | The access token lives 5 minutes in this realm, or the clock of your computer is wrong by more than 30 seconds | Request a new token (chapter 05, step 1); fix the clock |
| `429` with `Retry in 60 seconds.` | More than 30 requests in a minute without a token (100 with one) | Wait 60 seconds |
| A browser blocks the web client with a CORS error | The page origin is not in `CORS_ORIGINS` | Use `http://localhost:4200` or `http://localhost:5173`, or add the origin to `CORS_ORIGINS` and restart the API |
| `go: downloading go1.27.4` and a pause on the first `go` command | Your Go is older than `go.mod` asks for; Go fetches the exact toolchain | Wait once; or install Go 1.27.4 |
| `python scripts/conformance.py` prints `FAIL` lines about Keycloak or Postgres | The stack is not running or not healthy yet | `docker compose -p tasksteams ps`; all three must be `healthy` |

## Where to start

1. Read the [TDD](TDD.md) sections 3, 4, 6 and 7 (about 25 minutes).
2. Open [chapter 01](tutorials/phase-1-skeleton/01-skeleton.md) and do the seven chapters in order. The text of a chapter shows every new or changed file in full and names the files that did not change.
3. Optional: run "Run it" and "Check it works" above first to see the finished result, then clean up and start chapter 01.

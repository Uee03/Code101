# Backend ASP.NET Core: the Tasks and Teams API in C#

You will build the whole [platform contract](../platform/README.md) (27 operations) as an **ASP.NET Core 11** service: **FastEndpoints** (one class per operation), **EF Core 11 with Npgsql**, the platform's Postgres **stored functions**, **Keycloak** token validation and a non-root **Docker** image. At the end you have a service in a container next to Postgres and Keycloak, and `python scripts/conformance.py` prints `18 passed, 0 failed` against it. That makes it one of four interchangeable backends (Python, ASP.NET, Go, Rust): every web or mobile client works with it unchanged.

<!-- requirements-link -->
**What to install:** every tool, SDK, package and Docker image this capstone needs is listed in [REQUIREMENTS.md](REQUIREMENTS.md).

<!-- verify-status:start -->
> **Verification (generated from the verify record):** 5 of 5 labs pass. Last run 2026-12-07, Windows 11. A lab counts as verified when its code ran in a clean folder and printed what the lesson shows. Live state: [VERIFY-STATUS](../../docs/VERIFY-STATUS.md).
<!-- verify-status:end -->

| Chapter | What you build | Time | Conformance at the end |
|---------|----------------|------|------------------------|
| [01 The ASP.NET Core skeleton](tutorials/phase-1-skeleton/01-skeleton.md) | Solution, FastEndpoints, `/health`, problem details, validation errors | 90 min | not run (needs the stack); `/health` checked with `curl.exe` |
| [02 Data access](tutorials/phase-2-data/02-data-access.md) | All 27 operations on EF Core, stored functions, ETag, `If-Match`, cursors, filters, idempotency | 150 min | 15 passed, 3 failed |
| [03 Identity](tutorials/phase-3-identity/03-identity.md) | Keycloak tokens, scopes, realm roles, team membership (404 and 403) | 90 min | 17 passed, 1 failed |
| [04 Run and ship](tutorials/phase-4-run-and-ship/04-run-and-ship.md) | Multi-stage non-root image, Compose override on the platform network | 75 min | 17 passed, 1 failed |
| [05 Hardening](tutorials/phase-5-hardening/05-hardening.md) | OWASP API Top 10 walk-through, rate limits, headers, CORS, logging | 75 min | **18 passed, 0 failed** |

Design: [TDD.md](TDD.md) (requirements, five draw.io diagrams, API and security design) and [GLOSSARY.md](GLOSSARY.md). System picture: [diagrams/01-system-context.drawio](diagrams/01-system-context.drawio) and [diagrams/02-containers-and-network.drawio](diagrams/02-containers-and-network.drawio) (open with the VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net); both are explained in TDD section 4.

## What to install

Install these once, then open a **new** terminal (an old one does not see new programs). The lessons use PowerShell on Windows 11 and Terminal on macOS and Linux.

| Tool | Version the lessons use | Why you need it | Install | Check (expected output) | Download |
|------|-------------------------|-----------------|---------|-------------------------|----------|
| Docker Desktop (Linux containers, Compose v2 included) | Docker 29.9.3, Compose 5.7.0 | Runs Postgres 17, Keycloak 26.8.2 and the API image | Windows: `winget install -e --id Docker.DockerDesktop`. macOS: `brew install --cask docker-desktop`. Linux: Docker Engine from the official page (not inside a WSL distribution) | `docker --version` prints `Docker version 29.9.3, build 5457199` (or newer); `docker compose version` prints `Docker Compose version v5.7.0` (or newer) | https://docs.docker.com/desktop/setup/install/windows-install/ , https://docs.docker.com/desktop/setup/install/mac-install/ , https://docs.docker.com/engine/install/ |
| Python | 3.10 or newer | Runs `scripts/conformance.py`, `scripts/call.py` and `scripts/show_token.py` (standard library only, nothing to `pip install`) | Windows: `winget install -e --id Python.Python.3.12` or the installer from python.org. macOS: `brew install python`. Debian and Ubuntu: `sudo apt install python3` | `python --version` prints `Python 3.10.0` or higher (on Linux and macOS write `python3` here and in every command below) | https://www.python.org/downloads/ |
| .NET SDK | 11.0.100 or any later 11.0 SDK (`global.json` pins `11.0.100` with `rollForward: latestFeature`) | Builds the API on your computer (chapters 01 to 03, 05 exercise, and debugging). The Docker build in chapters 04 and 05 has its own SDK image | Windows: `winget install Microsoft.DotNet.SDK.11`. macOS and Linux: follow [C# 101 lesson 01](../../tutorials/csharp/101-zero-to-hero/phase-1-foundations/01-hello-csharp.md) (installer or `dotnet-install.sh --version 11.0.100`) | `dotnet --version` prints `11.0.100` (or a later `11.0.x`) | https://dotnet.microsoft.com/en-us/download/dotnet/11.0 |
| Git | any current release | Only to clone the repository; not needed if you use the zip | Windows: `winget install -e --id Git.Git`. macOS: `brew install git`. Debian and Ubuntu: `sudo apt install git` | `git --version` prints `git version 2.` and more | https://git-scm.com/downloads |
| curl | any (built in) | Calls the API in chapters 01 to 05 | Already installed on Windows 10 and later, macOS and most Linux | `curl.exe --version` (Windows) or `curl --version` prints `curl` and a version. **In Windows PowerShell always write `curl.exe`**: plain `curl` is an alias of `Invoke-WebRequest` | https://curl.se/download.html |

Not installed on your computer on purpose: Postgres and Keycloak (they run in Docker), the EF Core tools (`dotnet-ef`; there are no migrations) and any Node tooling (clients are other capstones). An editor is up to you; VS Code with the "C# Dev Kit" extension works, but no lesson depends on it.

**Docker Desktop on Windows 11.** Docker Desktop needs hardware virtualization switched on in the firmware and WSL 2 (`wsl --install -d Ubuntu-26.04`, then `wsl --update`, then restart); use the WSL 2 backend and Linux containers, which is the default. A machine with at least 8 GB of RAM is the minimum for Docker Desktop; to cap what WSL 2 may use, follow the optional Step 3 of [Docker 101 lesson 01](../../tutorials/docker/101-zero-to-hero/phase-1-containers/01-what-is-a-container.md). Open Docker Desktop once and wait until it says the engine is running before any `docker` command. Check with:

```powershell
docker info --format "{{.OSType}}"
```
Expected output: `linux`. If it prints an error instead, Docker Desktop is not running yet (see Troubleshooting).

Disk: the first image pull and build download about 1 GB (the .NET SDK image is the largest; it is not part of what you ship). Cleanup in "Stop and clean up" removes the containers, network, volume and your image; the base images stay cached.

## Get the code

The finished project is in the pack `packs/backend-dotnet.zip` of the Code101 repository, and the same files are in `capstones/backend-dotnet/source/`. It already contains the platform files (`db/`, `keycloak/`, `docker-compose.yml`, `scripts/conformance.py`, `openapi.yaml`), copied unchanged from the platform capstone.

1. In a terminal at the root of the repository, unzip the pack into a folder of your choice (`<unzipped>` in all chapters means this folder).
   Windows (PowerShell):
   ```powershell
   Expand-Archive -Path packs\backend-dotnet.zip -DestinationPath $HOME\code101-packs
   ```
   macOS and Linux:
   ```bash
   unzip packs/backend-dotnet.zip -d ~/code101-packs
   ```
   Expected result: the folder `<unzipped>/backend-dotnet/` with `phase-1-skeleton` to `phase-5-hardening`, each with a `PACK-README.md`.
2. Go to the finished project (chapter 05). Windows: `cd $HOME\code101-packs\backend-dotnet\phase-5-hardening\05-hardening\code`. macOS and Linux: `cd ~/code101-packs/backend-dotnet/phase-5-hardening/05-hardening/code`. In the repository itself the same folder is `capstones/backend-dotnet/source/phase-5-hardening/05-hardening/code`.
3. Check you are in the right place:
   ```powershell
   Get-ChildItem -Name global.json, docker-compose.yml, docker-compose.override.yml, .env.example
   ```
   (macOS and Linux: `ls global.json docker-compose.yml docker-compose.override.yml .env.example`.) Expected output: the four names, no error.

If you build the project yourself instead, start with chapter 01 in an empty folder; each chapter's pack is the whole project at the end of that chapter, so you can also start at any chapter.

## Configure

Three kinds of settings exist. You only have to touch the first one (create `.env`).

**1. `.env` (Docker Compose).** Compose reads `.env` next to `docker-compose.yml`. It is Git-ignored; the template `.env.example` is committed and holds fake local values only. Create it:
```powershell
Copy-Item .env.example .env
```
macOS and Linux: `cp .env.example .env`. Expected result: a file `.env` with the same eleven lines (a comment and the ten settings of the table). Do not commit it and do not reuse these passwords anywhere real.

| Variable | Default | What it does | Change it? |
|----------|---------|--------------|------------|
| `POSTGRES_DB` | `tasksteams` | Database name; the API connection string uses it | No |
| `POSTGRES_USER` | `tasks_admin` | Database administrator, used only by `psql` and backups, never by the API | No |
| `POSTGRES_PASSWORD` | `tasks_admin_local_only` | Its password. Postgres stores it when the volume is first created; changing it later has no effect until `down -v` | Only before the first start |
| `POSTGRES_PORT` | `5432` | Host port of Postgres (127.0.0.1 only) | No (see the ports table) |
| `KEYCLOAK_ADMIN` | `kcadmin` | Keycloak admin console user (http://localhost:8180) | No |
| `KEYCLOAK_ADMIN_PASSWORD` | `kcadmin_local_only` | Its password | Only before the first start |
| `KEYCLOAK_PORT` | `8180` | Host port of Keycloak; also part of the token issuer `http://localhost:8180/realms/tasksteams` | No |
| `TASKS_NETWORK` | `tasksteams-net` | Name of the Docker network shared by all services | No |
| `API_PORT` | `8000` | Host port of the API (127.0.0.1 only) | No |
| `TASKS_APP_PASSWORD` | `tasks_app_local_only` | Password of the limited database role `tasks_app` that the API uses. `db/schema.sql` creates the role with exactly this password | **Never**: it must equal the password in `db/schema.sql` |

**2. `docker-compose.override.yml` (the `api` service).** Compose merges it with `docker-compose.yml` by itself. It sets the API's database connection (`ConnectionStrings__Default`), the token issuer (`Auth__Issuer`), where the signing keys come from (`Auth__MetadataAddress`) and the container limits (read-only file system, no Linux capabilities). Chapter 04 shows it in full with a line-by-line explanation.

**3. `src/TasksApi/appsettings.json` (the .NET application).** Used when you run the API on your computer with `dotnet run`: URL `http://127.0.0.1:8000`, database `127.0.0.1:5432`, Keycloak `127.0.0.1:8180`, rate limits, CORS origins. Every key, its default and the environment variable that overrides it is in the table of [TDD section 8](TDD.md); chapter 05 step 6 shows the file in full. You do not edit it to follow this README.

**Ports.** All are published on `127.0.0.1` only (not reachable from other computers). Run one backend at a time; stop other Docker labs first.

| Host port | Used by | If it is already in use |
|-----------|---------|-------------------------|
| 8000 | The API (this capstone) | Stop the other backend or a second copy of this one |
| 8180 | Keycloak | Stop the other Keycloak |
| 5432 | Postgres | Stop another Postgres, often a Databases-track lab (`docker ps` lists containers) |

Find what listens on a port (example 8000). Windows PowerShell: `Get-NetTCPConnection -LocalPort 8000 -State Listen | Select-Object LocalPort, OwningProcess`, then `Get-Process -Id <OwningProcess>`; macOS and Linux: `lsof -i :8000`. Stop that program, or for a container `docker stop <name>`. Changing the ports is not part of this capstone: free the port instead.

## Run it

Folder for every command: the `code` folder from "Get the code" (the one with `global.json`).

1. **Create `.env`** (see Configure). Expected result: `.env` exists.
2. **Start Postgres, Keycloak and the API.** The first run builds the image (about 1 GB of downloads) and Keycloak needs about 30 seconds; `--wait` returns when all three are healthy.
   ```powershell
   docker compose -p backend up -d --build --wait
   ```
   Expected output ends with these lines (the BuildKit lines above them differ):
   ```text
    Image code101/tasksteams-backend-dotnet:1.0 Built
    Network tasksteams-net Created
    Volume backend_pg_data Created
    Container backend-db-1 Created
    Container backend-keycloak-1 Created
    Container backend-api-1 Created
    Container backend-keycloak-1 Started
    Container backend-db-1 Started
    Container backend-db-1 Healthy
    Container backend-keycloak-1 Healthy
    Container backend-api-1 Started
    Container backend-api-1 Healthy
   ```
3. **Check that all three containers are healthy:**
   ```powershell
   docker compose -p backend ps
   ```
   Expected output: three rows, `backend-api-1`, `backend-db-1` and `backend-keycloak-1`, each with `(healthy)` in the STATUS column and the ports `127.0.0.1:8000->8000/tcp`, `127.0.0.1:5432->5432/tcp` and `127.0.0.1:8180->8080/tcp`.
4. **Call the health route** (no token needed; `curl.exe` in PowerShell, `curl` elsewhere):
   ```powershell
   curl.exe -s http://127.0.0.1:8000/health
   ```
   Expected output:
   ```text
   {"status":"ok","version":"1.0.0","database":"up"}
   ```
5. **Call the API as a user.** `scripts/call.py` asks Keycloak for a token for the seed user bob (member, password `bob-local-fake`) and sends it:
   ```powershell
   python scripts/call.py --as bob GET /v1/me
   ```
   Expected output: the first line is `HTTP 200 OK`; then the lines `RateLimit-Limit: 100`, `RateLimit-Remaining: ...` (a number that differs on your machine), `RateLimit-Reset: ...` and `Content-Type: application/json; charset=utf-8`; then an empty line and the JSON body, which starts `{"id":"b0b00000-0000-4000-8000-000000000002","username":"bob","email":"bob@tasksteams.test"`. The other seed users are `alice` (admin, `alice-local-fake`) and `carol` (`carol-local-fake`). To see what is inside a token: `python scripts/show_token.py bob` (chapter 03 explains the output).
6. **Read the logs** (one JSON line per request; stop with Ctrl+C):
   ```powershell
   docker compose -p backend logs -f api
   ```

**Debugging on your computer instead of in the container.** Start only the infrastructure, then run the API with `dotnet run` (it uses `appsettings.json`: port 8000, Postgres and Keycloak on `127.0.0.1`). Do not run the `api` container at the same time (it holds port 8000).
```powershell
docker compose -p backend up -d --wait db keycloak
cd src/TasksApi
dotnet run
```
Expected output of `dotnet run` includes `Registered 27 endpoints` and `Now listening on: http://127.0.0.1:8000`. Stop it with Ctrl+C, then `cd ../..`.

**Using a web or mobile client.** Keep its default `API_BASE_URL` (`http://localhost:8000`). The clients sign in with the realm clients `tasks-web` and `tasks-mobile` of the platform.

## Check it works

```powershell
python scripts/conformance.py
```
Expected output (the ids differ):
```text
PASS  keycloak discovery (issuer matches, PKCE S256 offered)
PASS  token for alice (iss, aud tasks-api, sub, role admin, three scopes)
PASS  token for bob (role member only)
PASS  postgres reachable (127.0.0.1:5432 answers the Postgres protocol)
PASS  health (200, status ok, no token needed)
PASS  me (alice is admin, RateLimit headers present)
PASS  create team (201, Location and ETag set, team de49014c-dd3c-457b-ad5f-5df74d01d952)
PASS  create project (201, project 01a20786-9b98-7afa-8297-32dc00e1f297)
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
The exit code is 0 only when every check passes. A `FAIL` line names the check and what was wrong; see Troubleshooting.

## Stop and clean up

Docker is temporary here: remove everything when you finish. The first command stops and deletes the three containers, the network and the database volume (all data); the second deletes the image you built.
```powershell
docker compose -p backend down -v --remove-orphans
docker image rm code101/tasksteams-backend-dotnet:1.0
```
Expected output of the first command: `Container backend-api-1 Removed`, `Container backend-keycloak-1 Removed`, `Container backend-db-1 Removed`, `Volume backend_pg_data Removed`, `Network tasksteams-net Removed`. Expected output of the second: `Untagged: code101/tasksteams-backend-dotnet:1.0`. Check that nothing is left: `docker ps -a` lists no `backend-` container.

## Troubleshooting

| Symptom (real or typical message) | Cause | Fix |
|-----------------------------------|-------|-----|
| `failed to connect to the docker API` or `error during connect` ... `dockerDesktopLinuxEngine` (typical on Windows) | Docker Desktop is not running | Start Docker Desktop, wait until the engine is running, check `docker info --format "{{.OSType}}"` prints `linux`, then repeat the command |
| `Bind for 127.0.0.1:8000 failed: port is already allocated` (or 5432, or 8180) | Another container or program uses the port | See the ports table in Configure: find it, stop it, run `up` again |
| `The "TASKS_APP_PASSWORD" variable is not set. Defaulting to a blank string.` | There is no `.env`, or it is an old one from an earlier chapter | `Copy-Item .env.example .env` (macOS and Linux: `cp`), then `up` again |
| `up --wait` ends with `container backend-keycloak-1 is unhealthy` (typical) | Keycloak starts slowly on the first run or on a busy machine | Run `docker compose -p backend up -d --wait` again; look at `docker compose -p backend logs keycloak` if it repeats |
| `28P01: password authentication failed for user "tasks_app"` in the API log | `.env` passwords were changed after the volume was created, or `TASKS_APP_PASSWORD` is not `tasks_app_local_only` | Restore the default, or remove the volume: `docker compose -p backend down -v --remove-orphans`, then `up` again |
| `FAIL  keycloak discovery` or `Connection refused` from `conformance.py` | The stack is not up yet, or it is a different project name | `docker compose -p backend ps`; every service must be `(healthy)` |
| `401` with `error="invalid_token"` when you call with your own token | The token expired or it is for another issuer | Use `python scripts/call.py --as bob ...`, which asks for a fresh token on every call |
| `HTTP Error 400. The request hostname is invalid.` | `AllowedHosts` allows only `localhost` and `127.0.0.1` | Call `http://localhost:8000` or `http://127.0.0.1:8000`, not another name |
| A browser app reports a CORS error | Its origin is not in `Cors:Origins` (default `http://localhost:4200` and `http://localhost:5173`) | Open the app on exactly one of those origins; a different port is a different origin |
| `HTTP 429 Too Many Requests` | More than 100 calls per minute for a user (30 for an anonymous address) | Wait for `Retry-After` seconds |
| In PowerShell `curl` prints `Invoke-WebRequest : Cannot process command because of one or more missing mandatory parameters: Uri.` | `curl` is an alias of `Invoke-WebRequest` | Write `curl.exe` |
| `python` is not found on macOS or Linux | The command is `python3` | Write `python3` instead of `python` |
| `A compatible .NET SDK was not found.` | `global.json` needs SDK 11.0.100 or a later 11.0 SDK (it never accepts 10.x or 12.x) and none is installed | `dotnet --list-sdks`; install 11.0.100 (`winget install Microsoft.DotNet.SDK.11 --version 11.0.100`) |

## Where to start

New to the code? Read chapter [01](tutorials/phase-1-skeleton/01-skeleton.md) first and follow the five chapters in order (about 8 hours). Only want a running, conformant backend? Follow "Run it" above, then read chapter [05](tutorials/phase-5-hardening/05-hardening.md) to see how each OWASP risk is answered.

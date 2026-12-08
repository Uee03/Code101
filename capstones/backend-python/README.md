# Backend in Python (FastAPI)

You will run, and then build step by step, the reference backend of the "Tasks and Teams" capstones: a FastAPI service that implements the [platform contract](../platform/README.md) exactly. At the end you have a service that reads and writes the platform Postgres (stored functions, audit trigger), validates Keycloak tokens, runs as a non-root user in a hardened container, and passes `python scripts/conformance.py` with **18 passed, 0 failed**. The Go, ASP.NET and Rust backends implement the same contract, so every client works with any of them.

<!-- requirements-link -->
**What to install:** every tool, SDK, package and Docker image this capstone needs is listed in [REQUIREMENTS.md](REQUIREMENTS.md).

<!-- verify-status:start -->
> **Verification (generated from the verify record):** 5 of 5 labs pass. Last run 2026-11-23, Windows 11. A lab counts as verified when its code ran in a clean folder and printed what the lesson shows. Live state: [VERIFY-STATUS](../../docs/VERIFY-STATUS.md).
<!-- verify-status:end -->

| Chapter | You build | Files | Time | Conformance at the end |
|---------|-----------|-------|------|------------------------|
| [01 Skeleton](tutorials/phase-1-skeleton/01-skeleton.md) | Layout, settings, JSON logs, RFC 9457 problem details, DTOs | `app/main.py`, `errors.py`, `schemas.py`, `middleware.py` | 90 min | not run (no database yet) |
| [02 Data](tutorials/phase-2-data/02-data.md) | SQLAlchemy Core repositories, stored functions, ETag, cursors, filters, idempotency, team access | `app/repositories/*`, `routers/*`, `access.py`, `idempotency.py` | 180 min | 17 passed, 1 failed |
| [03 Identity](tutorials/phase-3-identity/03-identity.md) | Keycloak token validation (RS256, JWKS cache, `iss`, `aud`, `exp`), scopes and roles | `app/tokens.py`, `auth.py` | 90 min | 17 passed, 1 failed |
| [04 Run and ship](tutorials/phase-4-run-and-ship/04-run-and-ship.md) | Multi-stage non-root image, Compose override | `Dockerfile`, `docker-compose.override.yml` | 60 min | 17 passed, 1 failed |
| [05 Hardening](tutorials/phase-5-hardening/05-hardening.md) | Rate limits, security headers, CORS, body limit, security logging, backup and restore | `ratelimit.py`, `middleware.py`, override file | 75 min | **18 passed, 0 failed** |

The one failing check before chapter 05 is `me`: the `RateLimit-*` headers are added in chapter 05. The design (requirements R-01 to R-23, API, security, data model) is in the [TDD](TDD.md).

**Diagram 1: what runs where.** Open [diagrams/01-system-context.drawio](diagrams/01-system-context.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it:
- Dashed box on the left: anything that calls the API (curl, the helper scripts, the Angular, React or Flutter client).
- Big grey box: the Compose project on the Docker network `tasksteams-net`, with three containers: `api` (this capstone, blue), `db` (PostgreSQL 17, green) and `keycloak` (realm `tasksteams`, yellow).
- Arrows: callers send HTTP with a bearer token to `api` on port 8000 and sign in at Keycloak on port 8180; `api` talks SQL to `db` as the limited role `tasks_app` and fetches the Keycloak signing keys (JWKS). Ports are published on `127.0.0.1` only.

## What to install

| Tool | Version the chapters use | Why you need it | Install | Check (expected output) | Download |
|------|--------------------------|-----------------|---------|-------------------------|----------|
| **Docker Desktop** (Linux containers) with Compose | Docker 29.9.3, Compose 5.7.0; any newer 29.x with Compose v2 or newer works | Runs Postgres, Keycloak and the API as containers | **Windows:** `wsl --install` (restart if asked), then `winget install --id Docker.DockerDesktop -e`. **macOS:** download the installer for your chip. **Linux:** install Docker Engine with the Compose plugin (not inside a WSL distribution) | `docker --version` gives `Docker version 29.9.3, build ...` (yours may be newer); `docker compose version` gives `Docker Compose version v5.7.0` or newer; `docker info --format "{{.ServerVersion}} \| {{.OSType}}"` gives `29.9.3 \| linux` | https://docs.docker.com/desktop/setup/install/windows-install/ , https://docs.docker.com/desktop/setup/install/mac-install/ , https://docs.docker.com/engine/install/ |
| **Python** | 3.12 or newer (author run: 3.15.2) | Runs the helper scripts (`scripts/call.py`, `scripts/conformance.py`) and, in chapters 01 to 03, the API itself | **Windows:** install the Python install manager from python.org, then open a new PowerShell. **macOS:** python.org installer, or `brew install python`. **Debian and Ubuntu:** `sudo apt update` then `sudo apt install python3 python3-venv` | Windows: `python --version`; macOS and Linux: `python3 --version`. Expect `Python 3.15.2` or any 3.12 or newer | https://www.python.org/downloads/ (Windows notes: https://docs.python.org/3/using/windows.html) |
| **curl** | any recent version | Chapters 01 and 05 send a few requests with curl | Already part of Windows 11 and macOS. **Debian and Ubuntu:** `sudo apt install curl` | Windows: `curl.exe --version`; macOS and Linux: `curl --version`. The first line starts with `curl ` | https://curl.se/download.html |
| **Git** (optional) | any 2.x | Only to clone the Code101 repository or to put your own project under version control | **Windows:** `winget install --id Git.Git -e --source winget` (open a new terminal). **macOS:** `brew install git` or accept the command line tools. **Debian and Ubuntu:** `sudo apt install git` | `git --version` gives `git version 2.` and more | https://git-scm.com/downloads |
| **VS Code with Draw.io Integration** (optional) | any | Only to open the `.drawio` diagrams in the editor; https://app.diagrams.net opens them in a browser too | `code --install-extension hediet.vscode-drawio` | `code --list-extensions` lists `hediet.vscode-drawio` | https://code.visualstudio.com/download |

Docker Desktop settings (Windows):
1. Docker Desktop, **Settings > General**: **Use the WSL 2 based engine** is ticked. Docker Desktop must run **Linux containers** (the default); the check `docker info --format "{{.ServerVersion}} | {{.OSType}}"` must end in `linux`.
2. Hardware needs from the Docker documentation: 8 GB RAM and hardware virtualization enabled in the BIOS/UEFI. To cap the memory WSL 2 may take, follow the optional step in [Docker 101, lesson 01, step 3](../../tutorials/docker/101-zero-to-hero/phase-1-containers/01-what-is-a-container.md).
3. Wait for **Engine running** at the bottom left of the Docker Desktop window before you run any `docker` command.

Everything else is downloaded for you the first time you need it: the Python packages (pinned in `requirements.txt`: FastAPI 0.165.0, SQLAlchemy 2.1.9, psycopg 3.3.9, PyJWT 2.15.1, Pydantic 2.14.4) and the Docker images `postgres:17-alpine`, `quay.io/keycloak/keycloak:26.8.2` and `python:3.14.10-slim-trixie`. The machine-generated tool list is [REQUIREMENTS.md](REQUIREMENTS.md).

## Get the code
The code is published as zip files in the `packs` folder of the Code101 repository. In the commands below `<repo>` is the folder that holds your copy of that repository (for example `C:\Projects\Code101` or `~/Code101`). If you do not have a copy yet, create it with `git clone https://github.com/Uee03/Code101.git` (this makes a folder `Code101`; open a new terminal after installing Git). You need two zips: this capstone and the platform capstone (it owns the database schema, the Keycloak realm and the conformance script that every chapter copies).

1. Unzip both into one folder, `code101`, in your home folder.

   ```powershell
   # Windows PowerShell, any folder
   New-Item -ItemType Directory -Force "$HOME\code101" | Out-Null
   Expand-Archive -Path "<repo>\packs\backend-python.zip" -DestinationPath "$HOME\code101"
   Expand-Archive -Path "<repo>\packs\platform.zip" -DestinationPath "$HOME\code101"
   Get-ChildItem "$HOME\code101" | Select-Object Name
   ```

   ```bash
   # macOS and Linux, any folder (Debian and Ubuntu: sudo apt install unzip first)
   mkdir -p ~/code101
   unzip -q <repo>/packs/backend-python.zip -d ~/code101
   unzip -q <repo>/packs/platform.zip -d ~/code101
   ls ~/code101
   ```

   Expected output: two folders, `backend-python` and `platform`.

2. The folders you will use:

   ```text
   code101/
     backend-python/
       phase-1-skeleton/01-skeleton/code        the project at the end of chapter 01
       phase-2-data/02-data/code                ... chapter 02
       phase-3-identity/03-identity/code        ... chapter 03
       phase-4-run-and-ship/04-run-and-ship/code
       phase-5-hardening/05-hardening/code      the finished project (used below)
     platform/
       phase-4-conformance/04-conformance-script/code    the platform files chapter 02 copies
     tasksteams-api/                            YOU create this in chapter 01 when you build it yourself
   ```

   Every phase folder holds the whole project at the end of that phase, so you can start at any chapter. If you work from the repository instead of the zips, the same folders are `capstones/backend-python/source/phase-N-.../NN-.../code` and `capstones/platform/source/phase-4-conformance/04-conformance-script/code`.

## Configure
The only configuration is one file, `.env`, next to `docker-compose.yml`. Docker Compose reads it, and the API reads it when you run it on your computer (chapters 02 and 03). You never edit `.env.example`; you copy it:

```powershell
# Windows PowerShell, in the project folder
Copy-Item .env.example .env
```

```bash
# macOS and Linux, in the project folder
cp .env.example .env
```

`.env` is ignored by Git. The finished project's `.env.example` is:

```text
# Disposable local practice only. Copy to .env (Git ignores it). Never put real secrets in this file.

# Platform infrastructure (read by docker-compose.yml)
POSTGRES_DB=tasksteams
POSTGRES_USER=tasks_admin
POSTGRES_PASSWORD=tasks_admin_local_only
POSTGRES_PORT=5432
KEYCLOAK_ADMIN=kcadmin
KEYCLOAK_ADMIN_PASSWORD=kcadmin_local_only
KEYCLOAK_PORT=8180
TASKS_NETWORK=tasksteams-net

# Read by docker-compose.override.yml when the API runs in a container (the database role is created by db/schema.sql)
TASKS_APP_PASSWORD=tasks_app_local_only

# The API, when it runs on your computer with uvicorn (read by app/config.py; the container gets its own values from the override file)
DATABASE_URL=postgresql+psycopg://tasks_app:tasks_app_local_only@127.0.0.1:5432/tasksteams
LOG_LEVEL=INFO
PUBLIC_BASE_URL=http://localhost:8000
ENABLE_DOCS=true

# Token validation. TOKEN_ISSUER must equal the `iss` claim character for character; JWKS_URL is where the keys are fetched.
TOKEN_ISSUER=http://localhost:8180/realms/tasksteams
TOKEN_AUDIENCE=tasks-api
JWKS_URL=http://127.0.0.1:8180/realms/tasksteams/protocol/openid-connect/certs
TOKEN_LEEWAY_SECONDS=30

# Limits and browser rules (phase 5). Requests per window and user, per window and unknown caller, window length, largest body in bytes.
RATE_LIMIT_USER=100
RATE_LIMIT_ANONYMOUS=30
RATE_LIMIT_WINDOW_SECONDS=60
MAX_BODY_BYTES=1048576
CORS_ORIGINS=http://localhost:4200,http://localhost:5173
ENABLE_HSTS=false
```

**Change nothing to run it on your own computer.** Every value is a disposable local default; the passwords are fake and the ports are bound to `127.0.0.1`, so nothing is reachable from your network. Never reuse these values anywhere real.

| Variable | Default | Read by | Meaning and when to change it |
|----------|---------|---------|-------------------------------|
| `POSTGRES_DB`, `POSTGRES_USER`, `POSTGRES_PASSWORD` | `tasksteams`, `tasks_admin`, `tasks_admin_local_only` | `docker-compose.yml` | The database name, its administrator and password. Do not change after the first start (the volume keeps the old values until `down -v`) |
| `POSTGRES_PORT` | `5432` | `docker-compose.yml` (and `scripts/conformance.py`, but only from a shell variable of the same name, not from `.env`) | Port of Postgres on your computer. Do not change it: `DATABASE_URL` and the scripts assume 5432, so free the port instead (see below) |
| `KEYCLOAK_ADMIN`, `KEYCLOAK_ADMIN_PASSWORD` | `kcadmin`, `kcadmin_local_only` | `docker-compose.yml` | Login for the Keycloak admin console at http://localhost:8180 (optional to use) |
| `KEYCLOAK_PORT` | `8180` | `docker-compose.yml`, override file | Port of Keycloak on your computer. Do not change it: the token issuer, the key address and the scripts assume 8180, so free the port instead (see below) |
| `TASKS_NETWORK` | `tasksteams-net` | `docker-compose.yml` | Name of the Docker network; the same for every backend |
| `TASKS_APP_PASSWORD` | `tasks_app_local_only` | override file | Password of the limited database role `tasks_app` that the API uses. It must equal the one in `db/schema.sql`, so do not change it |
| `DATABASE_URL` | `postgresql+psycopg://tasks_app:...@127.0.0.1:5432/tasksteams` | `app/config.py` (API on your computer only) | In Compose the override file sets host `db` instead |
| `LOG_LEVEL` | `INFO` | `app/config.py` | `DEBUG`, `INFO`, `WARNING` or `ERROR` |
| `PUBLIC_BASE_URL` | `http://localhost:8000` | `app/config.py` | Prefix of the `Location` header; clients use this address |
| `ENABLE_DOCS` | `true` (the container sets `false`) | `app/config.py` | `true` serves `/docs` and `/openapi.json` |
| `TOKEN_ISSUER` | `http://localhost:8180/realms/tasksteams` | `app/config.py` | Must equal the `iss` of the tokens exactly. Do not change |
| `TOKEN_AUDIENCE` | `tasks-api` | `app/config.py` | The `aud` the API requires. Do not change |
| `JWKS_URL` | `http://127.0.0.1:8180/realms/tasksteams/protocol/openid-connect/certs` | `app/config.py` (API on your computer only) | Where the signing keys are fetched; in Compose the override file uses `keycloak:8080` |
| `TOKEN_LEEWAY_SECONDS` | `30` | `app/config.py` | Allowed clock difference for `exp` and `nbf` |
| `RATE_LIMIT_USER`, `RATE_LIMIT_ANONYMOUS`, `RATE_LIMIT_WINDOW_SECONDS` | `100`, `30`, `60` | `app/config.py`; override file in the container | Requests per window per signed-in user and per anonymous address; window length in seconds |
| `MAX_BODY_BYTES` | `1048576` | `app/config.py`; override file | Largest request body (1 MB); bigger gives 413 |
| `CORS_ORIGINS` | `http://localhost:4200,http://localhost:5173` | `app/config.py`; override file | Browser origins allowed to call the API (Angular and React dev servers) |
| `ENABLE_HSTS` | `false` | `app/config.py` | Set `true` only behind HTTPS |

Test users in the Keycloak realm (fake, local only): `alice` / `alice-local-fake` (role `admin`), `bob` / `bob-local-fake` (role `member`), `carol` / `carol-local-fake` (role `member`). `python scripts/call.py ... --user alice` signs in as that user for you.

| Port on your computer | Used by | If it is busy |
|-----------------------|---------|---------------|
| 5432 | Postgres (`db`) | Another Postgres, or another lab of Code101 still running |
| 8180 | Keycloak (`keycloak`) | Another Keycloak or another lab |
| 8000 | The API (`api`); only one backend at a time | Another backend (Go, ASP.NET, Rust) or an old Uvicorn |

Find what holds a port, then stop it (the port is fixed to 8000 in `docker-compose.override.yml`, and changing the other two touches several files, so freeing the port is the supported fix):

```powershell
# Windows PowerShell: nothing is printed when the ports are free
Get-NetTCPConnection -State Listen -LocalPort 5432,8000,8180 -ErrorAction SilentlyContinue | Select-Object LocalPort, OwningProcess
Get-Process -Id <OwningProcess>
```

```bash
# macOS and Linux: nothing is printed when the ports are free
lsof -nP -iTCP:5432 -iTCP:8000 -iTCP:8180 -sTCP:LISTEN
```

If the owner is a Docker container of another lab, stop it with `docker compose down -v --remove-orphans` in that lab's folder.

## Run it
This runs the finished project (chapter 05). To build it yourself, start with [chapter 01](tutorials/phase-1-skeleton/01-skeleton.md); chapters 02 to 05 use the same commands. Compose names containers after the project folder; here the folder is `code`, so they are called `code-db-1`, `code-keycloak-1` and `code-api-1`.

1. Start Docker Desktop and wait for **Engine running**. In a terminal check the engine:

   ```text
   docker info --format "{{.ServerVersion}} | {{.OSType}}"
   ```

   Expect a line like `29.9.3 | linux`. A different version number is fine; the second word must be `linux`.

2. Check that ports 5432, 8000 and 8180 are free (the commands in "Configure"). Expect no output.

3. Go to the finished project and create `.env`:

   ```powershell
   # Windows PowerShell
   cd "$HOME\code101\backend-python\phase-5-hardening\05-hardening\code"
   Copy-Item .env.example .env
   ```

   ```bash
   # macOS and Linux
   cd ~/code101/backend-python/phase-5-hardening/05-hardening/code
   cp .env.example .env
   ```

4. Build the image and start Postgres, Keycloak and the API (same command on every OS). The first run downloads the images and the Python packages (several minutes); later runs take about a minute, mostly Keycloak starting:

   ```text
   docker compose up -d --build --wait
   ```

   Expect the output to end with a `Healthy` line for each service, in any order:

   ```text
    Container code-db-1 Healthy
    Container code-keycloak-1 Healthy
    Container code-api-1 Healthy
   ```

5. Check the three containers:

   ```text
   docker compose ps
   ```

   Expect three rows with `Up ... (healthy)` and the ports `127.0.0.1:5432->5432/tcp` (db), `127.0.0.1:8180->8080/tcp` (keycloak) and `127.0.0.1:8000->8000/tcp` (api).

6. Call the API without a token (Windows: `python`; macOS and Linux: `python3`):

   ```text
   python scripts/call.py GET /health
   ```

   Expect `HTTP/1.1 200 OK` and the last line `{"status":"ok","version":"1.0.0","database":"up"}`.

7. Call it as alice (the script signs in at Keycloak for you):

   ```text
   python scripts/call.py GET /v1/me --user alice
   ```

   Expect `HTTP/1.1 200 OK`, the headers `ratelimit-limit: 100` and `ratelimit-remaining: ...`, and this body:

   ```text
   {"id":"a11ce000-0000-4000-8000-000000000001","username":"alice","email":"alice@tasksteams.test","displayName":"Alice Admin","roles":["admin"],"scopes":["email","openid","profile","tasks:admin","tasks:read","tasks:write"],"teams":[{"teamId":"7ea00000-0000-4000-8000-000000000001","name":"Platform Team","role":"lead"}]}
   ```

To point a web or mobile client at this backend use `API_BASE_URL=http://localhost:8000`.

## Check it works
Run the platform conformance script against the running stack (same terminal and folder, Windows `python`, macOS and Linux `python3`):

```text
python scripts/conformance.py
```

Expected output (the ids in the `create` lines differ):

```text
PASS  keycloak discovery (issuer matches, PKCE S256 offered)
PASS  token for alice (iss, aud tasks-api, sub, role admin, three scopes)
PASS  token for bob (role member only)
PASS  postgres reachable (127.0.0.1:5432 answers the Postgres protocol)
PASS  health (200, status ok, no token needed)
PASS  me (alice is admin, RateLimit headers present)
PASS  create team (201, Location and ETag set, team 86e0a2da-69ef-4994-b059-0309c2fbe449)
PASS  create project (201, project 7b6500c7-d2fd-4575-98cc-f738db18b042)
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

If a line starts with `FAIL`, look it up in the troubleshooting table below.

## Stop and clean up
The stack is temporary. From the same folder remove the containers, the database volume, the network and the image that was built here:

```text
docker compose down -v --remove-orphans --rmi local
```

Expect `Removed` lines for the three containers, the volume `code_pg_data`, the network `tasksteams-net` and the image `code-api`. Check that nothing is left:

```text
docker compose ps -a
```

Expect only the header line. To also free disk space, remove the downloaded base images (other Code101 labs download them again when they need them): `docker image rm postgres:17-alpine quay.io/keycloak/keycloak:26.8.2 python:3.14.10-slim-trixie`. Delete `$HOME\code101` (or `~/code101`) when you no longer need the code.

## Troubleshooting

| Symptom (typical message) | Cause | Fix |
|---------------------------|-------|-----|
| `failed to connect to the docker API ... check if the path is correct and if the daemon is running` | Docker Desktop is not running or still starting | Start Docker Desktop, wait for **Engine running**, run `docker info` again |
| `Error response from daemon: ports are not available: exposing port TCP 127.0.0.1:8000 ... bind: Only one usage of each socket address ...` (the same for 5432 or 8180) | Another program or lab uses the port | Find the owner with the commands in "Configure", stop it, run `docker compose up -d --wait` again |
| `The "POSTGRES_DB" variable is not set. Defaulting to a blank string.` | There is no `.env` next to `docker-compose.yml` | Run the copy command of "Configure" in the project folder |
| `up --wait` is slow, or ends with `dependency failed to start: container code-keycloak-1 is unhealthy` | Keycloak needs about half a minute, longer on the first run or a busy machine | Run `docker compose up -d --wait` again; read `docker compose logs keycloak` if it stays unhealthy |
| `docker compose ps` shows `code-api-1` as `unhealthy` or restarting | The API cannot start (wrong value in the override file) or `/health` answers 503 (database down) | `docker compose logs api --no-log-prefix --tail 20` shows the reason |
| `python scripts/call.py ...` fails with `ConnectionRefusedError` or `URLError ... refused` | The stack is not up, or Keycloak is not healthy yet | `docker compose ps`; wait until all three are `healthy` |
| `401` with `"detail":"The access token has expired."` | Tokens live 5 minutes; you reused an old one | Use `--user NAME`, which fetches a fresh token for every call |
| `401` with `"detail":"The access token is invalid."` | `TOKEN_ISSUER` differs from the token's `iss` (for example `127.0.0.1` instead of `localhost`) | Restore the value from `.env.example`; the log line shows the reason |
| `429` with `Too many requests. Try again in N seconds.` | You used up 100 requests per minute per user (30 per minute anonymous) | Wait `N` seconds or the `Retry-After` header value |
| A browser says `blocked by CORS policy`; the preflight answers `400 Disallowed CORS origin` | The page's origin is not in `CORS_ORIGINS` | Add the exact origin (scheme, host, port) to `CORS_ORIGINS` in the override file and run `docker compose up -d --wait` |
| A `FAIL` line in `conformance.py` after you changed code or the schema | The database volume still holds the old schema | `docker compose down -v --remove-orphans`, then start again |
| `.venv\Scripts\Activate.ps1 cannot be loaded because running scripts is disabled on this system` (chapters 01 to 03) | PowerShell blocks scripts | Run `Set-ExecutionPolicy -Scope CurrentUser RemoteSigned`, answer `Y`, open a new terminal |
| `ModuleNotFoundError: No module named 'app'` (chapters 01 to 03) | Uvicorn started outside the project folder | `cd` into the folder that contains the `app` folder |

More problems and their fixes are in the **Common mistakes** table at the end of every chapter and in the [repository troubleshooting page](../../docs/TROUBLESHOOTING.md).

## Where to start
1. Read the [TDD](TDD.md) sections 3, 4 and 6 (about 25 minutes): requirements, architecture, API rules.
2. Do chapter [01 Skeleton](tutorials/phase-1-skeleton/01-skeleton.md) first; it needs no Docker. Chapters 02 and 03 use Docker for Postgres and Keycloak and run the API on your computer; chapters 04 and 05 run all three in Docker.
3. Compare with the other backends once you have them: the contract, the schema and the conformance script are identical; only the language changes.

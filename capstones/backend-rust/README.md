# Backend (Rust): Axum, SQLx and Keycloak

You will build the "Tasks and Teams" API of the [platform contract](../platform/README.md) in Rust, in five chapters: an Axum web server with 27 operations, SQLx access to PostgreSQL 17 and its stored functions, validation of Keycloak access tokens, a small non-root Docker image, and hardening (rate limits, CORS, security headers). At the end you have a running API on `http://localhost:8000`, started with one `docker compose` command, that passes all 18 checks of the platform conformance script and works with the Angular and React clients. The mobile client is taught against the Python, ASP.NET and Go backends. Design: [TDD.md](TDD.md).

<!-- requirements-link -->
**What to install:** every tool, SDK, package and Docker image this capstone needs is listed in [REQUIREMENTS.md](REQUIREMENTS.md).

<!-- verify-status:start -->
> **Verification (generated from the verify record):** 5 of 5 labs pass. Last run 2026-11-23, Windows 11. A lab counts as verified when its code ran in a clean folder and printed what the lesson shows. Live state: [VERIFY-STATUS](../../docs/VERIFY-STATUS.md).
<!-- verify-status:end -->

| Item | Value |
|------|-------|
| Stack | Rust 1.100, Axum 0.8, Tokio, SQLx 0.9 (runtime queries), jsonwebtoken 12, tower-http 0.7, Docker |
| Result | `python scripts/conformance.py` prints **`18 passed, 0 failed`** (phase 5) |
| Image | `code101/tasks-api-rust:local`, 13 MB of content, distroless, non-root |
| Time | 5 chapters, about 8 hours |

## Chapters

| Phase | Chapter | You build | Conformance |
|-------|---------|-----------|-------------|
| 1 Skeleton | [01 Skeleton and problem details](tutorials/phase-1-skeleton/01-skeleton.md) | `Cargo.toml`, config, router, `/health`, `AppError`, validation | 6 of 18 |
| 2 Data | [02 Data and stored functions](tutorials/phase-2-data/02-data-and-stored-functions.md) | SQLx pool, store module, stored functions, ETag, cursors, idempotency | 17 of 18 |
| 3 Identity | [03 Keycloak token validation](tutorials/phase-3-identity/03-keycloak-token-validation.md) | cached JWKS, claims, scope and role checks | 17 of 18 |
| 4 Run and ship | [04 Docker image and Compose](tutorials/phase-4-run-and-ship/04-docker-image-and-compose.md) | multi-stage Dockerfile, Compose override, health check | 17 of 18 |
| 5 Hardening | [05 Hardening and OWASP](tutorials/phase-5-hardening/05-hardening-and-owasp.md) | rate limits, CORS, security headers, OWASP table | **18 of 18** |

The `me` check of the conformance script needs the `RateLimit-*` headers, which is why phases 2 to 4 stop at 17 of 18. Each phase folder holds the whole project at that point, so you can start at any phase.

## What to install

| Tool | Version | Why you need it | Check it (any folder) and expected output | Official download |
|------|---------|-----------------|--------------------------------------------|-------------------|
| Docker Desktop with Compose v2 (Windows and macOS) or Docker Engine with the Compose plugin (Linux) | the lessons ran with Docker 29.9.3 and Compose 5.7.0; any current release works | Runs PostgreSQL 17, Keycloak 26.8.2 and the API image | `docker --version` prints `Docker version 29.9.3, build ...`; `docker compose version` prints `Docker Compose version v5.7.0`; `docker info` prints a `Server:` section (an error such as `failed to connect to the docker API` means the engine is not running) | https://docs.docker.com/get-started/get-docker/ |
| Rust (rustup, `cargo`) | 1.100.0 (the crate declares `rust-version = "1.88"` as its minimum) | Compiles the API for chapters 1 to 3 and when you edit code; the Docker image uses its own compiler | `rustc --version` prints `rustc 1.100.0 (` followed by a hash and a date; `cargo --version` prints `cargo 1.100.0 (` ... | https://www.rust-lang.org/tools/install |
| Microsoft C++ Build Tools (Windows only) | any current release | The Rust MSVC toolchain needs its linker (`link.exe`) | no command: if it is missing, the first `cargo build` stops with ``error: linker `link.exe` not found`` | https://visualstudio.microsoft.com/visual-cpp-build-tools/ |
| Python | 3.10 or newer (the lessons ran with 3.15.2) | Runs `scripts/api.py` and `scripts/conformance.py` (standard library only, no `pip install`) | Windows: `python --version`; macOS and Linux: `python3 --version`; both print `Python 3.` followed by the version | https://www.python.org/downloads/ |
| Git | any current release | Gets the Code101 repository (skip it if you download the zip instead) | `git --version` prints `git version 2.` followed by the version | https://git-scm.com/downloads |

Install commands (run them in a terminal, then **close it and open a new one** so it sees the new programs):

| Tool | Windows 11 (PowerShell) | macOS (Homebrew) | Linux (Debian or Ubuntu) |
|------|-------------------------|------------------|--------------------------|
| Docker | `wsl --install` (restart if asked), then install Docker Desktop with `winget install -e --id Docker.DockerDesktop` and start it from the Start menu | `brew install --cask docker`, then start Docker from Applications | follow https://docs.docker.com/engine/install/ , then `sudo usermod -aG docker $USER` and log out and in again |
| Rust | `winget install -e --id Rustlang.Rustup`, then in a new terminal `rustup toolchain install 1.100.0` and `rustup default 1.100.0` | `curl --proto '=https' --tlsv1.2 -sSf https://sh.rustup.rs \| sh`, then in a new terminal `rustup toolchain install 1.100.0` and `rustup default 1.100.0` | the same `curl` command as macOS, plus `sudo apt install build-essential` first |
| C++ Build Tools | `winget install -e --id Microsoft.VisualStudio.BuildTools --override "--passive --wait --add Microsoft.VisualStudio.Workload.VCTools --includeRecommended"` | not needed (`xcode-select --install` if `cc` is missing) | not needed (`build-essential` above) |
| Python | `winget install -e --id Python.Python.3.12` | `brew install python` | `sudo apt install python3` |
| Git | `winget install -e --id Git.Git` | `brew install git` | `sudo apt install git` |

Docker Desktop settings (Windows): in Docker Desktop open Settings, General, and make sure "Use the WSL 2 based engine" is on; Docker Desktop needs hardware virtualization turned on in the firmware. The Rust build inside Docker is memory hungry: if `docker compose up --build` ends with `exit code 137` or `Killed`, give Docker more memory (Settings, Resources, or `memory=8GB` under `[wsl2]` in `%UserProfile%\.wslconfig` followed by `wsl --shutdown`). You do not need an editor extension; VS Code with the `rust-lang.rust-analyzer` extension is a good choice if you want one. The full tool list generated from the code is in [REQUIREMENTS.md](REQUIREMENTS.md).

On macOS and Linux type `python3` wherever this capstone says `python`.

## Get the code

The finished project (phase 5) is the folder `source/phase-5-hardening/05-hardening-and-owasp/code` of this capstone. You can use it in place, or unzip the pack. Every chapter has a matching folder (`phase-N-slug/NN-slug/code`) with the project as it is at the end of that chapter.

1. Unzip the pack once. **Windows PowerShell** (folder: the Code101 repository root):
   ```text
   Expand-Archive -Path packs\backend-rust.zip -DestinationPath $HOME\code101-packs
   cd $HOME\code101-packs\backend-rust\phase-5-hardening\05-hardening-and-owasp\code
   ```
   **macOS or Linux** (folder: the Code101 repository root):
   ```text
   unzip packs/backend-rust.zip -d ~/code101-packs
   cd ~/code101-packs/backend-rust/phase-5-hardening/05-hardening-and-owasp/code
   ```
   To use the repository folder instead, run `cd capstones\backend-rust\source\phase-5-hardening\05-hardening-and-owasp\code` (macOS and Linux: forward slashes).
2. Check you are in the right folder. Windows: `Get-ChildItem -Force | Select-Object -ExpandProperty Name`; macOS and Linux: `ls -a`. Expected names: `.dockerignore`, `.env.example`, `.gitignore`, `Cargo.lock`, `Cargo.toml`, `Dockerfile`, `db`, `docker-compose.override.yml`, `docker-compose.yml`, `keycloak`, `rustfmt.toml`, `scripts`, `src`.

Every command below runs in this folder, called **the project folder**.

## Configure

All settings are environment variables. The file `.env.example` holds fake local values; the file `.env` is the copy that is really read (it is git-ignored, never commit it). Copy it once:

**Windows PowerShell**
```text
Copy-Item .env.example .env
```
**macOS or Linux**
```text
cp .env.example .env
```
You do not have to change any value for a local run. Every line is explained in [chapter 05, step 1](tutorials/phase-5-hardening/05-hardening-and-owasp.md) and [chapter 03, step 3](tutorials/phase-3-identity/03-keycloak-token-validation.md); this is the summary:

| Variable | Default | Change it? | Meaning |
|----------|---------|------------|---------|
| `POSTGRES_DB`, `POSTGRES_USER`, `POSTGRES_PASSWORD` | `tasksteams`, `tasks_admin`, `tasks_admin_local_only` | no (fake local values) | Database name and the administrator login of the Postgres container |
| `POSTGRES_PORT` | `5432` | only to free the port (see below) | Host port of Postgres |
| `KEYCLOAK_ADMIN`, `KEYCLOAK_ADMIN_PASSWORD` | `kcadmin`, `kcadmin_local_only` | no | Keycloak admin console login |
| `KEYCLOAK_PORT` | `8180` | only to free the port | Host port of Keycloak |
| `TASKS_NETWORK` | `tasksteams-net` | no | Name of the Docker network |
| `BIND_ADDR` | `127.0.0.1:8000` | no | Address of the API when it runs on your host (Compose sets `0.0.0.0:8000` inside the container) |
| `PUBLIC_BASE_URL` | `http://localhost:8000` | no | Start of the `Location` header of created resources |
| `DATABASE_URL` | `postgres://tasks_app:tasks_app_local_only@127.0.0.1:5432/tasksteams` | no | Login of the API: the limited role `tasks_app`, not the administrator (host run only; Compose uses host `db`) |
| `TOKEN_ISSUER` | `http://localhost:8180/realms/tasksteams` | no | Must equal the `iss` claim of a token character for character |
| `TOKEN_AUDIENCE` | `tasks-api` | no | Required `aud` claim |
| `JWKS_URL` | `http://127.0.0.1:8180/realms/tasksteams/protocol/openid-connect/certs` | no | Where the API downloads Keycloak's public keys (host run only; Compose uses host `keycloak:8080`) |
| `CORS_ORIGINS` | `http://localhost:4200,http://localhost:5173` | only for a client on another origin | Browser origins that may call the API |
| `RATE_LIMIT_USER`, `RATE_LIMIT_ANON`, `RATE_LIMIT_WINDOW_SECS` | `100`, `30`, `60` | no | Requests allowed per window for a signed-in user and for an anonymous address |
| `RUST_LOG` | `info` | no | Log level (`debug` for more) |

Test users in the imported realm (fake passwords, local only): `alice` (admin, password `alice-local-fake`) and `bob` (member, password `bob-local-fake`). `scripts/api.py --as alice` fetches a token for you.

Ports the stack uses on your computer (all published on `127.0.0.1` only):

| Port | Used by | If it is already in use |
|------|---------|-------------------------|
| 8000 | the API | Stop the other program or backend. Find it: Windows `netstat -ano \| findstr :8000` (the last column is the process id; then `Stop-Process -Id <id>`), macOS and Linux `lsof -i :8000` |
| 8180 | Keycloak | the same commands with `:8180` |
| 5432 | PostgreSQL | the same commands with `:5432`; a Postgres installed on your computer or another lab (Databases track) is the usual cause |
| 4200, 5173 | Angular and React dev servers (only when you run a web client) | stop the other dev server |

Port 8000 is fixed by `docker-compose.override.yml`. Freeing a port is simpler and safer than moving it. If you must move Postgres or Keycloak, for example to 5433 and 8181, do all of this: (1) in `.env` set `POSTGRES_PORT=5433` and `KEYCLOAK_PORT=8181`; (2) for a `cargo run` on your host also set in `.env` `DATABASE_URL=postgres://tasks_app:tasks_app_local_only@127.0.0.1:5433/tasksteams`, `TOKEN_ISSUER=http://localhost:8181/realms/tasksteams` and `JWKS_URL=http://127.0.0.1:8181/realms/tasksteams/protocol/openid-connect/certs`; (3) in every terminal where you run the scripts set the matching variables first. Windows PowerShell: `$env:POSTGRES_PORT = "5433"; $env:KEYCLOAK_URL = "http://127.0.0.1:8181"; $env:TOKEN_ISSUER = "http://localhost:8181/realms/tasksteams"`. macOS and Linux: `export POSTGRES_PORT=5433 KEYCLOAK_URL=http://127.0.0.1:8181 TOKEN_ISSUER=http://localhost:8181/realms/tasksteams`. Run `docker compose -p backend down -v --remove-orphans` once before the first start with the new ports.

## Run it

All steps run in the project folder. The first run downloads images and compiles every crate; expect 3 to 10 minutes. Later runs take well under a minute.

1. Make sure Docker is running (`docker info` prints a `Server:` section) and no other backend is running.
2. Start Postgres, Keycloak and the API (**Windows PowerShell, macOS and Linux**):
   ```text
   docker compose -p backend up -d --build --wait
   ```
   Expected: the command ends after the last lines
   ```text
    Container backend-db-1 Healthy
    Container backend-keycloak-1 Healthy
    Container backend-api-1 Healthy
   ```
   Keycloak needs the longest (up to about two minutes on the first start); `--wait` waits for it.
3. Check the three containers:
   ```text
   docker compose -p backend ps
   ```
   Expected: three rows (`backend-api-1`, `backend-db-1`, `backend-keycloak-1`) whose status says `(healthy)`, with the ports `127.0.0.1:8000->8000/tcp`, `127.0.0.1:5432->5432/tcp` and `127.0.0.1:8180->8080/tcp`.
4. Call the API (Windows: `python`; macOS and Linux: `python3`):
   ```text
   python scripts/api.py GET /health
   ```
   Expected: `HTTP 200` and a body with `"status": "ok"` and `"database": "up"`.
   ```text
   python scripts/api.py --as alice GET /v1/me
   ```
   Expected: `HTTP 200` and a body with `"username": "alice"`, `"roles": ["admin"]` and the `ratelimit-limit: 100` header.
   ```text
   python scripts/api.py --as alice GET /v1/teams
   ```
   Expected: `HTTP 200` and a list of the seeded teams.

To edit the code and run it on your host instead of in Docker (chapters 1 to 3 work this way): stop the API container with `docker compose -p backend stop api`, then run `cargo run` in the project folder. Expected last line: a JSON log line that contains `"message":"listening"` and `"address":"127.0.0.1:8000"`. Stop it with Ctrl+C. Postgres and Keycloak stay in Docker.

## Check it works

```text
python scripts/conformance.py
```
Expected output (the ids after `team` and `project` differ):
```text
PASS  keycloak discovery (issuer matches, PKCE S256 offered)
PASS  token for alice (iss, aud tasks-api, sub, role admin, three scopes)
PASS  token for bob (role member only)
PASS  postgres reachable (127.0.0.1:5432 answers the Postgres protocol)
PASS  health (200, status ok, no token needed)
PASS  me (alice is admin, RateLimit headers present)
PASS  create team (201, Location and ETag set, team d0acf4a9-fce5-4650-ae74-c9c973878d56)
PASS  create project (201, project 43bd53f2-f753-4b45-9c44-e02869eab284)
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
The script exits with code 0 only when all 18 pass.

## Stop and clean up

Run in the project folder. This removes the containers, the network `tasksteams-net`, the volume with the database and the API image; the next start begins again with the seed data.
```text
docker compose -p backend down -v --remove-orphans
docker image rm code101/tasks-api-rust:local
```
Expected: `docker ps -a`, `docker volume ls` and `docker network ls` show nothing of this project. The downloaded base images (`postgres`, `keycloak`, `rust`, `distroless`) stay in Docker's cache; remove them with `docker image rm <name>` if you need the disk space. To use another backend, run these commands first: all backends use port 8000 and the same database.

## Troubleshooting

| Symptom (typical message) | Cause | Fix |
|---------------------------|-------|-----|
| `failed to connect to the docker API at npipe:////./pipe/dockerDesktopLinuxEngine` (Windows) or `Cannot connect to the Docker daemon` (Linux) | Docker is not running | Start Docker Desktop and wait until it reports the engine running; Linux: `sudo systemctl start docker`; then `docker info` |
| ``Bind for 127.0.0.1:8000 failed: port is already allocated`` (also for 5432 and 8180) | Another container or program holds the port | Find and stop it (table above); another backend: `docker compose -p <its project> down -v --remove-orphans` |
| `Error: Os { code: 10048, kind: AddrInUse ... }` (Windows) or `Address already in use` | A `cargo run` of this API is still running, or the API container is | Ctrl+C in the other terminal, or `docker compose -p backend stop api` |
| `docker compose up --wait` runs for minutes, then `dependency failed to start: container backend-keycloak-1 is unhealthy` | Keycloak starts slowly on a busy or low-memory machine | `docker compose -p backend logs keycloak`, close memory-hungry programs, run the same `up` command again (the second start is faster) |
| `exit code 137` or `Killed` during the image build | Docker ran out of memory | Raise Docker's memory (see What to install), run `up --build` again |
| ``error: linker `link.exe` not found`` (Windows) | The C++ Build Tools are missing | Install them (table above), open a new terminal |
| `cargo: command not found` or `'cargo' is not recognized` | The terminal was opened before Rust was installed | Close it, open a new one; macOS and Linux: `. "$HOME/.cargo/env"` |
| `python` opens the Microsoft Store (Windows) | The Store alias hides the real Python | Install Python (table above), then Settings, Apps, Advanced app settings, App execution aliases: switch off the `python.exe` alias |
| `Error: "DATABASE_URL is not set"` | No `.env` in the folder where you ran `cargo run` | Copy `.env.example` to `.env` (Configure) |
| `Error: PoolTimedOut` or `FAIL postgres reachable` | Postgres is not running | `docker compose -p backend up -d --wait db keycloak`, `docker compose -p backend ps` |
| `FAIL token for alice` or `Connection refused` on port 8180 | Keycloak is not ready or not running | Wait for `Healthy`, or `docker compose -p backend up -d --wait` again |
| `17 passed, 1 failed` with `FAIL  me: header RateLimit-Limit missing or not a number` | You run the code of phases 2 to 4 | Expected for those phases; use the phase 5 folder for 18 of 18 |
| `HTTP 429` with `retry-after` | Too many requests in one minute from your address or user | Wait the number of seconds in `retry-after` and repeat |
| `HTTP 401` with `invalid bearer token` after copying a token by hand | Access tokens live 5 minutes | Get a new one with `python scripts/api.py --as alice --token`; with `--as alice` the script fetches a fresh token every call |
| The browser says `blocked by CORS policy` | The client runs on an origin that is not in `CORS_ORIGINS` | Run it on port 4200 or 5173, or add the origin to `CORS_ORIGINS` in `.env` and run `docker compose -p backend up -d` |
| A changed `POSTGRES_PASSWORD` or edited `db/schema.sql` has no effect | The database files are read only on an empty volume | `docker compose -p backend down -v --remove-orphans`, then `up` again (all data is lost) |

## How it is built

**Diagram 1: System context.** Open [diagrams/01-system-context.drawio](diagrams/01-system-context.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).
How to read it:
- Grey dashed boxes run on your computer: the web client (Angular on 4200 or React on 5173) and the two helper scripts.
- The big box is the Docker network `tasksteams-net` with three containers: `tasks-api` (blue, port 8000), Keycloak 26.8.2 (yellow, port 8180) and PostgreSQL 17 (green, port 5432).
- Clients sign in at Keycloak (PKCE for the web client, password grant for the scripts) and send the token to the API as a bearer token.
- The API downloads Keycloak's public keys (JWKS) to check tokens and talks SQL to PostgreSQL as the limited role `tasks_app`.

More diagrams (service components, request pipeline, data model, identity checks, deployment) are in [TDD.md](TDD.md).

## Which clients work with it
Angular and React: yes; set `API_BASE_URL` to `http://localhost:8000` (CORS allows ports 4200 and 5173). Flutter: use the ASP.NET, Python or Go backend.

## Where to start
Read [chapter 01](tutorials/phase-1-skeleton/01-skeleton.md) first. You need the basics of Rust ([Rust track](../../tutorials/rust/README.md)) and the platform capstone: its [README](../platform/README.md) and the primers on HTTP, OpenAPI and OAuth 2 explain the contract and Keycloak. If you only want to run the finished API, follow the steps above and stop after "Check it works".

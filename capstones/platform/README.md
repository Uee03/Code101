# Platform: the Tasks and Teams contract

The platform capstone is the shared base of the whole "Tasks and Teams" family. It contains **no application code**: it holds the contract that every backend implements and every client consumes, and the infrastructure they all run against.

<!-- requirements-link -->
**What to install:** every tool, SDK, package and Docker image this capstone needs is listed in [REQUIREMENTS.md](REQUIREMENTS.md).

<!-- verify-status:start -->
> **Verification (generated from the verify record):** 8 of 8 labs pass. Last run 2026-12-07, Windows 11. A lab counts as verified when its code ran in a clean folder and printed what the lesson shows. Live state: [VERIFY-STATUS](../../docs/VERIFY-STATUS.md).
<!-- verify-status:end -->

## What you will build and have at the end

You build, chapter by chapter, five things: a valid OpenAPI 3.1 description of the API (`openapi.yaml`, 27 operations, 33 schemas), a Postgres 17 database (8 tables, triggers, 3 atomic stored functions and demo data), a Keycloak 26.8.2 realm (`tasksteams`, 4 clients, 2 roles, 3 test users), a Docker Compose file that starts Postgres and Keycloak with health checks, and a conformance script (`scripts/conformance.py`, 18 ordered checks). At the end you have a running Postgres and Keycloak on your machine, a script that proves they work (`4 passed, 0 failed`), and the contract that the four backend capstones (Python, ASP.NET, Go, Rust) and three client capstones (Angular, React, Flutter) are built on.

| Part | File | Chapter |
|------|------|---------|
| API contract | `openapi.yaml` | [01](tutorials/phase-1-contract/01-openapi-contract.md) |
| Database | `db/schema.sql`, `db/seed.sql`, `db/try_procedures.sql`; stored functions `create_team`, `complete_task`, `reassign_task` | [02](tutorials/phase-2-data/02-database-and-procedures.md) |
| Identity | `keycloak/realm-tasksteams.json` (clients, roles, scopes, test users) | [03](tutorials/phase-3-identity/03-keycloak-identity.md) |
| Infrastructure | `docker-compose.yml` (services `db` and `keycloak`), `.env.example` | 02, 03 |
| Conformance | `scripts/conformance.py` (standard library only; `--infra-only` runs 4 checks, no flag runs 18) | [04](tutorials/phase-4-conformance/04-conformance-script.md) |
| Design | [TDD.md](TDD.md): requirements, API table, security, phase plan | all |

| Phase | Pack folder (inside `platform.zip`) | Chapter | Time |
|-------|-------------------------------------|---------|------|
| 0 Primers | `platform/phase-0-primers/` | 01 to 04 under "Chapter 0" below | 4 x 30 to 45 min |
| 1 Contract | `platform/phase-1-contract/` | 01 The OpenAPI contract | 60 min |
| 2 Data | `platform/phase-2-data/` | 02 The database and stored procedures | 75 min |
| 3 Identity | `platform/phase-3-identity/` | 03 Identity with Keycloak | 90 min |
| 4 Conformance | `platform/phase-4-conformance/` | 04 The conformance script | 75 min |

Each phase pack holds the whole project as it is at the end of that phase, so you may start at any phase.

**Diagram 1: the containers of the platform.** Open [diagrams/01-containers.drawio](diagrams/01-containers.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it:
- Boxes are programs; the number after a colon is the host port. Blue boxes are the clients and the backend you build or run, yellow is Keycloak, green is Postgres, the dashed box is a person.
- A user works with a web client (Angular on 4200 or React on 5173) or the Flutter app. Both sign in at Keycloak (arrow "PKCE sign-in") and then call the backend on port 8000 with the access token (arrow "bearer token").
- The backend reads Keycloak's public signing keys (arrow "JWKS keys") and talks to Postgres as the limited database role `tasks_app` (arrow "SQL as tasks_app").
- Every arrow into the backend is the same HTTP contract, which is why the four backends and the three clients can be combined freely (see the table below). This capstone supplies Keycloak, Postgres and the contract; the backend and the clients come from the other capstones.

## Which parts fit together

| You pick | Works with | Does not work with |
|----------|------------|--------------------|
| Any **web client** (Angular or React) | any backend: Python, ASP.NET, Go or Rust | nothing excluded |
| Any **mobile client** (Flutter) | ASP.NET, Python or Go backend | the Rust backend (not taught for mobile) |
| Any **backend** | any web client; mobile only for ASP.NET, Python and Go | needs this platform's Postgres and Keycloak |
| Two clients at once | yes, they use different Keycloak clients (`tasks-web`, `tasks-mobile`) | |
| Two backends at once | no, both want port 8000 and the same database | run one at a time |

A client picks its backend with one setting, `API_BASE_URL` (default `http://localhost:8000`). A backend may claim the contract only when `python scripts/conformance.py` prints `18 passed, 0 failed`.

## What to install

Everything runs on your own computer. Install these four tools once (the numbers are the versions the chapters were written with; newer ones work unless a row says otherwise). A full guide for every tool in the library is [docs/SETUP.md](../../docs/SETUP.md).

| Tool | Version | Why you need it | Install on Windows (PowerShell) | Install on macOS | Install on Linux (Debian or Ubuntu) | Check it | Download |
|------|---------|-----------------|---------------------------------|------------------|-------------------------------------|----------|----------|
| **Docker Desktop** (Linux containers, Compose v2 included) | Docker 29.9.3, Compose v5.7.0 | Runs Postgres and Keycloak so you install neither | `winget install -e --id Docker.DockerDesktop`, then start Docker Desktop, accept the agreement and wait for "Engine running" | `brew install --cask docker-desktop`, then start Docker | Docker Engine with the Compose plugin: follow the Ubuntu steps in the link (Docker 101 lesson 01 shows them) | `docker --version`, `docker compose version` and `docker info --format "{{.ServerVersion}} \| {{.OSType}}"` print `Docker version 29.9.3, ...`, `Docker Compose version v5.7.0` and `29.9.3 \| linux` (any newer 29.x or later is fine; the last value must end in `linux`) | https://docs.docker.com/get-started/get-docker/ |
| **Git** | 2.28 or newer | Clone the course repository (primer 01 teaches it) | `winget install --id Git.Git -e --source winget`, then open a new terminal | `git --version` offers the Apple command line tools; accept (or `brew install git`) | `sudo apt install git` | `git --version` prints `git version 2.` followed by numbers | https://git-scm.com/downloads |
| **Python** | 3.10 or newer (3.12 or newer recommended; written with 3.15.2) | Runs `scripts/conformance.py` and `scripts/check_openapi.py` | `winget install --id Python.PythonInstallManager -e`, then follow Python 101 lesson 01 step 2 | `brew install python` | `sudo apt update`, then `sudo apt install python3 python3-venv` | Windows `python --version`; macOS and Linux `python3 --version`; prints `Python 3.` followed by 10 or higher | https://www.python.org/downloads/ |
| **curl** | any | Primer 02 and manual API calls | already in Windows 10 and 11 (type `curl.exe`) and in macOS | `curl --version` works already | `sudo apt install curl` | `curl.exe --version` (Windows) or `curl --version` prints a version line | https://curl.se/download.html |

Docker Desktop settings that matter:
1. **Windows:** Settings > General > tick **Use the WSL 2 based engine**; choose **Linux containers**, not Windows containers. Docker Desktop needs hardware virtualization turned on in the firmware and at least 8 GB of RAM in the computer. The full installation walk-through (including `wsl --install`) is Docker 101 [lesson 01](../../tutorials/docker/101-zero-to-hero/phase-1-containers/01-what-is-a-container.md).
2. **Memory:** Keycloak is a Java application. Give Docker at least 4 GB. On Windows an optional `C:\Users\<you>\.wslconfig` with `[wsl2]` and `memory=8GB` caps WSL 2 memory (Docker 101 lesson 01, step 3, explains it; on an 8 GB computer use `4GB`).
3. **First start only:** the first `up` downloads two images (`postgres:17-alpine` and `quay.io/keycloak/keycloak:26.8.2`, the second about 450 MB), so you need an internet connection and a few minutes.

You need no editor extension. To open the `.drawio` diagrams install the VS Code extension `hediet.vscode-drawio` (VS Code: https://code.visualstudio.com/download) or drag the file onto https://app.diagrams.net.

## Get the code

The code is shipped in one zip, `packs/platform.zip`, and also lives in this repository under `capstones/platform/source/`. Choose one way.

**A. From the zip (no Git needed).** Download `packs/platform.zip` from https://github.com/Uee03/Code101 (or take it from a clone), then:

**Terminal (PowerShell; folder: the folder that holds `platform.zip`)**
```powershell
Expand-Archive -Path platform.zip -DestinationPath $HOME\code101
cd $HOME\code101\platform\phase-4-conformance\04-conformance-script\code
```

**Terminal (macOS and Linux; folder: the folder that holds `platform.zip`)**
```bash
unzip platform.zip -d ~/code101
cd ~/code101/platform/phase-4-conformance/04-conformance-script/code
```
On Debian and Ubuntu install `unzip` first (`sudo apt install unzip`). You are now in the finished platform folder, called "the code folder" below.

**B. From a clone.**

**Terminal (any folder where you keep projects)**
```powershell
git clone https://github.com/Uee03/Code101.git
cd Code101\capstones\platform\source\phase-4-conformance\04-conformance-script\code
```
On macOS and Linux the second line is `cd Code101/capstones/platform/source/phase-4-conformance/04-conformance-script/code`.

The code folder contains `openapi.yaml`, `docker-compose.yml`, `.env.example`, `requirements.txt`, `.gitignore`, `db/`, `keycloak/` and `scripts/`.

## Configure

Compose and the scripts read settings from a file named `.env` that you create by copying the committed template. All values are fake and for your computer only. The template is shown in full in chapter [03](tutorials/phase-3-identity/03-keycloak-identity.md) (step 3).

**Terminal (PowerShell; folder: the code folder)**
```powershell
Copy-Item .env.example .env
```
**Terminal (macOS and Linux; folder: the code folder)**
```bash
cp .env.example .env
```

| Variable in `.env` | Default | Used by | Change it? |
|--------------------|---------|---------|------------|
| `POSTGRES_DB` | `tasksteams` | Compose: database name | No |
| `POSTGRES_USER` | `tasks_admin` | Compose: administrator that owns the tables | No |
| `POSTGRES_PASSWORD` | `tasks_admin_local_only` | Compose: its password | No (fake, local only). Changing it after the first start has no effect until `down -v` |
| `POSTGRES_PORT` | `5432` | Compose: host port of Postgres | Only if 5432 is taken (see below) |
| `KEYCLOAK_ADMIN` | `kcadmin` | Compose: Keycloak admin console user | No |
| `KEYCLOAK_ADMIN_PASSWORD` | `kcadmin_local_only` | Compose: its password | No |
| `KEYCLOAK_PORT` | `8180` | Compose: host port of Keycloak and part of the token issuer | Only if 8180 is taken; then the issuer changes too (see below) |
| `TASKS_NETWORK` | `tasksteams-net` | Compose: network name that the backends join | No |

`.env` is listed in `.gitignore`; never commit it. The scripts read their settings from **operating-system environment variables, not from `.env`**; the defaults match this table, so you set them only when you changed a port:

| Variable (script) | Default | Meaning |
|-------------------|---------|---------|
| `BASE_URL` | `http://127.0.0.1:8000` | Address of the backend under test |
| `KEYCLOAK_URL` | `http://127.0.0.1:8180` | Where the script reaches Keycloak |
| `TOKEN_ISSUER` | `http://localhost:8180/realms/tasksteams` | The issuer every token must carry (follows `KEYCLOAK_PORT`) |
| `KEYCLOAK_REALM` | `tasksteams` | Realm name |
| `POSTGRES_HOST`, `POSTGRES_PORT` | `127.0.0.1`, `5432` | Where the script checks that Postgres answers |
| `SMOKE_ALICE_PASSWORD`, `SMOKE_BOB_PASSWORD` | `alice-local-fake`, `bob-local-fake` | Passwords of the test users alice and bob |

Set one for the current terminal only: PowerShell `$env:BASE_URL = "http://127.0.0.1:8000"`; macOS and Linux `export BASE_URL=http://127.0.0.1:8000`.

**Host ports.** Compose publishes both services on `127.0.0.1` only, so nothing on your network can reach them.

| Port | Service | Notes |
|------|---------|-------|
| 5432 | Postgres | Also used by the Databases track labs: run one at a time |
| 8180 | Keycloak | Container port 8080; the management port 9000 is not published |
| 8000 | the backend API | Only one backend at a time |
| 4200 | Angular dev server | |
| 5173 | React (Vite) dev server | |
| 8080, 8081 | not used here | Taken by the Docker 101 labs |

**Fix a port conflict.** Find the program that holds the port (here 5432; use your port):

**Terminal (PowerShell)**
```powershell
netstat -ano | findstr :5432
Get-Process -Id 4321
```
The last number of the `LISTENING` line is the process id (`4321` is an example); `Get-Process` shows its name. Stop it with `Stop-Process -Id 4321`, or stop the Docker container that holds it. **Terminal (macOS and Linux)**: `lsof -i :5432`. To see Docker containers that publish ports: `docker ps --format "{{.Names}} {{.Ports}}"`, then `docker stop <name>`. If you cannot stop the other program, set `POSTGRES_PORT=5433` in `.env` and `$env:POSTGRES_PORT = "5433"` (or `export POSTGRES_PORT=5433`) for the script. For Keycloak, `KEYCLOAK_PORT=8181` in `.env` also changes the issuer: set `KEYCLOAK_URL=http://127.0.0.1:8181` and `TOKEN_ISSUER=http://localhost:8181/realms/tasksteams` for the script, and use the same values in every backend and client.

**Diagram 3: how the files and ports fit together.** Open [diagrams/03-deployment.drawio](diagrams/03-deployment.drawio) (same viewer as above).

How to read it:
- The big grey box is your computer. Grey boxes on the left are files from the code folder; Compose mounts them into the containers.
- The blue frame is the Docker network `tasksteams-net` with two containers: `db` (Postgres, green) and `keycloak` (yellow). `pg_data` is the volume that keeps the database between restarts; `down -v` deletes it.
- `db/schema.sql` and `db/seed.sql` run once, on an empty `pg_data`; the realm file is imported once, when the realm does not exist yet. That is why you run `down -v` after editing either.
- The two white boxes are the only host ports, both on 127.0.0.1. The backend (port 8000) runs on the host in this picture and reaches Postgres and Keycloak through those ports; the conformance script calls the backend (18 API checks) and Keycloak (token requests).

## Run it

All steps use the code folder from "Get the code". On macOS and Linux write `python3` where this page says `python`.

1. **Start Docker.** Start Docker Desktop (Windows, macOS) and wait until it says the engine is running. Check from any terminal:
   ```powershell
   docker info --format "{{.ServerVersion}} | {{.OSType}}"
   ```
   Expected: `29.9.3 | linux` (your version may be newer). If it prints an error, see Troubleshooting.
2. **Create `.env`** as shown under "Configure". Check that it exists:
   ```powershell
   Get-Content .env
   ```
   Expected: nine lines, the comment starting `# Disposable local practice only` and the eight settings of the table. On macOS and Linux use `cat .env`.
3. **Start Postgres and Keycloak** (folder: the code folder):
   ```powershell
   docker compose -p platform up -d --wait
   ```
   `-p platform` names the stack; every later command uses the same name. `--wait` returns when both health checks pass. The first run pulls the two images, which takes a few minutes; later starts take about 20 seconds. Typical end of the output (the order of the lines varies, and extra lines such as `Started` or `Waiting` may appear):
   ```text
    Network tasksteams-net Created
    Volume platform_pg_data Created
    Container platform-db-1 Created
    Container platform-keycloak-1 Created
    Container platform-db-1 Healthy
    Container platform-keycloak-1 Healthy
   ```
4. **Check the containers:**
   ```powershell
   docker compose -p platform ps --format "{{.Service}} {{.State}} {{.Health}}"
   ```
   Expected:
   ```text
   db running healthy
   keycloak running healthy
   ```
5. **Count the demo data** (Postgres runs the schema and the seed on the first start):
   ```powershell
   docker compose -p platform exec -T db psql -X -q -U tasks_admin -d tasksteams -c "SELECT (SELECT count(*) FROM users) AS users, (SELECT count(*) FROM teams) AS teams, (SELECT count(*) FROM projects) AS projects, (SELECT count(*) FROM tasks) AS tasks, (SELECT count(*) FROM comments) AS comments"
   ```
   Expected:
   ```text
    users | teams | projects | tasks | comments
   -------+-------+----------+-------+----------
        3 |     2 |        3 |     8 |        3
   (1 row)
   ```
6. **Open the Keycloak admin console** at http://localhost:8180 in a browser. Choose **Administration Console** and sign in with `kcadmin` and `kcadmin_local_only` (the values of `KEYCLOAK_ADMIN` and `KEYCLOAK_ADMIN_PASSWORD`). Open the realm list at the top left: `tasksteams` is there.
7. **Validate the contract** (optional; needs Python packages, so use a virtual environment; folder: the code folder):
   ```powershell
   python -m venv .venv
   .venv\Scripts\Activate.ps1
   pip install -r requirements.txt
   python scripts/check_openapi.py
   ```
   On macOS and Linux: `python3 -m venv .venv`, `source .venv/bin/activate`, `pip install -r requirements.txt`, `python3 scripts/check_openapi.py`. Expected last line: `OpenAPI 3.1.1 valid: 27 operations, 33 schemas`.

## Check it works

Run the infrastructure checks (folder: the code folder; Postgres and Keycloak running):

```powershell
python scripts/conformance.py --infra-only
```
Expected output (exit code 0):
```text
PASS  keycloak discovery (issuer matches, PKCE S256 offered)
PASS  token for alice (iss, aud tasks-api, sub, role admin, three scopes)
PASS  token for bob (role member only)
PASS  postgres reachable (127.0.0.1:5432 answers the Postgres protocol)
4 passed, 0 failed
```
This capstone contains no backend, so the 14 API checks cannot pass here. Do not run the script without `--infra-only` until a backend capstone listens on port 8000; then `python scripts/conformance.py` must print `18 passed, 0 failed`.

## Stop and clean up

**Terminal (folder: the code folder)**
```powershell
docker compose -p platform down -v --remove-orphans
```
This removes the two containers, the volume `platform_pg_data` (all database data) and the network `tasksteams-net`. Typical output (order varies):
```text
 Container platform-keycloak-1 Removed
 Container platform-db-1 Removed
 Volume platform_pg_data Removed
 Network tasksteams-net Removed
```
The downloaded images stay on disk for the next start; free the space with `docker image rm postgres:17-alpine quay.io/keycloak/keycloak:26.8.2`. Optional: delete the local settings (`Remove-Item .env` or `rm .env`) and leave the virtual environment with `deactivate`. A backend or client capstone that uses this platform expects the stack to be up; run `down -v` only when you are finished with all of them.

## Troubleshooting

Messages marked "typical" differ slightly between versions.

| What you see | Cause | Fix |
|--------------|-------|-----|
| `error during connect: ... open //./pipe/dockerDesktopLinuxEngine: The system cannot find the file specified` (Windows, typical) or `Cannot connect to the Docker daemon at unix:///var/run/docker.sock. Is the docker daemon running?` (macOS, Linux) | Docker Desktop (or the Docker service) is not running | Start Docker Desktop and wait for "Engine running"; on Linux `sudo systemctl start docker`; then repeat the command |
| `Bind for 127.0.0.1:5432 failed: port is already allocated` or `... listen tcp 127.0.0.1:5432: bind: Only one usage of each socket address ...` (typical) | Another Postgres, a Databases track lab or an old stack holds the port | "Fix a port conflict" above; for the same stack run `docker compose -p platform down -v` first |
| `up --wait` ends with `container platform-keycloak-1 is unhealthy` (typical) or takes minutes | Keycloak is slow on a cold start or Docker has too little memory | `docker compose -p platform logs keycloak`; give Docker at least 4 GB; run `docker compose -p platform up -d --wait` again |
| `FAIL  keycloak discovery: Remote end closed connection without response` or `[WinError 10061] ... actively refused it` right after `up` | The script ran before Keycloak or Postgres was ready, or a container is stopped | Wait 10 seconds and rerun; check `docker compose -p platform ps` |
| `FAIL  token for bob: token endpoint answered 401: Invalid user credentials` | Wrong password in `SMOKE_BOB_PASSWORD`; five failures lock the account for 60 seconds | Unset the variable (default `bob-local-fake`), wait 60 seconds |
| `FAIL  token for alice: 'sub'` | The realm file lost its standard client scopes (chapter 03, part 2) | Restore the realm file from the zip, `down -v`, start again |
| `psql:/docker-entrypoint-initdb.d/01-schema.sql: error: could not read from input file: Is a directory` | `db/schema.sql` was not found next to `docker-compose.yml`; Docker created a folder instead | Run in the code folder, restore `db/schema.sql`, delete the stray folder, `down -v`, start again |
| You edited `db/schema.sql`, `db/seed.sql` or the realm JSON and nothing changed | Both are read only on first start of an empty database or when the realm does not exist | `docker compose -p platform down -v`, then `up -d --wait` |
| `Network tasksteams-net Resource is still in use` on `down` (typical) | A backend or another stack still uses the network | Stop that stack or container first, then `down` again |
| `Activate.ps1 cannot be loaded because running scripts is disabled on this system` (typical) | PowerShell blocks scripts | `Set-ExecutionPolicy -Scope CurrentUser -ExecutionPolicy RemoteSigned`, answer `Y`, activate again |
| `python` is not found (Windows) | Python is not installed, or the terminal was opened before the install | Install Python, close the terminal, open a new one; on macOS and Linux type `python3` |
| `FAIL  health: <urlopen error [WinError 10061] ...>` | You ran the script without `--infra-only` and no backend is listening on 8000 | Add `--infra-only`, or start a backend capstone first |
| 401 `unauthorized` from a backend after about 5 minutes of manual `curl` calls | Access tokens live 5 minutes (`accessTokenLifespan: 300`) | Request a new token; the script does it on every run |
| Browser console says `blocked by CORS policy` when a web client calls the backend | The backend allows only `http://localhost:4200` and `http://localhost:5173` | Open the client at `localhost`, not `127.0.0.1`, and on port 4200 or 5173 |

## Where to start

- **New to Git, HTTP, OpenAPI or OAuth?** Do the four primers first (about 3 hours), then chapters 01 to 04 in order.
- **Otherwise** read [TDD](TDD.md) sections 3, 4 and 6 (about 20 minutes), then do chapters 01 to 04 in order, or go straight to "Run it" with the finished platform and continue with a backend capstone and then a client capstone.

### Chapter 0: primers
Each primer starts from zero, takes 30 to 45 minutes and uses the platform's own examples (Tasks and Teams, `/v1/tasks`, the realm `tasksteams`, ports 8000 and 8180). Their code is in `platform/phase-0-primers/` (see its `PACK-README.md`).

| Primer | Topic | Time |
|--------|-------|------|
| [01 Git and GitHub](tutorials/phase-0-primers/01-git-and-github.md) | install Git, commit, branch, diff, push, clone Code101, never commit secrets | 40 min |
| [02 HTTP and REST](tutorials/phase-0-primers/02-http-and-rest.md) | requests, responses, methods, status codes, JSON, first calls with `curl` and PowerShell | 45 min |
| [03 Reading an OpenAPI file](tutorials/phase-0-primers/03-reading-an-openapi-file.md) | paths, operations, schemas, components, security, `$ref`, viewers and generated clients | 45 min |
| [04 OAuth 2, OIDC and Keycloak](tutorials/phase-0-primers/04-oauth2-oidc-and-keycloak.md) | tokens, JWT, authorization code flow with PKCE, realm, client, role, token validation | 45 min |

**Read first:** [chapter 01, The OpenAPI contract](tutorials/phase-1-contract/01-openapi-contract.md).

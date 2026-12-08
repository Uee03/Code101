# Web client, Angular

You will build the Angular 22 web client of the "Tasks and Teams" platform: users sign in with Keycloak (authorization code flow with PKCE), browse teams, projects and tasks, edit with `ETag` and `If-Match`, handle errors and conflicts, and admins read the audit log. At the end you have a finished app that runs on `http://localhost:4200` against **any backend on `http://localhost:8000`** and **Keycloak on `http://localhost:8180`**, plus a production image served by nginx. The sibling [web-react](../web-react/README.md) client has the same screens, requirement ids (`W-xx`) and phases: build one, or both, and compare.

<!-- requirements-link -->
**What to install:** every tool, SDK, package and Docker image this capstone needs is listed in [REQUIREMENTS.md](REQUIREMENTS.md).

<!-- verify-status:start -->
> **Verification (generated from the verify record):** 0 of 5 labs pass, 5 not run yet. A lab counts as verified when its code ran in a clean folder and printed what the lesson shows. Live state: [VERIFY-STATUS](../../docs/VERIFY-STATUS.md).
<!-- verify-status:end -->

| Chapter | What you build | Requirements | Time |
|---------|----------------|--------------|------|
| [01 Create the app, generate the client](tutorials/phase-1-setup/01-create-app-generate-client.md) | Angular workspace, typed client generated from `openapi.yaml`, Node smoke script | W-01 to W-05 | about 3 h |
| [02 Sign in with Keycloak](tutorials/phase-2-auth/02-sign-in-keycloak.md) | PKCE sign-in, token storage in memory, single-flight renewal, guards | W-06 to W-12 | about 5 h |
| [03 Screens, stores and pagination](tutorials/phase-3-screens/03-screens-stores-pagination.md) | Ten screens, signal stores, cursor paging, idempotent creates | W-13 to W-22, W-30 | about 6 h |
| [04 Problem details, 412, offline, WCAG](tutorials/phase-4-errors/04-problem-details-conflicts-offline-wcag.md) | Error handling, optimistic edits with conflict dialog, offline mode, accessibility | W-23 to W-28, W-33 | about 4 h |
| [05 Docker, nginx, CSP](tutorials/phase-5-ship/05-build-run-ship.md) | Production image, strict CSP, cleanup | W-29, W-31, W-32 | about 2 h |

Start with chapter 01. Full design (requirements, diagrams, security): [TDD.md](TDD.md). Platform contract and infrastructure: [platform](../platform/README.md). Terms: [GLOSSARY.md](GLOSSARY.md). Version sources: [VERSIONS.md](VERSIONS.md).

**Diagram 1: system context.** Open [diagrams/01-system-context.drawio](diagrams/01-system-context.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it:
- The learner uses the Angular SPA on port 4200. The SPA signs in at Keycloak (8180) with the code flow and PKCE, and calls one backend (8000) with JSON and a bearer token.
- The backend checks the token against Keycloak's signing keys and reads PostgreSQL (5432). Any of the four backends (Python, ASP.NET, Go, Rust) fits the same box.
- The dashed arrow is build time: `contract/openapi.yaml` becomes the typed client with `npm run api:gen`.

## What to install

Install everything in this table **before chapter 01**. Run the check command; the output must look like the "You should see" column.

| Tool | Version | Why you need it | Install: Windows (PowerShell) | Install: macOS | Install: Linux | Check, and you should see | Download |
|------|---------|-----------------|-------------------------------|----------------|----------------|---------------------------|----------|
| Git | any 2.x | get the Code101 folder, read file history | `winget install --id Git.Git -e --source winget`, then open a new terminal | `brew install git` | `sudo apt install git` | `git --version` prints `git version 2.` and a number | https://git-scm.com/downloads |
| Docker Desktop (Linux containers, Compose v2) | current stable | runs PostgreSQL 17, Keycloak 26.8.2 and the Python API for the checks, and builds the production image | `wsl --install`, restart if asked, then `winget install -e --id Docker.DockerDesktop` | `brew install --cask docker` | Docker Engine and the Compose plugin: https://docs.docker.com/engine/install/ | `docker compose version` prints `Docker Compose version v2.` and a number; `docker info` prints a `Server:` section without an error | https://docs.docker.com/desktop/setup/install/windows-install/ |
| Node.js with npm | Node 26.13.1, npm 11.20.0 (any Node 26.x works; Angular 22 accepts `^26.0.0`) | runs `npm`, the Angular build, `ng-openapi-gen` and `tsx`; the Angular CLI is **not** installed globally | `winget install --id OpenJS.NodeJS -e --version 26.13.1`, then open a new terminal | `brew install node@26` | download from https://nodejs.org/en/download (choose Linux and your package manager) | `node --version` prints `v26.` and a number; `npm --version` prints `11.` and a number | https://nodejs.org/en/download/archive/v26.13.1 |
| Python | 3.12 or newer | the SHA-256 check of `contract/openapi.yaml` (chapters 01 to 05) and the platform's `conformance.py` | `winget install --id Python.PythonInstallManager -e`, then follow Python 101 lesson 01 step 2 (open a new terminal afterwards) | `brew install python` | `sudo apt install python3 python3-venv` | `python --version` (macOS and Linux: `python3 --version`) prints `Python 3.12` or higher | https://www.python.org/downloads/ |
| A current browser | Edge, Chrome, Firefox or Safari | sign-in, the screens and the manual checks | already installed on most systems | already installed | `sudo apt install firefox` or any browser | open `http://localhost:4200/` in chapter 01 | your browser's site |
| curl | any | header checks in chapter 05 | `curl.exe` is part of Windows 11; check `curl.exe --version` | already installed | `sudo apt install curl` | `curl --version` prints a version line (Windows: `curl.exe --version`) | https://curl.se/download.html |
| VS Code with "Draw.io Integration" (optional) | any | only to open the `.drawio` diagrams; the Markdown text explains every diagram | `winget install --id Microsoft.VisualStudioCode -e` | `brew install --cask visual-studio-code` | https://code.visualstudio.com/download | the extension id is `hediet.vscode-drawio` | https://code.visualstudio.com/download |

Docker Desktop settings (Windows): `wsl --install` and the Docker Desktop installer need an **administrator** PowerShell (right-click PowerShell, "Run as administrator"). Then open Docker Desktop, Settings, General, and keep "Use the WSL 2 based engine" ticked; Docker needs at least 4 GB of memory ([SETUP](../../docs/SETUP.md) lists 8 GB of RAM for Windows and 4 GB of Docker memory for macOS). Start Docker Desktop and wait until it says the engine is running before every session. Exact reasons and troubleshooting for Docker: [SETUP](../../docs/SETUP.md).

Node.js install notes: if `winget` reports that version 26.13.1 does not exist, run `winget show OpenJS.NodeJS --versions` and install any listed 26.x (`winget install --id OpenJS.NodeJS -e --version <that version>`). On macOS, if `node --version` does not print `v26.` after `brew install node@26`, run `brew link --overwrite node@26` (or add the `PATH` line that `brew` prints) and open a new terminal.

Prerequisite knowledge: the Web 101 lessons 03, 06, 07, 10 and 11 (`tutorials/web`), and the platform chapters 01 and 03.

## Get the code

1. Find the **Code101 folder**: the folder that contains `capstones\`, `packs\`, `scripts\` and `tutorials\`. All commands below say "Code101 folder" for it.
2. Create your work folder (PowerShell, in the Code101 folder). Chapter 01 fills it:
   ```powershell
   New-Item -ItemType Directory -Force work\web-angular | Out-Null
   ```
   macOS and Linux (in the Code101 folder): `mkdir -p work/web-angular`
3. The finished code of every chapter is also shipped, so you can compare or skip ahead:
   - in the repository: `capstones\web-angular\source\phase-N-slug\NN-slug\code`;
   - as a download: unzip `packs\web-angular.zip` (Windows: right-click, Extract All; macOS: double-click; Linux: `unzip packs/web-angular.zip`), open `web-angular\phase-N-slug\NN-slug\code`.
   Each `code` folder is the **whole app at the end of that chapter**, with its `contract\` and `smoke-backend\` folders, `package-lock.json` and exercise files. It never contains `node_modules`, `dist`, `.angular` or the generated `src\app\api` folder: `npm run api:gen` creates the last one.
4. To start at a later chapter, copy that chapter's `code` folder into `work\web-angular` (the folder must be empty first):
   ```powershell
   Copy-Item capstones\web-angular\source\phase-3-screens\03-screens-stores-pagination\code\* work\web-angular -Recurse -Force
   ```
   macOS and Linux: `cp -R capstones/web-angular/source/phase-3-screens/03-screens-stores-pagination/code/. work/web-angular/`

## Configure

Nothing in this capstone needs a secret. Every value below is a fake local value for a disposable stack; never reuse them anywhere real.

**Angular configuration** (`src/environments/environment.ts`, shown in full in chapter 01, Step 3):

| Key | Default | Change it? |
|-----|---------|------------|
| `apiBaseUrl` | `http://localhost:8000` | Only if your backend runs on another host or port; then rebuild. Switching between the Python, ASP.NET, Go and Rust backends needs no change |
| `issuer` | `http://localhost:8180/realms/tasksteams` | No. It must equal the token's `iss` claim character for character, which is why you always browse `localhost`, never `127.0.0.1` |
| `clientId` | `tasks-web` | No. It is the public, PKCE-only Keycloak client of the realm |
| `scopes` | `openid profile email tasks:read tasks:write` | No. `tasks:admin` is added by the step-up sign-in |

**Backend stack for the checks** (`smoke-backend/.env`). `smoke-backend` is created in chapter 01, Step 2, and chapter 01, Step 6 shows `.env.example` in full with a comment per variable. You create the real file once, inside the app folder, in "Run it" step 1 below (or any time later) with:

```powershell
Copy-Item smoke-backend\.env.example smoke-backend\.env
```
macOS and Linux: `cp smoke-backend/.env.example smoke-backend/.env`. The file is git-ignored.

| Variable | Default | Change it? |
|----------|---------|------------|
| `POSTGRES_DB`, `POSTGRES_USER`, `POSTGRES_PASSWORD`, `POSTGRES_PORT` | `tasksteams`, `tasks_admin`, `tasks_admin_local_only`, `5432` | No (local only). Change `POSTGRES_PORT` only if 5432 is taken and you cannot stop the other program |
| `KEYCLOAK_ADMIN`, `KEYCLOAK_ADMIN_PASSWORD`, `KEYCLOAK_PORT` | `kcadmin`, `kcadmin_local_only`, `8180` | No. The realm file, the issuer and the Angular config all assume 8180 |
| `TASKS_NETWORK` | `tasksteams-net` | No |
| `TASKS_APP_PASSWORD` | `tasks_app_local_only` | No. The database role `tasks_app` is created with this password by `db/schema.sql` |
| `DATABASE_URL`, `LOG_LEVEL`, `PUBLIC_BASE_URL`, `ENABLE_DOCS` | see the file | No. These are for running the API outside Docker; the container gets its own values from `docker-compose.override.yml` |
| `TOKEN_ISSUER`, `TOKEN_AUDIENCE`, `JWKS_URL`, `TOKEN_LEEWAY_SECONDS` | `http://localhost:8180/realms/tasksteams`, `tasks-api`, the Keycloak keys URL, `30` | No |
| `RATE_LIMIT_USER`, `RATE_LIMIT_ANONYMOUS`, `RATE_LIMIT_WINDOW_SECONDS`, `MAX_BODY_BYTES` | `100`, `30`, `60`, `1048576` | No |
| `CORS_ORIGINS`, `ENABLE_HSTS` | `http://localhost:4200,http://localhost:5173`, `false` | No. Only these two origins may call the API from a browser |

**Test users** (fake, from the realm file): `alice` / `alice-local-fake` (has the `admin` role; member of Platform Team and Mobile Team) and `bob` / `bob-local-fake` (no `admin` role).

**Ports** (every port is published on `127.0.0.1` only):

| Port | Use | If it is already in use |
|------|-----|-------------------------|
| 4200 | Angular dev server (`npm start`); in chapter 05 also the nginx container for a real sign-in test | Stop the other program (see below). Angular says `Port 4200 is already in use` |
| 8000 | The backend API | Another Tasks and Teams backend or stack is running: stop it |
| 8180 | Keycloak | Same: another stack is running |
| 5432 | PostgreSQL | Another Postgres (a Databases lab, a local install) is running: stop it |
| 8200 | nginx container for the plain smoke check in chapter 05 only | Stop what uses it, or run the check on another free port: sign-in does not work there anyway |

Find what owns a port. Windows (PowerShell):
```powershell
Get-NetTCPConnection -LocalPort 8000 -State Listen | Select-Object LocalAddress,LocalPort,OwningProcess
Get-Process -Id <OwningProcess>
```
macOS and Linux: `lsof -i :8000`. When it is a Docker container, `docker ps` shows its name; stop it with `docker stop <name>` (or `docker compose -p <project> down -v --remove-orphans` for a whole project). Stop only what you started.

## Run it

Do this after chapter 01 (or with any finished `code` folder). Use two terminals, both starting in the app folder (`work\web-angular`, or a pack `code` folder).

1. **Terminal 1, create the backend config** (skip if you already did):
   ```powershell
   Copy-Item smoke-backend\.env.example smoke-backend\.env
   ```
2. **Terminal 1, start PostgreSQL, Keycloak and the Python API** (first start downloads images and builds the API; Keycloak needs one to three minutes, so the wait limit is 400 seconds):
   ```powershell
   Push-Location smoke-backend
   docker compose -p angular-manual up -d --build --wait --wait-timeout 400
   docker compose -p angular-manual ps
   Pop-Location
   ```
   macOS and Linux: `(cd smoke-backend && docker compose -p angular-manual up -d --build --wait --wait-timeout 400 && docker compose -p angular-manual ps)`.
   You should see lines like ` Container angular-manual-db-1 Healthy`, ` Container angular-manual-keycloak-1 Healthy` and ` Container angular-manual-api-1 Healthy` (order and spacing vary), then a table in which the `STATUS` column of `db`, `keycloak` and `api` ends with `(healthy)`.
3. **Terminal 1, check the API answers** (Windows: `curl.exe`; macOS and Linux: `curl`):
   ```powershell
   curl.exe -i http://localhost:8000/health
   ```
   The first line is `HTTP/1.1 200 OK`.
4. **Terminal 1, install, generate the client and start the dev server** (in the app folder). The first command downloads about 270 packages; the second generates `src\app\api` and builds; the third keeps running:
   ```powershell
   npm ci --no-audit --no-fund
   npm run build
   npm start
   ```
   You should see `added ... packages` after the first, then `Generation from contract/openapi.yaml finished with 33 models and 7 services.`, `Generated 27 operations: getHealth, getMe, listTasks` and `Application bundle generation complete.` after the second. `npm start` prints a line with `http://localhost:4200/` and then waits: leave this terminal open. (A project you typed yourself in chapter 01 has no lockfile yet: run `npm install --package-lock-only --no-audit --no-fund` once before `npm ci`.)
5. **Terminal 2, open the app folder again and call the dev server**:
   ```powershell
   curl.exe -I http://localhost:4200/
   ```
   The first line is `HTTP/1.1 200 OK`.
6. **Browser**: open `http://localhost:4200/` (never `127.0.0.1`). Chapter 01 shows a heading "Tasks and Teams"; from chapter 02 you see the Login page.

## Check it works

In terminal 2, in the app folder:

```powershell
npm run smoke
```

The smoke script gets a token for the fake client `tasks-smoke`, then calls the API through the generated client. Chapters 04 and 05 print the whole list below, in this order. Chapter 01 prints only the `Anonymous`, `health` and `me` lines; chapter 02 adds the first three lines before them; chapter 03 adds the `teams` and `tasks` lines after them.

```text
authorization: code_challenge_method=S256; login page: 200
Tokens: memory only; nonce and PKCE_verifier: sessionStorage; ts.hint: non-secret localStorage flag
Bearer host boundary and returnUrl: checked
Anonymous request: 401 Unauthorized
Anonymous detail: A bearer access token is required.
health: ok
me: alice (admin)
teams: 2
tasks page: 2
tasks page: 2
tasks page: 1
tasks: 5; nextCursor: null
Idempotent-Replayed: true
412 precondition-failed
detail: The task changed since you read it (current version 2).
404 not-found
detail: The task was not found.
422 validation-error
detail: One or more fields are invalid.
field: /title
429 canned Retry-After: 2
```

Then do the browser checks of the chapter you finished (sign-in as `alice` / `alice-local-fake`). They need a human: sign-in, storage inspection, six-minute renewal, sign-out, keyboard and contrast, conflict dialog, offline mode.

Using another backend instead of `smoke-backend`: stop `smoke-backend` first (next section), start the platform and a backend capstone as their READMEs say, and check that `python scripts/conformance.py` in the platform prints `18 passed, 0 failed`. The Angular app needs no change.

## Stop and clean up

1. Terminal 1: press `Ctrl+C` to stop the dev server.
2. Remove the temporary stack, its volume, its network and the API image (Windows PowerShell, in the app folder):
   ```powershell
   Push-Location smoke-backend
   docker compose -p angular-manual down -v --remove-orphans
   Pop-Location
   docker image rm angular-manual-api
   docker ps -a
   docker volume ls
   docker network ls
   ```
   macOS and Linux: `(cd smoke-backend && docker compose -p angular-manual down -v --remove-orphans)` and the same `docker` commands. You should see `Removed` lines for the three containers, the volume `angular-manual_pg_data` and the network `tasksteams-net`; the last three commands list nothing of this lab (only Docker's own `bridge`, `host` and `none` networks remain). Chapter 05 adds a second image, `angular-manual-web`, and its cleanup.
3. Optional: delete `smoke-backend\.env`. It holds only fake values and is git-ignored.

## Troubleshooting

| Symptom (typical message) | Cause | Fix |
|---------------------------|-------|-----|
| `failed to connect to the docker API ... check if the path is correct and if the daemon is running` or `Cannot connect to the Docker daemon` | Docker Desktop is not running | Start Docker Desktop, wait for "Engine running", repeat the command |
| `Bind for 127.0.0.1:8000 failed: port is already allocated` (also 8180, 5432) | Another stack or program owns the port | Find it with the commands under "Ports", stop it, run `docker compose -p angular-manual down -v --remove-orphans` and start again |
| `up --wait` times out, or `keycloak` is `starting` for minutes | First Keycloak start imports the realm and is slow | Wait; read `docker compose -p angular-manual logs --tail 50 keycloak`; if it still fails, run the clean-up above and start again |
| `Port 4200 is already in use` | An older `npm start` or the nginx container of chapter 05 owns 4200 | Stop it (`Ctrl+C` in its terminal, or `docker rm -f angular-manual-web`) |
| `npm error code EBADENGINE` or a TypeScript peer-version error | Wrong Node version | Install Node 26 (table above), open a new terminal, run `node --version` |
| `ng-openapi-gen` fails: cannot read `contract/openapi.yaml` | The contract was not copied | Do chapter 01 Step 2, or copy the pack's `contract\openapi.yaml` |
| Keycloak page: `Invalid parameter: redirect_uri` | You opened the app on another origin (`127.0.0.1`, 8200 or another port) | Use exactly `http://localhost:4200/` |
| Browser console: `blocked by CORS policy` | Same wrong origin, or a backend that is not running | Use `http://localhost:4200/`; check step 3 above |
| Login shows an error, or every call answers `401` | The API's `TOKEN_ISSUER` does not equal the token issuer, or the token expired | Use `localhost`, not `127.0.0.1`; the app renews the token at about 75 % of its 5-minute life, so sign in again if the Keycloak session (30 minutes idle) has ended |
| `Missing ETag. Check backend CORS Expose-Headers.` | The backend does not expose the `ETag` header | Use a backend that passes the conformance script |

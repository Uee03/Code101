# Web client, React - Tasks and Teams

You build the React web client of the Tasks and Teams platform in five chapters. At the end you have a React 19 + TypeScript single-page app that signs users in with Keycloak (authorization code with PKCE, tokens kept in memory), talks to any one of the four backends through a typed client generated from `openapi.yaml`, shows ten screens (teams, projects, tasks, comments, audit log), handles conflicts (412), errors, offline and keyboard use, and ships as a non-root nginx Docker image with a strict Content Security Policy. The same five chapters and screen names exist for [web-angular](../web-angular/README.md), so you can choose one or compare them.

<!-- requirements-link -->
**What to install:** every tool, SDK, package and Docker image this capstone needs is listed in [REQUIREMENTS.md](REQUIREMENTS.md).

<!-- verify-status:start -->
> **Verification (generated from the verify record):** 0 of 5 labs pass, 5 not run yet. A lab counts as verified when its code ran in a clean folder and printed what the lesson shows. Live state: [VERIFY-STATUS](../../docs/VERIFY-STATUS.md).
<!-- verify-status:end -->

| Chapter | Title | Time | Requirements | Folder inside the zip (`web-react/`) |
|---|---|---|---|---|
| 01 | [Create the app, generate the client](tutorials/phase-1-setup/01-create-app.md) | 180 min | W-01 to W-05 | `phase-1-setup/01-create-app/` |
| 02 | [Sign in with Keycloak](tutorials/phase-2-auth/02-sign-in.md) | 300 min | W-06 to W-12 | `phase-2-auth/02-sign-in/` |
| 03 | [Screens, queries and pagination](tutorials/phase-3-screens/03-screens-and-state.md) | 360 min | W-13 to W-22, W-30 | `phase-3-screens/03-screens-and-state/` |
| 04 | [Problem details, 412, offline, WCAG](tutorials/phase-4-errors/04-errors-and-accessibility.md) | 240 min | W-23 to W-28, W-33 | `phase-4-errors/04-errors-and-accessibility/` |
| 05 | [Docker, nginx, CSP](tutorials/phase-5-ship/05-build-run-ship.md) | 120 min | W-29, W-31, W-32 | `phase-5-ship/05-build-run-ship/` |

Every phase folder holds the **whole app** as it is at the end of that chapter, so you can start at any chapter. The design (requirements, security, architecture, diagrams) is in [TDD.md](TDD.md); terms are in [GLOSSARY.md](GLOSSARY.md).

**Read first:** [chapter 01](tutorials/phase-1-setup/01-create-app.md). Before it, finish Web 101 lessons 03, 04, 06 to 12 (forms, CSS layout, JavaScript, DOM, TypeScript, `fetch`) and the platform chapters 01 (contract) and 03 (Keycloak).

## What to install

Install these once on the computer that runs the labs. Close and reopen your terminal after installing, then run the check command.

| Tool | Version used | Why it is needed | Windows 11 (PowerShell) | macOS | Linux | Check command and expected output |
|---|---|---|---|---|---|---|
| Docker Desktop (Linux containers, Compose) | Engine 29.9.3; any current release works | Runs the temporary backend fixture (Postgres, Keycloak, Python API) and the nginx image | `winget install --id Docker.DockerDesktop --exact` | `brew install --cask docker` | Docker Engine and the Compose plugin: [docs.docker.com/engine/install](https://docs.docker.com/engine/install/) | `docker compose version` prints `Docker Compose version v` and a release number; `docker info --format "{{.ServerVersion}}"` prints a version such as `29.9.3` |
| Node.js | 26.13.1 | Builds and runs the React app (Vite, TypeScript, tsx scripts) | Download the installer for 26.13.1 from [nodejs.org/en/about/previous-releases](https://nodejs.org/en/about/previous-releases), or `winget install --id OpenJS.NodeJS --exact --version 26.13.1` | Same installer, or `brew install fnm` then `fnm install 26.13.1` and `fnm use 26.13.1` | Same installer, or install `fnm` ([github.com/Schniz/fnm](https://github.com/Schniz/fnm)) then `fnm install 26.13.1` and `fnm use 26.13.1` | `node --version` prints `v26.13.1` |
| npm | 11.20.0 (comes with Node.js) | Installs the packages in `package-lock.json` | Included; if the version differs: `npm install --global npm@11.20.0` | Same | Same | `npm --version` prints `11.20.0` |
| Git (only to clone the repository) | any 2.x | Gets this repository; not needed if you only download the zip | `winget install --id Git.Git --exact` | `brew install git` | `sudo apt install git` (Debian/Ubuntu) | `git --version` prints `git version 2.` and a release |
| A current browser | Edge, Chrome, Firefox or Safari | Signs in and checks the screens; use `localhost`, never `127.0.0.1` | Edge is installed | Safari is installed | Install Firefox or Chrome | opens `http://localhost:5173` after the labs run |

Notes:
- Any Node.js 22.22 or newer builds the app (React Router 8 requires `>=22.22.0`); 26.13.1 is pinned so your output matches the chapters.
- You do **not** need Python, a database client, Keycloak or the Angular CLI on your computer. Postgres, Keycloak and the API run in Docker.
- Chapter 05 also uses `curl.exe` (Windows 11 ships it; macOS and Linux have `curl`). Check: `curl.exe --version` (macOS/Linux: `curl --version`) prints a line starting with `curl `. In Windows PowerShell 5.1 always type `curl.exe`; plain `curl` is an alias of `Invoke-WebRequest` there.
- Optional: VS Code with the extension "Draw.io Integration" (id `hediet.vscode-drawio`) to open the `.drawio` files in [diagrams/](diagrams/); the TDD describes every diagram in words.

**Docker Desktop settings (Windows).** Docker Desktop uses WSL 2 by default. If it asks, run `wsl --install` in an administrator PowerShell and restart. In Docker Desktop open **Settings > General** and check that **Use the WSL 2 based engine** is ticked. Give Docker at least 4 GB of memory (Keycloak is the largest container): create `%UserProfile%\.wslconfig` with the two lines `[wsl2]` and `memory=8GB`, then run `wsl --shutdown` and start Docker Desktop again. Start Docker Desktop before the labs and wait until its status shows "Engine running".

## Get the code

Pick one way. Both give you a folder named `code` per chapter that holds the whole app (including `package-lock.json`, `contract/` and `backend/`, without `node_modules`, `dist` or `.env`).

1. **The zip (recommended).** Download `packs/web-react.zip` from the repository. Windows: right-click the zip, **Extract All...**, **Extract**. macOS: double-click the zip. Linux: `unzip web-react.zip`. Open `web-react/phase-1-setup/01-create-app/code` (or the folder of the chapter you want, see the chapter table).
2. **A clone of the repository.** `git clone <repository-url>` and open `capstones/web-react/source/phase-1-setup/01-create-app/code`. Keep line endings as in the repository: run `git config --global core.autocrlf input` before cloning on Windows, otherwise the contract file differs by its bytes and the check in chapter 01 fails.

**Open a terminal in `code`.** Windows: in File Explorer open the `code` folder, click the address bar, type `powershell` and press Enter. macOS/Linux: open a terminal and `cd` to the folder. Check: `Test-Path package.json` (PowerShell) or `ls package.json` prints `True` / `package.json`.

## Configure

The app needs no configuration file for the default labs. Everything below is shown in full in chapter 01 (steps 7 and 19 to 24).

| Variable | File and reader | Default | Change it? |
|---|---|---|---|
| `VITE_API_BASE_URL` | `.env` copied from `.env.example`; read only by `src/config.ts` | `http://localhost:8000` | Only when the backend runs on another host or port |
| `VITE_OIDC_AUTHORITY` | same | `http://localhost:8180/realms/tasksteams` | Never for the labs: it must equal the token issuer character for character |
| `VITE_OIDC_CLIENT_ID` | same | `tasks-web` | Never: it is the public client of the realm |
| `API_BASE_URL`, `KEYCLOAK_URL`, `SMOKE_ALICE_PASSWORD` | process environment of `npm run smoke` | `http://localhost:8000`, `http://localhost:8180`, `alice-local-fake` | No (fake local values) |
| `WEB_PORT` | environment of `docker compose -f compose.web.yml` (chapter 05) | `8201` | Set to `5173` for a real sign-in on the nginx image |
| Backend fixture: `POSTGRES_DB`, `POSTGRES_USER`, `POSTGRES_PASSWORD`, `POSTGRES_PORT`, `KEYCLOAK_ADMIN`, `KEYCLOAK_ADMIN_PASSWORD`, `KEYCLOAK_PORT`, `TASKS_NETWORK`, `TASKS_APP_PASSWORD`, `DATABASE_URL`, `LOG_LEVEL`, `PUBLIC_BASE_URL`, `ENABLE_DOCS`, `TOKEN_ISSUER`, `TOKEN_AUDIENCE`, `JWKS_URL`, `TOKEN_LEEWAY_SECONDS`, `RATE_LIMIT_USER`, `RATE_LIMIT_ANONYMOUS`, `RATE_LIMIT_WINDOW_SECONDS`, `MAX_BODY_BYTES`, `CORS_ORIGINS`, `ENABLE_HSTS` | `backend/.env.example`, passed to Compose with `--env-file backend/.env.example` (no `.env` is created) | the values in that file (every password is fake and local only) | No |

To override the three `VITE_` values, in `code` run `Copy-Item .env.example .env` (macOS/Linux: `cp .env.example .env`), edit `.env`, then restart `npm run dev` (Vite reads it at start). `.env` is git-ignored. Nothing in these files is secret.

**Accounts (fake, local only):** `alice` / `alice-local-fake` (admin), `bob` / `bob-local-fake`, `carol` / `carol-local-fake`. The `tasks-smoke` client (password grant) is used only by `npm run smoke`, never by the browser.

**Ports.** The browser must use **localhost**, never `127.0.0.1`. Free these host ports before the labs:

| Port | Used by | If it is busy |
|---|---|---|
| 5173 | Vite dev server (`strictPort`); the nginx image for a real sign-in | Vite stops with `Error: Port 5173 is already in use`. Another client (Angular uses 4200) or an old container holds it |
| 8201 | nginx image, plain check (chapter 05) | Change `WEB_PORT` for the check only; sign-in does not work on 8201 anyway |
| 8000 | Backend API | Stop the other backend; only one may own 8000 |
| 8180 | Keycloak | Stop the other platform stack |
| 5432 | PostgreSQL | Stop a local PostgreSQL service or another stack |

Find the program that holds a port: Windows `Get-NetTCPConnection -LocalPort 8000 -State Listen | Select-Object LocalPort, OwningProcess` then `Get-Process -Id <OwningProcess>`; macOS/Linux `lsof -nP -iTCP:8000 -sTCP:LISTEN`. A Docker container holds it when `docker ps --format "table {{.Names}}\t{{.Ports}}"` lists the port; stop it with `docker stop <name>`.

## Run it

Run the commands in the `code` folder of the chapter you are doing (the examples use chapter 05; the commands are the same in every chapter). Each chapter repeats them with its own expected output.

1. **Start Docker Desktop** and wait for "Engine running". Run `docker info --format "{{.ServerVersion}}"`. Expected: a version number such as `29.9.3`. If it prints `failed to connect to the docker API` or similar, Docker is not running yet.
2. **Install the packages.** `npm ci --no-audit --no-fund`. Expected: no line starting with `npm error`; the last line starts with `added` (first run) or `up to date`. npm 11 may also print `1 package has install scripts not yet covered by allowScripts:` for `esbuild`; that is a notice, not an error.
3. **Check the contract copy and build.** `node scripts/check-contract.mjs` then `npm run build`. Expected: `contract: SHA-256 matches platform; 27 operations`, then `vite v8.3.8 building client environment for production...` and a final line `built in` followed by a time.
4. **Start the temporary backend** (Postgres, Keycloak, API; the first run downloads images and may take up to 7 minutes):

   ```powershell
   docker compose --env-file backend/.env.example -f backend/docker-compose.yml -f backend/docker-compose.override.yml -p web-react-lab up -d --build --wait --wait-timeout 420
   docker compose --env-file backend/.env.example -f backend/docker-compose.yml -f backend/docker-compose.override.yml -p web-react-lab ps
   ```

   Expected from `ps`: three rows, `web-react-lab-api-1`, `web-react-lab-db-1`, `web-react-lab-keycloak-1`, each with status `Up ... (healthy)` and the ports `127.0.0.1:8000->8000/tcp`, `127.0.0.1:5432->5432/tcp`, `127.0.0.1:8180->8080/tcp`. (The same commands work in macOS/Linux shells.)
5. **Run the smoke script.** `npm run smoke`. Expected: it ends without an error; chapter 05 shows the full list of lines.
6. **Start the dev server.** `npm run dev`, then open **http://localhost:5173**. Expected: a Vite banner line containing `Local:` and `http://localhost:5173/`; the browser shows a page that reads "Tasks and Teams" in chapter 01 and the Login page from chapter 02 on. Stop it with **Ctrl+C**.

## Check it works

In the final chapter (05), with the backend from step 4 running, `npm run smoke` prints exactly these lines after its two `> ...` npm header lines (chapters 01 to 04 print the shorter lists shown in their own "Run it" sections):

```text
foreign host: no bearer header (local transport stand-in)
health: ok
me: alice (admin)
without token: 401
teams: 2
tasks: 5; nextCursor: null
Idempotent-Replayed: true
412 precondition-failed
The task changed since you read it (current version 2).
404 not-found
The task was not found.
422 validation-error; pointer: /title
One or more fields are invalid.
canned 429 Retry-After: 1
304 kept cached task
complete: done; completedAt: present
PKCE: S256; login page: 200; user store: memory
expiry event: fired without automaticSilentRenew
```

Chapters 01 and 02 print the shorter lists shown in their own "Run it" sections. For the nginx image, `node scripts/probe-web.mjs` prints `GET /: 200; CSP: present` and `GET /teams: 200; CSP: present`. Browser checks (sign-in, storage, renewal, conflict dialog, offline, keyboard, reflow) are listed step by step in chapters 02 to 05.

## Stop and clean up

The labs are temporary. Run these in `code` when you finish a chapter (Docker commands also work in macOS/Linux):

```powershell
docker compose --env-file backend/.env.example -f backend/docker-compose.yml -f backend/docker-compose.override.yml -p web-react-lab down -v --remove-orphans
docker image rm web-react-lab-api
docker ps -a
docker volume ls
docker network ls
```

Expected: the three `web-react-lab` containers, the `web-react-lab_pg_data` volume and the `tasksteams-net` network are gone from the three listings. Chapter 05 also removes the nginx image: `docker compose -f compose.web.yml -p web-react-ship down -v --remove-orphans` and `docker image rm web-react-ship-web`. Shared base images (`postgres:17-alpine`, `node:26-alpine`, ...) stay in Docker's cache; delete them with `docker image rm <name>` if you need the disk space.

## Troubleshooting

| Symptom (typical message) | Cause | Fix |
|---|---|---|
| `failed to connect to the docker API` / `error during connect` | Docker Desktop is not running | Start Docker Desktop, wait for "Engine running", repeat step 1 |
| `Bind for 127.0.0.1:8000 failed: port is already allocated` (or 8180, 5432) | Another container or program holds the port | Find it with the commands under Ports, stop it, run step 4 again |
| `Error: Port 5173 is already in use` | Another Vite, Angular or nginx container holds 5173 | Stop it (or `docker compose -f compose.web.yml -p web-react-ship down`), start `npm run dev` again |
| `up --wait` runs for minutes or ends with a timeout | Keycloak is slow on the first start (image download, import of the realm) | Wait; check `docker compose ... -p web-react-lab logs keycloak`; give Docker 4 GB or more; if it timed out, run the `ps` command and repeat step 4 |
| `Error: Contract copy differs from the platform baseline.` | `contract/openapi.yaml` was changed or Git converted its line endings | Use the file from the zip; for a clone set `git config --global core.autocrlf input` and clone again |
| `src/config.ts(1,25): error TS2339: Property 'env' does not exist on type 'ImportMeta'.` | `tsconfig.node.json` lacks the `vite/client` type | Add `vite/client` to `types` as shown in chapter 01 step 5 |
| Browser console: `Access to fetch ... has been blocked by CORS policy` | The page was opened on `127.0.0.1` or on port 8201 | Open `http://localhost:5173` (only 4200 and 5173 are allowed origins) |
| Login page loops or says the redirect URI is invalid | Wrong origin or port | Same fix: `http://localhost:5173`, one server on 5173 |
| App returns to `/login?returnUrl=...` after some minutes | The Keycloak session expired (idle 30 minutes) or the refresh failed | Sign in again; this is the designed behaviour (TDD section 4.2) |
| `npm warn EBADENGINE Unsupported engine` | Node.js is older than 22.22 | Install Node.js 26.13.1 and open a new terminal |
| Files look unchanged after editing `.env` | Vite reads `.env` only at start | Stop with Ctrl+C and run `npm run dev` again |

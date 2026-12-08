# web-angular phase 5: Build, run and ship

Chapter 05: Docker, nginx, CSP. Requirements: W-29, W-31, W-32.

## What is in this folder
- `05-build-run-ship/code`: the finished app (not a delta), with `Dockerfile`, `nginx.conf`, `.dockerignore`, `contract/openapi.yaml` (a copy of the platform contract, never edited), `smoke-backend/` (the Python backend of the Python capstone, used only for the checks), `public/icons` (14 CC0 icons with their licence) and `package-lock.json`.
- `05-build-run-ship/exercise/starter` and `exercise/solution`: the chapter's exercise.
- There is no `node_modules`, `dist`, `.angular` or `src/app/api`: `npm run api:gen` creates the generated client.

## Get it
Unzip `packs/web-angular.zip` (Windows: right-click, Extract All; macOS: double-click; Linux: `unzip web-angular.zip`) and open `web-angular/phase-5-ship/`, or use `capstones/web-angular/source/phase-5-ship/` in the repository.

## Read first
The chapter `tutorials/phase-5-ship/05-build-run-ship.md` in the repository (every file, command, expected output and the production check) and the capstone `README.md` (what to install, ports, troubleshooting).

## Run it
Needs Node 26.13.1 with npm 11.20.0, Docker Desktop (Linux containers) running, Python 3.12 or newer, and `curl`. Always use `http://localhost:4200`, never `127.0.0.1`. In the `code` folder:

1. Create the fake backend settings: `Copy-Item smoke-backend/.env.example smoke-backend/.env` (macOS and Linux: `cp`).
2. Start PostgreSQL, Keycloak and the Python API: in `smoke-backend` run `docker compose -p angular-manual up -d --build --wait --wait-timeout 400`. The three services must become `healthy`.
3. In `code` run `npm ci --no-audit --no-fund`, then `npm run build`, then `npm start` (leave it running).
4. In a second terminal in `code` run `npm run smoke`; it ends with `429 canned Retry-After: 2`. Sign in in a browser at `http://localhost:4200/login` as `alice` / `alice-local-fake` (a fake local account).
5. Production check, in `code` (Windows: `curl.exe`): `docker build -t angular-manual-web .`, `docker run -d --name angular-manual-web -p 127.0.0.1:8200:8080 angular-manual-web`, `node scripts/probe-static.mjs`, `curl.exe -I http://localhost:8200/teams`, then `docker rm -f angular-manual-web` and `docker image rm angular-manual-web`. Port 8200 checks static files, headers and the single-page-app fallback only; sign-in works only on port 4200 (stop `npm start` first and publish the container with `-p 127.0.0.1:4200:8080`).
6. Stop: `Ctrl+C` for `npm start`, then in `smoke-backend` run `docker compose -p angular-manual down -v --remove-orphans`, and run `docker image rm angular-manual-api`.

The nginx image `nginxinc/nginx-unprivileged:1.30-alpine` comes from an archived Docker Hub repository; check its maintained successor before a real release.

Copy `exercise/starter` to a folder of your own, run `node main.mjs`, edit it, and compare with `exercise/solution`.

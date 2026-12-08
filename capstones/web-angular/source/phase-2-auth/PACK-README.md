# web-angular phase 2: Auth (PKCE) and token handling

Chapter 02: Sign in with Keycloak. Requirements: W-06 to W-12.

## What is in this folder
- `02-sign-in-keycloak/code`: the whole app at the end of chapter 02 (not a delta), with `contract/openapi.yaml` (a copy of the platform contract, never edited), `smoke-backend/` (the Python backend of the Python capstone, used only for the checks) and `package-lock.json`.
- `02-sign-in-keycloak/exercise/starter` and `exercise/solution`: the chapter's exercise.
- There is no `node_modules`, `dist`, `.angular` or `src/app/api`: `npm run api:gen` creates the generated client.

## Get it
Unzip `packs/web-angular.zip` (Windows: right-click, Extract All; macOS: double-click; Linux: `unzip web-angular.zip`) and open `web-angular/phase-2-auth/`, or use `capstones/web-angular/source/phase-2-auth/` in the repository.

## Read first
The chapter `tutorials/phase-2-auth/02-sign-in-keycloak.md` in the repository (every file, command, expected output and the browser sign-in check) and the capstone `README.md` (what to install, ports, troubleshooting).

## Run it
Needs Node 26.13.1 with npm 11.20.0, Docker Desktop (Linux containers) running, and Python 3.12 or newer. Always use `http://localhost:4200`, never `127.0.0.1`. In the `code` folder:

1. Create the fake backend settings: `Copy-Item smoke-backend/.env.example smoke-backend/.env` (macOS and Linux: `cp`).
2. Start PostgreSQL, Keycloak and the Python API: in `smoke-backend` run `docker compose -p angular-manual up -d --build --wait --wait-timeout 400`. The three services must become `healthy`.
3. In `code` run `npm ci --no-audit --no-fund`, then `npm run build`, then `npm start` (leave it running).
4. In a second terminal in `code` run `npm run smoke`. It prints `authorization: code_challenge_method=S256; login page: 200` first and ends with `me: alice (admin)`.
5. In a browser open `http://localhost:4200/login` and sign in as `alice` / `alice-local-fake` (a fake local account).
6. Stop: `Ctrl+C` for `npm start`, then in `smoke-backend` run `docker compose -p angular-manual down -v --remove-orphans`, and run `docker image rm angular-manual-api`.

Copy `exercise/starter` to a folder of your own, run `node main.mjs`, edit it, and compare with `exercise/solution`.

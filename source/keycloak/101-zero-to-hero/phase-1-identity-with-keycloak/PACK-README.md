# Keycloak 101, Phase 1: Identity with Keycloak

Source pack for lesson 01 of **Keycloak 101 (Zero to Hero)**.

| Folder | What you build |
|---|---|
| `01-keycloak-zero-to-hero` | Keycloak 26.8.2 with Docker Compose (`start`, PostgreSQL 16), the realm `tasksteams` built by hand in the admin console (roles, users, client scopes, public PKCE clients), a discovery check script, the backend settings, an export and a hardening checklist |

## Inside the lesson folder
- `code/`: finished files, identical to the lesson: `docker-compose.yml`, `.env.example`, `check-keycloak.ps1`, `check-keycloak.sh`, `keycloak-settings.md` (every value to enter in the admin console) and `backend-env-keycloak.example` (settings of the four capstone backends).
- `exercise/starter/`: the three exercise rungs as you receive them (two scripts with TODOs, a checklist and a decision note).
- `exercise/solution/`: one possible answer for each rung. Try first, then compare.
- `verify.json`: the specification that starts the stack, checks that the server answers and always removes everything. It cannot click through the admin console, so the realm, the clients and the tokens are checked by hand.

## Run it
1. Docker must be running (`docker info` shows a Server section). Keycloak is given a 2 GB memory limit in the Compose file.
2. Open a terminal in `code`. Copy `.env.example` to `.env` (Windows PowerShell `Copy-Item .env.example .env`; macOS and Linux `cp .env.example .env`), then append the two generated secrets exactly as lesson step 5 shows.
3. Follow the lesson from step 6. The admin console is `http://localhost:8180/admin` (loopback only). **Host port 8180 must be free:** the shared Code101 stack and the capstones also use 8180 for their Keycloak, so run only one of them, or set `KEYCLOAK_PORT` in `.env` (the port becomes part of the issuer; the lesson says what else changes).

## Settings and safety
`.env` is never part of this pack: only `.env.example`. The two secrets are generated on your machine and must never be committed or pasted into chat. All names, roles and users in the lesson are practice values. Nothing in this pack has been run yet.

## Cleanup (do not skip)
```text
docker compose -p code101-keycloak down -v --remove-orphans
```
`-v` deletes the database volume of this project: your realm, users and clients are gone (export first, lesson step 18). Omit `-v` to keep them. Do not use a global prune to clean up one lesson.

# Authentik 101, Phase 1: Identity with Authentik

Source pack for lesson 01 of **Authentik 101 (Zero to Hero)**. Status: **written (not run)**.

| Folder | What you build |
|---|---|
| `01-authentik-zero-to-hero` | Authentik 2026.8.7 with Docker Compose, a public PKCE client for the Tasks and Teams apps, a `roles` claim from groups, a discovery check script and a hardening checklist |

## Inside the lesson folder
- `code/`: finished files, identical to the lesson: `docker-compose.yml`, `.env.example`, `check-authentik.ps1`, `check-authentik.sh`, `authentik-settings.md` (every value to enter in the admin interface), `roles-scope-mapping.txt` (the scope mapping expression) and `backend-env-authentik.example` (settings of the four capstone backends).
- `exercise/starter/`: the three exercise rungs as you receive them (two scripts with TODOs, a checklist and a decision note).
- `exercise/solution/`: one possible answer for each rung. Try first, then compare.
- `verify.json`: maintainer specification that starts the stack, checks that the server answers and always removes everything. It cannot click through the admin interface, so the sign-in steps are checked by hand.

## Run it
1. Docker must be running (`docker info` shows a Server section). Authentik needs about 2 CPU cores and 2 GB of RAM.
2. Open a terminal in `code`. Copy `.env.example` to `.env` (Windows PowerShell `Copy-Item .env.example .env`; macOS and Linux `cp .env.example .env`), then append the two generated secrets exactly as lesson step 5 shows.
3. Follow the lesson from step 6. The web interface is `http://localhost:9000` (loopback only). Port 9000 must be free; the capstone Keycloak uses 8180, so both can run at the same time.

## Settings and safety
`.env` is never part of this pack: only `.env.example`. The two secrets are generated on your machine and must never be committed or pasted into chat. All names, groups and users in the lesson are practice values.

## Cleanup (do not skip)
```text
docker compose -p code101-authentik down -v --remove-orphans
```
`-v` deletes the database volume of this project: your Authentik users and settings are gone. Omit `-v` to keep them. Do not use a global prune to clean up one lesson.

## Maintainer note
Do not run `scripts/verify_labs.py` on this pack before the full verification block: nothing here has been executed yet. Lesson text and files were written from the official documentation of 2026-12-01.

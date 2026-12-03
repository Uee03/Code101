# The shared Docker stack (project c101)

One compose file at the repository root, `compose.yaml`, runs the pieces that most tutorials and capstones need: the Tasks and Teams database, **Keycloak** and **Authentik**. Keycloak and Authentik are separate, independent identity providers: use one, the other or both. Every setting comes from one file, `.env`, that you create from `.env.example`.

It is optional. The capstones still ship their own compose files and `.env.example` files; this stack is the single, ready-made copy of the same pieces, with the same key names, so you do not have to set each one up again.

## Set it up

```powershell
python scripts/make_env.py        # creates .env from .env.example with random secrets
docker compose up -d --wait       # pulls the images on first use, then waits until everything is healthy
docker compose ps
```

If another program on your computer already uses port 8180, 9000 or 5432, pick other ports when you create `.env`:

```powershell
python scripts/make_env.py --keycloak-port 8190 --authentik-port 9100 --postgres-port 5440
```

`make_env.py` refuses to overwrite an existing `.env` (add `--force` to replace it). It also rewrites the URLs that contain those ports, such as `TOKEN_ISSUER`. Edit `.env` any time and run `docker compose up -d` again.

## What runs

| Service | What it is | Address with the default ports | Sign in |
|---|---|---|---|
| `postgres` | PostgreSQL 17 with the Tasks and Teams schema, seed data and stored functions (from the platform capstone) | `127.0.0.1:5432`, database `tasksteams` | `POSTGRES_USER` and `POSTGRES_PASSWORD` |
| `keycloak` | Keycloak 26.8.2 with the realm `tasksteams` imported on first start | http://localhost:8180 | Admin console `/admin/master/console/`: `KEYCLOAK_ADMIN` and `KEYCLOAK_ADMIN_PASSWORD`. Sample users `alice`, `bob`, `carol` at `/realms/tasksteams/account` with the `TASKS_*_PASSWORD` values |
| `authentik-server`, `authentik-worker`, `authentik-db` | Authentik 2026.8.7 with its own database | http://localhost:9000 | User `akadmin`, password `AUTHENTIK_BOOTSTRAP_PASSWORD` (email `AUTHENTIK_BOOTSTRAP_EMAIL`) |

The temporary values in `.env.example` (for example `kcadmin_local_only` or `alice-local-fake`) are copied unchanged into `.env`; only `PG_PASS`, `AUTHENTIK_SECRET_KEY` and `AUTHENTIK_BOOTSTRAP_TOKEN` get random values. They are disposable local-practice values: change them in `.env` if you like, and never reuse them for anything real. Every published port is bound to `127.0.0.1`, so nothing is reachable from other computers.

## Choose what starts

`COMPOSE_PROFILES` in `.env` lists the parts to start: `data`, `keycloak`, `authentik`. Remove one to leave it off, for example `COMPOSE_PROFILES=data,keycloak`. You can also override it for one command:

```powershell
docker compose --profile keycloak up -d        # adds Keycloak to whatever COMPOSE_PROFILES already starts
```

## Everyday commands

| Task | Command |
|---|---|
| Start | `docker compose up -d` |
| Show state | `docker compose ps` |
| Logs of one service | `docker compose logs -f keycloak` |
| Stop, keep data | `docker compose down` |
| Stop and delete all data | `docker compose down -v` |
| Re-import the Keycloak realm from scratch | `docker compose rm -sf keycloak` then `docker compose up -d keycloak` (the realm is imported on first start only; the dev Keycloak stores nothing outside the container) |

## Use it with the tutorials and capstones

- **Backends and web clients on your computer** read `TOKEN_ISSUER`, `TOKEN_AUDIENCE`, `JWKS_URL`, `DATABASE_URL`, `CORS_ORIGINS` and the `VITE_*` keys from this file. Copy the lines you need into the lab's own `.env`, or point the lab at this file.
- **Keycloak labs** (the `platform` capstone and everything built on it) work with this stack as it is: same realm, same sample users, same ports unless you changed them.
- **Authentik labs** ([the guide](../tutorials/authentik/GUIDE.md), [the lesson](../tutorials/authentik/101-zero-to-hero/phase-1-identity-with-authentik/01-authentik-zero-to-hero.md) and the [platform-authentik capstone](../capstones/platform-authentik/README.md)) start from this running Authentik and skip the first-start steps; the sign-in is `akadmin` with the bootstrap password above. The capstone's blueprint can be mounted into `authentik-server` at `/blueprints/custom` (it reads the `TASKS_*_PASSWORD` keys).
- **The lab verifier** starts its own throwaway projects named `code101-verify-...`; they do not clash with `c101` unless you leave the same host ports in use. Change the ports in `.env` if you want both running.

## Things that go wrong

- **A password turns empty.** Docker Compose treats `$` in a value as a variable and `#` as the start of a comment. Keep those characters (and quotes and spaces) out of `.env` values.
- **Port already in use.** Another project (for example another Keycloak on 8180, or anything on 9000) holds it. Re-create `.env` with `--keycloak-port`, `--authentik-port` and `--postgres-port`, or stop the other program.
- **Authentik takes a minute to answer** on first start while it migrates its database; `docker compose up -d --wait` waits for it.
- **The Keycloak admin password in `.env` changed but the old one still works.** The admin is created on first start only; run `docker compose down -v` to start fresh (this deletes the stack's data).
- More symptoms and fixes: [TROUBLESHOOTING.md](TROUBLESHOOTING.md).

# Keycloak: Zero to Hero

Run your own identity provider with Docker Compose, build the Tasks and Teams realm **by hand** in the admin console, and connect the Tasks and Teams capstones to it. One lesson, level 101, in one phase. It is the stand-alone, hands-on counterpart of the Keycloak chapter of the platform capstone (which imports the same realm from one file) and the Keycloak sister of the [Authentik track](../authentik/README.md); learn either one, or compare them. The lesson shows every file and every click, so you can do everything yourself; the source is optional.

<!-- requirements-link -->
**What to install:** every tool, SDK, package and Docker image this track needs is listed in [REQUIREMENTS.md](REQUIREMENTS.md).

> **Verification:** 101: 1 lab, **not yet run** (written from the official documentation; nothing was executed). The lesson carries a draft notice and `verified: not yet run`. Live state: [VERIFY-STATUS](../../docs/VERIFY-STATUS.md) (it lists this track after the first verifier run).

## What you learn
Keycloak versus Authentik, an honest comparison; installing Keycloak 26.8.2 with a pinned, line-by-line Compose file in production mode (`start`, PostgreSQL 16, a fixed hostname, HTTP switched on only for the laptop) and why that is not `start-dev`; first sign-in; the realm `tasksteams`, realm roles, users, client scopes with an audience mapper; public OpenID clients with PKCE (S256) and no secret for the Angular, React, mobile and desktop apps (including the loopback redirect of RFC 8252) and the API client that replaces the removed "bearer-only" switch; the `realm_access.roles` claim and why **Full scope allowed** is switched off; the discovery document and the signing keys; why a capstone backend and client work with your realm without any change; exporting the realm and comparing it with the capstone's realm file; a hardening checklist; clean-up.

## Prerequisites (recommendations, not gates)
| It helps if you | Why |
|---|---|
| can run Docker (Docker Desktop works) and `docker compose` | Keycloak runs as two containers |
| have read the OAuth 2 and OpenID Connect primer (`capstones/platform/tutorials/phase-0-primers/04-oauth2-oidc-and-keycloak.md`) | The lesson explains terms again, but briefly |
| know `.env` files and healthchecks (Docker 101 lessons 05 to 07) | The Compose file is read line by line |

You need about 2 GB of free RAM for the Keycloak container (the Compose file limits it to 2 GB), and host port 8180 free.

## Lesson
| Phase | Lesson | Time |
|---|---|---|
| 1 | [01. Keycloak: zero to hero](101-zero-to-hero/phase-1-identity-with-keycloak/01-keycloak-zero-to-hero.md) | about 180 min (two sittings; break after Step 7) |

## Get the source (optional)
The ready-made ZIP will be [`packs/keycloak.zip`](../../packs/keycloak.zip) once the pack is built (unzip it once; the lesson is in `keycloak/101-zero-to-hero/phase-1-identity-with-keycloak/01-keycloak-zero-to-hero/`). Or open https://github.com/Uee03/Code101, choose **Code > Download ZIP**, and use `source/keycloak/101-zero-to-hero/phase-1-identity-with-keycloak/01-keycloak-zero-to-hero/`. It has `code/` (the Compose file, `.env.example`, two check scripts, the settings sheet, the backend settings), `exercise/starter/`, `exercise/solution/` and `verify.json`. Only `.env.example` is shipped, never `.env`.

## Toolchain note
- Docker with Compose v2 or newer; Linux containers. Images: `quay.io/keycloak/keycloak:26.8.2` and `postgres:16-alpine`. Install commands for Windows, macOS and Linux, the check commands and the expected output: the lesson's *Before you start* table (Docker Desktop via `winget install -e --id Docker.DockerDesktop` or `brew install --cask docker-desktop`).
- Lab ports: only `127.0.0.1:8180` (HTTP). The management and health port 9000 of Keycloak is **not** published. **8180 is also the port of the shared Code101 stack and of every capstone Keycloak: run only one Keycloak at a time**, or set `KEYCLOAK_PORT` in `.env` (the port is part of the issuer; the lesson lists what else changes). It does not clash with the backends (8000), Postgres (5432), Docker 101 (8080, 8081), Authentik (9000) or the dev servers (4200, 5173). To check that 8180 is free: Windows `Get-NetTCPConnection -LocalPort 8180 -State Listen -ErrorAction SilentlyContinue` prints nothing; macOS and Linux `lsof -i :8180` prints nothing.
- The lab is temporary: the lesson ends with `docker compose -p code101-keycloak down -v --remove-orphans`.

## Tracking files
| Plan | State | Terms |
|---|---|---|
| [_BRIEF-101.md](_BRIEF-101.md) | [_STATE-101.md](_STATE-101.md) | [GLOSSARY.md](GLOSSARY.md) |

## Guide
Not on Tasks and Teams, but on your own project? The Keycloak guide [GUIDE.md](GUIDE.md) (*install it, configure it and connect your own project*) and its pages in [guide/](guide/) are the practical reference; the lesson above is the guided walk-through. (The guide pages are written separately; follow the links once they exist.)

## Use your realm with the Tasks and Teams capstones
The capstones use a Keycloak that imports one realm file ([capstones/platform](../../capstones/platform/README.md)). This lesson builds the same realm by hand with the same names, so nothing has to be swapped:
1. Do the lesson through Step 14 (Keycloak runs, the realm `tasksteams` has its roles, users, scopes and clients, and Evaluate shows the token you expect). Stop any other Keycloak first: both use port 8180.
2. Step 17 part A: the three identity settings of a backend (issuer, JWKS address, audience) already have the right values; the lesson shows where they live and how a backend in a container joins the lab network.
3. Step 17 part B: check the backend with a real token from Step 16 (`GET /v1/me`).
4. Step 17 part C: the clients (Angular, React, Flutter, C, C++) already hold the issuer, client IDs and scopes; the table lists the files and what your realm must provide.

Diagram: [diagrams/101-01-swap-topology.drawio](diagrams/101-01-swap-topology.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net) shows which part talks to which: clients sign in at Keycloak and call the API with a bearer token; the API fetches Keycloak's public keys. The two other diagrams are the lab topology and the concepts (realm, clients, roles, scopes).

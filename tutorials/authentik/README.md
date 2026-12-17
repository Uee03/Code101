# Authentik: Zero to Hero

Run your own identity provider with Docker Compose and connect the Tasks and Teams capstones to it. One lesson, level 101, in one phase. It is the Authentik counterpart of the Keycloak chapter of the platform capstone; learn either one, or compare them. The stand-alone Keycloak counterpart is [tutorials/keycloak](../keycloak/README.md); how either provider plugs into any capstone is in [capstones/IDENTITY-PROVIDERS.md](../../capstones/IDENTITY-PROVIDERS.md). The lesson shows every file, so you can type everything yourself; the source is optional.

<!-- requirements-link -->
**What to install:** every tool, SDK, package and Docker image this track needs is listed in [REQUIREMENTS.md](REQUIREMENTS.md).

<!-- verify-status:start -->
> **Verification (generated from the verify record):** 101: 1 of 1 labs pass. Last run 2026-12-02, Windows 11. A lab counts as verified when its code ran in a clean folder and printed what the lesson shows. Live state: [VERIFY-STATUS](../../docs/VERIFY-STATUS.md).
<!-- verify-status:end -->

## What you learn
Authentik versus Keycloak, an honest comparison; installing Authentik 2026.8.7 with a pinned, line-by-line Compose file; first sign-in; flows, stages, providers, applications, groups and policies; a public OAuth2/OpenID client with PKCE (S256) and no secret for the Angular, React, mobile and desktop clients; a `roles` claim from group membership; the discovery document and the signing keys; switching a capstone backend by changing issuer, JWKS address and audience; a hardening checklist; clean-up.

## Prerequisites (recommendations, not gates)
| It helps if you | Why |
|---|---|
| can run Docker (Docker Desktop works) and `docker compose` | Authentik runs as three containers |
| have read the OAuth 2 and OpenID Connect primer (`capstones/platform/tutorials/phase-0-primers/04-oauth2-oidc-and-keycloak.md`) | The lesson explains terms again, but briefly |
| know `.env` files and healthchecks (Docker 101 lessons 05 to 07) | The Compose file is read line by line |

You need about 2 CPU cores and 2 GB of free RAM, and host port 9000 free.

## Lesson
| Phase | Lesson | Time |
|---|---|---|
| 1 | [01. Authentik: zero to hero](101-zero-to-hero/phase-1-identity-with-authentik/01-authentik-zero-to-hero.md) | about 150 min (two sittings; break after Step 7) |

## Get the source (optional)
The ready-made ZIP is [`packs/authentik.zip`](../../packs/authentik.zip) (unzip it once; the lesson is in `authentik/101-zero-to-hero/phase-1-identity-with-authentik/01-authentik-zero-to-hero/`). Or open https://github.com/Uee03/Code101, choose **Code > Download ZIP**, and use `source/authentik/101-zero-to-hero/phase-1-identity-with-authentik/01-authentik-zero-to-hero/`. It has `code/` (the Compose file, `.env.example`, two check scripts, the settings sheet, the scope-mapping expression, the backend settings), `exercise/starter/`, `exercise/solution/` and `verify.json`. Only `.env.example` is shipped, never `.env`.

## Toolchain note
- Docker with Compose v2 or newer; Linux containers. Images: `ghcr.io/goauthentik/server:2026.8.7` and `postgres:16-alpine`. Install commands for Windows, macOS and Linux, the check commands and the expected output: the lesson's *Before you start* table (Docker Desktop via `winget install -e --id Docker.DockerDesktop` or `brew install --cask docker-desktop`).
- Lab ports: only `127.0.0.1:9000`. It does not clash with the capstone Keycloak (8180), backends (8000), Postgres (5432), Docker 101 (8080, 8081) or the dev servers (4200, 5173). To check that 9000 is free: Windows `Get-NetTCPConnection -LocalPort 9000 -State Listen -ErrorAction SilentlyContinue` prints nothing; macOS and Linux `lsof -i :9000` prints nothing.
- The lab is temporary: the lesson ends with `docker compose -p code101-authentik down -v --remove-orphans`.

## Tracking files
| Plan | State | Terms |
|---|---|---|
| [_BRIEF-101.md](_BRIEF-101.md) | [_STATE-101.md](_STATE-101.md) | [GLOSSARY.md](GLOSSARY.md) |

## Guide
Not on Tasks and Teams, but on your own project? Read [GUIDE.md](GUIDE.md): *The Authentik guide: install it, configure it and connect your own project*. It is a practical reference (draft, not run) with a 10-line quick start, an Authentik-or-Keycloak comparison, install options (Docker Compose, WSL 2 and Podman, Kubernetes), HTTPS and reverse proxies, blueprints (configuration as code), connection recipes for Angular, React, mobile, desktop and APIs, SAML, LDAP, forward auth, SCIM, MFA, hardening and a troubleshooting table. The pages are in [guide/](guide/). The lesson above is the guided walk-through; the guide is the general reference.

## Swap the provider in the Tasks and Teams capstones

The Tasks and Teams capstones use Keycloak ([capstones/platform](../../capstones/platform/README.md)). To use Authentik instead:
1. Do the lesson above through Step 14 (Authentik runs, the `tasks-teams` application and the public provider `tasks-clients` exist, you can obtain a token).
2. Step 15 part A: change the three identity settings of a backend (issuer, JWKS address, audience) in its `.env` or, for a container, in `docker-compose.override.yml` (the exact lines per backend, including joining the Authentik Docker network).
3. Step 15 part B: check the backend with a real token (`GET /v1/me`).
4. Step 15 part C: change the settings of a client (Angular, React, Flutter, C, C++); the table lists the files and the few code lines that must change.

Diagram: [diagrams/101-01-swap-topology.drawio](diagrams/101-01-swap-topology.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net) shows which part talks to which: clients sign in at Authentik and call the API with a bearer token; the API fetches Authentik's public keys.

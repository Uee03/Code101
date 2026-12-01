# Authentik: Zero to Hero

Run your own identity provider with Docker Compose and connect the Tasks and Teams capstones to it. One lesson, level 101, in one phase. It is the Authentik counterpart of the Keycloak chapter of the platform capstone; learn either one, or compare them. The lesson shows every file, so you can type everything yourself; the source is optional.

> **Status: written, not run.** The lesson carries `verified: not yet run` and a draft notice. It was written from the official Authentik documentation (read 2026-12-01, version 2026.8.7). If your tool prints something different, trust your tool and report it.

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
After the next pack build the ready-made ZIPs are in the repository folder [`packs/`](../../packs/): `authentik-101-phase-1-identity-with-authentik.zip` and `authentik-101-all.zip`. Until then (or instead) open https://github.com/Uee03/Code101, choose **Code > Download ZIP**, and use `source/authentik/101-zero-to-hero/phase-1-identity-with-authentik/01-authentik-zero-to-hero/`. It has `code/` (the Compose file, `.env.example`, two check scripts, the settings sheet, the scope-mapping expression, the backend settings), `exercise/starter/`, `exercise/solution/` and `verify.json`. Only `.env.example` is shipped, never `.env`.

## Toolchain note
- Docker with Compose v2 or newer; Linux containers. Images: `ghcr.io/goauthentik/server:2026.8.7` and `postgres:16-alpine`.
- Lab ports: only `127.0.0.1:9000`. It does not clash with the capstone Keycloak (8180), backends (8000), Postgres (5432), Docker 101 (8080, 8081) or the dev servers (4200, 5173).
- The lab is temporary: the lesson ends with `docker compose -p code101-authentik down -v --remove-orphans`.

## Tracking files
| Plan | State | Terms |
|---|---|---|
| [_BRIEF-101.md](_BRIEF-101.md) | [_STATE-101.md](_STATE-101.md) | [GLOSSARY.md](GLOSSARY.md) |

## Guide
Not on Tasks and Teams, but on your own project? Read [GUIDE.md](GUIDE.md): *The Authentik guide: install it, configure it and connect your own project*. It is a practical reference (draft, not run) with a 10-line quick start, an Authentik-or-Keycloak comparison, install options (Docker Compose, WSL 2 and Podman, Kubernetes), HTTPS and reverse proxies, blueprints (configuration as code), connection recipes for Angular, React, mobile, desktop and APIs, SAML, LDAP, forward auth, SCIM, MFA, hardening and a troubleshooting table. The pages are in [guide/](guide/). The lesson above is the guided walk-through; the guide is the general reference.

## Practise it: the Authentik capstone

[capstones/platform-authentik](../../capstones/platform-authentik/README.md) switches the Tasks and Teams backends and clients from Keycloak to Authentik, with a blueprint, a conformance run and a hardening and migration chapter. Keycloak users keep [capstones/platform](../../capstones/platform/README.md); you choose one.

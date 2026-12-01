# Authentik track brief

Level: **101 Zero to Hero** only. One long lesson, about 150 minutes in two sittings (first-timer), in one phase.
Audience: a learner who can run Docker (Docker Desktop works) and has read, or can read, the OAuth 2 / OIDC primer of the platform capstone. Prerequisites are recommendations, not gates.
Scope: install Authentik with Docker Compose, configure one public PKCE client for the Tasks and Teams capstones, read the discovery document and JWKS, map the capstone backends to it, harden, clean up. Docker is temporary: the lesson ends with `docker compose -p code101-authentik down -v --remove-orphans`.
Decision (CONTEXT.md open question): Authentik is one stand-alone lesson, in addition to the short Authentik appendices that exist inside the backend capstones.

## Lesson
| Phase | Lesson | Outcome |
|---|---|---|
| 1 identity-with-authentik | 01 Authentik: zero to hero | Compare with Keycloak, install with a pinned Compose file, groups/users, scope mappings (`roles`, `tasks:*`), application + public PKCE provider, discovery/JWKS check script, backend switch (issuer, JWKS, audience), hardening checklist, clean-up, exercise (check script, checklist, decision note) |

## Fixed values (do not change without updating the lesson, source and README)
- authentik **2026.8.7**, read from https://docs.goauthentik.io/compose.yml on **2026-12-01**; PostgreSQL `16-alpine` (as in the official file).
- Compose project `code101-authentik`; only host port **127.0.0.1:9000** (HTTP). The official 9443 is not published. Keycloak (8180) can run beside it.
- Application slug `tasks-teams`, provider client ID `tasks-clients` (one shared public client), issuer `http://localhost:9000/application/o/tasks-teams/` (trailing slash), JWKS `.../application/o/tasks-teams/jwks/`.
- Groups `tasks-admins` (alice, role `admin`) and `tasks-members` (bob, carol, role `member`). Scope mappings `tasks:read`, `tasks:write`, `tasks:admin`, `roles`. The `roles` mapping returns `roles` and the Keycloak-shaped `realm_access.roles`.
- Redirect URIs from the capstone TDDs: `http://localhost:4200/auth/callback`, `http://localhost:5173/auth/callback`, `com.code101.tasks:/oauth2redirect`, desktop loopback as Regex `http://127\.0\.0\.1:\d+/callback`; logout `http://localhost:4200/login`, `http://localhost:5173/login`.
- Backend settings (from the backend TDDs): Python and Rust `TOKEN_ISSUER`, `TOKEN_AUDIENCE`, `JWKS_URL`; Go `KEYCLOAK_ISSUER`, `KEYCLOAK_AUDIENCE`, `KEYCLOAK_JWKS_URL`; ASP.NET `Auth__Issuer`, `Auth__MetadataAddress`, `Auth__Audience`, `Auth__RequireHttpsMetadata`.
- Our compose file differs from the official one on purpose: file name, loopback-only port 9000, one named volume `media`, no Docker socket and no `user: root` on the worker, faster database healthcheck. The lesson lists each difference.

## Conventions
- Secrets: `.env.example` only; the lesson appends `PG_PASS` and `AUTHENTIK_SECRET_KEY` to `.env` with generation commands (PowerShell hex via .NET RNG; macOS/Linux `openssl rand -base64` as on the official page).
- Nothing in this track may be run by authors (CONTEXT.md policy): no Docker, no static check, no pack build until the full verification block.
- Art: none (`assets: []`).

## Tier 1 sources (read 2026-12-01)
- https://docs.goauthentik.io/install-config/install/docker-compose/ and https://docs.goauthentik.io/compose.yml
- https://docs.goauthentik.io/install-config/first-steps/
- https://docs.goauthentik.io/add-secure-apps/providers/oauth2/ (endpoints, redirect URIs, issuer mode, scope mappings, signing)
- https://docs.goauthentik.io/add-secure-apps/providers/property-mappings/ and `.../expression/`
- https://docs.goauthentik.io/users-sources/user/user_ref/
- https://docs.goauthentik.io/security/security-hardening/
- https://docs.goauthentik.io/install-config/upgrade/ and https://docs.goauthentik.io/sys-mgmt/ops/backup-restore/ and https://docs.goauthentik.io/sys-mgmt/ops/monitoring/
- https://docs.goauthentik.io/troubleshooting/login/ (initial-setup flow, `ak changepassword`)
- RFC 6749, RFC 7636 (Appendix B example pair), RFC 8252 (loopback redirects), OpenID Connect Core 1.0
- Source files read on GitHub `main` first, re-read at the tag `version/2026.8.7` on 2026-12-01 (same results for the points below; see the capstone `_STATE.md`, "Open items resolved 2026-12-01"): `authentik/providers/oauth2/models.py` (defaults), `.../token/authorization_code.py` (PKCE), `.../views/authorize.py` (redirect matching, fullmatch), `.../id_token.py` (claims, `aud`), `.../common/oauth/constants.py` (subject modes), `blueprints/system/providers-oauth2.yaml` (default scope mappings).

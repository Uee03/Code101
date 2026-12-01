# Brief: Platform identity with Authentik (capstone)

Level 201. Six chapters, about 7 hours. Audience: a learner who has a backend and a client of the Tasks and Teams family and wants to run the same product with Authentik instead of Keycloak. Prerequisites are recommendations, not gates.
Scope: Compose stack, one blueprint, token design, per-backend settings, per-client configuration, production checklist and migration plan. **Does not edit** the platform, backend or client capstones; gaps go to [CONTRACT-NOTES.md](CONTRACT-NOTES.md).
Spec: [TDD.md](TDD.md) (requirements `A-01` to `A-26`, ADR-1 to ADR-11, risks R-1 to R-10).

## Chapters
| Phase | Chapter | Outcome |
|-------|---------|---------|
| 1 stack | 01 The Authentik stack with Compose | pinned loopback-only stack, generated secrets, first admin, `check_stack.py` |
| 2 blueprint | 02 Blueprint as code | groups, users, scopes, one public PKCE provider, application; `check_discovery.py` |
| 3 backend-switch | 03 Backend switch and conformance | three settings per backend, `inspect_token.py`, `conformance_authentik.py`: `18 passed, 0 failed` |
| 4 web-switch | 04 Web clients switch | Angular and React deltas, `check_web_config.py` |
| 5 mobile-desktop | 05 Mobile and desktop switch | Flutter, Kotlin, C, C++ deltas, `adb reverse`, desktop patches, `check_native_config.py` |
| 6 production | 06 Hardening and migration | HTTPS proxy, MFA, reputation, backup, upgrade, `prod_check.py`, `keycloak_to_blueprint.py`, parity checklist, rollback |

## Fixed values (change only together with the TDD, the lessons and the source)
- Authentik **2026.8.7**, PostgreSQL **16-alpine**, read from https://docs.goauthentik.io/compose.yml on **2026-12-01**.
- Compose project `platform-authentik`; only host port **127.0.0.1:9000**; verify lock `"exclusive": "authentik"` (the same lock as the 101 lesson, because both use port 9000).
- Application slug `tasks-teams`; one public provider, client id `tasks-clients` (ADR-1); issuer `http://localhost:9000/application/o/tasks-teams/` (last slash); JWKS `.../jwks/`.
- Groups `tasks-admins` (alice) and `tasks-members` (bob, carol); users with the Keycloak ids in `attributes.tasks_user_id`; fake passwords as in the Keycloak realm.
- Claims on the scope mapping of `openid`: `sub`, `aud` list `[client id, "tasks-api"]`, `azp`, `roles`, `realm_access.roles`.
- Smoke grant: `client_credentials` with the app passwords `tasks-smoke-alice` and `tasks-smoke-bob`, gated by `TASKS_SMOKE_ENABLED`.
- Redirect addresses: web `http://localhost:4200/auth/callback`, `http://localhost:5173/auth/callback`; mobile `com.code101.tasks:/oauth2redirect`; desktop regex `http://127\.0\.0\.1:\d+/callback`; logout `http://localhost:4200/login`, `http://localhost:5173/login`, `com.code101.tasks:/logout`.
- Backend names: Python and Rust `TOKEN_ISSUER`, `TOKEN_AUDIENCE`, `JWKS_URL`; Go `KEYCLOAK_ISSUER`, `KEYCLOAK_AUDIENCE`, `KEYCLOAK_JWKS_URL`; ASP.NET `Auth__Issuer`, `Auth__MetadataAddress`, `Auth__Audience`, `Auth__RequireHttpsMetadata`.

## Conventions
- Nothing in this capstone may be run by authors (user rule of 2026-12-01): no Docker, no `verify_labs.py` (not even `--static`), no `build_packs.py`. Expected output is derived from the code; unknown exact texts say "typical message".
- Every chapter has the verbatim draft notice under the H1 and `verified: not yet run`; every code file of `code/` is shown in the lesson, except files shown in earlier chapters (listed in `skip_lesson_check`) and the unchanged platform `conformance.py`.
- Phase snapshots are byte-identical copies of the previous phase's files plus the new ones; the platform script `conformance.py` is the platform's text, unedited.
- Art: none (`assets: []`). Secrets: only `.env.example`; `make_env.py` generates the rest.

## Tier 1 sources (read 2026-12-01)
See [VERSIONS.md](VERSIONS.md) and TDD section 14. Main pages: Authentik install, blueprints (structure, tags, meta), OAuth 2.0 provider, machine-to-machine, hardening, reverse proxy, backup and restore, upgrade, monitoring; RFC 6749, 7009, 7636, 8252, 8725, 9068, 9700; OpenID Connect Core and Discovery.

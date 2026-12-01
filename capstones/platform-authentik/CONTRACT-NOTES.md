# Contract and capstone notes: gaps found while writing platform-authentik

Written on 2026-12-01 by reading files only. **No other capstone was edited**; every row is a suggestion for the owner of that capstone (or for a platform v1.1 consolidation, see platform TDD section 12.1).

## Platform (`capstones/platform`)
| # | Gap | Where | Effect on Authentik | Suggested change |
|---|-----|-------|--------------------|------------------|
| P-1 | `openIdConnectUrl` and the security scheme description name the Keycloak realm | `openapi.yaml` `components.securitySchemes.oidc` | Documentation only; generators ignore it. A reader of the contract sees `http://localhost:8180/...` even when Authentik is in use | Say "an OpenID Connect provider (Keycloak realm `tasksteams` by default; Authentik application `tasks-teams`)" and keep the Keycloak URL as the default |
| P-2 | The identity checks of `scripts/conformance.py` are tied to Keycloak (names, the password grant, `KEYCLOAK_URL`, `KEYCLOAK_REALM`) | `conformance.py` | This capstone wraps the script and replaces four functions (ADR-8) | v1.1: an `IDP` switch or two small functions (`token_for`, discovery check) selected by one environment variable, so the wrapper is not needed; add `carol` to `PASSWORDS` (already in 12.1) |
| P-3 | Seed users and `users.id` equal the **Keycloak** user ids | `db/seed.sql`, TDD R-18 | Authentik cannot set a user's UUID; this capstone stores the id in `attributes.tasks_user_id` and overrides `sub` (ADR-4, risk R-1) | Document in the TDD that the contract needs "a stable `sub` per fixture user", whatever the provider |
| P-4 | The realm has no loopback client `tasks-desktop` | `realm-tasksteams.json` | None: one Authentik provider covers every client (already noted in 12.1 by the desktop capstones) | Add the client in v1.1 |
| P-5 | The platform TDD says Authentik "appears only as an appendix mapping" (sections 2 and 12) | `TDD.md` | Out of date now that this capstone exists | Link to `capstones/platform-authentik` |
| P-6 | `tasks:admin` is an *optional* scope in Keycloak; Authentik has no optional scopes | TDD section 7 | Any user may request `tasks:admin`; the role check still refuses non-admins | None needed; the TDD of this capstone says so. An expression policy could refuse the request earlier (chapter 06 idea) |

## Backends
| # | Gap | Where | Effect | Suggested change |
|---|-----|-------|--------|------------------|
| B-1 | The Authentik appendices say the audience is the client id and that roles need a code change (`principal_from_claims`, `CurrentUser.RealmRoles` reading `groups`) | backend-python 03, backend-dotnet 03, backend-rust TDD | Superseded: the mapping of chapter 02 emits `aud` with `tasks-api` and the Keycloak-shaped `realm_access.roles`, so no backend code or audience setting changes | Replace the appendix tables with a link to chapter 03 of this capstone |
| B-2 | Container backends take the key address `http://keycloak:8080/...` on `tasksteams-net` | backend Compose files, TDDs | With Authentik in a separate project the container needs `host.docker.internal` (and `extra_hosts` on Linux) or a shared network | Document the key address variable per environment (done here in chapter 03) |
| B-3 | Go uses `KEYCLOAK_*` names | backend-go TDD | Cosmetic; works unchanged | Rename in v1.1 or add neutral aliases (`OIDC_ISSUER`, ...) |
| B-4 | ASP.NET reads keys from the discovery document found at `Auth__MetadataAddress` | backend-dotnet TDD | Works; the host in the document follows the request host (`127.0.0.1`), which is fine for keys | none |

## Web clients
| # | Gap | Where | Effect | Suggested change |
|---|-----|-------|--------|------------------|
| W-1 | `strictDiscoveryDocumentValidation: true` is fixed in `auth.config.ts` | web-angular phase 2 | Fails with Authentik: the library requires `authorization_endpoint`, `end_session_endpoint`, `userinfo_endpoint` and `jwks_uri` to start with the issuer, but Authentik serves authorize, userinfo, token and revoke under `/application/o/` without the application slug | Read it from `environment` (default `true`) so switching the provider is configuration only |
| W-2 | Scopes are fixed (Angular `environment.scopes`, React `config.ts`) and lack `offline_access` | web-angular, web-react | Authentik issues refresh tokens only with that scope; sessions end after the 5 minute access token | Make `offline_access` a documented optional scope; React: read scopes from `VITE_OIDC_SCOPES` |
| W-3 | The TDDs name the client `tasks-web` | web TDDs W-04, section 7 | Authentik uses `tasks-clients` (ADR-1) | Mention the alternative client id in the configuration table |

## Mobile clients
| # | Gap | Where | Effect | Suggested change |
|---|-----|-------|--------|------------------|
| M-1 | Kotlin: the debug issuer is a literal in `app/build.gradle.kts`; Flutter takes it from `config/*.json` | mobile-kotlin phase 2 | Switching needs a source edit | Read the debug issuer from a Gradle property with the current value as default |
| M-2 | The post-logout address `com.code101.tasks:/logout` must be a registered **logout** address in Authentik | both TDDs | The Authentik 101 lesson registered only the web logout addresses; this capstone's blueprint registers the mobile one too | Fix the 101 lesson's redirect table (not edited here) |
| M-3 | The emulator needs `adb reverse tcp:9000 tcp:9000` for Authentik (the READMEs only mention 8180) | READMEs | Sign-in fails with a connection error in the Custom Tab | Mention the second forward |

## Desktop clients
| # | Gap | Where | Effect | Suggested change |
|---|-----|-------|--------|------------------|
| D-1 | Discovery URL built as `<issuer>/.well-known/openid-configuration` | `auth.c` `discover`, `OidcClient.cpp` `discover` | Authentik's issuer ends with `/`: double slash, HTTP 404 | Add the slash only when missing (patches in chapter 05) |
| D-2 | Scope list has no `offline_access` | `config.h` `TS_SCOPES`, `Config.hpp` | No refresh token from Authentik | Add it (patches in chapter 05) |
| D-3 | C++ client id is a constant (`tasks-desktop`), no environment variable | `Config.hpp` | Needs a source edit | Read `OIDC_CLIENT_ID` like the issuer |
| D-4 | Sign-out is a Keycloak-style back-channel POST with `refresh_token` to `end_session_endpoint` | `auth.c` `ts_auth_revoke`, `OidcClient.cpp` `endSession` | Authentik does not revoke the refresh token that way; it stays valid up to 8 hours | Use `revocation_endpoint` (RFC 7009: `client_id` and `token`); patch 3 in chapter 05 shows both apps (not yet run) |
| D-5 | Both TDDs and READMEs describe the Keycloak loopback rule ("any port for 127.0.0.1") | desktop TDDs | Authentik needs the regular expression `http://127\.0\.0\.1:\d+/callback` (in the blueprint) | none |

## Documents outside the capstones (not edited)
- `capstones/README.md`, `docs/paths/identity.md` and `docs/START-HERE.md` do not list this capstone yet.
- `tutorials/authentik/101-zero-to-hero/...` differs from this capstone on purpose: scope `roles` instead of claims on `openid`, audience `tasks-clients`, `sub` mode user UUID (so seed ids do not match), no mobile logout address, no smoke grant. The 101 lesson stays valid on its own.
- `capstones/RUBRIC.md` talks about "the Keycloak JWKS"; the same rows apply with Authentik's JWKS.

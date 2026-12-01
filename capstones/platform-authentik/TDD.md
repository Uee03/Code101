# TDD: Platform identity with Authentik (twin of the Keycloak chapter)

| Field | Value |
|-------|-------|
| Id | platform-authentik |
| Level | 201 |
| Status | Draft: written, not yet run (the user's writing-only rule of 2026-12-01: no Docker, no build, no script was executed) |
| Depends on | `platform` (contract `openapi.yaml`, seed data, conformance script); any backend capstone; any client capstone |
| Stack | Authentik 2026.8.7 (`ghcr.io/goauthentik/server`), PostgreSQL 16 (`postgres:16-alpine`, Authentik's own database), Docker Compose v2, Python 3.10+ (standard library only for every script). Versions read from the official docs on 2026-12-01 (see [VERSIONS.md](VERSIONS.md)) |
| Estimated learner time | 6 chapters, about 7 hours (60 + 90 + 75 + 60 + 60 + 75 minutes) |
| Last updated | 2026-12-01 |

## 1. Purpose and learning goals
The Tasks and Teams capstones use Keycloak as identity provider (IdP). This capstone is the **Authentik twin** of that identity chapter: a learner who already has a backend (Python, ASP.NET, Go, Rust) and a client (Angular, React, Flutter, Kotlin, C, C++) switches the IdP to Authentik, practises the integration and keeps the API contract (`openapi.yaml`) byte for byte unchanged. Keycloak stays the primary path; Authentik is the second, equal choice.

Skills gained:
1. Run Authentik (server, worker, PostgreSQL) with Compose, pinned, loopback-only, with generated secrets.
2. Describe an IdP as code with a blueprint: groups, users, scope mappings, one public PKCE provider, an application.
3. Shape tokens: issuer with application slug, audience list, a stable `sub`, `scope`, and the Keycloak-shaped role claim `realm_access.roles`.
4. Switch each of the four backends by environment variables only, and prove it with the unchanged 18-check conformance script.
5. Switch web, mobile and desktop clients by configuration (plus the three small code patches the desktop clients need: discovery address, scope list, sign-out) and explain why each line changes.
6. Compare Keycloak and Authentik honestly: issuer shape, default scopes, refresh tokens, logout, password grant, configuration as code.
7. Harden (HTTPS reverse proxy, MFA, reputation, backups, upgrades) and plan a Keycloak-to-Authentik migration with a claim-parity checklist and a rollback.

## 2. Scope
**In scope:** one Compose stack for Authentik, one blueprint, scripts (`make_env`, `check_stack`, `check_discovery`, `inspect_token`, `conformance_authentik`, two client-config checkers, a Keycloak-to-blueprint converter, a production settings checker), six chapters, per-backend and per-client configuration tables, this TDD, `CONTRACT-NOTES.md`.
**Out of scope:** any change to the platform, backend or client capstones (gaps go to `CONTRACT-NOTES.md`); SAML, LDAP, proxy outposts, social login, e-mail delivery; running Authentik in production (chapter 06 is a checklist and a migration plan, not a deployment); a unit-test suite (the verification is a smoke test).
**Assumptions:** Docker with Compose v2; the platform's Postgres (5432) is used by the backends exactly as before; Authentik has **its own** PostgreSQL that publishes no port.
**Constraints:** all passwords are fake demo values; nothing in this capstone may be run by its authors, so every expected output is derived from reading code and the official docs.

## 3. Requirements
Verification tags: `[build]` a command prints a stated result; `[manual]` a human does a short walk-through; `[review]` a reader checks files against the text.

| Id | Requirement | Priority | Acceptance check | Chapter |
|----|-------------|----------|------------------|---------|
| A-01 | Compose runs PostgreSQL 16, Authentik server and worker, pinned to 2026.8.7; the only published port is `127.0.0.1:9000`; no Docker socket; worker not root | Must | `[build]` `docker compose -p platform-authentik config` shows one published port, host IP `127.0.0.1` | 1 |
| A-02 | Secrets are generated into `.env` (git-ignored); `.env.example` holds no secret | Must | `[review]` `git status` shows no `.env`; the example has no `PG_PASS` or key | 1 |
| A-03 | The first administrator is created in the browser (initial setup flow); no admin password is stored in a file | Must | `[manual]` `http://localhost:9000/if/flow/initial-setup/` shows the form once; afterwards sign-in works | 1 |
| A-04 | The identity setup is one blueprint, mounted read-only into the worker, applied on start and on every file change | Must | `[manual]` Admin interface, Customization, Blueprints: instance `Tasks and Teams identity` is `Successful` | 2 |
| A-05 | Users `alice`, `bob`, `carol` have the same usernames, e-mail addresses, names and fake passwords as the Keycloak realm; their `sub` equals the Keycloak user ids | Must | `[build]` `python scripts/conformance_authentik.py --identity-only` prints `3 passed, 0 failed` | 2 |
| A-06 | Groups `tasks-admins` (alice) and `tasks-members` (bob, carol) become the roles `admin` and `member` in `realm_access.roles` and `roles` | Must | `[build]` `inspect_token.py --user bob` shows `realm_access.roles ['member']` | 2, 3 |
| A-07 | One public OAuth2 provider `tasks-clients` (no client secret); redirect URIs exact, regular expression only for the desktop loopback port | Must | `[review]` the provider block of the blueprint; `[manual]` an unregistered redirect URI is refused by Authentik | 2 |
| A-08 | Tokens are RS256, signed with the Self-signed Certificate key; issuer mode is per provider | Must | `[build]` `check_discovery.py` prints `OK   id tokens are signed with RS256` | 2 |
| A-09 | Access tokens carry `iss` = `http://localhost:9000/application/o/tasks-teams/`, `aud` containing `tasks-api` and the client id, `azp` (set by Authentik itself to the client id), `sub` = fixture id, `scope` with the requested `tasks:*` scopes | Must | `[build]` `inspect_token.py --user alice` ends with `all parity checks passed` | 3 |
| A-10 | Access tokens live 5 minutes, refresh tokens 8 hours (Keycloak: 5 minutes access, 10 hours SSO maximum) | Must | `[build]` `inspect_token.py` checks that `exp - iat` is 300, give or take one second | 2, 3 |
| A-11 | The scopes `tasks:read`, `tasks:write`, `tasks:admin` exist; effective permission stays the intersection of scope and role | Must | `[build]` conformance check `403 for member on admin route` | 2, 3 |
| A-12 | The smoke grant (client_credentials with a per-user app password) exists only when `TASKS_SMOKE_ENABLED` is non-empty; app passwords are random per machine | Must | `[review]` blueprint `conditions` and `grant_types`; `.env` holds the two generated keys | 2, 6 |
| A-13 | `inspect_token.py` fetches discovery and the JWKS, decodes a token **without verifying** it, and prints a parity table | Must | `[build]` see A-09 | 3 |
| A-14 | `conformance_authentik.py` runs the platform's own 14 API checks unchanged plus the four identity checks: `18 passed, 0 failed` (`--infra-only`: 4, `--identity-only`: 3) | Must | `[build]` with a backend on 8000: `18 passed, 0 failed` | 3 |
| A-15 | Each backend is switched by environment variables only (table in chapter 03); no backend code changes | Must | `[review]` table against each backend TDD; `[build]` A-14 | 3 |
| A-16 | A backend in a container reaches the keys through `host.docker.internal` while the issuer stays `localhost` | Should | `[manual]` JWKS fetch from inside the container answers 200 | 3 |
| A-17 | Angular: `environment.ts` (issuer, clientId, scopes with `offline_access`) and `strictDiscoveryDocumentValidation: false` | Must | `[build]` `check_web_config.py angular <folder>` prints `7 passed, 0 failed`; `[manual]` sign-in and sign-out | 4 |
| A-18 | React: `.env` (authority, client id) and `offline_access` in `config.ts` | Must | `[build]` `check_web_config.py react <folder>` prints `3 passed, 0 failed`; `[manual]` sign-in and sign-out | 4 |
| A-19 | Flutter and Kotlin: issuer and client id changed, `adb reverse tcp:9000 tcp:9000`, logout URI `com.code101.tasks:/logout` registered | Must | `[build]` `check_native_config.py`; `[manual]` sign-in on an emulator | 5 |
| A-20 | Desktop C and C++: client id, loopback regex, scope `offline_access`, the discovery-URL patch for an issuer that ends with `/`, and the sign-out patch (revoke the refresh token at the discovery document's `revocation_endpoint`, RFC 7009) | Should | `[review]` the patches; `[manual]` sign-in; after sign-out a refresh with the old refresh token answers 400 `invalid_grant` (not yet run) | 5 |
| A-21 | Ports: Authentik 9000 (loopback), Keycloak 8180, backend 8000, Postgres 5432 (platform); no two services on one port; `verify.json` uses `"exclusive": "authentik"` | Must | `[review]` section 11 against every `verify.json` | all |
| A-22 | No password grant in apps; apps use authorization code with PKCE `S256`; grant types are limited to authorization code and refresh token (plus the smoke grant when enabled) | Must | `[review]` `grant_types` in the blueprint; `[manual]` the authorize address shows `code_challenge_method=S256` | 2, 4, 5 |
| A-23 | Production checklist: HTTPS reverse proxy with trusted proxy networks, MFA, reputation policy, smoke grant off, backups, upgrade order | Should | `[build]` `prod_check.py` on an example file; `[review]` | 6 |
| A-24 | A migration plan from Keycloak: user export to blueprint, claim-parity checklist, parallel run, rollback | Should | `[build]` `keycloak_to_blueprint.py` on a realm file; `[review]` | 6 |
| A-25 | Every chapter has a pack, a `verify.json`, a lesson text equal to its files, and the draft notice | Must | `[review]` and a later `verify_labs.py` run | all |
| A-26 | The Keycloak path keeps working: no platform file is edited; Keycloak and Authentik may run side by side | Must | `[review]` this capstone owns only its own folder | all |

| Non-functional requirement | Target |
|----------------------------|--------|
| Stack start (`up --wait`, images cached) | not measured yet; the first start runs database migrations and applies the blueprint, so allow a few minutes (measure and record it in `_STATE.md`) |
| Token lifetime | access 5 minutes, refresh 8 hours (parity target with Keycloak's 5 minutes) |
| Accessibility and i18n | not applicable to the scripts; the Authentik sign-in pages are Authentik's own |
| Portability | Windows, macOS and Linux; scripts are Python 3.10+ standard library; commands are given for PowerShell and bash |

## 4. Architecture
```mermaid
flowchart LR
    subgraph Clients
        WEB["Angular 4200 or React 5173<br/>client id tasks-clients"]
        MOB["Flutter or Kotlin<br/>redirect com.code101.tasks:/oauth2redirect"]
        DSK["C or C++ desktop<br/>loopback 127.0.0.1:port/callback"]
    end
    subgraph AK["Authentik stack (project platform-authentik)"]
        SRV["server<br/>127.0.0.1:9000"]
        WRK["worker<br/>applies the blueprint"]
        PGA[("PostgreSQL 16<br/>no published port")]
    end
    BP["blueprints/tasks-teams.yaml"]
    BE["Backend on 8000<br/>Python, ASP.NET, Go or Rust"]
    PGT[("Tasks database<br/>platform Postgres 5432")]
    WEB -->|"code + PKCE"| SRV
    MOB -->|"code + PKCE"| SRV
    DSK -->|"code + PKCE"| SRV
    WEB -->|"bearer token"| BE
    MOB -->|"bearer token"| BE
    DSK -->|"bearer token"| BE
    BE -->|"JWKS once, cached"| SRV
    BE -->|"SQL as tasks_app"| PGT
    SRV --> PGA
    WRK --> PGA
    BP -->|"mounted read-only"| WRK
```

| Component | Responsibility |
|-----------|----------------|
| Authentik `server` | Sign-in flows, OAuth2/OIDC endpoints, JWKS, admin interface. Published on `127.0.0.1:9000` only |
| Authentik `worker` | Background tasks; applies blueprints from `/blueprints/custom` |
| PostgreSQL 16 (Authentik's) | All Authentik state. A separate instance from the platform database; no host port |
| `blueprints/tasks-teams.yaml` | The identity configuration as code (section 5) |
| Backend | Unchanged. Validates `iss`, `aud`, `exp`, RS256 signature, scope and role (platform TDD section 7) |
| Clients | Unchanged code except configuration (chapters 04 and 05) and the desktop patches (three, in both desktop apps) |

Decisions (ADR style). The ids are referenced from the chapters.

| Id | Decision | Alternatives | Consequences |
|----|----------|--------------|--------------|
| ADR-1 | **One application `tasks-teams` with one public provider, client id `tasks-clients`, for web, mobile and desktop** (same as the Authentik 101 lesson) | One provider per client (`tasks-web`, `tasks-mobile`, `tasks-desktop`) so that client ids match the capstone TDDs and lifetimes differ | Authentik's issuer contains the application slug. Three applications would give three issuers, and every backend accepts exactly one (`TOKEN_ISSUER`). The mode "same issuer for all providers" (`issuer_mode: global`) would make the issuer `http://localhost:9000/` while the discovery document stays at `/application/o/<slug>/.well-known/openid-configuration` (docs and `models.py` at the tag 2026.8.7), so every client that builds the discovery address from the issuer (the C and C++ apps, `angular-oauth2-oidc` by default, ASP.NET with `Authority`) would need a code or configuration change (see "If you need separate client ids" below). So: one client id, one lifetime, one list of redirect URIs; every client changes its client id (one line). The platform realm keeps three separate clients; the difference is deliberate |
| ADR-2 | Issuer mode "each provider has a different issuer" (default) | Global issuer mode | Issuer is `http://localhost:9000/application/o/tasks-teams/` (trailing slash, built from the request host); discovery and JWKS live under the same slug |
| ADR-3 | Always-on claims hang on the scope mapping of `openid` | A separate scope `roles` that every client must request | Keycloak adds `roles` and the audience through default client scopes. Authentik has no default scopes, only what the client requests, and every OIDC client sends `openid`. Clients need no `roles` scope |
| ADR-4 | The mapping overrides `sub` (from `attributes.tasks_user_id`) and `aud` (`[client id, "tasks-api"]`) and adds `azp` | Subject mode "user UUID" and `TOKEN_AUDIENCE=tasks-clients` | Keeps `users.id` (the Keycloak `sub`) and the backends' audience unchanged, so seed data and settings stay valid. Relies on how Authentik merges mapping claims into the token: `IDToken.to_dict()` copies the claims of the scope mappings over the standard fields, so `sub` and `aud` can be replaced (read in `id_token.py` at the tag 2026.8.7; the docs only say that mapping claims reach the tokens, they do not promise overrides; the documented way to choose `sub` is `sub_mode`, which cannot produce the Keycloak ids). `azp` cannot be overridden in access tokens: `to_access_token()` sets it to the client id afterwards (the same value here). See risk R-1 and the fallback in chapter 03 |
| ADR-5 | Roles come from group names in the scope mapping | Authentik roles or application entitlements | Same code path as the 101 lesson; two groups only; works on every version. Entitlements (the `entitlements` scope) are the documented alternative |
| ADR-6 | Smoke tokens: `grant_type=client_credentials` with `username` and an **app password** of the fixture user, on the same provider, enabled by `TASKS_SMOKE_ENABLED` | Resource-owner password grant (not offered as such: Authentik treats `password` like `client_credentials`); a service account (its own identity, so the `sub` and role checks would fail); scripting the browser flow through the flow executor API (undocumented, brittle) | Documented machine-to-machine path; the conformance checks keep the alice and bob identities. Cost: the production provider must switch the grant off (A-12, chapter 06) |
| ADR-7 | Structure objects use `state: present`; users use `state: created` | Everything `present` | A re-apply (every file change and hourly) would reset the passwords to the `.env` values. `created` keeps passwords the learner changes; edits to existing users go through the admin interface |
| ADR-8 | `conformance_authentik.py` imports the platform's `conformance.py` (unchanged copy) and replaces only the identity checks and the token function | A forked 270-line copy | The 14 API checks stay literally the platform's code; a platform v1.1 change is one file copy |
| ADR-9 | Authentik has its own PostgreSQL 16 without a published port | Reuse the platform's Postgres 17 | Different data, different lifecycle, no schema clash; 5432 stays free for the platform |
| ADR-10 | Port 9000 on loopback only; 9443 and the metrics port 9300 are not published | Publish HTTPS | Matches the Keycloak rule "loopback only"; HTTPS belongs to a reverse proxy (chapter 06) |
| ADR-11 | PKCE `S256` is enforced by the clients and checked by reading the authorize address; no server switch is claimed | An expression policy that refuses requests without `S256` | Authentik offers no "PKCE required" setting (read at the tag 2026.8.7 in `authorize.py` and `authorization_code.py`: the check runs only when a challenge was sent, and a challenge without `code_challenge_method` is treated as `plain`; discovery lists `plain` and `S256`). So S256 is required **by the clients**, not by the server. A policy is possible but its result is cached per user and binding; chapter 06 shows it as optional with those warnings |

### If you need separate client ids
ADR-1 keeps one client id for simplicity. The alternative is three applications and providers (`tasks-web`, `tasks-mobile`, `tasks-desktop`) with their own lifetimes and redirect URIs. Facts from the tag 2026.8.7 (`models.py` `IssuerMode`, `id_token.py`, the OAuth 2.0 provider docs) and the trade-off:

| Question | Answer |
|----------|--------|
| Issuer with the default mode `per_provider` | `<host>/application/o/<slug>/`, one issuer per application. Every backend accepts exactly one `TOKEN_ISSUER`, so three providers would need backend code that accepts a list of issuers |
| Issuer with `issuer_mode: global` on every provider | `<host>/` for all of them, so backends keep **one** issuer (`TOKEN_ISSUER=http://localhost:9000/`). Give all providers the same signing key (`authentik Self-signed Certificate`): the JWKS of any slug then holds the same key list, and `JWKS_URL` can point at any one of them |
| Audience | The shared mapping already returns `[provider.client_id, "tasks-api"]`, so the backends' audience `tasks-api` is unchanged for every client id |
| Price of `global` | The docs say the discovery document is **still** served at `/application/o/<slug>/.well-known/openid-configuration`, not under the issuer. Clients that derive the discovery address from the issuer break: the C and C++ apps (`discover`), Angular (`loadDiscoveryDocument()` without an address), React (`oidc-client-ts` needs `metadataUrl`), ASP.NET (keep `Auth__MetadataAddress`). The apps compare `issuer` with their configured value, so the configured issuer becomes `http://localhost:9000/` while the discovery address is configured separately. Angular's strict check would then pass (every endpoint starts with `http://localhost:9000/`) once the discovery address is given. Flutter and Kotlin (AppAuth) take a discovery address separately from the issuer in their APIs (not read for this task: check before relying on it) |
| Security side effect | Tokens of all three clients carry the same `iss`; a backend can no longer tell them apart by issuer, only by `azp` (the client id) if it chooses to check it |
| Decision | Keep ADR-1. The global mode is possible and keeps the backends unchanged, but it needs changes in two desktop apps and extra settings in the web clients. Choose it only when you need different token lifetimes or redirect lists per client |

## 5. Identity model (Authentik objects)
| Object | Name and key values |
|--------|---------------------|
| Groups | `tasks-admins` (not superuser), `tasks-members` (not superuser) |
| Users (fixtures, `state: created`) | `alice` (alice@tasksteams.test, Alice Admin, group `tasks-admins`, `tasks_user_id` `a11ce000-0000-4000-8000-000000000001`); `bob` (Bob Member, `b0b00000-0000-4000-8000-000000000002`, `tasks-members`); `carol` (Carol Member, `ca401000-0000-4000-8000-000000000003`, `tasks-members`). Passwords `alice-local-fake`, `bob-local-fake`, `carol-local-fake`, read from `.env` |
| Scope mappings | `tasks:read`, `tasks:write`, `tasks:admin` (return `{}`), `Tasks claims (scope openid)`; the managed defaults `profile`, `email`, `offline_access` are reused |
| Provider | `Tasks and Teams provider`, client type public, client id `tasks-clients`, grant types authorization code and refresh token (plus client_credentials when `TASKS_SMOKE_ENABLED`), signing key `authentik Self-signed Certificate`, access token `minutes=5`, refresh token `hours=8`, claims in the ID token on, subject mode user UUID (overridden by the mapping), issuer mode per provider |
| Application | `Tasks and Teams`, slug `tasks-teams`, hidden from the dashboard, policy engine `any`, bindings to both groups |
| Redirect URIs (authorization) | strict `http://localhost:4200/auth/callback`, `http://localhost:5173/auth/callback`, `com.code101.tasks:/oauth2redirect`; regex `http://127\.0\.0\.1:\d+/callback` (desktop loopback, RFC 8252) |
| Redirect URIs (logout) | strict `http://localhost:4200/login`, `http://localhost:5173/login`, `com.code101.tasks:/logout` |
| App passwords (smoke only) | `tasks-smoke-alice`, `tasks-smoke-bob`, keys generated by `make_env.py` |

Blueprint rules: a blueprint is one atomic transaction (any bad entry rolls back the whole file); `!Find` for the default flows and the Self-signed Certificate; `metaapplyblueprint` entries make the default flows exist first; `!Env` reads the worker's environment (`getenv(name) or default`: a variable that is missing **or empty** gives `None`, not an error; "false" is a non-empty string and counts as true; a default needs the list form `!Env [NAME, default]`, read in `blueprints/v1/common.py` at the tag 2026.8.7). Where `None` lands decides the effect: in `conditions` or `!If` it means false, as a user `password` it creates the user with an unusable password, and in a field that may not be null (a token `key`, a provider `client_secret`) the entry is rejected and the whole blueprint rolls back.

## 6. Token and claim design
Access token of alice (shape; values derived from the mapping, not captured):

```json
{
  "iss": "http://localhost:9000/application/o/tasks-teams/",
  "sub": "a11ce000-0000-4000-8000-000000000001",
  "aud": ["tasks-clients", "tasks-api"],
  "azp": "tasks-clients",
  "exp": "iat + 300",
  "scope": "openid profile email tasks:read tasks:write tasks:admin",
  "preferred_username": "alice",
  "email": "alice@tasksteams.test",
  "name": "Alice Admin",
  "roles": ["admin"],
  "realm_access": { "roles": ["admin"] }
}
```

| Claim | Source in Authentik | Keycloak equivalent | Backend reads it? |
|-------|--------------------|---------------------|-------------------|
| `iss` | provider issuer mode per provider: `<host>/application/o/<slug>/` | `http://localhost:8180/realms/tasksteams` | yes, exact string |
| `aud` | mapping: `[client id, "tasks-api"]` (the default is the client id only) | audience mapper `tasks-api` | yes, string or list must contain `tasks-api` |
| `sub` | mapping: `attributes.tasks_user_id` or the user UUID | the Keycloak user id | yes, equals `users.id` |
| `scope` | requested scopes that exist on the provider | default and optional client scopes | yes, `tasks:*` |
| `realm_access.roles`, `roles` | mapping: group name to role | realm roles mapper | yes, `realm_access.roles` |
| `preferred_username`, `name` | managed scope `profile` | profile scope | yes (user row on first use) |
| `email` | managed scope `email` | email scope | yes |

Scopes and roles are as in the platform TDD section 7: `tasks:read` for every GET, `tasks:write` for changes, `tasks:admin` for the admin-only routes; bob holding `tasks:admin` is still refused because his role is `member`.

## 7. Keycloak versus Authentik
| Topic | Keycloak (platform) | Authentik (this capstone) |
|-------|---------------------|---------------------------|
| Issuer URL | `http://localhost:8180/realms/tasksteams`, fixed by `KC_HOSTNAME`, no trailing slash | `http://localhost:9000/application/o/tasks-teams/`, built from the request's host, **trailing slash** |
| Endpoints | all under the issuer path | authorize, token, userinfo and revoke are global (`/application/o/authorize/` ...); only discovery, JWKS and end-session carry the slug |
| JWKS | `.../protocol/openid-connect/certs` | `.../application/o/tasks-teams/jwks/` |
| Clients | `tasks-web`, `tasks-mobile`, `tasks-api`, `tasks-smoke` | one provider client id `tasks-clients`; `tasks-api` is only an audience string |
| Role claim source | realm roles mapper to `realm_access.roles` | group names in a scope mapping |
| Default scopes | default client scopes are added without being requested; `tasks:admin` is optional | only requested scopes that exist on the provider; no default or optional distinction |
| Refresh tokens | issued by default | only when the client requests `offline_access` |
| Token lifetimes | realm: access 300 s, SSO idle 30 min, SSO maximum 10 h | provider: access `minutes=5`, refresh `hours=8`; session length in the User Login stage |
| Client types and PKCE | public client with attribute `pkce.code.challenge.method=S256` (refused otherwise) | client type public; PKCE is checked only when a challenge is sent; `plain` is also offered in discovery |
| Redirect matching | `*` wildcards; loopback ports ignored for `127.0.0.1` | strict equality or regular expression (`fullmatch`); no wildcard; loopback needs the regex |
| Logout | `/protocol/openid-connect/logout`, back-channel POST with `refresh_token` | `/application/o/tasks-teams/end-session/`; with `post_logout_redirect_uri` an `id_token_hint` is required and the URI must be a registered logout URI; refresh tokens are revoked at `/application/o/revoke/` |
| Password grant | `tasks-smoke` has direct access grants (ROPC) | no ROPC with the user's password; `client_credentials` (and `password`, treated the same) with username and **app password** |
| Brute force | realm: 5 failures, then a growing wait | not set up in this lab; add a Reputation policy (chapter 06) |
| Config as code | realm JSON imported once at first start | blueprints applied on change and hourly |
| Admin API | Admin REST API under `/admin/realms/...` | REST API `/api/v3/` with an API token; blueprints |
| Health | `/health/ready` on the management port 9000 (inside) | `/-/health/ready/` on 9000 |
| Moving parts | one container (plus a database for real use) | server, worker, PostgreSQL |

## 8. Security design
Flows: the web, mobile and desktop sequences of the platform TDD section 7 apply unchanged with Authentik in place of Keycloak and `tasks-clients` as the client id. Token validation in the API is unchanged.

| Threat | Answer here |
|--------|-------------|
| Stolen authorization code | PKCE `S256` from every client (ADR-11), exact redirect URIs, code lifetime `minutes=1` |
| Wildcard or open redirect | strict URIs; one regex, limited to `http://127.0.0.1:<digits>/callback`, which Authentik matches with `fullmatch` |
| Token theft | 5 minute access tokens, 8 hour refresh tokens, mobile Keystore, web tokens in memory |
| Password grant misuse | no `password` or implicit grant; the smoke grant needs an app password and is switched off in production (A-12) |
| Forged role claim | backends verify the RS256 signature first; roles come only from the signed token |
| Admin takeover | groups have `is_superuser: false`; the user passwords are demo values; the admin password is chosen in the browser |
| Leaked `.env` | git-ignored; generated per machine; the example holds no secret |
| Public JWKS | intended; the private key never leaves Authentik |
| Claim spoofing through user attributes | `attributes.tasks_user_id` becomes `sub`: users must not be able to edit their own attributes (the default user settings flow has no such field; keep it that way) |
| Cleartext | HTTP only on loopback for the lab; chapter 06 puts HTTPS in front |
| Authentik exposure | loopback bind, no Docker socket, worker without root, 9443 and 9300 unpublished |

OWASP API Security Top 10 (2023) rows that this capstone touches: API2 (broken authentication: PKCE, short tokens, refresh rotation, MFA in chapter 06), API5 (function level authorization: `tasks:admin` plus role), API8 (misconfiguration: pinned image, loopback, exact redirects, smoke grant gated).

## 9. Project structure
```text
capstones/platform-authentik/
  README.md  TDD.md  GLOSSARY.md  VERSIONS.md  CONTRACT-NOTES.md  _BRIEF.md  _STATE.md
  tutorials/phase-N-slug/NN-slug.md                six chapters
  source/phase-N-slug/PACK-README.md
  source/phase-N-slug/NN-slug/{code, exercise/{starter,solution}, verify.json}
  source/phase-6-production/06-hardening-and-migration/code/     the finished stack
    docker-compose.yml  .env.example  .gitignore
    blueprints/tasks-teams.yaml
    scripts/{make_env, check_stack, check_discovery, inspect_token, conformance, conformance_authentik,
             check_web_config, check_native_config, keycloak_to_blueprint, prod_check}.py
    backends/{python-rust,go,dotnet}.env.example
    clients/{angular/environment.ts, react/.env.example, flutter/{dev,usb}.json, desktop/{set-env.ps1, set-env.sh}}
    production/{docker-compose.proxy.example.yml, Caddyfile.example, production.env.example, sample-realm.json}
```
Each phase pack holds the whole stack at that point. Container names are `platform-authentik-<service>-1`; volumes are `database` and `media`.

| Variable | Default | Used by |
|----------|---------|---------|
| `AUTHENTIK_TAG`, `COMPOSE_PORT_HTTP` | `2026.8.7`, `9000` | Compose |
| `PG_DB`, `PG_USER`, `PG_PASS` | `authentik`, `authentik`, generated | Compose (Authentik's database) |
| `AUTHENTIK_SECRET_KEY` | generated | server and worker |
| `TASKS_ALICE_PASSWORD`, `TASKS_BOB_PASSWORD`, `TASKS_CAROL_PASSWORD` | the three fake passwords | worker, blueprint |
| `TASKS_SMOKE_ENABLED` | `1` (empty means off) | worker, blueprint |
| `SMOKE_ALICE_APP_PASSWORD`, `SMOKE_BOB_APP_PASSWORD` | generated | worker, blueprint, `conformance_authentik.py` |
| `AUTHENTIK_URL`, `AUTHENTIK_SLUG`, `AUTHENTIK_CLIENT_ID`, `AUTHENTIK_ISSUER` | `http://localhost:9000`, `tasks-teams`, `tasks-clients`, derived from the first two | the scripts (not `TOKEN_ISSUER`, which belongs to the backends) |

## 10. Delivery plan (phases)
| Phase | Title | Chapter and time | Requirement ids | Exit check | Source pack |
|-------|-------|------------------|-----------------|------------|-------------|
| 1 | Stack | 01 Authentik stack with Compose, 60 min | A-01 to A-03, A-21 | `check_stack.py` prints `ready` with `200` | `platform-authentik-phase-1-stack.zip` |
| 2 | Blueprint | 02 Blueprint as code, 90 min | A-04 to A-08, A-10 to A-12, A-22 | `check_discovery.py` `5 passed, 0 failed` | `platform-authentik-phase-2-blueprint.zip` |
| 3 | Backend switch | 03 Backend switch and conformance, 75 min | A-09, A-13 to A-16 | `conformance_authentik.py --identity-only` `3 passed, 0 failed`; with a backend `18 passed, 0 failed` | `platform-authentik-phase-3-backend-switch.zip` |
| 4 | Web switch | 04 Angular and React switch, 60 min | A-17, A-18 | `check_web_config.py` for the chosen client | `platform-authentik-phase-4-web-switch.zip` |
| 5 | Mobile and desktop | 05 Flutter, Kotlin, C and C++ switch, 60 min | A-19, A-20 | `check_native_config.py` for the chosen client | `platform-authentik-phase-5-mobile-desktop.zip` |
| 6 | Production | 06 Hardening and migration, 75 min | A-23, A-24 | `prod_check.py` on the example file; `keycloak_to_blueprint.py` on a realm file | `platform-authentik-phase-6-production.zip` |

## 11. Deployment and operations
| Host port | Used by | Notes |
|-----------|---------|-------|
| 9000 | Authentik server (`127.0.0.1` only) | container port 9000; `COMPOSE_PORT_HTTP` changes the host side |
| 9443 | not published | optional HTTPS listener of Authentik; chapter 06 uses a reverse proxy instead |
| 8180 | Keycloak (platform, `127.0.0.1`) | may run at the same time as Authentik; never both on one port |
| 8000 | the backend | one at a time |
| 5432 | platform Postgres | Authentik's own database is not published |
| 4200, 5173 | Angular, React dev servers | |
| not used | 8080, 8081, 11434, 9300 | Docker 101, Ollama, Authentik metrics |

Commands: start `docker compose -p platform-authentik up -d --wait`; logs `docker compose -p platform-authentik logs -f server worker`; stop `stop`; remove everything `docker compose -p platform-authentik down -v --remove-orphans`. Backup: `pg_dump` of Authentik's database plus the `media` volume and the blueprints (chapter 06). Upgrade: read the release notes, back up, change `AUTHENTIK_TAG` one major release at a time.

## 12. Verification plan
Nothing is run by the authors. Later runs:
1. `python scripts/verify_labs.py capstones/platform-authentik` runs each `verify.json`: `.env` creation, `docker compose -p {project} config -q`, `up -d --wait`, `check_stack.py`, from chapter 02 `check_discovery.py`, from chapter 03 `conformance_authentik.py --identity-only`, the exercise solution, and always `down -v --remove-orphans`. Lock name `authentik`.
2. A human, once (first-run checklist, also in `_STATE.md`): (a) chapter 01: the initial setup page appears, `akadmin` signs in; (b) chapter 02: the blueprint instance is Successful, alice signs in at `http://localhost:9000/`, an unregistered redirect URI shows Authentik's error; (c) chapter 03: `inspect_token.py --user alice` ends with `all parity checks passed`, then with one backend on 8000 `conformance_authentik.py` prints `18 passed, 0 failed`; (d) chapters 04 and 05: one real sign-in and sign-out per client you own; (e) chapter 06: `prod_check.py` on the example prints the listed failures.
3. Conformance with the platform contract: a backend stays conformant when the script prints `18 passed, 0 failed` with either IdP.

## 13. Risks, open questions, decisions
| Id | Risk or question | Impact | Mitigation / decision |
|----|------------------|--------|-----------------------|
| R-1 | Overriding `sub` and `aud` from a scope mapping relies on `IDToken.to_dict()` merging mapping claims over the standard ones (**confirmed in `id_token.py` at the tag 2026.8.7**; the claims only reach the tokens while `include_claims_in_id_token` is on; not documented as a feature; not run). `azp` is **not** overridable in access tokens (`to_access_token()` sets it to the client id afterwards; it equals what the mapping says) | If a later version stops merging, `sub` is the user UUID and `aud` the client id | `inspect_token.py` shows it at once; the version is pinned; chapter 03 lists the fallback: `TOKEN_AUDIENCE=tasks-clients` and accept a different `sub` (a new user row) |
| R-2 | Blueprint field names: **all checked against `blueprints/schema.json` and the models at the tag 2026.8.7** (see `_STATE.md`, "Open items resolved 2026-12-01"); the remaining risk is a typo that only the first apply shows | A rejected entry rolls back the whole blueprint | The blueprint instance shows the error text; fix the line it names |
| R-3 | The client_credentials grant with an app password on a public provider: **confirmed by reading `token/client_credentials.py` and `token/base.py` at the tag** (the client secret is only checked for authorization code, refresh, device and token exchange; the documented request is `client_id`, `username`, `password`, `scope`); not run | `conformance_authentik.py` gets no token | `inspect_token.py --user alice` prints the token endpoint answer |
| R-4 | `angular-oauth2-oidc` needs `strictDiscoveryDocumentValidation: false`: its check requires `authorization_endpoint`, `end_session_endpoint`, `userinfo_endpoint` and `jwks_uri` (token and revocation only log) to start with the issuer; Authentik serves authorize, token, userinfo, introspect, revoke and device under `/application/o/` without the slug. The trailing slash is **not** the cause; the only way to keep strict validation is `issuer_mode: global` (ADR-1) | Angular sign-in fails at discovery | A required line in chapter 04; the checker tests for it |
| R-5 | The desktop apps build `<issuer>/.well-known/...` and compare the issuer exactly; Authentik's issuer ends with `/` | Double slash, discovery 404 | Two small patches in chapter 05 and an entry in `CONTRACT-NOTES.md` |
| R-6 | Desktop sign-out used a Keycloak-specific back-channel POST to the end-session address | The refresh token stayed valid until it expired | Closed by the third desktop patch in chapter 05 (RFC 7009 revocation at the discovery document's `revocation_endpoint`; `revoke/` deletes the refresh token at the tag; not run). The Authentik browser session is not ended by it |
| R-7 | The issuer follows the host name used by the caller | Tokens with `iss` `127.0.0.1` are rejected | Always use `localhost` for sign-in and the token script; keys may be fetched from `127.0.0.1` |
| R-8 | A blueprint user `password` is accepted only in blueprints (read in `core/api/users.py`) | Password not set | Set it in the admin interface (Directory, Users, Set password) |
| R-9 | Policy results are cached per binding and user | An optional PKCE policy can look stuck for a few minutes | Documented in chapter 06 |
| R-10 | Chapters were written without running anything | Typos and wrong expected output | Draft notice in every lesson; first-run checklist; report differences |

## 14. References
- Authentik Docker Compose install https://docs.goauthentik.io/install-config/install/docker-compose/ and the file https://docs.goauthentik.io/compose.yml ; Automated install https://docs.goauthentik.io/install-config/automated-install/
- Authentik blueprints https://docs.goauthentik.io/customize/blueprints/ , structure https://docs.goauthentik.io/customize/blueprints/v1/structure/ , tags https://docs.goauthentik.io/customize/blueprints/v1/tags/ , meta models https://docs.goauthentik.io/customize/blueprints/v1/meta/ , schema https://goauthentik.io/blueprints/schema.json
- Authentik OAuth 2.0 provider (endpoints, issuer mode, redirect URIs, flows) https://docs.goauthentik.io/add-secure-apps/providers/oauth2/ ; machine-to-machine https://docs.goauthentik.io/add-secure-apps/providers/oauth2/machine_to_machine ; property mapping expressions https://docs.goauthentik.io/add-secure-apps/providers/property-mappings/expression/
- Authentik hardening https://docs.goauthentik.io/security/security-hardening/ ; reverse proxy https://docs.goauthentik.io/install-config/reverse-proxy/ ; backup and restore https://docs.goauthentik.io/sys-mgmt/ops/backup-restore/ ; upgrade https://docs.goauthentik.io/install-config/upgrade/ ; monitoring https://docs.goauthentik.io/sys-mgmt/ops/monitoring/
- Source files read at the tag `version/2026.8.7` (https://github.com/goauthentik/authentik/tree/version/2026.8.7) on 2026-12-01: `authentik/providers/oauth2/id_token.py`, `models.py`, `utils.py`, `views/userinfo.py`, `views/authorize.py`, `views/end_session.py`, `views/token.py`, `views/token_revoke.py`, `views/provider.py`, `views/jwks.py`, `token/client_credentials.py`, `token/base.py`, `token/authorization_code.py`, `token/refresh_token.py`, `authentik/core/api/users.py`, `authentik/blueprints/v1/common.py`, `authentik/blueprints/v1/importer.py`, `blueprints/schema.json`, `blueprints/system/providers-oauth2.yaml`, `authentik/lib/default.yml`. The policy-cache statement of R-9 was read earlier on `main` (`authentik/policies/engine.py`) and is not re-read at the tag
- RFC 6749, RFC 7009 (revocation), RFC 7636 (PKCE), RFC 8252 (native apps, loopback), RFC 9068, RFC 9700; OpenID Connect Core 1.0 and Discovery 1.0 https://openid.net/specs/openid-connect-core-1_0.html
- Platform TDD [section 7](../platform/TDD.md) and [section 12.1](../platform/TDD.md); Authentik 101 lesson [01 Authentik: zero to hero](../../tutorials/authentik/101-zero-to-hero/phase-1-identity-with-authentik/01-authentik-zero-to-hero.md); the general guide [GUIDE.md](../../tutorials/authentik/GUIDE.md)

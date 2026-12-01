# Platform identity with Authentik (the twin of the Keycloak chapter)

The Tasks and Teams capstones sign users in with Keycloak. This capstone lets you do the same with **Authentik** instead, for the **same product**: you keep your backend (Python, ASP.NET, Go or Rust) and your client (Angular, React, Flutter, Kotlin, C or C++), you keep the API contract `openapi.yaml` byte for byte, and you change only the identity provider. It contains one Compose stack, one blueprint, a handful of standard-library scripts and six chapters.

Who it is for: a learner who has finished at least the platform capstone and one backend or client capstone, wants to practise the integration of a second identity provider, or has to choose between the two. Prerequisites are recommendations, not gates (platform chapter 03, one backend or one client capstone, Docker 101, the [Authentik 101 lesson](../../tutorials/authentik/101-zero-to-hero/phase-1-identity-with-authentik/01-authentik-zero-to-hero.md)). The general reference for Authentik is the [Authentik guide](../../tutorials/authentik/GUIDE.md); this capstone does not repeat it.

**Status: written (not run).** Every chapter carries the draft notice and `verified: not yet run`. The code and the expected output were prepared by reading the code and the official documentation; no script, Docker stack or app was executed. See [_STATE.md](_STATE.md) for the first-run checklist and the open risks.

| Part | File | Chapter |
|------|------|---------|
| Stack | `docker-compose.yml` (PostgreSQL 16, Authentik server and worker, 2026.8.7, loopback port 9000), `.env.example`, `scripts/make_env.py`, `scripts/check_stack.py` | [01](tutorials/phase-1-stack/01-authentik-stack.md) |
| Identity as code | `blueprints/tasks-teams.yaml` (groups, users alice, bob, carol, scopes, one public PKCE provider, application), `scripts/check_discovery.py` | [02](tutorials/phase-2-blueprint/02-blueprint-as-code.md) |
| Backend switch | `backends/*.env.example`, `scripts/inspect_token.py`, `scripts/conformance_authentik.py` (+ the platform's `conformance.py`, unchanged) | [03](tutorials/phase-3-backend-switch/03-backend-switch.md) |
| Web switch | `clients/angular/environment.ts`, `clients/react/.env.example`, `scripts/check_web_config.py` | [04](tutorials/phase-4-web-switch/04-web-clients-switch.md) |
| Mobile and desktop switch | `clients/flutter/*.json`, `clients/desktop/set-env.*`, `scripts/check_native_config.py` | [05](tutorials/phase-5-mobile-desktop/05-mobile-desktop-switch.md) |
| Production and migration | `production/*`, `scripts/prod_check.py`, `scripts/keycloak_to_blueprint.py` | [06](tutorials/phase-6-production/06-hardening-and-migration.md) |
| Design | [TDD.md](TDD.md): requirements `A-01` to `A-26`, token design, Keycloak versus Authentik, ADRs, risks | all |
| Gaps found | [CONTRACT-NOTES.md](CONTRACT-NOTES.md) | all |

## System diagram

```mermaid
flowchart LR
    subgraph Clients
        ANG["Angular 4200"]
        REA["React 5173"]
        FLU["Flutter"]
        KOT["Kotlin"]
        DSC["C and C++ desktop"]
    end
    subgraph Backends["Backends (run one, port 8000)"]
        PY["Python"]
        NET["ASP.NET"]
        GO["Go"]
        RS["Rust"]
    end
    subgraph AK["Authentik stack (this capstone)"]
        SRV["server<br/>127.0.0.1:9000"]
        WRK["worker + blueprint"]
        PGA[("PostgreSQL 16<br/>private")]
    end
    KC["Keycloak 8180<br/>(platform, optional)"]
    PGT[("Tasks database<br/>platform Postgres 5432")]
    ANG -->|"PKCE sign-in"| SRV
    REA -->|"PKCE sign-in"| SRV
    FLU -->|"PKCE sign-in"| SRV
    KOT -->|"PKCE sign-in"| SRV
    DSC -->|"PKCE sign-in"| SRV
    Clients -->|"bearer token"| Backends
    Backends -->|"JWKS keys"| SRV
    Backends -->|"SQL as tasks_app"| PGT
    SRV --> PGA
    WRK --> PGA
    Clients -.->|"or, the other choice"| KC
```
The arrows into the backends are the same HTTP contract as in the platform capstone. Only the box the clients sign in at, and the three values the backends use to check the token, change.

## Keycloak or Authentik?
An honest short comparison for **this** product; the Authentik side is explained in the [guide](../../tutorials/authentik/GUIDE.md) and the full table is in the [TDD, section 7](TDD.md#7-keycloak-versus-authentik).

| Question | Keycloak (platform capstone) | Authentik (this capstone) |
|----------|------------------------------|---------------------------|
| Where do I start? | Chapter 03 of the platform: one container, one realm file | Chapter 01 here: server, worker and PostgreSQL, one blueprint |
| Configuration as code | Realm JSON, imported once at first start | Blueprint YAML, re-applied on every change |
| Client model | One client per app (`tasks-web`, `tasks-mobile`, `tasks-desktop`) | One provider for all apps (`tasks-clients`) because the issuer contains the application slug |
| What the apps change | nothing (the capstones are written for it) | issuer, client id, scope `offline_access`; Angular one flag; the desktop apps three small patches (discovery address, scope list, sign-out by token revocation) |
| Backends | nothing | three environment values |
| Strengths | mature, very large community, many extension points | flows and stages you can rearrange, SAML, LDAP and proxy outposts under one roof |
| Costs | heavier feature surface to learn | PKCE and brute-force protection are not switches: you configure them yourself |

Neither is "more secure" by itself: the configuration decides. Use the one your team can operate.

### If you need separate client ids
This capstone uses **one** client id (`tasks-clients`) for all six clients (ADR-1 in the [TDD](TDD.md)). If you want one provider per client (own lifetimes and redirect lists), know the trade-off first (facts read at the tag 2026.8.7, not run):
- With the default `issuer_mode: per_provider` every application has its own issuer (`.../application/o/<slug>/`). Every backend here accepts exactly one issuer, so three providers would need backend **code** that accepts several issuers.
- With `issuer_mode: global` on all providers the issuer is `http://localhost:9000/` for all of them, so the backends keep one `TOKEN_ISSUER` (give the providers the same signing key so any slug's JWKS works; the shared claims mapping already puts `tasks-api` into `aud`). The price: the discovery document is still served under `/application/o/<slug>/.well-known/openid-configuration`, not under the issuer. Clients that build the discovery address from the issuer (the C and C++ apps, Angular by default, `oidc-client-ts` without `metadataUrl`) then need a code or configuration change, and the tokens of all clients share one `iss`.
- Decision here: one client id. Details and the full table are in the [TDD](TDD.md#if-you-need-separate-client-ids).

## Which parts fit together
| You pick | Works with Authentik? |
|----------|-----------------------|
| Any **backend** (Python, ASP.NET, Go, Rust) | yes: three environment values, no code change; the conformance script prints `18 passed, 0 failed` with either provider |
| Any **web client** (Angular, React) | yes: configuration (and one flag for Angular) |
| **Mobile** (Flutter, Kotlin) | yes with the ASP.NET, Python or Go backend (the Rust backend is not taught for mobile); configuration plus `adb reverse tcp:9000 tcp:9000` |
| **Desktop** (C, C++) | yes with every backend; three small source patches (the discovery address, the scope list and the sign-out by token revocation) |
| Keycloak at the same time | yes, on its own port 8180; but a backend and a client use **one** issuer at a time |

## Host ports
| Port | Service |
|------|---------|
| 9000 | Authentik (published on 127.0.0.1) |
| 8180 | Keycloak (platform, optional) |
| 8000 | the backend API |
| 5432 | platform Postgres (Authentik's own database publishes nothing) |
| 4200, 5173 | Angular and React dev servers |

Never used here: 8080, 8081 (Docker 101 labs), 11434 (Ollama), 9443 and 9300 (Authentik HTTPS and metrics, not published). The Authentik 101 lesson also uses 9000: run one at a time.

## How to work through it
1. Read the [TDD](TDD.md) sections 3, 4, 6 and 7 (about 25 minutes).
2. Do the chapters in order; each phase pack contains the whole stack at the end of that phase, so you may start at any phase (the tables below give the packs).
3. After chapter 03 your backend is conformant with Authentik when `python scripts/conformance_authentik.py` prints `18 passed, 0 failed`.
4. Do chapter 04 or 05 for the clients you own; chapter 06 is a checklist and a migration plan.

| Phase | Pack (published in `packs/`) | Chapter | Time |
|-------|------------------------------|---------|------|
| 1 Stack | `platform-authentik-phase-1-stack.zip` | 01 The Authentik stack with Compose | 60 min |
| 2 Blueprint | `platform-authentik-phase-2-blueprint.zip` | 02 Blueprint as code | 90 min |
| 3 Backend switch | `platform-authentik-phase-3-backend-switch.zip` | 03 Backend switch and conformance | 75 min |
| 4 Web switch | `platform-authentik-phase-4-web-switch.zip` | 04 Web clients switch: Angular and React | 60 min |
| 5 Mobile and desktop | `platform-authentik-phase-5-mobile-desktop.zip` | 05 Mobile and desktop switch | 60 min |
| 6 Production | `platform-authentik-phase-6-production.zip` | 06 Hardening and migration from Keycloak | 75 min |

Total about 7 hours (first-timer estimates, not measured).

## Security notes
All passwords in this capstone (`alice-local-fake` and so on) are public demo values from the Keycloak realm; the generated secrets live only in your git-ignored `.env`; the smoke grant is a lab feature that chapter 06 switches off; nothing here is a production configuration until chapter 06's checks pass. Do not expose port 9000 to a network.

## Clean up
```text
docker compose -p platform-authentik down -v --remove-orphans
```
removes the containers, the network and both volumes (the Authentik database and your `akadmin` are gone). `adb reverse --remove-all` undoes the emulator port forwards.

## Files and glossary
[GLOSSARY.md](GLOSSARY.md), [VERSIONS.md](VERSIONS.md), [CONTRACT-NOTES.md](CONTRACT-NOTES.md), [_BRIEF.md](_BRIEF.md), [_STATE.md](_STATE.md). Capstone rubric: [RUBRIC.md](../RUBRIC.md) (the "All capstones" and "Backend" sections apply to what you switch).

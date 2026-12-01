# Versions: Platform identity with Authentik

Sources read on **2026-12-01**. Nothing was installed or run to obtain these values.

| Item | Version or value | Source |
|------|------------------|--------|
| Authentik server image | `ghcr.io/goauthentik/server:2026.8.7` | https://docs.goauthentik.io/compose.yml (the file statically references the latest version at download time) |
| Database image | `docker.io/library/postgres:16-alpine` | the same file |
| Compose | Compose v2 (a `compose.yml` without a `version:` key) | https://docs.goauthentik.io/install-config/install/docker-compose/ |
| Authentik minimum host | 2 CPU cores, 2 GB RAM | the same page |
| Blueprint format | `version: 1`; schema of the tag https://raw.githubusercontent.com/goauthentik/authentik/version/2026.8.7/blueprints/schema.json (title "authentik 2026.8.7 Blueprint schema"; the `$schema` comment in the blueprint uses the hosted copy https://goauthentik.io/blueprints/schema.json, which has the same field names for every entry used here) | https://docs.goauthentik.io/customize/blueprints/v1/structure/ |
| Blueprint tags used | `!Find`, `!KeyOf`, `!Env`, `!If`, `!Condition`; `metaapplyblueprint`; entry `state: created`; entry `conditions` | https://docs.goauthentik.io/customize/blueprints/v1/tags/ , `.../v1/meta/` , https://github.com/goauthentik/authentik/blob/version/2026.8.7/authentik/blueprints/v1/common.py |
| Endpoints | `/application/o/authorize/`, `/token/`, `/userinfo/`, `/revoke/`, `/introspect/`, `/device/`; per slug `.../jwks/`, `.../end-session/`, `.../.well-known/openid-configuration` | https://docs.goauthentik.io/add-secure-apps/providers/oauth2/ |
| Health | `/-/health/live/` and `/-/health/ready/` answer HTTP 200 | https://docs.goauthentik.io/sys-mgmt/ops/monitoring/ |
| Machine-to-machine grant | `client_credentials` (and `password`, treated the same) with `username` and an app password | https://docs.goauthentik.io/add-secure-apps/providers/oauth2/machine_to_machine |
| Python for the scripts | 3.10 or newer, standard library only (the author machine of the platform runs used 3.15.2; not re-run) | platform TDD |
| Docker Engine, Compose (author runs of the platform) | 29.9.3, 5.7.0 (2026-11-23); not re-run for this capstone | platform TDD |
| Keycloak (the twin) | 26.8.2 | platform TDD |
| `angular-oauth2-oidc`, `oidc-client-ts`, `flutter_appauth`, AppAuth-Android | the versions pinned by the web-angular, web-react, mobile-flutter and mobile-kotlin capstones | each capstone's TDD |
| Caddy (example file only) | `docker.io/library/caddy:2` (a major-version tag, not pinned further) | https://caddyserver.com/docs/ |

Pinned versions must be identical in `.env.example`, `docker-compose.yml`, the lessons, the TDD and the Authentik 101 lesson (`2026.8.7`). When you upgrade, change all of them together and read the release notes first.

Source files of Authentik that behaviour in this capstone was read from, **at the tag `version/2026.8.7`** (https://github.com/goauthentik/authentik/tree/version/2026.8.7; raw files `https://raw.githubusercontent.com/goauthentik/authentik/version/2026.8.7/<path>`; read, not run): `authentik/providers/oauth2/id_token.py`, `models.py`, `utils.py`, `views/userinfo.py`, `views/authorize.py`, `views/end_session.py`, `views/token.py`, `views/token_revoke.py`, `views/provider.py`, `views/jwks.py`, `token/client_credentials.py`, `token/base.py`, `token/authorization_code.py`, `token/refresh_token.py`, `authentik/core/api/users.py`, `authentik/blueprints/v1/common.py`, `authentik/blueprints/v1/importer.py`, `authentik/lib/default.yml`, `blueprints/schema.json`, `blueprints/system/providers-oauth2.yaml`, `blueprints/default/flow-default-provider-*.yaml`, and the docs sources under `website/docs/` of the same tag. Only `authentik/policies/engine.py` (policy cache, R-9) was read earlier on `main`. The library behaviour of `strictDiscoveryDocumentValidation` was read in `angular-oauth2-oidc` (`projects/lib/src/oauth-service.ts`, `master`, 2026-12-01; the version pinned by the web-angular capstone was not compared).

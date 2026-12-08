---
title: "The Authentik guide: install it, configure it and connect your own project"
verified: not yet run
updated: 2026-12-01
---

# The Authentik guide: install it, configure it and connect your own project

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

This is a practical reference for anyone who found this repository and wants **Authentik for their own project**. It is not tied to the Tasks and Teams capstones. The guided, click-by-click walk-through for those capstones is the lesson [01. Authentik: zero to hero](101-zero-to-hero/phase-1-identity-with-authentik/01-authentik-zero-to-hero.md); this guide is the general reference around it and links back to it. It uses the **same pinned version, authentik 2026.8.7**, and the same conventions (pinned tag, `.env` with generated secrets, loopback-only port for practice).

How to read the labels: a sentence is a **fact** when it names the official page it comes from (all sources are listed at the end). A sentence that starts with **Opinion** is the author's view. **Not run** means nobody executed it: nothing in this guide was executed (repository policy). Messages marked **typical** are usual wording, not captured output.

## Contents

| Page | What it answers |
|---|---|
| This page | What Authentik is, Authentik or Keycloak, what you need, which public URL to pick, "I just want it running" |
| [01 Install](guide/01-install.md) | Docker Compose (annotated official file), WSL 2 and Podman, Kubernetes (Helm), other options and the bare-metal stance, upgrade, backup and restore, clean-up |
| [02 HTTPS and reverse proxy](guide/02-https-and-proxy.md) | Why HTTPS, Caddy (full), nginx and Traefik from the docs, forwarded headers, the `AUTHENTIK_` settings involved |
| [03 Blueprints](guide/03-blueprints.md) | Configuration as code, a complete blueprint (group, role mapping, public PKCE client, application, service client) |
| [04 Connect your project](guide/04-connect-your-project.md) | The generic recipe, `aud`, groups and roles, the PKCE exchange |
| [04a Clients](guide/04a-clients-spa-mobile-desktop.md) | Angular, React, mobile (flutter_appauth), desktop (loopback and PKCE) |
| [04b APIs and server apps](guide/04b-apis-and-server-apps.md) | FastAPI, ASP.NET Core, Go, Rust, Node and Express, server-rendered apps |
| [05 Beyond OIDC](guide/05-beyond-oidc.md) | SAML, LDAP, proxy and forward auth, SCIM, MFA, social login, self-service, e-mail, branding |
| [06 Operate and harden](guide/06-operate-and-harden.md) | Admin accounts, policies, lifetimes, rotation, audit, monitoring, sizing, production checklist |
| [07 Troubleshooting](guide/07-troubleshooting.md) | Symptom table: redirect URI, issuer, audience, CORS, clock, groups, `invalid_client`, proxy headers, worker, e-mail, lock-out |

## I just want it running

A throwaway instance on your own computer, in eight steps. Windows PowerShell and macOS/Linux commands are given side by side; run them one block at a time.

1. **Start Docker and check it.** Windows and macOS: open Docker Desktop and wait until it says the engine is running. In a terminal run `docker info`. Expected: a long listing that contains a `Server:` section. If it prints `Cannot connect to the Docker daemon` (typical), Docker is not running. Install Docker first: [What you need](#3-what-you-need).
2. **Free port 9000.** If you did the lesson's lab, stop it from the lesson's folder: `docker compose -p code101-authentik down -v` (both want port 9000).
3. **Make a folder and download the Compose file.** The file of the 2026.8 documentation site matches the pinned version; the default `compose.yml` of the main site names a newer release (2026.11.0 on 2026-12-08), which the pin in step 4 would override anyway.

   Windows PowerShell:
   ```powershell
   New-Item -ItemType Directory -Force "$HOME\authentik-guide" | Out-Null; Set-Location "$HOME\authentik-guide"
   curl.exe -fsSL https://version-2026-8.goauthentik.io/compose.yml -o compose.yml
   ```
   macOS and Linux:
   ```bash
   mkdir -p ~/authentik-guide && cd ~/authentik-guide
   curl -fsSL https://version-2026-8.goauthentik.io/compose.yml -o compose.yml
   ```
   Expected: no output. Check: the first line of `compose.yml` is `services:` (Windows `Get-Content compose.yml -TotalCount 1`, macOS and Linux `head -n 1 compose.yml`).
4. **Create `.env`** (two generated secrets, the pinned version, loopback-only ports). Run this block once; a second run adds duplicate keys (then delete `.env` and repeat).

   Windows PowerShell:
   ```powershell
   function New-HexSecret([int]$Bytes) { $b = New-Object byte[] $Bytes; $g = [Security.Cryptography.RandomNumberGenerator]::Create(); $g.GetBytes($b); $g.Dispose(); ($b | ForEach-Object { $_.ToString("x2") }) -join "" }
   Add-Content -Path .env -Value "PG_PASS=$(New-HexSecret 36)" -Encoding ascii
   Add-Content -Path .env -Value "AUTHENTIK_SECRET_KEY=$(New-HexSecret 60)" -Encoding ascii
   Add-Content -Path .env -Value "AUTHENTIK_TAG=2026.8.7", "COMPOSE_PORT_HTTP=127.0.0.1:9000", "COMPOSE_PORT_HTTPS=127.0.0.1:9443" -Encoding ascii
   ```
   macOS and Linux:
   ```bash
   echo "PG_PASS=$(openssl rand -base64 36 | tr -d '\n')" >> .env
   echo "AUTHENTIK_SECRET_KEY=$(openssl rand -base64 60 | tr -d '\n')" >> .env
   printf '%s\n' "AUTHENTIK_TAG=2026.8.7" "COMPOSE_PORT_HTTP=127.0.0.1:9000" "COMPOSE_PORT_HTTPS=127.0.0.1:9443" >> .env
   chmod 600 .env
   ```
   Expected: no output. Check without printing the secrets: Windows `Select-String -Path .env -Pattern '^[A-Z_]+=' | ForEach-Object { $_.Line.Split('=')[0] }`, macOS and Linux `cut -d= -f1 .env`. You see the five key names `PG_PASS`, `AUTHENTIK_SECRET_KEY`, `AUTHENTIK_TAG`, `COMPOSE_PORT_HTTP`, `COMPOSE_PORT_HTTPS`.
5. **Download the images and start the three containers** (several hundred megabytes; the first start can take several minutes):
   ```text
   docker compose pull
   docker compose up -d
   ```
   Expected at the end: lines such as `Container authentik-guide-postgresql-1  Healthy`, `Container authentik-guide-server-1  Started`, `Container authentik-guide-worker-1  Started` (typical; spacing differs).
6. **Wait until it is ready.** Run until it prints `200` (repeat after a minute if you get a connection error): Windows `(Invoke-WebRequest -UseBasicParsing http://localhost:9000/-/health/ready/).StatusCode`, macOS and Linux `curl -s -o /dev/null -w "%{http_code}\n" http://localhost:9000/-/health/ready/`.
7. **First sign-in.** Open `http://localhost:9000/if/flow/initial-setup/` in your browser (Windows `Start-Process "http://localhost:9000/if/flow/initial-setup/"`). **The final slash matters**: without it you get `Not Found`. Type an e-mail address and a strong password for the administrator `akadmin`, submit, then click **Admin interface** at the top right. Expected: the address becomes `http://localhost:9000/if/admin/`.
8. **Remove everything when you are done** (in the same folder; `-v` deletes the database): `docker compose down -v --remove-orphans`. Then delete the folder `authentik-guide`.

What the commands do, in one breath: they download the Compose file, write two generated secrets and a pinned version into `.env`, publish the web port only on your own computer (`127.0.0.1:` in front of the port number: this relies on the Compose syntax `${COMPOSE_PORT_HTTP:-9000}:9000`), start three containers and open the first-run page. Details and explanations: [01 Install](guide/01-install.md). Next: add your application in the admin interface ([04, section 1a](guide/04-connect-your-project.md)).

## 1. What Authentik is

Authentik is an open-source **identity provider (IdP)**: a program that signs people in and tells your applications who they are. It can act as an OpenID Provider for your OIDC applications and as a relying party towards other identity systems through "sources" (OAuth, SAML, LDAP and others). Its sign-in journeys are **flows** made of **stages**; access rules are **policies**; an **application** is paired with one **provider** (the protocol: OAuth2/OIDC, SAML, LDAP, proxy, SCIM, RADIUS and others). Terms are in [GLOSSARY.md](GLOSSARY.md).

Its parts (official architecture page): a **server** (the core, which answers browsers and apps, plus an **embedded outpost**), a **worker** (background tasks such as e-mail, notifications, blueprints and synchronisation) and **PostgreSQL** (all configuration and data except uploaded files). Optional **outposts** serve the proxy, LDAP, RADIUS and RAC providers. The current Compose file has no Redis service.

**Diagram 1: the Authentik architecture.** Open [diagrams/guide-01-architecture.drawio](diagrams/guide-01-architecture.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net). How to read it:
- Users reach Authentik through a **reverse proxy** (Caddy, nginx or Traefik) that terminates HTTPS and forwards plain HTTP to the **authentik server** on port 9000. The server holds the core and an embedded outpost.
- The server and the **worker** (e-mail, blueprints, synchronisation, notifications) both use **PostgreSQL**; the server also writes uploads to `/data`. The worker sends mail over SMTP.
- **Outposts** (optional) connect to the server over its API and a websocket; they serve apps without OIDC support (forward auth) and LDAP clients.
- Your own web, mobile and desktop clients run the authorization-code flow with PKCE against Authentik, then call your API with a bearer token. The API fetches the public signing keys (JWKS) from Authentik once (dashed arrow) and verifies every token itself.
- Colours: blue authentik processes, green storage, yellow proxies, dashed boxes outside systems and your own apps.

## 2. Authentik or Keycloak?

Both are identity providers and both speak OpenID Connect, so a well-written client or API works with either: only the issuer, the key address, the audience and the claim mapping change (the lesson's step 15 shows this for the Tasks and Teams backends). Keycloak is what the repository's platform capstone uses. The table lists only what the official sources say; where I found nothing, the cell says so.

| Question | Authentik | Keycloak |
|---|---|---|
| Resource use | The Docker Compose page asks for "at least 2 CPU cores and 2 GB of RAM" for a test or small-scale production host; three containers (server, worker, PostgreSQL). | The sizing guide gives a figure for one production pod with caches of realm data and 10,000 sessions: 1250 MB RAM, plus CPU per login rate. The two statements measure different things (a minimum host versus a sized HA pod). **No like-for-like comparison exists here: measure your own workload.** |
| UI and flows model | Everything is a **flow** of **stages** with **policies** and **bindings**; sign-in, enrolment, recovery and the provider authorization step are editable flows. Applications get access through bindings of groups, users or policies. | Realms, clients and roles (what the capstone chapter uses); its Server Administration guide also describes **authentication flows** built from authenticators, which I did not compare in detail. Fine-grained **authorization services** are a documented feature on its home page; I found nothing equivalent in the Authentik pages I read. |
| Configuration as code | **Blueprints**: YAML, applied atomically, from files, an OCI registry or the database; `ak export_blueprint` exports most objects. | **Realm export and import** as JSON. Its docs say the export "has limitations to be used as a backup and restore mechanism" and that exports do not include events, persisted sessions or revoked tokens. |
| Protocols | OAuth 2.0 and OIDC (authorization code, client credentials, device code, token exchange, refresh; implicit and hybrid are legacy); SAML provider; LDAP provider (outpost); RADIUS (outpost); proxy provider with forward auth (outpost); SCIM provider (outbound provisioning) and SCIM source; RAC. | OpenID Connect, OAuth 2.0 and SAML 2.0; LDAP and Active Directory as **user federation** (a source of users); identity brokering to OIDC and SAML identity providers and social login. I found no LDAP server and no proxy or forward-auth feature in the pages I read; check its current docs. |
| Licence and paid features | Mostly MIT; the folder `authentik/enterprise/` has its own licence; the website docs are CC BY-SA 4.0 (repository `LICENSE`). **Enterprise** is a paid add-on installed by licence key on the same images: for example Google Workspace and Entra ID sync, WS-Federation provider, client-certificate authentication, enhanced audit logging, CSV exports. Check the Enterprise page before relying on a feature. | Apache-2.0 (repository metadata on GitHub). I did not read about a paid edition; check its site. |
| Maturity | GitHub repository created 2019-12-30. | GitHub repository created 2013-07-02. A repository date is not a release history: **Opinion:** Keycloak has the longer track record; Authentik is younger but actively released. |
| Community | Documentation, an integrations site with guides for many apps, GitHub and Discord (repository README). | Documentation, a user mailing list and the `#keycloak` channel on CNCF Slack (repository README). I counted nothing and make no claim about size. |
| Upgrade cadence | Release notes exist for 2026.2, 2026.5 and 2026.8 plus patch releases. Upgrades must follow the sequence of major releases, never skip one, and **downgrading is not supported**. | Its upgrading guide has you review the migration changes per version, then upgrade the server, adapters and client libraries. I did not read a cadence statement. |
| Day-1 effort | Lesson 01 walks through a first working setup in about 150 minutes (an estimate by the lesson, not measured). | The platform capstone imports a realm file at start. |

**Opinion:** choose Authentik when you want to shape the login journeys yourself, need one tool for OIDC, SAML, LDAP and protecting apps that have no OIDC support, and like YAML blueprints. Choose Keycloak when you want the longest track record, its authorization services, or your team already runs it. Either is fine for "OIDC for my own apps". Neither is secure by itself; the configuration is what matters.

## 3. What you need

| Tool | Version | Why | Install | Check and expected output |
|---|---|---|---|---|
| Docker Desktop (Windows, macOS) or Docker Engine with the Compose plugin (Linux), Compose **v2 or newer** (or Podman, see [01, B](guide/01-install.md)) | Docker 29.9.3 and Compose v5.7.0 were used by the repository; any Compose v2+ works | Runs server, worker and PostgreSQL | Windows `winget install -e --id Docker.DockerDesktop`; macOS `brew install --cask docker-desktop`; Linux https://docs.docker.com/engine/install/ . Download: https://www.docker.com/products/docker-desktop/ | `docker --version` prints `Docker version ...`; `docker compose version` prints `Docker Compose version v2...` or newer; `docker info` shows a `Server:` section |
| `curl` | any | Downloads the Compose file, checks readiness | Windows 10 and 11 include `curl.exe`; macOS includes `curl`; Linux `sudo apt install curl` | `curl --version` (Windows `curl.exe --version`) |
| `openssl` (macOS, Linux) | any | Generates the two secrets (Windows uses .NET) | macOS includes it; Linux `sudo apt install openssl` | `openssl version` |
| A browser and a terminal | any current browser; Windows PowerShell 5.1 or newer | The admin interface; the commands | already installed | |

Hardware, software and network, from the official pages:
- **Hardware:** a host with at least 2 CPU cores and 2 GB of RAM for the Docker Compose installation, described there as "for test setups and small-scale production setups". For larger setups the docs point to Kubernetes. I found no further sizing numbers in the official pages; measure with `docker stats`.
- **Software:** PostgreSQL 14 to 18 is supported (the Compose file uses `postgres:16-alpine`).
- **Ports:** 9000 (HTTP) and 9443 (HTTPS) inside the container; the Compose file publishes both unless you change them (the quick start binds them to `127.0.0.1`). Check that 9000 is free: Windows `Get-NetTCPConnection -LocalPort 9000 -State Listen -ErrorAction SilentlyContinue` prints nothing; macOS and Linux `lsof -i :9000` prints nothing. To use another host port set `COMPOSE_PORT_HTTP` in `.env`. Metrics use 9300 (internal).
- **For production:** a DNS name, a TLS certificate (or a proxy that obtains one), an SMTP server if you want e-mail, and a place for backups.
- **UTC:** all internal operations use UTC. The docs warn: do not mount `/etc/timezone` or `/etc/localtime` into the containers.

## 4. Decide the public URL first

Authentik writes the address you use into things other systems remember: the **issuer** of every token, the **discovery** and **JWKS** addresses, SAML metadata addresses, cookies. Changing the host name later breaks every client and API that has the old value. Decide these before the first real user:

| Decision | Why it must be stable |
|---|---|
| Host name, for example `sso.example.com` | The issuer is `https://sso.example.com/application/o/<slug>/` in the default issuer mode. APIs compare it character for character. |
| Scheme | `http` versus `https` is part of the issuer. Use HTTPS from the start for anything real ([02](guide/02-https-and-proxy.md)). |
| Application slug | The slug is part of the issuer and of the endpoint addresses; reserved slugs: `authorize`, `token`, `device`, `userinfo`, `introspect`, `revoke`. |
| Path prefix | Serving under a sub path needs `AUTHENTIK_WEB__PATH` (leading and trailing slash). Avoid it unless you must. |
| Cookie domain | `AUTHENTIK_COOKIE_DOMAIN` defaults to the domain you access authentik under. |

For local practice use `http://localhost:9000` and always the same spelling: `localhost` and `127.0.0.1` are different issuers (the lesson makes this its first common mistake).

## Which page do I need?

| I want to | Go to |
|---|---|
| Try it on my laptop in ten minutes | The quick start above |
| Run it for real on one server | [01 Install](guide/01-install.md), then [02](guide/02-https-and-proxy.md) and [06](guide/06-operate-and-harden.md) |
| Run it on Kubernetes | [01 Install, section C](guide/01-install.md) |
| Keep the configuration in Git | [03 Blueprints](guide/03-blueprints.md) |
| Log users in to my Angular, React, mobile or desktop app | [04](guide/04-connect-your-project.md) and [04a](guide/04a-clients-spa-mobile-desktop.md) |
| Protect my API | [04](guide/04-connect-your-project.md) and [04b](guide/04b-apis-and-server-apps.md) |
| Protect an app that has no OIDC support | [05 Beyond OIDC](guide/05-beyond-oidc.md) |
| Fix an error | [07 Troubleshooting](guide/07-troubleshooting.md) |

## Practise it

1. **The guided lesson** (about 150 minutes): [01. Authentik: zero to hero](101-zero-to-hero/phase-1-identity-with-authentik/01-authentik-zero-to-hero.md): groups, scope mappings, a public PKCE provider and a check script for the Tasks and Teams capstones.
2. **The Keycloak equivalents:** [capstones/platform/tutorials/phase-3-identity](../../capstones/platform/tutorials/phase-3-identity/03-keycloak-identity.md) and the [OAuth 2, OIDC and PKCE cheat sheet](../../docs/cheatsheets/oauth2-oidc-pkce.md).
3. **The learning path:** [docs/paths/identity.md](../../docs/paths/identity.md).
4. **Setup and problems with your machine:** [docs/SETUP.md](../../docs/SETUP.md) and [docs/TROUBLESHOOTING.md](../../docs/TROUBLESHOOTING.md).

## Version and sources

Version: **authentik 2026.8.7** (the `AUTHENTIK_TAG` default of https://version-2026-8.goauthentik.io/compose.yml, the file of the 2026.8 documentation; the main-site file https://docs.goauthentik.io/compose.yml names 2026.11.0 since the 2026.11 release; the Helm chart `charts/authentik` at its tag `authentik-2026.8.7`), PostgreSQL `16-alpine` as in the official file. Read on **2026-12-01**, UI labels re-checked in the 2026.8.7 source on 2026-12-08. Newer releases exist; labels in the admin interface can differ a little between versions. Where a documentation page disagrees with another, this guide says so.

Behaviour that this guide states "from the source" was read in the authentik repository at the tag `version/2026.8.7` (https://github.com/goauthentik/authentik/tree/version/2026.8.7): `authentik/providers/oauth2/` (`id_token.py`, `models.py`, `views/`, `token/`, `utils.py`), `authentik/lib/default.yml`, `blueprints/` and `website/docs/` of the same tag, plus the Helm chart https://github.com/goauthentik/helm/tree/authentik-2026.8.7/charts/authentik and the library sources named on the pages that use them. Each page says which behaviour is documented and which is read from the source.

Tier-1 sources (official documentation and specifications):

- authentik: [Docker Compose](https://docs.goauthentik.io/install-config/install/docker-compose/), [compose.yml](https://docs.goauthentik.io/compose.yml), [Kubernetes](https://docs.goauthentik.io/install-config/install/kubernetes/), [AWS](https://docs.goauthentik.io/install-config/install/aws/), [Configuration](https://docs.goauthentik.io/install-config/configuration/), [Reverse proxy](https://docs.goauthentik.io/install-config/reverse-proxy/), [Email](https://docs.goauthentik.io/install-config/email/), [Automated install](https://docs.goauthentik.io/install-config/automated-install/), [First steps](https://docs.goauthentik.io/install-config/first-steps/), [Upgrade](https://docs.goauthentik.io/install-config/upgrade/), [High availability](https://docs.goauthentik.io/install-config/high-availability/), [Backup and restore](https://docs.goauthentik.io/sys-mgmt/ops/backup-restore/), [Monitoring](https://docs.goauthentik.io/sys-mgmt/ops/monitoring/), [Architecture](https://docs.goauthentik.io/core/architecture/), [Hardening](https://docs.goauthentik.io/security/security-hardening/), [Troubleshooting login](https://docs.goauthentik.io/troubleshooting/login/), [CSRF](https://docs.goauthentik.io/troubleshooting/csrf/), [e-mail](https://docs.goauthentik.io/troubleshooting/emails/), [Releases](https://docs.goauthentik.io/releases/), [Enterprise](https://docs.goauthentik.io/enterprise/enterprise-features/).
- authentik providers and objects: [Providers](https://docs.goauthentik.io/add-secure-apps/providers/), [OAuth 2.0 provider](https://docs.goauthentik.io/add-secure-apps/providers/oauth2/), [machine to machine](https://docs.goauthentik.io/add-secure-apps/providers/oauth2/machine_to_machine/), [logout](https://docs.goauthentik.io/add-secure-apps/providers/oauth2/frontchannel_and_backchannel_logout/), [property mappings](https://docs.goauthentik.io/add-secure-apps/providers/property-mappings/), [expressions](https://docs.goauthentik.io/add-secure-apps/providers/property-mappings/expression/), [SAML](https://docs.goauthentik.io/add-secure-apps/providers/saml/), [LDAP](https://docs.goauthentik.io/add-secure-apps/providers/ldap/), [proxy](https://docs.goauthentik.io/add-secure-apps/providers/proxy/), [forward auth](https://docs.goauthentik.io/add-secure-apps/providers/proxy/forward_auth/), [Caddy forward auth](https://docs.goauthentik.io/add-secure-apps/providers/proxy/server_caddy/), [SCIM](https://docs.goauthentik.io/add-secure-apps/providers/scim/), [outposts](https://docs.goauthentik.io/add-secure-apps/outposts/), [manual outpost deployment with Docker Compose](https://docs.goauthentik.io/add-secure-apps/outposts/manual-deploy-docker-compose/), [applications](https://docs.goauthentik.io/add-secure-apps/applications/manage_apps/), [authenticator validation stage](https://docs.goauthentik.io/add-secure-apps/flows-stages/stages/authenticator_validate/), [sources](https://docs.goauthentik.io/users-sources/sources/), [service accounts](https://docs.goauthentik.io/users-sources/user/account-types/service-accounts/), [branding](https://docs.goauthentik.io/customize/branding/), [events](https://docs.goauthentik.io/sys-mgmt/events/), [log forwarding](https://docs.goauthentik.io/sys-mgmt/events/log-forwarding/), [certificates](https://docs.goauthentik.io/sys-mgmt/certificates/).
- authentik blueprints: [overview](https://docs.goauthentik.io/customize/blueprints/), [file structure](https://docs.goauthentik.io/customize/blueprints/v1/structure/), [tags](https://docs.goauthentik.io/customize/blueprints/v1/tags/), [working with blueprints](https://docs.goauthentik.io/customize/blueprints/working_with_blueprints/), [export](https://docs.goauthentik.io/customize/blueprints/export/), the blueprint schema https://goauthentik.io/blueprints/schema.json and the bundled blueprints in the repository (`blueprints/system/providers-oauth2.yaml`, `blueprints/default/`). Helm chart: `values.yaml` in https://github.com/goauthentik/helm.
- Standards: [RFC 6749](https://www.rfc-editor.org/rfc/rfc6749), [RFC 7636](https://www.rfc-editor.org/rfc/rfc7636), [RFC 8252](https://www.rfc-editor.org/rfc/rfc8252), [RFC 9068](https://www.rfc-editor.org/rfc/rfc9068), [RFC 9700](https://www.rfc-editor.org/rfc/rfc9700), [OpenID Connect Core 1.0](https://openid.net/specs/openid-connect-core-1_0.html), [OpenID Connect Discovery 1.0](https://openid.net/specs/openid-connect-discovery-1_0.html).
- Libraries and tools: [angular-oauth2-oidc](https://github.com/manfredsteyer/angular-oauth2-oidc), [oidc-client-ts](https://github.com/authts/oidc-client-ts), [react-oidc-context](https://github.com/authts/react-oidc-context), [PyJWT](https://pyjwt.readthedocs.io/), [ASP.NET Core JWT bearer](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/configure-jwt-bearer-authentication), [go-oidc](https://github.com/coreos/go-oidc), [jsonwebtoken](https://github.com/Keats/jsonwebtoken), [openid-client](https://github.com/panva/openid-client), [AppAuth-Android](https://github.com/openid/AppAuth-Android), [flutter_appauth](https://github.com/MaikuB/flutter_appauth), [Caddy reverse_proxy](https://caddyserver.com/docs/caddyfile/directives/reverse_proxy) and [automatic HTTPS](https://caddyserver.com/docs/automatic-https), [Docker Desktop WSL 2](https://docs.docker.com/desktop/features/wsl/), [podman compose](https://docs.podman.io/en/latest/markdown/podman-compose.1.html).
- Keycloak (for the comparison only): [home page](https://www.keycloak.org/), [CPU and memory sizing](https://www.keycloak.org/high-availability/multi-cluster/concepts-memory-and-cpu-sizing), [import and export](https://www.keycloak.org/server/importExport), [upgrading](https://www.keycloak.org/docs/latest/upgrading/index.html), [repository](https://github.com/keycloak/keycloak).

**Not confirmed, so not claimed:** an official bare-metal (non-container) production install stance (there is no such page at the tag, see [01](guide/01-install.md)), authentik-specific Podman instructions, a rule for the overlap of old and new signing keys (the source publishes only the one key of the provider, see [06](guide/06-operate-and-harden.md)), and any measured speed or memory comparison with Keycloak.

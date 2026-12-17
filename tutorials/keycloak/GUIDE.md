---
title: "The Keycloak guide: install it, configure it and connect your own project"
verified: not yet run
updated: 2026-12-11
---

# The Keycloak guide: install it, configure it and connect your own project

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

This is a practical reference for anyone who found this repository and wants **Keycloak for their own project**. It is the Keycloak counterpart of the [Authentik guide](../authentik/GUIDE.md) and is not tied to the Tasks and Teams capstones. The guided, click-by-click walk-through is the lesson [01. Keycloak: zero to hero](101-zero-to-hero/phase-1-identity-with-keycloak/01-keycloak-zero-to-hero.md); this guide is the general reference around it and links back to it. It uses the **same pinned version, Keycloak 26.8.2**, as the repository's root `compose.yaml` and the platform capstone, and the same conventions (pinned tag, secrets generated into `.env`, loopback-only ports for practice).

How to read the labels: a sentence is a **fact** when it names the official page it comes from (all sources are listed at the end). A sentence that starts with **Opinion** is the author's view. **Not run** means nobody executed it: nothing in this guide was executed (repository policy). Messages marked **typical** are usual wording, not captured output.

## Contents

| Page | What it answers |
|---|---|
| This page | What Keycloak is, Keycloak or Authentik, what you need, which public URL to pick, "I just want it running" |
| [01 Install](guide/01-install.md) | Docker Compose (a dev lab and a production-mode stack with PostgreSQL and `start --optimized`), WSL 2 and Podman, the standalone zip, Kubernetes (Operator), the bootstrap admin, upgrade, backup and restore, clean-up |
| [02 HTTPS and reverse proxy](guide/02-https-and-proxy.md) | The hostname options, TLS termination at Caddy, nginx, Traefik and Cloudflare, TLS inside Keycloak, the health and management ports, the issuer-must-match rule |
| [03 Realm as code](guide/03-realm-as-code.md) | Realm import and export, `kcadm.sh`, Terraform, the Operator realm import, GitOps notes and pitfalls |
| [04 Connect your project](guide/04-connect-your-project.md) | The generic recipe, `aud`, roles and groups, the PKCE exchange |
| [04a Clients](guide/04a-clients-spa-mobile-desktop.md) | Angular, React, mobile and desktop apps |
| [04b APIs and server apps](guide/04b-apis-and-server-apps.md) | Validating tokens in backends and server-rendered apps |
| [05 Beyond OIDC](guide/05-beyond-oidc.md) | SAML, LDAP and Active Directory federation, identity brokering and social login, MFA and more |
| [06 Operate and harden](guide/06-operate-and-harden.md) | Admin accounts, sessions and lifetimes, keys, events, monitoring, sizing, production checklist |
| [07 Troubleshooting](guide/07-troubleshooting.md) | Symptom table: redirect URI, issuer, audience, CORS, hostname, proxy headers, lock-out |

## I just want it running

A throwaway instance on your own computer, in eight steps. The commands are the same in Windows PowerShell and in macOS or Linux terminals unless two blocks are shown. Run them one block at a time. This is the official "Docker" getting-started command with two additions (the health endpoint and its port, and a fixed container name); the whole thing lives in the container and disappears with it.

1. **Start Docker and check it.** Windows and macOS: open Docker Desktop and wait until it says the engine is running. In a terminal run `docker info`. Expected: a long listing that contains a `Server:` section. If it prints `Cannot connect to the Docker daemon` (typical), Docker is not running. Install Docker first: [What you need](#3-what-you-need).
2. **Free the ports 8080 and 9000.** The Docker 101 labs of this repository also use 8080 and 8081, and the root `compose.yaml` publishes Keycloak on 8180, so stop those first. Check: Windows `Get-NetTCPConnection -LocalPort 8080,9000 -State Listen -ErrorAction SilentlyContinue` prints nothing; macOS and Linux `lsof -i :8080 -i :9000` prints nothing.
3. **Run Keycloak** (one line; the first run downloads the image, a few hundred megabytes, so it takes minutes):
   ```text
   docker run --name keycloak-guide -d -p 127.0.0.1:8080:8080 -p 127.0.0.1:9000:9000 -e KC_BOOTSTRAP_ADMIN_USERNAME=admin -e KC_BOOTSTRAP_ADMIN_PASSWORD=admin -e KC_HEALTH_ENABLED=true quay.io/keycloak/keycloak:26.8.2 start-dev
   ```
   Expected: a long container ID (64 hexadecimal characters). `-d` keeps it in the background, `127.0.0.1:` in front of each port publishes it only on your own computer, `start-dev` is development mode (plain HTTP, built-in file database, no hostname rules). The password `admin` is the one the official page uses: it is acceptable only because the instance is a throwaway on loopback. Never reuse it.
4. **Wait until it is ready.** Run until it prints `200` (a connection error in the first half minute is normal): Windows `(Invoke-WebRequest -UseBasicParsing http://localhost:9000/health/ready).StatusCode`, macOS and Linux `curl -s -o /dev/null -w "%{http_code}\n" http://localhost:9000/health/ready`. You can also read `docker logs keycloak-guide` for a line such as `Keycloak 26.8.2 on JVM (powered by Quarkus ...) started in ...` (typical wording).
5. **Sign in.** Open `http://localhost:8080/admin` (Windows `Start-Process "http://localhost:8080/admin"`) and sign in as `admin` with `admin`. The admin console shows a warning that this is a **temporary** admin account: that is intended (see [01, section E](guide/01-install.md#e-the-bootstrap-admin-make-it-permanent-and-remove-the-temporary-one)).
6. **Create a realm.** Click **Manage realms**, then **Create realm**, enter `myrealm`, click **Create** (the official getting-started steps).
7. **Look at the discovery document** (the address every client library starts from): open `http://localhost:8080/realms/myrealm/.well-known/openid-configuration`. Expected: JSON whose `issuer` is `http://localhost:8080/realms/myrealm`. That string is the value a backend compares with the `iss` claim.
8. **Remove everything when you are done:** `docker rm -f keycloak-guide`. Then, only if no other project uses it, `docker image rm quay.io/keycloak/keycloak:26.8.2`.

What the commands do, in one breath: they start the official image in development mode with a temporary admin account created from two environment variables, publish the web port and the management port only on your own computer, and let you create realms. Details and the production-mode version: [01 Install](guide/01-install.md). Next: add your application as a client ([04](guide/04-connect-your-project.md)).

## 1. What Keycloak is

Keycloak is an open-source **identity and access management** server: a program that signs people in and tells your applications who they are. Its home page lists single sign-on and single sign-out, identity brokering and social login, user federation (LDAP and Active Directory), the admin console, the account console, OpenID Connect, OAuth 2.0 and SAML 2.0, authorization services, clustering and themes. The words you need first:

- **Realm:** an isolated space with its own users, credentials, roles, groups and clients. The server starts with one realm, `master`, which the official getting-started page says to use only for managing Keycloak, not for your applications. Create one realm for your project.
- **Client:** an application that uses Keycloak to sign users in (a single-page app, a mobile app) or that calls Keycloak itself (a backend with a service account).
- **Role and group:** role is a permission name (realm roles, or roles of one client); a group collects users and can carry roles.
- **Client scope:** a reusable bundle of token claims and protocol mappers that clients can have as default or optional.
- **Admin console** (`/admin`) and **account console** (`/realms/<realm>/account`): where administrators and users manage their parts.

Its parts (official configuration and container guides): one **Keycloak server** process (Java, built on Quarkus) that answers browsers, apps and the Admin REST API on one HTTP(S) port (8443, or 8080 when HTTP is enabled) and exposes health and metrics on a separate **management port 9000**; a **relational database** (PostgreSQL, MariaDB, MySQL, SQL Server or Oracle; the built-in `dev-file` database is for development only); and, for more than one node, a distributed cache (Infinispan) described in the high-availability guides. There is no separate worker process and no Redis.

**Diagram 1: the Keycloak architecture.** Open [diagrams/guide-01-architecture.drawio](diagrams/guide-01-architecture.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net). How to read it:
- Users and your clients reach Keycloak through a **reverse proxy** (Caddy, nginx, Traefik or Cloudflare) that terminates HTTPS and forwards plain HTTP, with forwarded headers, to the Keycloak server on port 8080. Realm administrators use a separate admin host, restricted at the proxy.
- The server keeps realms, clients, users and credentials in **PostgreSQL**. Realm JSON files in `data/import` are read once at start when you pass `--import-realm`. The server sends mail over SMTP and can federate to LDAP or Active Directory or broker to other identity providers.
- Your own web, mobile and desktop clients run the authorization-code flow with PKCE against Keycloak through the proxy, then call your API with a bearer token. The API fetches the public signing keys (JWKS) from Keycloak once (dashed arrow, a backchannel call that may use an internal address) and verifies every token itself.
- Monitoring and orchestrators call the management port 9000 directly. It is never proxied.
- Colours: blue Keycloak process, green storage and your API, yellow proxy, dashed outside systems and your own apps.

## 2. Keycloak or Authentik?

Both are identity providers and both speak OpenID Connect, so a well-written client or API works with either: only the issuer, the key address, the audience and the claim mapping change. The repository's platform capstone uses Keycloak; the [Authentik guide](../authentik/GUIDE.md) is the same kind of reference for the other product and has the matching table from its side. The table lists only what the official sources say; where I found nothing, the cell says so. Facts about Authentik come from that guide (read 2026-12-01).

| Question | Keycloak | Authentik |
|---|---|---|
| Resource use | The container guide says to **always set a memory limit** (the heap is 70 % of the container memory, 50 % initial), calls 750 MB the least and **2 GB recommended for smaller production deployments**; the Operator defaults to a 1700 MiB request and a 2 GiB limit. | Its Docker Compose page asks for "at least 2 CPU cores and 2 GB of RAM" for a test or small-scale production host; three containers (server, worker, PostgreSQL). **The statements measure different things; no like-for-like comparison exists here. Measure your own workload.** |
| UI and model | Realms, clients, client scopes, roles and groups; **authentication flows** built from authenticators; **authorization services** for fine-grained permissions (home page). | Everything is a **flow** of **stages** with **policies** and **bindings**; applications get access through bindings. |
| Configuration as code | **Realm export and import** as JSON, `kcadm.sh`, a Terraform provider (`keycloak/keycloak`), and the Operator's `KeycloakRealmImport`. The docs say the import and export "has limitations to be used as a backup and restore mechanism"; imports at start are skipped when the realm exists ([03](guide/03-realm-as-code.md)). | **Blueprints**: YAML, applied atomically, re-applied on change, with `ak export_blueprint`. |
| Protocols | OpenID Connect, OAuth 2.0 and SAML 2.0; LDAP and Active Directory as **user federation** (a source of users); identity brokering to OIDC and SAML identity providers and social login. I found no LDAP server, RADIUS or forward-auth proxy feature in the pages I read. | OAuth 2.0 and OIDC, SAML provider, LDAP provider (outpost), RADIUS (outpost), proxy provider with forward auth (outpost), SCIM, RAC. |
| Where it runs | The supported-configurations page lists bare metal and virtual machines, Docker and Podman, and Kubernetes (OpenShift 4.18 to 4.21 officially; other distributions best effort), with OpenJDK 17, 21 or 25 for the zip. | Containers (Compose, Kubernetes with Helm, AWS template); no bare-metal install page at its 2026.8.7 tag. |
| Kubernetes tooling | The **Keycloak Operator** (custom resources `Keycloak`, `KeycloakRealmImport`, client resources). | A Helm chart. |
| Licence | Apache-2.0 (repository metadata read for the Authentik guide on 2026-12-01; confirm in the repository's `LICENSE`). I did not read about a paid edition. | Mostly MIT; `authentik/enterprise/` has its own licence and **Enterprise** is a paid add-on. |
| Maturity | GitHub repository created 2013-07-02. A repository date is not a release history: **Opinion:** Keycloak has the longer track record. | GitHub repository created 2019-12-30; younger and actively released. |
| Upgrades | The upgrading guide has you review the migration changes of each version, then upgrade the server, adapters and client libraries. Patch releases can carry breaking security fixes: **26.8.2** adds an audience check to the Admin REST API ([01, section F](guide/01-install.md#f-upgrade)). Downgrades are not possible after a database migration (Operator guide); restore a backup instead. | Upgrades follow the sequence of major releases and **downgrading is not supported**. |
| Day-1 effort | One container starts in development mode; a production start needs a hostname, TLS or an edge proxy, and a database ([01](guide/01-install.md)). | The lesson walks a first working setup in about 150 minutes (an estimate by that lesson). |

**Opinion:** choose Keycloak when you want the longest track record, its authorization services, a documented bare-metal path or an Operator for Kubernetes, or your team already runs it. Choose Authentik when you want to shape the login journeys yourself, need one tool for OIDC, SAML, LDAP and protecting apps that have no OIDC support, and like YAML blueprints. Either is fine for "OIDC for my own apps". Neither is secure by itself; the configuration is what matters.

## 3. What you need

| Tool | Version | Why | Install | Check and expected output |
|---|---|---|---|---|
| Docker Desktop (Windows, macOS) or Docker Engine with the Compose plugin (Linux), Compose **v2 or newer** (or Podman, see [01, B](guide/01-install.md#b-docker-on-wsl-2-and-podman)) | Docker 29.9.3 and Compose v5.7.0 were used by the repository; any Compose v2+ works | Runs Keycloak, PostgreSQL and the proxy | Windows `winget install -e --id Docker.DockerDesktop`; macOS `brew install --cask docker-desktop`; Linux https://docs.docker.com/engine/install/ . Download: https://www.docker.com/products/docker-desktop/ | `docker --version` prints `Docker version ...`; `docker compose version` prints `Docker Compose version v2...` or newer; `docker info` shows a `Server:` section |
| `curl` | any | Checks readiness and discovery | Windows 10 and 11 include `curl.exe`; macOS includes `curl`; Linux `sudo apt install curl` | `curl --version` (Windows `curl.exe --version`) |
| `openssl` (macOS, Linux) | any | Generates the secrets (Windows uses .NET) | macOS includes it; Linux `sudo apt install openssl` | `openssl version` |
| A browser and a terminal | any current browser; Windows PowerShell 5.1 or newer | The admin console; the commands | already installed | |
| OpenJDK 25 (only for the standalone zip) | 17, 21 or 25 are supported; the getting-started page names 25 | Runs `kc.sh` without a container | https://openjdk.org/ | `java -version` |
| `kubectl` (only for Kubernetes) | a client matching your cluster | Installs the Operator and the custom resources | https://kubernetes.io/docs/tasks/tools/ | `kubectl version --client` |

Hardware, software and network, from the official pages:
- **Memory:** the container guide recommends a memory limit and 2 GB for smaller production deployments; the Operator's default limit is 2 GiB. The sizing guides give more; measure with `docker stats`.
- **Database:** PostgreSQL 14 to 18 is supported (the production stack in [01](guide/01-install.md) uses `postgres:17-alpine`, as the root `compose.yaml` does). The `dev-file` database is for development only.
- **Ports:** 8080 (HTTP, only when enabled), 8443 (HTTPS) and 9000 (management: health and metrics) inside the container. A reverse proxy needs only 8080 or 8443; **port 9000 must not be proxied** (reverse-proxy guide). Check that 8080 and 9000 are free (quick start, step 2).
- **For production:** a DNS name, a TLS certificate (or a proxy that obtains one), a PostgreSQL database with backups, SMTP if you want e-mail, and a place to keep the secrets.

## 4. Decide the public URL first

Keycloak writes the address you use into things other systems remember: the **issuer** of every token, the discovery and JWKS addresses, links in e-mails, redirect URLs and cookies. The official hostname guide says Keycloak "mandates the configuration of the `hostname` option and does not dynamically resolve URLs" in production mode, as a security measure. Changing the host name later breaks every client and API that has the old value. Decide these before the first real user:

| Decision | Why it must be stable |
|---|---|
| Host name, for example `sso.example.com` | The issuer is `https://sso.example.com/realms/<realm>`. APIs compare it character for character. |
| Scheme and port | `http` versus `https` and an explicit port are part of the issuer. Use HTTPS from the start for anything real ([02](guide/02-https-and-proxy.md)). Prefer the default 443 behind a proxy. |
| Realm name | It is part of the issuer and of every endpoint address (`/realms/<realm>/...`). Pick a stable, lower-case name. |
| Admin host name | The admin console and the Admin REST API can live on their own host (`hostname-admin`); the guides call this best practice, because the admin interfaces then need not be public. Decide it with the public host. |
| Path prefix | Serving under a sub path needs `hostname` with a path (`https://my.keycloak.org/auth`) or `http-relative-path`. Avoid it unless you must; since Quarkus the default path is `/` (the old `/auth` is gone). |
| Realm "Frontend URL" | A realm setting can override the frontend URL (hostname guide: "Realm configuration for frontend URL"); leave it empty unless you need it. |

For local practice use `http://localhost:8080` and always the same spelling: `localhost` and `127.0.0.1` are different issuers.

## Which page do I need?

| I want to | Go to |
|---|---|
| Try it on my laptop in ten minutes | The quick start above |
| Run it for real on one server | [01 Install, section A2](guide/01-install.md#a2-the-production-mode-stack), then [02](guide/02-https-and-proxy.md) and [06](guide/06-operate-and-harden.md) |
| Run it on Kubernetes | [01 Install, section D](guide/01-install.md#d-kubernetes-with-the-keycloak-operator) |
| Keep the configuration in Git | [03 Realm as code](guide/03-realm-as-code.md) |
| Log users in to my Angular, React, mobile or desktop app | [04](guide/04-connect-your-project.md) and [04a](guide/04a-clients-spa-mobile-desktop.md) |
| Protect my API | [04](guide/04-connect-your-project.md) and [04b](guide/04b-apis-and-server-apps.md) |
| Add SAML, LDAP or social login | [05 Beyond OIDC](guide/05-beyond-oidc.md) |
| Fix an error | [07 Troubleshooting](guide/07-troubleshooting.md) |

## Practise it

1. **The guided lesson:** [01. Keycloak: zero to hero](101-zero-to-hero/phase-1-identity-with-keycloak/01-keycloak-zero-to-hero.md): the realm, roles, scopes, public PKCE clients and a check script for the Tasks and Teams capstones.
2. **The capstone chapter that uses it:** [capstones/platform/tutorials/phase-3-identity](../../capstones/platform/tutorials/phase-3-identity/03-keycloak-identity.md) imports a complete realm file at start; the [OAuth 2, OIDC and PKCE cheat sheet](../../docs/cheatsheets/oauth2-oidc-pkce.md) explains the protocol.
3. **The other product:** the [Authentik guide](../authentik/GUIDE.md).
4. **The learning path:** [docs/paths/identity.md](../../docs/paths/identity.md).
5. **Setup and problems with your machine:** [docs/SETUP.md](../../docs/SETUP.md) and [docs/TROUBLESHOOTING.md](../../docs/TROUBLESHOOTING.md).

## Version and sources

Version: **Keycloak 26.8.2**. Re-checked on **2026-12-11**: the downloads page https://www.keycloak.org/downloads headed "Downloads 26.8.2" (server zip, container image on Quay, Operator); the Docker getting-started page names `quay.io/keycloak/keycloak:26.8.2`; the upgrading guide at `docs/latest` is "Version 26.8.2"; the Quay API listed the tags `26.8`, `26.8.2` and `26.8.2-4` with the same manifest digest `sha256:b12c63c23040beff917078db3d32acfefae21383dc96362cd4b47dd7a9e3ec43`, last modified 2026-12-07, so the tag `26.8.2` is **rebuilt** (earlier builds `26.8.2-3` and older exist): pin the digest when you need byte-identical images ([01, A2](guide/01-install.md#a2-the-production-mode-stack)). The repository's `compose.yaml` pins `quay.io/keycloak/keycloak:26.8.2` and PostgreSQL `17-alpine`. Newer releases may exist when you read this; labels in the admin console can differ a little between versions. Where one documentation page disagrees with another, this guide says so.

Tier-1 sources (official documentation and specifications), all read on 2026-12-11:

- Keycloak server guides: [Running Keycloak in a container](https://www.keycloak.org/server/containers), [Configuring Keycloak](https://www.keycloak.org/server/configuration), [Configuring Keycloak for production](https://www.keycloak.org/server/configuration-production), [Configuring the hostname (v2)](https://www.keycloak.org/server/hostname), [Configuring a reverse proxy](https://www.keycloak.org/server/reverseproxy), [Configuring TLS](https://www.keycloak.org/server/enabletls), [Configuring the Management Interface](https://www.keycloak.org/server/management-interface), [Health checks](https://www.keycloak.org/observability/health), [Configuring the database](https://www.keycloak.org/server/db), [Importing and exporting realms](https://www.keycloak.org/server/importExport), [Bootstrapping and recovering an admin account](https://www.keycloak.org/server/bootstrap-admin-recovery), [Supported configurations](https://www.keycloak.org/server/supported-configurations), [All configuration](https://www.keycloak.org/server/all-config).
- Getting started: [Docker](https://www.keycloak.org/getting-started/getting-started-docker), [Podman](https://www.keycloak.org/getting-started/getting-started-podman), [OpenJDK (zip)](https://www.keycloak.org/getting-started/getting-started-zip), [Downloads](https://www.keycloak.org/downloads), [home page](https://www.keycloak.org/).
- Keycloak documentation: [Upgrading](https://www.keycloak.org/docs/latest/upgrading/index.html) (migration changes to 26.8.2), [Server Administration](https://www.keycloak.org/docs/latest/server_admin/) (the Admin CLI chapter and "Master realm access control", read in the 26.8.2 source `docs/documentation/server_admin/topics/` of https://github.com/keycloak/keycloak/tree/26.8.2).
- Kubernetes: [Operator installation](https://www.keycloak.org/operator/installation), [basic deployment](https://www.keycloak.org/operator/basic-deployment), [realm import](https://www.keycloak.org/operator/realm-import), [advanced configuration](https://www.keycloak.org/operator/advanced-configuration).
- Terraform (read for [03](guide/03-realm-as-code.md); maintained in the Keycloak GitHub organisation, the registry lists it as a community provider): the [provider README and docs](https://github.com/keycloak/terraform-provider-keycloak) and the [registry page](https://registry.terraform.io/providers/keycloak/keycloak/latest/docs).
- Standards: [RFC 6749](https://www.rfc-editor.org/rfc/rfc6749), [RFC 7636](https://www.rfc-editor.org/rfc/rfc7636), [RFC 7239](https://www.rfc-editor.org/rfc/rfc7239), [RFC 9068](https://www.rfc-editor.org/rfc/rfc9068), [RFC 9700](https://www.rfc-editor.org/rfc/rfc9700), [OpenID Connect Core 1.0](https://openid.net/specs/openid-connect-core-1_0.html), [OpenID Connect Discovery 1.0](https://openid.net/specs/openid-connect-discovery-1_0.html).
- Tools: [Docker Desktop WSL 2](https://docs.docker.com/desktop/features/wsl/), [podman compose](https://docs.podman.io/en/latest/markdown/podman-compose.1.html), [Caddy reverse_proxy](https://caddyserver.com/docs/caddyfile/directives/reverse_proxy) and [automatic HTTPS](https://caddyserver.com/docs/automatic-https).
- The other product, for the comparison only: the [Authentik guide](../authentik/GUIDE.md) and its sources.

**Not confirmed, so not claimed:** the exact list of discovery fields that change with a dynamic backchannel (see [02](guide/02-https-and-proxy.md)), whether a realm file without a `clientScopes` key gets the built-in default scopes on import (see [03](guide/03-realm-as-code.md)), the admin console's exact button labels in every 26.8.x build, any measured speed or memory comparison with Authentik, and nginx, Traefik and Cloudflare settings beyond what the Keycloak reverse-proxy guide says (those proxy snippets are the author's, written from the proxy documentation concepts and not run).

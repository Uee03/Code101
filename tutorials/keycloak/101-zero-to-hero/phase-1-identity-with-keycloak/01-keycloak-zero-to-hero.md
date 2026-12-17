---
track: keycloak
level: 101
phase: 1
phase_name: identity-with-keycloak
lesson: 01
title: "Keycloak: zero to hero"
time: 180 min
prerequisites: ["none (recommended: the OAuth 2 and OpenID Connect primer of the platform capstone, and Docker 101 lessons 05 to 07)"]
versions: { keycloak: "26.8.2", postgres: "16-alpine", docker: "Docker Desktop or Engine with Compose v2 or newer" }
verified: not yet run
source: source/keycloak/101-zero-to-hero/phase-1-identity-with-keycloak/01-keycloak-zero-to-hero/
assets: []
---

# 01. Keycloak: zero to hero

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
By the end of this lesson you will be able to:
- decide between Keycloak and Authentik and give an honest reason, then install Keycloak with Docker Compose in production mode (`start`, PostgreSQL, a fixed hostname) and explain every key of the file;
- build the realm `tasksteams` by hand in the admin console: realm roles, users, client scopes with an audience mapper, and **public clients with PKCE (S256) and no client secret** for web, mobile and desktop, plus an API client that replaces the removed "bearer-only" switch;
- fetch the discovery document and the JWKS of your realm, read the issuer from it, and explain why a Tasks and Teams backend and client work with your realm **without any change**;
- export what you built, compare it with the capstone's realm file, apply a security hardening checklist and remove every container and volume you created.

## Recap
This lesson builds on the OAuth 2 and OpenID Connect primer of the platform capstone. Three questions to warm up:
1. What does PKCE protect, and what does the app send in the first step? <details><summary>Answer</summary>It protects the authorization code of apps that cannot keep a secret (single-page, phone and desktop apps). The app sends only the `code_challenge`, a SHA-256 fingerprint of a random secret; later it proves it knows the secret (`code_verifier`).</details>
2. Which checks does a backend make before it trusts a bearer token? <details><summary>Answer</summary>The signature (RS256, key from the JWKS), the issuer `iss` exactly, the audience `aud`, the expiry `exp`, then the scope and the role.</details>
3. Which status means "I do not know who you are", and which means "I know, and the answer is no"? <details><summary>Answer</summary>401 and 403.</details>

## Why it matters
Think of the reception desk of an office building. You show your passport once, the receptionist checks the guest list and prints a badge with your name, your floor and an expiry time. Every door reads the badge; no door asks for your passport again. **Keycloak** is such a reception desk that you run yourself: people sign in there once, and your apps and APIs only check the badge (a signed token). The Tasks and Teams capstones already use a Keycloak that is *imported from a ready-made file*. In this lesson you build the same realm **with your own hands**, click by click, so that you understand every setting in that file, and the capstones keep working against what you built.

## What you will build
A throwaway Keycloak instance on `http://localhost:8180` (two containers: the Keycloak server and a PostgreSQL database), and in it the realm `tasksteams`: roles `admin` and `member`, three practice users, four client scopes, and four clients (`tasks-web`, `tasks-mobile`, `tasks-desktop`, `tasks-api`). You fetch the discovery document and the signing keys with a tiny script, optionally obtain a real access token by hand, point a Tasks and Teams backend and client at the realm, export your work, compare it with the capstone's realm file, work through a hardening checklist and remove everything.

## Before you start
**What to install.** Keycloak is given a 2 GB memory limit by our Compose file (the official container guide recommends about 2 GB for a small production-style deployment and at least about 750 MB). Nothing else is installed on your computer: Keycloak and PostgreSQL run in containers.

| Tool | Version used | Why | Install | Check and expected output |
|---|---|---|---|---|
| Docker Desktop (Windows, macOS) or Docker Engine with the Compose plugin (Linux) | any release with Compose v2 or newer | Runs the two containers | Windows: `winget install -e --id Docker.DockerDesktop`, then start **Docker Desktop** from the Start menu and wait until it says the engine is running. macOS: `brew install --cask docker-desktop`, then open **Docker** from Applications. Linux: https://docs.docker.com/engine/install/ . Download page: https://www.docker.com/products/docker-desktop/ . More detail: Docker 101 lesson 01 | `docker --version` prints `Docker version ...`; `docker compose version` prints `Docker Compose version v2...` or newer; `docker info` prints a `Server:` section |
| `curl` | any | Asks the readiness address (Step 6) and reads the keys (Step 15) | Windows 10 and 11 include `curl.exe`; macOS includes `curl`; Linux: `sudo apt install curl` | `curl --version` (Windows: `curl.exe --version`) prints a first line starting `curl ` |
| `openssl` (macOS and Linux only) | any | Generates the two secrets in Step 5 (Windows uses .NET instead) | macOS includes it; Linux: `sudo apt install openssl` | `openssl version` prints `OpenSSL ...` or `LibreSSL ...` |
| `python3` (macOS and Linux, Steps 16 and 18 only) | any 3.x | Decodes a token and reads the export | Usually present; Linux: `sudo apt install python3` | `python3 --version` prints `Python 3.x.y` |
| A web browser | any current one | The admin console | already installed | opens `http://localhost:8180/admin` in Step 7 |

- **Terminal:** Windows PowerShell 5.1 or newer (Step 2 shows how to open it); macOS Terminal or any Linux shell.
- **Working folder:** `lesson01` in your home folder; Step 2 creates it. Every command runs there.
- **Before this lesson:** nothing is required. Recommended: the primer *04 OAuth 2, OpenID Connect and Keycloak* of the platform capstone (`capstones/platform/tutorials/phase-0-primers/04-oauth2-oidc-and-keycloak.md`) and Docker 101 lessons 05 to 07 (`.env`, Compose, healthchecks); every term is explained again here.
- **Ports:** host port **8180** must be free. **The shared Code101 stack and every capstone also publish their Keycloak on 8180, so run only one Keycloak at a time**: stop the other one first (`docker compose down` in its folder; `docker ps` shows who holds the port), or give this lab another port by setting `KEYCLOAK_PORT=8181` in `.env` (Step 5), in which case the port becomes part of the issuer and **every** `8180` in this lesson becomes `8181`, in your backend and client settings too. Check that the port is free: Windows `Get-NetTCPConnection -LocalPort 8180 -State Listen -ErrorAction SilentlyContinue` prints nothing; macOS and Linux `lsof -i :8180` prints nothing. The management port 9000 of Keycloak is **not** published (Step 4 explains why).
- **Time:** about **180 minutes** in two sittings (reading, typing, an image download of several hundred megabytes, many clicks in the admin console, the exercise). **Break point:** after Step 7. Stop with `docker compose -p code101-keycloak stop`; continue with `docker compose -p code101-keycloak start`.
- **Source pack (optional):** every file is shown in full here. The finished code, exercise starter and solution are in https://github.com/Uee03/Code101 under `source/keycloak/101-zero-to-hero/phase-1-identity-with-keycloak/01-keycloak-zero-to-hero/` (**Code, Download ZIP**, or `git clone https://github.com/Uee03/Code101.git`). The same folder is inside the one project zip `packs/keycloak.zip` at `keycloak/101-zero-to-hero/phase-1-identity-with-keycloak/01-keycloak-zero-to-hero/`.
- **Version:** this lesson pins Keycloak **26.8.2**. On **2026-12-11** the Keycloak downloads page named 26.8.2 as the current release and the Quay tag list showed the tag `26.8.2` (see Step 3). The click paths and labels below come from the official documentation of that version (the Server Administration Guide source at tag 26.8.2 and the Getting Started guide). **Nothing in this lesson has been run**: I could not see the screens, so where a label could not be confirmed in the documentation the text says "look for" or "label not confirmed". If your console words something differently, trust the console and look for the same meaning.
- All names, roles and users are practice values. Choose throwaway passwords and never reuse a real one.

## Steps

### Step 1. Decide: Keycloak or Authentik? (10 minutes of reading)
Both are **identity providers** (IdP): programs that sign people in and hand out tokens. Both speak OpenID Connect, so the Tasks and Teams backends can use either. Neither is "more secure" by itself: the configuration decides. This is the Keycloak side of an honest comparison; the Authentik side, with its own table and sources, is in [section 2 of the Authentik guide](../../../authentik/GUIDE.md) and in the [Authentik lesson](../../../authentik/101-zero-to-hero/phase-1-identity-with-authentik/01-authentik-zero-to-hero.md). Check the current docs of both before you decide for a real project.

| Question | Keycloak | Authentik |
|---|---|---|
| Central idea | **Realms, clients, roles and client scopes**: a realm is a separate world of users, roles and apps; protocol mappers decide which claims a token carries. Its Server Administration guide also describes authentication flows built from authenticators, which this lesson does not touch. | **Flows and stages**: the sign-in, sign-up and recovery journeys are sequences of building blocks you can rearrange; applications get access through bindings. |
| Beyond OpenID Connect | OpenID Connect, OAuth 2.0 and SAML 2.0; identity brokering and social login; user federation to existing LDAP or Active Directory servers; fine-grained authorization services (all on its home page). I found no LDAP *server* and no proxy or forward-auth feature in the pages I read. | SAML, LDAP, RADIUS and a proxy ("outposts") that protects apps that cannot speak OIDC. |
| Configuration as code | Realm export and import as JSON (the capstone imports one file at start with `--import-realm`, which skips a realm that already exists). The docs say exports are limited as a backup and that the admin console export is only partial. There is also an admin REST API and a command line tool. | Blueprints (YAML), an API and a Terraform provider. |
| Moving parts in this lesson | The Keycloak server plus PostgreSQL: two containers, no separate worker. | Server, worker and PostgreSQL: three containers. |
| Hostname | In production mode the hostname must be set explicitly; Keycloak does not work out its own address from the request by default (a documented security measure). One more setting, and the issuer in every token is built from it. | The issuer is built from the address of the request (as the Authentik lesson shows). |
| Resource use | The container guide says to always set a memory limit, at least about 750 MB, and recommends 2 GB for a smaller production-ready deployment. | Its install page asks for at least 2 CPU cores and 2 GB of RAM. |
| Licence and community | Apache-2.0; its README points to the CNCF Slack and the CNCF code of conduct. I read nothing about a paid edition on the project site; check vendors yourself. | Open-source core and an optional paid Enterprise edition (see the Authentik guide). |

**Choose Keycloak** when you want the realm, client and role model that most OIDC examples assume, user federation or identity brokering, fine-grained authorization services, or when your team already runs it, like the capstones. **Choose Authentik** when you want to design your own login journeys or protect legacy apps with a proxy. We make **no claim** about speed or memory: measure your own workload (`docker stats`). Switching costs: users, roles and clients must be recreated or imported, and any claim your backend reads must be mapped.

### Step 2. Make a working folder
Open a **terminal** (a window for typed commands): Windows, Start, type PowerShell, open **Windows PowerShell**; macOS, Applications, Utilities, **Terminal**; Linux, **Terminal**. Do not type the prompt (`PS ...>` or `$`).

**Commands — folder: `any folder`**
```powershell
New-Item -ItemType Directory -Force "$HOME\code101\keycloak\lesson01" | Out-Null
Set-Location "$HOME\code101\keycloak\lesson01"
```
macOS and Linux:
```bash
mkdir -p ~/code101/keycloak/lesson01
cd ~/code101/keycloak/lesson01
```
Expected result: your terminal is inside `lesson01`. Check with `Get-Location` (Windows) or `pwd`. If you get lost, run the same `Set-Location` or `cd` line again. All later commands run here unless a step says otherwise.

Create each file in a plain-text editor: **File > New**, paste the content, **File > Save As**, save in this folder. Windows Notepad: **Save as type: All files**, encoding **UTF-8**, exact file name (in File Explorer turn on **View > Show > File name extensions** to catch an accidental `.txt`; a file called `.env.example` has no name before the dot, so type the full name). macOS TextEdit: **Format > Make Plain Text**. A dot on an editor tab means "not saved".

### Step 3. Read the container guide, choose `start`, and pin a version
Keycloak does not hand you a Compose file: the container guide and the Getting Started guide that I read show `docker run` commands. Never run a command you have not read, so read the page first: https://www.keycloak.org/server/containers (open it in your browser; the three commands to find are *Trying Keycloak in development mode*, *Running a standard Keycloak container* and *Provide initial admin credentials when running in a container*).

**Which version?** Look at the tag list (optional; the commands only read a public web page):

**Commands — folder: `lesson01`**
```powershell
(Invoke-RestMethod "https://quay.io/api/v1/repository/keycloak/keycloak/tag/?limit=10&onlyActiveTags=true").tags | Select-Object -ExpandProperty name
```
macOS and Linux:
```bash
curl -fsS "https://quay.io/api/v1/repository/keycloak/keycloak/tag/?limit=10&onlyActiveTags=true" | python3 -c "import sys,json; print('\n'.join(t['name'] for t in json.load(sys.stdin)['tags']))"
```
Expected result: ten tag names, newest first. On **2026-12-11** the first four were:
```text
latest
26.8
26.8.2-4
26.8.2
```
The tags `latest`, `26.8` and `26.8.2` pointed at one and the same image (the same digest) on that day, and `26.8.2-4` is a rebuild of 26.8.2. Your list may be longer or newer. **Always name a version**: `latest` moves under your feet. Note that even an exact tag such as `26.8.2` was rebuilt on 2026-12-07 (as `26.8.2-4`); for a real installation you pin the image **digest** as well (guide page 06).

**`start` or `start-dev`?** Keycloak has two ways to start. This is the one decision of the lesson that you must understand, so here are the facts from the container guide and the database guide:

| | `start-dev` (what the capstones use) | `start` (what this lesson uses) |
|---|---|---|
| Purpose | Development mode. The guide: "strictly avoided in production environments because it has insecure defaults". | Production mode. |
| Database | The built-in `dev-file` database: "only exists for development use-cases" and "is not suitable for production" (database guide). | You choose a real database. We choose PostgreSQL 16, which the database guide lists as supported. |
| HTTP and hostname | Plain HTTP and a flexible hostname, with no settings needed. | HTTPS is the default, so HTTP must be switched on explicitly (`KC_HTTP_ENABLED`), and the hostname must be set (`KC_HOSTNAME`), or Keycloak refuses to start. |
| First start | About 20 seconds in the capstone. | Slower: a standard image runs its build step at the first start (the guide: "significantly increases startup time and creates an image that is mutable, which is not the best practice"). |

**Our choice: `start` with an explicit hostname, `KC_HTTP_ENABLED=true` and PostgreSQL.** Why: the settings that bite people in production (hostname, HTTP versus HTTPS, a real database) are visible in the file from the first minute instead of being silently switched on by `start-dev`, and the realm you build lives in a PostgreSQL volume, as it would in production. We switch **HTTP on** because a laptop lab has no certificate; that single line is the one thing you must never carry over.

**What changes in production** (details: [guide 06, operate and harden](../../guide/06-operate-and-harden.md), [guide 02, HTTPS and proxy](../../guide/02-https-and-proxy.md), [guide 01, install](../../guide/01-install.md)): HTTPS (a certificate on Keycloak or TLS ended at a reverse proxy with `proxy-headers`); `KC_HOSTNAME` as the public `https://...` address; `KC_HTTP_ENABLED` off or reachable only from the proxy; an optimized image (`kc.sh build`, then `start --optimized`) so that starts are fast and repeatable; the admin console on its own hostname (`hostname-admin`); real secrets from a secret store; a database with TLS; backups.

### Step 4. Create `docker-compose.yml`
**Diagram 1: the lab topology.** Open [diagrams/101-01-lab-topology.drawio](../../diagrams/101-01-lab-topology.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net). How to read it:
- Your browser and the check script reach only `127.0.0.1:8180`, which is port 8080 of the `keycloak` container.
- `keycloak` (blue) talks SQL to `postgres` (green), which keeps its files in the named volume `database` (yellow).
- The management port 9000 of Keycloak (dashed) answers the health check from inside the container only; it is not published.
- Everything sits in one Compose project, `code101-keycloak`, on its own network; `down -v` removes the containers, the network and the volume.

Create the file in `lesson01`. This is the whole file.

**File: `docker-compose.yml`**
```yaml
services:
  postgres:
    image: postgres:16-alpine
    restart: unless-stopped
    environment:
      POSTGRES_DB: ${PG_DB:-keycloak}
      POSTGRES_USER: ${PG_USER:-keycloak}
      POSTGRES_PASSWORD: ${PG_PASS:?database password required}
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -d $${POSTGRES_DB} -U $${POSTGRES_USER}"]
      interval: 5s
      timeout: 5s
      retries: 20
      start_period: 10s
    volumes:
      - database:/var/lib/postgresql/data
  keycloak:
    image: quay.io/keycloak/keycloak:26.8.2
    restart: unless-stopped
    command: ["start"]
    environment:
      KC_BOOTSTRAP_ADMIN_USERNAME: ${KEYCLOAK_ADMIN:-kcadmin}
      KC_BOOTSTRAP_ADMIN_PASSWORD: ${KEYCLOAK_ADMIN_PASSWORD:?admin password required}
      KC_DB: postgres
      KC_DB_URL_HOST: postgres
      KC_DB_URL_DATABASE: ${PG_DB:-keycloak}
      KC_DB_USERNAME: ${PG_USER:-keycloak}
      KC_DB_PASSWORD: ${PG_PASS:?database password required}
      KC_HOSTNAME: http://localhost:${KEYCLOAK_PORT:-8180}
      KC_HOSTNAME_BACKCHANNEL_DYNAMIC: "true"
      KC_HTTP_ENABLED: "true"
      KC_HEALTH_ENABLED: "true"
    ports:
      - "127.0.0.1:${KEYCLOAK_PORT:-8180}:8080"
    mem_limit: 2g
    healthcheck:
      test: ["CMD", "bash", "-c", "exec 3<>/dev/tcp/127.0.0.1/9000 && printf 'GET /health/ready HTTP/1.1\\r\\nHost: localhost\\r\\nConnection: close\\r\\n\\r\\n' >&3 && grep -q UP <&3"]
      interval: 5s
      timeout: 5s
      retries: 60
      start_period: 60s
    depends_on:
      postgres:
        condition: service_healthy
volumes:
  database:
```
Indentation matters in YAML: two spaces per level, never tabs. Every key, in order:

| Line or key | What it does | If you change it |
|---|---|---|
| `postgres:` | The **database**. Keycloak stores realms, users, clients and sessions in PostgreSQL. | The name is also the host name Keycloak uses (`KC_DB_URL_HOST`). |
| `image: postgres:16-alpine` | The official PostgreSQL image, major version 16, small Alpine Linux base. The Keycloak database guide lists PostgreSQL 14 to 18 as supported. | Do not jump to another major version with data in the volume: PostgreSQL major versions cannot read each other's files. |
| `restart: unless-stopped` | Docker restarts the container after a crash or a reboot, unless you stopped it yourself. | `no` means never restart. |
| `POSTGRES_DB: ${PG_DB:-keycloak}` | Name of the database to create on first start; `PG_DB` from `.env`, else `keycloak`. The notation `${NAME:-value}` means "use `NAME`, and if it is empty use `value`". | Changing it after the first start does not rename an existing database. |
| `POSTGRES_USER: ${PG_USER:-keycloak}` | The database user. | Same: only used on first start. |
| `POSTGRES_PASSWORD: ${PG_PASS:?database password required}` | The database password. `${NAME:?text}` means "stop with this text if `NAME` is empty", so Compose refuses to start without a password. | Never type a password into this file; it comes from `.env`. |
| `healthcheck:` and `test: ["CMD-SHELL", "pg_isready ..."]` | A command Docker repeats to ask "are you ready?". `pg_isready` asks PostgreSQL whether it accepts connections. `$$` is how Compose writes a literal `$`, so the **container's** shell reads `$POSTGRES_DB`. | A single `$` makes Compose substitute from your `.env` and the check fails. |
| `interval`, `timeout`, `retries`, `start_period` | Ask every 5 seconds; each try may take up to 5 seconds; after 20 failed tries in a row the container is "unhealthy"; for the first 10 seconds failures do not count. | Longer intervals delay the first "healthy". |
| `volumes: - database:/var/lib/postgresql/data` | Stores the database files in the **named volume** `database`, which survives container removal. | Without it, your realm vanishes when the container is recreated. |
| `keycloak:` | The **Keycloak server**: the admin console, the login pages and every OpenID endpoint. | |
| `image: quay.io/keycloak/keycloak:26.8.2` | The official image from the Quay registry, pinned to an exact version. | Change the tag only after reading the upgrade notes (Step 19). Never use `latest`. |
| `command: ["start"]` | Production mode (Step 3). The image's entry point is `kc.sh`, so this runs `kc.sh start`. | `start-dev` would switch on development defaults and hide the settings below. |
| `KC_BOOTSTRAP_ADMIN_USERNAME`, `KC_BOOTSTRAP_ADMIN_PASSWORD` | Create the **temporary** administrator of the `master` realm at the very first start. The docs: in a container you must provide these two variables, because Keycloak only creates the initial admin from a local connection. They are ignored once the master realm exists. | Replace the temporary admin with a named one in Step 19. |
| `KC_DB: postgres` | The database vendor. It is a *build* option; the guide says `dev-file` is deprecated in production mode and the vendor should be named. | |
| `KC_DB_URL_HOST: postgres` | Where the database is: the **service name**. Compose gives every service a private DNS name. | `localhost` would point at the Keycloak container itself and fail. |
| `KC_DB_URL_DATABASE`, `KC_DB_USERNAME`, `KC_DB_PASSWORD` | Database name, user and password, taken from the same `.env` values as above. They must equal what the database container was created with. If a password contains a `$` the guide says to use `KCRAW_DB_PASSWORD` instead; our generated passwords are hexadecimal. | |
| `KC_HOSTNAME: http://localhost:${KEYCLOAK_PORT:-8180}` | The **public address**. Keycloak writes it into every token as the issuer (`iss`) and into every link and redirect; the docs call setting it a security measure ("tokens could be issued by a fraudulent issuer" otherwise). A full URL fixes scheme and port too. | A different value changes `iss`; every API checks `iss` character for character. Always open the console as `localhost`. |
| `KC_HOSTNAME_BACKCHANNEL_DYNAMIC: "true"` | Lets servers (the capstone backends in Docker) call Keycloak by its internal name `http://keycloak:8080` for keys and tokens while the issuer stays `http://localhost:8180/...`. The docs require `hostname` to be a full URL for this. | Without it a backend inside Docker could not use the addresses of the discovery document. |
| `KC_HTTP_ENABLED: "true"` | Switches the plain **HTTP** listener on. The docs: production mode wants HTTPS by default; HTTP is for edge TLS termination. **Here it is only because a laptop has no certificate.** | In production this is off or reachable only from your reverse proxy. |
| `KC_HEALTH_ENABLED: "true"` | Turns on `/health/ready` and the other health endpoints on the **management port 9000**. | Needed by the healthcheck below. |
| `ports: - "127.0.0.1:${KEYCLOAK_PORT:-8180}:8080"` | Publishes container port 8080 on your computer's loopback address only, on host port `KEYCLOAK_PORT` (default 8180). Quotes are required because the value contains colons. The management port 9000 is **not** published. | Without `127.0.0.1:` every computer in your network could reach your identity provider. |
| `mem_limit: 2g` | Caps the container at 2 GB. The container guide: Keycloak sizes its Java heap as a percentage of the container memory, so you should always set a limit; 2 GB is its recommendation for a smaller production-ready deployment. | Below about 750 MB the guide warns of trouble. |
| `healthcheck:` of `keycloak` | The Keycloak image has no `curl` (a hardening measure described in the health guide), so the check uses `bash` to open a TCP connection to port 9000 inside the container, send a tiny HTTP request and look for `UP` in the answer. `\\r\\n` is written twice because YAML consumes one backslash. This is the idea the health guide shows for a `HEALTHCHECK`. | `start_period: 60s` gives the first start (with its build step) time before failures count; `retries: 60` times 5 s allows five more minutes. |
| `depends_on: postgres: condition: service_healthy` | Start Keycloak only when the database healthcheck passes. | `service_started` would start too early. |
| `volumes:` (top level) | Declares the named volume `database`. | |

Differences from the capstone's `keycloak` service, which you may have read in the platform chapter *03. Identity with Keycloak*: `start` instead of `start-dev`; PostgreSQL instead of the built-in database; `KC_HTTP_ENABLED` is explicit; **no `--import-realm` and no realm file** (you build the realm by hand); a named volume so the realm survives `stop`; a memory limit; a longer `start_period` because the first `start` also builds.

### Step 5. Create `.env.example`, then `.env` with two generated secrets
Compose reads a file called `.env` next to the compose file and uses it to fill every `${...}`. The file with the real secrets must **never** be committed to Git. We therefore ship `.env.example` (safe to share) and create `.env` on your machine.

**File: `.env.example`**
```dotenv
# Disposable local practice only. Never commit a real .env file.
# Step 5 appends two more lines to .env: PG_PASS and KEYCLOAK_ADMIN_PASSWORD.
# Pinned teaching version (quay.io/keycloak/keycloak:26.8.2 in docker-compose.yml), checked on 2026-12-11.
# Name of the temporary administrator of the master realm.
KEYCLOAK_ADMIN=kcadmin
# Host port of Keycloak. It is part of the issuer, so changing it changes every token.
KEYCLOAK_PORT=8180
# Database name and user inside the private database container.
PG_DB=keycloak
PG_USER=keycloak
```
Lines that start with `#` are comments. `KEYCLOAK_ADMIN` is the name of the temporary administrator; `KEYCLOAK_PORT` is the host port (see *Ports* above before you change it); `PG_DB` and `PG_USER` name the database and its user.

Create `.env` from the example, then append the two secrets. Windows PowerShell has no `openssl` by default, so the Windows route uses .NET's random number generator and writes hexadecimal text (it contains no characters that confuse `.env` files, Compose or a JDBC connection). Both routes stay far below PostgreSQL's 99-character password limit.

Windows PowerShell, in `lesson01`:

**Commands — folder: `lesson01`**
```powershell
Copy-Item .env.example .env
function New-HexSecret([int]$Bytes) {
    $buffer = New-Object byte[] $Bytes
    $generator = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    $generator.GetBytes($buffer)
    $generator.Dispose()
    ($buffer | ForEach-Object { $_.ToString("x2") }) -join ""
}
Add-Content -Path .env -Value "PG_PASS=$(New-HexSecret 36)" -Encoding ascii
Add-Content -Path .env -Value "KEYCLOAK_ADMIN_PASSWORD=$(New-HexSecret 24)" -Encoding ascii
```
macOS and Linux, in `lesson01`:
```bash
cp .env.example .env
echo "PG_PASS=$(openssl rand -hex 36)" >> .env
echo "KEYCLOAK_ADMIN_PASSWORD=$(openssl rand -hex 24)" >> .env
```
Check that both keys exist **without printing the secrets** (never paste the real values into chats or tickets):

```powershell
Select-String -Path .env -Pattern '^(PG_PASS|KEYCLOAK_ADMIN_PASSWORD)=' | ForEach-Object { $_.Line.Split('=')[0] }
```
```bash
grep -E '^(PG_PASS|KEYCLOAK_ADMIN_PASSWORD)=' .env | cut -d= -f1
```
Expected output (both routes):
```text
PG_PASS
KEYCLOAK_ADMIN_PASSWORD
```
If you ran the commands twice, `.env` now has duplicate keys. Delete `.env` and repeat this step. In Step 7 you must type the admin password into the login page: open `.env` in your editor and copy the value after `KEYCLOAK_ADMIN_PASSWORD=`, or put it on the clipboard (Windows: `(Select-String -Path .env -Pattern '^KEYCLOAK_ADMIN_PASSWORD=').Line.Split('=')[1] | Set-Clipboard`; macOS: `grep '^KEYCLOAK_ADMIN_PASSWORD=' .env | cut -d= -f2 | pbcopy`). Copy something harmless afterwards, so the secret does not stay on the clipboard.

### Step 6. Start Keycloak and check that it is ready
First let Compose read your files without starting anything (`-p code101-keycloak` names the **project**, so the containers are called `code101-keycloak-keycloak-1` and so on, and one command removes them all later):

**Commands — folder: `lesson01`**
```text
docker compose -p code101-keycloak config -q
```
Expected result: no output (`-q` means quiet; the exit code is 0). If a variable is missing you see a message like `required variable PG_PASS is missing a value: database password required` (typical message): that is the `:?` text from the file, and it tells you `.env` is missing or has no secret.

Start the stack in the background (`-d` means detached). The first run downloads the images (several hundred megabytes) and then Keycloak builds and prepares the database, so it can take several minutes:

```text
docker compose -p code101-keycloak up -d
```
Typical output (names and spacing differ):
```text
 Network code101-keycloak_default         Created
 Volume code101-keycloak_database         Created
 Container code101-keycloak-postgres-1    Healthy
 Container code101-keycloak-keycloak-1    Started
```
Look at the two services:

```text
docker compose -p code101-keycloak ps --format "table {{.Service}}\t{{.Status}}"
```
Typical output (the times differ; right after the start Keycloak may say `health: starting`, which is normal for a minute or two, longer on the very first start):
```text
SERVICE      STATUS
keycloak     Up 2 minutes (healthy)
postgres     Up 2 minutes (healthy)
```
`(healthy)` for Keycloak comes from the healthcheck of Step 4: the management port answered `UP` on `/health/ready`. Read the log of the server:

```text
docker compose -p code101-keycloak logs --no-log-prefix --tail 15 keycloak
```
Typical lines among the output (the capstone's log of the same version, started with `start-dev`, ends with this line; numbers differ, and your log also shows the build step of the first start):
```text
INFO  [io.quarkus] (main) Keycloak 26.8.2 on JVM (powered by Quarkus ...) started in ...s. Listening on: http://0.0.0.0:8080. Management interface listening on http://0.0.0.0:9000.
```
Ask the public address from your computer. This is a plain readiness check on the **public** port, because the management port is deliberately closed to you. The `master` realm exists from the first start, and its discovery document is the lightest page to ask for. Windows PowerShell:

```powershell
(Invoke-WebRequest -UseBasicParsing http://localhost:8180/realms/master/.well-known/openid-configuration).StatusCode
```
macOS and Linux:
```bash
curl -s -o /dev/null -w "%{http_code}\n" http://localhost:8180/realms/master/.well-known/openid-configuration
```
Expected output: `200`. If you get a connection error or `503`, Keycloak is still starting: the health guide says that with health enabled the ports open while the server is still bootstrapping; wait a minute and repeat. If it still fails, read the logs (see Common mistakes).

### Step 7. First sign-in and the realm `tasksteams`
1. Open this address in your browser:

```text
http://localhost:8180/admin
```
2. You see the sign-in page of the **master realm**. User name: `kcadmin` (the value of `KEYCLOAK_ADMIN`). Password: the value of `KEYCLOAK_ADMIN_PASSWORD` from `.env` (Step 5). Click **Sign In**.
3. Expected result: the admin console opens with a warning banner that your account is **temporary** (the bootstrap documentation says the console shows such a banner; the exact wording may differ). The `master` realm is only for managing Keycloak: **never put applications or users there** (the docs say so). Step 19 replaces this account.
4. Create the realm. In the left column click **Manage realms** (it may also appear as the realm name next to **Current realm**), click **Create realm**, type `tasksteams` into **Realm name**, leave the other fields and click **Create**. Expected result: **Current realm** now shows `tasksteams` and the left menu lists **Clients**, **Client scopes**, **Realm roles**, **Users**, **Groups**, **Sessions**, **Realm settings** and more.

Always open the console as `localhost` (never `127.0.0.1`): the hostname is fixed in Step 4. If the page does not load, wait for the check of Step 6 and try again.

**Break point.** The stack keeps running. To pause for the day: `docker compose -p code101-keycloak stop` (the data stays in the volume). To continue: `docker compose -p code101-keycloak start`, wait for the readiness check of Step 6 and sign in again.

### Step 8. The core ideas, and the plan before the clicks
Think of a hotel. The hotel is the **realm**: its own guests, its own rules, nothing shared with the hotel next door. Guests are **users**. A guest is a *regular* or a *VIP* (a **realm role**). The restaurant, the spa and the gym are **clients**: each one is registered with the hotel and has its own door rules. The tags on your key card, "may use the spa" and "may use the gym", are **client scopes**: the badge (the token) carries them.

| Word | Plain meaning | In this lesson |
|---|---|---|
| **Realm** | A separate world of users, roles and clients. Nothing is shared between realms. The `master` realm only manages Keycloak. | `tasksteams` (you create it in Step 7) |
| **User** | A person who can sign in. | `alice`, `bob`, `carol` |
| **Realm role** | What a user *is*: a name you assign to users. | `admin`, `member` |
| **Client** | An application registered in Keycloak. | `tasks-web`, `tasks-mobile`, `tasks-desktop`, `tasks-api` |
| **Public client** | An app that cannot keep a secret (browser, phone, desktop), so it has **no client secret** and uses PKCE. In the console: **Client authentication Off**. | the first three |
| **Confidential client** | An app that keeps a secret on a server. In the console: **Client authentication On**. | `tasks-api` (without any flow) |
| **Client scope** | A bundle of token content and a name an app can ask for with the `scope` parameter. *Default* scopes are always applied; *optional* ones only when the app asks. | `tasks:read`, `tasks:write`, `tasks:admin`, `tasks-api-audience` and the built-in `roles` |
| **Protocol mapper** | A small rule that copies one fact into a token (a user's e-mail, a list of roles, a fixed audience). It lives in a client scope. | the **Audience** mapper and the built-in **realm roles** mapper |
| **Audience (`aud`)** | Who a token is meant for. An API must reject tokens whose `aud` does not contain it. | `tasks-api` |
| **Role scope mapping** and **Full scope allowed** | The list of roles a client may put in a token. A role reaches the token only if the user *has* it **and** the client's scope allows it. | switched **off** with `admin` and `member` mapped (Step 12) |

**Diagram 2: realm, clients, roles and scopes.** Open [diagrams/101-01-concepts.drawio](../../diagrams/101-01-concepts.drawio) (same viewer as Diagram 1). How to read it:
- Blue boxes are the sign-in path at run time: the user passes the login page of the realm, the app runs the authorization code flow with PKCE, and Keycloak issues the access token.
- Yellow boxes are clients: the three public clients and `tasks-api`, which has no flows and exists only as an audience.
- Green boxes are what you configure: users and their realm roles, the built-in `roles` scope whose **realm roles** mapper writes `realm_access.roles`, the three `tasks:` scopes, and the scope `tasks-api-audience` whose mapper adds `aud` = `tasks-api`.
- The red box is the switch **Full scope allowed** (off) with the role scope mappings: it limits which roles a client may put in a token.

Before you click, read the **plan**. It is the one file that holds every value you will type in the admin console. Create it as a record of your own setup (and as a checklist to tick).

**File: `keycloak-settings.md`**
```markdown
# Keycloak settings for Tasks and Teams (local practice)

Instance: `http://localhost:8180`, Compose project `code101-keycloak`, Keycloak 26.8.2.
Always open it as `localhost`, never `127.0.0.1`: the hostname is fixed to `http://localhost:8180` and the issuer is built from it.

## Realm
| Setting | Value |
|---|---|
| Realm name | tasksteams |
| Access Token Lifespan (Realm settings, Tokens) | 5 Minutes |
| Revoke Refresh Token (Realm settings, Tokens) | Enabled |
| Brute Force Mode (Realm settings, Security defenses, Brute force detection) | Lockout temporarily |
| Max login failures (same page) | 5 |

## Realm roles and users
| Realm role | Description | Users |
|---|---|---|
| admin | Manages teams, reads the audit log | alice |
| member | Works on tasks in the teams they belong to | bob, carol |

| Username | First name | Last name | E-mail | Realm role |
|---|---|---|---|---|
| alice | Alice | Admin | alice@tasksteams.test | admin |
| bob | Bob | Member | bob@tasksteams.test | member |
| carol | Carol | Member | carol@tasksteams.test | member |

Every user has Email verified On and a throwaway password with Temporary Off. Never reuse a real password.

## Client scopes
| Name | Type | Include in token scope | Mapper |
|---|---|---|---|
| tasks:read | None | On | none |
| tasks:write | None | On | none |
| tasks:admin | None | On | none |
| tasks-api-audience | None | Off | Audience: Included Client Audience tasks-api, Add to access token On |

The built-in scope `roles` stays as it is: its mapper `realm roles` writes the realm roles into `realm_access.roles`.

## Clients
| Client ID | Client authentication | Flows | PKCE Method | Valid redirect URIs | Valid post logout redirect URIs | Web origins |
|---|---|---|---|---|---|---|
| tasks-api | On | none | not applicable | none | none | none |
| tasks-web | Off (public) | Standard flow | S256 | http://localhost:4200/auth/callback and http://localhost:5173/auth/callback | http://localhost:4200/login and http://localhost:5173/login | http://localhost:4200 and http://localhost:5173 |
| tasks-mobile | Off (public) | Standard flow | S256 | com.code101.tasks:/oauth2redirect | com.code101.tasks:/logout | none |
| tasks-desktop | Off (public) | Standard flow | S256 | http://127.0.0.1/* | none | none |

| Client ID | Default client scopes added by hand | Optional client scopes added by hand | Full scope allowed | Role scope mappings |
|---|---|---|---|---|
| tasks-api | none | none | Off | none |
| tasks-web | tasks:read, tasks:write, tasks-api-audience | tasks:admin | Off | admin, member |
| tasks-mobile | tasks:read, tasks:write, tasks-api-audience | tasks:admin | Off | admin, member |
| tasks-desktop | tasks:read, tasks:write, tasks-api-audience | tasks:admin | Off | admin, member |

Optional extra client, for scripts only: `tasks-smoke`, Client authentication Off, only Direct access grants On, default client scopes tasks:read, tasks:write, tasks:admin and tasks-api-audience, Full scope allowed Off, role scope mappings admin and member.
```
Where the values come from: the realm name, the roles, the users, the scope names, the audience `tasks-api` and the client IDs are the ones in the capstone's realm file (`capstones/platform/source/phase-3-identity/03-keycloak-identity/code/keycloak/realm-tasksteams.json`, explained in the platform chapter 03). The callback addresses `http://localhost:4200/auth/callback` and `http://localhost:5173/auth/callback`, the post-logout addresses `.../login`, the mobile addresses `com.code101.tasks:/oauth2redirect` and `com.code101.tasks:/logout` are the ones the capstone clients use. The desktop address `http://127.0.0.1/*` is the one of the client file that the desktop capstones import (`keycloak/tasks-desktop-client.json`). **Two deliberate differences from the capstone's file:** your redirect addresses are exact (the capstone's web client uses `http://localhost:4200/*`, a wildcard) and **Full scope allowed** is off (the capstone leaves it on). Step 18 shows both in your export.

### Step 9. Realm settings, roles and users
You are signed in to the admin console, with **Current realm** `tasksteams`.

**A. Tokens.** In the left menu click **Realm settings**, then the tab **Tokens**. Set **Access Token Lifespan** to `5` **Minutes** (the console's default is shorter; the capstone realm uses 5 minutes, 300 seconds). Switch **Revoke Refresh Token** to **Enabled** (this is *refresh token rotation*: every refresh token works once, and a replay, a sign of theft, is rejected; the docs describe the switch under *Session and token timeouts*). If a field **Refresh Token Max Reuse** appears, leave it `0`. Click **Save**. Leave the tab **Sessions** alone: its defaults, **SSO Session Idle** 30 minutes and **SSO Session Max** 10 hours, are the capstone's values; look that they read so.

**B. Brute force.** **Realm settings**, tab **Security defenses**, sub-tab **Brute force detection** (the docs give exactly this path). Choose **Brute Force Mode**: **Lockout temporarily**. Set **Max login failures** to `5` and leave the other fields at their defaults (wait increment 1 minute, max wait 15 minutes, failure reset time 12 hours). Click **Save**. Brute force detection is **off by default**, the docs warn; with it on, a locked user still sees the same message, `Invalid username or password`, so an attacker learns nothing.

**C. Realm roles.** In the left menu click **Realm roles**, then **Create role**. Type **Role name** `admin`, **Description** `Manages teams, reads the audit log`, click **Save**. Repeat for `member` with the description `Works on tasks in the teams they belong to`. Expected result: **Realm roles** lists `admin` and `member` (and Keycloak's own roles such as `default-roles-tasksteams`, `offline_access` and `uma_authorization`).

**D. Users.** Create three users, one at a time:
1. Click **Users** in the left menu, then **Create new user** (older releases and the Server Administration Guide call it **Add user**).
2. Fill the form from the plan: toggle **Email verified** to **On**, **Username** `alice`, **Email** `alice@tasksteams.test`, **First name** `Alice`, **Last name** `Admin`. Leave **Required user actions** and **Groups** empty. Click **Create**. Expected result: the page of the new user opens with tabs such as **Details**, **Credentials**, **Role mapping**. First name, last name and e-mail matter: Keycloak 26's user profile otherwise asks the user to complete the account at the first sign-in, which also breaks the password grant of Step 13 (typical message: `Account is not fully set up`).
3. **Set the password:** tab **Credentials**, **Set password**. Type a throwaway password into **Password** and **Password confirmation**, switch **Temporary** to **Off** (otherwise the user must change it at the first sign-in), click **Save** and confirm in the dialog. Write the three passwords in your password manager: you need them in Steps 14 and 16.
4. **Give the role:** tab **Role mapping**, **Assign role**, tick the realm role from the plan (`admin` for alice; the list may show client roles first: use the filter drop-down to choose realm roles), click **Assign**. Expected result: the tab lists the role.

Repeat 1 to 4 for `bob` (Bob, Member, `bob@tasksteams.test`, role `member`) and `carol` (Carol, Member, `carol@tasksteams.test`, role `member`).

**E. Check as a user.** The Getting Started guide ends the same way: open a **private (incognito) window**, so you stay signed in as `kcadmin` in the normal one, and go to the account console of your realm:

```text
http://localhost:8180/realms/tasksteams/account
```
Sign in as `alice` with her password. Expected result: the account console opens and shows her profile. Sign out and close the window. If Keycloak asks you to update your profile or password, a field of Step 9 D is missing or **Temporary** was on. If it says `Invalid username or password`, retype the password in **Credentials**; five wrong tries lock the user for a minute (Step 9 B).

### Step 10. The API client `tasks-api`: what replaces "bearer-only"
`tasks-api` is the **resource server**: the backend API that checks tokens. It never signs anyone in; it only exists so that Keycloak has a client ID to put into the `aud` claim of tokens meant for it. Old Keycloak versions had a switch **Bearer only** for exactly this. **It is gone from the admin console and deprecated** (the upgrade notes of 26.7: "a bearer-only client can already be configured by creating an OIDC client without any grants supported"). So you create a client and switch every flow off.

1. Left menu **Clients**, **Create client**.
2. **General settings:** **Client type** `OpenID Connect` (leave), **Client ID** `tasks-api`, **Name** `Tasks API (resource server)`. Click **Next**.
3. **Capability config:** **Client authentication** **On** (a confidential client: if it ever got a token it would need a secret), **Authorization** **Off**. Under **Authentication flow** **untick every box**: the wizard may pre-tick **Standard flow** and **Direct access grants**; **Service accounts roles**, **Implicit flow**, the device grant and CIBA stay off. Click **Next**.
4. **Login settings:** leave every field empty and click **Save**.
5. Open the tab **Client scopes** of `tasks-api`, click the first entry, **tasks-api-dedicated** (the docs call it *Dedicated scope and mappers for this client*), open its tab **Scope** and switch **Full scope allowed** **Off**. Add no roles: this client never gets tokens.

Expected result: **Clients** lists `tasks-api`; on its **Settings** tab **Client authentication** is On and no flow is ticked. **Why this client at all?** The audience mapper of Step 11 picks a client from the list of existing clients.

### Step 11. Four client scopes, and a look at the built-in `roles` scope
A **client scope** is created once for the realm and linked to clients later (Step 12). Create four, one at a time:
1. Left menu **Client scopes**, **Create client scope**.
2. Fill **Name**, **Description**, **Type** and **Include in token scope** from the table. **Type** **None** (it decides whether *new* clients get the scope automatically; we link by hand). **Protocol** `OpenID Connect` (the default). Leave **Display on consent screen**, **Consent screen text** and **Display order** as they are. Click **Save**.

| Name | Description | Type | Include in token scope |
|---|---|---|---|
| `tasks:read` | Read teams, projects, tasks and comments | None | On |
| `tasks:write` | Create and change teams, projects, tasks and comments | None | On |
| `tasks:admin` | Administrative operations such as deleting teams and reading the audit log | None | On |
| `tasks-api-audience` | Adds tasks-api to the aud claim of access tokens | None | Off |

**Include in token scope** decides whether the scope's *name* appears in the token's `scope` claim: the backends read `tasks:read` and the others from there (the docs: "If on, the name of this client scope will be added to the access token property scope"). The three `tasks:` scopes carry no mapper; their only job is to appear in `scope`. `tasks-api-audience` is different: its name is not a permission, so it stays out of `scope`, but it carries a mapper.

**The audience mapper.** Open `tasks-api-audience`, tab **Mappers**, **Configure a new mapper**, choose the mapper type **Audience** (the docs' *Hardcoded audience* recipe). Fill: **Name** `tasks-api-audience`; **Included Client Audience** `tasks-api` (start typing and pick the client of Step 10); leave **Included Custom Audience** empty; **Add to ID token** **Off**; **Add to access token** **On**; **Add to lightweight access token** **Off**; **Add to token introspection** **On**. Click **Save**. Result: every access token for which this scope applies gets `"aud": "tasks-api"`. An API that rejects tokens without its audience cannot be fed a token that was meant for another service (the docs' *Audience support* chapter).

**The built-in `roles` scope.** Where do the roles in the token come from? Open **Client scopes**, click `roles`, tab **Mappers**, click **realm roles**. Read the settings (do not change them): **Token Claim Name** `realm_access.roles`, **Multivalued** On, **Add to access token** On. That is the whole secret of the roles claim: the **realm roles** mapper writes the user's realm roles into the claim `realm_access.roles`, which is exactly where the Tasks and Teams backends look. Two more facts from the docs: `roles` is a *realm default* client scope, so every new client gets it as a default scope; and it is not added to the token's `scope` claim (its **Include in token scope** is off). The mapper **audience resolve** next to it adds audiences for clients whose roles are in the token (here none).

### Step 12. The public client `tasks-web` (worked example)
This is the longest step; Step 13 repeats it twice with different values.

1. Left menu **Clients**, **Create client**.
2. **General settings:** **Client type** `OpenID Connect`, **Client ID** `tasks-web`, **Name** `Tasks web client (Angular or React)`. Click **Next**.
3. **Capability config:** **Client authentication** **Off** (this makes it a **public** client: the browser app has no secret). **Authorization** Off. **Authentication flow:** tick **Standard flow** only (this is the authorization code flow); untick **Direct access grants** (the password grant, ticked by default) and keep **Implicit flow**, **OAuth 2.0 Device Authorization Grant** and **OIDC CIBA Grant** unticked. If the page shows **PKCE Method**, choose **S256** (the docs list it under *Capability config*; where exactly the wizard puts it is not confirmed, see point 5). Click **Next**.
4. **Login settings:** leave **Root URL** and **Home URL** empty. **Valid redirect URIs:** type `http://localhost:4200/auth/callback`, click the **+** or **Add valid redirect URIs** link under the box to get a second box and type `http://localhost:5173/auth/callback`. **Valid post logout redirect URIs:** `http://localhost:4200/login` and `http://localhost:5173/login`. **Web origins:** `http://localhost:4200` and `http://localhost:5173`. Click **Save**. If the wizard does not show a field, you set it on the **Settings** tab in the next point.
5. **Check the Settings tab.** The page of `tasks-web` opens. Under **Access settings** the three lists must hold exactly the addresses above. Under **Capability config** **Client authentication** is Off, **Standard flow** is the only ticked flow and **PKCE Method** is **S256**: if it is blank, select **S256** and click **Save**. (A blank PKCE method means "Keycloak does not apply PKCE unless the client sends the parameters", the docs say: PKCE would still work but not be *required*. **S256** makes Keycloak require it.)
6. **Link the client scopes.** Tab **Client scopes**. The list shows `tasks-web-dedicated` first, then the scopes the client got by itself from the realm defaults: typically `acr`, `basic`, `email`, `profile`, `roles`, `web-origins` (the exact list is not confirmed in the docs; `roles` must be there, the capstone realm lists the same ones). Click **Add client scope**, tick `tasks:read`, `tasks:write` and `tasks-api-audience`, click the **Add** drop-down and choose **Default**. Click **Add client scope** again, tick `tasks:admin`, **Add** and choose **Optional**. Why: *default* scopes are applied to every token whatever the `scope` parameter says (the docs: "the Mappers and Role Scope Mappings are always applied, regardless of the value used for the scope parameter"), so web users always get read, write and the audience; *optional* ones only when the app asks, so an everyday token cannot use the admin routes.
7. **Limit the roles.** Click `tasks-web-dedicated`, open its tab **Scope**, switch **Full scope allowed** **Off**, click **Assign role**, use the filter drop-down to show **realm roles**, tick `admin` and `member`, click **Assign**. Expected result: the tab lists the role scope mappings `admin` and `member`. Why: by default, the docs say, each client gets *all* the role mappings of a user; the **Full Scope Allowed** switch is **deprecated** (26.8 upgrade notes: "every access token contains all roles the authenticated user holds ... You should disable Full Scope Allowed on every client and explicitly configure the required role scope mappings"). With it off, the roles in a token are the **intersection** of the user's roles and the client's role scope mappings: only `admin` or `member` reach the token, not Keycloak's technical roles.

Expected result: **Clients** lists `tasks-api` and `tasks-web`. If you want a second look at the whole client at once, Step 14 shows the token it produces.

### Step 13. `tasks-mobile` and `tasks-desktop` (the same steps, different values)
Both clients are created exactly like `tasks-web` in Step 12: points 1 to 7, in the same order, with the same choices (public client, **Standard flow** only, **PKCE Method** **S256**, link `tasks:read`, `tasks:write` and `tasks-api-audience` as **Default** and `tasks:admin` as **Optional**, **Full scope allowed** **Off** with the role scope mappings `admin` and `member`). **Only these values differ** (they are also in the plan):

| Point | `tasks-mobile` | `tasks-desktop` |
|---|---|---|
| 2: **Client ID** and **Name** | `tasks-mobile`, `Tasks mobile client (Flutter)` | `tasks-desktop`, `Tasks desktop client (C and C++)` |
| 4: **Valid redirect URIs** | one entry: `com.code101.tasks:/oauth2redirect` (a private URL scheme that the phone app registers with the operating system; RFC 8252 recommends reverse-domain schemes) | one entry: `http://127.0.0.1/*` (see below) |
| 4: **Valid post logout redirect URIs** | one entry: `com.code101.tasks:/logout` | none |
| 4: **Web origins** | none | none |
| 6 and 7: dedicated scope name | `tasks-mobile-dedicated` | `tasks-desktop-dedicated` |

**Why `http://127.0.0.1/*` has no port.** A desktop app listens on the loopback address `127.0.0.1` on a port the operating system picks at every start (RFC 8252 section 7.3, "native apps"), so its redirect address is `http://127.0.0.1:<port>/callback` with an unknown port. Keycloak's admin guide does **not** describe this case. The source code does: in `RedirectUtils.java` (tag 26.8.2, read, not run) a redirect with the scheme `http` and the host `127.0.0.1`, `localhost` or `[::1]` that does not match is checked once more with the port replaced by the default port 80, so a registered `http://127.0.0.1/*` accepts any port. The desktop capstones rely on exactly this entry and their chapter reports a real run that worked (the lesson `03-auth-pkce` of `capstones/desktop-c`, which imports `keycloak/tasks-desktop-client.json`). The path part is still matched, so a redirect to another host, or to `localhost`, is refused. The `*` lets the path vary; the apps use `/callback`. It is the loosest entry of this lesson: it is acceptable only because loopback addresses cannot be reached from the network.

**Optional: a fifth client, `tasks-smoke`, for scripts only.** The capstone realm has a client with the password grant so that unattended scripts can get tokens. A real app **never** does this: the app would handle the user's password. Create it only if you want to fetch tokens from a script in Step 17. Same wizard as Step 12 with these differences: **Client ID** `tasks-smoke`, **Name** `Smoke script only (password grant)`; **Capability config:** **Client authentication** Off, tick **Direct access grants** only and **untick Standard flow**; no redirect addresses; link `tasks:read`, `tasks:write`, `tasks:admin` and `tasks-api-audience` all as **Default**; **Full scope allowed** Off with `admin` and `member` mapped. Delete it again in Step 20 (the whole lab goes anyway).

### Step 14. See the token without a browser: Evaluate (predict first)
Keycloak can show you the token it *would* issue. Open **Clients**, click `tasks-web`, tab **Client scopes**, the sub-tab **Evaluate** (the docs' *Evaluating client scopes*).

**Predict** before you look: for `alice` with no optional scope selected, (a) which roles does the access token carry, (b) what is `aud`, (c) is the word `tasks:admin` in `scope`?

Now evaluate. In the field for the **user** (the docs: "simulate how the access token ... issued to this client looks for a particular selected user") type `alice` and pick her. Leave the optional scopes empty. Open the sub-tab **Generated access token**. Expected result (the shape; the values marked with `<...>` are placeholders, and the order of the claims differs):

```json
{
  "iss": "http://localhost:8180/realms/tasksteams",
  "sub": "<alice's UUID>",
  "aud": "tasks-api",
  "azp": "tasks-web",
  "typ": "Bearer",
  "scope": "<openid, profile, email, tasks:read and tasks:write, in any order>",
  "preferred_username": "alice",
  "email": "alice@tasksteams.test",
  "realm_access": { "roles": ["admin"] }
}
```
(a) `["admin"]`: only the roles that alice has **and** the client may carry. (b) `tasks-api`, added by the default scope `tasks-api-audience`; it is a single string because there is one audience. (c) No: `tasks:admin` is optional. Now add `tasks:admin` in the optional scopes and generate again: `tasks:admin` appears in `scope`. Then pick `bob` instead: `realm_access.roles` is `["member"]`, and **even with `tasks:admin` in the scope, bob's roles still do not contain `admin`**: that is the rule "scope **and** role" of the platform (the scope says what the app may do, the role says what the user may do). If `realm_access` is missing, the role scope mappings of Step 12 point 7 are missing (see Common mistakes).

### Step 15. Read the discovery document and the keys (predict first)
Every OpenID Connect server publishes a **discovery document**: one JSON file with all its addresses. For a Keycloak realm it lives under the realm name:

```text
http://localhost:8180/realms/tasksteams/.well-known/openid-configuration
```
The **JWKS** (JSON Web Key Set) is the list of public keys that verify the signature of tokens. The backends need only three facts: the **issuer**, the **JWKS address**, and the **audience**.

**Predict.** Before you run anything, write down (a) the exact `issuer` value, including the last character, and (b) the `jwks_uri`. Hint: the issuer is built from the fixed `KC_HOSTNAME` of Step 4, the path `/realms/` and the realm name; the docs list the key endpoint as `.../protocol/openid-connect/certs`.

Now create the script. It takes two optional arguments (the base address and the realm name) and prints the two values.

**File: `check-keycloak.ps1`**
```powershell
# Fetches the OpenID discovery document of a Keycloak realm and prints two values.
# Run: powershell -ExecutionPolicy Bypass -File .\check-keycloak.ps1
param(
    [string]$BaseUrl = "http://localhost:8180",
    [string]$Realm = "tasksteams"
)

$ErrorActionPreference = "Stop"

$discoveryUrl = "$BaseUrl/realms/$Realm/.well-known/openid-configuration"
Write-Host "Discovery URL: $discoveryUrl"

$doc = Invoke-RestMethod -Uri $discoveryUrl -TimeoutSec 10

Write-Host "issuer:   $($doc.issuer)"
Write-Host "jwks_uri: $($doc.jwks_uri)"
```
How it works: `param(...)` declares the two arguments with defaults. `$ErrorActionPreference = "Stop"` turns every error into a stop, so a failed download ends the script with a non-zero exit code. `Invoke-RestMethod` downloads the address and turns the JSON into an object, so `$doc.issuer` is the field `issuer`. `-ExecutionPolicy Bypass` applies to this one run only; it changes no machine setting (see Common mistakes for the message you get without it).

For macOS and Linux:

**File: `check-keycloak.sh`**
```bash
#!/usr/bin/env bash
# Fetches the OpenID discovery document of a Keycloak realm and prints two values.
# Run: bash check-keycloak.sh   (optional arguments: base URL, realm name)
set -euo pipefail

BASE_URL="${1:-http://localhost:8180}"
REALM="${2:-tasksteams}"

DISCOVERY_URL="$BASE_URL/realms/$REALM/.well-known/openid-configuration"
echo "Discovery URL: $DISCOVERY_URL"

DOC="$(curl -fsS --max-time 10 "$DISCOVERY_URL")"

echo "issuer:   $(printf '%s' "$DOC" | sed -n 's/.*"issuer" *: *"\([^"]*\)".*/\1/p')"
echo "jwks_uri: $(printf '%s' "$DOC" | sed -n 's/.*"jwks_uri" *: *"\([^"]*\)".*/\1/p')"
```
How it works: `set -euo pipefail` stops at the first error, an unset variable or a failed pipe. `${1:-default}` means "first argument, or the default". `curl -fsS --max-time 10` fails on an HTTP error (`-f`), stays quiet except for errors (`-sS`) and gives up after 10 seconds. The two `sed` commands pull the text between the quotes after `"issuer":` and `"jwks_uri":` (Keycloak sends the JSON without spaces; the pattern allows them anyway); if you have `jq`, `jq -r .issuer` does the same more robustly.

Run it. Windows PowerShell, in `lesson01`:

**Commands — folder: `lesson01`**
```powershell
powershell -ExecutionPolicy Bypass -File .\check-keycloak.ps1
```
macOS and Linux:
```bash
bash check-keycloak.sh
```
Expected output (typical; both routes; not captured):
```text
Discovery URL: http://localhost:8180/realms/tasksteams/.well-known/openid-configuration
issuer:   http://localhost:8180/realms/tasksteams
jwks_uri: http://localhost:8180/realms/tasksteams/protocol/openid-connect/certs
```
Compare with your prediction. Notice that the issuer has **no trailing slash** (the Authentik issuer has one): the backends compare the issuer **character for character**, so `.../tasksteams/` is a different issuer. Notice also `localhost` and the port: the issuer comes from `KC_HOSTNAME`, not from the address you typed. As an experiment, run `bash check-keycloak.sh http://127.0.0.1:8180` (Windows: `.\check-keycloak.ps1 -BaseUrl http://127.0.0.1:8180`): the issuer should still say `localhost`, because the hostname is fixed. The `jwks_uri` and the other *backend* endpoints, however, are resolved from the request when `KC_HOSTNAME_BACKCHANNEL_DYNAMIC` is on (the hostname guide), so they should now say `127.0.0.1`: that is how a backend inside Docker gets `http://keycloak:8080/...` addresses while tokens keep the public issuer. (Both effects are from the docs, not run.)

Other values you can read from the same document (the docs' *OIDC URI endpoints*): all under `http://localhost:8180/realms/tasksteams/protocol/openid-connect/` the endpoints `auth` (authorization), `token`, `userinfo`, `logout`, `revoke` and `certs` (the keys). Look at the keys (Windows PowerShell, then macOS and Linux):

```powershell
Invoke-RestMethod http://localhost:8180/realms/tasksteams/protocol/openid-connect/certs | ConvertTo-Json -Depth 5
```
```bash
curl -fsS http://localhost:8180/realms/tasksteams/protocol/openid-connect/certs
```
Expected result (typical): JSON with a list `keys`; each key has `kty` (`RSA`), a key id `kid`, `use` (`sig` for the signing key, and typically a second RSA key with `use` `enc` for encryption), the algorithm `alg` (`RS256` for the signing key) and the public numbers `n` and `e`. A **public** key list is safe to expose; the private keys stay in Keycloak (the realm's keys are generated at realm creation; you can see them under **Realm settings**, tab **Keys**).

### Step 16. Optional: get a real token by hand
Skip this step if you are short of time; it shows what the clients do. You play the client app `tasks-web` with the PKCE example pair of RFC 7636 Appendix B (public, fine for practice; a real app makes a new random verifier every time).

```mermaid
sequenceDiagram
    autonumber
    actor U as Alice in a private window
    participant C as Client app
    participant K as Keycloak realm tasksteams
    participant B as Backend API
    C->>C: make code_verifier, code_challenge as S256 of it, and state
    C->>K: open the auth endpoint with client_id, redirect_uri, scope, state, code_challenge
    K->>U: login page of the realm
    U->>K: user name and password
    K->>C: redirect to redirect_uri with code and state
    C->>K: POST token endpoint with code, code_verifier and client_id, no secret
    K->>C: access token as a signed JWT, a refresh token and an ID token
    C->>B: API call with Authorization Bearer access token
    B->>K: GET the JWKS once, then cached
    B->>B: check signature, iss, aud, exp, scope and role
```
**1. Open the authorization address** in the private window (one line; `%3A` and `%2F` are escaped `:` and `/`):

```text
http://localhost:8180/realms/tasksteams/protocol/openid-connect/auth?client_id=tasks-web&redirect_uri=http%3A%2F%2Flocalhost%3A5173%2Fauth%2Fcallback&response_type=code&scope=openid%20profile%20tasks%3Aread%20tasks%3Awrite&state=k3J9xQ&code_challenge=E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM&code_challenge_method=S256
```
Sign in as `alice`. The browser is redirected to `http://localhost:5173/auth/callback?...` with the parameters `state` and `code` (Keycloak adds more, such as `session_state` and `iss`; their order can differ). Nothing listens there, so the browser shows a connection error. That is fine: **copy the value after `code=`** from the address bar, up to the next `&` or to the end. It is valid for about one minute (the realm's *Client login timeout*), so do the next part at once. If you see a Keycloak page with `Invalid parameter: redirect_uri` instead, a redirect address of Step 12 is wrong; `Client not found` means a wrong `client_id`.

**2. Exchange the code for a token and read it.** Windows PowerShell:

```powershell
$code = Read-Host "Paste the code from the address bar"
$token = Invoke-RestMethod -Method Post -Uri "http://localhost:8180/realms/tasksteams/protocol/openid-connect/token" -Body @{
    grant_type    = "authorization_code"
    client_id     = "tasks-web"
    code          = $code
    redirect_uri  = "http://localhost:5173/auth/callback"
    code_verifier = "dBjftJeZ4CVP-mB92K27uhbUJU1p1r_wW1gFWFOEjXk"
}
$part = $token.access_token.Split(".")[1].Replace("-", "+").Replace("_", "/")
while ($part.Length % 4) { $part += "=" }
[Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($part)) | ConvertFrom-Json | ConvertTo-Json -Depth 5
```
macOS and Linux (needs `python3` only to decode):

```bash
read -r -p "Paste the code from the address bar: " CODE
RESPONSE="$(curl -sS -X POST http://localhost:8180/realms/tasksteams/protocol/openid-connect/token \
  -d grant_type=authorization_code \
  -d client_id=tasks-web \
  -d "code=$CODE" \
  -d redirect_uri=http://localhost:5173/auth/callback \
  -d code_verifier=dBjftJeZ4CVP-mB92K27uhbUJU1p1r_wW1gFWFOEjXk)"
printf '%s' "$RESPONSE" | python3 -c "import sys,json,base64; p=json.load(sys.stdin)['access_token'].split('.')[1]; print(json.dumps(json.loads(base64.urlsafe_b64decode(p+'='*(-len(p)%4))), indent=2))"
```
Notice what is **missing**: there is no `client_secret`. The request body is the one of the primer; only the addresses differ. The access token is a JWT; the three parts are separated by dots and the middle part (the payload) is base64url text, which is **not encryption**: anyone can read it.

**Predict**, then compare: which value does `realm_access.roles` have for alice, what is `aud`, and what is `exp - iat`? The decoded payload looks like the one of Step 14, plus the time claims. The shape comes from the docs and the capstone's chapter; the values are placeholders, not a capture:

```json
{
  "iss": "http://localhost:8180/realms/tasksteams",
  "sub": "<the user's UUID>",
  "aud": "tasks-api",
  "azp": "tasks-web",
  "exp": "<issue time + 300 seconds>",
  "iat": "<issue time>",
  "typ": "Bearer",
  "scope": "<openid, profile, email, tasks:read and tasks:write, in any order>",
  "preferred_username": "alice",
  "email": "alice@tasksteams.test",
  "realm_access": { "roles": ["admin"] }
}
```
Real tokens carry more claims (for example `jti`, `sid`, `auth_time`, `session_state`). Checks to make: `iss` has **no** trailing slash; `aud` is `tasks-api`, not the client `tasks-web`; `exp - iat` is 300 because of Step 9 A; `sub` looks like a UUID; `scope` contains `tasks:read`. Then **break the proof on purpose**: get a new code (part 1) and send the request again with one character of `code_verifier` changed. Keycloak should refuse with an `invalid_grant` error (typical, wording about PKCE verification): the code is useless without the right verifier. If `roles` is missing, see Common mistakes.

### Step 17. Point a Tasks and Teams backend and client at your realm
**Diagram 3: Tasks and Teams with your realm.** Open [diagrams/101-01-swap-topology.drawio](../../diagrams/101-01-swap-topology.drawio) (same viewer as Diagram 1). How to read it:
- Clients (blue; run any one) sign the user in at Keycloak (yellow, `localhost:8180`, realm `tasksteams`) with the authorization code and PKCE, then call the backend API (green, `localhost:8000`) with the access token as a bearer token.
- The API never calls Keycloak per request; it fetches the public signing keys (JWKS) from Keycloak and checks every token itself, then reads and writes PostgreSQL.
- The dashed grey box is the other Keycloak of the course (the shared stack or a capstone), which uses the same port: run only one.

Here the lesson differs from its Authentik sister: **there is nothing to swap.** You chose the realm name, the hostname, the port, the audience and the role claim so that they equal what the capstones expect. The capstone backends and clients already hold exactly these values; with your realm running instead of the imported one they simply work. This step shows where the values are, so you can verify, and what to do if a backend was pointed somewhere else.

**Before you start this step:** Keycloak runs (Step 6), Steps 9 to 13 are done, and you have run Step 14 or 16.

**Part A. The three backend settings.** The values; pick the lines of **one** backend.

**File: `backend-env-keycloak.example`**
```dotenv
# Token settings of the Tasks and Teams backends when your hand-built realm "tasksteams" is the identity provider.
# These are the values the capstone backends already use, so neither code nor values change.
# Use the lines of ONE backend.
# The issuer is written with "localhost" and without a trailing slash, exactly as it appears in the token.
# The key address uses 127.0.0.1 because the keys are public and do not depend on the host name.

# Python and Rust backends
TOKEN_ISSUER=http://localhost:8180/realms/tasksteams
TOKEN_AUDIENCE=tasks-api
JWKS_URL=http://127.0.0.1:8180/realms/tasksteams/protocol/openid-connect/certs

# Go backend
KEYCLOAK_ISSUER=http://localhost:8180/realms/tasksteams
KEYCLOAK_AUDIENCE=tasks-api
KEYCLOAK_JWKS_URL=http://127.0.0.1:8180/realms/tasksteams/protocol/openid-connect/certs

# ASP.NET backend
Auth__Issuer=http://localhost:8180/realms/tasksteams
Auth__MetadataAddress=http://127.0.0.1:8180/realms/tasksteams/.well-known/openid-configuration
Auth__Audience=tasks-api
Auth__RequireHttpsMetadata=false
```
The variable names are the ones the backends read (`TOKEN_ISSUER`, `TOKEN_AUDIENCE`, `JWKS_URL` in the Python and Rust configuration; `KEYCLOAK_ISSUER`, `KEYCLOAK_AUDIENCE`, `KEYCLOAK_JWKS_URL` in the Go configuration; `Auth__Issuer` and the others in the ASP.NET `Auth` section) and the values are the defaults of the capstones' `.env.example` files, Go `internal/config/config.go` and ASP.NET `appsettings.json`. Why the issuer says `localhost` and the key address says `127.0.0.1`: the issuer is a **name** that must match the token, the key address is a **place** to fetch from.

**A1. The API runs on your computer** (`uvicorn`, `cargo run`, `go run`, `dotnet run`, as in your backend's run chapter). Check that the three values are set where that chapter set them; correct them if you pointed the backend at another provider, then stop the API with `Ctrl+C` and start it again:

| Backend | Where the three values live |
|---|---|
| Python, Rust | the lines `TOKEN_ISSUER`, `TOKEN_AUDIENCE`, `JWKS_URL` in the file `.env` of the backend project (copied from `.env.example`) |
| Go | environment variables of the terminal that runs the API (the defaults already equal these). Windows PowerShell: `$env:KEYCLOAK_ISSUER = "http://localhost:8180/realms/tasksteams"` and the same form for the other two. macOS and Linux: `export KEYCLOAK_ISSUER=http://localhost:8180/realms/tasksteams` and the other two |
| ASP.NET | the section `Auth` of `src/TasksApi/appsettings.json` (keys `Issuer`, `MetadataAddress`, `Audience`, `RequireHttpsMetadata`), or the environment variables `Auth__Issuer` and the others (these win over the file) |

**A2. The API runs in a container** (the backend's `docker compose` with `docker-compose.override.yml`). The override file of the capstones already says `http://keycloak:8080/...` for the key address and keeps the issuer `http://localhost:8180/...`, which is what your lab provides: the Compose service of your lab is *also* called `keycloak` and listens on 8080 inside. Only two things must change, because the capstone brings its **own** Keycloak, which would collide with your lab on port 8180:
1. Join the lab's network. Open `docker-compose.override.yml` in the backend project folder. In the service `api` replace the two lines
```yaml
    networks:
      - tasksteams
```
with
```yaml
    networks:
      - tasksteams
      - keycloaklab
```
2. At the very end of the file (column 0) add:
```yaml
networks:
  keycloaklab:
    name: code101-keycloak_default
    external: true
```
3. Start only the database and the API, **not** the capstone's own Keycloak (stop the shared-stack Keycloak first if it runs): `docker compose up -d db` and then `docker compose up -d --no-deps --build api` in the backend project folder (the Go, Rust and ASP.NET overrides make `api` wait for the capstone Keycloak; `--no-deps` skips that wait). The container now sits on your lab network too, where Keycloak is reachable as `http://keycloak:8080`. For ASP.NET, which reads the discovery document from that address, the `issuer` inside it stays `http://localhost:8180/realms/tasksteams` and the `jwks_uri` points at `http://keycloak:8080/...` because of `KC_HOSTNAME_BACKCHANNEL_DYNAMIC` (docs; not run).

**Part B. Check the backend with a real token.** The capstone's `conformance.py` obtains its tokens with the password grant for fixed user ids that the seed data knows (alice `a11ce000-0000-4000-8000-000000000001`); users made by hand get random ids, so some checks of that script cannot pass with your realm, and it is not your proof here. Use the token of Step 16 (valid for 5 minutes; run Step 16 again if it has expired). Windows PowerShell, in the same window as Step 16 (where `$token` exists):

```powershell
Invoke-RestMethod http://localhost:8000/v1/me -Headers @{ Authorization = "Bearer $($token.access_token)" } | ConvertTo-Json -Depth 5
```
macOS and Linux, in the same shell as Step 16 (where `RESPONSE` exists):
```bash
ACCESS="$(printf '%s' "$RESPONSE" | python3 -c "import sys,json; print(json.load(sys.stdin)['access_token'])")"
curl -fsS http://localhost:8000/v1/me -H "Authorization: Bearer $ACCESS"
```
Expected result (typical): JSON with `username` `alice`, `roles` `["admin"]` and `scopes` `["tasks:read","tasks:write"]`. Typical failures: `401` with a log line about the issuer or audience means a value of Part A is wrong (compare with Step 15); `401` and a connection error to the keys means the API cannot reach the JWKS address (A2); `403` means the token lacks a scope.

If you created `tasks-smoke` in Step 13 you can fetch a token without a browser (password grant; scripts only). Windows PowerShell: `$token = Invoke-RestMethod -Method Post -Uri "http://localhost:8180/realms/tasksteams/protocol/openid-connect/token" -Body @{ grant_type = "password"; client_id = "tasks-smoke"; username = "alice"; password = (Read-Host "alice's password"); scope = "openid tasks:read tasks:write tasks:admin" }` and then the first command of Part B. macOS and Linux: `RESPONSE="$(curl -sS -X POST http://localhost:8180/realms/tasksteams/protocol/openid-connect/token -d grant_type=password -d client_id=tasks-smoke -d username=alice --data-urlencode "password=<alice's password>" --data-urlencode "scope=openid tasks:read tasks:write tasks:admin")"` and then the two commands of Part B.

**Part C. The clients.** The redirect addresses are the ones you registered in Steps 12 and 13. The capstone clients already hold the right issuer, client ID and scopes, so **no edit is needed**; the table says where to look, and what must exist in your realm for it to work (paths are relative to the client project; the final phase of each capstone has the files):

| Client | Where the settings live | The values it already holds | What your realm provides |
|---|---|---|---|
| Angular (`web-angular`) | `src/environments/environment.development.ts` and `src/environments/environment.ts` | `issuer: 'http://localhost:8180/realms/tasksteams'`, `clientId: 'tasks-web'`, `scopes: 'openid profile email tasks:read tasks:write'` (the app adds `tasks:admin` for admin sign-ins) | `tasks-web`, callback `http://localhost:4200/auth/callback`, post logout `http://localhost:4200/login`, web origin `http://localhost:4200`, optional scope `tasks:admin` |
| React (`web-react`) | the file `.env` (copied from `.env.example`): `VITE_OIDC_AUTHORITY=http://localhost:8180/realms/tasksteams` and `VITE_OIDC_CLIENT_ID=tasks-web`; `src/config.ts` for the scopes | the same issuer, client and scopes | `tasks-web`, callback `http://localhost:5173/auth/callback`, post logout `http://localhost:5173/login`, web origin `http://localhost:5173` |
| Flutter (`mobile-flutter`) | `config/dev.json` and `config/usb.json` | `"OIDC_ISSUER": "http://localhost:8180/realms/tasksteams"`, `"OIDC_CLIENT_ID": "tasks-mobile"`, `"OIDC_REDIRECT_URI": "com.code101.tasks:/oauth2redirect"`, `"OIDC_LOGOUT_URI": "com.code101.tasks:/logout"`. On an Android phone keep the capstone's `adb reverse tcp:8180 tcp:8180`, so `localhost:8180` inside the phone reaches your lab | `tasks-mobile` with exactly these two addresses |
| C desktop (`desktop-c`) | environment variables `TASKS_OIDC_ISSUER` and `TASKS_OIDC_CLIENT`, defaults in `src/config.h` | issuer `http://localhost:8180/realms/tasksteams`, client `tasks-desktop`, scopes `openid profile email tasks:read tasks:write` | `tasks-desktop` with `http://127.0.0.1/*` |
| C++ desktop (`desktop-cpp`) | environment variable `OIDC_ISSUER`, defaults in `src/core/Config.hpp` | the same issuer, `clientId{"tasks-desktop"}` and the same scopes | `tasks-desktop` with `http://127.0.0.1/*` |

Sign in with **your** users (alice, bob, carol of Step 9), with the passwords you chose. Nothing in a client has to ask for the `roles` scope or the audience: they are *default* scopes (Step 12), applied whatever the app sends.

What differs from Authentik, in one table (the Authentik side is in its lesson, step 15):

| Topic | Keycloak (this lesson and the capstones) | Authentik (the other lesson) |
|---|---|---|
| Issuer | `http://localhost:8180/realms/tasksteams`, fixed by `KC_HOSTNAME`, **no** trailing slash | `http://localhost:9000/application/o/tasks-teams/`, built from the request address, **trailing slash** |
| Discovery document | `/realms/tasksteams/.well-known/openid-configuration` | `/application/o/tasks-teams/.well-known/openid-configuration` |
| Authorize and token endpoints | inside the realm path | global: `/application/o/authorize/` and `/application/o/token/` |
| JWKS | `/realms/tasksteams/protocol/openid-connect/certs` | `/application/o/tasks-teams/jwks/` |
| Audience `aud` | `tasks-api`, added by an **Audience** mapper | the provider's client ID (`tasks-clients`) |
| Role claim | `realm_access.roles`, written by the built-in `roles` scope; a default scope, so always applied | none by default; a scope mapping you write (`roles` and a Keycloak-shaped `realm_access.roles`), which the client must request |
| Scopes the app did not ask for | **default** client scopes are always applied | only the scopes the client requested |
| `sub` | the user's UUID by default | a hashed id by default; set Subject mode to the user UUID |
| PKCE | a client setting (**PKCE Method** S256) makes it required | not enforced by a switch; the client must send S256 |
| Loopback redirect (desktop) | `http://127.0.0.1/*` matches any port (source, not in the admin guide) | a Regex redirect entry such as `http://127\.0\.0\.1:\d+/callback` |
| Setup as code | realm export and import (Step 18), `--import-realm` at start | blueprints, the API or the admin interface |

Two honest caveats. **First**, the platform's seed data gives alice, bob and carol fixed user ids from the capstone realm file; Keycloak generates its own UUIDs for users made in the console, and the backend creates the user row on first use (requirement R-03), so team memberships of the seed data will not belong to your users. Create a team first. **Second**, we did not run any backend or client against this realm: Parts A to C are derived from reading the capstone files and the Keycloak documentation, and the `/v1/me` check of Part B is your proof.

### Step 18. Export what you built
Everything you clicked lives in the PostgreSQL volume and disappears with `down -v`. Keycloak can write a realm to JSON, and the same JSON format is what the capstone imports. Two ways exist; the official *Importing and exporting realms* guide describes both and their limits.

**Way 1: the admin console (partial export).** **Realm settings**, point to the **Action** menu in the top right corner, choose **Partial export**, switch **Include groups and roles** and **Include clients** on (the labels of these two switches are not confirmed in the docs; the docs say a list of resources appears), click **Export**. The browser saves a file called `realm-export.json` (the docs give that name). Limits from the docs: users are **not** exported this way, all secrets are masked with `*`, and "realms exported from the Admin Console are not suitable for backups or data transfer between servers".

**Way 2: the command line (`kc.sh export`).** The docs: the `export` command is a server launch that exports and exits; it "is not designed to be run from the same machine as a running server instance" and all Keycloak nodes should be stopped first. So stop the server container, run a one-off container from the same service (it gets the same environment, so it finds the same database), copy the result out and start the server again. Folder `lesson01`; the same on Windows PowerShell, macOS and Linux:

**Commands — folder: `lesson01`**
```text
docker compose -p code101-keycloak stop keycloak
docker compose -p code101-keycloak run --no-deps --name code101-keycloak-export keycloak export --dir /tmp/export --realm tasksteams --users skip
docker cp code101-keycloak-export:/tmp/export ./export
docker rm code101-keycloak-export
docker compose -p code101-keycloak start keycloak
```
What each line does: `stop keycloak` stops only the server (the database keeps running). `run --no-deps --name ... keycloak export ...` starts one extra container of the `keycloak` service; words after the service name replace `command: ["start"]`, so it runs `kc.sh export --dir /tmp/export --realm tasksteams --users skip` (one realm, users skipped; the other values of `--users` are `different_files`, the default, `realm_file` and `same_file`). `--no-deps` does not start PostgreSQL again (it is running). `docker cp` copies the folder out of the stopped container into `export` next to your compose file. `docker rm` removes the one-off container. `start keycloak` brings the server back (wait for the check of Step 6). The one-off container first re-builds Keycloak like the first start, so expect a delay. Typical result: a folder `export` with the file `tasksteams-realm.json` (the docs' naming rule is `<realm name>-realm.json`). **Do not** use `--users realm_file` for a file you share: it would contain the password hashes of your users.

**Read it.** List your clients from the export. Windows PowerShell:

```powershell
(Get-Content .\export\tasksteams-realm.json -Raw | ConvertFrom-Json).clients | Select-Object clientId, publicClient, fullScopeAllowed
```
macOS and Linux:
```bash
python3 -c "import json; d=json.load(open('export/tasksteams-realm.json')); [print(c['clientId'], c.get('publicClient'), c.get('fullScopeAllowed')) for c in d['clients']]"
```
Typical result: Keycloak's built-in clients (`account`, `account-console`, `admin-cli`, `broker`, `realm-management`, `security-admin-console`) and yours, in any order, with `tasks-web`, `tasks-mobile` and `tasks-desktop` public and `fullScopeAllowed` false, and `tasks-api` not public.

**Compare it with the capstone's realm file.** Open `capstones/platform/source/phase-3-identity/03-keycloak-identity/code/keycloak/realm-tasksteams.json` in your clone (the platform chapter 03 explains it part by part; **do not copy it here**: look). What you should find:

| Topic | Capstone file | Your export |
|---|---|---|
| Realm, roles, scope names, audience mapper, `S256` | `realm`, `roles.realm`, `clientScopes`, `pkce.code.challenge.method: S256`, the mapper `oidc-audience-mapper` with `included.client.audience: tasks-api` | the same names and values, in a longer form (Keycloak writes every default) |
| Web redirect addresses | wildcards `http://localhost:4200/*` and `http://localhost:5173/*` | exact `.../auth/callback` addresses (Step 12) |
| `fullScopeAllowed` | `true` for the web, mobile and smoke clients | `false` for all, with the role scope mappings (look for `scopeMappings` or `roles` entries in the export) |
| Built-in client scopes | written out in full, because importing `clientScopes` replaces Keycloak's built-ins (the capstone's *Common mistakes* explain) | exported as they are in your realm |
| Users | three users with fixed ids `a11ce000-...` and plain passwords | none (`--users skip`); in the database your users have random ids |
| Clients | `tasks-web`, `tasks-mobile`, `tasks-api`, `tasks-smoke` | `tasks-web`, `tasks-mobile`, `tasks-desktop`, `tasks-api` (the capstone's desktop client is imported separately from `tasks-desktop-client.json`) |
| Settings you did not touch | listed explicitly, for example `registrationAllowed: false`, the session timeouts | whatever the defaults are; **check them** before you rely on the export |

That is the idea behind *realm as code*: the file is the reviewable, repeatable version of what you clicked. To start a fresh Keycloak from such a file, mount it into `/opt/keycloak/data/import` and add `--import-realm` (it imports only when the realm does not exist yet), as the capstone does; [guide 03, realm as code](../../guide/03-realm-as-code.md) covers this. Keep your export only while you practise: it describes your realm, and the docs say CLI exports, not admin console exports, are the ones suited for moving a realm between servers.

### Step 19. Security hardening checklist
This lesson ran on a laptop with practice data. Before an instance holds real people, work through this list (sources: the *Configuring Keycloak for production*, *Configuring the hostname (v2)*, *Bootstrapping and recovering an admin account*, *Importing and exporting realms*, *Running Keycloak in a container* and *Configuring the database* guides, the Server Administration Guide and the upgrading notes of 26.7 and 26.8).

| # | Item | What to do |
|---|---|---|
| 1 | **Replace the temporary admin** | `kcadmin` is a *temporary* account by design (the docs: it "should exist only for the duration necessary" and must be removed manually). In the `master` realm create a named user per administrator (**Users**, **Create new user**, **Credentials**, **Role mapping**, give the realm role `admin`), require a second factor, sign in as the new user and delete `kcadmin`. Do not create applications or users in `master`. |
| 2 | **HTTPS and a fixed hostname** | Remove `KC_HTTP_ENABLED` or keep it reachable only from your reverse proxy; set `KC_HOSTNAME` to the public `https://...` address; use `proxy-headers` only behind a proxy that sets and overwrites the forwarded headers. Consider `hostname-admin`: the docs recommend exposing the admin console and API on a different hostname or path and blocking them at the proxy. Never use `hostname-strict=false` unless the proxy guarantees the host headers. Tokens and cookies must never travel over plain HTTP. |
| 3 | **Secret handling** | `PG_PASS` and `KEYCLOAK_ADMIN_PASSWORD` live only in `.env` or a secret store, never in Git, screenshots or chats. Public clients have no secret by design, so do not invent one. Do not put real values into `KC_` variables of a file you commit. |
| 4 | **Backups of the PostgreSQL volume** | The database holds everything. Back up with PostgreSQL tools (`pg_dump`) and keep the copy elsewhere. **Test a restore.** Realm exports are not a backup: the docs say consistency is not guaranteed unless all nodes are stopped, and exports omit events, persisted sessions and revoked tokens. |
| 5 | **MFA** | Make **Configure OTP** or a WebAuthn requirement a *default required action* (Server Administration Guide, *Authentication*, *Required actions*; the exact labels are not confirmed here) and require it for every administrator. |
| 6 | **Rate limiting and events** | Keep brute force detection on (Step 9 B), also limit requests on the reverse proxy, and switch on **Events** under **Realm settings** to see failed sign-ins. |
| 7 | **Upgrade policy** | Pin the tag (and, for production, the digest). Read the *Upgrading* notes of **every** version between yours and the target (for example the notes of 26.7 and 26.8 below). Back up the database first. Then `docker compose pull` and `docker compose up -d`. Plan to restore the backup rather than to downgrade. |
| 8 | **Least privilege in clients** | Exact redirect URIs (the docs: wildcards are for a path suffix only; `*` alone "do not use in production"); implicit and direct grants off; **Full scope allowed off with role scope mappings** (deprecated switch since 26.8; a client policy with the `full-scope-disabled` executor enforces it for all new and changed clients); **PKCE Method S256** on every public client; short access tokens; scope and role checks in the backend (a scope is what the app may do, a role is what the user may do). The loopback entry `http://127.0.0.1/*` of the desktop client is a conscious exception. |
| 9 | **Account hygiene** | Leave self-registration off unless you need it; set **Require SSL** of the realm to **All requests** in production; review the default roles of the realm; delete unused clients, such as `tasks-smoke`; keep the management port 9000 off the public network. |

A backup example for this lesson's stack. It dumps inside the database container and copies the file out (this avoids PowerShell 5.1 writing a redirected file as UTF-16, which would corrupt a binary dump). Not run:

```text
docker compose -p code101-keycloak exec postgres pg_dump -U keycloak -d keycloak -Fc -f /tmp/keycloak.dump
docker compose -p code101-keycloak cp postgres:/tmp/keycloak.dump ./keycloak.dump
```
To restore into an empty database, stop `keycloak` first (`docker compose -p code101-keycloak stop keycloak`), run `pg_restore` with the same user and database from the file, and start it again. Practice this on a throwaway project before you need it. Two facts from the upgrade notes of 26.7 and 26.8 that this lesson already follows: the switch **Bearer only** is deprecated (use a client without flows, Step 10), and **Full scope allowed** is deprecated (Step 12).

### Step 20. Clean up
Keycloak is a **temporary** lab. If you did Step 17 with a backend container, first stop that backend from its own project folder (`docker compose down -v --remove-orphans`), otherwise Docker cannot remove the lab network while the API container is attached to it (typical message: `network ... has active endpoints`), and undo your edits of `docker-compose.override.yml`. Then, from `lesson01`, remove the containers, the network **and the volume** of this project (`-v` deletes the database: your realm, users and clients are gone; you exported them in Step 18 if you wanted them):

**Commands — folder: `lesson01`**
```text
docker compose -p code101-keycloak down -v --remove-orphans
```
Check that nothing is left (each command should list only the header line):

```text
docker ps -a --filter "label=com.docker.compose.project=code101-keycloak"
docker volume ls --filter "label=com.docker.compose.project=code101-keycloak"
```
If the one-off export container of Step 18 is still there (`docker ps -a` lists `code101-keycloak-export`), remove it with `docker rm code101-keycloak-export`. Delete the files you created if you do not want to keep them: Windows `Remove-Item .env; Remove-Item -Recurse export` (and the downloaded `realm-export.json`), macOS and Linux `rm .env; rm -r export`. The images stay on disk as a cache. **Keep `quay.io/keycloak/keycloak:26.8.2` and `postgres:16-alpine` if you use the capstones: they start the same Keycloak image.** To free the space otherwise: `docker image rm quay.io/keycloak/keycloak:26.8.2 postgres:16-alpine` (if Docker says an image is in use or unknown, ignore it). **Do not use a global prune** to clean up one lesson.

## Run it
The whole lab again in a few commands, once you have the files (folder `lesson01`; Windows PowerShell and macOS/Linux are identical unless noted):

```text
docker compose -p code101-keycloak config -q
docker compose -p code101-keycloak up -d
docker compose -p code101-keycloak ps --format "table {{.Service}}\t{{.Status}}"
```
Windows: `(Invoke-WebRequest -UseBasicParsing http://localhost:8180/realms/master/.well-known/openid-configuration).StatusCode`; macOS and Linux: `curl -s -o /dev/null -w "%{http_code}\n" http://localhost:8180/realms/master/.well-known/openid-configuration`. Expected output: `200`. Then, after the configuration of Steps 7 to 13, run `check-keycloak.ps1` or `check-keycloak.sh`. Expected output:
```text
Discovery URL: http://localhost:8180/realms/tasksteams/.well-known/openid-configuration
issuer:   http://localhost:8180/realms/tasksteams
jwks_uri: http://localhost:8180/realms/tasksteams/protocol/openid-connect/certs
```
Last, clean up with `docker compose -p code101-keycloak down -v --remove-orphans`.

## How it works
- **Two containers, one purpose.** The *server* answers browsers and apps and runs the admin console; *PostgreSQL* keeps every realm, user, client and setting. Compose starts the server only after the database healthcheck passes. `start` mode needs three decisions that `start-dev` hides: a database, a hostname and HTTP or HTTPS.
- **The hostname is the issuer.** Keycloak does not guess its own address (a security measure); `KC_HOSTNAME` is written into every token as `iss`, and every backend compares it character for character.
- **A public client proves itself with PKCE.** The app sends a hash of a secret in the first step and the secret in the last. With **PKCE Method S256** Keycloak requires this; the token endpoint accepts the code only if the hash of the secret matches. This is why `tasks-web` needs no client secret.
- **Tokens are signed JWTs.** Keycloak signs them with the realm's RSA key. Backends download the public key from the `certs` address once, cache it, and verify each token locally: signature, `iss`, `aud`, `exp`, then scope and role.
- **Claims come from client scopes.** A scope bundles mappers. *Default* scopes are always applied, *optional* ones only when requested. The built-in `roles` scope writes `realm_access.roles`; your `tasks-api-audience` scope writes `aud`; the three `tasks:` scopes only put their names into `scope`.
- **Scope and role together.** A role reaches a token only if the user has it and the client's role scope mappings allow it (**Full scope allowed** off). A scope says what the app may do; a role says what the user may do.
- **A misconception to drop.** "The identity provider checks every request." It does not: it signs a token once, and every API verifies the signature itself. That is why a short access token lifetime matters: a stolen token works until it expires, and our backends never ask Keycloak "is this still allowed?".
- **Where this reappears.** The imported version of this realm is [03. Identity with Keycloak](../../../../capstones/platform/tutorials/phase-3-identity/03-keycloak-identity.md) of the platform capstone; the reasoning for PKCE is in primer 04 of the same capstone. The Authentik counterpart of this lesson is the [Authentik lesson](../../../authentik/101-zero-to-hero/phase-1-identity-with-authentik/01-authentik-zero-to-hero.md).

New terms: **identity provider (IdP)**, **realm**, **realm role**, **client**, **public client**, **confidential client**, **client scope**, **protocol mapper**, **audience**, **role scope mapping**, **full scope allowed**, **claim**, **PKCE**, **redirect URI**, **loopback address**, **issuer**, **discovery document**, **JWKS**, **bootstrap admin**, **hostname**, **named volume**, **healthcheck**, **partial export**. They are in `GLOSSARY.md`.

## Try it
Three rungs, all written artifacts. Copy the folder `exercise\starter` (macOS and Linux `exercise/starter`) to a new folder named `try01` next to `lesson01`, so the paths stay the same.

**Rung 1 (guided): make the script check, not only print.** Open the starter script for your system and finish the three `TODO` blocks. The script must fail loudly (exit code 1) when the issuer is not the one you expect, when PKCE `S256` is not offered, and when the JWKS contains no RSA key. Goal: your output ends with three `OK` lines, and when you run it with a wrong realm name (`.\check-keycloak.ps1 -Realm nope` or `bash check-keycloak.sh http://localhost:8180 nope`) it stops with an error and a non-zero exit code. Expected output of the finished script:
```text
Discovery URL: http://localhost:8180/realms/tasksteams/.well-known/openid-configuration
issuer:   http://localhost:8180/realms/tasksteams
jwks_uri: http://localhost:8180/realms/tasksteams/protocol/openid-connect/certs
OK issuer matches
OK PKCE S256 is offered
OK jwks has at least one RSA key
```
**File: `exercise/starter/check-keycloak.ps1`**
```powershell
# Exercise rung 1: finish the three checks marked TODO.
# Run: powershell -ExecutionPolicy Bypass -File .\check-keycloak.ps1
param(
    [string]$BaseUrl = "http://localhost:8180",
    [string]$Realm = "tasksteams"
)

$ErrorActionPreference = "Stop"

$discoveryUrl = "$BaseUrl/realms/$Realm/.well-known/openid-configuration"
Write-Host "Discovery URL: $discoveryUrl"

$doc = Invoke-RestMethod -Uri $discoveryUrl -TimeoutSec 10

Write-Host "issuer:   $($doc.issuer)"
Write-Host "jwks_uri: $($doc.jwks_uri)"

# TODO 1: build the issuer you expect: "$BaseUrl/realms/$Realm" (NO trailing slash, unlike authentik).
# If $doc.issuer is different, write "FAIL issuer" and stop with: exit 1
# Otherwise write "OK issuer matches".

# TODO 2: $doc.code_challenge_methods_supported is a list. If it does not contain "S256",
# write "FAIL PKCE S256 is not offered" and stop with: exit 1
# Otherwise write "OK PKCE S256 is offered".

# TODO 3: download $doc.jwks_uri with Invoke-RestMethod. The result has a list called keys.
# If no key has kty equal to "RSA", write "FAIL no RSA key" and stop with: exit 1
# Otherwise write "OK jwks has at least one RSA key".
```
**File: `exercise/starter/check-keycloak.sh`**
```bash
#!/usr/bin/env bash
# Exercise rung 1: finish the three checks marked TODO.
# Run: bash check-keycloak.sh   (optional arguments: base URL, realm name)
set -euo pipefail

BASE_URL="${1:-http://localhost:8180}"
REALM="${2:-tasksteams}"

DISCOVERY_URL="$BASE_URL/realms/$REALM/.well-known/openid-configuration"
echo "Discovery URL: $DISCOVERY_URL"

DOC="$(curl -fsS --max-time 10 "$DISCOVERY_URL")"

ISSUER="$(printf '%s' "$DOC" | sed -n 's/.*"issuer" *: *"\([^"]*\)".*/\1/p')"
JWKS_URI="$(printf '%s' "$DOC" | sed -n 's/.*"jwks_uri" *: *"\([^"]*\)".*/\1/p')"
echo "issuer:   $ISSUER"
echo "jwks_uri: $JWKS_URI"

# TODO 1: build the issuer you expect: "$BASE_URL/realms/$REALM" (NO trailing slash, unlike authentik).
# If $ISSUER is different, print "FAIL issuer" and stop with: exit 1
# Otherwise print "OK issuer matches".

# TODO 2: look in $DOC for the text "S256" with grep.
# If it is missing, print "FAIL PKCE S256 is not offered" and stop with: exit 1
# Otherwise print "OK PKCE S256 is offered".

# TODO 3: download $JWKS_URI with curl. The JSON has a list called keys.
# If the text "kty":"RSA" is missing, print "FAIL no RSA key" and stop with: exit 1
# Otherwise print "OK jwks has at least one RSA key".
```
**Rung 2 (change): your own hardening checklist.** Fill the last two columns of the starter checklist for a small team (about ten people, one server) that wants to run Keycloak for real. Goal: every row has a status (`done`, `planned` or `not needed`) and **one concrete sentence**; "be careful" does not count. No code to run.

**File: `exercise/starter/hardening-checklist.md`**
```markdown
# Hardening checklist: my own Keycloak instance

Exercise rung 2. Copy this file, then fill the last two columns for a small team that wants to run Keycloak for real.
Status is one of: done, planned, not needed. Write one concrete sentence in the last column. "Be careful" is not concrete.

| Item | Status | What exactly I do or why not |
|---|---|---|
| Replace the temporary bootstrap admin with a named admin | TODO | TODO |
| HTTPS and a fixed public hostname | TODO | TODO |
| Secrets (PG_PASS, KEYCLOAK_ADMIN_PASSWORD) stay out of Git | TODO | TODO |
| Backup of the PostgreSQL data and a restore test | TODO | TODO |
| Second factor (MFA) for administrators | TODO | TODO |
| Brute-force protection and rate limiting | TODO | TODO |
| Upgrade policy (pinned tag, upgrade notes, backup first) | TODO | TODO |
| Clients: exact redirect URIs, Full scope allowed off, access token lifetime | TODO | TODO |
```
**Rung 3 (stretch, no single answer): one client or several?** The lesson built **one public client per kind of app** (web, mobile, desktop). Write the decision note: would you rather have one shared client for all of them? Goal: a note with context, decision and one benefit and one cost.

**File: `exercise/starter/decision.md`**
```markdown
# Decision: one public client for all Tasks and Teams apps, or one per kind of app?

Exercise rung 3 (stretch). There is no single right answer. Write short, concrete sentences.

## Context
TODO (two sentences): which redirect addresses do the Angular, React, mobile and desktop apps need, and where does the backend get the value `tasks-api` for the audience: from the client ID of the app or from somewhere else?

## Options
1. One public client for all apps (for example `tasks-clients`).
2. One public client per kind of app (web, mobile, desktop), as this lesson built.

## Decision
TODO (three sentences): choose one option and say why.

## Consequences
TODO: name one benefit and one cost of your choice.
```
<details><summary>Solution, rung 1 (PowerShell)</summary>

**File: `exercise/solution/check-keycloak.ps1`**
```powershell
# Exercise rung 1: solution. Run: powershell -ExecutionPolicy Bypass -File .\check-keycloak.ps1
param(
    [string]$BaseUrl = "http://localhost:8180",
    [string]$Realm = "tasksteams"
)

$ErrorActionPreference = "Stop"

$discoveryUrl = "$BaseUrl/realms/$Realm/.well-known/openid-configuration"
Write-Host "Discovery URL: $discoveryUrl"

$doc = Invoke-RestMethod -Uri $discoveryUrl -TimeoutSec 10

Write-Host "issuer:   $($doc.issuer)"
Write-Host "jwks_uri: $($doc.jwks_uri)"

$expectedIssuer = "$BaseUrl/realms/$Realm"
if ($doc.issuer -ne $expectedIssuer) {
    Write-Host "FAIL issuer (expected $expectedIssuer)"
    exit 1
}
Write-Host "OK issuer matches"

if ($doc.code_challenge_methods_supported -notcontains "S256") {
    Write-Host "FAIL PKCE S256 is not offered"
    exit 1
}
Write-Host "OK PKCE S256 is offered"

$jwks = Invoke-RestMethod -Uri $doc.jwks_uri -TimeoutSec 10
$rsaKeys = @($jwks.keys | Where-Object { $_.kty -eq "RSA" })
if ($rsaKeys.Count -eq 0) {
    Write-Host "FAIL no RSA key"
    exit 1
}
Write-Host "OK jwks has at least one RSA key"
```
With a wrong realm name the first download fails (Keycloak answers an error status because the realm does not exist) and `$ErrorActionPreference = "Stop"` ends the script with a non-zero exit code before any check runs. `-notcontains` is true when the list lacks the word, and also when the list is missing altogether.
</details>

<details><summary>Solution, rung 1 (bash)</summary>

**File: `exercise/solution/check-keycloak.sh`**
```bash
#!/usr/bin/env bash
# Exercise rung 1: solution. Run: bash check-keycloak.sh   (optional arguments: base URL, realm name)
set -euo pipefail

BASE_URL="${1:-http://localhost:8180}"
REALM="${2:-tasksteams}"

DISCOVERY_URL="$BASE_URL/realms/$REALM/.well-known/openid-configuration"
echo "Discovery URL: $DISCOVERY_URL"

DOC="$(curl -fsS --max-time 10 "$DISCOVERY_URL")"

ISSUER="$(printf '%s' "$DOC" | sed -n 's/.*"issuer" *: *"\([^"]*\)".*/\1/p')"
JWKS_URI="$(printf '%s' "$DOC" | sed -n 's/.*"jwks_uri" *: *"\([^"]*\)".*/\1/p')"
echo "issuer:   $ISSUER"
echo "jwks_uri: $JWKS_URI"

EXPECTED_ISSUER="$BASE_URL/realms/$REALM"
if [ "$ISSUER" != "$EXPECTED_ISSUER" ]; then
    echo "FAIL issuer (expected $EXPECTED_ISSUER)"
    exit 1
fi
echo "OK issuer matches"

if ! printf '%s' "$DOC" | grep -q '"S256"'; then
    echo "FAIL PKCE S256 is not offered"
    exit 1
fi
echo "OK PKCE S256 is offered"

JWKS="$(curl -fsS --max-time 10 "$JWKS_URI")"
if ! printf '%s' "$JWKS" | grep -q '"kty" *: *"RSA"'; then
    echo "FAIL no RSA key"
    exit 1
fi
echo "OK jwks has at least one RSA key"
```
The issuer check compares **text**, so a trailing slash (an Authentik habit) fails it. The PKCE check looks for the word `S256` in the discovery text, and the key check searches the JWKS text for `"kty":"RSA"`.
</details>

<details><summary>Solution, rung 2 (one possible answer)</summary>

**File: `exercise/solution/hardening-checklist.md`**
```markdown
# Hardening checklist: my own Keycloak instance

Exercise rung 2: one possible answer for a small team of ten with one server. Yours may differ.

| Item | Status | What exactly I do or why not |
|---|---|---|
| Replace the temporary bootstrap admin with a named admin | planned | Create one named admin per person in the master realm with the admin role, enable a second factor for them, then delete the temporary kcadmin user. |
| HTTPS and a fixed public hostname | planned | A reverse proxy with a real certificate on port 443, KC_HOSTNAME set to the https address, KC_HTTP_ENABLED only reachable from the proxy. |
| Secrets (PG_PASS, KEYCLOAK_ADMIN_PASSWORD) stay out of Git | done | Only .env.example is committed; the real .env lives on the server and in the team password manager. |
| Backup of the PostgreSQL data and a restore test | planned | A nightly pg_dump copied to another machine, and a restore into a throwaway project every month. |
| Second factor (MFA) for administrators | planned | Make Configure OTP a default required action for the master realm and require it for every administrator. |
| Brute-force protection and rate limiting | planned | Brute force detection on with 5 failures and a temporary lockout, plus a request limit on the reverse proxy. |
| Upgrade policy (pinned tag, upgrade notes, backup first) | done | The tag stays pinned; before every upgrade we read the upgrading notes of each version in between and take a database backup. |
| Clients: exact redirect URIs, Full scope allowed off, access token lifetime | done | No wildcard redirect URIs except the loopback entry of the desktop app, Full scope allowed off with role scope mappings, access tokens last 5 minutes. |
```
</details>

<details><summary>Solution, rung 3 (one possible answer)</summary>

**File: `exercise/solution/decision.md`**
```markdown
# Decision: one public client for all Tasks and Teams apps, or one per kind of app?

Exercise rung 3 (stretch): one possible answer. Another answer with good reasons is just as valid.

## Context
The web apps need two localhost callback addresses, the phone app a private-scheme address and the desktop app a loopback address with any port. The backend gets `tasks-api` from the audience mapper of the client scope `tasks-api-audience`, not from the client ID of the app, so the client ID of an app does not matter to the backends.

## Options
1. One public client for all apps (for example `tasks-clients`).
2. One public client per kind of app (web, mobile, desktop), as this lesson built.

## Decision
Keep one client per kind of app. Each client lists only its own redirect URIs, so the loose loopback entry of the desktop app does not widen the web client. Because the audience does not depend on the client ID, splitting costs the backends nothing.

## Consequences
Benefit: a mistake or a leak in one redirect list affects one kind of app, and each client can get its own scopes and token lifetime. Cost: more objects to create and keep in sync (three clients instead of one, each with scopes and role scope mappings).
```
</details>

## Check yourself
1. Why do `tasks-web`, `tasks-mobile` and `tasks-desktop` have **no client secret**, and what protects the authorization code instead? <details><summary>Answer</summary>The apps (browser, phone, desktop) cannot keep a secret, so they are **public** clients (**Client authentication** Off). PKCE with S256 protects the code: the app sends a hash first and the secret `code_verifier` last, and the setting **PKCE Method** S256 makes Keycloak require it.</details>
2. **Predict:** bob (role `member`) signs in with `tasks-web` and asks only for `scope=openid tasks:read`. Which of these are in his access token: `realm_access.roles`, `aud`, the word `tasks:write` in `scope`, the word `tasks:admin` in `scope`? <details><summary>Answer</summary>`realm_access.roles` (`["member"]`), `aud` (`tasks-api`) and `tasks:write` are there, because the scopes `roles`, `tasks-api-audience` and `tasks:write` are **default** client scopes, applied whatever the `scope` parameter says. `tasks:admin` is optional and was not requested, so it is absent.</details>
3. Your backend answers 401 and its log says the issuer is invalid. The token's `iss` is `http://localhost:8180/realms/tasksteams`. Which mistakes in the backend setting are likely? <details><summary>Answer</summary>A trailing slash was added (an Authentik habit), the host says `127.0.0.1` instead of `localhost`, or the port or the realm name is wrong. The comparison is character for character.</details>
4. Why do the Tasks and Teams backends work with your hand-built realm without any change, and which three values identify the provider to a backend? <details><summary>Answer</summary>The realm name, hostname, port, audience (`tasks-api`) and role claim (`realm_access.roles`) were chosen to equal what the capstones expect. A backend needs the issuer, the JWKS address and the audience.</details>
5. `alice` signs in but her token has **no `realm_access` claim**. Name two causes from this lesson. <details><summary>Answer</summary>The client has **Full scope allowed** off but no role scope mappings for `admin` and `member` (Step 12 point 7), or the built-in `roles` scope was removed from the client's scopes. (Also possible: alice has no realm role.)</details>
6. Name three items of the hardening checklist and one thing you must **not** carry over from the lab compose file. <details><summary>Answer</summary>For example: replace the temporary admin, HTTPS and a fixed hostname, backups with a tested restore, MFA, pinned upgrades. Do not carry over `KC_HTTP_ENABLED: "true"` (plain HTTP) or the temporary bootstrap admin to a production instance.</details>

## Common mistakes
Messages marked *typical* are from the official docs or the usual tool output and were **not captured** on this lesson's own run (the lesson has not been run at all).

| Symptom or message | Cause | Fix |
|---|---|---|
| `required variable PG_PASS is missing a value: database password required` (typical) | `.env` is missing or has no secret line | Do Step 5 in the folder that holds `docker-compose.yml`; check with the key-listing command |
| `Bind for 127.0.0.1:8180 failed: port is already allocated` (typical) | The shared Code101 stack, a capstone Keycloak or another program uses port 8180 | Stop the other Keycloak (`docker ps` shows it), or set `KEYCLOAK_PORT=8181` in `.env`, run `up -d` again, and use 8181 in **every** address, including the issuer |
| The `keycloak` container stops at once; the log says `Key material not provided to setup HTTPS` (typical Keycloak message) | The container started in production mode without HTTPS and `KC_HTTP_ENABLED` is missing or misspelled | Check the line `KC_HTTP_ENABLED: "true"` of Step 4 |
| The `keycloak` container stops; the log complains about a missing hostname (typical wording: strict hostname resolution is configured but no hostname setting provided) | `KC_HOSTNAME` is missing | Check the line `KC_HOSTNAME` of Step 4 |
| `docker compose ps` shows `health: starting` for several minutes | The first start of a standard image also builds, then migrates the database | Wait; read `docker compose -p code101-keycloak logs --tail 50 keycloak`; the healthcheck allows about six minutes |
| The admin console shows a blank page, or loops, or sends you to another address | You opened it as `127.0.0.1`, but the hostname is fixed to `localhost` | Always use `http://localhost:8180/admin` |
| `Invalid username or password` for a user you just created | A typo, **Temporary** left On, or five failures locked the user for a minute (Step 9 B) | Retype the password in **Credentials** with **Temporary** Off; wait a minute |
| Keycloak asks alice to update her account at the first sign-in | First name, last name or e-mail is missing (Keycloak 26 user profile) | Fill them in Step 9 D |
| A Keycloak page `Invalid parameter: redirect_uri` (typical) | The `redirect_uri` of the request is not in **Valid redirect URIs** of the client; exact matching differs by one character | Compare the address character by character with Step 12 and the plan |
| A Keycloak page `Client not found` (typical) | The `client_id` of the request does not exist in this realm | Check the Client ID spelling and the realm (the master realm has no `tasks-web`) |
| The token endpoint answers `invalid_grant` (typical OAuth 2 error name) | The code is older than a minute or was used once, or `code_verifier` or `redirect_uri` differ from the first request | Start again at Step 16, part 1, and paste the code quickly |
| The token has no `realm_access` claim | **Full scope allowed** is off but the dedicated scope has no role scope mappings, or the `roles` scope is not linked | Step 12 point 7: **Assign role** `admin` and `member`; use Step 14 (Evaluate) to check |
| The token has no `tasks-api` audience, or `scope` lacks `tasks:read` | `tasks-api-audience` or `tasks:read` is not linked to the client, or was linked as **Optional** instead of **Default** | Step 12 point 6: link them as **Default** |
| The backend refuses the token with an invalid audience | `aud` is missing `tasks-api` (see the row above) or `TOKEN_AUDIENCE` is not `tasks-api` | Fix the scope link; set the audience to `tasks-api` |
| The backend answers 401 and logs an invalid issuer | The issuer has a trailing slash, says `127.0.0.1`, or another port or realm name | Copy `issuer` from the discovery document (Step 15) |
| The backend in a container answers 401 and logs that it cannot fetch the signing keys | The container is not on the lab network, or the capstone's own Keycloak is also running on 8180 | Redo Step 17 part A2: the network entries and `up -d --no-deps api`; Keycloak of the lab must be running |
| The browser console shows a CORS error when the web app calls the token endpoint | **Web origins** of the client is missing or wrong | Add `http://localhost:4200` or `http://localhost:5173` to **Web origins** (Step 12) |
| `Account is not fully set up` from the password grant (typical Keycloak message) | The user lacks first name, last name or e-mail | Fill them in Step 9 D |
| `File ... cannot be loaded because running scripts is disabled on this system` (typical PowerShell message) | The Windows execution policy blocks `.ps1` files | Run `powershell -ExecutionPolicy Bypass -File .\check-keycloak.ps1`; this changes nothing permanently |
| In PowerShell `curl` prints a security warning or odd output | In Windows PowerShell 5.1 `curl` is an alias | Type `curl.exe` |
| `failed to connect to the docker API` or `Cannot connect to the Docker daemon` (typical) | Docker Desktop is not running | Start Docker Desktop and wait until `docker info` shows a Server section |

## Best practice
Switch **Full scope allowed** off on every client and give each client only the role scope mappings it needs: a leaked access token then carries only the roles the client really uses, and the deprecated switch will disappear from a future release. Source: Keycloak Server Administration Guide, Role scope mappings https://www.keycloak.org/docs/latest/server_admin/index.html#_role_scope_mappings and the 26.8 upgrading notes https://www.keycloak.org/docs/latest/upgrading/index.html

## Going further
- Official: [Running Keycloak in a container](https://www.keycloak.org/server/containers), [Configuring Keycloak for production](https://www.keycloak.org/server/configuration-production), [Configuring the hostname (v2)](https://www.keycloak.org/server/hostname), [Configuring TLS](https://www.keycloak.org/server/enabletls), [Configuring the database](https://www.keycloak.org/server/db), [Importing and exporting realms](https://www.keycloak.org/server/importExport), [Bootstrapping and recovering an admin account](https://www.keycloak.org/server/bootstrap-admin-recovery), [Health checks](https://www.keycloak.org/observability/health), [Getting started with Docker](https://www.keycloak.org/getting-started/getting-started-docker), the [Server Administration Guide](https://www.keycloak.org/docs/latest/server_admin/) (managing OpenID Connect clients, client scopes, role scope mappings, audience support, session and token timeouts, brute force attacks), [Securing applications](https://www.keycloak.org/docs/latest/securing_apps/) and the [Upgrading guide](https://www.keycloak.org/docs/latest/upgrading/).
- Standards: [RFC 6749 OAuth 2.0](https://www.rfc-editor.org/rfc/rfc6749), [RFC 7636 PKCE](https://www.rfc-editor.org/rfc/rfc7636), [RFC 8252 OAuth 2.0 for Native Apps](https://www.rfc-editor.org/rfc/rfc8252), [OpenID Connect Core 1.0](https://openid.net/specs/openid-connect-core-1_0.html), [OpenID Connect Discovery 1.0](https://openid.net/specs/openid-connect-discovery-1_0.html).
- In this repository: the imported version of this realm, [03. Identity with Keycloak](../../../../capstones/platform/tutorials/phase-3-identity/03-keycloak-identity.md); the Keycloak client file of the desktop capstones in `capstones/desktop-c/tutorials/phase-3-auth/03-auth-pkce.md`; the Authentik counterpart of this lesson ([lesson](../../../authentik/101-zero-to-hero/phase-1-identity-with-authentik/01-authentik-zero-to-hero.md), [guide](../../../authentik/GUIDE.md)).
- The Keycloak guide for your own project (not Tasks and Teams): [GUIDE](../../GUIDE.md), with [install](../../guide/01-install.md), [HTTPS and proxy](../../guide/02-https-and-proxy.md), [realm as code](../../guide/03-realm-as-code.md), [connect your project](../../guide/04-connect-your-project.md) ([SPA, mobile, desktop](../../guide/04a-clients-spa-mobile-desktop.md), [APIs and server apps](../../guide/04b-apis-and-server-apps.md)), [beyond OIDC](../../guide/05-beyond-oidc.md), [operate and harden](../../guide/06-operate-and-harden.md) and [troubleshooting](../../guide/07-troubleshooting.md) (pages planned with this lesson).
- Next experiments: make **Configure OTP** a default required action and sign in again; set a client policy with the `full-scope-disabled` executor; start a fresh Keycloak from your export with `--import-realm`.

## Summary
- You compared Keycloak and Authentik honestly, installed Keycloak 26.8.2 with Docker Compose in production mode (`start`, PostgreSQL, a fixed hostname) and explained every key, including the one line that must never reach production.
- You built the realm `tasksteams` by hand: realm roles, users, four client scopes with an audience mapper, three **public PKCE clients** without a secret, and an API client that replaces the removed bearer-only switch, with **Full scope allowed** off and explicit role scope mappings.
- You read the discovery document and the JWKS, checked the issuer with a script, and explained why the Tasks and Teams backends and clients work with your realm without any change (issuer, JWKS address and audience are the capstones' values).
- You exported the realm, compared it with the capstone's realm file, worked through a hardening checklist and removed every container, network and volume.

## Next lesson
None: this track has one lesson. Continue with the capstone chapter [03. Identity with Keycloak](../../../../capstones/platform/tutorials/phase-3-identity/03-keycloak-identity.md) to see the same realm as one imported file, or point one of the four backends at your realm with Step 17 and check it with the `/v1/me` call of Part B. For your own project instead of Tasks and Teams, read the [Keycloak guide](../../GUIDE.md).



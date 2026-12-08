---
track: authentik
level: 101
phase: 1
phase_name: identity-with-authentik
lesson: 01
title: "Authentik: zero to hero"
time: 150 min
prerequisites: ["none (recommended: the OAuth 2 and OpenID Connect primer of the platform capstone, and Docker 101 lessons 05 to 07)"]
versions: { authentik: "2026.8.7", postgres: "16-alpine", docker: "Docker Desktop or Engine with Compose v2 or newer" }
verified: 2026-12-06 on Windows 11, Docker 29.9.3
source: source/authentik/101-zero-to-hero/phase-1-identity-with-authentik/01-authentik-zero-to-hero/
assets: []
---

# 01. Authentik: zero to hero


## What you will be able to do
By the end of this lesson you will be able to:
- decide between Authentik and Keycloak and give an honest reason, then install Authentik with Docker Compose and explain every key of the file;
- create groups, users, scope mappings, an application and an OAuth2/OpenID provider for a **public client with PKCE (S256) and no client secret**, and turn group membership into a `roles` claim;
- fetch the discovery document and the JWKS of your application, read the issuer from it and say which three settings of a Tasks and Teams backend change when Keycloak is replaced;
- apply a security hardening checklist and remove every container and volume you created.

## Recap
This lesson builds on the OAuth 2 and OpenID Connect primer of the platform capstone. Three questions to warm up:
1. What does PKCE protect, and what does the app send in the first step? <details><summary>Answer</summary>It protects the authorization code of apps that cannot keep a secret (single-page, phone and desktop apps). The app sends only the `code_challenge`, a SHA-256 fingerprint of a random secret; later it proves it knows the secret (`code_verifier`).</details>
2. Which checks does a backend make before it trusts a bearer token? <details><summary>Answer</summary>The signature (RS256, key from the JWKS), the issuer `iss` exactly, the audience `aud`, the expiry `exp`, then the scope and the role.</details>
3. Which status means "I do not know who you are", and which means "I know, and the answer is no"? <details><summary>Answer</summary>401 and 403.</details>

## Why it matters
Think of the reception desk of an office building. You show your passport once, the receptionist checks the guest list and prints a badge with your name, your floor and an expiry time. Every door reads the badge; no door asks for your passport again. **Authentik** is such a reception desk that you run yourself: people sign in there once, and your apps and APIs only check the badge (a signed token). Many teams need exactly this, and a first-timer can run it on a laptop in one lesson. The Tasks and Teams capstones use Keycloak for the same job; after this lesson you can swap one for the other by changing settings, not code.

## What you will build
A throwaway Authentik instance on `http://localhost:9000` (three containers: a database, the server and the worker), configured for the Tasks and Teams capstones: groups `tasks-admins` and `tasks-members`, three practice users, four scope mappings, the application `tasks-teams` and one public OAuth2/OpenID provider with the client ID `tasks-clients` that the Angular, React, mobile and desktop clients can share. You fetch the discovery document and the signing keys with a tiny script, optionally obtain a real access token by hand, write down the three backend settings that change, work through a hardening checklist and remove everything.

## Before you start
**What to install.** Authentik needs about 2 CPU cores and 2 GB of free RAM (official install page). Nothing else is installed on your computer: Authentik and PostgreSQL run in containers.

| Tool | Version used | Why | Install | Check and expected output |
|---|---|---|---|---|
| Docker Desktop (Windows, macOS) or Docker Engine with the Compose plugin (Linux) | Docker 29.9.3, Compose v5.7.0; any release with Compose v2 or newer works | Runs the three containers | Windows: `winget install -e --id Docker.DockerDesktop`, then start **Docker Desktop** from the Start menu and wait until it says the engine is running. macOS: `brew install --cask docker-desktop`, then open **Docker** from Applications. Linux: https://docs.docker.com/engine/install/ . Download page: https://www.docker.com/products/docker-desktop/ . More detail: Docker 101 lesson 01 | `docker --version` prints `Docker version 29.9.3, build ...`; `docker compose version` prints `Docker Compose version v5.7.0` (your numbers may differ); `docker info` prints a `Server:` section |
| `curl` | any | Downloads the official file (Step 3) and asks the readiness address (Step 6) | Windows 10 and 11 include `curl.exe`; macOS includes `curl`; Linux: `sudo apt install curl` | `curl --version` (Windows: `curl.exe --version`) prints a first line starting `curl ` |
| `openssl` (macOS and Linux only) | any | Generates the two secrets in Step 5 (Windows uses .NET instead) | macOS includes it; Linux: `sudo apt install openssl` | `openssl version` prints `OpenSSL ...` or `LibreSSL ...` |
| `python3` (macOS and Linux, Step 14 only) | any 3.x | Decodes a token | Usually present; Linux: `sudo apt install python3` | `python3 --version` prints `Python 3.x.y` |
| A web browser | any current one | The admin interface | already installed | opens `http://localhost:9000` in Step 7 |

- **Terminal:** Windows PowerShell 5.1 or newer (Step 2 shows how to open it); macOS Terminal or any Linux shell.
- **Working folder:** `lesson01` in your home folder; Step 2 creates it. Every command runs there.
- **Before this lesson:** nothing is required. Recommended: the primer *04 OAuth 2, OpenID Connect and Keycloak* of the platform capstone (`capstones/platform/tutorials/phase-0-primers/04-oauth2-oidc-and-keycloak.md`) and Docker 101 lessons 05 to 07 (`.env`, Compose, healthchecks); every term is explained again here.
- **Ports:** host port **9000** must be free. Check: Windows `Get-NetTCPConnection -LocalPort 9000 -State Listen -ErrorAction SilentlyContinue` prints nothing; macOS and Linux `lsof -i :9000` prints nothing. It does not clash with the capstone Keycloak (8180), the backends (8000), Postgres (5432), Docker 101 (8080, 8081) or the dev servers (4200, 5173). Authentik's official file also publishes 9443 (HTTPS); this lesson does not.
- **Time:** about **150 minutes** in two sittings (reading, typing, an image download of several hundred megabytes, the admin interface, the exercise). **Break point:** after Step 7. Stop with `docker compose -p code101-authentik stop`; continue with `docker compose -p code101-authentik start`.
- **Source pack (optional):** every file is shown in full here. The finished code, exercise starter and solution are in https://github.com/Uee03/Code101 under `source/authentik/101-zero-to-hero/phase-1-identity-with-authentik/01-authentik-zero-to-hero/` (**Code, Download ZIP**, or `git clone https://github.com/Uee03/Code101.git`).
- **Version:** this lesson pins authentik **2026.8.7** (the default of the official `compose.yml` when the lesson was written) so that every click matches. The official file now names newer releases (2026.11.0 on 2026-12-08); our `.env` keeps 2026.8.7. Labels in the admin interface can differ a little between versions; the click paths below were checked against the 2026.8.7 source.
- All names, groups and users are practice values. Choose throwaway passwords and never reuse a real one.

## Steps

### Step 1. Decide: Authentik or Keycloak? (10 minutes of reading)
Both are **identity providers** (IdP): programs that sign people in and hand out tokens. Both speak OpenID Connect, so the Tasks and Teams backends can use either. Neither is "more secure" by itself: the configuration decides. Here is an honest comparison; check the current docs before you decide for a real project.

| Question | Authentik | Keycloak |
|---|---|---|
| Central idea | **Flows and stages**: the sign-in, sign-up and recovery journeys are sequences of building blocks that you can rearrange in the admin interface. | **Realms, clients and roles**: a long-established model with a very large feature set (identity brokering, user federation, authorization services). |
| Beyond OpenID Connect | SAML, LDAP, RADIUS and a proxy ("outposts") that protects apps that cannot speak OIDC. | SAML, user federation (LDAP, Kerberos), fine-grained authorization services. |
| Configuration as code | Blueprints (YAML), an API and a Terraform provider. | Realm export and import as JSON (the platform capstone imports one file at start). |
| Moving parts in this lesson | Server, worker and PostgreSQL (three containers). | One server, plus a database for real use (the capstone uses the built-in development database). |
| Product and community | Open-source core with an optional paid Enterprise edition; a younger, smaller community. | Open source, a CNCF project, a very large community and many commercial distributions; far more answers online. |

**Choose Authentik** when you want to design your own login journeys, want one tool for OIDC, SAML and proxying legacy apps, or like its admin interface. **Choose Keycloak** when you need its mature feature set, the widest community knowledge, or when your team already runs it, like the capstones. We make **no claim** about speed or memory: measure your own workload (`docker stats`). Switching costs: users, groups and clients must be recreated or imported, and any claim your backend reads must be mapped (Step 15).

### Step 2. Make a working folder
Open a **terminal** (a window for typed commands): Windows, Start, type PowerShell, open **Windows PowerShell**; macOS, Applications, Utilities, **Terminal**; Linux, **Terminal**. Do not type the prompt (`PS ...>` or `$`).

**Commands — folder: `any folder`**
```powershell
New-Item -ItemType Directory -Force "$HOME\code101\authentik\lesson01" | Out-Null
Set-Location "$HOME\code101\authentik\lesson01"
```
macOS and Linux:
```bash
mkdir -p ~/code101/authentik/lesson01
cd ~/code101/authentik/lesson01
```
Expected result: your terminal is inside `lesson01`. Check with `Get-Location` (Windows) or `pwd`. If you get lost, run the same `Set-Location` or `cd` line again. All later commands run here unless a step says otherwise.

Create each file in a plain-text editor: **File > New**, paste the content, **File > Save As**, save in this folder. Windows Notepad: **Save as type: All files**, encoding **UTF-8**, exact file name (in File Explorer turn on **View > Show > File name extensions** to catch an accidental `.txt`). macOS TextEdit: **Format > Make Plain Text**. A dot on an editor tab means "not saved".

### Step 3. Read the official Compose file and pin a version
Authentik publishes a ready-made Compose file. Never run a file you have not read, so download it **only to read it** (the file name `official-compose.yml` keeps it apart from ours).

Windows PowerShell:

**Commands — folder: `lesson01`**
```powershell
curl.exe -fsSL https://docs.goauthentik.io/compose.yml -o official-compose.yml
Select-String -Path official-compose.yml -Pattern "AUTHENTIK_TAG"
```
macOS and Linux:
```bash
curl -fsSL https://docs.goauthentik.io/compose.yml -o official-compose.yml
grep -n "AUTHENTIK_TAG" official-compose.yml
```
(`curl.exe` and not `curl`, because in Windows PowerShell 5.1 `curl` is an alias of another command.) Expected result: two lines, one for the `server` and one for the `worker`, that end in the version between `:-` and `}`. On 2026-12-01 they were:
```text
official-compose.yml:34:    image: ${AUTHENTIK_IMAGE:-ghcr.io/goauthentik/server}:${AUTHENTIK_TAG:-2026.8.7}
official-compose.yml:56:    image: ${AUTHENTIK_IMAGE:-ghcr.io/goauthentik/server}:${AUTHENTIK_TAG:-2026.8.7}
```
Line numbers, and the version, can be different when you read it (on 2026-12-08 the lines end in `2026.11.0`). The notation `${NAME:-value}` means "use the variable `NAME`, and if it is empty use `value`". **The official file always points to the newest release at the time of download.** The docs call the old `latest` tag deprecated: always name a version. This lesson uses **2026.8.7**, pinned in our `.env`, so that your screens match the text. For a real installation you read the number in the line above and pin that.

Our file differs from the official one in six places, for reasons of safety and tidiness (the table in Step 4 explains each line):

| Official file | Our `docker-compose.yml` | Why |
|---|---|---|
| file name `compose.yml` | `docker-compose.yml` | Same name as in Docker 101. |
| publishes `9000` and `9443` on all network cards | publishes only `127.0.0.1:9000` | Only your own computer can reach it; no HTTPS port because there is no real certificate here. |
| bind mounts `./data`, `./certs`, `./custom-templates` | one **named volume** `media` at `/data` | Nothing is written into your folder, and `down -v` removes everything. Certificates live in the database; custom templates are not needed here. |
| `worker` mounts the Docker socket and runs as `root` | neither | The socket is only needed to let authentik manage proxy "outposts" itself. Whoever controls the socket controls Docker. The official docs call it optional and name the risk. |
| database healthcheck every 30 s, 5 retries | every 5 s, 20 retries | A faster first start. |
| keys sorted alphabetically | keys in reading order | Same meaning. |

(Older blog posts show a `redis` service. The current file has none.)

### Step 4. Create `docker-compose.yml`
**Diagram 1: the lab topology.** Open [diagrams/101-01-lab-topology.drawio](../../diagrams/101-01-lab-topology.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net). How to read it:
- Your browser and the check script reach only `127.0.0.1:9000`, which is the `server` container.
- `server` and `worker` (blue, the same authentik image) both talk SQL to `postgresql` (green), which keeps its files in the named volume `database`; `server` and `worker` share the named volume `media` (yellow, mounted at `/data`).
- Everything sits in one Compose project, `code101-authentik`, on its own network; `down -v` removes the containers, the network and both volumes.

Create the file in `lesson01`. This is the whole file.

**File: `docker-compose.yml`**
```yaml
services:
  postgresql:
    image: docker.io/library/postgres:16-alpine
    restart: unless-stopped
    env_file:
      - .env
    environment:
      POSTGRES_DB: ${PG_DB:-authentik}
      POSTGRES_PASSWORD: ${PG_PASS:?database password required}
      POSTGRES_USER: ${PG_USER:-authentik}
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -d $${POSTGRES_DB} -U $${POSTGRES_USER}"]
      interval: 5s
      timeout: 5s
      retries: 20
      start_period: 20s
    volumes:
      - database:/var/lib/postgresql/data
  server:
    image: ${AUTHENTIK_IMAGE:-ghcr.io/goauthentik/server}:${AUTHENTIK_TAG:-2026.8.7}
    restart: unless-stopped
    command: server
    env_file:
      - .env
    environment:
      AUTHENTIK_POSTGRESQL__HOST: postgresql
      AUTHENTIK_POSTGRESQL__NAME: ${PG_DB:-authentik}
      AUTHENTIK_POSTGRESQL__USER: ${PG_USER:-authentik}
      AUTHENTIK_POSTGRESQL__PASSWORD: ${PG_PASS}
      AUTHENTIK_SECRET_KEY: ${AUTHENTIK_SECRET_KEY:?secret key required}
    ports:
      - "127.0.0.1:${COMPOSE_PORT_HTTP:-9000}:9000"
    shm_size: 512mb
    volumes:
      - media:/data
    depends_on:
      postgresql:
        condition: service_healthy
  worker:
    image: ${AUTHENTIK_IMAGE:-ghcr.io/goauthentik/server}:${AUTHENTIK_TAG:-2026.8.7}
    restart: unless-stopped
    command: worker
    env_file:
      - .env
    environment:
      AUTHENTIK_POSTGRESQL__HOST: postgresql
      AUTHENTIK_POSTGRESQL__NAME: ${PG_DB:-authentik}
      AUTHENTIK_POSTGRESQL__USER: ${PG_USER:-authentik}
      AUTHENTIK_POSTGRESQL__PASSWORD: ${PG_PASS}
      AUTHENTIK_SECRET_KEY: ${AUTHENTIK_SECRET_KEY:?secret key required}
    shm_size: 512mb
    volumes:
      - media:/data
    depends_on:
      postgresql:
        condition: service_healthy
volumes:
  database:
  media:
```
Indentation matters in YAML: two spaces per level, never tabs. Every key, in order:

| Line or key | What it does | If you change it |
|---|---|---|
| `postgresql:` | The **database**. authentik stores users, groups, flows and settings in PostgreSQL. | The name is also the host name the other services use (`AUTHENTIK_POSTGRESQL__HOST`). |
| `image: docker.io/library/postgres:16-alpine` | The official PostgreSQL image, major version 16, small Alpine Linux base. The official authentik file pins the same. | Do not jump to another major version with data in the volume: PostgreSQL major versions cannot read each other's files. |
| `restart: unless-stopped` | Docker restarts the container after a crash or a reboot, unless you stopped it yourself. | `no` means never restart. |
| `env_file: - .env` | Passes every line of `.env` into the container as an environment variable. | Needed so that extra `AUTHENTIK_...` settings work later. |
| `POSTGRES_DB: ${PG_DB:-authentik}` | Name of the database to create on first start; `PG_DB` from `.env`, else `authentik`. | Changing it after the first start does not rename an existing database. |
| `POSTGRES_PASSWORD: ${PG_PASS:?database password required}` | The database password. `${NAME:?text}` means "stop with this text if `NAME` is empty". Compose therefore refuses to start without a password. | Never type a password into this file; it comes from `.env`. |
| `POSTGRES_USER: ${PG_USER:-authentik}` | The database user. | Same as `POSTGRES_DB`: only used on first start. |
| `healthcheck:` | A command Docker runs again and again to ask "are you ready?". | |
| `test: ["CMD-SHELL", "pg_isready ..."]` | `pg_isready` asks PostgreSQL whether it accepts connections. `$$` is how Compose writes a literal `$`, so the **container's** shell reads `$POSTGRES_DB`, not Compose. | A single `$` makes Compose substitute from your `.env` and the check fails. |
| `interval: 5s`, `timeout: 5s` | Ask every 5 seconds; each try may take up to 5 seconds. | Longer intervals delay the first "healthy". |
| `retries: 20`, `start_period: 20s` | After 20 failed tries in a row the container is "unhealthy"; for the first 20 seconds failures do not count. | |
| `volumes: - database:/var/lib/postgresql/data` | Stores the database files in the **named volume** `database`, which survives container removal. | Without it, all users vanish when the container is recreated. |
| `server:` | The **web server** of authentik: the admin interface, the user interface and every OpenID endpoint. | |
| `image: ${AUTHENTIK_IMAGE:-ghcr.io/goauthentik/server}:${AUTHENTIK_TAG:-2026.8.7}` | The authentik image from GitHub's registry and the version tag. `AUTHENTIK_TAG` in `.env` wins over the default after `:-`. | Change the tag only after reading the release notes (Step 16). Never use `latest`. |
| `command: server` | The same image starts as the server or the worker; this word chooses. | |
| `AUTHENTIK_POSTGRESQL__HOST: postgresql` | Where the database is: the **service name**. Compose gives every service a private DNS name. The double underscore means "a setting one level down": `postgresql` > `host`. | `localhost` would point at the authentik container itself and fail. |
| `AUTHENTIK_POSTGRESQL__NAME`, `__USER`, `__PASSWORD` | Database name, user and password, taken from the same `.env` values as above. | They must equal what the database container was created with. |
| `AUTHENTIK_SECRET_KEY: ${AUTHENTIK_SECRET_KEY:?secret key required}` | A long random secret that authentik uses for cookie signing (the configuration docs: changing it invalidates active sessions). The `:?` form refuses to start without it. | Keep it stable: a new key signs every user out. Never commit it. |
| `ports: - "127.0.0.1:${COMPOSE_PORT_HTTP:-9000}:9000"` | Publishes container port 9000 on your computer's loopback address only, on host port `COMPOSE_PORT_HTTP` (default 9000). Quotes are required because the value contains colons. | Without `127.0.0.1:` every computer in your network could reach your identity provider. |
| `shm_size: 512mb` | Size of shared memory (`/dev/shm`) inside the container. The official file sets it. | |
| `volumes: - media:/data` | The named volume `media` holds uploaded icons and reports. | `down -v` removes it, as intended. |
| `depends_on: postgresql: condition: service_healthy` | Start the server only when the database healthcheck passes. | `service_started` would start too early. |
| `worker:` | The **background worker**: sends e-mail, cleans up, runs scheduled tasks. Same image, `command: worker`. Without it the server runs but background jobs do not. | Do not remove it. |
| `volumes:` (top level) | Declares the two named volumes: `database` and `media`. | |

### Step 5. Create `.env.example`, then `.env` with two generated secrets
Compose reads a file called `.env` next to the compose file and uses it to fill every `${...}`. The file with the real secrets must **never** be committed to Git. We therefore ship `.env.example` (safe to share) and create `.env` on your machine.

**File: `.env.example`**
```dotenv
# Disposable local practice only. Never commit a real .env file.
# Step 5 appends two more lines to .env: PG_PASS and AUTHENTIK_SECRET_KEY.
# Pinned teaching version, read from https://docs.goauthentik.io/compose.yml on 2026-12-01.
AUTHENTIK_TAG=2026.8.7
# Host port of the web interface (inside the container authentik always listens on 9000).
COMPOSE_PORT_HTTP=9000
# Database name and user inside the private database container.
PG_DB=authentik
PG_USER=authentik
```
Lines that start with `#` are comments. `AUTHENTIK_TAG` is the pinned version; `COMPOSE_PORT_HTTP` is the host port (set `9100` here if 9000 is taken, and use that number everywhere below); `PG_DB` and `PG_USER` name the database and its user.

Create `.env` from the example, then append the two secrets. The official docs use the `openssl` commands; Windows PowerShell has no `openssl` by default, so the Windows route uses .NET's random number generator and writes hexadecimal text (it contains no characters that confuse `.env` files). PostgreSQL does not accept passwords longer than 99 characters; both routes stay below that.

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
Add-Content -Path .env -Value "AUTHENTIK_SECRET_KEY=$(New-HexSecret 60)" -Encoding ascii
```
macOS and Linux, in `lesson01` (these two `echo` lines are the ones from the official install page):
```bash
cp .env.example .env
echo "PG_PASS=$(openssl rand -base64 36 | tr -d '\n')" >> .env
echo "AUTHENTIK_SECRET_KEY=$(openssl rand -base64 60 | tr -d '\n')" >> .env
```
Check that both keys exist **without printing the secrets** (never paste the real values into chats or tickets):

```powershell
Select-String -Path .env -Pattern '^(PG_PASS|AUTHENTIK_SECRET_KEY)=' | ForEach-Object { $_.Line.Split('=')[0] }
```
```bash
grep -E '^(PG_PASS|AUTHENTIK_SECRET_KEY)=' .env | cut -d= -f1
```
Expected output (both routes):
```text
PG_PASS
AUTHENTIK_SECRET_KEY
```
If you ran the commands twice, `.env` now has duplicate keys. Delete `.env` and repeat this step.

### Step 6. Start Authentik and check that it is ready
First let Compose read your files without starting anything (`-p code101-authentik` names the **project**, so the containers are called `code101-authentik-server-1` and so on, and so that one command removes them all later):

**Commands — folder: `lesson01`**
```text
docker compose -p code101-authentik config -q
```
Expected result: no output (`-q` means quiet; the exit code is 0). If a variable is missing you see a message like `required variable PG_PASS is missing a value: database password required` (typical message): that is the `:?` text from the file, and it tells you `.env` is missing or has no secret.

Start the stack in the background (`-d` means detached). The first run downloads the images (several hundred megabytes) and then prepares the database, so it can take several minutes:

```text
docker compose -p code101-authentik up -d
```
Typical output (names and spacing differ):
```text
 Network code101-authentik_default         Created
 Volume code101-authentik_database         Created
 Volume code101-authentik_media            Created
 Container code101-authentik-postgresql-1  Healthy
 Container code101-authentik-server-1      Started
 Container code101-authentik-worker-1      Started
```
Look at the three services:

```text
docker compose -p code101-authentik ps --format "table {{.Service}}\t{{.Status}}"
```
Typical output (the times differ; right after the start the server and worker may say `health: starting`, which is normal for a minute or two):
```text
SERVICE      STATUS
postgresql   Up 2 minutes (healthy)
server       Up 2 minutes (healthy)
worker       Up 2 minutes (healthy)
```
Read the logs of the server (they are JSON lines, one event per line; there is no single line to wait for):

```text
docker compose -p code101-authentik logs --tail 20 server
```
Ask the readiness address (the official monitoring docs: `/-/health/ready/` answers with success when the server can reach PostgreSQL). Windows PowerShell:

```powershell
(Invoke-WebRequest -UseBasicParsing http://localhost:9000/-/health/ready/).StatusCode
```
macOS and Linux:
```bash
curl -s -o /dev/null -w "%{http_code}\n" http://localhost:9000/-/health/ready/
```
Expected output: `200` (the docs say 200; any 2xx number means ready). If you get a connection error, wait a minute and repeat; if it still fails, read the logs (see Common mistakes).

### Step 7. First sign-in: the initial setup flow
1. Open this address in your browser. **The slash at the end matters**; without it you get `Not Found`:

```text
http://localhost:9000/if/flow/initial-setup/
```
2. You see a setup page for the default administrator, the user `akadmin`. Type an **e-mail address** (any address, for example `admin@tasksteams.test`) and a strong throwaway **password**; store the password in a password manager. If the form asks for the password twice, type the same one twice. Click the submit button.
3. Expected result: you are signed in and land in the user interface at `http://localhost:9000/if/user/`.
4. Click **Admin interface** at the top right of that page. Expected result: the address changes to `http://localhost:9000/if/admin/` and the left menu shows **Dashboards**, **Applications**, **Customization**, **Directory** and more. This is where Steps 9 to 12 happen. Later sign-ins use the user name `akadmin` and your password at `http://localhost:9000/`.

Why a "flow"? The setup page is itself a flow, the same building block that handles every sign-in; Step 8 explains it. If the page does not load, restart the containers (`docker compose -p code101-authentik restart`), wait for the readiness check of Step 6 and try again. As a last resort the official troubleshooting page sets the password from the command line (it prompts for the new password):

```text
docker compose -p code101-authentik exec server ak changepassword akadmin
```
The docs call this a last resort that bypasses the initial setup flow.

**Break point.** The stack keeps running. To pause for the day: `docker compose -p code101-authentik stop` (the data stays). To continue: `docker compose -p code101-authentik start`, then wait for Step 6's readiness check.

### Step 8. The core ideas, and the plan before the clicks
Think of an airport. You pass checkpoints in order (the **flow**); each checkpoint does one thing (a **stage**); some checkpoints have a rule about who may pass (a **policy**); the departments (**groups**) hold the people (**users**); and every gate (**application**) speaks a certain language with the airport (**provider**).

| Word | Plain meaning | In this lesson |
|---|---|---|
| **Flow** | An ordered list of steps that ends with a result: sign in, sign up, recover a password, authorize an app, sign out. | The page of Step 7 is the flow `initial-setup`; sign-in uses the default authentication flow. |
| **Stage** | One step of a flow: identification (who are you?), password, login, consent. | Identification, password and user login stages. |
| **Policy** | A rule that says yes or no. | An application can be limited to members of groups. |
| **Binding** | The link that attaches a stage, policy, group or user to a flow or application. | Groups bound to the application (Step 12). |
| **User** and **group** | A person, and a named set of people. | `alice`, `bob`, `carol`; `tasks-admins`, `tasks-members`. |
| **Provider** | The *protocol* an app uses to talk to authentik: OAuth2/OpenID Connect, SAML, LDAP, proxy and more. | One OAuth2/OpenID provider. |
| **Application** | What the user sees on the dashboard; it **needs exactly one provider**. Its **slug** is a short URL-safe name used in addresses. | `Tasks and Teams`, slug `tasks-teams`. |
| **Scope** and **claim** | A scope is a permission label an app asks for; a claim is one fact in the token (such as `roles`). | `tasks:read`, `roles`. |
| **Scope mapping** | A small piece of code that says which claims a scope adds to the token. (In authentik: a *property mapping* of type *scope mapping*.) | Step 10. |
| **Public client** | An app that cannot keep a secret (it runs in a browser, a phone or on a desktop), so it has **no client secret** and uses PKCE. | Our provider. |

**Diagram 2: flows, providers and applications.** Open [diagrams/101-01-concepts.drawio](../../diagrams/101-01-concepts.drawio) (same viewer as Diagram 1). How to read it:
- Blue boxes are the sign-in path: the user passes the stages of the **Authentication flow** (identification, password, user login), then the **Authorization flow of the provider** decides whether the app may get a token.
- Yellow boxes: the **OAuth2 provider** `tasks-clients` serves the **Application** `tasks-teams`.
- Green boxes are what you configure: the **Groups** `tasks-admins` and `tasks-members` are tied to the application by a **Policy binding** and decide who may use it; the **Scope mappings** (`roles` and the `tasks:` scopes) decide which claims the token carries.

Before you click, read the **plan**. It is the one file that holds every value you will type in the admin interface. Create it as a record of your own setup (and as a checklist to tick).

**File: `authentik-settings.md`**
```markdown
# Authentik settings for Tasks and Teams (local practice)

Instance: `http://localhost:9000`, project `code101-authentik`, authentik 2026.8.7.
Always open it as `localhost`, never `127.0.0.1`: the issuer is built from the address you used.

## Groups and users
| Group | Members | Role claim |
|---|---|---|
| tasks-admins | alice | admin |
| tasks-members | bob, carol | member |

Users are internal users with a throwaway password that you choose. Never reuse a real password.

## Scope mappings (Customization, Property Mappings)
| Name | Scope name | Expression |
|---|---|---|
| Tasks scope tasks:read | tasks:read | `return {}` |
| Tasks scope tasks:write | tasks:write | `return {}` |
| Tasks scope tasks:admin | tasks:admin | `return {}` |
| Tasks scope roles | roles | the file `roles-scope-mapping.txt` |

## Application
| Setting | Value |
|---|---|
| Name | Tasks and Teams |
| Slug | tasks-teams |
| Policy engine mode | any |
| Bound groups | tasks-admins, tasks-members |

## OAuth2/OpenID provider
| Setting | Value |
|---|---|
| Name | Tasks and Teams provider |
| Authorization flow | default-provider-authorization-implicit-consent |
| Invalidation flow | default-provider-invalidation-flow |
| Client type | Public (no client secret) |
| Client ID | tasks-clients |
| Signing key | authentik Self-signed Certificate |
| Grant types | authorization code, refresh token |
| Access token validity | minutes=5 |
| Refresh token validity | hours=8 |
| Subject mode | Based on user UUID |
| Include claims in id_token | on |
| Issuer mode | each provider has a different issuer (default) |
| Scopes | openid, profile, email, offline_access, roles, tasks:read, tasks:write, tasks:admin |

## Redirect URIs of the provider
| Matching | Type | URI | Used by |
|---|---|---|---|
| Strict | Authorization | http://localhost:4200/auth/callback | Angular client |
| Strict | Authorization | http://localhost:5173/auth/callback | React client |
| Strict | Authorization | com.code101.tasks:/oauth2redirect | Flutter clients |
| Regex | Authorization | http://127\.0\.0\.1:\d+/callback | C and C++ desktop clients (any port) |
| Strict | Post Logout | http://localhost:4200/login | Angular client |
| Strict | Post Logout | http://localhost:5173/login | React client |
| Strict | Post Logout | com.code101.tasks:/logout | Flutter clients |
```
Where the values come from: the Angular and React redirect and post-logout addresses, the mobile addresses `com.code101.tasks:/oauth2redirect` and `com.code101.tasks:/logout` and the desktop loopback address `http://127.0.0.1:<port>/callback` are the ones in the capstone client sources (`environment.ts` and `auth.config.ts` of Angular, `oidc-config.ts` of React, `config/dev.json` of Flutter, `Session.cpp` and `auth.c` of the desktop clients) and design documents (platform TDD section 7). The scope names `tasks:read`, `tasks:write` and `tasks:admin` and the role names `admin` and `member` are the platform's.

### Step 9. Create the groups and the users
Menu labels can differ slightly between versions; look for the same words. You are signed in as `akadmin` in the admin interface.

**Groups.**
1. In the left menu open **Directory**, then **Groups**.
2. Click **New Group** (the button above the table; older releases label it **Create**). A form opens.
3. **Group Name**: `tasks-admins`. Leave **Superuser Privileges** **off**: a group with that switch can change everything in authentik, including the sign-in flows. Leave **Parents** and **Roles** empty. Click **Create**.
4. Repeat steps 2 and 3 with **Group Name** `tasks-members`, also without superuser privileges.

**Users.** Create three users, one at a time:
1. **Directory**, **Users**, click **New User**. A wizard asks for the kind of user: choose **Internal User** and click **Next** (the first-steps guide of the docs does the same).
2. Fill the form from this table, leave **Active** on and the default **Path**, and finish with **Create** (the wizard may show a last page with credentials; click **Close**).

| Username | Display Name | E-mail | Group |
|---|---|---|---|
| `alice` | Alice Admin | alice@tasksteams.test | `tasks-admins` |
| `bob` | Bob Member | bob@tasksteams.test | `tasks-members` |
| `carol` | Carol Member | carol@tasksteams.test | `tasks-members` |

3. Set the password: in **Directory > Users** click the user name to open the user, click **Set password**, type a throwaway password twice, click **Set Password**. Expected result: a green message that the password was updated. An administrator who sets a password directly is not held to the password policy (the hardening page of the docs says so), so a short practice password works; still never reuse a real one. Write the three passwords in your password manager: you need them in Step 12 and Step 14.

**Put the users in the groups.** For each group: **Directory > Groups**, click the group name, open the tab **Users**, click the **+** (tooltip **Add users**) above the user table, tick the users from the table above in the dialog **Select users**, click **Confirm**. (Alternative: open the user, tab **Groups**, and add the group there.)

Expected result: **Directory > Groups** lists `tasks-admins` and `tasks-members` with the member counts 1 and 2 (the page may also list the built-in `authentik Admins` group).

### Step 10. Create four scope mappings
A **scope mapping** is evaluated when a client asks for the scope and the user signs in. It returns a Python dictionary of claims. Create four, one at a time:
1. In the left menu open **Customization**, then **Property Mappings**.
2. Click **New Property Mapping**. A wizard lists the mapping types: choose **Scope Mapping** and click **Next**.
3. Fill **Name**, **Scope name**, **Description** and **Expression** from this table (the fourth row uses the code below), then click **Finish** (the button may be labelled **Create**).
4. Repeat steps 2 and 3 for the other rows.

| Name | Scope name | Description | Expression |
|---|---|---|---|
| `Tasks scope tasks:read` | `tasks:read` | Read tasks and teams | `return {}` |
| `Tasks scope tasks:write` | `tasks:write` | Create and change tasks | `return {}` |
| `Tasks scope tasks:admin` | `tasks:admin` | Administrative operations | `return {}` |
| `Tasks scope roles` | `roles` | Your role in Tasks and Teams | the expression below |

Expected result: the list **Property Mappings** shows the four new names (type **Scope Mapping**; type the first letters of `Tasks scope` in the search box to find them among the managed entries).

The first three add no claims; they exist so that authentik **keeps** those scope names in the `scope` claim that the backends read (a scope that no mapping defines on the provider is not granted). The fourth is the interesting one. Use the **Expression** field for this code (the functions and objects, `request.user` and the group list `request.user.groups.all()`, are from the docs pages *Property mapping expressions* and *User properties and attributes*):

**File: `roles-scope-mapping.txt`**
```python
# Scope mapping, scope name: roles
# Turns group membership into the role claims the Tasks and Teams backends read.
role_for_group = {
    "tasks-admins": "admin",
    "tasks-members": "member",
}
roles = [
    role_for_group[group.name]
    for group in request.user.groups.all()
    if group.name in role_for_group
]
# "roles" is the flat claim. "realm_access" copies the Keycloak shape, so a
# backend written for Keycloak needs no code change.
return {
    "roles": roles,
    "realm_access": {"roles": roles},
}
```
How it works, line by line:

| Part | Meaning |
|---|---|
| `role_for_group = {...}` | A lookup table from authentik group names to the role names the backends know. |
| `request.user.groups.all()` | The groups the signed-in user belongs to **directly** (the docs name this property `groups`; use `request.user.all_groups()` to include parent groups; older versions called it `ak_groups`). |
| the list comprehension | For every group of the user whose name is in the table, take the role. Alice gets `["admin"]`; Bob and Carol get `["member"]`. A user in no matching group gets `[]`. |
| `return {...}` | An OAuth2 scope mapping **must return a dictionary**. Each key becomes a claim. |
| `"roles"` and `"realm_access"` | Both carry the same list. `roles` is the clean, flat claim. `realm_access.roles` is the shape the capstone backends already read from Keycloak. |

Two rules from the docs: the **client must request** the scope (here `roles`) and the mapping **must be assigned** to the provider (Step 11), otherwise the claims do not appear. And by default every user who may use the application may request any of its scopes: the role claim is *information*, and the backend still decides what a role may do. (If you want to restrict who may *ask* for `tasks:admin`, the docs show an expression policy on the application that tests `request.context["oauth_scopes"]`.)

### Step 11. Create the application and the public PKCE provider
1. In the left menu open **Applications**, then **Applications**, and click **New Application**. A wizard opens with five pages: the application, the provider type, the provider, bindings and a review. Use the plan in `authentik-settings.md`.

**Page 1, Configure the Application:** **Application Name** `Tasks and Teams`, **Slug** `tasks-teams`, **Group** empty, **Policy engine mode** `any`. Leave **UI Settings** empty. Click **Next**.

**Page 2, Choose a Provider Type:** click the tile **OAuth2/OpenID Provider** (the docs call it OAuth2/OIDC), then **Next**.

**Page 3, Configure OAuth2 Provider.** Fill the fields from the table, top to bottom. The groups **Advanced flow settings** and **Advanced protocol settings** are collapsed: click their titles to open them.

| Where | Field | Value | Why |
|---|---|---|---|
| top | **Provider Name** | `Tasks and Teams provider` | Any readable name. |
| top | **Authorization Flow** | the flow with the slug `default-provider-authorization-implicit-consent` (the list shows a name and, under it, the slug; the explicit-consent flow has the same name, so match the slug) | Our own apps need no "allow this app?" page. For third-party apps choose explicit consent. |
| **Protocol settings** | **Client Type** | **Public** | The apps cannot keep a secret, so there is **no client secret**: choosing Public hides the **Client Secret** field. |
| **Protocol settings** | **Client ID** | `tasks-clients` (replace the random text) | You choose it. It becomes the `aud` claim of every token. |
| **Protocol settings** | **Grant Types** | tick **Authorization Code** and **Refresh token**; untick every other box | Implicit, hybrid, client credentials, password, device code and token exchange are not needed. The OAuth 2.0 security guidance (RFC 9700, linked by the authentik docs) advises against the implicit grant. |
| **Protocol settings** | **Redirect URIs/Origins (RegEx)** | the seven rows listed below | Authentik sends the user back **only** to these addresses. |
| **Protocol settings** | **Logout URI** | leave empty | Back-channel or front-channel logout needs a logout endpoint in the app; ours have none. |
| **Protocol settings** | **Signing Key** | `authentik Self-signed Certificate` | **Required for our backends.** Without a signing key authentik signs with HS256 and the client secret (the docs say so) and publishes no public key, so a backend could not verify anything. With a certificate tokens are RS256. |
| **Advanced flow settings** | **Invalidation Flow** | `default-provider-invalidation-flow` (normally already selected) | Used on sign-out from the app; it ends only the app's session. |

Redirect URIs: for each row below click the add-entry button under the list, then set the three controls of the new row: the **matching** drop-down (`Strict` or `Regex`), the **URL** text box and the **type** drop-down (`Authorization` or `Post Logout`). **Strict** means the address must be identical, character for character. **Regex** means the address must fully match a regular expression; a period in a regex matches any character, so write `\.` for a real dot (the docs warn about this). Use Regex only where the port is unknown: a desktop app picks a free loopback port at every start (RFC 8252, "native apps"), so its redirect is `http://127.0.0.1:<port>/callback`. **Post Logout** entries are the addresses the app may send the browser to after sign-out.

| Matching | Type | URI |
|---|---|---|
| Strict | Authorization | `http://localhost:4200/auth/callback` |
| Strict | Authorization | `http://localhost:5173/auth/callback` |
| Strict | Authorization | `com.code101.tasks:/oauth2redirect` |
| Regex | Authorization | `http://127\.0\.0\.1:\d+/callback` |
| Strict | Post Logout | `http://localhost:4200/login` |
| Strict | Post Logout | `http://localhost:5173/login` |
| Strict | Post Logout | `com.code101.tasks:/logout` |

Now open **Advanced protocol settings** and set:

| Field | Value | Why |
|---|---|---|
| **Access Code Validity** | leave `minutes=1` | The one-time code is valid for one minute (Step 14 relies on it). |
| **Access Token Validity** | `minutes=5` | The default in the model is `hours=1`. A backend cannot revoke a token before it expires, so keep it short (the Keycloak realm of the capstone uses 5 minutes). |
| **Refresh Token Validity** | `hours=8` | The default is `days=30`. Pick what your policy allows. A refresh token is only issued when the client asks for `offline_access`. |
| **Refresh Token Threshold** | leave the default | When a refresh token is renewed. |
| **Scopes** | move exactly these into **Selected Scopes**: `openid`, `profile`, `email`, `offline_access`, plus your four mappings `Tasks scope roles`, `Tasks scope tasks:read`, `Tasks scope tasks:write`, `Tasks scope tasks:admin` | The mappings you created plus authentik's defaults. A scope that is not selected here is not granted. |
| **Encryption Key** | leave empty | Tokens stay plain signed JWTs. |
| **Subject Mode** | **Based on the User's UUID** | The platform stores the token's `sub` as a UUID user id. The default (hashed user id) is not a UUID. |
| **Include claims in id_token** | **on** | The docs: claims of scope mappings appear in the ID token and the access token only when this is on. The backends read the **access** token. |
| **Issuer mode** | **Each provider has a different issuer, based on the application slug** (default) | The issuer becomes `http://localhost:9000/application/o/tasks-teams/`. |

Click **Next**. **Page 4, Configure Policy Bindings** is optional; click **Next** without binding (Step 12 does it). **Page 5, Review and Submit Application** lists what you entered; check the slug and the client ID, then click **Create Application**. Expected result: a green confirmation, and the application appears in the list.

**About PKCE in authentik.** In the source (tag `version/2026.8.7`: `views/authorize.py`, `token/authorization_code.py`; read, not run) the server checks the `code_verifier` only when the client sent a `code_challenge`; there is no switch "PKCE required", unlike Keycloak's client attribute. Security therefore depends on every client sending `code_challenge_method=S256` (a missing method is treated as `plain`: never use that); the capstone clients send S256. More: [guide 04](../../guide/04-connect-your-project.md), section 3.

**Browsers and the token endpoint.** Single-page apps call the token endpoint from the browser. Authentik answers those cross-origin calls only for origins equal to the origin of one of the provider's redirect URIs (source, `views/token.py`; not run), so Angular on `http://localhost:4200` and React on `http://localhost:5173` need no extra setting. A token request with an unknown client ID gets no CORS headers and shows up in the browser as a CORS error.

Expected result: **Applications > Applications** lists `Tasks and Teams`; **Applications > Providers** lists `Tasks and Teams provider` with its OpenID configuration URL.

### Step 12. Bind the groups to the application and sign in as alice
By default (no bindings) every user can use an application. Add bindings so that only the two groups can.
1. **Applications > Applications**, click the name `Tasks and Teams`, open the tab **Policy / Group / User Bindings**.
2. Click **Create or bind...** (older releases: **Bind existing policy/group/user**). If a list of types opens, choose **Bind Existing...** and then **Bind a group**; you then see a form with the fields **Group**, **Enabled**, **Order** and **Timeout**.
3. **Group**: `tasks-admins`; **Order**: `0`; leave the rest; click **Create**.
4. Repeat steps 2 and 3 with **Group** `tasks-members` and **Order** `1`.
Because the **Policy engine mode** is `any`, one matching binding is enough. Expected result: the tab lists two bindings, `Group tasks-admins` and `Group tasks-members`.

Test it in a **private (incognito) window**, so you stay signed in as `akadmin` in the normal one: open `http://localhost:9000/`, enter the user name `alice` and her password. Expected result: the user interface lists the application **Tasks and Teams**. Sign out (menu at the top right) and repeat as `bob`. If an application list is empty, the user is in no bound group: recheck the group membership of Step 9.

(Do not click the application tile: its launch address is guessed from the first redirect URI, `http://localhost:4200`, where nothing runs yet.)

### Step 13. Read the discovery document and the keys (predict first)
Every OpenID Connect server publishes a **discovery document**: one JSON file with all its addresses. For an authentik application it lives under the application slug:

```text
http://localhost:9000/application/o/tasks-teams/.well-known/openid-configuration
```
The **JWKS** (JSON Web Key Set) is the list of public keys that verify the signature of tokens. The backends need only three facts: the **issuer**, the **JWKS address**, and the **audience**.

**Predict.** Before you run anything, write down (a) the exact `issuer` value, including the last character, and (b) the `jwks_uri`. Hint: the issuer is built from the address you typed in the browser, the path `/application/o/` and the slug.

Now create the script. It takes two optional arguments (the base address and the slug) and prints the two values.

**File: `check-authentik.ps1`**
```powershell
# Fetches the OpenID discovery document of an authentik application and prints two values.
# Run: powershell -ExecutionPolicy Bypass -File .\check-authentik.ps1
param(
    [string]$BaseUrl = "http://localhost:9000",
    [string]$Slug = "tasks-teams"
)

$ErrorActionPreference = "Stop"

$discoveryUrl = "$BaseUrl/application/o/$Slug/.well-known/openid-configuration"
Write-Host "Discovery URL: $discoveryUrl"

$doc = Invoke-RestMethod -Uri $discoveryUrl -TimeoutSec 10

Write-Host "issuer:   $($doc.issuer)"
Write-Host "jwks_uri: $($doc.jwks_uri)"
```
How it works: `param(...)` declares the two arguments with defaults. `$ErrorActionPreference = "Stop"` turns every error into a stop, so a failed download ends the script with a non-zero exit code. `Invoke-RestMethod` downloads the address and turns the JSON into an object, so `$doc.issuer` is the field `issuer`. `-ExecutionPolicy Bypass` applies to this one run only; it changes no machine setting (see Common mistakes for the message you get without it).

For macOS and Linux:

**File: `check-authentik.sh`**
```bash
#!/usr/bin/env bash
# Fetches the OpenID discovery document of an authentik application and prints two values.
# Run: bash check-authentik.sh   (optional arguments: base URL, application slug)
set -euo pipefail

BASE_URL="${1:-http://localhost:9000}"
SLUG="${2:-tasks-teams}"

DISCOVERY_URL="$BASE_URL/application/o/$SLUG/.well-known/openid-configuration"
echo "Discovery URL: $DISCOVERY_URL"

DOC="$(curl -fsS --max-time 10 "$DISCOVERY_URL")"

echo "issuer:   $(printf '%s' "$DOC" | sed -n 's/.*"issuer" *: *"\([^"]*\)".*/\1/p')"
echo "jwks_uri: $(printf '%s' "$DOC" | sed -n 's/.*"jwks_uri" *: *"\([^"]*\)".*/\1/p')"
```
How it works: `set -euo pipefail` stops at the first error, an unset variable or a failed pipe. `${1:-default}` means "first argument, or the default". `curl -fsS --max-time 10` fails on an HTTP error (`-f`), stays quiet except for errors (`-sS`) and gives up after 10 seconds. The two `sed` commands pull the text between the quotes after `"issuer":` and `"jwks_uri":`; if you have `jq`, `jq -r .issuer` does the same more robustly.

Run it. Windows PowerShell, in `lesson01`:

**Commands — folder: `lesson01`**
```powershell
powershell -ExecutionPolicy Bypass -File .\check-authentik.ps1
```
macOS and Linux:
```bash
bash check-authentik.sh
```
Expected output (typical; both routes; not captured):
```text
Discovery URL: http://localhost:9000/application/o/tasks-teams/.well-known/openid-configuration
issuer:   http://localhost:9000/application/o/tasks-teams/
jwks_uri: http://localhost:9000/application/o/tasks-teams/jwks/
```
Compare with your prediction. (The same values are in the admin interface: **Applications > Providers**, click `Tasks and Teams provider`, tab **Overview**, fields **OpenID Configuration URL** and **OpenID Configuration Issuer**.) Notice the **trailing slash** of the issuer: the backends compare the issuer **character for character**, so `.../tasks-teams` is a different issuer. Notice also `localhost`: authentik builds the issuer from the address of the request, so if you had opened `http://127.0.0.1:9000` the issuer would say `127.0.0.1` and no backend configured for `localhost` would accept your tokens.

Other values you can read from the same document: the authorization endpoint is global, `http://localhost:9000/application/o/authorize/`, the token endpoint is `http://localhost:9000/application/o/token/`, the user info endpoint is `.../userinfo/`, and the end-session endpoint is `.../application/o/tasks-teams/end-session/`. Look at the keys (Windows PowerShell, then macOS and Linux):

```powershell
Invoke-RestMethod http://localhost:9000/application/o/tasks-teams/jwks/ | ConvertTo-Json -Depth 5
```
```bash
curl -fsS http://localhost:9000/application/o/tasks-teams/jwks/
```
Expected result (typical): JSON with a list `keys`; each key has `kty` (`RSA`), a key id `kid`, `use` (`sig`) and the public numbers `n` and `e`. A **public** key list is safe to expose; the private key stays in authentik.

### Step 14. Optional: get a real token by hand
Skip this step if you are short of time; it shows what the clients do. You play a client app with the PKCE example pair of RFC 7636 Appendix B (public, fine for practice; a real app makes a new random verifier every time).

```mermaid
sequenceDiagram
    autonumber
    actor U as Alice in a private window
    participant C as Client app
    participant A as authentik
    participant B as Backend API
    C->>C: make code_verifier, code_challenge as S256 of it, and state
    C->>A: open authorize endpoint with client_id, redirect_uri, scope, state, code_challenge
    A->>U: sign-in flow with identification, password and login stages
    U->>A: user name and password
    A->>C: redirect to redirect_uri with code and state
    C->>A: POST token endpoint with code, code_verifier and client_id, no secret
    A->>C: access token as a signed JWT, and an ID token
    C->>B: API call with Authorization Bearer access token
    B->>A: GET the JWKS once, then cached
    B->>B: check signature, iss, aud, exp, scope and role
```
**1. Open the authorization address** in the private window (one line; `%3A` and `%2F` are escaped `:` and `/`):

```text
http://localhost:9000/application/o/authorize/?client_id=tasks-clients&redirect_uri=http%3A%2F%2Flocalhost%3A5173%2Fauth%2Fcallback&response_type=code&scope=openid%20profile%20roles%20tasks%3Aread%20tasks%3Awrite&state=k3J9xQ&code_challenge=E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM&code_challenge_method=S256
```
Sign in as `alice`. The browser is redirected to `http://localhost:5173/auth/callback?code=...&state=k3J9xQ`. Nothing listens there, so the browser shows a connection error. That is fine: **copy the value after `code=`** from the address bar (up to the `&`). It is valid for about one minute (the provider's default), so do the next part at once. If you see a "redirect URI" error page instead, a redirect URI in Step 11 is wrong.

**2. Exchange the code for a token and read it.** Windows PowerShell:

```powershell
$code = Read-Host "Paste the code from the address bar"
$token = Invoke-RestMethod -Method Post -Uri "http://localhost:9000/application/o/token/" -Body @{
    grant_type    = "authorization_code"
    client_id     = "tasks-clients"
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
RESPONSE="$(curl -sS -X POST http://localhost:9000/application/o/token/ \
  -d grant_type=authorization_code \
  -d client_id=tasks-clients \
  -d "code=$CODE" \
  -d redirect_uri=http://localhost:5173/auth/callback \
  -d code_verifier=dBjftJeZ4CVP-mB92K27uhbUJU1p1r_wW1gFWFOEjXk)"
printf '%s' "$RESPONSE" | python3 -c "import sys,json,base64; p=json.load(sys.stdin)['access_token'].split('.')[1]; print(json.dumps(json.loads(base64.urlsafe_b64decode(p+'='*(-len(p)%4))), indent=2))"
```
Notice what is **missing**: there is no `client_secret`. The request body is identical to the one in the primer, only the addresses differ. The access token is a JWT; the three parts are separated by dots and the middle part (the payload) is base64url text, which is **not encryption**: anyone can read it.

**Predict**, then compare: which value does `roles` have for alice, and what is `aud`? The decoded payload looks like this. The shape comes from the authentik source and the docs; the values here are placeholders, not a capture:

```json
{
  "iss": "http://localhost:9000/application/o/tasks-teams/",
  "sub": "<the user's UUID>",
  "aud": "tasks-clients",
  "exp": "<issue time + 300 seconds>",
  "iat": "<issue time>",
  "scope": "openid profile roles tasks:read tasks:write",
  "preferred_username": "alice",
  "groups": ["tasks-admins"],
  "roles": ["admin"],
  "realm_access": { "roles": ["admin"] }
}
```
Real tokens carry more claims (for example `azp`, `jti`, `auth_time`, `amr` and `sid`). Checks to make: `iss` ends with `/`; `aud` is the client ID, a single string; `exp - iat` is 300 because of `minutes=5`; `sub` looks like a UUID; `scope` contains `tasks:read`. If `roles` is missing, see Common mistakes.

### Step 15. Point a Tasks and Teams backend and client at Authentik
**Diagram 3: Tasks and Teams with Authentik.** Open [diagrams/101-01-swap-topology.drawio](../../diagrams/101-01-swap-topology.drawio) (same viewer as Diagram 1). How to read it:
- Clients (blue; run any one) sign the user in at Authentik (yellow, `localhost:9000`) with the authorization code and PKCE, then call the backend API (green, `localhost:8000`) with the access token as a bearer token.
- The API never calls Authentik per request; it fetches the public signing keys (JWKS) from Authentik and checks every token itself, then reads and writes PostgreSQL.
- Keycloak (dashed grey) can keep running; nothing uses it after the swap.

Each capstone backend validates tokens with the same rules: RS256 only, exact issuer, audience, expiry, scope and role. The backends read **three settings** that name Keycloak. Replace the values and the **backend code does not change**, because Step 10 already emits `realm_access.roles` and Step 11 made `sub` a UUID. The clients need settings and, for three of them, a small code edit (part C).

**Before you start this step:** Authentik runs (Step 6), Steps 9 to 12 are done, and you have run Step 14 (you need its token for the check in part B). Start Authentik first: the container route in part A joins its Docker network, which exists only while the project runs.

**Part A. The three backend settings.** These are the values to use. Pick the lines of **one** backend.

**File: `backend-env-authentik.example`**
```dotenv
# Token settings of the Tasks and Teams backends when Authentik replaces Keycloak.
# Only the identity values change. Use the lines of ONE backend.
# The issuer is written with "localhost" and a trailing slash, exactly as it appears in the token.
# The key address uses 127.0.0.1 because the keys are public and do not depend on the host name.

# Python and Rust backends
TOKEN_ISSUER=http://localhost:9000/application/o/tasks-teams/
TOKEN_AUDIENCE=tasks-clients
JWKS_URL=http://127.0.0.1:9000/application/o/tasks-teams/jwks/

# Go backend
KEYCLOAK_ISSUER=http://localhost:9000/application/o/tasks-teams/
KEYCLOAK_AUDIENCE=tasks-clients
KEYCLOAK_JWKS_URL=http://127.0.0.1:9000/application/o/tasks-teams/jwks/

# ASP.NET backend
Auth__Issuer=http://localhost:9000/application/o/tasks-teams/
Auth__MetadataAddress=http://127.0.0.1:9000/application/o/tasks-teams/.well-known/openid-configuration
Auth__Audience=tasks-clients
Auth__RequireHttpsMetadata=false
```
The variable names are the ones the backends read (`TOKEN_ISSUER`, `TOKEN_AUDIENCE`, `JWKS_URL` in Python `app/config.py` and Rust `src/config.rs`; `KEYCLOAK_ISSUER`, `KEYCLOAK_AUDIENCE`, `KEYCLOAK_JWKS_URL` in Go `internal/config/config.go`, whose names still say Keycloak; `Auth__Issuer` and the others in the ASP.NET `Auth` section). Why the issuer says `localhost` and the key address says `127.0.0.1`: the issuer is a **name** that must match the token, the key address is a **place** to fetch from.

**A1. The API runs on your computer** (`uvicorn`, `cargo run`, `go run`, `dotnet run`, as in your backend's run chapter). Set the three values where that chapter set the Keycloak values, then stop the API with `Ctrl+C` and start it again:

| Backend | Where the three values live |
|---|---|
| Python, Rust | the lines `TOKEN_ISSUER`, `TOKEN_AUDIENCE`, `JWKS_URL` in the file `.env` of the backend project (copied from `.env.example`; Rust reads it through `dotenvy`) |
| Go | environment variables of the terminal that runs the API. Windows PowerShell: `$env:KEYCLOAK_ISSUER = "http://localhost:9000/application/o/tasks-teams/"` and the same form for the other two. macOS and Linux: `export KEYCLOAK_ISSUER=http://localhost:9000/application/o/tasks-teams/` and the other two |
| ASP.NET | the section `Auth` of `src/TasksApi/appsettings.json` (keys `Issuer`, `MetadataAddress`, `Audience`), or the environment variables `Auth__Issuer`, `Auth__MetadataAddress`, `Auth__Audience` (these win over the file) |

**A2. The API runs in a container** (the backend's `docker compose` with `docker-compose.override.yml`). A container cannot reach Authentik at `127.0.0.1` (that is the container itself) and the Keycloak lines of the override file are fixed values, so edit the override file instead of `.env`:
1. Open `docker-compose.override.yml` in the backend project folder.
2. In the service `api`, under `environment:`, replace the three Keycloak lines with the same keys and these values. Python and Rust: `TOKEN_ISSUER: http://localhost:9000/application/o/tasks-teams/`, `TOKEN_AUDIENCE: tasks-clients`, `JWKS_URL: http://server:9000/application/o/tasks-teams/jwks/`. Go: `KEYCLOAK_ISSUER`, `KEYCLOAK_AUDIENCE`, `KEYCLOAK_JWKS_URL` with the same three values. ASP.NET: `Auth__Issuer: "http://localhost:9000/application/o/tasks-teams/"`, `Auth__Audience: "tasks-clients"`, `Auth__MetadataAddress: "http://server:9000/application/o/tasks-teams/.well-known/openid-configuration"` (keep `Auth__RequireHttpsMetadata: "false"`).
3. In the same service, replace the two lines
```yaml
    networks:
      - tasksteams
```
with
```yaml
    networks:
      - tasksteams
      - authentik
```
4. At the very end of the file (column 0) add:
```yaml
networks:
  authentik:
    name: code101-authentik_default
    external: true
```
5. Recreate the API: `docker compose up -d --force-recreate api` in the backend project folder. The container now sits on the Authentik network too, where Authentik's `server` service is reachable as `http://server:9000`; the issuer keeps the name `localhost` because that is what the token carries. The Keycloak container still starts with the backend; leave it. (`host.docker.internal` is an alternative on Docker Desktop. On Linux Engine it needs an `extra_hosts` entry and cannot reach a port that is published only on `127.0.0.1`, as ours is; the network join works on every system.)

**Part B. Check the backend with a real token.** The capstone's `conformance.py` obtains its tokens from Keycloak with the password grant, which our Authentik provider deliberately does not allow, so it cannot be your proof here. Use the token of Step 14 (valid for 5 minutes; run Step 14 again if it has expired). Windows PowerShell, in the same window as Step 14 (where `$token` exists):

```powershell
Invoke-RestMethod http://localhost:8000/v1/me -Headers @{ Authorization = "Bearer $($token.access_token)" } | ConvertTo-Json -Depth 5
```
macOS and Linux, in the same shell as Step 14 (where `RESPONSE` exists):
```bash
ACCESS="$(printf '%s' "$RESPONSE" | python3 -c "import sys,json; print(json.load(sys.stdin)['access_token'])")"
curl -fsS http://localhost:8000/v1/me -H "Authorization: Bearer $ACCESS"
```
Expected result (typical): JSON with `username` `alice`, `roles` `["admin"]` and `scopes` `["tasks:read","tasks:write"]` (the `email` is a placeholder such as `alice@users.invalid` because Step 14 did not request the `email` scope). Typical failures: `401` with a log line about the issuer or audience means a value of Part A is wrong (compare with Step 13); `401` and a connection error to the keys means the API cannot reach the JWKS address (A2 step 3 and 4); `403` means the token lacks a scope.

**Part C. The clients.** The redirect addresses are the ones you registered in Step 11. In every client the **issuer or authority** becomes `http://localhost:9000/application/o/tasks-teams/`, the **client ID** becomes `tasks-clients`, and the **scope list** gets `roles` (without it no role claim is issued). Where each capstone keeps these (paths are relative to the client project; the final phase of each capstone has the files; edits derived by reading the code, not run):

| Client | Settings to change | Code edit needed |
|---|---|---|
| Angular (`web-angular`) | in **both** `src/environments/environment.development.ts` and `src/environments/environment.ts`: `issuer: 'http://localhost:9000/application/o/tasks-teams/'`, `clientId: 'tasks-clients'`, `scopes: 'openid profile email roles tasks:read tasks:write'`. For the container build also pass `--build-arg OIDC_ISSUER=...` and `--build-arg OIDC_CLIENT_ID=tasks-clients` (the scopes are not a build argument, so edit the file) | `src/app/auth/auth.config.ts`: change `strictDiscoveryDocumentValidation: true,` to `strictDiscoveryDocumentValidation: false,`. Reason: the library then requires every endpoint of the discovery document to start with the issuer, but Authentik's authorize and user-info endpoints are global (`/application/o/authorize/`), so strict validation rejects the document. Keep the trailing slash of the issuer |
| React (`web-react`) | in the file `.env` (copied from `.env.example`): `VITE_OIDC_AUTHORITY=http://localhost:9000/application/o/tasks-teams/` and `VITE_OIDC_CLIENT_ID=tasks-clients`; in `src/config.ts` change `scopes` to `'openid profile email roles tasks:read tasks:write'` | none for `npm run dev`. For the nginx container build also add `http://localhost:9000` to the `connect-src` list of the `Content-Security-Policy` line in `nginx.conf` (otherwise the browser blocks the calls to Authentik) and pass the same two values as the `VITE_OIDC_AUTHORITY` and `VITE_OIDC_CLIENT_ID` build arguments |
| Flutter (`mobile-flutter`) | in `config/dev.json` and `config/usb.json`: `"OIDC_ISSUER": "http://localhost:9000/application/o/tasks-teams/"` and `"OIDC_CLIENT_ID": "tasks-clients"` (keep `OIDC_REDIRECT_URI` and `OIDC_LOGOUT_URI`, both are registered in Step 11). Run `adb reverse tcp:9000 tcp:9000` instead of the `8180` command, so `localhost:9000` inside the phone reaches Authentik | `lib/core/config.dart`: add `'roles',` to the list `scopes` (after `'offline_access',`) |
| C desktop (`desktop-c`) | environment variables before starting the app: `TASKS_OIDC_ISSUER=http://localhost:9000/application/o/tasks-teams/` and `TASKS_OIDC_CLIENT=tasks-clients` | `src/config.h`: change the line `#define TS_SCOPES "openid profile email tasks:read tasks:write"` to `#define TS_SCOPES "openid profile email roles tasks:read tasks:write"`. `src/auth.c`, function `discover`: the app builds the discovery address as the issuer plus `/.well-known/...`, which gives a double slash after Authentik's trailing slash. Replace the line `if (!ts_setf(url, sizeof url, "%s/.well-known/openid-configuration", a->cfg.issuer)) {` with the three lines `const size_t issuer_len = strlen(a->cfg.issuer);`, `const char *sep = (issuer_len > 0 && a->cfg.issuer[issuer_len - 1] == '/') ? "" : "/";` and `if (!ts_setf(url, sizeof url, "%s%s.well-known/openid-configuration", a->cfg.issuer, sep)) {` |
| C++ desktop (`desktop-cpp`) | environment variable `OIDC_ISSUER=http://localhost:9000/application/o/tasks-teams/` (the app removes the trailing slash itself) | `src/core/Config.hpp`: change the defaults to `std::string clientId{"tasks-clients"};` and `std::string scope{"openid profile email roles tasks:read tasks:write"};`. `src/auth/OidcClient.cpp`, function `discover`: Authentik's `issuer` ends in `/` but the app compares it with the configured issuer without that slash. Replace `jsonString(document, "issuer") != config_.issuer` with `withoutTrailingSlash(jsonString(document, "issuer")) != config_.issuer` |

Sign in with the **Authentik** users (alice, bob, carol of Step 9), not with the Keycloak users of the capstone.

What differs from Keycloak, in one table:

| Topic | Keycloak (capstone) | Authentik (this lesson) |
|---|---|---|
| Issuer | `http://localhost:8180/realms/tasksteams` | `http://localhost:9000/application/o/tasks-teams/` (application slug, **trailing slash**) |
| Discovery document | `/realms/tasksteams/.well-known/openid-configuration` | `/application/o/tasks-teams/.well-known/openid-configuration` |
| Authorize and token endpoints | inside the realm path | global: `/application/o/authorize/` and `/application/o/token/` |
| JWKS | `/realms/tasksteams/protocol/openid-connect/certs` | `/application/o/tasks-teams/jwks/` |
| Audience `aud` | `tasks-api`, added by an audience mapper | the provider's **client ID** (`tasks-clients`) |
| Role claim | `realm_access.roles` | none by default; `groups` comes with the `profile` scope; our `roles` mapping adds `roles` and a Keycloak-shaped `realm_access.roles` |
| `sub` | the user's UUID | a hashed id by default; set **Subject mode** to the user UUID (Step 11) |
| Access token lifetime | 5 minutes in the capstone realm | default `hours=1`; we set `minutes=5` |
| Refresh token | rotation with `revokeRefreshToken` | only with the `offline_access` scope; refresh tokens are rotated on use by default (`seconds=0` threshold) |
| PKCE | a client attribute makes `S256` mandatory | not enforced by a switch; the client must send `S256` |
| Loopback redirect (desktop) | Keycloak accepts any port for `http://127.0.0.1/...` (read in its docs and issues, not run by us) | a **Regex** redirect entry such as `http://127\.0\.0\.1:\d+/callback` |
| Setup as code | the realm file imported at start | blueprints, the API or the admin interface (this lesson clicked) |

Two honest caveats. **First**, the platform's seed data gives alice, bob and carol fixed user ids from Keycloak; Authentik generates its own UUIDs, and the backend creates the user row on first use (requirement R-03), so team memberships of the seed data will not belong to your Authentik users. Create a team first. **Second**, we did not run any backend or client against Authentik: Parts A to C are derived from reading the capstone code and the Authentik source, and the `/v1/me` check of Part B is your proof. The capstone's `conformance.py` cannot run against Authentik unchanged because it gets its tokens from Keycloak.

### Step 16. Security hardening checklist
This lesson ran on a laptop with practice data. Before an instance holds real people, work through this list (sources are the *Hardening authentik*, *Upgrade authentik*, *Backup and restore*, *Docker Compose installation* and *Monitoring* pages of the official docs).

| # | Item | What to do |
|---|---|---|
| 1 | **Change the default admin** | `akadmin` is a well-known name. Create named administrator accounts, give them access through **roles** and permissions rather than the superuser switch where you can, require a second factor on every administrator, then deactivate `akadmin`. Review superuser groups regularly. |
| 2 | **HTTPS in production** | Put a reverse proxy with a real certificate in front and publish authentik only to the proxy (our `127.0.0.1` binding already refuses direct network access). Tokens and cookies must never travel over plain HTTP. The proxy must let server-to-server calls to the discovery and JWKS addresses through (the docs warn about CDNs and firewalls that challenge them). |
| 3 | **Secret handling** | `PG_PASS` and `AUTHENTIK_SECRET_KEY` live only in `.env` or a secret store, never in Git, screenshots or chats. Do not change the secret key without a plan: it signs cookies, so a new key signs every user out. Public clients have no secret by design, so do not invent one. |
| 4 | **Backups of the PostgreSQL volume** | The database holds everything. Back up with PostgreSQL tools (`pg_dump`) and keep the copy elsewhere; also keep the `media` volume if you upload icons. **Test a restore.** |
| 5 | **MFA flow** | Add an **Authenticator Validation stage** to the authentication flow. Its default for users without an authenticator is to let them in with a password alone; set **Not configured action** to force enrollment. Prefer WebAuthn and set user verification to *Required*. |
| 6 | **Rate limiting** | Use a **Reputation policy** (score failed logins per user name and per address) with a CAPTCHA stage or a deny binding, and also limit requests on the reverse proxy. Keep the default exponential back-off of code-based second factors. Add notification rules for `login_failed`. |
| 7 | **Upgrade policy** | Pin the tag. Read the release notes of the target version. Back up first. Upgrade one major release at a time (do not skip). authentik does not support downgrades. Then `docker compose pull` and `docker compose up -d`. Upgrade any outposts together with the server. |
| 8 | **Least privilege in apps** | Strict redirect URIs; implicit and password grants off; short access tokens; scope and role checks in the backend (a scope is what the app may do, a role is what the user may do). |
| 9 | **Account hygiene** | Keep **Pretend user exists** on, disable **Show matched user**, bind policies to enrollment and recovery flows or delete them if unused, configure e-mail so administrators hear about alerts. |

A backup example for this lesson's stack. It dumps inside the database container and copies the file out (this avoids PowerShell 5.1 writing a redirected file as UTF-16, which would corrupt a binary dump). Not run:

```text
docker compose -p code101-authentik exec postgresql pg_dump -U authentik -d authentik -Fc -f /tmp/authentik.dump
docker compose -p code101-authentik cp postgresql:/tmp/authentik.dump ./authentik.dump
```
To restore into an empty database, stop `server` and `worker` first (`docker compose -p code101-authentik stop server worker`), run `pg_restore` with the same user and database from the file, and start them again. Practice this on a throwaway project before you need it.

### Step 17. Clean up
Authentik is a **temporary** lab. If you did Step 15 with a backend container, first stop that backend from its own project folder (`docker compose down -v --remove-orphans`), otherwise Docker cannot remove the Authentik network while the API container is attached to it (typical message: `network ... has active endpoints`), and undo your edits of `docker-compose.override.yml`. Then, from `lesson01`, remove the containers, the network **and the volumes** of this project (`-v` deletes the database: all your users and settings are gone):

**Commands — folder: `lesson01`**
```text
docker compose -p code101-authentik down -v --remove-orphans
```
Check that nothing is left (each command should list only the header line):

```text
docker ps -a --filter "label=com.docker.compose.project=code101-authentik"
docker volume ls --filter "label=com.docker.compose.project=code101-authentik"
```
Delete the files you created if you do not want to keep them: Windows `Remove-Item .env, official-compose.yml`, macOS and Linux `rm .env official-compose.yml`. The images stay on disk as a cache. To free the space (only if no other lesson needs `postgres:16-alpine`): `docker image rm ghcr.io/goauthentik/server:2026.8.7 postgres:16-alpine` (if Docker says the second image is in use or unknown, ignore it). **Do not use a global prune** to clean up one lesson.

## Run it
The whole lab again in a few commands, once you have the files (folder `lesson01`; Windows PowerShell and macOS/Linux are identical unless noted):

```text
docker compose -p code101-authentik config -q
docker compose -p code101-authentik up -d
docker compose -p code101-authentik ps --format "table {{.Service}}\t{{.Status}}"
```
Windows: `(Invoke-WebRequest -UseBasicParsing http://localhost:9000/-/health/ready/).StatusCode`; macOS and Linux: `curl -s -o /dev/null -w "%{http_code}\n" http://localhost:9000/-/health/ready/`. Expected output: `200`. Then, after the configuration of Steps 7 to 12, run `check-authentik.ps1` or `check-authentik.sh`. Expected output:
```text
Discovery URL: http://localhost:9000/application/o/tasks-teams/.well-known/openid-configuration
issuer:   http://localhost:9000/application/o/tasks-teams/
jwks_uri: http://localhost:9000/application/o/tasks-teams/jwks/
```
Last, clean up with `docker compose -p code101-authentik down -v --remove-orphans`.

## How it works
- **Three containers, one purpose.** The *server* answers browsers and apps, the *worker* does background jobs, and *PostgreSQL* keeps every user, group, flow and setting. Compose starts the server and worker only after the database healthcheck passes.
- **The sign-in is a flow.** Authentik runs a chain of stages for every sign-in. When an app asks for a token, authentik runs the authentication flow if you are not signed in, then the provider's authorization flow, then redirects to the app with a one-time code.
- **A public client proves itself with PKCE.** The app sends a hash of a secret in the first step and the secret in the last. The token endpoint accepts the code only if the hash of the secret matches. This is why `tasks-clients` needs no client secret.
- **Tokens are signed JWTs.** Authentik signs them with the private key of the **Signing key**, an RSA certificate. Backends download the public key from the JWKS address once, cache it, and verify each token locally: signature, `iss`, `aud`, `exp`, then scope and role.
- **Claims come from scope mappings.** The `roles` mapping reads the user's groups and returns the claims. The client must request the scope and the provider must list the mapping, otherwise the claims are absent.
- **A misconception to drop.** "The identity provider checks every request." It does not: it signs a token once, and every API verifies the signature itself. That is why a short access token lifetime matters: a stolen token works until it expires, and our backends never ask authentik "is this still allowed?".
- **Where this reappears.** The Keycloak version of this chapter is [03. Identity with Keycloak](../../../../capstones/platform/tutorials/phase-3-identity/03-keycloak-identity.md) of the platform capstone; the reasoning for PKCE is in primer 04 of the same capstone.

New terms: **identity provider (IdP)**, **flow**, **stage**, **policy**, **binding**, **provider**, **application**, **slug**, **scope mapping**, **claim**, **public client**, **PKCE**, **issuer**, **discovery document**, **JWKS**, **named volume**, **healthcheck**, **loopback address**. They are in `GLOSSARY.md`.

## Try it
Three rungs, all written artifacts. Copy the folder `exercise\starter` (macOS and Linux `exercise/starter`) to a new folder named `try01` next to `lesson01`, so the paths stay the same.

**Rung 1 (guided): make the script check, not only print.** Open the starter script for your system and finish the two `TODO` blocks. The script must fail loudly (exit code 1) when the issuer is not the one you expect, and when the JWKS contains no RSA key. Goal: your output ends with two `OK` lines, and when you run it with a wrong slug (`.\check-authentik.ps1 -Slug nope` or `bash check-authentik.sh http://localhost:9000 nope`) it stops with an error and a non-zero exit code. Expected output of the finished script:
```text
Discovery URL: http://localhost:9000/application/o/tasks-teams/.well-known/openid-configuration
issuer:   http://localhost:9000/application/o/tasks-teams/
jwks_uri: http://localhost:9000/application/o/tasks-teams/jwks/
OK issuer matches
OK jwks has at least one RSA key
```
**File: `exercise/starter/check-authentik.ps1`**
```powershell
# Exercise rung 1: finish the two checks marked TODO.
# Run: powershell -ExecutionPolicy Bypass -File .\check-authentik.ps1
param(
    [string]$BaseUrl = "http://localhost:9000",
    [string]$Slug = "tasks-teams"
)

$ErrorActionPreference = "Stop"

$discoveryUrl = "$BaseUrl/application/o/$Slug/.well-known/openid-configuration"
Write-Host "Discovery URL: $discoveryUrl"

$doc = Invoke-RestMethod -Uri $discoveryUrl -TimeoutSec 10

Write-Host "issuer:   $($doc.issuer)"
Write-Host "jwks_uri: $($doc.jwks_uri)"

# TODO 1: build the issuer you expect: "$BaseUrl/application/o/$Slug/" (with the trailing slash).
# If $doc.issuer is different, write "FAIL issuer" and stop with: exit 1
# Otherwise write "OK issuer matches".

# TODO 2: download $doc.jwks_uri with Invoke-RestMethod. The result has a list called keys.
# If no key has kty equal to "RSA", write "FAIL no RSA key" and stop with: exit 1
# Otherwise write "OK jwks has at least one RSA key".
```
**File: `exercise/starter/check-authentik.sh`**
```bash
#!/usr/bin/env bash
# Exercise rung 1: finish the two checks marked TODO.
# Run: bash check-authentik.sh   (optional arguments: base URL, application slug)
set -euo pipefail

BASE_URL="${1:-http://localhost:9000}"
SLUG="${2:-tasks-teams}"

DISCOVERY_URL="$BASE_URL/application/o/$SLUG/.well-known/openid-configuration"
echo "Discovery URL: $DISCOVERY_URL"

DOC="$(curl -fsS --max-time 10 "$DISCOVERY_URL")"

ISSUER="$(printf '%s' "$DOC" | sed -n 's/.*"issuer" *: *"\([^"]*\)".*/\1/p')"
JWKS_URI="$(printf '%s' "$DOC" | sed -n 's/.*"jwks_uri" *: *"\([^"]*\)".*/\1/p')"
echo "issuer:   $ISSUER"
echo "jwks_uri: $JWKS_URI"

# TODO 1: build the issuer you expect: "$BASE_URL/application/o/$SLUG/" (with the trailing slash).
# If $ISSUER is different, print "FAIL issuer" and stop with: exit 1
# Otherwise print "OK issuer matches".

# TODO 2: download $JWKS_URI with curl. The JSON has a list called keys.
# If the text "kty":"RSA" is missing, print "FAIL no RSA key" and stop with: exit 1
# Otherwise print "OK jwks has at least one RSA key".
```
**Rung 2 (change): your own hardening checklist.** Fill the last two columns of the starter checklist for a small team (about ten people, one server) that wants to run Authentik for real. Goal: every row has a status (`done`, `planned` or `not needed`) and **one concrete sentence**; "be careful" does not count. No code to run.

**File: `exercise/starter/hardening-checklist.md`**
```markdown
# Hardening checklist: my own Authentik instance

Exercise rung 2. Copy this file, then fill the last two columns for a small team that wants to run Authentik for real.
Status is one of: done, planned, not needed. Write one concrete sentence in the last column. "Be careful" is not concrete.

| Item | Status | What exactly I do or why not |
|---|---|---|
| Replace the akadmin account with named admin accounts | TODO | TODO |
| HTTPS in front of authentik | TODO | TODO |
| Secrets (PG_PASS, AUTHENTIK_SECRET_KEY) stay out of Git | TODO | TODO |
| Backup of the PostgreSQL data and a restore test | TODO | TODO |
| Second factor (MFA) for administrators | TODO | TODO |
| Brute-force and rate limiting | TODO | TODO |
| Upgrade policy (pinned tag, release notes, backup first) | TODO | TODO |
| Access token lifetime | TODO | TODO |
```
**Rung 3 (stretch, no single answer): one provider or several?** The lesson built **one** provider and one client ID for all clients. Write the decision note: when would you split it into one provider per kind of client? Goal: a note with context, decision and one benefit and one cost.

**File: `exercise/starter/decision.md`**
```markdown
# Decision: one provider for all Tasks and Teams clients, or one per client?

Exercise rung 3 (stretch). There is no single right answer. Write short, concrete sentences.

## Context
TODO (two sentences): what do the Angular, React, mobile and desktop clients have in common, and which single audience value does a backend accept?

## Options
1. One provider and one client ID for all clients (what this lesson built).
2. One provider per kind of client (web, mobile, desktop), each with its own client ID.

## Decision
TODO (three sentences): choose one option and say why.

## Consequences
TODO: name one benefit and one cost of your choice.
```
<details><summary>Solution, rung 1 (PowerShell)</summary>

**File: `exercise/solution/check-authentik.ps1`**
```powershell
# Exercise rung 1: solution. Run: powershell -ExecutionPolicy Bypass -File .\check-authentik.ps1
param(
    [string]$BaseUrl = "http://localhost:9000",
    [string]$Slug = "tasks-teams"
)

$ErrorActionPreference = "Stop"

$discoveryUrl = "$BaseUrl/application/o/$Slug/.well-known/openid-configuration"
Write-Host "Discovery URL: $discoveryUrl"

$doc = Invoke-RestMethod -Uri $discoveryUrl -TimeoutSec 10

Write-Host "issuer:   $($doc.issuer)"
Write-Host "jwks_uri: $($doc.jwks_uri)"

$expectedIssuer = "$BaseUrl/application/o/$Slug/"
if ($doc.issuer -ne $expectedIssuer) {
    Write-Host "FAIL issuer (expected $expectedIssuer)"
    exit 1
}
Write-Host "OK issuer matches"

$jwks = Invoke-RestMethod -Uri $doc.jwks_uri -TimeoutSec 10
$rsaKeys = @($jwks.keys | Where-Object { $_.kty -eq "RSA" })
if ($rsaKeys.Count -eq 0) {
    Write-Host "FAIL no RSA key"
    exit 1
}
Write-Host "OK jwks has at least one RSA key"
```
With a wrong slug the first download fails (the application does not exist, so the server answers an error status) and `$ErrorActionPreference = "Stop"` ends the script with a non-zero exit code before any check runs.
</details>

<details><summary>Solution, rung 1 (bash)</summary>

**File: `exercise/solution/check-authentik.sh`**
```bash
#!/usr/bin/env bash
# Exercise rung 1: solution. Run: bash check-authentik.sh   (optional arguments: base URL, application slug)
set -euo pipefail

BASE_URL="${1:-http://localhost:9000}"
SLUG="${2:-tasks-teams}"

DISCOVERY_URL="$BASE_URL/application/o/$SLUG/.well-known/openid-configuration"
echo "Discovery URL: $DISCOVERY_URL"

DOC="$(curl -fsS --max-time 10 "$DISCOVERY_URL")"

ISSUER="$(printf '%s' "$DOC" | sed -n 's/.*"issuer" *: *"\([^"]*\)".*/\1/p')"
JWKS_URI="$(printf '%s' "$DOC" | sed -n 's/.*"jwks_uri" *: *"\([^"]*\)".*/\1/p')"
echo "issuer:   $ISSUER"
echo "jwks_uri: $JWKS_URI"

EXPECTED_ISSUER="$BASE_URL/application/o/$SLUG/"
if [ "$ISSUER" != "$EXPECTED_ISSUER" ]; then
    echo "FAIL issuer (expected $EXPECTED_ISSUER)"
    exit 1
fi
echo "OK issuer matches"

JWKS="$(curl -fsS --max-time 10 "$JWKS_URI")"
if ! printf '%s' "$JWKS" | grep -q '"kty" *: *"RSA"'; then
    echo "FAIL no RSA key"
    exit 1
fi
echo "OK jwks has at least one RSA key"
```
The issuer check compares **text**, so a missing trailing slash fails it. The key check searches the JWKS text for `"kty":"RSA"`.
</details>

<details><summary>Solution, rung 2 (one possible answer)</summary>

**File: `exercise/solution/hardening-checklist.md`**
```markdown
# Hardening checklist: my own Authentik instance

Exercise rung 2: one possible answer for a small team of ten with one server. Yours may differ.

| Item | Status | What exactly I do or why not |
|---|---|---|
| Replace the akadmin account with named admin accounts | planned | Create one named admin per person in a group with superuser rights, then deactivate akadmin. |
| HTTPS in front of authentik | planned | A reverse proxy with a real certificate on port 443; authentik is published only to the proxy. |
| Secrets (PG_PASS, AUTHENTIK_SECRET_KEY) stay out of Git | done | Only .env.example is committed; the real .env lives on the server and in the team password manager. |
| Backup of the PostgreSQL data and a restore test | planned | A nightly pg_dump copied to another machine, and a restore into a throwaway project every month. |
| Second factor (MFA) for administrators | planned | Add an authenticator validation stage that forces every administrator to set up WebAuthn. |
| Brute-force and rate limiting | planned | A reputation policy with a CAPTCHA stage on the login flow, plus a request limit on the proxy. |
| Upgrade policy (pinned tag, release notes, backup first) | done | The tag stays pinned in .env; we upgrade one release at a time after reading the notes and taking a backup. |
| Access token lifetime | done | minutes=5 on the provider, because backends cannot revoke a token before it expires. |
```
</details>

<details><summary>Solution, rung 3 (one possible answer)</summary>

**File: `exercise/solution/decision.md`**
```markdown
# Decision: one provider for all Tasks and Teams clients, or one per client?

Exercise rung 3 (stretch): one possible answer. Another answer with good reasons is just as valid.

## Context
All clients sign in the same people with the same scopes and roles, and the backends accept exactly one audience value (`TOKEN_AUDIENCE`). Authentik puts the client ID of the provider into `aud`, so every extra client ID is another audience a backend would have to learn.

## Options
1. One provider and one client ID for all clients (what this lesson built).
2. One provider per kind of client (web, mobile, desktop), each with its own client ID.

## Decision
Keep one provider while the clients are equally trusted and the backends accept one audience. Redirect URIs already separate the clients from each other, and all of them are public clients without a secret. Split the provider when one kind of client needs different token lifetimes or a different set of scopes.

## Consequences
Benefit: one place to change scopes and lifetimes, and no backend code change. Cost: a web client and a desktop client cannot have different token lifetimes, and one too-wide redirect URI entry weakens every client.
```
</details>

## Check yourself
1. Why does the provider `tasks-clients` have **no client secret**, and what protects the authorization code instead? <details><summary>Answer</summary>The clients (browser, phone, desktop) cannot keep a secret, so the provider is a **public** client. PKCE with S256 protects the code: the app sends a hash first and the secret `code_verifier` last.</details>
2. **Predict:** a user is in the group `tasks-members` and requests the scopes `openid tasks:read`. Which claims from this lesson are in the token? <details><summary>Answer</summary>`scope` contains `tasks:read`, but **no `roles` claim**: the `roles` scope was not requested, so its mapping did not run. The client must request `roles` as well.</details>
3. Your backend answers 401 and its log says the issuer is invalid. The token's `iss` is `http://localhost:9000/application/o/tasks-teams/`. Which two mistakes in the backend setting are likely? <details><summary>Answer</summary>The trailing slash is missing, or the host says `127.0.0.1` instead of `localhost` (or a wrong slug or port). The comparison is character for character.</details>
4. Which three settings of a Tasks and Teams backend change when Keycloak is replaced by Authentik, and why does the role code not change? <details><summary>Answer</summary>The issuer, the JWKS address and the audience (`tasks-clients`). The role code stays because the `roles` scope mapping also emits `realm_access.roles`, the shape the backends already read.</details>
5. Name three items of the hardening checklist and one thing you must **not** do with `AUTHENTIK_SECRET_KEY`. <details><summary>Answer</summary>For example: replace `akadmin`, HTTPS behind a reverse proxy, backups with a tested restore, MFA, rate limiting, pinned upgrades. Do not commit it to Git, and do not change it casually: a new key signs every user out.</details>

## Common mistakes
Messages marked *typical* are from the official docs or the usual tool output and were **not captured** on this lesson's own run.

| Symptom or message | Cause | Fix |
|---|---|---|
| `required variable PG_PASS is missing a value: database password required` (typical) | `.env` is missing or has no secret line | Do Step 5 in the folder that holds `docker-compose.yml`; check with the key-listing command |
| `Bind for 127.0.0.1:9000 failed: port is already allocated` (typical) | Another program uses port 9000 | Set `COMPOSE_PORT_HTTP=9100` in `.env`, run `docker compose -p code101-authentik up -d` again, and use 9100 in every address |
| The initial-setup page says `Not Found` | The address has no slash at the end, or the server is still starting | Use `http://localhost:9000/if/flow/initial-setup/` with the final `/`; wait for the readiness check; restart the containers |
| The page does not load in the first minutes, or `docker compose ps` shows `health: starting` | First start: image download and database migrations | Wait; read `docker compose -p code101-authentik logs --tail 50 server` |
| A browser page about a redirect URI error (typical wording: the request fails due to a missing, invalid or mismatching redirection URI) | The `redirect_uri` of the request is not in the provider's list, or a Strict entry differs by one character | Compare the address character by character with Step 11; use `localhost`, not `127.0.0.1`, for the web clients |
| The token endpoint answers `invalid_grant` (typical OAuth 2 error name) | The code is older than a minute or was used once, or `code_verifier` or `redirect_uri` differ from the first request | Start again at Step 14, part 1, and paste the code quickly |
| The token endpoint answers `invalid_client` (typical) | The `client_id` is not `tasks-clients` | Check the **Client ID** of the provider |
| No `roles` in the token | The client did not request the `roles` scope, or the scope is not selected on the provider, or **Include claims in id_token** is off, or the user is in no `tasks-` group | Check each of the four; request `roles` in the authorize address |
| The backend refuses the token: wrong algorithm (HS256) | No **Signing key** on the provider | Choose `authentik Self-signed Certificate` in the provider |
| The backend answers 401 and logs an invalid issuer or audience | Issuer without the trailing slash or with `127.0.0.1`; `TOKEN_AUDIENCE` still `tasks-api` | Copy `issuer` from the discovery document; set the audience to `tasks-clients` |
| The backend in a container answers 401 and logs that it cannot fetch the signing keys | The container is not on the Authentik network, or `JWKS_URL` still says `127.0.0.1` | Redo Step 15 part A2: the `authentik` network entries and `http://server:9000/...` in the key address; Authentik must be running before `docker compose up` of the backend |
| The Angular client shows no redirect to Authentik and the browser console reports an invalid discovery document | `strictDiscoveryDocumentValidation` is still `true` | Step 15 part C: set it to `false` in `src/app/auth/auth.config.ts` |
| `File ... cannot be loaded because running scripts is disabled on this system` (typical PowerShell message) | The Windows execution policy blocks `.ps1` files | Run `powershell -ExecutionPolicy Bypass -File .\check-authentik.ps1`; this changes nothing permanently |
| In PowerShell `curl` prints a security warning or odd output | In Windows PowerShell 5.1 `curl` is an alias | Type `curl.exe` |
| `failed to connect to the docker API` or `Cannot connect to the Docker daemon` (typical) | Docker Desktop is not running | Start Docker Desktop and wait until `docker info` shows a Server section |

## Best practice
Pin the version tag of the identity provider, read the release notes of the target version, take a database backup first, and upgrade one major release at a time: authentik does not support downgrading. Source: Upgrade authentik https://docs.goauthentik.io/install-config/upgrade/

## Going further
- Official: [Docker Compose installation](https://docs.goauthentik.io/install-config/install/docker-compose/), [First steps](https://docs.goauthentik.io/install-config/first-steps/), [OAuth 2.0 provider](https://docs.goauthentik.io/add-secure-apps/providers/oauth2/), [Provider property mappings](https://docs.goauthentik.io/add-secure-apps/providers/property-mappings/), [Property mapping expressions](https://docs.goauthentik.io/add-secure-apps/providers/property-mappings/expression/), [Hardening authentik](https://docs.goauthentik.io/security/security-hardening/), [Upgrade authentik](https://docs.goauthentik.io/install-config/upgrade/), [Backup and restore](https://docs.goauthentik.io/sys-mgmt/ops/backup-restore/), [Monitoring](https://docs.goauthentik.io/sys-mgmt/ops/monitoring/).
- Standards: [RFC 6749 OAuth 2.0](https://www.rfc-editor.org/rfc/rfc6749), [RFC 7636 PKCE](https://www.rfc-editor.org/rfc/rfc7636), [RFC 8252 OAuth 2.0 for Native Apps](https://www.rfc-editor.org/rfc/rfc8252), [OpenID Connect Core 1.0](https://openid.net/specs/openid-connect-core-1_0.html), [OpenID Connect Discovery 1.0](https://openid.net/specs/openid-connect-discovery-1_0.html).
- In this repository: the Keycloak chapter [03. Identity with Keycloak](../../../../capstones/platform/tutorials/phase-3-identity/03-keycloak-identity.md) and the Authentik appendices of the four backend capstones (`capstones/backend-*`).
- Next experiments: add an Authenticator Validation stage (MFA) to the authentication flow; export your setup as a blueprint ([guide 03](../../guide/03-blueprints.md)); put the stack behind a reverse proxy with a real certificate ([guide 02](../../guide/02-https-and-proxy.md)).

## Summary
- You compared Authentik and Keycloak honestly, installed Authentik 2026.8.7 with a read-and-pinned Docker Compose file and explained every key.
- You created groups, users, four scope mappings, an application and a **public OAuth2/OpenID provider with PKCE and no client secret**, and turned group membership into a `roles` claim.
- You fetched the discovery document and the JWKS, read the issuer with a script, and named the three backend settings (issuer, JWKS address, audience) that change.
- You worked through a hardening checklist (admin account, HTTPS, secrets, backups, MFA, rate limiting, upgrades) and removed every container, network and volume.

## Next lesson
None: this track has one lesson. Continue with the capstone chapter [03. Identity with Keycloak](../../../../capstones/platform/tutorials/phase-3-identity/03-keycloak-identity.md) to compare, or point one of the four backends at your Authentik instance with Step 15 and check it with the `/v1/me` call of Part B. For your own project instead of Tasks and Teams, read the [Authentik guide](../../GUIDE.md).

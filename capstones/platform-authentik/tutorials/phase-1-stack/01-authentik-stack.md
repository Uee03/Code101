---
track: capstone
level: 201
phase: 1
phase_name: stack
lesson: 01
title: "The Authentik stack with Compose"
time: 60 min
prerequisites: [docker-101, capstone-platform-03]
versions: { authentik: "2026.8.7", postgres_image: "16-alpine", docker: "Docker Engine or Desktop with Compose v2", python: "3.10+" }
verified: not yet run
source: capstones/platform-authentik/source/phase-1-stack/01-authentik-stack/
assets: []
---

# 01. The Authentik stack with Compose

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
By the end of this lesson you will be able to:
- start Authentik (server, worker and its own PostgreSQL) from a pinned Compose file and explain every key of the file;
- generate the secrets of a local stack into a git-ignored `.env` with a script, and say why `.env.example` holds none;
- predict which host ports the stack publishes, then check it with `docker compose config`;
- create the first administrator in the browser and check the stack with a standard-library script.

## Recap
1. Why does the platform Compose file publish Keycloak as `127.0.0.1:8180:8080` and not as `8180:8080`? <details><summary>Answer</summary>The host IP `127.0.0.1` keeps the port on your own machine. Without it Docker publishes on every network interface and other computers could reach the login page.</details>
2. What is a bearer token and which three things does a backend check before it trusts one? <details><summary>Answer</summary>A credential sent in the `Authorization: Bearer ...` header. The backend checks the signature (with the public keys of the identity provider), the issuer `iss` and the audience `aud`, plus the expiry `exp`; then scope and role.</details>
3. In the Authentik 101 lesson, which address must you always use in the browser, and why? <details><summary>Answer</summary>`http://localhost:9000`. Authentik builds the issuer from the address of the request; with `127.0.0.1` the issuer would say `127.0.0.1` and no backend configured for `localhost` would accept the tokens.</details>

## Why it matters
Imagine a building that already has a reception desk (Keycloak) and you are asked to try a second desk (Authentik) for the same visitors and the same doors. You do not rebuild the doors: you set up the desk, give it the same guest list and badge format, and tell each door which desk to trust. This chapter sets up the desk itself. The next chapters give it the guest list (chapter 02) and point the doors, that is the backends and the apps, at it (chapters 03 to 05).

## What you will build
A throwaway Authentik instance on `http://localhost:9000`: three containers (`postgresql`, `server`, `worker`) from one Compose file, a `.env` with random secrets made by a script, the first administrator `akadmin`, and a script that asks whether the server is live and ready. Nothing yet knows about Tasks and Teams; that starts in chapter 02.

## Before you start
- Docker Desktop (Windows or macOS) or Docker Engine (Linux) running; `docker info` shows a Server section and `docker compose version` works (Compose v2). Authentik needs about 2 CPU cores and 2 GB of RAM (from its install page).
- Python 3.10 or newer for the scripts (standard library only). Open a **new** terminal after installing anything.
- Recommended, not required: the platform capstone up to chapter 03 (Keycloak) and the [Authentik 101 lesson](../../../../tutorials/authentik/101-zero-to-hero/phase-1-identity-with-authentik/01-authentik-zero-to-hero.md); the general reference is the [Authentik guide](../../../../tutorials/authentik/GUIDE.md). Every term is explained again here.
- **Ports.** Host port **9000** must be free. It does not clash with Keycloak (8180), the backends (8000), the platform Postgres (5432), the Docker 101 labs (8080, 8081) or the dev servers (4200, 5173). Keycloak and Authentik may run at the same time; they must never be bound to the same port. The Authentik 101 lesson also uses 9000: stop its project (`docker compose -p code101-authentik down`) first.
- Time: about **60 minutes** (the first start downloads several hundred megabytes and prepares the database).
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `capstones/platform-authentik/source/phase-1-stack/01-authentik-stack/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`). The packaged zip is `platform-authentik-phase-1-stack.zip` in the repository folder `packs/`.
- Version: the official `compose.yml` of the Authentik docs was read on **2026-12-01** and pointed to authentik **2026.8.7**. This chapter pins that version so that every click matches (the same pin as the 101 lesson). Labels in the admin interface can differ a little in other versions.
- All names and passwords in this capstone are practice values. Never reuse them.

## Steps

### Step 1. Make a working folder
Open a terminal (Windows: Start, type PowerShell, open **Windows PowerShell**; macOS: **Terminal**; Linux: your terminal). Do not type the prompt (`PS ...>` or `$`).

**Commands. Folder: any folder you like to keep projects in**

Windows PowerShell:
```powershell
mkdir platform-authentik-lab
cd platform-authentik-lab
mkdir scripts
```
macOS and Linux:
```bash
mkdir -p platform-authentik-lab/scripts
cd platform-authentik-lab
```
You are now in `platform-authentik-lab`. If a later command says a file is not found, check the text in front of the `>` or `$` and go back with `cd platform-authentik-lab`. Create the files below with your editor (the working folder holds `docker-compose.yml`, `.env.example`, `.gitignore` and the folder `scripts`). Save every file (a dot on the editor tab means "not saved").

### Step 2. Create `docker-compose.yml`
Read the whole file first, then the table. It is the official Authentik file with a few deliberate differences.

**File: `docker-compose.yml`**
```yaml
services:
  postgresql:
    image: docker.io/library/postgres:16-alpine
    restart: unless-stopped
    environment:
      POSTGRES_DB: ${PG_DB:-authentik}
      POSTGRES_USER: ${PG_USER:-authentik}
      POSTGRES_PASSWORD: ${PG_PASS:?run scripts/make_env.py first}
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
    environment:
      AUTHENTIK_POSTGRESQL__HOST: postgresql
      AUTHENTIK_POSTGRESQL__NAME: ${PG_DB:-authentik}
      AUTHENTIK_POSTGRESQL__USER: ${PG_USER:-authentik}
      AUTHENTIK_POSTGRESQL__PASSWORD: ${PG_PASS:?run scripts/make_env.py first}
      AUTHENTIK_SECRET_KEY: ${AUTHENTIK_SECRET_KEY:?run scripts/make_env.py first}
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
    environment:
      AUTHENTIK_POSTGRESQL__HOST: postgresql
      AUTHENTIK_POSTGRESQL__NAME: ${PG_DB:-authentik}
      AUTHENTIK_POSTGRESQL__USER: ${PG_USER:-authentik}
      AUTHENTIK_POSTGRESQL__PASSWORD: ${PG_PASS:?run scripts/make_env.py first}
      AUTHENTIK_SECRET_KEY: ${AUTHENTIK_SECRET_KEY:?run scripts/make_env.py first}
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
How it works, key by key:

| Part | Meaning and what happens if you change it |
|------|-------------------------------------------|
| `services:` `postgresql`, `server`, `worker` | The three containers. `postgresql` is **Authentik's own** database, separate from the Tasks and Teams database of the platform capstone. `server` answers browsers and API calls; `worker` runs background jobs and, from chapter 02, applies the blueprint |
| `image: docker.io/library/postgres:16-alpine` | PostgreSQL 16 on Alpine Linux, as in the official file. Changing the major version of an existing volume breaks it (PostgreSQL needs an upgrade procedure) |
| `${PG_DB:-authentik}` | Compose substitution: the value of `PG_DB` from `.env`, or `authentik` when it is not set |
| `${PG_PASS:?run scripts/make_env.py first}` | The value of `PG_PASS`, **or stop** with that message. This is how a missing secret becomes a clear error instead of a database with an empty password |
| `healthcheck` of `postgresql` | `pg_isready` every 5 seconds. `$${...}` is Compose's way to write a literal `$` so that the container's shell, not Compose, reads `POSTGRES_DB` |
| `volumes: database:/var/lib/postgresql/data` | A named volume: the data survives `docker compose stop` and restarts, and is deleted by `down -v` |
| `image: ${AUTHENTIK_IMAGE:-ghcr.io/goauthentik/server}:${AUTHENTIK_TAG:-2026.8.7}` | The Authentik image, **pinned** to the version read from the official file. Never use `latest` for something that signs tokens |
| `command: server` / `command: worker` | The same image runs in two roles |
| `AUTHENTIK_POSTGRESQL__HOST: postgresql` | The double underscore is Authentik's way to write a nested setting (`postgresql.host`). `postgresql` is the service name, which Compose turns into a host name on the private network |
| `AUTHENTIK_SECRET_KEY` | The key Authentik uses to sign cookies and to protect secrets in the database. Losing it makes stored secrets unreadable; never change it on a running instance |
| `ports: "127.0.0.1:${COMPOSE_PORT_HTTP:-9000}:9000"` | Host side `127.0.0.1:9000`, container side `9000`. **Only your own computer can reach it.** The official file also publishes 9443 (HTTPS) on all interfaces; this file does not |
| `shm_size: 512mb` | Shared memory for the container, as in the official file |
| `volumes: media:/data` | Uploaded icons and files; the server and the worker share it |
| `depends_on: ... service_healthy` | Start the server and worker only after PostgreSQL reports healthy |
| `restart: unless-stopped` | Come back after a reboot, but not after you stopped it yourself |

Differences from the official file, on purpose: the file name; the port is bound to loopback and 9443 is not published; named volumes instead of `./data` folders; **no Docker socket** and **no `user: root`** on the worker (they are only needed for automatically managed outposts, which this capstone does not use; mounting the socket gives a container control over Docker); the secrets are not read through `env_file`, so the database container does not receive the Authentik secret key.

### Step 3. Create `.env.example` and `.gitignore`
`.env.example` is the template you may commit. It holds **no secret**: the script of the next step adds those to a separate file `.env`.

**File: `.env.example`**
```text
# Disposable local practice only. Never commit a real .env file.
# scripts/make_env.py copies this file to .env and appends the generated secrets.
# Pinned teaching version, read from https://docs.goauthentik.io/compose.yml on 2026-12-01 (same as the Authentik 101 lesson).
AUTHENTIK_TAG=2026.8.7
# Host port of the web interface (inside the container Authentik always listens on 9000). Keycloak uses 8180.
COMPOSE_PORT_HTTP=9000
# Database name and user inside Authentik's own database container (it publishes no port).
PG_DB=authentik
PG_USER=authentik
```
Compose reads a file called `.env` in the project folder automatically for the `${...}` substitutions above. A line that starts with `#` is a comment.

**File: `.gitignore`**
```text
.env
__pycache__/
*.pyc
```
This keeps the generated `.env` out of Git. Check it in any project: `git status` must never list `.env`.

### Step 4. Create `scripts/make_env.py` and run it
Compose needs four secrets: the database password, the Authentik secret key and (from chapter 02 on) two "app passwords" for a smoke script. The script makes them with Python's `secrets` module, which draws from the operating system's secure random source.

**File: `scripts/make_env.py`**
```python
#!/usr/bin/env python3
"""Create or update .env from .env.example and generate the secrets. Standard library only.

  python scripts/make_env.py            first run: write .env; later runs: add only the missing settings
  python scripts/make_env.py --force    start over: replace .env and generate new secrets

New secrets would not match an existing database volume, so --force is only for a fresh start
(docker compose -p platform-authentik down -v first).
"""
import argparse
import secrets
import sys
from pathlib import Path

SECRETS = {
    "PG_PASS": 36,
    "AUTHENTIK_SECRET_KEY": 60,
    "SMOKE_ALICE_APP_PASSWORD": 32,
    "SMOKE_BOB_APP_PASSWORD": 32,
}


def setting_key(line):
    """Return KEY of a KEY=VALUE line, or None for comments and blank lines."""
    line = line.strip()
    if not line or line.startswith("#") or "=" not in line:
        return None
    return line.partition("=")[0].strip()


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--force", action="store_true", help="replace .env and generate new secrets")
    args = parser.parse_args()
    root = Path(__file__).resolve().parent.parent
    example, target = root / ".env.example", root / ".env"
    example_lines = example.read_text(encoding="utf-8").splitlines()
    if target.exists() and not args.force:
        old_lines = target.read_text(encoding="utf-8").splitlines()
        have = {setting_key(line) for line in old_lines}
        new_lines = [line for line in example_lines if setting_key(line) and setting_key(line) not in have]
        new_lines += [f"{name}={secrets.token_urlsafe(size)}" for name, size in SECRETS.items() if name not in have]
        lines = old_lines + new_lines
        print(f"kept {target.name}, added {len(new_lines)} missing setting(s)")
    else:
        generated = [f"{name}={secrets.token_urlsafe(size)}" for name, size in SECRETS.items()]
        lines = example_lines + ["", "# Generated by scripts/make_env.py for this machine only."] + generated
        print(f"wrote {target.name} with {len(SECRETS)} generated secrets")
    with open(target, "w", encoding="utf-8", newline="\n") as handle:
        handle.write("\n".join(lines) + "\n")
    return 0


if __name__ == "__main__":
    sys.exit(main())
```
How it works:

| Part | Meaning |
|------|---------|
| `SECRETS` | Name and size in bytes of each random secret. `secrets.token_urlsafe(36)` makes 48 URL-safe characters (letters, digits, `-`, `_`), which need no quoting in `.env`. PostgreSQL accepts passwords up to 99 characters, so 48 is fine |
| `setting_key(line)` | Returns the name left of `=`, or `None` for comments and blank lines |
| first run | `.env` does not exist: copy the example lines, add a comment and the generated secrets |
| later runs | `.env` exists: keep every existing line and add only settings that are missing. **Existing secrets are never replaced**, because a new `PG_PASS` would no longer fit the database volume that was created with the old one. Chapter 02 uses this to add new settings |
| `--force` | Start over, only after `docker compose ... down -v` |
| `newline="\n"` | Write Unix line ends on every system, which Compose reads without trouble |

**Commands. Folder: `platform-authentik-lab`**

Windows PowerShell:
```powershell
python scripts/make_env.py
```
macOS and Linux:
```bash
python3 scripts/make_env.py
```
Expected output:
```text
wrote .env with 4 generated secrets
```
Open `.env`: the first lines are the example, the last five are a comment and four `NAME=random` lines. **Never paste these values anywhere** (no chat, no ticket, no commit).

### Step 5. Predict, then validate the Compose file
**Predict.** Before you run anything: how many host ports will this stack publish, on which address, and which service publishes it? Write down your answer.

Let Compose read your files without starting anything (`-p platform-authentik` names the **project**, so containers are called `platform-authentik-server-1` and one command removes them all later):

**Commands. Folder: `platform-authentik-lab`**
```text
docker compose -p platform-authentik config -q
```
Expected result: no output (`-q` means quiet; the exit code is 0). If a variable is missing you see a message like the one in Common mistakes. Now show the part that answers your prediction.

Windows PowerShell:
```powershell
docker compose -p platform-authentik config | Select-String "published", "host_ip"
```
macOS and Linux:
```bash
docker compose -p platform-authentik config | grep -E "published|host_ip"
```
Typical output (the exact layout depends on the Compose version):
```text
        host_ip: 127.0.0.1
        published: "9000"
```
One port, on `127.0.0.1`, published by `server`. The database and the worker publish nothing: they talk to each other over the private network of the project.

### Step 6. Start the stack
```text
docker compose -p platform-authentik up -d --wait
```
`-d` means detached (in the background); `--wait` returns when every container is running and healthy. The first run downloads the images (several hundred megabytes) and then PostgreSQL and the server prepare the database, so allow several minutes. Typical output (names and spacing differ):
```text
 Network platform-authentik_default         Created
 Volume platform-authentik_database         Created
 Volume platform-authentik_media            Created
 Container platform-authentik-postgresql-1  Healthy
 Container platform-authentik-server-1      Healthy
 Container platform-authentik-worker-1      Healthy
```
Look at the three services:
```text
docker compose -p platform-authentik ps --format "table {{.Service}}\t{{.Status}}"
```
Typical output (the times differ):
```text
SERVICE      STATUS
postgresql   Up 2 minutes (healthy)
server       Up 2 minutes (healthy)
worker       Up 2 minutes (healthy)
```
Read the logs of the server if something looks wrong (they are JSON lines, one event per line):
```text
docker compose -p platform-authentik logs --tail 20 server
```

### Step 7. Create `scripts/check_stack.py` and run it
Authentik answers two health addresses: `/-/health/live/` (the server runs) and `/-/health/ready/` (it can reach PostgreSQL); the official monitoring docs say both answer HTTP 200 when healthy.

**File: `scripts/check_stack.py`**
```python
#!/usr/bin/env python3
"""Check that the local Authentik stack answers. Standard library only.

  python scripts/check_stack.py [base_url]

Asks /-/health/live/ and /-/health/ready/ (both answer HTTP 200 when healthy).
Exit code 0 when both answer 200.
"""
import sys
import urllib.error
import urllib.request

BASE_URL = (sys.argv[1] if len(sys.argv) > 1 else "http://127.0.0.1:9000").rstrip("/")


def status(url):
    try:
        with urllib.request.urlopen(url, timeout=10) as response:
            return response.status
    except urllib.error.HTTPError as err:  # the server answered with an error status
        return err.code
    except OSError as err:  # connection refused, timeout, reset
        return f"no answer ({err})"


def main():
    healthy = True
    for name in ("live", "ready"):
        url = f"{BASE_URL}/-/health/{name}/"
        code = status(url)
        print(f"{name:<5} {url} {code}")
        healthy = healthy and code == 200
    return 0 if healthy else 1


if __name__ == "__main__":
    sys.exit(main())
```
How it works: `status()` returns the HTTP status number. `HTTPError` is caught first because the server did answer (with an error code); the other `OSError` branch covers "nothing is listening". The health URLs use `127.0.0.1` because health does not depend on the host name (the issuer does, from chapter 02 on). `main()` prints one line per address and returns exit code 0 only when both are 200.

**Commands. Folder: `platform-authentik-lab`**
```text
python scripts/check_stack.py
```
(On macOS and Linux use `python3`.) Expected output:
```text
live  http://127.0.0.1:9000/-/health/live/ 200
ready http://127.0.0.1:9000/-/health/ready/ 200
```
If you get `no answer`, wait a minute and repeat: the server is still preparing the database.

### Step 8. Create the first administrator
Open this address in your browser. **The slash at the end matters**; without it you get `Not Found`:
```text
http://localhost:9000/if/flow/initial-setup/
```
You see a welcome page that asks for an **e-mail address** and a **password** for the default administrator, the user `akadmin`. Choose a strong throwaway password and keep it in a password manager (it is the only secret that is **not** in a file: A-03 of the TDD). Submit. You land in the user interface at `http://localhost:9000/if/user/`; click **Admin interface** at the top (it lives at `http://localhost:9000/if/admin/`).

Why a "flow"? The setup page is a flow, the same building block that handles every sign-in. If the page does not load, restart the containers (`docker compose -p platform-authentik restart`) and try again. As a last resort the official troubleshooting page sets the password from the command line:
```text
docker compose -p platform-authentik exec server ak changepassword akadmin
```
**Predict**, then look: open **Customization, Blueprints** in the admin interface. Which blueprint do you expect to see for Tasks and Teams? (None yet: the list shows authentik's own default blueprints, which create the default flows. Chapter 02 adds ours.)

### Step 9. Stop, start and clean up
**Break point.** The stack keeps running. To pause for the day (the data stays):
```text
docker compose -p platform-authentik stop
```
To continue, `docker compose -p platform-authentik start`, then `python scripts/check_stack.py`. To remove **everything** (containers, network and the two volumes, so the database and your admin are gone):
```text
docker compose -p platform-authentik down -v --remove-orphans
```
Do not clean up yet if you continue with chapter 02 today.

## Run it
The whole chapter in four commands (folder `platform-authentik-lab`):
```text
python scripts/make_env.py
docker compose -p platform-authentik config -q
docker compose -p platform-authentik up -d --wait
python scripts/check_stack.py
```
then open `http://localhost:9000/if/flow/initial-setup/` once.

## How it works
```mermaid
flowchart LR
    B["Your browser<br/>http://localhost:9000"] -->|"127.0.0.1:9000"| S["server"]
    S --> P[("postgresql<br/>volume database")]
    W["worker"] --> P
    S --- M[("volume media")]
    W --- M
```
The browser reaches only the `server`. The `worker` and the database are on the private network of the Compose project. The two volumes are Docker-managed folders; `down -v` removes them.

Misconception: "`.env.example` is where I put my passwords." No. It is a template that is safe to commit. Real values live only in `.env`, which Git ignores, and the generated secrets exist only on your machine.

## Try it
**Rung 1, guided.** Copy the folder `exercise/starter` of the pack (or just the file below) to a folder of your own, for example `try01`, and finish the two TODOs in `compose_ports.py`. It reads a Compose file and checks that every published port is bound to `127.0.0.1`.

**File: `exercise/starter/compose_ports.py`**
```python
"""Exercise 1: every published port of a Compose file must be bound to 127.0.0.1.

Finish the two TODOs. Run it from this folder (the path points at the finished stack):
  python compose_ports.py ../../code/docker-compose.yml
"""
import re
import sys
from pathlib import Path

path = Path(sys.argv[1] if len(sys.argv) > 1 else "docker-compose.yml")
text = path.read_text(encoding="utf-8")

# A published port is a list item that ends in :digits, optionally inside double quotes.
published = re.findall(r'^\s+-\s+"?([^"\s]+:\d+)"?\s*$', text, flags=re.MULTILINE)
print(f"{len(published)} published port line(s) found")

bad = []
for entry in published:
    # TODO 1: when the entry does not start with "127.0.0.1:", append it to the list bad.
    pass

# TODO 2: when bad is empty print "OK all published ports are loopback only" and exit with code 0.
# Otherwise print every bad entry (one per line) and exit with code 1.
```
Run it on your own `docker-compose.yml` with `python compose_ports.py docker-compose.yml` when the file is in the same folder. Expected output when you are done:
```text
1 published port line(s) found
OK all published ports are loopback only
```
**Rung 2, change.** Edit a **copy** of your Compose file so the port line is `"9000:9000"` and run the script on the copy. Predict the output first (it prints `NOT loopback only: 9000:9000` and exits with code 1). Then explain in one sentence why that line is dangerous.

**Rung 3, stretch.** Make your script also fail when an image is written with the tag `latest` or without any tag. There is no single answer: decide how to parse `image:` lines and what to do with `${...}` tags (hint: the tag in this file is a substitution with a default).

<details><summary>Solution of rung 1</summary>

**File: `exercise/solution/compose_ports.py`**
```python
"""Exercise 1: every published port of a Compose file must be bound to 127.0.0.1.

Solution. Run it from this folder (the path points at the finished stack):
  python compose_ports.py ../../code/docker-compose.yml
"""
import re
import sys
from pathlib import Path

path = Path(sys.argv[1] if len(sys.argv) > 1 else "docker-compose.yml")
text = path.read_text(encoding="utf-8")

# A published port is a list item that ends in :digits, optionally inside double quotes.
published = re.findall(r'^\s+-\s+"?([^"\s]+:\d+)"?\s*$', text, flags=re.MULTILINE)
print(f"{len(published)} published port line(s) found")

bad = []
for entry in published:
    if not entry.startswith("127.0.0.1:"):
        bad.append(entry)

if not bad:
    print("OK all published ports are loopback only")
    sys.exit(0)
for entry in bad:
    print(f"NOT loopback only: {entry}")
sys.exit(1)
```
The regular expression finds list items such as `- "127.0.0.1:${COMPOSE_PORT_HTTP:-9000}:9000"`; volume lines like `- media:/data` do not end in `:digits`, so they are ignored. Rung 2 works because `9000:9000` does not start with `127.0.0.1:`.
</details>

## Check yourself
1. Which setting makes a missing `PG_PASS` stop Compose with a clear message? <details><summary>Answer</summary>`${PG_PASS:?run scripts/make_env.py first}`: the `:?` form means "required, stop with this text".</details>
2. Why does `make_env.py` never replace an existing `PG_PASS`? <details><summary>Answer</summary>The database volume was initialised with the old password. A new one no longer matches, so the server could not connect. Only `--force` after `down -v` starts over.</details>
3. Predict: what does `docker compose -p platform-authentik ps` show for the published port of `server`? <details><summary>Answer</summary>`127.0.0.1:9000->9000/tcp`. The other services show no published port.</details>
4. Why is the Docker socket not mounted into the worker here? <details><summary>Answer</summary>It would give the container control over Docker (and so over the host). It is only needed to manage outposts automatically, which this capstone does not use.</details>

## Common mistakes
| Symptom or message | Cause | Fix |
|---|---|---|
| `required variable PG_PASS is missing a value: run scripts/make_env.py first` (typical message) | `.env` is missing or has no secrets | Run `python scripts/make_env.py` in the project folder |
| `Bind for 127.0.0.1:9000 failed: port is already allocated` (typical message) | Another program or the Authentik 101 project uses 9000 | Stop it (`docker compose -p code101-authentik down`) or set `COMPOSE_PORT_HTTP=9100` in `.env` and use that port everywhere |
| `python` is not found, or the Microsoft Store opens (Windows) | The Store alias is first on the path | Install Python from python.org, open a new terminal, or use `py -3 scripts/make_env.py` |
| Browser shows `Not Found` at `http://localhost:9000/if/flow/initial-setup` | The last slash is missing, or the setup was already done | Add the slash; after the setup the page is gone, sign in at `http://localhost:9000/` as `akadmin` |
| `check_stack.py` prints `no answer` | The server is still starting | Wait a minute and repeat; read `docker compose -p platform-authentik logs --tail 50 server` |
| Containers restart in a loop after you changed `.env` secrets | A new `PG_PASS` or `AUTHENTIK_SECRET_KEY` no longer fits the existing volumes | Restore the old `.env`, or start fresh with `down -v` and `make_env.py --force` |

## Best practice
Pin the image version, publish only on loopback, keep secrets out of Git and out of the Compose file, and read the official file again when you upgrade instead of copying an old one. Source: Authentik, Docker Compose installation https://docs.goauthentik.io/install-config/install/docker-compose/ and Compose environment variable interpolation https://docs.docker.com/compose/how-tos/environment-variables/variable-interpolation/

## Going further
- The general Authentik reference [GUIDE.md](../../../../tutorials/authentik/GUIDE.md) explains flows, stages and policies in depth.
- Automated installs can skip the browser setup with `AUTHENTIK_BOOTSTRAP_PASSWORD_HASH` on the worker (official page "Automated install"); this capstone keeps the browser step so that no admin password is ever in a file.
- Read the [TDD](../../TDD.md) sections 4 and 11 for the architecture and the port table.

## Summary
- You started Authentik 2026.8.7 with its own PostgreSQL from a pinned Compose file and explained every key.
- You generated secrets into a git-ignored `.env` and saw why the example holds none.
- You predicted and checked that exactly one port is published, on `127.0.0.1:9000`.
- You created the administrator in the browser and checked the stack with `check_stack.py`.

## Next lesson
02. Blueprint as code: give the stack its groups, the three demo users, the scopes, one public PKCE provider and the application, from one YAML file.

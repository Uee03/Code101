---
track: docker
level: 101
phase: 2
phase_name: compose
lesson: 07
title: Healthchecks, logs and cleaning up
time: 40 min
prerequisites: [101.2.06]
versions: { docker: "29.9.3", desktop: "4.99.0", compose: "5.7.0", wsl: "3.0.5 / Ubuntu-26.04" }
verified: 2026-11-23 on Windows 11, Docker 29.9.3, Compose v5.7.0
source: source/docker/101-zero-to-hero/phase-2-compose/07-healthchecks-and-cleanup/
assets: []
---

# 07. Healthchecks, logs and cleaning up

## Why it matters
A restaurant can have its lights on before its kitchen is ready to cook. A database container can be running while still preparing its files. A **healthcheck** repeatedly asks whether a service is ready; Compose can use that answer to decide when to start web.

## What you will build
The two-service app with health-based database startup, readable logs and narrowly scoped cleanup commands.

## Before you start
- Complete lesson 06. Docker must be running: `docker info` must show a Server section (Docker is installed in lesson 01).
- Tools: Docker Engine/CLI 29.9.3 and Docker Compose v5.7.0 (any newer 29.x / v5.x works). Check, from any folder: `docker compose version` prints `Docker Compose version v5.7.0`. On Windows use PowerShell with Docker Desktop.
- Time: about 40 minutes (about 5 minutes per new idea plus setup).
- Source pack (optional): every file is shown in full here. Finished code, exercise starter and solution: `source/docker/101-zero-to-hero/phase-2-compose/07-healthchecks-and-cleanup/` in `packs/docker.zip` ([how to get it](../../README.md#get-the-source-optional)). The pack has `.env.example` but no `.env`: Step 4 shows the copy command.
- Images downloaded in this lesson: `python:3.13-slim` and `postgres:17-alpine` (version-family tags can receive patch updates). You do not need Python or Postgres on your computer.
- Windows uses PowerShell 5.1. Docker commands are identical on macOS/Linux unless noted. Use `curl.exe` on Windows
  (bare curl is a PowerShell alias); replace it with `curl` on macOS/Linux. Ubuntu Engine users: prefix every Docker command
  with `sudo`. Desktop users: do not use sudo.
- Port: **8080** on your computer must be free (find what uses it: [lesson 02, "Common mistakes"](../phase-1-containers/02-images-and-containers.md#common-mistakes)). Postgres is not published, so port 5432 is not used.

## Steps

### Step 1. Make your working folder
A **terminal** is a window for typed commands. Windows: Start > type PowerShell > **Windows PowerShell**.
macOS: Applications > Utilities > **Terminal**. Linux: open **Terminal** from the application menu.
Do not type the prompt (`PS ...>` or `$`); type only each command, then press Enter.

Windows, from any folder:

**Commands — folder: `any folder`**
```powershell
New-Item -ItemType Directory -Force "$HOME\code101\docker\lesson07" | Out-Null
Set-Location "$HOME\code101\docker\lesson07"
```
macOS/Linux, from any folder:

**Commands — folder: `any folder`**
```bash
mkdir -p ~/code101/docker/lesson07
cd ~/code101/docker/lesson07
```

Expected result: your terminal is inside `lesson07`. The prompt usually shows the folder; check with `Get-Location`
(Windows) or `pwd` (macOS/Linux). If lost, the Set-Location/cd line above returns here. All subsequent commands run here
unless marked otherwise.

Create each file in a plain-text editor and save it in this folder under its exact filename (how, including the Notepad and TextEdit settings:
[lesson 01, Step 1](../phase-1-containers/01-what-is-a-container.md#step-1-make-your-working-folder)). Files that start with a dot (`.env`, `.gitignore`, `.dockerignore`) may be hidden in your file manager.

### Step 2. Create the supplied web app
Copy this complete Python program into app.py. It is a supplied program for learning Docker; no host Python install is needed.

**File: `app.py`**
```python
import json
import os
from http.server import BaseHTTPRequestHandler, HTTPServer
import psycopg


def connect():
    return psycopg.connect(
        host=os.environ["DB_HOST"],
        dbname=os.environ["POSTGRES_DB"],
        user=os.environ["POSTGRES_USER"],
        password=os.environ["POSTGRES_PASSWORD"],
        connect_timeout=3,
    )


class Page(BaseHTTPRequestHandler):
    def do_GET(self):
        try:
            with connect() as connection:
                name = connection.execute("SELECT current_database()").fetchone()[0]
            body = json.dumps({"message": os.environ["GREETING"],
                               "database": name, "host": os.environ["DB_HOST"]})
            self.send_response(200)
        except psycopg.OperationalError:
            body = json.dumps({"error": "Database is not ready; try again"})
            self.send_response(503)
        self.send_header("Content-Type", "application/json")
        self.end_headers()
        self.wfile.write((body + "\n").encode())


print("Code101 web listening on 8000", flush=True)
HTTPServer(("0.0.0.0", 8000), Page).serve_forever()
```
The app is identical to the one in [lesson 06, Step 2](06-networks-and-compose.md#step-2-create-the-supplied-web-app); the explanation of each part is there.

### Step 3. Create the image files

**File: `requirements.txt`**
```text
psycopg[binary]==3.2.9
```

**File: `Dockerfile`**
```dockerfile
FROM python:3.13-slim
LABEL code101.owner="docker-101"
WORKDIR /app
COPY requirements.txt .
RUN pip install --no-cache-dir -r requirements.txt
COPY app.py .
CMD ["python", "-u", "app.py"]
```

**File: `.dockerignore`**
```text
__pycache__/
*.pyc
.git/
.env
.env.*
secrets/
```

These three files are identical to [lesson 06, Step 3](06-networks-and-compose.md#step-3-create-the-image-files) (same explanations there; the `.dockerignore` is explained in [lesson 03, Step 4](../phase-1-containers/03-your-first-dockerfile.md#step-4-keep-unwanted-files-out-of-the-build)).

### Step 4. Create local settings and the safe example
`.env.example` is the safe file you may share; `.env` holds your local values and is the file Compose reads. The values are identical to lesson 06 (the password is public and disposable; you do not need to change anything).
Create `.env.example` first:

**File: `.env.example`**
```dotenv
POSTGRES_USER=learner
POSTGRES_PASSWORD=local-demo-only
POSTGRES_DB=workshop
GREETING=Hello from Compose
```

Each key is explained in [lesson 06, Step 4](06-networks-and-compose.md#step-4-create-local-settings-and-the-safe-example). Then copy it to `.env`. Windows PowerShell, from your lesson folder: `Copy-Item .env.example .env`. macOS and Linux: `cp .env.example .env`. The file `.env` then contains exactly:

**File: `.env`**
```dotenv
POSTGRES_USER=learner
POSTGRES_PASSWORD=local-demo-only
POSTGRES_DB=workshop
GREETING=Hello from Compose
```

The optional pack ships `.env.example`, not `.env`, so with the pack you must run the copy command above. Your own project should track only the safe `.env.example` and keep the real `.env` out of Git.

### Step 5. Ignore local files in Git
**Git** records project-file changes. If you later use Git, create this full .gitignore first:

**File: `.gitignore`**
```gitignore
.env
.env.*
!.env.example
secrets/
__pycache__/
```

The `.gitignore` is identical to the one in [lesson 05, Step 5](05-environment-and-secrets.md#step-5-ignore-local-files-in-git); its line-by-line explanation is there.
Never commit real .env files or secrets. We intentionally do not require Git installed for this lesson.

### Step 6. Create the complete Compose configuration
**Compose** starts related containers from a configuration. **YAML** is the text format it reads: indentation groups settings.
A **service** is a named container configuration. Use spaces, never tabs; child keys are two spaces deeper than their parent.
Save docker-compose.yml next to Dockerfile and .env:

**File: `docker-compose.yml`**
```yaml
services:
  web:
    image: "${COMPOSE_PROJECT_NAME}-web:demo"
    build: .
    ports:
      - "127.0.0.1:8080:8000"
    environment:
      DB_HOST: db
      POSTGRES_USER: ${POSTGRES_USER}
      POSTGRES_PASSWORD: ${POSTGRES_PASSWORD}
      POSTGRES_DB: ${POSTGRES_DB}
      GREETING: ${GREETING}
    depends_on:
      db:
        condition: service_healthy
  db:
    image: postgres:17-alpine
    environment:
      POSTGRES_USER: ${POSTGRES_USER}
      POSTGRES_PASSWORD: ${POSTGRES_PASSWORD}
      POSTGRES_DB: ${POSTGRES_DB}
    volumes:
      - db_data:/var/lib/postgresql/data
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -U $${POSTGRES_USER} -d $${POSTGRES_DB}"]
      interval: 2s
      timeout: 3s
      retries: 20
      start_period: 5s
volumes:
  db_data:
```

| Line | Explanation (changing a path/value requires matching its consumer) |
|---|---|
| 1 | Group named container configurations in this project. |
| 2 | Name the web service; peers can reach it as web. |
| 3 | Name the built image with the project prefix. Compose sets COMPOSE_PROJECT_NAME automatically from -p; demo is the tag. |
| 4 | Build the Dockerfile from this folder; the dot selects the build context. |
| 5 | Group host-to-container port mappings. |
| 6 | Bind host loopback only: host port 8080 forwards to web port 8000. Change the middle number if occupied. |
| 7 | Pass these named values to the process at runtime, not into the image. |
| 8 | Use internal service-name lookup. localhost here would point to web itself, not Postgres. |
| 9 to 12 | Each value is filled from `.env` (or an overriding host environment variable), then injected into web. Classroom credentials only. |
| 13 | Group prerequisites; here the long form with a condition. |
| 14 | Name the database service that web depends on; web reaches it as db. |
| 15 | Wait for db to pass its healthcheck before starting web. This gates startup only, not recovery. |
| 16 | Name the database service; web reaches it as db. |
| 17 | Use the checked Postgres 17 Alpine tag; there is no published host database port. |
| 18 | Pass these named values to the process at runtime, not into the image. |
| 19 to 21 | Each value is filled from `.env`, then injected into db (the database creates this user, password and database on an empty volume). |
| 22 | Under db: attach storage. |
| 23 | Mount named storage at the Postgres 17 data directory. Another volume name selects different data; Postgres 18 has a different layout. |
| 24 | Group a repeated readiness command and its timing. |
| 25 | Use a container shell to run pg_isready; $$ defers expansion to the container. -U selects user, -d database. This checks acceptance, not schema/authentication. |
| 26 | Time between checks; larger values detect readiness/failure more slowly. |
| 27 | Maximum duration per check; exceeding this fails the check. |
| 28 | Consecutive failures before unhealthy; not the number of times you retry the request yourself. |
| 29 | Startup grace period: failures do not count yet; a successful check can still establish health. |
| 30 | At the left edge: declare project-owned volumes. Indentation changes the meaning. |
| 31 | Declare default volume options; Compose prefixes its name with the project name. |
The longer depends_on waits for db's healthcheck before starting web. The double-dollar signs belong in YAML:
Compose sends a literal dollar onward, so the container shell reads its own POSTGRES_USER and POSTGRES_DB.
A healthcheck does not automatically restart a failed container. Startup order is not a complete availability strategy.
There is intentionally **no ports section under db**. The default project network connects web to db privately;
5432/tcp in status means an internal port, not host publication. Host port 5432 belongs to the Databases track.

### Step 7. Understand readiness, not just start order
The database test runs pg_isready inside db. Its first successful acceptance check makes db healthy, then Compose starts web.
A running state answers "is the process alive?"; a healthy state answers "did its configured check pass?".
The check does not prove your schema or password is right. It also does not automatically restart a service after a later failure.

Logs and health answer different questions: health gives a readiness signal; logs explain what the process did.
`logs --tail 3 web` reads the last three web lines without following forever. For live debugging, adding `-f` follows new lines;
press Ctrl+C to leave that viewer (it does not stop the containers). Never log real passwords or paste sensitive output into tickets.

## Run it
From your lesson folder, start this throwaway project. `-p` supplies a project name that groups its containers, network and volumes;
`up` creates/starts services, `-d` detaches, `--build` builds the web image. Keep the same project name for every command.

**Commands — folder: `your lesson folder`**
```powershell
docker compose -p code101-verify-07-healthchecks-and-cleanup up -d --build
```
Expected output, **excerpt** (progress is longer):

**Captured output (2026-11-23; IDs, timings and timestamps vary):**
```text
#11 naming to docker.io/library/code101-verify-07-healthchecks-and-cleanup-web:demo done
 Volume code101-verify-07-healthchecks-and-cleanup_db_data Created 
 Volume code101-verify-07-healthchecks-and-cleanup_db_data Created 
 Network code101-verify-07-healthchecks-and-cleanup_default Created 
 Network code101-verify-07-healthchecks-and-cleanup_default Created 
 Container code101-verify-07-healthchecks-and-cleanup-db-1 Created 
 Container code101-verify-07-healthchecks-and-cleanup-web-1 Created 
 Container code101-verify-07-healthchecks-and-cleanup-db-1 Started 
 Container code101-verify-07-healthchecks-and-cleanup-db-1 Healthy 
 Container code101-verify-07-healthchecks-and-cleanup-web-1 Started
```
Check status; fields are name, state, health, ports:

**Commands — folder: `your lesson folder`**
```powershell
docker compose -p code101-verify-07-healthchecks-and-cleanup ps --format "{{.Name}} | {{.State}} | {{.Health}} | {{.Ports}}"
```

**Captured output (2026-11-23; IDs, timings and timestamps vary):**
```text
code101-verify-07-healthchecks-and-cleanup-db-1 | running | healthy | 5432/tcp
code101-verify-07-healthchecks-and-cleanup-web-1 | running |  | 127.0.0.1:8080->8000/tcp
```
Also check which services are running:

**Commands — folder: `your lesson folder`**
```powershell
docker compose -p code101-verify-07-healthchecks-and-cleanup ps --services --status running
```

**Captured output (2026-11-23; IDs, timings and timestamps vary):**
```text
db
web
```
Open `http://127.0.0.1:8080` or send a terminal request:

**Commands — folder: `your lesson folder`**
```powershell
curl.exe -fsS http://127.0.0.1:8080/
```

**Captured output (2026-11-23; IDs, timings and timestamps vary):**
```text
{"message": "Hello from Compose", "database": "workshop", "host": "db"}
```
If the first request arrives before readiness, wait a few seconds and try again. Read web logs (the container's printed output, not a secret dump):

**Commands — folder: `your lesson folder`**
```powershell
docker compose -p code101-verify-07-healthchecks-and-cleanup logs --no-color --tail 3 web
```

**Captured output (2026-11-23; IDs, timings and timestamps vary):**
```text
web-1  | Code101 web listening on 8000
web-1  | 172.18.0.1 - - [23/Nov/2026 06:18:34] "GET / HTTP/1.1" 200 -
```
Check Postgres acceptance inside its own container:

**Commands — folder: `your lesson folder`**
```powershell
docker compose -p code101-verify-07-healthchecks-and-cleanup exec -T db pg_isready -U learner -d workshop
```

**Captured output (2026-11-23; IDs, timings and timestamps vary):**
```text
/run/postgresql:5432 - accepting connections
```
Stop and remove this project when finished. **Warning:** `-v` deletes its declared named volumes and all data inside them.
For valuable data, omit -v and take a backup first. `--remove-orphans` also removes services from this project no longer present in the file.

**Commands — folder: `your lesson folder`**
```powershell
docker compose -p code101-verify-07-healthchecks-and-cleanup down -v --remove-orphans
```

**Captured output (2026-11-23; IDs, timings and timestamps vary):**
```text
Container code101-verify-07-healthchecks-and-cleanup-web-1 Stopping 
 Container code101-verify-07-healthchecks-and-cleanup-web-1 Stopped 
 Container code101-verify-07-healthchecks-and-cleanup-web-1 Removing 
 Container code101-verify-07-healthchecks-and-cleanup-web-1 Removed 
 Container code101-verify-07-healthchecks-and-cleanup-db-1 Stopping 
 Container code101-verify-07-healthchecks-and-cleanup-db-1 Stopped 
 Container code101-verify-07-healthchecks-and-cleanup-db-1 Removing 
 Container code101-verify-07-healthchecks-and-cleanup-db-1 Removed 
 Volume code101-verify-07-healthchecks-and-cleanup_db_data Removing 
 Network code101-verify-07-healthchecks-and-cleanup_default Removing 
 Volume code101-verify-07-healthchecks-and-cleanup_db_data Removed 
 Network code101-verify-07-healthchecks-and-cleanup_default Removed
```
Remove just your built web image (the downloaded base images/build cache are separate):

**Commands — folder: `your lesson folder`**
```powershell
docker image rm code101-verify-07-healthchecks-and-cleanup-web:demo
```

**Captured output (2026-11-23; IDs, timings and timestamps vary):**
```text
Untagged: code101-verify-07-healthchecks-and-cleanup-web:demo
Deleted: sha256:64fd6bdf250b3469786f861ca060f0830e20e40e91211a7b6f0d16467c615513
```

### Inspect disk use before deleting anything
After cleanup, run this read-only disk summary from your lesson folder:

**Commands — folder: `your lesson folder`**
```powershell
docker system df
```

**Captured output (2026-11-23; IDs, timings and timestamps vary):**
```text
TYPE            TOTAL     ACTIVE    SIZE      RECLAIMABLE
Images          5         0         709MB     709MB (99%)
Containers      0         0         0B        0B
Local Volumes   1         0         0B        0B
Build Cache     21        0         214.5MB   38.29MB
```

Your totals will differ, especially if another track is running. Images, containers, local volumes and build cache are separate
categories. **Prune** means delete unused resources, not "make things better". Unused does not mean unimportant:
a stopped container or unattached database volume may still contain work you want.

A narrowly scoped example, after your project has been removed:

**Commands — folder: `your lesson folder`**
```powershell
docker container prune --force --filter label=code101.owner=docker-101
```

**Captured output (2026-11-23; IDs, timings and timestamps vary):**
```text
Total reclaimed space: 0B
```

This deletes **only stopped containers carrying the exact label** `code101.owner=docker-101`.
Our Compose file does not assign that label to containers (the Dockerfile assigns it to images), so this demonstration matches none.
`--force` skips the confirmation prompt; use it only when you have already checked the scope. Removing the filter broadens deletion
across other projects. Do not casually run docker system prune -a --volumes or global volume prune: they can delete unrelated resources.
For these lessons, the explicit project down -v and named image removal above are safer than a global prune.

## How it works
Compose starts the database, runs its container healthcheck until it succeeds, then starts the dependent web container. The app connects for each request. Startup health gating reduces the initial race; it does not fix every later outage. down stops/removes services and the project network; -v also deletes the project volume. system df only reports usage.

New terms for this lesson (also in the track glossary):

- **healthcheck**: A command Docker runs repeatedly inside a container to see whether it is ready.
- **healthy**: The state a service reaches once its healthcheck has passed (running only means the process is alive).
- **readiness**: Whether a service can actually answer requests, not just whether it started.
- **depends_on with `service_healthy`**: A Compose setting that starts a service only after its dependency is healthy.
- **logs**: The text a container's process prints, saved by Docker.
- **prune**: Deleting unused Docker resources; unused does not mean unimportant.
- **`down -v`**: Removing a project's containers and network, and also its named volumes.

## Try it
Stop/clean up your lesson first. Make a new folder `practice` inside your lesson folder and copy every file of your finished lesson into it, including the dotfiles (`.env`, `.env.example`, `.gitignore`, `.dockerignore`) (not `practice` itself). This is the finished baseline from the Steps. Open a terminal inside practice:

**Commands — folder: `your lesson folder`**
```powershell
Set-Location practice
```

**Commands — folder: `your lesson folder`**
```bash
cd practice
```
Expected result: you are inside `practice`, working on your own copy.
**Exercise:** make Docker check the database's readiness less often: every 5 seconds instead of every 2. Find the one setting in the healthcheck that controls how often it runs, and leave the other healthcheck settings and the web startup condition alone.
<details><summary>Solution</summary>

**File: `practice/docker-compose.yml`**
```yaml
services:
  web:
    image: "${COMPOSE_PROJECT_NAME}-web:demo"
    build: .
    ports:
      - "127.0.0.1:8080:8000"
    environment:
      DB_HOST: db
      POSTGRES_USER: ${POSTGRES_USER}
      POSTGRES_PASSWORD: ${POSTGRES_PASSWORD}
      POSTGRES_DB: ${POSTGRES_DB}
      GREETING: ${GREETING}
    depends_on:
      db:
        condition: service_healthy
  db:
    image: postgres:17-alpine
    environment:
      POSTGRES_USER: ${POSTGRES_USER}
      POSTGRES_PASSWORD: ${POSTGRES_PASSWORD}
      POSTGRES_DB: ${POSTGRES_DB}
    volumes:
      - db_data:/var/lib/postgresql/data
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -U $${POSTGRES_USER} -d $${POSTGRES_DB}"]
      interval: 5s
      timeout: 3s
      retries: 20
      start_period: 5s
volumes:
  db_data:
```
All other files are genuinely identical to the full Steps versions; keep their exact filenames and contents.
From practice repeat the same startup/status/logs/cleanup procedure in Run it: the only folder difference is practice,
and the same project name is reused after the original has been removed. Here are start and response for this exact solution:

**Commands — folder: `practice`**
```powershell
docker compose -p code101-verify-07-healthchecks-and-cleanup up -d --build
```
Expected output, **excerpt** (progress is longer):

**Captured output (2026-11-23; IDs, timings and timestamps vary):**
```text
#11 naming to docker.io/library/code101-verify-07-healthchecks-and-cleanup-web:demo done
 Volume code101-verify-07-healthchecks-and-cleanup_db_data Created 
 Volume code101-verify-07-healthchecks-and-cleanup_db_data Created 
 Network code101-verify-07-healthchecks-and-cleanup_default Created 
 Network code101-verify-07-healthchecks-and-cleanup_default Created 
 Container code101-verify-07-healthchecks-and-cleanup-db-1 Created 
 Container code101-verify-07-healthchecks-and-cleanup-web-1 Created 
 Container code101-verify-07-healthchecks-and-cleanup-db-1 Started 
 Container code101-verify-07-healthchecks-and-cleanup-db-1 Healthy 
 Container code101-verify-07-healthchecks-and-cleanup-web-1 Started
```

**Commands — folder: `practice`**
```powershell
curl.exe -fsS http://127.0.0.1:8080/
```

**Captured output (2026-11-23; IDs, timings and timestamps vary):**
```text
{"message": "Hello from Compose", "database": "workshop", "host": "db"}
```
Check status and logs in practice with the identical commands from Run it (same project name).
Then clean up **from practice** using the exact final commands below:

**Commands — folder: `practice`**
```powershell
docker compose -p code101-verify-07-healthchecks-and-cleanup down -v --remove-orphans
docker image rm code101-verify-07-healthchecks-and-cleanup-web:demo
```

**Captured output (2026-11-23; IDs, timings and timestamps vary):**
```text
Container code101-verify-07-healthchecks-and-cleanup-web-1 Stopping 
 Container code101-verify-07-healthchecks-and-cleanup-web-1 Stopped 
 Container code101-verify-07-healthchecks-and-cleanup-web-1 Removing 
 Container code101-verify-07-healthchecks-and-cleanup-web-1 Removed 
 Container code101-verify-07-healthchecks-and-cleanup-db-1 Stopping 
 Container code101-verify-07-healthchecks-and-cleanup-db-1 Stopped 
 Container code101-verify-07-healthchecks-and-cleanup-db-1 Removing 
 Container code101-verify-07-healthchecks-and-cleanup-db-1 Removed 
 Network code101-verify-07-healthchecks-and-cleanup_default Removing 
 Volume code101-verify-07-healthchecks-and-cleanup_db_data Removing 
 Volume code101-verify-07-healthchecks-and-cleanup_db_data Removed 
 Network code101-verify-07-healthchecks-and-cleanup_default Removed
```

**Captured output (2026-11-23; IDs, timings and timestamps vary):**
```text
Untagged: code101-verify-07-healthchecks-and-cleanup-web:demo
Deleted: sha256:87133b1ad1242784563f0d161f5f5f51fedb85068b448054a1e9a0a4aeb538d1
```
On macOS/Linux the Docker commands are identical; use curl instead of curl.exe. Ubuntu: sudo before Docker.
</details>


## Check yourself
1. Does running always mean ready?
   <details><summary>Answer</summary>No; a service may still be initializing.</details>
2. What does $$ do in the healthcheck?
   <details><summary>Answer</summary>It leaves a literal dollar for expansion by the container shell instead of Compose.</details>
3. Does down without -v remove the named volume?
   <details><summary>Answer</summary>No; the data survives.</details>
4. Does prune mean unused data is safe to delete?
   <details><summary>Answer</summary>No. Unused resources may still contain valuable work.</details>

## Common mistakes
Rows marked typical message were not captured on the author machine. Never remove an unfamiliar container to fix a conflict.

| Error text | Cause | Fix |
|---|---|---|
| `did not find expected key` | `ports` indented 3 spaces instead of 4 | Use spaces, align `ports` with `image` under `web`, restore the full file, then run `docker compose config --quiet` (no output means the file is valid). |
| `Bind for 127.0.0.1:8080 failed: port is already allocated` | Another running container owns host port 8080 | Run `docker ps`; stop only your earlier container, or change host 8080 to 8081 (leave the container port unchanged). |
| `no configuration file provided: not found` (typical message) | You ran `docker compose` in the wrong folder, one without `docker-compose.yml` | Move to your lesson folder (the `Set-Location` or `cd` line in Step 1) and repeat the command. |
| `env file` ... `.env not found: stat` ... `no such file or directory` (typical message) | `.env` is missing, for example only `.env.example` exists | Run the copy command from Step 4 (`Copy-Item .env.example .env` or `cp .env.example .env`), then run `up` again. |
| `dependency failed to start: container ...-db-1 is unhealthy` (typical message) | The database did not pass its healthcheck within `start_period` plus `retries` checks, for example because a volume from another run holds a different user or database name | Read `docker compose -p code101-verify-07-healthchecks-and-cleanup logs db`; for this throwaway project run the `down -v --remove-orphans` command from Run it and start again. |
| `check if the path is correct and if the daemon is running` (captured in lesson 01; the full line varies by system) | Docker Desktop is not running | Start Docker Desktop, wait for **Engine running**, then repeat the command. |

## Best practice
Wait on a dependency healthcheck instead of assuming a started container is ready. Source: Docker Compose startup order https://docs.docker.com/compose/how-tos/startup-order/

## Next lesson
**08. Project: a two-service app:** combine these ideas in a persistent visitor counter.

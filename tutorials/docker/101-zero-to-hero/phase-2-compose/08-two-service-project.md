---
track: docker
level: 101
phase: 2
phase_name: compose
lesson: 08
title: Project: a two-service app
time: 75 min (two sittings)
prerequisites: [101.2.07]
versions: { docker: "29.9.3", desktop: "4.99.0", compose: "5.7.0", wsl: "3.0.5 / Ubuntu-26.04" }
verified: 2026-11-23 on Windows 11, Docker 29.9.3, Compose v5.7.0
source: source/docker/101-zero-to-hero/phase-2-compose/08-two-service-project/
assets: []
---

# 08. Project: a two-service app

## Why it matters
A museum has a front desk and a ledger kept in a back office. You will build a front-desk web API and a Postgres ledger that remembers visits. Replacing the front desk must not throw away the ledger.

## What you will build
A two-service visitor-counting API: / increments a persisted count, /health checks readiness without incrementing it, and database data survives ordinary shutdown.

## Before you start
- Complete lesson 07. Docker must be running: `docker info` must show a Server section (Docker is installed in lesson 01).
- Tools: Docker Engine/CLI 29.9.3 and Docker Compose v5.7.0 (any newer 29.x / v5.x works). Check, from any folder: `docker compose version` prints `Docker Compose version v5.7.0`. On Windows use PowerShell with Docker Desktop.
- Time: about 75 minutes in two sittings (about 5 minutes per new idea plus setup). The marked break comes before "Run it": the first sitting is typing and reading the files, the second is running, the exercise and cleanup.
- Source pack (optional): every file is shown in full here. Finished code, exercise starter and solution: `source/docker/101-zero-to-hero/phase-2-compose/08-two-service-project/` in `packs/docker.zip` ([how to get it](../../README.md#get-the-source-optional)). The pack has `.env.example` but no `.env`: Step 4 shows the copy command.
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
New-Item -ItemType Directory -Force "$HOME\code101\docker\lesson08" | Out-Null
Set-Location "$HOME\code101\docker\lesson08"
```
macOS/Linux, from any folder:

**Commands — folder: `any folder`**
```bash
mkdir -p ~/code101/docker/lesson08
cd ~/code101/docker/lesson08
```

Expected result: your terminal is inside `lesson08`. The prompt usually shows the folder; check with `Get-Location`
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
                if self.path == "/health":
                    connection.execute("SELECT 1")
                    result = {"status": "ready"}
                elif self.path == "/":
                    connection.execute("CREATE TABLE IF NOT EXISTS counter "
                                       "(id INTEGER PRIMARY KEY, visits INTEGER NOT NULL)")
                    visits = connection.execute(
                        "INSERT INTO counter VALUES (1, 1) "
                        "ON CONFLICT (id) DO UPDATE SET visits = counter.visits + 1 "
                        "RETURNING visits"
                    ).fetchone()[0]
                    result = {"message": os.environ["GREETING"], "visits": visits}
                else:
                    self.send_response(404)
                    self.end_headers()
                    return
            self.send_response(200)
        except psycopg.OperationalError:
            result = {"error": "Database is not ready; try again"}
            self.send_response(503)
        self.send_header("Content-Type", "application/json")
        self.end_headers()
        self.wfile.write((json.dumps(result) + "\n").encode())


print("Code101 API listening on 8000", flush=True)
HTTPServer(("0.0.0.0", 8000), Page).serve_forever()
```
`connect()`, the `with` block, the JSON reply and the 503 answer work as explained in [lesson 06, Step 2](06-networks-and-compose.md#step-2-create-the-supplied-web-app).
New here: `/health` runs SELECT 1, proving a connection works without changing the count. `/` creates a counter table if needed,
inserts row 1 on first visit, otherwise increments it using ON CONFLICT, and returns the count. RETURNING retrieves the new value.
Unknown paths get 404 (not found). JSON is a text exchange format for named values, lists and objects, not a picture or web page.
The context manager commits the counter update before returning the response; real applications need fuller error handling.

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
`.env.example` is the safe file you may share; `.env` holds your local values and is the file Compose reads. The password is public and disposable; you do not need to change anything.
Create `.env.example` first:

**File: `.env.example`**
```dotenv
POSTGRES_USER=learner
POSTGRES_PASSWORD=local-demo-only
POSTGRES_DB=workshop
GREETING=Hello from the visitor counter
```

Each key is explained in [lesson 06, Step 4](06-networks-and-compose.md#step-4-create-local-settings-and-the-safe-example); only `GREETING` differs. Then copy it to `.env`. Windows PowerShell, from your lesson folder: `Copy-Item .env.example .env`. macOS and Linux: `cp .env.example .env`. The file `.env` then contains exactly:

**File: `.env`**
```dotenv
POSTGRES_USER=learner
POSTGRES_PASSWORD=local-demo-only
POSTGRES_DB=workshop
GREETING=Hello from the visitor counter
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
    healthcheck:
      test: ["CMD", "python", "-c", "import urllib.request; urllib.request.urlopen('http://127.0.0.1:8000/health', timeout=2)"]
      interval: 5s
      timeout: 3s
      retries: 10
      start_period: 5s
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
| 13 | Group a repeated readiness command and its timing (web's own healthcheck). |
| 14 | Run Python directly (no shell) to check web on its own port 8000. /health checks db without counting a visit. |
| 15 | Time between checks; larger values detect readiness/failure more slowly. |
| 16 | Maximum duration per check; exceeding this fails the check. |
| 17 | Consecutive failures before unhealthy; not the number of times you retry the request yourself. |
| 18 | Startup grace period: failures do not count yet; a successful check can still establish health. |
| 19 | Group prerequisites; here the long form with a condition. |
| 20 | Name the database service that web depends on; web reaches it as db. |
| 21 | Wait for db to pass its healthcheck before starting web. This gates startup only, not recovery. |
| 22 | Name the database service; web reaches it as db. |
| 23 | Use the checked Postgres 17 Alpine tag; there is no published host database port. |
| 24 | Pass these named values to the process at runtime, not into the image. |
| 25 to 27 | Each value is filled from `.env`, then injected into db (the database creates this user, password and database on an empty volume). |
| 28 | Under db: attach storage. |
| 29 | Mount named storage at the Postgres 17 data directory. Another volume name selects different data; Postgres 18 has a different layout. |
| 30 | Group a repeated readiness command and its timing (db's healthcheck). |
| 31 | Use a container shell to run pg_isready; $$ defers expansion to the container. -U selects user, -d database. This checks acceptance, not schema/authentication. |
| 32 | Time between checks. |
| 33 | Maximum duration per check. |
| 34 | Consecutive failures before unhealthy. |
| 35 | Startup grace period. |
| 36 | At the left edge: declare project-owned volumes. Indentation changes the meaning. |
| 37 | Declare default volume options; Compose prefixes its name with the project name. |
The longer depends_on waits for db's healthcheck before starting web. The double-dollar signs belong in YAML:
Compose sends a literal dollar onward, so the container shell reads its own POSTGRES_USER and POSTGRES_DB.
A healthcheck does not automatically restart a failed container. Startup order is not a complete availability strategy.
There is intentionally **no ports section under db**. The default project network connects web to db privately;
5432/tcp in status means an internal port, not host publication. Host port 5432 belongs to the Databases track.

### Step 7. Edit the project and understand the two addresses
An **API** (application programming interface) is a way for programs to exchange requests and responses; here it is web addresses
returning **JSON** (named values expressed as text). An **IDE** (integrated development environment) is an editor with programming
and sometimes database tools. For editing, use your editor's **File > Open Folder** and select your lesson folder; app.py,
Dockerfile and docker-compose.yml are ordinary text files. After changing app.py, save and run the same `up -d --build` command
in Run it; after changing only .env, `up -d` is sufficient to recreate changed settings.

Two different addresses lead to Postgres, depending on who connects:
- **Containers:** this Python app connects to `db:5432`; localhost inside web refers to web itself.
- **Your computer (an IDE or database tool):** this project does **not** publish Postgres, so `localhost:5432` does not reach it. Do not add a database `ports` section to this file.
  A connection you happen to see on 5432 may belong to another running track, not to this project.
  To look inside this database, run `psql` inside the db container (a command in Run it below); the Databases track shows how to connect an IDE to a published database.

> **Break point: end of the first sitting.** All files are saved. You can stop here. When you return, open a terminal, move to your lesson folder with the `Set-Location` or `cd` line from Step 1 and start "Run it".

## Run it
From your lesson folder, start this throwaway project. `-p` supplies a project name that groups its containers, network and volumes;
`up` creates/starts services, `-d` detaches, `--build` builds the web image. Keep the same project name for every command.

**Commands — folder: `your lesson folder`**
```powershell
docker compose -p code101-verify-08-two-service-project up -d --build
```
Expected output, **excerpt** (progress is longer):

**Captured output (2026-11-23; IDs, timings and timestamps vary):**
```text
#11 naming to docker.io/library/code101-verify-08-two-service-project-web:demo done
 Volume code101-verify-08-two-service-project_db_data Created 
 Volume code101-verify-08-two-service-project_db_data Created 
 Network code101-verify-08-two-service-project_default Created 
 Network code101-verify-08-two-service-project_default Created 
 Container code101-verify-08-two-service-project-db-1 Created 
 Container code101-verify-08-two-service-project-web-1 Created 
 Container code101-verify-08-two-service-project-db-1 Started 
 Container code101-verify-08-two-service-project-db-1 Healthy 
 Container code101-verify-08-two-service-project-web-1 Started
```
Check status; fields are name, state, health, ports. Web may briefly say starting until its first healthcheck; wait a few seconds and rerun this status command. This is not a failed startup:

**Commands — folder: `your lesson folder`**
```powershell
docker compose -p code101-verify-08-two-service-project ps --format "{{.Name}} | {{.State}} | {{.Health}} | {{.Ports}}"
```

**Captured output (2026-11-23; IDs, timings and timestamps vary):**
```text
code101-verify-08-two-service-project-db-1 | running | healthy | 5432/tcp
code101-verify-08-two-service-project-web-1 | running | starting | 127.0.0.1:8080->8000/tcp
```
Also check which services are running:

**Commands — folder: `your lesson folder`**
```powershell
docker compose -p code101-verify-08-two-service-project ps --services --status running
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
{"message": "Hello from the visitor counter", "visits": 1}
```
If the first request arrives before readiness, wait a few seconds and try again. Read web logs (the container's printed output, not a secret dump):

**Commands — folder: `your lesson folder`**
```powershell
docker compose -p code101-verify-08-two-service-project logs --no-color --tail 3 web
```

**Captured output (2026-11-23; IDs, timings and timestamps vary):**
```text
web-1  | Code101 API listening on 8000
web-1  | 172.18.0.1 - - [23/Nov/2026 06:19:00] "GET / HTTP/1.1" 200 -
```
Check Postgres acceptance inside its own container:

**Commands — folder: `your lesson folder`**
```powershell
docker compose -p code101-verify-08-two-service-project exec -T db pg_isready -U learner -d workshop
```

**Captured output (2026-11-23; IDs, timings and timestamps vary):**
```text
/run/postgresql:5432 - accepting connections
```
Check the API readiness route (this does not count as a visit):

**Commands — folder: `your lesson folder`**
```powershell
curl.exe -fsS http://127.0.0.1:8080/health
```

**Captured output (2026-11-23; IDs, timings and timestamps vary):**
```text
{"status": "ready"}
```
Preserve the data while removing the services:

**Commands — folder: `your lesson folder`**
```powershell
docker compose -p code101-verify-08-two-service-project down --remove-orphans
```

**Captured output (2026-11-23; IDs, timings and timestamps vary):**
```text
Container code101-verify-08-two-service-project-web-1 Stopping 
 Container code101-verify-08-two-service-project-web-1 Stopped 
 Container code101-verify-08-two-service-project-web-1 Removing 
 Container code101-verify-08-two-service-project-web-1 Removed 
 Container code101-verify-08-two-service-project-db-1 Stopping 
 Container code101-verify-08-two-service-project-db-1 Stopped 
 Container code101-verify-08-two-service-project-db-1 Removing 
 Container code101-verify-08-two-service-project-db-1 Removed 
 Network code101-verify-08-two-service-project_default Removing 
 Network code101-verify-08-two-service-project_default Removed
```

**Commands — folder: `your lesson folder`**
```powershell
docker compose -p code101-verify-08-two-service-project up -d
```

**Captured output (2026-11-23; IDs, timings and timestamps vary):**
```text
Network code101-verify-08-two-service-project_default Creating 
 Network code101-verify-08-two-service-project_default Creating 
 Network code101-verify-08-two-service-project_default Created 
 Network code101-verify-08-two-service-project_default Created 
 Container code101-verify-08-two-service-project-db-1 Creating 
 Container code101-verify-08-two-service-project-db-1 Created 
 Container code101-verify-08-two-service-project-web-1 Creating 
 Container code101-verify-08-two-service-project-web-1 Created 
 Container code101-verify-08-two-service-project-db-1 Starting 
 Container code101-verify-08-two-service-project-db-1 Started 
 Container code101-verify-08-two-service-project-db-1 Waiting 
 Container code101-verify-08-two-service-project-db-1 Healthy 
 Container code101-verify-08-two-service-project-web-1 Starting 
 Container code101-verify-08-two-service-project-web-1 Started
```
Request the counter again after it is ready:

**Commands — folder: `your lesson folder`**
```powershell
curl.exe -fsS http://127.0.0.1:8080/
```

**Captured output (2026-11-23; IDs, timings and timestamps vary):**
```text
{"message": "Hello from the visitor counter", "visits": 2}
```
The count is 2 rather than 1 because the named volume survived. Browser visits also increase it;
if you opened the page before the terminal probe, your numbers will be higher. Health requests do not increment it.
Look at the stored row from inside the database container (`psql` is Postgres's own text client; `-c` runs one SQL statement; `-T` avoids a terminal requirement):

**Commands — folder: `your lesson folder`**
```powershell
docker compose -p code101-verify-08-two-service-project exec -T db psql -U learner -d workshop -c "SELECT visits FROM counter"
```

Typical output (derived from the code, not captured; your number matches your last visit count):
```text
 visits 
--------
      2
(1 row)
```

Stop and remove this project when finished. **Warning:** `-v` deletes its declared named volumes and all data inside them.
For valuable data, omit -v and take a backup first. `--remove-orphans` also removes services from this project no longer present in the file.

**Commands — folder: `your lesson folder`**
```powershell
docker compose -p code101-verify-08-two-service-project down -v --remove-orphans
```

**Captured output (2026-11-23; IDs, timings and timestamps vary):**
```text
Container code101-verify-08-two-service-project-web-1 Stopping 
 Container code101-verify-08-two-service-project-web-1 Stopped 
 Container code101-verify-08-two-service-project-web-1 Removing 
 Container code101-verify-08-two-service-project-web-1 Removed 
 Container code101-verify-08-two-service-project-db-1 Stopping 
 Container code101-verify-08-two-service-project-db-1 Stopped 
 Container code101-verify-08-two-service-project-db-1 Removing 
 Container code101-verify-08-two-service-project-db-1 Removed 
 Volume code101-verify-08-two-service-project_db_data Removing 
 Network code101-verify-08-two-service-project_default Removing 
 Volume code101-verify-08-two-service-project_db_data Removed 
 Network code101-verify-08-two-service-project_default Removed
```
Remove just your built web image (the downloaded base images/build cache are separate):

**Commands — folder: `your lesson folder`**
```powershell
docker image rm code101-verify-08-two-service-project-web:demo
```

**Captured output (2026-11-23; IDs, timings and timestamps vary):**
```text
Untagged: code101-verify-08-two-service-project-web:demo
Deleted: sha256:f56e06a5d379445e2026c572448fde56b325ebc3036caa01f601c4aaf61f3ef8
```

## How it works
Compose waits for db acceptance, then starts web. Web has its own healthcheck that calls /health from inside the container on port 8000. The first request to / creates/increments a row and returns visits: 1; ordinary down/up preserves that row, so another visit becomes 2. The code opens a database connection for each request and commits successful updates. This is a small local demo: no authentication, TLS termination or production process management is claimed.

New terms for this lesson (also in the track glossary):

- **API**: A way for programs to exchange requests and responses; here, web addresses that return JSON.
- **JSON**: Named values written as text.
- **IDE**: Integrated development environment: an editor with programming and sometimes database tools.
- **healthcheck**: A command Docker runs repeatedly to see whether a service is ready (see lesson 07).
- **named volume**: Docker-managed storage that outlives containers; it holds the visit count.
- **persisted**: Saved so that it survives restarting the containers.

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
**Exercise:** make the project welcome library visitors by greeting them with `Welcome to the library`. Decide which files hold that setting. Keep /health free of side effects, retain the named volume, and keep the database private.
<details><summary>Solution</summary>

**File: `practice/.env`**
```dotenv
POSTGRES_USER=learner
POSTGRES_PASSWORD=local-demo-only
POSTGRES_DB=workshop
GREETING=Welcome to the library
```

**File: `practice/.env.example`**
```dotenv
POSTGRES_USER=learner
POSTGRES_PASSWORD=local-demo-only
POSTGRES_DB=workshop
GREETING=Welcome to the library
```
All other files are genuinely identical to the full Steps versions; keep their exact filenames and contents.
From practice repeat the same startup/status/logs/cleanup procedure in Run it: the only folder difference is practice,
and the same project name is reused after the original has been removed. Here are start and response for this exact solution:

**Commands — folder: `practice`**
```powershell
docker compose -p code101-verify-08-two-service-project up -d --build
```
Expected output, **excerpt** (progress is longer):

**Captured output (2026-11-23; IDs, timings and timestamps vary):**
```text
#11 naming to docker.io/library/code101-verify-08-two-service-project-web:demo done
 Volume code101-verify-08-two-service-project_db_data Created 
 Volume code101-verify-08-two-service-project_db_data Created 
 Network code101-verify-08-two-service-project_default Created 
 Network code101-verify-08-two-service-project_default Created 
 Container code101-verify-08-two-service-project-db-1 Created 
 Container code101-verify-08-two-service-project-web-1 Created 
 Container code101-verify-08-two-service-project-db-1 Started 
 Container code101-verify-08-two-service-project-db-1 Healthy 
 Container code101-verify-08-two-service-project-web-1 Started
```

**Commands — folder: `practice`**
```powershell
curl.exe -fsS http://127.0.0.1:8080/
```

**Captured output (2026-11-23; IDs, timings and timestamps vary):**
```text
{"message": "Welcome to the library", "visits": 1}
```
Check status and logs in practice with the identical commands from Run it (same project name).
Then clean up **from practice** using the exact final commands below:

**Commands — folder: `practice`**
```powershell
docker compose -p code101-verify-08-two-service-project down -v --remove-orphans
docker image rm code101-verify-08-two-service-project-web:demo
```

**Captured output (2026-11-23; IDs, timings and timestamps vary):**
```text
Container code101-verify-08-two-service-project-web-1 Stopping 
 Container code101-verify-08-two-service-project-web-1 Stopped 
 Container code101-verify-08-two-service-project-web-1 Removing 
 Container code101-verify-08-two-service-project-web-1 Removed 
 Container code101-verify-08-two-service-project-db-1 Stopping 
 Container code101-verify-08-two-service-project-db-1 Stopped 
 Container code101-verify-08-two-service-project-db-1 Removing 
 Container code101-verify-08-two-service-project-db-1 Removed 
 Volume code101-verify-08-two-service-project_db_data Removing 
 Network code101-verify-08-two-service-project_default Removing 
 Volume code101-verify-08-two-service-project_db_data Removed 
 Network code101-verify-08-two-service-project_default Removed
```

**Captured output (2026-11-23; IDs, timings and timestamps vary):**
```text
Untagged: code101-verify-08-two-service-project-web:demo
Deleted: sha256:aa273806cb93d9beedea95cd330a10a3eec7054068d0fc8cbe54bbe000200843
```
On macOS/Linux the Docker commands are identical; use curl instead of curl.exe. Ubuntu: sudo before Docker.
</details>


## Check yourself
1. Why does /health not increase visits?
   <details><summary>Answer</summary>Healthchecks run repeatedly and should not mutate business data.</details>
2. Which command destroys the count?
   <details><summary>Answer</summary>docker compose down -v deletes the named database volume.</details>
3. What database address does web use?
   <details><summary>Answer</summary>db on internal port 5432.</details>
4. How can you look at the stored count from your computer without publishing Postgres?
   <details><summary>Answer</summary>Run `psql` inside the db container with `docker compose exec`; no host port is needed.</details>

## Common mistakes
Rows marked typical message were not captured on the author machine. Never remove an unfamiliar container to fix a conflict.

| Error text | Cause | Fix |
|---|---|---|
| `Bind for 127.0.0.1:8080 failed: port is already allocated` | Another running container owns host port 8080 | Run `docker ps`; stop only your earlier container, or change host 8080 to 8081 (leave the container port unchanged). |
| `did not find expected key` | `ports` indented 3 spaces instead of 4 | Use spaces, align `ports` with `image` under `web`, restore the full file, then run `docker compose config --quiet` (no output means the file is valid). |
| `check if the path is correct and if the daemon is running` | No reachable engine | Start Docker Desktop and wait for **Engine running**; on Ubuntu run `sudo systemctl start docker`. |
| `no configuration file provided: not found` (typical message) | You ran `docker compose` in the wrong folder, one without `docker-compose.yml` | Move to your lesson folder (the `Set-Location` or `cd` line in Step 1) and repeat the command. |
| `env file` ... `.env not found: stat` ... `no such file or directory` (typical message) | `.env` is missing, for example only `.env.example` exists | Run the copy command from Step 4 (`Copy-Item .env.example .env` or `cp .env.example .env`), then run `up` again. |
| `relation "counter" does not exist` from `psql` (typical message) | You ran the `psql` command before the first request to `/` created the table | Run the `curl.exe` request to `/` once, then run the `psql` command again. |

## Best practice
Make readiness checks lightweight and side-effect free, and preserve valuable volumes during routine shutdown. Source: Docker Compose startup order https://docs.docker.com/compose/how-tos/startup-order/

## Next lesson
You have finished Docker 101. Continue with the Databases track for SQL and host IDE connections; this track leaves Postgres unexposed.

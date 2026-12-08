# Practice capstone: IoT telemetry ingestion and live dashboard

| Field | Value |
|-------|-------|
| Id | P08-iot-telemetry-dashboard |
| Level | 301 |
| Sprint length | 8 weeks, 90 hours in total (11 hours per week on average; section 13 gives each week's hours) |
| Prerequisites | Databases 101 (all 12 lessons) and [Databases 301 lesson 03 partitioning](../../../tutorials/databases/301-super-hero-to-legendary/phase-1-performance/03-partitioning.md); Docker 101 lessons 06 to 08; one backend language at 201 (Go 201, Python 201 or C# 201, see stacks); one front end at 201 (React 201 or Angular 201, lesson 06 OIDC login); Web 101 lessons 08, 09, 11 |
| Stacks (pick one) | **A** Go 1.27.4 + React 19.3.1; **B** Python 3.12+ with FastAPI + Angular 22.3.0; **C** ASP.NET Core (.NET 11.0.100) + Angular 22.3.0. Pinned versions in section 8.6 |
| Last updated | 2026-12-08 |

## 1. The brief

**Client:** *Greenfold Farms*, a vegetable grower with six greenhouses (`gh1` to `gh6`). Each greenhouse has 50 small sensor nodes on shaky Wi-Fi; each node measures air temperature, humidity, CO2 and soil moisture. Today a technician walks the rows twice a day with a clipboard. Last July a cooling fan failed on a Saturday and a whole crop of seedlings was lost before anyone noticed. Greenfold wants every reading stored, a live view of each greenhouse, **alerts** when conditions leave the safe range or when a sensor goes silent, and charts of the last day, month and year without the database growing forever.

**What you build:** a device simulator, an ingestion service that reads MQTT, a time-series store (PostgreSQL 17 with daily partitions), rollup and retention jobs, an alert engine, a REST and server-sent-events API, and a web dashboard. The system must keep working when devices send in bursts after a Wi-Fi outage, send old data, duplicates or garbage, or when the database is slow.

**What you have at the end (demoable):** start the stack, run 300 simulated devices, watch the dashboard update within 3 seconds, break a greenhouse's cooling and get exactly one alert and one recovery message, replay an outage burst of 100,800 readings without loss or memory growth, and show that raw data older than 30 days is dropped while its hourly rollups remain.

## 2. Goals and non-goals

**Learning goals**

- Design and operate a partitioned time-series schema and prove partition pruning with `EXPLAIN`.
- Build an at-least-once ingestion path: validation, batching, de-duplication, late data, manual acknowledgement.
- Maintain rollups that stay correct when late data arrives.
- Implement alerting with state, duration, hysteresis, de-duplication and "no data" detection.
- Apply backpressure and priority-based load shedding, and prove the behaviour with measurements.
- Push live updates to a browser with an authenticated, per-greenhouse stream.
- Authenticate devices and users separately and enforce least privilege on the broker, database and API.

**Non-goals**

- No real hardware, firmware, OTA updates or radio protocols; the simulator replaces them.
- No machine-learning anomaly detection, no multi-region or clustered broker or database, no mobile app.
- No TLS in the sprint (section 12 states what TLS would protect); no HTTP ingest endpoint.

## 3. Users and stories

| Persona | Description |
|---------|-------------|
| Greta, head grower (`viewer`) | Watches the live view; sees greenhouses `gh1` and `gh2` |
| Joao, technician (`technician`) | Gets alerts, acknowledges them; sees `gh1` and `gh3` |
| Mei, farm owner (`viewer`) | Looks at trends; sees all six greenhouses |
| Adam, admin (`admin`) | Registers devices, sets alert rules and retention; sees everything |
| Device simulator | Machine client that publishes readings |

| Id | Story | Requirements |
|----|-------|--------------|
| S1 | As Greta, I want a live grid of my greenhouses with the latest temperature, humidity, CO2 and soil moisture, so that I see problems at a glance. | R-15, R-16, R-21 |
| S2 | As Greta, I want a temperature chart for the last 24 hours that shows missing data as gaps, so that I can see the cooling failure pattern honestly. | R-10 |
| S3 | As Joao, I want an alert when greenhouse air temperature stays above 35 degrees Celsius for 5 minutes and one message when it recovers, so that I am not spammed. | R-12 |
| S4 | As Joao, I want an alert when a sensor has sent nothing for three intervals, so that I find dead batteries quickly. | R-13 |
| S5 | As Mei, I want month and year charts that load in under a second, so that I can review trends without waiting. | R-07, R-08, R-10 |
| S6 | As Adam, I want to register a device, get its credentials once, rotate them, and disable the device instantly if it is stolen, so that the data stays trustworthy. | R-19, R-20 |
| S7 | As a developer, I want an outage simulation that dumps 100,800 delayed readings at once and a reconnect storm, so that I know the system copes. | R-04, R-05, R-06, R-17, R-18 |
| S8 | As Mei, I want raw readings older than 30 days removed while the hourly summaries remain, so that storage stays small. | R-07, R-11 |
| S9 | As Greta, I want bad, duplicate and late readings to be handled without corrupting the charts, so that I can trust the numbers. | R-01, R-02, R-03, R-04, R-09 |
| S10 | As Joao, I want to acknowledge a firing alert with a note and see who acknowledged it and when. | R-14 |
| S11 | As Adam, I want to change alert rules and retention without a redeploy, with an audit trail. | R-23 |
| S12 | As a developer, I want pipeline metrics, so that I can see rejects, queue depth, write latency and rollup lag. | R-22 |

## 4. Decisions (all made for you)

| Decision | Choice | Why |
|----------|--------|-----|
| Ingestion protocol | MQTT 3.1.1, QoS 1, Mosquitto 2.1.4; no HTTP ingest | Broker-side persistence and protocol-level backpressure; one path to test |
| Storage engine | PostgreSQL 17 native declarative partitioning, one partition per UTC day | One fewer service than TimescaleDB, no licence questions, works with all three stacks; TimescaleDB is stretch goal 1 |
| De-duplication | Primary key `(device_id, metric_id, ts)` plus `INSERT ... ON CONFLICT DO NOTHING` | A unique key on a partitioned table must contain the partition key `ts`; this key also serves the chart queries, so no second index is needed |
| Foreign keys on `readings` and rollups | None | A foreign-key check per inserted row costs time and blocks partition maintenance; the ingest service validates device and metric against its registry cache |
| Batching | Flush at 1,000 readings or 250 ms, whichever comes first; one transaction; acknowledge to the broker after commit | Fewer round trips; the broker redelivers anything not acknowledged |
| Late-data window | 24 hours behind the receive time; 5 minutes ahead | Covers a day-long outage; limits partitions a write can touch |
| Rollup maintenance | Dirty-bucket queue tables written by ingest, drained every 30 seconds by the worker | Repairs late data within 1 minute without scanning raw data |
| Rollup resolutions | 1 minute (kept 90 days) and 1 hour (kept forever); raw kept 30 days | A farm-wide minute rollup is 1,728,000 rows per day; 90 days is enough for every chart that needs minute detail |
| Backpressure | Manual acknowledgement plus broker `max_inflight_messages 2000`; when the average duration of the last 3 batch writes reaches 1,000 ms the ingest service sheds `priority 2` metrics (acknowledged and counted, not stored) until that average is 500 ms or less; `air_temp_c` is never shed | Memory is bounded by the protocol; a slow database, not a mere burst, triggers shedding; the alert-critical metric survives |
| Live transport | Server-sent events (SSE) with single-use 30-second stream tickets | `EventSource` cannot send an `Authorization` header; tickets keep long-lived tokens out of URLs |
| Live data source | The API polls table `latest_reading` once per second for all clients and emits at most one event per device and metric per second | Coalescing on the server; no extra messaging component |
| Alert evaluation | Periodic every 10 seconds in the `worker`; threshold rules on the greenhouse mean, no-data rules per device | Simple, accurate to 10 seconds, and rules apply within 10 seconds of a change |
| Notification channel | A row in table `notification` plus a log line; no webhook | Nothing external to run; webhook is stretch goal 4 |
| Device identity | Username and password per device through the Mosquitto dynamic security plugin; 43-character random password shown once; the database stores no password | The broker stores only a hash; disable and rotate work at run time |
| Users and roles | Keycloak realm `p08`; realm roles `viewer`, `technician`, `admin`; greenhouse access in table `user_greenhouse_access` keyed by token `sub` | Keycloak 26 does not accept custom user attributes without extra user-profile configuration; a table is simpler to seed and test |
| Site entity | Dropped | There is one farm; `greenhouse` is the top entity |
| Process model | One codebase with three long-running processes (`ingest`, `api`, `worker`) plus a simulator; apps run on the host in weeks 1 to 6 and in containers from week 7 | Short edit-run loop first, then the packaged deployment |

## 5. Glossary

| Term | Meaning |
|------|---------|
| Reading | One measured value of one metric from one device at one time |
| Metric | A measured quantity: `air_temp_c`, `humidity_pct`, `co2_ppm`, `soil_moisture_pct` |
| Series | All readings of one metric of one device |
| Bucket | A fixed time slice (1 minute, 5 minutes, 1 hour, 1 day, aligned to UTC) |
| Rollup | Per bucket: minimum, maximum, sum and count of the readings in it |
| Partition | A child table holding one UTC day of a parent table |
| Dirty bucket | A rollup bucket whose raw data changed and must be recomputed |
| Late reading | A reading received more than 300 seconds after its device timestamp |
| QoS 1 | MQTT delivery guarantee "at least once": the receiver must acknowledge (PUBACK) |
| Session (MQTT) | Broker-side state for a client id (subscriptions, unacknowledged messages); persistent when clean session is false |
| Dynsec | Mosquitto dynamic security plugin: clients, roles and ACLs managed at run time |
| ACL | Access control list: which topics a client may publish or subscribe |
| Shedding | Deliberately dropping low-priority work under overload |
| Episode | One alert instance from first breach to resolution |
| Hysteresis | A gap between the trigger and recovery thresholds that prevents flapping |
| SSE | Server-sent events: a one-way HTTP stream of text events |
| JWT, JWKS, PKCE, OIDC | Signed access token; the public keys that verify it; proof key for code exchange; OpenID Connect login |
| NFR | Non-functional requirement (a measurable quality target) |

## 6. Requirements

Each acceptance test (AT) is written out in section 14.1 with real data. Priority is MoSCoW.

| Id | Requirement | Priority | AT |
|----|-------------|----------|----|
| R-01 | Devices publish readings with the documented payload (section 10.1); ingest stores every valid one with correct device, metric, value and timestamp | Must | AT-R01 |
| R-02 | Ingest validates every message, rejects bad ones with a reason from the fixed list (section 10.1) without stopping, and acknowledges them | Must | AT-R02 |
| R-03 | Duplicate readings are stored once | Must | AT-R03 |
| R-04 | Late and out-of-order readings up to 24 hours old are stored in the right partition and affect rollups; older ones are rejected with reason `too_old` | Must | AT-R04 |
| R-05 | Ingest writes in batches of up to 1,000 readings or 250 ms | Must | AT-R05 |
| R-06 | No data loss on ingest restart | Must | AT-R06 |
| R-07 | `readings` is partitioned by UTC day; a query for the last hour touches only the newest partition (or two when the hour spans midnight) | Must | AT-R07 |
| R-08 | Rollups for 1 minute and 1 hour with min, max, sum, count; values equal an on-demand calculation from raw data | Must | AT-R08 |
| R-09 | A late reading changes the affected rollup buckets within 5 minutes | Should | AT-R09 |
| R-10 | The series API picks its source and bucket size from the range (section 11.4) and returns at most `points` (default 1,000) points, and at least 60 for ranges from 1 hour to 41 days; p95 latency under 200 ms for one device and under 1 second for a greenhouse aggregate | Must | AT-R10 |
| R-11 | Retention: raw 30 days, 1-minute rollups 90 days, 1-hour rollups forever; a nightly job drops expired partitions without blocking queries | Must | AT-R11 |
| R-12 | Threshold alert rules with duration and hysteresis follow the state machine of section 11.5; one notification per transition into `firing` and into `resolved` | Must | AT-R12 |
| R-13 | "No data" alert: a device silent for 3 expected intervals fires within 60 seconds after those 3 intervals and resolves when data returns | Must | AT-R13 |
| R-14 | A technician or admin acknowledges a firing alert with a note; history shows who and when | Should | AT-R14 |
| R-15 | The dashboard shows a new reading within 3 seconds (p95) without reload, over SSE | Must | AT-R15 |
| R-16 | No device and metric tile receives more than 1 live update per second | Should | AT-R16 |
| R-17 | Backpressure and shedding as decided in section 4 | Must | AT-R17 |
| R-18 | Reconnect storm: 300 devices reconnecting in the same second recover within 60 seconds with no crash; the simulator's jittered mode keeps the peak connection rate at or below 100 per second | Should | AT-R18 |
| R-19 | Device registry: register, rotate credentials, disable and enable; a disabled device is kicked and refused at once and its readings are rejected within 60 seconds | Must | AT-R19 |
| R-20 | Per-device topic permissions: a device publishes only to its own topics and cannot subscribe | Must | AT-R20 |
| R-21 | User authentication and greenhouse scoping on REST and on the live stream; other greenhouses return 404 | Must | AT-R21 |
| R-22 | Pipeline metrics from every process (section 10.5) | Should | AT-R22 |
| R-23 | Admin can create, change and delete alert rules and change retention without redeploy; each change is audit-logged and effective within 60 seconds | Could | AT-R23 |

**Non-functional requirements** (reference machine: 4 or more CPU cores, 16 GB RAM, SSD; record yours in the benchmark report)

| Id | Requirement | Target and measurement | AT |
|----|-------------|------------------------|----|
| N-01 | Sustained ingest | 2,000 readings per second for 10 minutes, zero loss (rows stored equal readings acknowledged by the broker), p95 of stored time minus device timestamp under 2 seconds (histogram `p08_ingest_publish_to_stored_seconds`) | AT-N01 |
| N-02 | Burst absorption | 100,800 queued readings drain in under 5 minutes with zero rejected and zero lost | AT-N02 |
| N-03 | Storage report | Bytes per reading (raw heap plus index) and per rollup row measured on the 30-day fixture; one-year projection for 300 devices with 4 metrics at 10 seconds (3,784,320,000 raw rows) with and without retention | AT-N03 |
| N-04 | Alert latency | A threshold alert enters `firing` within 30 seconds after its `for_seconds` condition is met | AT-N04 |
| N-05 | Resources | All containers together under 6 GB of memory during N-01; every container has `mem_limit` | AT-N05 |
| N-06 | Time | Device timestamps are UTC; `received_at` is stored too; a timestamp more than 300 seconds ahead of the receive time is rejected as `future_timestamp`; more than 300 seconds behind marks the reading `quality = 1` | AT-N06 |

## 7. Architecture

**Diagram 1: system context.** Open [diagrams/01-context.drawio](diagrams/01-context.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it:
- Dashed grey boxes are people or machine clients; the blue box is what you build; the yellow box is the identity provider.
- Arrows are labelled with the interaction. Viewers, technician and admin reach the platform through the dashboard; the simulator publishes over MQTT; the platform delegates login to Keycloak.

**Diagram 2: containers.** Open [diagrams/02-containers.drawio](diagrams/02-containers.drawio) (same tools).

How to read it:
- Blue boxes are your code (`dashboard`, `api`, `ingest`, `worker`); yellow boxes are third-party containers (`broker`, `keycloak`); the green cylinder is `db`; the dashed box is the test tool `simulator`.
- Arrows are protocols: the simulator publishes MQTT QoS 1 to `broker`; `broker` delivers to `ingest`; `ingest`, `worker` and `api` use SQL; `api` sends dynamic-security commands to `broker` and fetches signing keys from `keycloak`; `dashboard` talks REST and SSE to `api` and logs in through `keycloak`.

**Diagram 3: local deployment.** Open [diagrams/05-deployment.drawio](diagrams/05-deployment.drawio).

How to read it:
- The left box lists host processes (browser, dashboard dev server, simulator); the right box is the Docker Compose project `p08` with its private network `p08-net`.
- Every published port is bound to `127.0.0.1` and shown as `host port to container port`. The diagram shows the final topology (from week 7). In weeks 1 to 6 you run `ingest`, `api` and `worker` as host processes listening on the same host ports (`API_LISTEN`, `INGEST_METRICS_LISTEN`, `WORKER_METRICS_LISTEN`); before you start the containers of week 7, stop the host processes so the ports are free.

**Components**

| Component | Runs as | Responsibility |
|-----------|---------|----------------|
| `simulator` | Host process | 300 virtual devices; modes in section 10.6 |
| `broker` | Container `eclipse-mosquitto:2.1.4-alpine` | Authenticates devices, enforces ACLs, keeps the ingest session, queues messages |
| `ingest` | Process `p08 ingest` | Subscribes, validates, de-duplicates, batches, writes, acknowledges, sheds |
| `db` | Container `postgres:17-alpine` | All data (section 9) |
| `worker` | Process `p08 worker` | Rollups, partition creation, retention, alert evaluation, notifications |
| `api` | Process `p08 api` | REST, SSE, admin, device registry (talks to the broker's dynamic security API) |
| `keycloak` | Container `quay.io/keycloak/keycloak:26.8.2` | Users, roles, OIDC |
| `dashboard` | Browser app, served by the dev server | Grid, charts, alerts, admin page |

**Diagram 4: ingest pipeline.** Open [diagrams/07-ingest-pipeline.drawio](diagrams/07-ingest-pipeline.drawio).

How to read it:
- Follow the arrows left to right: message, inbound queue, validity decision, shedding decision, batch, one database transaction, acknowledgement.
- Red boxes are the drop paths (rejected, shed) and the failure path (retry without acknowledgement; a data error splits the batch until the offending message is found, which is then rejected as `db_rejected`). Yellow diamonds are decisions; the labels `yes` and `no` name the outgoing arrow.
- Rejected and shed messages are acknowledged so the broker never redelivers them; a failed transaction is never acknowledged.

```mermaid
sequenceDiagram
    participant D as Device
    participant B as broker
    participant I as ingest
    participant P as db
    D->>B: PUBLISH farm/gh1-d001/telemetry (QoS 1)
    B-->>D: PUBACK (the broker now owns the message)
    B->>I: PUBLISH (session p08-ingest)
    I->>P: INSERT batch, upserts, COMMIT
    I-->>B: PUBACK (manual, after commit)
    Note over B,I: No PUBACK from ingest means redelivery after reconnect; duplicates are dropped by the primary key
```

## 8. Setup (follow top to bottom)

### 8.1 What to install

Accounts, API keys and cloud services: none.

| Tool | Version | Why | Install | Check (expected output) | Download |
|------|---------|-----|---------|-------------------------|----------|
| Docker Desktop (Linux containers) with Compose | Engine 29.9.3, Compose 5.7.0 | Runs `db`, `broker`, `keycloak` and later your apps | Windows: `winget install -e --id Docker.DockerDesktop` (run `wsl --install` first if asked). macOS: `brew install --cask docker-desktop`. Linux: install Docker Engine and the Compose plugin as in [Docker 101 lesson 01](../../../tutorials/docker/101-zero-to-hero/phase-1-containers/01-what-is-a-container.md) | `docker --version` prints `Docker version 29.9.3` (a later 29.x is fine); `docker compose version` prints `Docker Compose version v5.7.0` (a later 5.x is fine); `docker info` prints server details instead of an error | https://www.docker.com/products/docker-desktop/ |
| Git | 2.40 or newer | Version control | Windows: `winget install --id Git.Git -e --source winget`. macOS: `brew install git`. Debian and Ubuntu: `sudo apt install git` | `git --version` prints `git version 2.` followed by 40 or higher | https://git-scm.com/downloads |
| curl | 8.x | Calls to the API and Keycloak | Windows 10 and 11 include `curl.exe`; macOS and Linux include `curl` | Windows: `curl.exe --version`; macOS and Linux: `curl --version`; both print `curl 8.` | https://curl.se/download.html |
| jq (macOS and Linux only) | 1.7 or newer | Extracts the token from JSON | macOS: `brew install jq`. Debian and Ubuntu: `sudo apt install jq`. Windows: not needed, use `Invoke-RestMethod` | `jq --version` prints `jq-1.` | https://jqlang.org/download/ |
| Stack A: Go | 1.27.4 | Compiler for `ingest`, `api`, `worker`, `simulator` | Windows: `winget install --id GoLang.Go --exact`. macOS: `brew install go`. Linux: [Go 101 lesson 01](../../../tutorials/go/101-zero-to-hero/phase-1-foundations/01-hello-go.md) | `go version` prints `go version go1.27.4` followed by your OS and CPU | https://go.dev/dl/ |
| Stack B: Python | 3.12 or newer | Runs the app and simulator | Windows: `winget install --id Python.PythonInstallManager -e`. macOS: `brew install python`. Debian and Ubuntu: `sudo apt install python3 python3-venv` | `python --version` (`python3 --version` on macOS and Linux) prints `Python 3.12.` or higher | https://www.python.org/downloads/ |
| Stack C: .NET SDK | 11.0.100 | Builds the app and simulator | Windows: `winget install Microsoft.DotNet.SDK.11`. macOS: installer from the download page. Linux: scripted install in [C# 101 lesson 01](../../../tutorials/csharp/101-zero-to-hero/phase-1-foundations/01-hello-csharp.md) | `dotnet --version` prints `11.0.100` or higher | https://dotnet.microsoft.com/download/dotnet/11.0 |
| Stacks A, B, C: Node.js and npm | Node 26.13.1, npm 11.20.0 | Builds the dashboard | Windows: `winget install --id OpenJS.NodeJS.LTS --version 26.13.1 -e`. macOS and Linux: installer from the download page | `node --version` prints `v26.13.1`; `npm --version` prints `11.20.0` | https://nodejs.org/en/download |

Machine: 16 GB RAM, about 10 GB free disk. In Docker Desktop open Settings, Resources and allow at least 8 GB of memory (N-05 caps the stack under 6 GB).

### 8.2 Ports

All host ports are bound to `127.0.0.1` only.

| Port | Service | Variable in `.env` |
|------|---------|--------------------|
| 55432 | `db` (PostgreSQL) | `DB_PORT` |
| 18830 | `broker` (MQTT) | `MQTT_PORT` |
| 8280 | `keycloak` | `KEYCLOAK_PORT` |
| 8480 | `api` | `API_PORT` |
| 9101 | `ingest` metrics and health | `INGEST_METRICS_PORT` |
| 9103 | `worker` metrics and health | `WORKER_METRICS_PORT` |
| 5173 | Vite dev server (stack A) | none (Vite default) |
| 4200 | `ng serve` (stacks B and C) | none (Angular default) |

Find what holds a port: Windows `netstat -ano | findstr :55432` (the last column is the process id; stop it with `Stop-Process -Id <id>`); macOS and Linux `lsof -i :55432`. To move a service, change its variable in `.env`; also change the port inside the matching `*_LISTEN` variable for `API_PORT`, `INGEST_METRICS_PORT` and `WORKER_METRICS_PORT`, and inside `OIDC_ISSUER` and `OIDC_JWKS_URL` for `KEYCLOAK_PORT`; then restart.

### 8.3 Folder layout (all stacks)

Create a new empty Git repository `p08` anywhere outside the Code101 folder (`git init p08`) and use it as the working folder (`cd p08`) for every command below.

```text
p08/
  .env.example  .env (never committed)  .gitignore  .gitattributes
  compose.yaml            infrastructure: db, broker, keycloak
  compose.apps.yaml       ingest, api, worker (used from week 7)
  broker/mosquitto.conf  broker/bootstrap.sh
  keycloak/realm-p08.json
  db/init/0000_roles.sql 0001_core.sql 0002_partitions.sql 0003_seed.sql 0004_grants.sql   (later weeks add 0005_ and up)
  app/                    ingest, api, worker (stack specific, section 8.6), Dockerfile
  simulator/              virtual devices (stack specific); credentials.json (never committed)
  dashboard/              React or Angular app
  contracts/              payload.schema.json, openapi.yaml
  scripts/                smoke.ps1, smoke.sh
  docs/                   benchmark-report.md, as-built.md, owasp.md, backup-restore.md
```

`.gitignore` (full content):

```text
.env
simulator/credentials*.json
node_modules/
bin/
obj/
.venv/
__pycache__/
dist/
```

`.gitattributes` (full content; shell scripts and SQL must keep LF line endings or the containers cannot run them):

```text
*.sh text eol=lf
*.sql text eol=lf
```

### 8.4 Configuration files in full

Create each file with exactly this content.

**`.env.example`** (copy to `.env` with `Copy-Item .env.example .env` on Windows PowerShell or `cp .env.example .env` on macOS and Linux; the values are disposable and for local use only; never reuse them anywhere real):

```text
POSTGRES_DB=p08
POSTGRES_USER=p08_owner
POSTGRES_PASSWORD=p08_owner_local_only
KEYCLOAK_ADMIN=kcadmin
KEYCLOAK_ADMIN_PASSWORD=kcadmin_local_only
MOSQUITTO_DYNSEC_PASSWORD=dynsec_admin_local_only
MQTT_INGEST_PASSWORD=mqtt_ingest_local_only
MQTT_REGISTRY_PASSWORD=mqtt_registry_local_only
DB_PORT=55432
MQTT_PORT=18830
KEYCLOAK_PORT=8280
API_PORT=8480
INGEST_METRICS_PORT=9101
WORKER_METRICS_PORT=9103
DB_HOST=127.0.0.1
DB_NAME=p08
INGEST_DB_PASSWORD=ingest_db_local_only
API_DB_PASSWORD=api_db_local_only
WORKER_DB_PASSWORD=worker_db_local_only
MQTT_HOST=127.0.0.1
MQTT_INGEST_USER=ingest
MQTT_INGEST_CLIENT_ID=p08-ingest
MQTT_REGISTRY_USER=registry
OIDC_ISSUER=http://localhost:8280/realms/p08
OIDC_JWKS_URL=http://localhost:8280/realms/p08/protocol/openid-connect/certs
OIDC_AUDIENCE=p08-api
API_LISTEN=127.0.0.1:8480
INGEST_METRICS_LISTEN=127.0.0.1:9101
WORKER_METRICS_LISTEN=127.0.0.1:9103
CORS_ORIGINS=http://localhost:5173,http://localhost:4200
INGEST_BATCH_SIZE=1000
INGEST_BATCH_MAX_WAIT_MS=250
INGEST_SHED_ON_MS=1000
INGEST_SHED_OFF_MS=500
INGEST_REGISTRY_REFRESH_S=15
INGEST_TEST_WRITE_DELAY_MS=0
LOG_LEVEL=info
```

Which values you change: none. Keep every value as shown. The three `*_DB_PASSWORD` values must equal the passwords in `db/init/0000_roles.sql`; if you change one, change its twin.

| Variable | Used by | Meaning |
|----------|---------|---------|
| `POSTGRES_*` | `db` container | Database name, owner (superuser used only by the init scripts), owner password |
| `KEYCLOAK_ADMIN`, `KEYCLOAK_ADMIN_PASSWORD` | `keycloak` | Bootstrap admin of the Keycloak console at `http://localhost:8280` |
| `MOSQUITTO_DYNSEC_PASSWORD` | `broker` | Password of the broker's built-in `admin` user; at least 12 characters (the plugin refuses shorter ones) |
| `MQTT_INGEST_PASSWORD`, `MQTT_REGISTRY_PASSWORD` | `broker/bootstrap.sh`, `ingest`, `api` | Passwords of the broker users `ingest` and `registry` |
| `DB_PORT`, `MQTT_PORT`, `KEYCLOAK_PORT`, `API_PORT`, `INGEST_METRICS_PORT`, `WORKER_METRICS_PORT` | `compose.yaml`, `compose.apps.yaml` | Host ports (section 8.2) |
| `DB_HOST`, `DB_NAME`, `MQTT_HOST` | host-run apps | Where the apps find `db` and `broker` (`127.0.0.1` plus the host ports `DB_PORT` and `MQTT_PORT`); the container file overrides them with service names |
| `INGEST_DB_PASSWORD`, `API_DB_PASSWORD`, `WORKER_DB_PASSWORD` | apps | Passwords of the database roles `p08_ingest`, `p08_api`, `p08_worker`; an app picks the role named after its command (the simulator's `seed-history` and the commands `backfill-rollups`, `retention`, `ensure-partitions` use `p08_worker`) |
| `MQTT_INGEST_USER`, `MQTT_INGEST_CLIENT_ID`, `MQTT_REGISTRY_USER` | apps | Broker logins |
| `OIDC_ISSUER`, `OIDC_JWKS_URL`, `OIDC_AUDIENCE` | `api` | Expected token issuer (exact string), where to fetch signing keys, required audience |
| `API_LISTEN`, `INGEST_METRICS_LISTEN`, `WORKER_METRICS_LISTEN` | apps | Listen address `host:port` of each process |
| `CORS_ORIGINS` | `api` | Comma-separated browser origins allowed to call the API |
| `INGEST_BATCH_SIZE`, `INGEST_BATCH_MAX_WAIT_MS` | `ingest` | Batch policy (section 4); these values are also the defaults when a variable is unset |
| `INGEST_SHED_ON_MS`, `INGEST_SHED_OFF_MS` | `ingest` | Shedding starts when the average duration of the last 3 batch writes reaches the first value in milliseconds and stops when it is at or below the second; the shown values are the defaults when a variable is unset |
| `INGEST_REGISTRY_REFRESH_S` | `ingest` | Seconds between reloads of the device and metric registry; 15 when unset |
| `INGEST_TEST_WRITE_DELAY_MS` | `ingest` | Milliseconds of artificial delay added to each batch write; 0 in normal runs; used only by AT-R17 |
| `LOG_LEVEL` | apps | `debug`, `info`, `warn` or `error` |

**Load `.env` into the current terminal** (host-run apps read environment variables, and every new terminal needs this once):

- Windows PowerShell, in the `p08` folder:

```powershell
Get-Content .env | Where-Object { $_ -match '^[A-Za-z_]+=' } | ForEach-Object { $k, $v = $_ -split '=', 2; Set-Item -Path "Env:$k" -Value $v }
```

- macOS and Linux (bash or zsh), in the `p08` folder: `set -a; . ./.env; set +a`

Check: PowerShell `$env:DB_PORT` prints `55432`; bash `echo $DB_PORT` prints `55432`.

**`compose.yaml`** (full content):

```yaml
name: p08

services:
  db:
    image: postgres:17-alpine
    mem_limit: 1g
    shm_size: 256m
    command: ["postgres", "-c", "shared_buffers=256MB", "-c", "max_connections=60", "-c", "log_min_duration_statement=500"]
    environment:
      POSTGRES_DB: ${POSTGRES_DB}
      POSTGRES_USER: ${POSTGRES_USER}
      POSTGRES_PASSWORD: ${POSTGRES_PASSWORD}
    ports:
      - "127.0.0.1:${DB_PORT}:5432"
    volumes:
      - pg_data:/var/lib/postgresql/data
      - ./db/init:/docker-entrypoint-initdb.d:ro
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -h 127.0.0.1 -U $$POSTGRES_USER -d $$POSTGRES_DB"]
      interval: 3s
      timeout: 3s
      retries: 30
      start_period: 5s
    networks:
      - p08-net
  broker:
    image: eclipse-mosquitto:2.1.4-alpine
    mem_limit: 256m
    environment:
      MOSQUITTO_DYNSEC_PASSWORD: ${MOSQUITTO_DYNSEC_PASSWORD}
      MQTT_INGEST_PASSWORD: ${MQTT_INGEST_PASSWORD}
      MQTT_REGISTRY_PASSWORD: ${MQTT_REGISTRY_PASSWORD}
    ports:
      - "127.0.0.1:${MQTT_PORT}:1883"
    volumes:
      - ./broker/mosquitto.conf:/mosquitto/config/mosquitto.conf:ro
      - ./broker/bootstrap.sh:/bootstrap/bootstrap.sh:ro
      - broker_data:/mosquitto/data
    healthcheck:
      test: ["CMD-SHELL", "mosquitto_sub -h 127.0.0.1 -u admin -P \"$$MOSQUITTO_DYNSEC_PASSWORD\" -t '$$SYS/broker/uptime' -C 1 -W 5 > /dev/null"]
      interval: 5s
      timeout: 8s
      retries: 20
      start_period: 5s
    networks:
      - p08-net
  keycloak:
    image: quay.io/keycloak/keycloak:26.8.2
    command: ["start-dev", "--import-realm"]
    mem_limit: 1g
    environment:
      KC_BOOTSTRAP_ADMIN_USERNAME: ${KEYCLOAK_ADMIN}
      KC_BOOTSTRAP_ADMIN_PASSWORD: ${KEYCLOAK_ADMIN_PASSWORD}
      KC_HOSTNAME: http://localhost:${KEYCLOAK_PORT}
      KC_HOSTNAME_BACKCHANNEL_DYNAMIC: "true"
      KC_HEALTH_ENABLED: "true"
    ports:
      - "127.0.0.1:${KEYCLOAK_PORT}:8080"
    volumes:
      - ./keycloak/realm-p08.json:/opt/keycloak/data/import/realm-p08.json:ro
    healthcheck:
      test: ["CMD", "bash", "-c", "{ printf 'HEAD /health/ready HTTP/1.0\\r\\n\\r\\n' >&0; grep 'HTTP/1.0 200'; } 0<>/dev/tcp/127.0.0.1/9000"]
      interval: 5s
      timeout: 5s
      retries: 60
      start_period: 30s
    networks:
      - p08-net
networks:
  p08-net:
volumes:
  pg_data:
  broker_data:
```

Explanation, key by key:
- `name: p08` is the default Compose project name; the smoke test overrides it with `-p p08-smoke`. Containers, the network `p08-net` and the volumes `pg_data` and `broker_data` are prefixed with the project name, so `down` removes exactly them.
- `mem_limit` caps each container (N-05); if `keycloak` exits with code 137 (out of memory) raise it to `1536m`.
- `shm_size: 256m` gives Postgres enough shared memory for parallel queries (the Docker default of 64 MB can make large aggregates fail).
- The `db` `command` sets `shared_buffers`, a connection cap and logging of statements slower than 500 ms.
- `./db/init` is mounted into `/docker-entrypoint-initdb.d`: the files run in name order, once, when the volume is empty. To re-run them after editing, run `docker compose down -v` and start again.
- `broker` receives only the passwords it needs; `broker_data` keeps the dynamic-security file and the persistence file across restarts. The image's own default configuration allows anonymous access; the `mosquitto.conf` below replaces it.
- The `broker` healthcheck logs in as the built-in `admin` user and reads `$SYS/broker/uptime`; `$$` is Compose's escape for a literal `$`.
- `keycloak` runs in `start-dev` mode (development only) and imports `realm-p08.json` on first start; `KC_HOSTNAME` fixes the issuer to `http://localhost:8280`. Its healthcheck is the bash-only form from the Keycloak health-check guide (the image has no `curl`): it sends `HEAD /health/ready` to the management port 9000 (enabled by `KC_HEALTH_ENABLED`) and succeeds when the answer is `HTTP/1.0 200`.

**`broker/mosquitto.conf`** (full content):

```text
per_listener_settings false
listener 1883
allow_anonymous false
allow_zero_length_clientid false
plugin /usr/lib/mosquitto_dynamic_security.so
plugin_opt_config_file /mosquitto/data/dynamic-security.json
persistence true
persistence_location /mosquitto/data/
autosave_interval 10
persistent_client_expiration 7d
max_inflight_messages 2000
max_queued_messages 200000
message_size_limit 1024
sys_interval 10
log_dest stdout
```

| Key | Why |
|-----|-----|
| `per_listener_settings false` | One authentication and ACL setup for every listener, as the dynamic security documentation recommends; must be the first line |
| `listener 1883`, `allow_anonymous false` | One MQTT listener; nobody connects without a username and password |
| `allow_zero_length_clientid false` | Every client must name itself |
| `plugin`, `plugin_opt_config_file` | Loads the dynamic security plugin; with the file missing and `MOSQUITTO_DYNSEC_PASSWORD` set, the plugin creates it with a single user `admin` |
| `persistence`, `persistence_location`, `autosave_interval 10` | Queued messages and sessions survive a restart; saved every 10 seconds and on clean shutdown (a crash of the broker itself can lose up to 10 seconds; a broker crash is outside R-06) |
| `persistent_client_expiration 7d` | Removes sessions of clients that never return |
| `max_inflight_messages 2000` | At most 2,000 unacknowledged messages are outstanding to the ingest session; this bounds `ingest` memory (section 11.6) |
| `max_queued_messages 200000` | Messages beyond the in-flight window queue in the broker, up to 200,000 per client; above that the broker drops new messages silently |
| `message_size_limit 1024` | Payloads over 1,024 bytes never reach `ingest` |
| `sys_interval 10` | Publishes broker statistics under `$SYS` every 10 seconds |

**`broker/bootstrap.sh`** (full content; run once after the broker is healthy; it runs inside the broker container, where the passwords are already environment variables):

```sh
#!/bin/sh
ctrl() { mosquitto_ctrl -u admin -P "$MOSQUITTO_DYNSEC_PASSWORD" dynsec "$@"; }

ctrl setDefaultACLAccess publishClientSend deny
ctrl setDefaultACLAccess subscribe deny

ctrl createRole p08-device
ctrl addRoleACL p08-device publishClientSend 'farm/%u/telemetry' allow
ctrl addRoleACL p08-device publishClientSend 'farm/%u/status' allow

ctrl createRole p08-ingest
ctrl addRoleACL p08-ingest subscribeLiteral 'farm/+/telemetry' allow
ctrl addRoleACL p08-ingest subscribeLiteral 'farm/+/status' allow

ctrl createClient ingest -p "$MQTT_INGEST_PASSWORD"
ctrl addClientRole ingest p08-ingest

ctrl createClient registry -p "$MQTT_REGISTRY_PASSWORD"
ctrl addClientRole registry dynsec-admin

for n in 001 002 003 004 005; do
  ctrl createClient "gh1-d$n" -i "gh1-d$n" -p "gh1-d$n-local-only"
  ctrl addClientRole "gh1-d$n" p08-device
done
```

What it does, block by block:
- The two `setDefaultACLAccess` lines state the defaults explicitly: nobody may publish or subscribe unless a role allows it.
- Role `p08-device`: `%u` is replaced by the connecting user name, so device `gh1-d001` may publish only to `farm/gh1-d001/telemetry` and `farm/gh1-d001/status` (the last-will topic). No device role has a subscribe rule, so devices cannot subscribe to anything.
- Role `p08-ingest`: may subscribe to exactly the two filters `farm/+/telemetry` and `farm/+/status`.
- Clients `ingest` (role `p08-ingest`) and `registry` (role `dynsec-admin`, created by the plugin's default configuration; it only allows managing clients, groups and roles). `-p` sets the password (without it `mosquitto_ctrl` asks for one interactively and the script would hang). The `api` process logs in as `registry`.
- The loop creates five development devices `gh1-d001` to `gh1-d005` with the passwords `gh1-d001-local-only` for `gh1-d001`, `gh1-d002-local-only` for `gh1-d002`, and the same pattern for the other three; `-i` binds the client id to the user name (a device must connect with its own client id). Week 6 replaces these passwords by rotating credentials through the API.

Each command prints nothing when it succeeds; a failure prints a line such as `createClient: Error: Client already exists.` (typical message when you run the script a second time). The plugin's default configuration also creates the user `admin` (password `MOSQUITTO_DYNSEC_PASSWORD`, roles `super-admin`, `sys-observe`, `topic-observe`) that the script and the healthcheck use.

**`keycloak/realm-p08.json`** (full content):

```json
{
  "realm": "p08",
  "displayName": "P08 telemetry",
  "enabled": true,
  "sslRequired": "external",
  "registrationAllowed": false,
  "bruteForceProtected": true,
  "accessTokenLifespan": 300,
  "ssoSessionIdleTimeout": 1800,
  "ssoSessionMaxLifespan": 36000,
  "defaultSignatureAlgorithm": "RS256",
  "roles": {
    "realm": [
      { "name": "viewer", "description": "Reads dashboards of assigned greenhouses" },
      { "name": "technician", "description": "Viewer rights plus acknowledging alerts" },
      { "name": "admin", "description": "Technician rights plus devices, rules and retention" }
    ]
  },
  "clientScopes": [
    {
      "name": "basic",
      "protocol": "openid-connect",
      "attributes": { "include.in.token.scope": "false", "display.on.consent.screen": "false" },
      "protocolMappers": [
        {
          "name": "sub",
          "protocol": "openid-connect",
          "protocolMapper": "oidc-sub-mapper",
          "consentRequired": false,
          "config": { "access.token.claim": "true", "introspection.token.claim": "true" }
        }
      ]
    },
    {
      "name": "profile",
      "protocol": "openid-connect",
      "attributes": { "include.in.token.scope": "true", "display.on.consent.screen": "true" },
      "protocolMappers": [
        {
          "name": "username",
          "protocol": "openid-connect",
          "protocolMapper": "oidc-usermodel-attribute-mapper",
          "consentRequired": false,
          "config": {
            "user.attribute": "username",
            "claim.name": "preferred_username",
            "jsonType.label": "String",
            "access.token.claim": "true",
            "id.token.claim": "true",
            "userinfo.token.claim": "true",
            "introspection.token.claim": "true"
          }
        }
      ]
    },
    {
      "name": "roles",
      "protocol": "openid-connect",
      "attributes": { "include.in.token.scope": "false", "display.on.consent.screen": "false" },
      "protocolMappers": [
        {
          "name": "realm roles",
          "protocol": "openid-connect",
          "protocolMapper": "oidc-usermodel-realm-role-mapper",
          "consentRequired": false,
          "config": {
            "claim.name": "realm_access.roles",
            "jsonType.label": "String",
            "multivalued": "true",
            "access.token.claim": "true",
            "introspection.token.claim": "true"
          }
        }
      ]
    },
    {
      "name": "web-origins",
      "protocol": "openid-connect",
      "attributes": { "include.in.token.scope": "false", "display.on.consent.screen": "false" },
      "protocolMappers": [
        {
          "name": "allowed web origins",
          "protocol": "openid-connect",
          "protocolMapper": "oidc-allowed-origins-mapper",
          "consentRequired": false,
          "config": { "access.token.claim": "true", "introspection.token.claim": "true" }
        }
      ]
    },
    {
      "name": "p08-api-audience",
      "protocol": "openid-connect",
      "attributes": { "include.in.token.scope": "false", "display.on.consent.screen": "false" },
      "protocolMappers": [
        {
          "name": "p08-api-audience",
          "protocol": "openid-connect",
          "protocolMapper": "oidc-audience-mapper",
          "consentRequired": false,
          "config": {
            "included.client.audience": "p08-api",
            "id.token.claim": "false",
            "access.token.claim": "true",
            "introspection.token.claim": "true"
          }
        }
      ]
    }
  ],
  "clients": [
    {
      "clientId": "p08-dashboard",
      "name": "P08 dashboard (browser)",
      "enabled": true,
      "protocol": "openid-connect",
      "publicClient": true,
      "standardFlowEnabled": true,
      "implicitFlowEnabled": false,
      "directAccessGrantsEnabled": false,
      "serviceAccountsEnabled": false,
      "fullScopeAllowed": true,
      "redirectUris": ["http://localhost:5173/*", "http://localhost:4200/*"],
      "webOrigins": ["http://localhost:5173", "http://localhost:4200"],
      "attributes": {
        "pkce.code.challenge.method": "S256",
        "post.logout.redirect.uris": "http://localhost:5173/*##http://localhost:4200/*"
      },
      "defaultClientScopes": ["basic", "profile", "roles", "web-origins", "p08-api-audience"],
      "optionalClientScopes": []
    },
    {
      "clientId": "p08-api",
      "name": "P08 API (resource server)",
      "description": "Only the audience of access tokens. The API validates tokens; it never logs in with this client.",
      "enabled": true,
      "protocol": "openid-connect",
      "publicClient": false,
      "standardFlowEnabled": false,
      "implicitFlowEnabled": false,
      "directAccessGrantsEnabled": false,
      "serviceAccountsEnabled": false,
      "fullScopeAllowed": false,
      "defaultClientScopes": [],
      "optionalClientScopes": []
    },
    {
      "clientId": "p08-smoke",
      "name": "Scripts and tests only (password grant)",
      "description": "Used by the simulator, the smoke script and the acceptance tests. Never use the password grant in an app.",
      "enabled": true,
      "protocol": "openid-connect",
      "publicClient": true,
      "standardFlowEnabled": false,
      "implicitFlowEnabled": false,
      "directAccessGrantsEnabled": true,
      "serviceAccountsEnabled": false,
      "fullScopeAllowed": true,
      "defaultClientScopes": ["basic", "profile", "roles", "p08-api-audience"],
      "optionalClientScopes": []
    }
  ],
  "users": [
    {
      "id": "a1000000-0000-4000-8000-000000000001",
      "username": "greta",
      "email": "greta@p08.test",
      "emailVerified": true,
      "firstName": "Greta",
      "lastName": "Grower",
      "enabled": true,
      "credentials": [{ "type": "password", "value": "greta-local-fake", "temporary": false }],
      "realmRoles": ["viewer"]
    },
    {
      "id": "a1000000-0000-4000-8000-000000000002",
      "username": "joao",
      "email": "joao@p08.test",
      "emailVerified": true,
      "firstName": "Joao",
      "lastName": "Technician",
      "enabled": true,
      "credentials": [{ "type": "password", "value": "joao-local-fake", "temporary": false }],
      "realmRoles": ["technician"]
    },
    {
      "id": "a1000000-0000-4000-8000-000000000003",
      "username": "mei",
      "email": "mei@p08.test",
      "emailVerified": true,
      "firstName": "Mei",
      "lastName": "Owner",
      "enabled": true,
      "credentials": [{ "type": "password", "value": "mei-local-fake", "temporary": false }],
      "realmRoles": ["viewer"]
    },
    {
      "id": "a1000000-0000-4000-8000-000000000004",
      "username": "adam",
      "email": "adam@p08.test",
      "emailVerified": true,
      "firstName": "Adam",
      "lastName": "Admin",
      "enabled": true,
      "credentials": [{ "type": "password", "value": "adam-local-fake", "temporary": false }],
      "realmRoles": ["admin"]
    }
  ]
}
```

Key by key:
- `accessTokenLifespan: 300` means access tokens expire after 5 minutes; the stream closes with the token (section 10.4).
- Scope `basic` adds `sub`; `profile` adds `preferred_username`; `roles` adds the realm roles as `realm_access.roles`; `web-origins` allows the dashboard origins; `p08-api-audience` adds `p08-api` to the token's `aud` claim, which the API requires.
- Client `p08-dashboard` is a public client using the authorization code flow with PKCE (S256) and exact redirect URIs for both dev servers; it cannot use the password grant. Client `p08-api` only exists as an audience. Client `p08-smoke` allows the password grant for scripts and tests only.
- The four users have fixed ids so that `db/init/0003_seed.sql` can reference them; each has first name, last name and email because Keycloak 26 otherwise asks for account updates at login and the password grant fails. The passwords are fake and local.
- Keep every value. `sslRequired: external` allows plain HTTP from `localhost` and private networks; this is a development setting.

**`db/init/0000_roles.sql`** (full content):

```sql
CREATE ROLE p08_ingest LOGIN PASSWORD 'ingest_db_local_only';
CREATE ROLE p08_api LOGIN PASSWORD 'api_db_local_only';
CREATE ROLE p08_worker LOGIN PASSWORD 'worker_db_local_only';
ALTER ROLE p08_ingest SET statement_timeout = '30s';
ALTER ROLE p08_api SET statement_timeout = '10s';
ALTER ROLE p08_worker SET statement_timeout = '600s';
ALTER DATABASE p08 SET timezone TO 'UTC';
GRANT USAGE ON SCHEMA public TO p08_ingest, p08_api;
GRANT USAGE, CREATE ON SCHEMA public TO p08_worker;
```

- Three login roles, one per process, so each gets only the privileges of section 9.5. `p08_worker` may create objects in the schema because it owns and partitions `readings` and `rollup_1m`.
- Statement timeouts cap runaway queries (10 seconds for the API protects against expensive charts).
- `ALTER DATABASE ... SET timezone` makes every new session UTC; all timestamps in this project are UTC.

### 8.5 Start the infrastructure and confirm it works

1. Complete 8.1 to 8.4 (all files created, `.env` copied and loaded).
2. In the `p08` folder run `docker compose up -d --wait`. The first run downloads images (about 1 GB) and takes 1 to 3 minutes. Expected: the last lines say `Container p08-db-1  Healthy`, `Container p08-broker-1  Healthy`, `Container p08-keycloak-1  Healthy`. The database starts with only the roles; week 1 adds the tables.
3. Run the broker bootstrap (it must run after the broker is healthy), on every OS: `docker compose exec broker sh /bootstrap/bootstrap.sh`. Expected: no output.
4. Confirm the broker users exist: `docker compose exec broker sh -c 'mosquitto_ctrl -u admin -P "$MOSQUITTO_DYNSEC_PASSWORD" dynsec listClients'`. Expected: eight names, one per line (`admin`, `ingest`, `registry`, `gh1-d001` to `gh1-d005`), in any order.
5. Confirm anonymous access is refused: `docker compose exec broker mosquitto_pub -h 127.0.0.1 -t farm/test -m x`. Expected (typical): `Connection error: Connection Refused: not authorised.`
6. Confirm Keycloak imported the realm: open `http://localhost:8280/realms/p08/.well-known/openid-configuration` in a browser. Expected: JSON that contains `"issuer":"http://localhost:8280/realms/p08"`.
7. Get a token and decode it. Windows PowerShell:

```powershell
$body = @{ grant_type = 'password'; client_id = 'p08-smoke'; username = 'greta'; password = 'greta-local-fake' }
$token = (Invoke-RestMethod -Method Post -Uri "http://localhost:$env:KEYCLOAK_PORT/realms/p08/protocol/openid-connect/token" -Body $body).access_token
$payload = $token.Split('.')[1].Replace('-', '+').Replace('_', '/'); while ($payload.Length % 4) { $payload += '=' }
[Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($payload))
```

   macOS and Linux:

```bash
TOKEN=$(curl -s -d grant_type=password -d client_id=p08-smoke -d username=greta -d password=greta-local-fake "http://localhost:$KEYCLOAK_PORT/realms/p08/protocol/openid-connect/token" | jq -r .access_token)
echo "$TOKEN" | cut -d. -f2 | tr '_-' '/+' | base64 -d 2>/dev/null | jq .
```

   Expected: a JSON object with `"iss":"http://localhost:8280/realms/p08"`, an `"aud"` that contains `p08-api`, `"sub":"a1000000-0000-4000-8000-000000000001"`, `"preferred_username":"greta"` and a `"realm_access"` object whose `roles` list contains `viewer` (Keycloak adds default roles such as `offline_access`; only `viewer`, `technician` and `admin` matter).
8. Common failures: `port is already allocated` (section 8.2); `Container ... exited (137)` (raise that container's `mem_limit`); `createClient: Error: Client already exists.` (bootstrap already ran); a bootstrap that fails with `$'\r': command not found` (the file has Windows line endings: save it with LF endings and keep `.gitattributes`).
9. Clean up when you stop working: `docker compose down -v --remove-orphans`. Check: `docker ps -a --filter "name=p08"` lists no container, `docker volume ls --filter "name=p08"` lists no volume, `docker network ls --filter "name=p08"` lists no network.

### 8.6 Stack scaffolds and pinned versions

Pick one stack. Every stack builds one executable with the commands of section 10.7 and a separate simulator. Create the folders first: Windows PowerShell `New-Item -ItemType Directory app, simulator`; macOS and Linux `mkdir app simulator`.

**Stack A: Go + React**

| Package | Version | Why |
|---------|---------|-----|
| Go | 1.27.4 | language; HTTP server, SSE and JSON from the standard library |
| `github.com/eclipse/paho.mqtt.golang` | v1.5.2 | MQTT client; `SetAutoAckDisabled(true)` and `message.Ack()` give manual acknowledgement |
| `github.com/jackc/pgx/v5` | v5.13.0 | PostgreSQL driver and pool |
| `github.com/golang-jwt/jwt/v5` | v5.3.1 | JWT validation |
| `github.com/MicahParks/keyfunc/v3` | v3.9.2 | JWKS key lookup for `jwt/v5` |
| `github.com/prometheus/client_golang` | v1.25.0 | `/metrics` |
| React, `react-dom` | 19.3.1 | UI |
| `react-router` | 8.5.2 | routes |
| `react-oidc-context`, `oidc-client-ts` | 3.3.1, 3.5.0 | OIDC login with PKCE |
| `uplot` | 1.6.32 | time-series chart |
| TypeScript, create-vite | 5.9.3, 9.3.4 | tooling, scaffold |

Scaffold (in `p08`; the commands are the same on every OS):

```text
cd app
go mod init p08
go get github.com/eclipse/paho.mqtt.golang@v1.5.2 github.com/jackc/pgx/v5@v5.13.0 github.com/golang-jwt/jwt/v5@v5.3.1 github.com/MicahParks/keyfunc/v3@v3.9.2 github.com/prometheus/client_golang@v1.25.0
cd ../simulator
go mod init p08sim
go get github.com/eclipse/paho.mqtt.golang@v1.5.2 github.com/jackc/pgx/v5@v5.13.0
cd ..
npm create vite@9.3.4 dashboard -- --template react-ts --no-interactive
cd dashboard
npm install --save-exact react@19.3.1 react-dom@19.3.1 react-router@8.5.2 react-oidc-context@3.3.1 oidc-client-ts@3.5.0 uplot@1.6.32
npm install --save-exact --save-dev typescript@5.9.3
```

Layout: `app/cmd/p08/main.go` (command dispatch), `app/internal/{ingest,api,worker,store,auth,metrics,config}`, `simulator/main.go`. Run from `app`: `go run ./cmd/p08 ingest`. Dashboard: `npm run dev` (port 5173). Checks: `go build ./...` in `app` prints nothing; `npm run build` in `dashboard` ends with `built in`.

**Stack B: Python + Angular**

| Package | Version | Why |
|---------|---------|-----|
| Python | 3.12 or newer (container image `python:3.14.10-slim-trixie`) | language |
| `fastapi` | 0.165.0 | REST, SSE through `StreamingResponse` |
| `uvicorn` | 0.54.0 | ASGI server |
| `psycopg[binary]`, `psycopg-pool` | 3.3.9, 3.3.3 | PostgreSQL driver (async) and pool |
| `paho-mqtt` | 2.2.0 | MQTT client; `Client(..., manual_ack=True)` and `client.ack(mid, qos)` |
| `PyJWT[crypto]` | 2.15.1 | JWT and JWKS (`PyJWKClient`) |
| `pydantic-settings` | 2.16.3 | environment configuration |
| `prometheus-client` | 0.26.0 | `/metrics` |
| Angular packages, CLI | 22.3.0 | UI |
| `angular-oauth2-oidc` | 22.0.2 | OIDC login with PKCE |
| `rxjs` | 7.8.2 | Angular streams |
| `uplot` | 1.6.32 | time-series chart |

Create `app/requirements.txt` with this content:

```text
fastapi==0.165.0
uvicorn==0.54.0
psycopg[binary]==3.3.9
psycopg-pool==3.3.3
paho-mqtt==2.2.0
PyJWT[crypto]==2.15.1
pydantic-settings==2.16.3
prometheus-client==0.26.0
```

Scaffold (in `p08`):

1. `python -m venv .venv` (`python3 -m venv .venv` on macOS and Linux).
2. Activate it: Windows PowerShell `.venv\Scripts\Activate.ps1`; macOS and Linux `source .venv/bin/activate`. The prompt now starts with `(.venv)`.
3. `pip install -r app/requirements.txt`. Check: `python -c "import fastapi, psycopg, paho.mqtt.client"` prints nothing.
4. `npx --yes -p @angular/cli@22.3.0 ng new dashboard --routing --style=css --ssr=false --skip-git --skip-tests --package-manager=npm --defaults`
5. `cd dashboard` then `npm install --save-exact angular-oauth2-oidc@22.0.2 uplot@1.6.32`

Layout: `app/p08/__main__.py` (command dispatch), `app/p08/{ingest,api,worker,store,auth,metrics,config}.py`, `simulator/p08sim/__main__.py`. Run from `app`: `python -m p08 ingest`. Dashboard: `npx ng serve` (port 4200). Check: `npx ng build` in `dashboard` ends with `Application bundle generation complete`.

**Stack C: ASP.NET Core + Angular**

| Package | Version | Why |
|---------|---------|-----|
| .NET SDK, target `net11.0` | 11.0.100 | language and runtime |
| `MQTTnet` | 5.2.0.1603 | MQTT client; set `AutoAcknowledge = false` on the received-message event arguments and call `AcknowledgeAsync` |
| `Npgsql` | 11.0.0 | PostgreSQL driver and data source |
| `Microsoft.AspNetCore.Authentication.JwtBearer` | 11.0.0 | JWT validation and JWKS |
| `prometheus-net.AspNetCore` | 8.2.1 | `/metrics` |
| Angular, `angular-oauth2-oidc`, `rxjs`, `uplot` | as stack B | dashboard |

Scaffold (in `p08`; the commands are the same on every OS):

```text
dotnet new web -o app -f net11.0 -n P08.App
dotnet add app package MQTTnet --version 5.2.0.1603
dotnet add app package Npgsql --version 11.0.0
dotnet add app package Microsoft.AspNetCore.Authentication.JwtBearer --version 11.0.0
dotnet add app package prometheus-net.AspNetCore --version 8.2.1
dotnet new console -o simulator -f net11.0 -n P08.Sim
dotnet add simulator package MQTTnet --version 5.2.0.1603
dotnet add simulator package Npgsql --version 11.0.0
npx --yes -p @angular/cli@22.3.0 ng new dashboard --routing --style=css --ssr=false --skip-git --skip-tests --package-manager=npm --defaults
cd dashboard
npm install --save-exact angular-oauth2-oidc@22.0.2 uplot@1.6.32
```

Layout: `app/Program.cs` (command dispatch), `app/{Ingest,Api,Worker,Store,Auth,Metrics}/`, `simulator/Program.cs`. Run: `dotnet run --project app -- ingest`. Dashboard: `npx ng serve` (port 4200). Checks: `dotnet build app` ends with `Build succeeded.`; `npx ng build` as in stack B.

**Dockerfile requirements** (`app/Dockerfile`, used from week 7; model it on [Docker 201 lesson 01](../../../tutorials/docker/201-hero-to-super-hero/phase-1-better-images/01-multi-stage-builds.md)): multi-stage build; the final stage runs as a non-root user (UID 10001); `ENTRYPOINT` is the application executable so that the Compose `command` is only the subcommand (`ingest`, `api`, `worker`); a `HEALTHCHECK` that runs the executable's `healthcheck` subcommand (interval 10 s, timeout 3 s, retries 3, start period 15 s); no secrets and no `.env` in the image (list `.env` in `.dockerignore`). Stack B copies `requirements.txt` and installs it in the build stage.

**`compose.apps.yaml`** (full content; used as `docker compose -f compose.yaml -f compose.apps.yaml ...` from week 7):

```yaml
services:
  ingest:
    build: ./app
    command: ["ingest"]
    mem_limit: 512m
    stop_grace_period: 20s
    depends_on:
      db:
        condition: service_healthy
      broker:
        condition: service_healthy
    environment:
      DB_HOST: db
      DB_PORT: "5432"
      DB_NAME: ${POSTGRES_DB}
      INGEST_DB_PASSWORD: ${INGEST_DB_PASSWORD}
      MQTT_HOST: broker
      MQTT_PORT: "1883"
      MQTT_INGEST_USER: ${MQTT_INGEST_USER}
      MQTT_INGEST_PASSWORD: ${MQTT_INGEST_PASSWORD}
      MQTT_INGEST_CLIENT_ID: ${MQTT_INGEST_CLIENT_ID}
      INGEST_METRICS_LISTEN: 0.0.0.0:9101
      INGEST_TEST_WRITE_DELAY_MS: ${INGEST_TEST_WRITE_DELAY_MS}
      LOG_LEVEL: ${LOG_LEVEL}
      HEALTH_URL: http://127.0.0.1:9101/readyz
    ports:
      - "127.0.0.1:${INGEST_METRICS_PORT}:9101"
    networks:
      - p08-net
  api:
    build: ./app
    command: ["api"]
    mem_limit: 512m
    depends_on:
      db:
        condition: service_healthy
      broker:
        condition: service_healthy
      keycloak:
        condition: service_healthy
    environment:
      DB_HOST: db
      DB_PORT: "5432"
      DB_NAME: ${POSTGRES_DB}
      API_DB_PASSWORD: ${API_DB_PASSWORD}
      MQTT_HOST: broker
      MQTT_PORT: "1883"
      MQTT_REGISTRY_USER: ${MQTT_REGISTRY_USER}
      MQTT_REGISTRY_PASSWORD: ${MQTT_REGISTRY_PASSWORD}
      OIDC_ISSUER: http://localhost:${KEYCLOAK_PORT}/realms/p08
      OIDC_JWKS_URL: http://keycloak:8080/realms/p08/protocol/openid-connect/certs
      OIDC_AUDIENCE: ${OIDC_AUDIENCE}
      API_LISTEN: 0.0.0.0:8080
      CORS_ORIGINS: ${CORS_ORIGINS}
      LOG_LEVEL: ${LOG_LEVEL}
      HEALTH_URL: http://127.0.0.1:8080/healthz
    ports:
      - "127.0.0.1:${API_PORT}:8080"
    networks:
      - p08-net
  worker:
    build: ./app
    command: ["worker"]
    mem_limit: 512m
    stop_grace_period: 20s
    depends_on:
      db:
        condition: service_healthy
    environment:
      DB_HOST: db
      DB_PORT: "5432"
      DB_NAME: ${POSTGRES_DB}
      WORKER_DB_PASSWORD: ${WORKER_DB_PASSWORD}
      WORKER_METRICS_LISTEN: 0.0.0.0:9103
      LOG_LEVEL: ${LOG_LEVEL}
      HEALTH_URL: http://127.0.0.1:9103/healthz
    ports:
      - "127.0.0.1:${WORKER_METRICS_PORT}:9103"
    networks:
      - p08-net
```

Inside the Compose network the apps reach `db` on 5432 and `broker` on 1883 by service name; the issuer stays `http://localhost:8280/realms/p08` (what the browser sees) while the signing keys are fetched from `http://keycloak:8080/...`. `stop_grace_period: 20s` gives `ingest` and `worker` time to flush (section 11.1, step 9).

## 9. Data model

**Diagram 5: telemetry and registry tables.** Open [diagrams/03-data-model.drawio](diagrams/03-data-model.drawio).

How to read it:
- Each box is a table with its columns; `PK` marks primary-key columns, `FK` a foreign key, `UQ` a unique column.
- Blue boxes are registry tables, green boxes are time-series tables, yellow boxes are job queues. Solid arrows are foreign keys; dashed arrows are logical references without a foreign key (decision in section 4).
- Labels give the cardinality, for example `1 : 1..* devices` means one greenhouse has one or more devices. `readings` and `rollup_1m` show their daily partitioning in the title.

**Diagram 6: alerting, access and admin tables.** Open [diagrams/04-data-model-alerts.drawio](diagrams/04-data-model-alerts.drawio).

How to read it:
- Green boxes are alerting tables; blue boxes are registry or admin tables; `metric`, `greenhouse` and `device` are repeated as references to diagram 5.
- `alert_rule` produces many `alert_instance` rows (episodes); an episode has at most two `notification` rows (`firing`, `resolved`). `user_greenhouse_access.user_sub` is a Keycloak user id and has no foreign key.

All timestamps are `timestamptz` in UTC. Text columns are UTF-8. Identity columns are `GENERATED ALWAYS AS IDENTITY`.

### 9.1 Registry tables (migration `0001_core.sql`)

| Table | Column | Type | Null | Default | Rule |
|-------|--------|------|------|---------|------|
| `greenhouse` | `id` | smallint | no | | primary key |
| | `code` | text | no | | unique; check `code ~ '^gh[1-9]$'` |
| | `name` | text | no | | check length 1 to 60 |
| `metric` | `id` | smallint | no | | primary key |
| | `code` | text | no | | unique |
| | `unit` | text | no | | |
| | `min_value`, `max_value` | real | no | | check `min_value < max_value`; inclusive physical range |
| | `priority` | smallint | no | | check in (1, 2); 1 is never shed |
| `device` | `id` | integer | no | identity | primary key |
| | `code` | text | no | | unique; check `code ~ '^gh[1-9]-d[0-9]{3}$'`; the digit after `gh` equals the greenhouse code |
| | `greenhouse_id` | smallint | no | | foreign key to `greenhouse(id)` ON DELETE RESTRICT |
| | `status` | text | no | `'active'` | check in (`active`, `disabled`) |
| | `firmware` | text | yes | | check length at most 32 |
| | `expected_interval_s` | smallint | no | 10 | check between 1 and 3600 |
| | `created_at` | timestamptz | no | `now()` | |
| | `disabled_at` | timestamptz | yes | | check `(status = 'disabled') = (disabled_at IS NOT NULL)` |
| `device_status` | `device_id` | integer | no | | primary key; foreign key to `device(id)` ON DELETE CASCADE |
| | `last_seen_at` | timestamptz | yes | | newest `received_at` of any stored or duplicate reading of the device |
| | `connection` | text | no | `'unknown'` | check in (`online`, `offline`, `unknown`) |
| | `connection_changed_at` | timestamptz | yes | | |
| `user_greenhouse_access` | `user_sub` | uuid | no | | part of primary key (Keycloak user id) |
| | `greenhouse_id` | smallint | no | | part of primary key; foreign key to `greenhouse(id)` ON DELETE CASCADE |

Index `device_greenhouse_idx` on `device (greenhouse_id, code)`: serves "all devices of a greenhouse ordered by code" (`latest`, greenhouse series, device list).

### 9.2 Time-series tables

| Table | Column | Type | Null | Default | Rule |
|-------|--------|------|------|---------|------|
| `readings` (migration `0001_core.sql`) | `device_id` | integer | no | | part of primary key; no foreign key |
| | `metric_id` | smallint | no | | part of primary key; no foreign key |
| | `ts` | timestamptz | no | | part of primary key; device timestamp, millisecond precision; partition key |
| | `value` | real | no | | |
| | `received_at` | timestamptz | no | | ingest receive time |
| | `seq` | integer | no | | device counter, informational |
| | `quality` | smallint | no | 0 | check in (0, 1): 0 normal, 1 late (received more than 300 s after `ts`) |
| `latest_reading` (0001) | `device_id` | integer | no | | part of primary key; foreign key to `device(id)` ON DELETE CASCADE |
| | `metric_id` | smallint | no | | part of primary key; foreign key to `metric(id)` |
| | `ts`, `value`, `received_at` | timestamptz, real, timestamptz | no | | newest reading by `ts` |
| `rollup_1m` (migration `0005_rollups.sql`) | `device_id` | integer | no | | part of primary key; no foreign key |
| | `metric_id` | smallint | no | | part of primary key |
| | `bucket_start` | timestamptz | no | | part of primary key; minute aligned; partition key |
| | `min_value`, `max_value` | real | no | | check `min_value <= max_value` |
| | `sum_value` | double precision | no | | |
| | `sample_count` | integer | no | | check `> 0` |
| `rollup_1h` (0005) | same columns as `rollup_1m` | | | | `bucket_start` hour aligned; not partitioned |
| `rollup_dirty_1m` (0005) | `device_id`, `metric_id`, `bucket_start` | integer, smallint, timestamptz | no | | primary key of all three |
| | `marked_at` | timestamptz | no | `now()` | |
| `rollup_dirty_1h` (0005) | same columns as `rollup_dirty_1m` | | | | `bucket_start` hour aligned |

Partitioning: `readings` is `PARTITION BY RANGE (ts)` with one partition per UTC day named `readings_YYYYMMDD` for `[00:00:00 of that day, 00:00:00 of the next day)`. `rollup_1m` is `PARTITION BY RANGE (bucket_start)` with partitions `rollup_1m_YYYYMMDD`. There is no default partition (it would block `DETACH ... CONCURRENTLY` and hide missing partitions). Both parents and all their partitions are owned by role `p08_worker`.

Indexes: only the primary keys listed above, plus `latest_reading_received_at_idx` on `latest_reading (received_at)` (serves the stream poll `WHERE received_at > watermark`). The primary key `(device_id, metric_id, ts)` serves three queries: the duplicate check of `ON CONFLICT`, the recompute of one bucket (`device_id = $1 AND metric_id = $2 AND ts >= $3 AND ts < $4`), and raw range reads. An extra index on `ts` or `received_at` is not allowed: it would cost insert speed and disk on the largest table.

`readings` upsert contract for `latest_reading`: `INSERT ... ON CONFLICT (device_id, metric_id) DO UPDATE SET ts = excluded.ts, value = excluded.value, received_at = excluded.received_at WHERE excluded.ts > latest_reading.ts`.

### 9.3 Alerting, retention and audit tables

| Table | Column | Type | Null | Default | Rule |
|-------|--------|------|------|---------|------|
| `alert_rule` (migration `0006_alerts.sql`) | `id` | integer | no | identity | primary key |
| | `name` | text | no | | unique; length 1 to 80 |
| | `kind` | text | no | | check in (`threshold`, `no_data`) |
| | `greenhouse_id` | smallint | yes | | foreign key to `greenhouse(id)` ON DELETE RESTRICT; null means all greenhouses |
| | `metric_id` | smallint | yes | | foreign key to `metric(id)` ON DELETE RESTRICT |
| | `operator` | text | yes | | check in (`gt`, `lt`) |
| | `threshold`, `hysteresis` | double precision | yes | | `hysteresis >= 0` |
| | `for_seconds`, `recover_seconds` | integer | yes | | check between 0 and 86400 |
| | `missed_intervals` | smallint | yes | | check between 1 and 100 |
| | `severity` | text | no | | check in (`warning`, `critical`) |
| | `enabled` | boolean | no | true | |
| | `created_at`, `updated_at` | timestamptz | no | `now()` | |
| | (table check) | | | | `threshold` rules need `metric_id`, `operator`, `threshold`, `hysteresis`, `for_seconds`, `recover_seconds` not null and `missed_intervals` null; `no_data` rules need `missed_intervals` not null and the others null |
| `alert_instance` (0006) | `id` | bigint | no | identity | primary key |
| | `rule_id` | integer | no | | foreign key to `alert_rule(id)` ON DELETE RESTRICT |
| | `subject_kind` | text | no | | check in (`greenhouse`, `device`) |
| | `greenhouse_id` | smallint | no | | foreign key to `greenhouse(id)` ON DELETE RESTRICT; for a device episode the greenhouse of the device when the episode started |
| | `device_id` | integer | yes | | foreign key to `device(id)` ON DELETE RESTRICT; set only when `subject_kind = 'device'` |
| | `state` | text | no | | check in (`pending`, `firing`, `resolved`, `cancelled`) |
| | `started_at` | timestamptz | no | | first breach (threshold) or detection (no data) |
| | `fired_at`, `ended_at`, `recovering_since` | timestamptz | yes | | |
| | `last_value` | double precision | yes | | greenhouse mean at the last evaluation (threshold rules) |
| | `ack_by_sub`, `ack_by_name`, `ack_note` | text | yes | | note length at most 500 |
| | `ack_at` | timestamptz | yes | | |
| | `updated_at` | timestamptz | no | `now()` | set on every change |
| | (table check) | | | | `(subject_kind = 'greenhouse') = (device_id IS NULL)` |
| `notification` (0006) | `id` | bigint | no | identity | primary key |
| | `instance_id` | bigint | no | | foreign key to `alert_instance(id)` ON DELETE CASCADE |
| | `kind` | text | no | | check in (`firing`, `resolved`) |
| | `channel` | text | no | `'log'` | check `channel = 'log'` |
| | `sent_at` | timestamptz | no | `now()` | |
| | `result` | text | no | `'sent'` | check in (`sent`, `failed`) |
| | `message` | text | no | | |
| | (table constraint) | | | | unique `(instance_id, kind)`: at most one notification per transition |
| `audit_log` (0006) | `id` | bigint | no | identity | primary key |
| | `at` | timestamptz | no | `now()` | |
| | `actor_sub`, `actor_name`, `action`, `target` | text | no | | `action` is one of `device.register`, `device.disable`, `device.enable`, `device.rotate`, `rule.create`, `rule.update`, `rule.delete`, `retention.update` |
| | `detail` | jsonb | no | `'{}'` | changed fields; never a password or token |
| `retention_policy` (migration `0007_retention.sql`) | `resolution` | text | no | | primary key; check in (`raw`, `1m`, `1h`) |
| | `keep_days` | integer | yes | | check between 1 and 3650; null (keep forever) only allowed for `1h` |
| | `updated_at` | timestamptz | no | `now()` | |
| | `updated_by` | text | yes | | |

Indexes: partial unique index `alert_instance_open_uq` on `alert_instance (rule_id, greenhouse_id, COALESCE(device_id, 0)) WHERE state IN ('pending', 'firing')` (at most one open episode per rule and subject); `alert_instance_state_idx` on `(state, id DESC)` serves `/alerts?state=`; `alert_instance_greenhouse_idx` on `(greenhouse_id, id DESC)` serves per-greenhouse lists (device episodes included, because they store the greenhouse); `audit_log_at_idx` on `(at DESC)` serves `/admin/audit`.

### 9.4 Functions

| Function | Behaviour |
|----------|-----------|
| `p08_ensure_partitions(from_day date, to_day date) returns integer` | Creates every missing daily partition of `readings` and (from migration 0005) `rollup_1m` for each UTC day from `from_day` to `to_day` inclusive; returns how many it created; idempotent; created by and run as `p08_worker` |
| `p08_expired_partitions(parent regclass, cutoff timestamptz) returns setof text` | Names of the partitions of `parent` whose upper bound is less than or equal to `cutoff`; read only (migration 0007) |

### 9.5 Privileges (migration `0004_grants.sql`, extended by each later migration)

| Object | `p08_ingest` | `p08_api` | `p08_worker` |
|--------|--------------|-----------|--------------|
| `greenhouse`, `metric` | SELECT | SELECT | SELECT |
| `device` | SELECT | SELECT, INSERT, UPDATE | SELECT |
| `device_status` | SELECT, INSERT, UPDATE | SELECT, INSERT | SELECT |
| `user_greenhouse_access` | none | SELECT | none |
| `readings` | INSERT, SELECT | none | owner |
| `latest_reading` | SELECT, INSERT, UPDATE | SELECT | SELECT |
| `rollup_1m` | none | SELECT | owner |
| `rollup_1h` | none | SELECT | SELECT, INSERT, UPDATE, DELETE |
| `rollup_dirty_1m` | INSERT | none | SELECT, INSERT, DELETE |
| `rollup_dirty_1h` | none | none | SELECT, INSERT, DELETE |
| `alert_rule` | none | SELECT, INSERT, UPDATE, DELETE | SELECT |
| `alert_instance` | none | SELECT, UPDATE | SELECT, INSERT, UPDATE, DELETE |
| `notification` | none | SELECT | SELECT, INSERT |
| `audit_log` | none | SELECT, INSERT | none |
| `retention_policy` | none | SELECT, UPDATE | SELECT |

Identity columns also need `USAGE` on their sequences for the role that inserts (`device`, `alert_rule`, `audit_log` for `p08_api`; `alert_instance`, `notification` for `p08_worker`). `p08_api` has no access to `readings`: charts come from rollups.

### 9.6 Seed data (migration `0003_seed.sql`, plus 0006 and 0007 for rules and retention)

| Table | Rows |
|-------|------|
| `greenhouse` | (1, `gh1`, Seedlings), (2, `gh2`, Tomatoes North), (3, `gh3`, Tomatoes South), (4, `gh4`, Peppers), (5, `gh5`, Lettuce), (6, `gh6`, Herbs) |
| `metric` | (1, `air_temp_c`, `C`, -20, 60, 1), (2, `humidity_pct`, `%`, 0, 100, 2), (3, `co2_ppm`, `ppm`, 0, 10000, 2), (4, `soil_moisture_pct`, `%`, 0, 100, 2) |
| `device` | 300 rows `gh{g}-d{001..050}` for g in 1 to 6, status `active`, firmware `1.0.0`, interval 10; generate with `generate_series`. Insert order is greenhouse then number, so ids 1 to 50 belong to `gh1` |
| `device_status` | one row per device, `unknown`, `last_seen_at` null |
| `user_greenhouse_access` | greta `a1000000-0000-4000-8000-000000000001`: `gh1`, `gh2`; joao `a1000000-0000-4000-8000-000000000002`: `gh1`, `gh3`; mei `a1000000-0000-4000-8000-000000000003`: all six; adam has no rows (the admin role sees everything) |
| `alert_rule` | `High air temperature`: threshold, all greenhouses, `air_temp_c`, `gt`, 35.0, hysteresis 2.0, for 300 s, recover 120 s, `critical`. `Low soil moisture`: `soil_moisture_pct`, `lt`, 20.0, hysteresis 3.0, for 600 s, recover 300 s, `warning`. `High CO2`: `co2_ppm`, `gt`, 1500, hysteresis 100, for 600 s, recover 300 s, `warning`. `Device silent`: `no_data`, all greenhouses, `missed_intervals` 3, `warning` |
| `retention_policy` | (`raw`, 30), (`1m`, 90), (`1h`, null) |

### 9.7 Migration files and how to apply them

| File | Week | Content |
|------|------|---------|
| `0001_core.sql` | 1 | tables of 9.1, `readings` and `latest_reading`; create `readings` after `SET ROLE p08_worker` and run `RESET ROLE` afterwards, so that role owns it |
| `0002_partitions.sql` | 1 | `p08_ensure_partitions` (created as `p08_worker`) and one call `SELECT p08_ensure_partitions(current_date - 2, current_date + 2)` as `p08_worker` |
| `0003_seed.sql` | 1 | seed rows of 9.6 for registry tables |
| `0004_grants.sql` | 1 | privileges of 9.5 for the tables that exist |
| `0005_rollups.sql` | 4 | rollup and dirty tables; replaces `p08_ensure_partitions` so it also creates `rollup_1m` partitions (create the `rollup_1m` parent after `SET ROLE p08_worker`, as for `readings`) and runs it for the same date range; grants |
| `0006_alerts.sql` | 5 | alert tables, `audit_log`, rule seed, grants |
| `0007_retention.sql` | 7 | `retention_policy`, seed, `p08_expired_partitions`, grants |

The init folder runs once on an empty volume. To add a migration to a running database without losing data, run `docker compose exec -T db psql -U p08_owner -d p08 -v ON_ERROR_STOP=1 -f /docker-entrypoint-initdb.d/0005_rollups.sql` (adjust the file name). To rebuild everything: `docker compose down -v --remove-orphans`, `docker compose up -d --wait`, then run `docker compose exec broker sh /bootstrap/bootstrap.sh` again (the volume `broker_data` was removed too).

Partitions exist only for the days created. Until the `worker` runs its partition loop (week 4), a database that is more than 3 days old has no partition for today and `ingest` fails with `no partition of relation "readings" found for row`. Create them by hand with `docker compose exec -T db psql -U p08_owner -d p08 -v ON_ERROR_STOP=1 -c "SET ROLE p08_worker; SELECT p08_ensure_partitions(current_date - 2, current_date + 2)"` (the function must run as `p08_worker` so that role owns the partitions); expected output ends with a row showing the number of partitions created.

## 10. Interfaces

### 10.1 Device interface (MQTT 3.1.1)

| Item | Value |
|------|-------|
| Broker | `127.0.0.1:18830` (`MQTT_PORT`) |
| Login | user name = device code (for example `gh1-d001`), password = the device's password, client id = device code, clean session true, keep-alive 30 s |
| Telemetry topic | `farm/{device_code}/telemetry`, QoS 1, retain false |
| Status topic | `farm/{device_code}/status`, QoS 1, retain true. On connect the device publishes `{"state":"online"}`; the last will is `{"state":"offline"}` on the same topic |
| Ingest subscription | filters `farm/+/telemetry` and `farm/+/status`, QoS 1, client id `p08-ingest`, clean session false |

One telemetry message carries one reading. Payload (UTF-8 JSON object, at most 512 bytes):

```json
{"v":1,"metric":"air_temp_c","unit":"C","value":24.6,"ts":"2026-12-08T10:15:30.123Z","seq":1042}
```

| Field | Type | Rule |
|-------|------|------|
| `v` | integer | must be 1 |
| `metric` | string | one of `air_temp_c`, `humidity_pct`, `co2_ppm`, `soil_moisture_pct` |
| `unit` | string | must equal the metric's unit: `C`, `%`, `ppm`, `%` |
| `value` | number | finite; inside the metric's inclusive range |
| `ts` | string | device time, UTC, exactly `YYYY-MM-DDTHH:MM:SS.mmmZ` (3 fractional digits, letter `Z`), a real calendar date |
| `seq` | integer | at least 0; a per-device counter; unknown extra fields are ignored |

Ship this as `contracts/payload.schema.json` (JSON Schema draft 2020-12): an object with the six required properties, `"v": {"const": 1}`, `metric` and `unit` as enums, `value` as `number`, `ts` with the pattern `^[0-9]{4}-[0-9]{2}-[0-9]{2}T[0-9]{2}:[0-9]{2}:[0-9]{2}\.[0-9]{3}Z$`, `seq` as `integer` with `minimum` 0.

Validation order in `ingest`; the first failing check wins and its name becomes the `reason` label (values and counters in section 10.5). Every rejected message is acknowledged to the broker, counted and logged (rule in 10.8).

| Order | Reason | Check |
|-------|--------|-------|
| 1 | `payload_too_large` | payload longer than 512 bytes |
| 2 | `bad_json` | not valid UTF-8 JSON, or not a JSON object |
| 3 | `bad_schema` | a field is missing or has the wrong type; `v` is not 1; `ts` does not match the format or is not a real date; `seq` is negative; for status messages `state` is not `online` or `offline` |
| 4 | `unknown_device` | the device code in the topic is not in the registry |
| 5 | `device_disabled` | the registry status is `disabled` |
| 6 | `unknown_metric` | `metric` is not in the registry |
| 7 | `unit_mismatch` | `unit` differs from the metric's unit |
| 8 | `out_of_range` | `value` is below `min_value` or above `max_value` of the metric |
| 9 | `future_timestamp` | `ts` is more than 300 seconds after the receive time |
| 10 | `too_old` | `ts` is more than 24 hours before the receive time |
| 11 | `db_rejected` | the database refused the single message after batch bisection (section 11.1, step 8) |

A reading with `ts` between 300 seconds and 24 hours before the receive time is stored with `quality = 1`; every other stored reading has `quality = 0`.

### 10.2 HTTP conventions

- Base URL `http://127.0.0.1:8480`. Requests and responses are UTF-8 JSON (`Content-Type: application/json`) except `/metrics` (Prometheus text) and `/stream` (`text/event-stream`).
- Authentication: header `Authorization: Bearer <access token>` on every route except `/healthz`, `/readyz`, `/metrics` and `/stream` (which uses a ticket, section 10.4). Rules in section 12.
- Timestamps in responses: RFC 3339 UTC with milliseconds and the letter `Z`, for example `2026-12-08T10:15:30.000Z`. Timestamps in requests must use the same form.
- Numbers: measured values and aggregates are rounded to 2 decimals; counts are integers.
- Request body limit 16,384 bytes (413 beyond it). Unknown JSON fields are rejected with 400.
- Errors use RFC 9457 `application/problem+json` with `type`, `title`, `status`, `detail`; validation errors add `errors`, a list of `{"field", "message"}`. Never include a stack trace, SQL text, token or password.
- Pagination: lists use `limit` (1 to 200, default 50) and a keyset cursor named in the operation; the response names the next cursor or null.
- CORS: only the origins in `CORS_ORIGINS`; allowed methods GET, POST, PUT, PATCH, DELETE; allowed headers `Authorization`, `Content-Type`; no cookies.
- Rate limits: `POST /stream/tickets` 10 per minute per user and at most 5 open streams per user; beyond that 429 with header `Retry-After` (seconds).
- Idempotency: GET, PUT, PATCH and DELETE are idempotent; `POST /admin/devices` creates a new device on every call (after a network error check `GET /admin/devices` before repeating); `POST /alerts/{id}/ack` answers 409 on repetition.

| `type` suffix (after `https://p08.local/problems/`) | Status | When |
|------------------------------------------------------|--------|------|
| `validation_error` | 400 | bad or missing field, unknown field, bad range |
| `unauthorized` | 401 | missing, malformed, expired or wrongly issued token; response header `WWW-Authenticate: Bearer` |
| `forbidden` | 403 | valid token, role too low, or the user has none of the three roles |
| `not_found` | 404 | unknown id or code, or a greenhouse or device the user may not see |
| `conflict` | 409 | duplicate name, repeated acknowledgement, alert not firing, rule in use, greenhouse full, device disabled |
| `payload_too_large` | 413 | body over 16,384 bytes |
| `too_many_requests` | 429 | rate or stream limit |
| `broker_unavailable` | 502 | the broker did not answer a dynamic-security command within 5 seconds or returned an error |
| `not_ready` | 503 | `/readyz` failing |

### 10.3 REST operations

Roles: V = viewer, T = technician, A = admin; a higher role includes the lower ones (A includes T includes V). "Scoped" means only greenhouses the user may see (section 12.2); others return 404.

| Operation | Role | Request | Success | Errors |
|-----------|------|---------|---------|--------|
| `GET /healthz` | none | | 200 `{"status":"ok"}` | |
| `GET /readyz` | none | | 200 `{"db":"ok","jwks":"ok"}` | 503 `not_ready` |
| `GET /metrics` | none (the port is published on `127.0.0.1` only) | | 200 Prometheus text | |
| `GET /greenhouses` | V | | 200 list of `{"code","name","devices","open_alerts"}` ordered by code, scoped; `open_alerts` counts `firing` episodes | 401 |
| `GET /greenhouses/{code}/latest` | V | | 200 object below | 401, 404 |
| `GET /devices/{code}/series` | V | query `metric` (required), `from`, `to` (required), `points` (60 to 1000, default 1000) | 200 series (section 11.4) | 400, 401, 404 |
| `GET /greenhouses/{code}/series` | V | same query | 200 series with `greenhouse` instead of `device` | 400, 401, 404 |
| `POST /stream/tickets` | V | none | 201 `{"ticket":"<43 chars>","expires_in":30}` | 401, 429 |
| `GET /stream` | ticket | query `ticket` | 200 `text/event-stream` (section 10.4) | 401 (unknown, used or expired ticket), 429 |
| `GET /alerts` | V | query `state` (comma list of `pending`, `firing`, `resolved`, `cancelled`; default `firing,resolved`), `greenhouse` (code), `limit`, `before_id` | 200 `{"items":[...],"next_before_id":41}` newest first, scoped | 400, 401 |
| `POST /alerts/{id}/ack` | T | `{"note":"fan replaced"}` (note defaults to an empty note, at most 500 characters) | 200 the updated alert | 400, 401, 403, 404, 409 (`not_firing` or `already_acknowledged` in `detail`) |
| `GET /admin/devices` | A | query `greenhouse`, `status`, `limit`, `after` (device code; returns codes greater than it) | 200 `{"items":[...],"next_after":"gh1-d050"}` | 400, 401, 403 |
| `POST /admin/devices` | A | `{"greenhouse":"gh1","firmware":"1.0.0","expected_interval_s":10}` (`firmware` defaults to null and `expected_interval_s` to 10 when omitted) | 201 `{"device":{...},"credentials":{...}}`, header `Location: /admin/devices/gh1-d051` and `Cache-Control: no-store` | 400, 401, 403, 409 (greenhouse already has 999 devices), 502 |
| `PATCH /admin/devices/{code}` | A | `{"status":"disabled"}` or `{"status":"active"}`, plus `"firmware"` when it changes | 200 device | 400, 401, 403, 404, 502 |
| `POST /admin/devices/{code}/credentials` | A | none | 200 `{"credentials":{...}}` with `Cache-Control: no-store` | 401, 403, 404, 409 (device disabled), 502 |
| `GET /admin/rules` | A | | 200 list of rules | 401, 403 |
| `POST /admin/rules` | A | rule body below | 201 rule | 400, 401, 403, 409 (name in use) |
| `PUT /admin/rules/{id}` | A | full rule body | 200 rule | 400, 401, 403, 404, 409 |
| `DELETE /admin/rules/{id}` | A | | 204 | 401, 403, 404, 409 (the rule has episodes; disable it instead) |
| `GET /admin/retention` | A | | 200 list `{"resolution","keep_days"}` | 401, 403 |
| `PUT /admin/retention/{resolution}` | A | `{"keep_days":30}` (`null` only for `1h`) | 200 the row | 400 (rules below), 401, 403, 404 |
| `GET /admin/audit` | A | query `limit`, `before_id` | 200 `{"items":[...],"next_before_id":null}` | 401, 403 |

`GET /greenhouses/gh1/latest` response:

```json
{"greenhouse":"gh1","name":"Seedlings","generated_at":"2026-12-08T10:15:31.000Z","devices":[
  {"device":"gh1-d001","status":"active","connection":"online","last_seen_at":"2026-12-08T10:15:30.321Z",
   "metrics":{"air_temp_c":{"value":24.6,"ts":"2026-12-08T10:15:30.123Z"},
              "humidity_pct":{"value":65.2,"ts":"2026-12-08T10:15:30.456Z"},
              "co2_ppm":null,"soil_moisture_pct":null}}]}
```

Devices are ordered by code; a metric never reported is `null`; `connection` comes from `device_status`.

Series response (device form):

```json
{"device":"gh1-d001","metric":"air_temp_c","unit":"C","from":"2026-12-08T09:00:00.000Z","to":"2026-12-08T10:00:00.000Z",
 "bucket_seconds":60,"source":"rollup_1m",
 "points":[{"t":"2026-12-08T09:00:00.000Z","min":23.9,"avg":24.4,"max":25.1,"count":6},
           {"t":"2026-12-08T09:01:00.000Z","min":null,"avg":null,"max":null,"count":0}]}
```

Every bucket of the range is present; an empty bucket has `count` 0 and null values (the chart draws a gap). `from` and `to` in the response are the aligned bounds.

Credentials object (shown once, never stored by the API, never logged):

```json
{"mqtt_host":"127.0.0.1","mqtt_port":18830,"username":"gh1-d051","client_id":"gh1-d051","password":"Zk3...43 characters of base64url"}
```

Alert item:

```json
{"id":42,"state":"firing","severity":"critical","rule":"High air temperature","kind":"threshold",
 "subject":{"kind":"greenhouse","code":"gh1"},"metric":"air_temp_c",
 "started_at":"2026-12-08T10:00:10.000Z","fired_at":"2026-12-08T10:05:10.000Z","ended_at":null,
 "last_value":36.2,"acknowledged":false,"ack_by":null,"ack_at":null,"ack_note":null}
```

For a `no_data` alert `subject` is `{"kind":"device","code":"gh1-d003"}` and `metric` is null.

Rule body (threshold; `kind`, `name`, `severity` always required; `greenhouse` is a code or null):

```json
{"name":"High air temperature","kind":"threshold","greenhouse":null,"metric":"air_temp_c","operator":"gt","threshold":35.0,
 "hysteresis":2.0,"for_seconds":300,"recover_seconds":120,"severity":"critical","enabled":true}
```

A `no_data` body has `name`, `kind`, `greenhouse`, `missed_intervals` (1 to 100), `severity`, `enabled` and no other rule fields. Validation: `name` 1 to 80 characters; `threshold` inside the metric's range; `hysteresis` at least 0 and less than `max_value - min_value`; `for_seconds` and `recover_seconds` integers 0 to 86400.

Retention rules for `PUT`: `raw` 2 to 365, `1m` 2 to 3650, `1h` null or 2 to 3650; the result must satisfy `raw <= 1m <= 1h` (a null `1h` counts as infinite); otherwise 400.

Device creation (`POST /admin/devices`) in steps: take a transaction-level advisory lock on the greenhouse id; compute the next code `gh{n}-d{max suffix + 1, 3 digits}`; generate a 32-byte random password and encode it as base64url without padding (43 characters); send one dynamic-security request with the commands `createClient` (`username` = code, `clientid` = code, `password` = that password) and `addClientRole` (`rolename` `p08-device`); on a broker error return 502 and roll back; insert `device`, `device_status` and the `audit_log` row (`device.register`); commit; if the commit fails, send `deleteClient` as a best-effort compensation. Disable: update `device` (`status`, `disabled_at`), write the audit row, commit, then send `disableClient`; enable: send `enableClient` first, then update the database. Rotate: send `setClientPassword`; if it returns an error and `getClient` for the same user name also returns an error (the broker client is missing, for example after a broker volume reset), send `createClient` and `addClientRole` instead; then write the audit row. The dynamic-security request is one MQTT message to `$CONTROL/dynamic-security/v1` with body `{"commands":[{"command":"createClient","username":"gh1-d051","password":"...","correlationData":"<request uuid>"}]}`; the answer arrives on `$CONTROL/dynamic-security/v1/response`; match it by `correlationData` and treat an `error` key in any response object as failure.

### 10.4 Live stream (SSE)

```mermaid
sequenceDiagram
    participant U as dashboard
    participant K as keycloak
    participant A as api
    U->>K: login (code flow with PKCE)
    K-->>U: access token (5 minutes)
    U->>A: POST /stream/tickets (Bearer token)
    A-->>U: ticket (single use, 30 seconds)
    U->>A: GET /stream?ticket=...
    A-->>U: events reading, alert, heartbeat
    A-->>U: event reauth, then close (10 seconds before token expiry)
    U->>A: new ticket with refreshed token, reconnect
```

- A ticket is 32 random bytes (base64url, 43 characters), held in API memory with the user's `sub`, roles and the token `exp`; it is deleted when used or after 30 seconds. A second use returns 401.
- The stream ends at the token's expiry: 10 seconds before it the server sends `event: reauth`, then closes. After any close or error the dashboard fetches a new ticket (refreshing the token first) and reconnects; it never reuses a ticket.
- Events (each `event:` line followed by one `data:` JSON line and a blank line):

```text
event: reading
data: {"device":"gh1-d001","greenhouse":"gh1","metric":"air_temp_c","value":24.6,"ts":"2026-12-08T10:15:30.123Z","server_time":"2026-12-08T10:15:31.002Z"}

event: alert
data: {"id":42,"state":"firing","greenhouse":"gh1","device":null,"rule":"High air temperature","acknowledged":false,"at":"2026-12-08T10:05:10.000Z"}

event: heartbeat
data: {"at":"2026-12-08T10:15:45.000Z"}

event: reauth
data: {"reason":"token_expiring"}
```

- Only events of greenhouses the user may see are sent. Rules for polling and coalescing are in section 11.8.
- Do not log the query string of `/stream` requests.

### 10.5 Health and metrics

| Process | Address | Endpoints |
|---------|---------|-----------|
| `ingest` | `INGEST_METRICS_LISTEN` (127.0.0.1:9101) | `GET /healthz` 200 while the process runs; `GET /readyz` 200 with `{"mqtt":"connected","db":"ok","registry":"fresh"}`, else 503 (MQTT disconnected, the last 3 batch writes failed, or the registry is older than 60 s); `GET /metrics` |
| `worker` | `WORKER_METRICS_LISTEN` (127.0.0.1:9103) | `GET /healthz` 200 if the main loop ran within the last 60 s, else 503; `GET /metrics` |
| `api` | `API_LISTEN` (127.0.0.1:8480) | as in 10.3 |

Metrics use the Prometheus text exposition format. Required names (R-22):

| Name | Type | Labels | Meaning |
|------|------|--------|---------|
| `p08_ingest_messages_received_total` | counter | `kind` (`telemetry`, `status`) | messages delivered by the broker |
| `p08_ingest_readings_stored_total` | counter | | new rows written to `readings` |
| `p08_ingest_readings_duplicate_total` | counter | | readings dropped by `ON CONFLICT` |
| `p08_ingest_rejected_total` | counter | `reason` (the 11 names of 10.1) | rejected messages |
| `p08_ingest_shed_total` | counter | `metric` | messages shed under load |
| `p08_ingest_queue_depth` | gauge | | received but not yet acknowledged messages |
| `p08_ingest_batch_size` | histogram | | readings per flush; buckets 1, 10, 50, 100, 250, 500, 1000 |
| `p08_ingest_write_seconds` | histogram | | duration of a batch transaction; buckets 0.005, 0.01, 0.025, 0.05, 0.1, 0.25, 0.5, 1, 2.5, 5 |
| `p08_ingest_publish_to_stored_seconds` | histogram | | commit time minus `ts` for readings with `quality = 0`; buckets 0.05, 0.1, 0.25, 0.5, 1, 2, 5, 10 |
| `p08_worker_rollup_lag_seconds` | gauge | | now minus the oldest `marked_at` in the dirty tables; 0 when both are empty |
| `p08_worker_rollup_cycle_seconds` | histogram | | duration of one rollup cycle |
| `p08_worker_alert_eval_seconds` | histogram | | duration of one alert evaluation cycle |
| `p08_worker_alerts_firing` | gauge | | episodes in state `firing` |
| `p08_worker_notifications_total` | counter | `kind` | notifications written |
| `p08_worker_nodata_suppressed_total` | counter | | evaluation cycles in which the no-data suppression rule applied |
| `p08_worker_partitions_dropped_total` | counter | `table` | partitions dropped by retention |
| `p08_api_requests_total` | counter | `route`, `status` | HTTP requests by route template and status |
| `p08_api_request_seconds` | histogram | `route` | request duration |
| `p08_api_streams_open` | gauge | | open SSE connections |

Do not use device codes as label values (cardinality limit: at most 100 label combinations per metric).

Every labelled metric of `ingest` and `worker` exists with value 0 from process start, one series per label value: `p08_ingest_messages_received_total` for `telemetry` and `status`; `p08_ingest_rejected_total` for the 11 reasons; `p08_ingest_shed_total` for the four metric codes (`air_temp_c` stays 0 because it is never shed); `p08_worker_notifications_total` for `firing` and `resolved`; `p08_worker_partitions_dropped_total` for tables `readings` and `rollup_1m`. The `api` metrics (labelled by route template and status) appear after the first request.

### 10.6 Simulator

One executable (stack specific, section 8.6) that is called `sim` below. Run it from the `simulator` folder: stack A `go run . <command>`, stack B `python -m p08sim <command>` (virtual environment active), stack C `dotnet run -- <command>`. Every command that connects as a device (`run`, `probe`, `late`, `outage`, `storm`) reads its passwords from a credentials file, a JSON object `{"gh1-d001":"<password>", ...}`; the flag `--credentials <path>` (default `credentials.json`, which is `simulator/credentials.json`) names another file. Create the default file by hand for week 1 (in the `simulator` folder, name `credentials.json`):

```json
{"gh1-d001":"gh1-d001-local-only","gh1-d002":"gh1-d002-local-only","gh1-d003":"gh1-d003-local-only","gh1-d004":"gh1-d004-local-only","gh1-d005":"gh1-d005-local-only"}
```

**Signal model** (every value is rounded to 2 decimals before it is published): `value = base + offset + amp * sin(2 * pi * (second_of_day_UTC - 28800) / 86400) + uniform(-noise, +noise)`, where `offset = 0.2 * (device_number mod 5)` (the device number is the last three digits of the code). The peak is at 14:00 UTC.

| Metric | base | amp | noise |
|--------|------|-----|-------|
| `air_temp_c` | 24.0 | 4.0 | 0.3 |
| `humidity_pct` | 65.0 | -10.0 | 1.0 |
| `co2_ppm` | 800.0 | 150.0 | 20.0 |
| `soil_moisture_pct` | 35.0 | 2.0 | 0.5 |

Every virtual device connects with its own login (section 10.1), publishes `{"state":"online"}` after connecting, has the last will of 10.1, and publishes in ticks: at each tick it sends one message per metric, 4 in a row. The first tick of each device starts at a random offset between 0 and `min(interval, 1000 ms)`, later ticks follow every interval. `ts` is the publish time with millisecond precision; `seq` increases by 1 for every message of the device. A publish counts as acknowledged (`acked`) when the broker's PUBACK arrives within 10 seconds. The simulator reads `MQTT_HOST`, `MQTT_PORT`, `API_PORT`, `KEYCLOAK_PORT`, `DB_HOST`, `DB_PORT`, `DB_NAME` and `WORKER_DB_PASSWORD` from the environment (section 8.4).

| Command | Flags (default) | Behaviour |
|---------|-----------------|-----------|
| `sim run` | `--devices N` (5: the first N codes of the credentials file in code order), `--codes a,b` (overrides `--devices`), `--interval-ms` (10000), `--duration-s` (60; 0 runs until Ctrl+C), `--copies K` (1: every message is published K times with identical payload), `--garbage-every N` (0 = off; every Nth message is replaced by a bad one, cycling through the order of the table in 10.1 for the reasons `payload_too_large`, `bad_json`, `bad_schema`, `unknown_metric`, `unit_mismatch`, `out_of_range`, `future_timestamp`, `too_old`; the bad message keeps the topic of the replaced one and is built as in the table below the commands), `--override gh1:air_temp_c=36.0` (constant value, no noise, repeatable), `--hover gh1:air_temp_c=34.9,35.1,10` (alternate between the two values every 10 seconds), `--silence gh1-d003,gh1-d004` (those devices do not connect and publish nothing) | Normal operation as above; prints the summary line on exit |
| `sim probe` | `--code gh1-d001`, `--metric air_temp_c`, `--start-value 30.01`, `--step 0.01`, `--count 20`, `--interval-s 5` | Publishes `count` readings with increasing values and prints one line `probe value=<v> ts=<ts>` per message |
| `sim late` | `--code`, `--metric`, `--age-hours 23` (decimals allowed), `--count 100`, or `--at <RFC 3339 ts> --value 25.0` | Publishes `count` readings with `ts = now - age + i * 10 s` for i from 0 and values from the signal model; with `--at` it publishes exactly one reading with that `ts` and `--value` instead |
| `sim outage` | `--devices 300`, `--minutes 14` | Builds `devices * 4 * (minutes * 6)` readings (300 devices give 100,800) with `ts` stepping 10 seconds per series back from now, and publishes them without pauses: the next message goes out as soon as one of at most 100 unacknowledged messages is acknowledged |
| `sim storm` | `--devices 300`, `--jitter on` or `--jitter off` (default `on`), `--interval-ms` (10000) | Runs normally for 30 seconds, closes every connection at once, then reconnects; prints `storm reconnected=<n> seconds=<s>` where `s` is the time until every device has published once after reconnecting |
| `sim provision` | `--count 300`, `--out credentials.json` | For the first `count` device codes in code order calls `POST /admin/devices/{code}/credentials` as `adam` (token by the password grant of client `p08-smoke`, password `adam-local-fake`) and writes the file (relative to the current folder); exit 0 on success |
| `sim seed-history` | `--devices 20`, `--days 30`, `--part raw`, `--part rollup` or `--part both` (default `both`), `--rollup-days 365` | Writes directly to the database (role `p08_worker`). Part `raw`: raw readings for the first N devices (code order, all 4 metrics, 10-second spacing, signal model above, every `ts` on a whole second with `.000` milliseconds) for the last `days` days ending now, through `COPY`. Part `rollup`: synthetic `rollup_1h` rows for the hours of the days before that, up to `rollup-days` days back from now (`sample_count` 360, `avg` from the signal model at the hour's midpoint, `min = avg - noise`, `max = avg + noise`, `sum = avg * 360`). Run `p08 ensure-partitions` first (raw partitions before part `raw`; after migration 0005 also before `backfill-rollups`) and `p08 backfill-rollups` after part `raw` (10.7) |

Reconnect policy of every virtual device after a lost connection: attempt k (starting at 0) waits `uniform(0, min(30 s, 5 s * 2^k))` when jitter is on (the 300 devices of a storm spread over the first 5 seconds, about 60 connections per second) and 0 seconds when off; k resets after a successful connection.

Bad messages of `--garbage-every` (all other fields as in a valid payload of the same device):

| Reason | How the message is built |
|--------|--------------------------|
| `payload_too_large` | the valid payload padded with spaces inside the JSON to 600 bytes (above the 512-byte ingest limit, below the 1,024-byte broker limit) |
| `bad_json` | the text `{"v":1,` |
| `bad_schema` | the valid payload without the field `value` |
| `unknown_metric` | `metric` set to `wind_speed` |
| `unit_mismatch` | `unit` set to `F` |
| `out_of_range` | `value` set to 1000000 |
| `future_timestamp` | `ts` set to 10 minutes after the publish time |
| `too_old` | `ts` set to 25 hours before the publish time |

Summary line printed by `run`, `late` and `outage` on exit: `summary published=<n> acked=<n> garbage=<n> duplicates=<n> air_temp_c=<n> humidity_pct=<n> co2_ppm=<n> soil_moisture_pct=<n>` where the per-metric numbers count acknowledged messages. Exit codes: 0 success; 1 usage error; 2 cannot connect or authenticate; 3 at least one publish was not acknowledged within 10 seconds.

### 10.7 Application commands

One executable with these commands. `p08` below stands for your executable: stack A `go run ./cmd/p08` from `app` (or the built binary), stack B `python -m p08` from `app`, stack C `dotnet run --project app --`. Each command reads its configuration from the environment of section 8.4 and logs per 10.8:

| Command | Role | Does |
|---------|------|------|
| `ingest` | `p08_ingest` | Section 11.1; serves 10.5 on `INGEST_METRICS_LISTEN` |
| `api` | `p08_api` | Section 10.3; serves on `API_LISTEN` |
| `worker` | `p08_worker` | Runs the loops of section 11.7; serves 10.5 on `WORKER_METRICS_LISTEN` |
| `backfill-rollups --from <ts> --to <ts>` | `p08_worker` | Recomputes `rollup_1m` and `rollup_1h` from `readings` for `[from, to)` (section 11.3) and exits |
| `retention [--now <ts>]` | `p08_worker` | One retention run (section 11.7) as if the time were `--now` (default: the current time); prints one line `dropped <table>` per dropped partition |
| `ensure-partitions --from <date> --to <date>` | `p08_worker` | Calls `p08_ensure_partitions` and prints the number created |
| `healthcheck` | none | Requests `HEALTH_URL`; exit 0 for status 200, else 1 |

### 10.8 Logging

JSON lines on standard output, one object per line, with `ts` (RFC 3339 UTC), `level` (`debug`, `info`, `warn`, `error`), `service` (`ingest`, `api`, `worker`, `sim`), `msg`, and event fields. Required events: startup and shutdown; every rejected message at most once per 10 seconds per reason, with fields `reason`, `device`, a payload truncated to 256 characters and `suppressed` (how many were skipped); every alert transition (`rule`, `subject`, `from`, `to`); every admin action (`actor`, `action`, `target`); every retention drop. Never log a password, token, ticket, the query string of `/stream`, or an untruncated payload.

## 11. Behaviour rules

### 11.1 Ingest pipeline

Diagram 4 (section 7) shows the flow. Steps:

1. Connect to the broker as in 10.1 with automatic reconnect (waits 1, 2, 4, 8, 16, 30 seconds, then 30 seconds). Manual acknowledgement is on: the library must not acknowledge a message by itself.
2. The message callback only enqueues `(topic, payload, receive time, acknowledgement handle)` on the inbound queue (capacity 2,500) and increments `p08_ingest_messages_received_total`; it never blocks on the database.
3. A single consumer dequeues, applies the validation order of 10.1 against the registry cache (device code to `id`, `greenhouse_id`, `status`; metric code to `id`, unit, range, priority; reloaded every `INGEST_REGISTRY_REFRESH_S` seconds, which is also the worst-case delay for R-19), and sets `quality`. Rejections are counted, logged and acknowledged.
4. Shedding check (section 11.6, based on the duration of recent batch writes). A shed message is counted in `p08_ingest_shed_total{metric}` and acknowledged.
5. Accepted readings are appended to the batch. The batch is flushed when it holds `INGEST_BATCH_SIZE` readings or its oldest reading is `INGEST_BATCH_MAX_WAIT_MS` old.
6. A flush runs one transaction (the sleep of `INGEST_TEST_WRITE_DELAY_MS` happens before step a):
   a. One statement `INSERT INTO readings (...) SELECT ... FROM unnest(<arrays>) ON CONFLICT (device_id, metric_id, ts) DO NOTHING RETURNING device_id, metric_id, ts`; the rows returned are the new ones; the rest are duplicates.
   b. Upsert `latest_reading` for the newest new reading of each `(device_id, metric_id)` using the contract of section 9.2.
   c. From week 4: insert into `rollup_dirty_1m` the distinct `(device_id, metric_id, date_trunc('minute', ts))` of the new rows with `ON CONFLICT DO NOTHING`.
   d. Update `device_status.last_seen_at` to the greatest `received_at` per device in the batch (new rows and duplicates), only where the stored value is null or older than 5 seconds.
   Commit, then acknowledge every message of the batch, then update the counters (`stored`, `duplicate`) and observe the histograms.
7. A status message updates `device_status.connection` and `connection_changed_at` immediately (outside the batch) and is acknowledged.
8. If a flush fails: roll back, acknowledge nothing, wait 100 ms doubling up to 5 seconds, and retry the same batch. If the error is a data error (SQLSTATE class 22 or 23), split the batch in halves recursively until the offending message is isolated, count it as `rejected{reason="db_rejected"}`, acknowledge it, and write the rest.
9. Shutdown on SIGTERM or Ctrl+C: stop reading, flush the current batch (at most 10 seconds), acknowledge what committed, disconnect. Messages not committed stay unacknowledged and are redelivered after the next start.

A restart after a crash reconnects with the same client id and clean session false; the broker redelivers every unacknowledged message; those already committed are dropped by the primary key (`duplicate`), so no reading is lost (R-06).

### 11.2 Liveness and status

`device_status.last_seen_at` is the freshness signal for no-data alerts (it also advances for old backlog readings, so a device flushing its backlog is not silent). `connection` shows the last status message (`online` after connect, `offline` after the last will). The dashboard shows `connection` and `last_seen_at`; it never infers health from `connection` alone.

### 11.3 Rollups

Bucket values: `min_value = min(value)`, `max_value = max(value)`, `sum_value = sum(value)` computed in double precision, `sample_count = count(*)`. The average is always `sum_value / sample_count`, never an average of averages.

Worker cycle every 30 seconds:

1. Minutes: repeat until no dirty rows remain or 20 seconds passed: in one transaction claim up to 5,000 rows of `rollup_dirty_1m` (`ORDER BY marked_at FOR UPDATE SKIP LOCKED`, deleting them), recompute each bucket from `readings` (`device_id = $1 AND metric_id = $2 AND ts >= bucket_start AND ts < bucket_start + 1 minute`), upsert `rollup_1m` (delete the rollup row if the count is 0), and insert the containing hour into `rollup_dirty_1h` with `ON CONFLICT DO NOTHING`. Claiming and recomputing in one transaction is what makes the queue safe: a reading committed after the recompute re-marks the bucket, because its dirty insert waits for the claim transaction and then inserts a new row.
2. Hours: the same loop over `rollup_dirty_1h`: recompute the hour from `rollup_1m` (sum of `sum_value`, sum of `sample_count`, minimum of minimums, maximum of maximums) and upsert `rollup_1h`.
3. Publish `p08_worker_rollup_lag_seconds` and `p08_worker_rollup_cycle_seconds`.

Backfill (`backfill-rollups --from --to`): for each UTC day of the range, `INSERT ... SELECT ... GROUP BY device_id, metric_id, date_trunc('minute', ts) ON CONFLICT DO UPDATE` into `rollup_1m`, then rebuild `rollup_1h` for the range from `rollup_1m`. It is idempotent.

Worked example: a bucket (`gh1-d001`, `air_temp_c`, 10:15:00) holds raw values 24.1, 24.3, 24.2, 24.4, 24.0, 24.5 (count 6, sum 145.5, min 24.0, max 24.5, avg 24.25). A late reading 25.0 with `ts` 10:15:03.500 arrives at 10:21:00 (356.5 seconds late, so `quality` 1): the next worker cycle (within 30 seconds) rewrites the bucket to count 7, sum 170.5, min 24.0, max 25.0, avg 24.357142..., and the hour bucket 10:00 changes by the same count and sum.

### 11.4 Choosing the series source

Algorithm for `GET /devices/{code}/series` and `GET /greenhouses/{code}/series`:

1. Validate: `metric` exists; `from` and `to` use the form of 10.2; `to - from` is at least 60 seconds and at most 1,000 days; `from` is not before 2020-01-01; `points` is 60 to 1000 (default 1000). Otherwise 400.
2. For `b` in the ladder 60, 300, 3600, 86400 seconds: `from' = floor(from / b) * b`, `to' = ceil(to / b) * b`, `n = (to' - from') / b`; take the first `b` with `n <= points`; if none fits, answer 400 `validation_error` with the error entry `{"field":"to","message":"range too large for points"}`.
3. Source: `b` of 60 reads `rollup_1m` directly; 300 groups `rollup_1m` rows by `floor(epoch / 300) * 300`; 3600 reads `rollup_1h` directly; 86400 groups `rollup_1h` rows by UTC day. Group values: `min` of minimums, `max` of maximums, `avg = sum(sum_value) / sum(sample_count)`, `count = sum(sample_count)`.
4. A greenhouse series applies the same grouping across all devices of the greenhouse (join `device` on `device.greenhouse_id`), so `avg` is weighted by `sample_count`.
5. Return every bucket from `from'` up to but not including `to'`; buckets without rows are `count` 0 with null values. The current, still filling bucket contains whatever has been rolled up so far.

Worked results with the default `points` of 1000: 1 hour (3,600 s) gives `b` = 60, 60 points, source `rollup_1m`; 24 hours gives 60 s = 1,440 buckets (too many), then 300 s = 288 points; 30 days gives 300 s = 8,640 (too many), then 3,600 s = 720 points from `rollup_1h`; 365 days gives 3,600 s = 8,760 (too many), then 86,400 s = 365 points; 1,000 days gives 86,400 s = 1,000 points; 1,001 days gives 400. A range that is not aligned adds at most one bucket (a 1-hour range starting at 10:15:30 returns 61 points).

### 11.5 Alert rules

**Diagram 7: episode states.** Open [diagrams/06-alert-states.drawio](diagrams/06-alert-states.drawio).

How to read it:
- Boxes are the states of one episode (`alert_instance.state`); `ok` means there is no open episode. Solid arrows are the transitions of a threshold rule; the dashed arrow is the direct way to `firing` (explained below the list).
- Labels name the condition. Only `firing` and `resolved` send a notification; `pending` and `cancelled` are silent. An acknowledgement keeps the state `firing`. After `resolved` or `cancelled` the next breach starts a new episode.
- The dashed arrow is the direct way to `firing`: a no-data rule that finds a silent device, or a threshold rule with `for_seconds` 0. A rule that is switched off (`enabled` false) ends its open episodes at the next evaluation: `pending` becomes `cancelled`, `firing` becomes `resolved`.

The worker evaluates every 10 seconds, reading the rules from the database at the start of each cycle (so rule changes apply within 10 seconds).

**Threshold rules.** For each enabled threshold rule and each greenhouse in its scope: the sample `m` is the mean of `latest_reading.value` for the rule's metric over the active devices of the greenhouse whose `received_at` is within the last 60 seconds; `n` is how many devices counted. If `n = 0` the sample is unknown and nothing changes. With `operator gt`: breach is `m > threshold`; recovered is `m <= threshold - hysteresis`. With `lt`: breach is `m < threshold`; recovered is `m >= threshold + hysteresis`. `last_value` is updated at every evaluation.

| State | Condition at an evaluation | Result |
|-------|----------------------------|--------|
| no open episode | breach, `for_seconds` greater than 0 | create episode `pending`, `started_at` = now |
| no open episode | breach, `for_seconds` = 0 | create episode `firing` (`started_at` = `fired_at` = now) and a notification |
| `pending` | breach and now - `started_at` >= `for_seconds` | `firing`, `fired_at` = now, notification `firing` |
| `pending` | no breach | `cancelled`, `ended_at` = now, no notification |
| `firing` | recovered, `recovering_since` is null | set `recovering_since` = now |
| `firing` | recovered and now - `recovering_since` >= `recover_seconds` (0 resolves at once) | `resolved`, `ended_at` = now, notification `resolved` |
| `firing` | not recovered | `recovering_since` = null |
| `pending` or `firing` | the rule is disabled (`enabled` false) | `pending`: `cancelled`, `ended_at` = now, no notification; `firing`: `resolved`, `ended_at` = now, notification `resolved` |

A state change and its notification row are written in one transaction; the unique key `(instance_id, kind)` makes a second notification for the same transition impossible. Notification text: `[CRITICAL] High air temperature: greenhouse gh1 air_temp_c mean 36.2 > 35.0 for 300 s (episode 42)` and `[RESOLVED] High air temperature: greenhouse gh1 (episode 42, lasted 460 s)`; the severity tag is `[CRITICAL]` or `[WARNING]`. Each notification is also logged (10.8).

Worked timeline for the seed rule (`gt` 35.0, hysteresis 2.0, `for_seconds` 300, `recover_seconds` 120), evaluations every 10 seconds, times in seconds:

| t | m | Result |
|---|---|--------|
| 0 | 34.8 | no breach, nothing |
| 10 | 35.4 | episode created, `pending`, `started_at` = 10 |
| 20 to 300 | 36.0 | still `pending` (at 300: 290 seconds elapsed) |
| 310 | 36.1 | 300 seconds elapsed: `firing`, notification 1 (`firing`) |
| 320 | 34.0 | not recovered (needs <= 33.0): stays `firing` |
| 330 | 32.5 | recovered: `recovering_since` = 330 |
| 340 | 33.5 | not recovered: `recovering_since` = null |
| 350 | 32.0 | recovered: `recovering_since` = 350 |
| 360 to 460 | 32.0 | recovered; at 460 only 110 seconds have elapsed |
| 470 | 32.0 | 120 seconds elapsed: `resolved`, notification 2 (`resolved`) |

Result: exactly two notifications. A hovering value (35.1, 34.9, 35.1, 34.9, every 10 seconds, starting at t = 10) creates a `pending` episode at t = 10, cancels it at t = 20 (34.9 is no breach), creates the next at t = 30, and the pattern repeats: no notification, one `cancelled` row per 20 seconds.

**No-data rules.** A device is monitored by a `no_data` rule when it is active, in the rule's scope, its `last_seen_at` is not null (a device that never reported is not monitored; the dashboard shows it as `unknown`) and its silence `now - last_seen_at` is at most 600 seconds (a device silent for longer is treated as gone and no longer creates new episodes). The silent threshold is `missed_intervals * expected_interval_s` seconds (30 s for the seed rule). With no open episode and `silence > threshold`: create an episode `firing` directly (`subject_kind` `device`, `device_id` and the device's `greenhouse_id` set) with notification `firing`. With an open episode and (`silence <= 2 * expected_interval_s`, or the device is no longer active, or the rule is disabled): `resolved` with notification `resolved`. Worked example: `gh1-d003` last seen 10:00:00; the evaluation at 10:00:30 sees 30 s (not above 30), the one at 10:00:40 sees 40 s and fires; data returns at 10:02:00, and the evaluation at 10:02:10 sees at most 20 s and resolves. Suppression: if at least 80 percent of the monitored devices are silent (above their threshold) in the same cycle, no new `no_data` episodes are created in that cycle (the platform, not the sensors, is the likely fault) and `p08_worker_nodata_suppressed_total` is incremented; open episodes are not touched.

**Acknowledgement.** Allowed only in state `firing` and only once: set `ack_by_sub` (token `sub`), `ack_by_name` (`preferred_username`), `ack_at`, `ack_note`, `updated_at`; the state and notifications do not change. Housekeeping: the nightly retention run deletes `cancelled` episodes ended more than 7 days ago.

### 11.6 Backpressure and shedding

- Protocol bound: the broker sends at most `max_inflight_messages` (2,000) unacknowledged messages to the ingest session; further messages wait in the broker queue (up to 200,000). `p08_ingest_queue_depth` is the number of messages received and not yet acknowledged (at most 2,000).
- Shedding rule: the consumer keeps the average duration of the last 3 batch writes (it decides only once 3 writes have completed since the process started; before that nothing is shed). When it reaches `INGEST_SHED_ON_MS` (1,000 ms) the consumer starts shedding every reading whose metric has `priority` 2 (`humidity_pct`, `co2_ppm`, `soil_moisture_pct`); it stops when the average is `INGEST_SHED_OFF_MS` (500 ms) or less. `air_temp_c` (priority 1), status messages and alert evaluation are never shed. A burst alone does not shed: a healthy database writes 1,000 readings in tens of milliseconds, so a burst only fills the in-flight window and the broker queue.
- The consequence is data loss by design for priority 2 metrics while the database is slow; it is visible in `p08_ingest_shed_total{metric}` and in the log.

Worked numbers for AT-R17: with `INGEST_TEST_WRITE_DELAY_MS=5000`, one batch of 1,000 takes about 5.05 seconds, so the store absorbs about 200 readings per second. The simulator offers 2,000 per second (10 times), of which 500 per second are `air_temp_c`. For the first 15 seconds (three batches) nothing is shed and about 1,800 per second wait in the broker queue (about 27,000 messages); afterwards the average passes 1,000 ms and shedding starts: the consumer works through the queue at the speed of the writer, shedding the priority 2 messages it meets, so it consumes about 800 messages per second (200 stored `air_temp_c` plus about 600 shed) and about 1,200 per second keep accumulating in the broker queue. After 120 seconds about 150,000 messages wait there (27,000 + 105 x 1,200), below the 200,000 limit, so no `air_temp_c` message is lost. After the delay is removed the backlog drains within a few minutes (the `air_temp_c` messages are stored; priority 2 messages that are still queued are stored too once the average is 500 ms or less).

### 11.7 Worker loops and retention

| Loop | Period | Work |
|------|--------|------|
| Rollups | 30 s | section 11.3 |
| Alerts | 10 s | section 11.5 |
| Partitions | at start and every hour | `p08_ensure_partitions(today - 2, today + 2)` (UTC dates) |
| Retention | daily at 02:00 UTC | the steps below with `now` = current time |

Retention run for time `now`:
1. `raw`: `cutoff = now - keep_days * 24 hours`; for each name from `p08_expired_partitions('readings', cutoff)`: `ALTER TABLE readings DETACH PARTITION <name> CONCURRENTLY`, then `DROP TABLE <name>` (two separate statements outside a transaction block; detaching concurrently avoids blocking readers and writers).
2. `1m`: the same with `rollup_1m` and its `keep_days`.
3. `1h`: when `keep_days` is not null, `DELETE FROM rollup_1h WHERE bucket_start < now - keep_days * 24 hours` in chunks of 10,000 rows; when null, nothing.
4. Delete `cancelled` episodes older than 7 days.

Worked example: `now` = 2026-12-08 02:00 UTC with `keep_days` 30: `cutoff` = 2026-11-08 02:00. The partition `readings_20261107` has upper bound 2026-11-08 00:00, which is not after the cutoff, so it is dropped; `readings_20261108` has upper bound 2026-11-09 and stays. A reading is therefore kept for at least 30 days 2 hours and at most 31 days 2 hours.

### 11.8 Live stream data rules

- One poller in the API (not one per client) runs every second: `SELECT ... FROM latest_reading WHERE received_at > watermark - 2 seconds`, where the watermark is the greatest `received_at` seen; the 2-second overlap covers transactions that commit late. The poller remembers the last emitted `ts` per `(device, metric)` and emits a `reading` event only when `ts` is newer, so each pair produces at most one event per second.
- A second query per poll reads `alert_instance` rows with `updated_at > alert_watermark - 2 seconds` and `state` in (`firing`, `resolved`) and emits `alert` events (once per `(id, state, acknowledged)` combination).
- Each connected client receives only events of its allowed greenhouses; the device-to-greenhouse map is reloaded every 15 seconds. A heartbeat is sent every 15 seconds.
- A late or out-of-order reading never updates `latest_reading` (its `ts` is not newer), so it creates no event.

## 12. Security and identity

**What is protected:** integrity of readings (a forged reading could hide a real fire or cause false alarms), device credentials, the broker, per-greenhouse data, alert rules, admin functions, audit records.

### 12.1 Roles and permissions

| Operation | viewer | technician | admin | device | ingest service | worker |
|-----------|:------:|:----------:|:-----:|:------:|:--------------:|:------:|
| Read dashboards, series, alerts of own greenhouses | yes | yes | yes (all) | no | no | no |
| Open the live stream | yes | yes | yes | no | no | no |
| Acknowledge alerts | no | yes | yes | no | no | no |
| Register, disable, enable, rotate devices | no | no | yes | no | no | no |
| Create, change, delete rules; change retention | no | no | yes | no | no | no |
| Read the audit log | no | no | yes | no | no | no |
| Publish to `farm/{own code}/telemetry` and `/status` | no | no | no | yes | no | no |
| Subscribe to `farm/+/telemetry` and `farm/+/status` | no | no | no | no | yes | no |
| Write `readings`, `latest_reading`, `rollup_dirty_1m` | no | no | no | no | yes | no |
| Write rollups, alerts, notifications; drop partitions | no | no | no | no | no | yes |

Every admin write also writes an `audit_log` row in the same transaction. Admins can read everything; they cannot change anything without leaving an audit entry.

### 12.2 Tokens, roles and scoping

- Validation in `api`: signature (RS256 only, keys from `OIDC_JWKS_URL`, cached 10 minutes, refreshed at most once per 60 seconds for an unknown `kid`), `iss` equal to `OIDC_ISSUER` exactly, `aud` containing `OIDC_AUDIENCE` (the claim may be a string or a list), `exp` not passed and `nbf` not in the future (30 seconds leeway). Any failure is 401.
- Roles come from `realm_access.roles`; the effective role is the highest of `admin`, `technician`, `viewer`. A token without any of the three gets 403 on every operation except the open health routes. Every route checks its role (deny by default).
- Greenhouse scope: `admin` sees all six; others see the greenhouses in `user_greenhouse_access` for their `sub`. Any query by code (greenhouse, device, alert) that is outside the scope returns 404 `not_found`, the same answer as for a code that does not exist.
- Admin and ticket endpoints never log request bodies. Request bodies and query lengths are limited as in 10.2; `points`, the range (1,000 days) and the 10-second `statement_timeout` of `p08_api` bound a chart query.

### 12.3 Devices and broker

- Per-device login, client id bound to the user name, ACLs by `%u` (section 8.4); the password is 32 random bytes in base64url, shown once, stored only as a hash inside the broker; rotation invalidates the old password immediately.
- The broker has no anonymous access (`allow_anonymous false`); default ACLs deny publish and subscribe; the `ingest` user can only subscribe to the two filters; the `registry` user can only run dynamic-security commands. The MQTT port is published on `127.0.0.1` only.
- A device timestamp and value are untrusted: validation of 10.1 applies to every message, and the receive time is stored beside the device time.
- Transport in production would be TLS 1.2 or newer: device to broker on port 8883 with a CA-signed certificate (client certificates are stretch goal 7), browser to API through an HTTPS reverse proxy, API to Keycloak over HTTPS. In the sprint everything runs on loopback in plain text.

### 12.4 Secrets

No secret is committed: only `.env.example` with disposable local values is in the repository; `.env`, `simulator/credentials*.json` and the real device passwords are ignored by Git. Database roles are separate per process (section 9.5). Passwords never appear in logs, metrics, audit details or error bodies.

### 12.5 Threats and mitigations

| Threat | Mitigation |
|--------|------------|
| Anyone on the network publishes fake readings or reads data | Authentication and ACLs on the broker; loopback binding; test AT-R20 |
| A device impersonates another | Topic ACL with `%u`; client id bound to the user name; registry check in `ingest` |
| Stolen device keeps sending | Disable: broker `disableClient` (kick and refuse), registry status `disabled` rejects within 15 seconds (AT-R19) |
| A compromised or buggy device floods the system | 1,024-byte broker limit, 512-byte ingest limit, bounded in-flight window and queue, shedding (section 11.6) |
| Forged timestamps skew charts or alerts | `future_timestamp` and `too_old` rejection, `quality` flag, `received_at` stored |
| A user reads another greenhouse by changing an id | Scope check in every query, 404 for out-of-scope codes (AT-R21) |
| Viewer calls admin or acknowledge routes | Role check per route, 403 (AT-R14, AT-R21) |
| Token theft or replay | 5-minute access tokens, PKCE, issuer and audience checks, no token in URLs |
| Stream ticket replay | Single use, 30 seconds, bound to the user; stream ends at token expiry |
| SQL injection | Parameterised statements only; `metric`, codes and numbers validated before use |
| Expensive chart queries exhaust the database | Range and `points` limits, 10-second `statement_timeout`, 1 s p95 target (AT-R10) |
| Secrets leak through the repository or logs | `.env.example` only, no secrets in logs (10.8) |
| Admin action cannot be traced | `audit_log` row per admin write (AT-R23) |
| The database port is exposed | Published on `127.0.0.1` only; passwords for every role |

### 12.6 OWASP API Security Top 10 (2023)

| Item | Where it bites you | Control |
|------|--------------------|---------|
| API1 Broken Object Level Authorization | `/devices/{code}/series`, `/alerts/{id}` | Scope check per request; 404 outside the scope |
| API2 Broken Authentication | Unauthenticated stream or weak device login | Token on every route, ticket for SSE, per-device password |
| API3 Broken Object Property Level Authorization | Credentials or rule fields in normal responses | Credentials only in the two admin responses; separate response shapes per route |
| API4 Unrestricted Resource Consumption | `points`, huge ranges, message floods | Limits of 12.2, broker and ingest limits, shedding |
| API5 Broken Function Level Authorization | Viewer calls admin routes | Role matrix of 12.1 |
| API6 Unrestricted Access to Sensitive Business Flows | Ticket farming, repeated device creation | 10 tickets per minute, 5 streams, admin only registration |
| API7 Server Side Request Forgery | none: the API fetches only the configured JWKS URL | URL from configuration, never from a request |
| API8 Security Misconfiguration | Anonymous broker, exposed ports, default passwords | Section 8.4 files, loopback binding, `allow_anonymous false` |
| API9 Improper Inventory Management | Debug and metrics routes | Route table of 10.3 is the full inventory; `/metrics` is served only on a port published on `127.0.0.1` |
| API10 Unsafe Consumption of APIs | Trusting device payloads | Validation of 10.1; no outbound calls from `worker` |

## 13. Sprint plan

Each week ends with a demo against its exit criteria (commands below use the helpers of section 14.1). Hours sum to 90: 12 + 12 + 11 + 11 + 11 + 12 + 11 + 10. Every week uses only what earlier weeks built.

| Week | Hours | Phase | Deliverables | Requirements | Exit criteria (runnable) |
|------|-------|-------|--------------|--------------|--------------------------|
| 1 | 12 | Walking skeleton | Everything in 8.3 to 8.5; migrations `0001` to `0004`; a minimal `sim run` (flags `--devices`, `--codes`, `--interval-ms`, `--duration-s`, `--credentials`) and `sim probe`, `ingest` (one insert per message, no batching yet) and `api` with `/healthz`, JWT validation, `GET /greenhouses`, `GET /greenhouses/{code}/latest` | R-01, R-20, R-21 (REST part for `latest`) | AT-R01 passes; AT-R20 passes; `GET /greenhouses/gh1/latest` as greta shows a `gh1-d001` value less than 15 seconds old; `docker compose down -v --remove-orphans` then the checks of 8.5 step 9 list nothing |
| 2 | 12 | Ingestion pipeline | Full validation order, `quality`, de-duplication, batching (11.1), manual acknowledgement, retry and bisection, graceful shutdown, `ingest` metrics and `/readyz`, simulator flags `--copies`, `--garbage-every`, `sim late` | R-02 to R-06, N-06, R-22 (ingest part) | AT-R02, AT-R03, AT-R04, AT-R05, AT-R06, AT-N06 pass; `benchmark-report.md` has the batch-size table |
| 3 | 11 | Time-series storage | `ensure-partitions` command, `sim seed-history --part raw`, fixture F2 raw part loaded, partition pruning proof, size measurements of raw data | R-07, N-03 (raw part) | AT-R07 passes; AT-N03 passes for the raw part (bytes per reading and the raw-row projections in the report) |
| 4 | 11 | Rollups and series API | Migration `0005`; ingest step 6c; `worker` with the rollup loop and the partition loop; `backfill-rollups`; F2 rollup part (`sim seed-history --part rollup`, `backfill-rollups`); `GET /devices/{code}/series` and `GET /greenhouses/{code}/series`; rollup lag metric | R-08, R-09, R-10, N-03 (rollup part) | AT-R08, AT-R09, AT-R10 pass; AT-N03 passes completely (bytes per rollup row and the rollup projections added to the report) |
| 5 | 11 | Alerts and rule admin | Migration `0006`; alert loop (11.5), notifications, `GET /alerts`, acknowledgement, `/admin/rules`, `/admin/audit`; simulator flags `--override`, `--hover`, `--silence` | R-12, R-13, R-14, R-23 (rules), N-04 | AT-R12, AT-R13, AT-R14, AT-N04 pass |
| 6 | 12 | Identity, devices and live dashboard | Admin device endpoints with dynamic security, `sim provision`, stream tickets and SSE, dashboard with login, greenhouse grid and a greenhouse page with a 24-hour chart and live values | R-15, R-16, R-19, R-21 (full), R-20 (re-check) | AT-R15, AT-R16, AT-R19, AT-R21 pass; two users see different greenhouses in the browser |
| 7 | 11 | Backpressure, retention, packaging | Migration `0007`; `retention` command and the retention loop; shedding; `INGEST_TEST_WRITE_DELAY_MS`; `sim outage` and `sim storm`; `app/Dockerfile` and `compose.apps.yaml`; `PUT /admin/retention` | R-11, R-17, R-18, R-23 (retention), N-01, N-02, N-05 | AT-R11, AT-R17, AT-R18, AT-R23, AT-N01, AT-N02, AT-N05 pass |
| 8 | 10 | Hardening and demo | Dashboard alerts screen and admin page (section 14.7); metrics completeness; `docs/owasp.md`; backup and restore proven; `scripts/smoke.ps1` and `smoke.sh`; `contracts/openapi.yaml`; README; benchmark report and as-built notes; demo rehearsal | R-22 (final), all Musts re-checked | AT-R22 passes; the smoke script of 14.3 passes from a clean clone; the 15-minute demo of 14.5 runs |

**Week 1, every step.** Section 8 is the setup; these steps assemble the skeleton.

1. Do sections 8.1 to 8.5 up to and including the broker bootstrap.
2. Write `db/init/0001_core.sql` to `0004_grants.sql` from sections 9.1, 9.2 (only `readings` and `latest_reading`), 9.4 (only `p08_ensure_partitions`, for `readings`), 9.5 (the tables that exist) and 9.6 (registry seed). Apply them: `docker compose down -v --remove-orphans`, `docker compose up -d --wait`, then the bootstrap of 8.5 step 3.
3. Check the database: `docker compose exec -T db psql -U p08_owner -d p08 -At -c "SELECT count(*) FROM device"` prints `300`; the same with `SELECT count(*) FROM pg_inherits WHERE inhparent = 'readings'::regclass` prints `5`; with `SELECT tableowner FROM pg_tables WHERE tablename = 'readings'` prints `p08_worker`.
4. Scaffold your stack (8.6) and write a configuration module that reads the variables of 8.4 and stops with a message naming the missing variable.
5. Write `sim run` for one device (the file `simulator/credentials.json` of 10.6): connect, publish `online`, then 4 messages per tick (10.1 payload, signal model of 10.6). Check: the summary line prints `acked=` equal to `published=`.
6. Write `ingest` with steps 1 to 3 of 11.1 limited to the checks `bad_json`, `unknown_device`, `unknown_metric`; insert each accepted reading with a plain `INSERT ... ON CONFLICT DO NOTHING`, upsert `latest_reading`, update `device_status`, then acknowledge.
7. Write `api` with `/healthz`, token validation (12.2), `GET /greenhouses` and `GET /greenhouses/{code}/latest` with scoping (9.6 access rows).
8. In three terminals (each with `.env` loaded) start `p08 ingest` and `p08 api` (10.7 gives the folder and form per stack) and `sim run --devices 1 --duration-s 60` from the `simulator` folder (10.6).
9. Get greta's token (8.5 step 7), then `curl` the endpoint. PowerShell: `Invoke-RestMethod -Uri "http://127.0.0.1:$env:API_PORT/greenhouses/gh1/latest" -Headers @{ Authorization = "Bearer $token" }`; bash: `curl -s -H "Authorization: Bearer $TOKEN" "http://127.0.0.1:$API_PORT/greenhouses/gh1/latest" | jq .`. Expected: the shape of 10.3 with `gh1-d001` metrics and `ts` less than 15 seconds old; the same call for `gh3` returns 404.
10. Run AT-R20 and AT-R01 of section 14.1, then tear down (8.5 step 9).

## 14. Verification

### 14.1 Acceptance tests

Conventions used by every test:
- `PSQL "<sql>"` means `docker compose exec -T db psql -U p08_owner -d p08 -At -c "<sql>"`.
- `SINCE` is the UTC time immediately before the test starts (`SELECT now()` through `PSQL`).
- `TOKEN(user)` is the access token of the user from 8.5 step 7 (`greta-local-fake`, `joao-local-fake`, `mei-local-fake`, `adam-local-fake`); tokens last 5 minutes, fetch a new one for long tests.
- Metrics: PowerShell `curl.exe -s http://127.0.0.1:9101/metrics`; bash `curl -s http://127.0.0.1:9101/metrics` (`9103` for `worker`, `8480` for `api`).
- `sim` is the simulator command of 10.6 and prints its summary line when it ends.
- No-data reset helper (run it between a test that used many devices and a no-data test, while nothing publishes; without it the devices of the earlier test are still monitored for 10 minutes and can trigger the suppression rule of 11.5): `PSQL "UPDATE device_status SET last_seen_at = NULL"` and `PSQL "UPDATE alert_instance SET state = 'cancelled', ended_at = now(), updated_at = now() WHERE subject_kind = 'device' AND state IN ('pending', 'firing')"`.

| AT | Given | When | Then |
|----|-------|------|------|
| AT-R01 | Week 1 stack running with devices `gh1-d001` to `gh1-d005` | `sim run --devices 5 --interval-ms 10000 --duration-s 60`; then `sim probe --code gh1-d001 --metric air_temp_c --start-value 30.01 --count 1 --interval-s 1` | The summary shows `acked` between 100 and 140; `PSQL "SELECT count(*) FROM readings WHERE ts >= '<SINCE>'"` equals `acked` (plus 1 for the probe); `SELECT count(DISTINCT (device_id, metric_id)) FROM readings WHERE ts >= '<SINCE>'` is 20; the row with `value = 30.01` has `device_id` of `gh1-d001`, `metric_id` 1 and the `ts` printed by the probe |
| AT-R02 | Stack of week 2 running | `sim run --devices 5 --interval-ms 1000 --duration-s 600 --garbage-every 100` | `garbage` in the summary equals `floor(published / 100)` (about 120); the sum of `p08_ingest_rejected_total` over all labels increased by exactly `garbage`; each of the 8 reasons `payload_too_large`, `bad_json`, `bad_schema`, `unknown_metric`, `unit_mismatch`, `out_of_range`, `future_timestamp`, `too_old` increased by `garbage / 8` rounded up or down; stored rows equal `acked - garbage`; `GET /readyz` of `ingest` still returns 200 |
| AT-R03 | One device | `sim run --codes gh1-d001 --interval-ms 10000 --duration-s 30 --copies 5` | Stored rows since `SINCE` equal the number of distinct messages (`published / 5`); `p08_ingest_readings_duplicate_total` increased by `4 * published / 5`; `SELECT count(*) - count(DISTINCT (device_id, metric_id, ts))` over those rows is 0 |
| AT-R04 | Stack of week 2, device `gh1-d001` | (1) `sim late --code gh1-d001 --metric air_temp_c --age-hours 23 --count 100`; (2) `sim late --code gh1-d001 --metric air_temp_c --age-hours 25 --count 10` | (1) 100 new rows with `quality = 1`; `SELECT tableoid::regclass, count(*) FROM readings WHERE device_id = 1 AND metric_id = 1 AND received_at >= '<SINCE>' GROUP BY 1` lists the partition of each reading's UTC day (one or two names); `too_old` counter unchanged. (2) `p08_ingest_rejected_total{reason="too_old"}` increased by 10; no new rows |
| AT-R05 | Stack of week 2 | `sim run --devices 5 --interval-ms 10 --duration-s 60` (about 2,000 messages per second) | The `p08_ingest_batch_size_count` increase is at most `stored / 100` (mean batch of 100 or more); no batch is larger than 1,000 (`le="1000"` bucket equals `_count`); `docs/benchmark-report.md` states the batch policy and a measured table of throughput for batch sizes 1, 100 and 1,000 |
| AT-R06 | Stack of week 2 | `sim run --devices 5 --interval-ms 10 --duration-s 120`; at 40 seconds kill `ingest` (PowerShell `Stop-Process -Id <pid> -Force`; macOS and Linux `kill -9 <pid>`; container `docker kill p08-ingest-1`); restart it at 50 seconds | After the run ends and `p08_ingest_queue_depth` is 0 for 30 seconds, the rows with `ts >= SINCE` equal `acked` in the summary; the `readings_duplicate_total` counter is above 0 when messages were in flight at the kill (not required) |
| AT-R07 | Fixture F2 loaded (14.6; the raw part is enough) | `PSQL "EXPLAIN (ANALYZE, COSTS OFF) SELECT count(*) FROM readings WHERE device_id = 1 AND metric_id = 1 AND ts >= now() - interval '1 hour'"` | The plan scans `readings_<today UTC>` (and `readings_<yesterday UTC>` only when the hour spans 00:00 UTC) and shows `Subplans Removed: <n>` with `n` at least 29; `SELECT count(*) FROM pg_inherits WHERE inhparent = 'readings'::regclass` is at least 31 |
| AT-R08 | Fixture F2 with rollups backfilled | Compare `readings` and `rollup_1m` for the last 24 complete hours: group `readings` by `device_id, metric_id, date_trunc('minute', ts)` and full-outer-join it with `rollup_1m` on that key; then compare minute buckets with `rollup_1h` the same way | The number of rows where a side is missing, `count` or `min` or `max` differ, or the absolute sum difference exceeds 0.000001 is 0 for both comparisons |
| AT-R09 | Fixture F2, `worker` running; pick the minute `T0` three hours ago for `gh1-d001`, `air_temp_c`; record its `sample_count` n, `sum_value` s and the hour bucket's `sample_count` h | `sim late --code gh1-d001 --metric air_temp_c --at <T0 + 3.5 s as RFC 3339> --value 25.0` | Within 5 minutes the minute bucket has `sample_count` n + 1 and `sum_value` s + 25.0 (tolerance 0.000001), and the hour bucket has `sample_count` h + 1 |
| AT-R10 | Fixture F2, `api` running, greta's token | For `gh1-d001` and for greenhouse `gh1`, request `metric=air_temp_c` with `from` and `to` spanning 1 hour, 24 hours, 30 days and 365 days ending now; then 200 sequential requests per route (50 per range) timed as in 14.4; then a range of 1,001 days, `points=59`, and `metric=air_temp_c'--` (an injection attempt) | `points` lengths are 60 or 61, 288 or 289, 720 or 721, 365 or 366 with `bucket_seconds` 60, 300, 3600, 86400 and `source` `rollup_1m`, `rollup_1m`, `rollup_1h`, `rollup_1h`; p95 under 200 ms for the device route and under 1,000 ms for the greenhouse route; the last three requests return 400 `validation_error` |
| AT-R11 | Fixture F2 (31 raw partitions `readings_<D-30>` to `readings_<D>`), `D` = today UTC; a loop issuing `SELECT count(*) FROM readings WHERE device_id = 1 AND metric_id = 1 AND ts >= now() - interval '1 hour'` every 100 ms | `p08 retention --now <D + 10 days at 02:00Z>` | The command prints 10 lines `dropped readings_...` for the days `D-30` to `D-21`; `readings_<D-20>` and newer remain; the query loop saw no error and no query took 1 second or more; `SELECT count(*) FROM rollup_1h` is unchanged; running it again prints nothing |
| AT-R12 | `worker`, `ingest`, `api` running; devices `gh1-d001` to `gh1-d005` live; Adam creates rule `AT heat` via `POST /admin/rules` (greenhouse `gh1`, `air_temp_c`, `gt`, 35, hysteresis 2, `for_seconds` 30, `recover_seconds` 20, `critical`) | (1) `sim run --devices 5 --interval-ms 2000 --duration-s 90 --override gh1:air_temp_c=36.0`; (2) `sim run --devices 5 --interval-ms 2000 --duration-s 90 --override gh1:air_temp_c=30.0`; (3) `sim run --devices 5 --interval-ms 2000 --duration-s 120 --hover gh1:air_temp_c=34.9,35.1,10` | After (1) and (2): for that rule exactly 2 notifications, one `firing` and one `resolved` (`PSQL "SELECT n.kind, count(*) FROM notification n JOIN alert_instance i ON i.id = n.instance_id WHERE i.rule_id = <id> GROUP BY 1"`); the episode's `fired_at - started_at` is between 30 and 40 seconds; `ended_at - recovering_since` is at least 20 seconds. After (3): no new notification for the rule and at least 4 new `cancelled` episodes |
| AT-R13 | Seed rule `Device silent`; `sim run --devices 5 --duration-s 30` was run first and (1) starts within 10 seconds after it ends (if all five devices are silent at once, the suppression rule of 11.5 correctly creates no episode) | (1) `sim run --devices 5 --interval-ms 10000 --duration-s 180 --silence gh1-d003`; (2) `sim run --devices 5 --interval-ms 10000 --duration-s 60` | After (1): `gh1-d003` has an episode `firing` with `started_at` between 30 and 40 seconds after its `device_status.last_seen_at` at the start of the silence; no other device has an episode. After (2): the episode is `resolved` within 30 seconds after the first new reading was received |
| AT-R14 | A `firing` episode in `gh1` (from AT-R12 step 1, acknowledged before AT-R12 step 2 runs; Joao may see `gh1`); after AT-R12 step 2 the same episode is `resolved` | Joao: `POST /alerts/<id>/ack` with `{"note":"fan replaced"}`; then the same again; then Greta: `POST /alerts/<id>/ack` | Joao's first call returns 200 with `acknowledged` true, `ack_by` `joao`, `ack_at` set, `ack_note` `fan replaced`; the state is still `firing`; the notification count is unchanged; Joao's second call returns 409; Greta's call returns 403 (role check before scope check); Mei (viewer, all greenhouses) gets 403 as well; after AT-R12 step 2, an acknowledgement of the now `resolved` episode returns 409 |
| AT-R15 | Week 6 stack; Greta's browser logged in to the dashboard; a stream captured with a ticket of Greta (`curl.exe -N "http://127.0.0.1:8480/stream?ticket=<ticket>"` redirected to a file) | `sim probe --code gh1-d001 --metric air_temp_c --start-value 30.01 --step 0.01 --count 20 --interval-s 5` | For each of the 20 probe values the capture contains a `reading` event; `server_time - ts` has a 95th percentile (the 19th smallest of 20) under 3 seconds; in the browser the `gh1-d001` temperature tile shows 30.01 within 3 seconds without a reload |
| AT-R16 | `sim provision --count 300` done; stream captured as Mei | `sim run --devices 300 --interval-ms 600 --duration-s 60` | In the capture, for every `(device, metric)` pair there are at most 61 `reading` events and no two events of one pair have `server_time` less than 0.9 seconds apart |
| AT-R17 | Containers of week 7 started with `INGEST_TEST_WRITE_DELAY_MS=5000` set in the shell before `docker compose up`; `docker stats --no-stream` sampled every 10 seconds | `sim run --devices 5 --interval-ms 10 --duration-s 120` (about 2,000 messages per second, 10 times the capacity of about 200 per second); afterwards restart `ingest` with the delay at 0 and wait until `p08_ingest_queue_depth` is 0 | The memory of the `ingest` container at 120 s is at most 1.25 times its value at 30 s; `p08_ingest_queue_depth` never exceeds 2,000 and `p08_ingest_shed_total{metric="humidity_pct"}` is above 0 while `{metric="air_temp_c"}` is 0; after draining, the `air_temp_c` rows since `SINCE` equal the `air_temp_c` count of the summary |
| AT-R18 | `sim provision --count 300` done, containers running | `sim storm --devices 300 --jitter off`, then `sim storm --devices 300 --jitter on` | Both runs print `reconnected=300` with `seconds` of at most 60; no container restarted (`docker compose ps` shows no restarts); counting the broker log lines `New client connected` per second (`docker compose logs --no-log-prefix broker`) the peak is above 250 per second without jitter and at most 100 per second with jitter |
| AT-R19 | `api` running, Adam's token, week 6 stack | (1) `sim provision --count 20`; (2) `POST /admin/devices` with `{"greenhouse":"gh1"}` and publish as the new device with the returned credentials (`sim run --codes gh1-d051 --duration-s 10` after adding the credentials to the file); (3) `PATCH /admin/devices/gh1-d051` with `{"status":"disabled"}` while it publishes; (4) `PATCH` with `{"status":"active"}`; (5) `POST /admin/devices/gh1-d051/credentials` | (1) exit 0 and a file with 20 entries; the old development password of `gh1-d001` is refused by the broker afterwards (`docker compose exec broker mosquitto_pub -h 127.0.0.1 -i gh1-d001 -u gh1-d001 -P gh1-d001-local-only -t farm/gh1-d001/telemetry -m x` prints `not authorised`). (2) 201 with `Location`, `Cache-Control: no-store`, a 43-character password and `device_status` row; readings stored. (3) The device's connection closes within 5 seconds; a new connection with its credentials is refused; any message that still arrives is rejected `device_disabled` within 60 seconds. (4) The device connects and is stored again after at most 15 seconds. (5) The old password is refused, the new one works; `audit_log` has `device.register`, `device.disable`, `device.enable`, `device.rotate` rows for the device with `actor_name` `adam` and no password in `detail`; the `api` log contains none of the returned passwords; a viewer calling these routes gets 403 |
| AT-R20 | Broker bootstrapped | (1) `docker compose exec broker mosquitto_pub -h 127.0.0.1 -u gh1-d001 -P <password> -i gh1-d001 -q 1 -t farm/gh1-d002/telemetry -m '<valid payload with value 12.34>'`; (2) `docker compose exec broker mosquitto_sub -h 127.0.0.1 -u gh1-d001 -P <password> -i gh1-d001 -t 'farm/#' -W 10` while another device publishes; (3) `docker compose ps --format "{{.Name}} {{.Ports}}"` | (1) After 10 seconds `PSQL "SELECT count(*) FROM readings WHERE device_id = 2 AND value = 12.34"` is 0. (2) The subscriber receives nothing (the subscription is refused; the client may print a denied or no-subscription notice). (3) Every published port in the output starts with `127.0.0.1:`; none starts with `0.0.0.0:` or `[::]:` |
| AT-R21 | Week 6 stack; `sim provision --count 300` done; `sim run --codes gh3-d001,gh3-d002 --interval-ms 2000 --duration-s 420` running | Greta: `GET /greenhouses`, `GET /greenhouses/gh3/latest`, `GET /devices/gh3-d001/series?metric=air_temp_c&from=<ts>&to=<ts>`; Joao: `GET /greenhouses`; Greta's stream captured for 60 seconds; a stream kept open for 6 minutes; a request with an expired token; 11 requests of `POST /stream/tickets` by Greta within one minute; a token of the Keycloak `master` realm (`client_id=admin-cli`, user `kcadmin`, token endpoint `/realms/master/protocol/openid-connect/token`) sent to `GET /greenhouses` | Greta's list is `gh1`, `gh2`; the other two Greta calls return 404 `not_found`; Joao's list is `gh1`, `gh3`; Greta's capture contains no event with `greenhouse` `gh3`, and the `api` log contains no `ticket=` text; the long stream receives `reauth` and closes within 300 seconds after the access token it was opened with was issued; the expired token and the `master` realm token get 401 with `WWW-Authenticate: Bearer`; the 11th ticket request returns 429 with a `Retry-After` header; Greta calling `POST /admin/devices` gets 403 |
| AT-R22 | Containers or host processes running after a load test and at least one API request | Fetch `/metrics` of `ingest` (9101), `worker` (9103) and `api` (8480) | All 19 metric names of 10.5 appear (`# TYPE` lines): 9 in `ingest`, 7 in `worker`, 3 in `api`; `p08_ingest_batch_size_count` and `p08_worker_rollup_lag_seconds` have values; no label value is a device code |
| AT-R23 | Adam's token; `sim run --devices 5 --interval-ms 2000 --duration-s 300` running | `POST /admin/rules` (a new threshold rule `AT soil` for `gh1`, `soil_moisture_pct`, `gt`, 10, hysteresis 1, `for_seconds` 0, `recover_seconds` 0, `warning`; the live values near 35 breach it); `PUT /admin/rules/<id>` changing the threshold to 90 and `enabled` to false; `PUT /admin/retention/raw` with `{"keep_days":20}`; `POST /admin/rules` for a second rule `AT unused` (any valid body with `enabled` false) followed by `DELETE /admin/rules/<id of AT unused>`; `DELETE /admin/rules/<id of AT soil>`; `POST /admin/rules` with a 20,000-byte body; a viewer calls the same routes | Each call returns the documented status (201, 200, 200, 201, 204, then 409 for the rule `AT soil` because it has an episode, 413 for the large body); after the first `POST` a `firing` episode of `AT soil` exists within 20 seconds; after the `PUT` that episode is `resolved` within 20 seconds (rule disabled, 11.5); `audit_log` has `rule.create`, `rule.update`, `retention.update`, `rule.delete` rows with `actor_name` `adam` and no row for the rejected `DELETE`; `PUT /admin/retention/raw` with `{"keep_days":400}` returns 400; the viewer gets 403 on every call; restore `keep_days` to 30 |
| AT-N01 | `sim provision --count 300` done, containers running, nothing shed (`shed_total` 0) | `sim run --devices 300 --interval-ms 600 --duration-s 600` (2,000 messages per second; the run counts only if `published / 600` is at least 1,900) | `PSQL "SELECT count(*) FROM readings WHERE ts >= '<SINCE>'"` equals `acked`; for `p08_ingest_publish_to_stored_seconds` the bucket `le="2"` divided by `_count` is at least 0.95; `rejected` and `shed` unchanged |
| AT-N02 | `sim provision --count 300` done, system idle | `sim outage --devices 300 --minutes 14` | `acked` is 100,800; within 300 seconds after the start `p08_ingest_queue_depth` is 0 and `SELECT count(*) FROM readings WHERE received_at >= '<SINCE>'` is 100,800; `rejected` and `shed` unchanged; memory of `ingest` stays within 1.25 times its idle value |
| AT-N03 | Fixture F2: raw part loaded (week 3); rollup part and backfill done (week 4, for the rollup measurements) | `PSQL "SELECT pg_total_relation_size('readings_<one full day>')"` and `SELECT count(*)` of that partition; the same for one `rollup_1m` partition and for `rollup_1h` | `docs/benchmark-report.md` states bytes per reading (heap plus index), per `rollup_1m` row and per `rollup_1h` row, and the projections: raw 3,784,320,000 rows per year without retention, 311,040,000 rows (30 days of 10,368,000) with retention; `rollup_1m` 155,520,000 rows (90 days of 1,728,000); `rollup_1h` 10,512,000 rows per year; each multiplied by the measured bytes |
| AT-N04 | The episode of AT-R12 step 1 | Read `started_at`, `fired_at` of the `AT heat` episode | `fired_at - (started_at + 30 s)` is at most 30 seconds (in practice 0 to 10 seconds) |
| AT-N05 | Containers of week 7 running during AT-N01 | Three samples of `docker stats --no-stream --format "{{.Name}} {{.MemUsage}}"` and `docker inspect --format "{{.Name}} {{.HostConfig.Memory}}"` for every container of the project | The sum of the memory used is under 6 GB in every sample; every container shows a non-zero memory limit |
| AT-N06 | Stack of week 2 | `sim late --code gh1-d001 --metric air_temp_c --age-hours 0.04 --count 5` and `--age-hours 0.1 --count 5`; plus the garbage run of AT-R02 | The 0.04-hour readings (144 seconds) have `quality = 0`, the 0.1-hour readings (360 seconds) have `quality = 1`; every row has `received_at` later than `ts`; the `future_timestamp` counter increased in AT-R02 |

### 14.2 Traceability

| Requirement | Story | Operation or screen | Entities | AT | Week |
|-------------|-------|---------------------|----------|----|------|
| R-01 | S9 | `farm/{code}/telemetry`, `ingest` | `readings`, `latest_reading`, `device_status` | AT-R01 | 1 |
| R-02 | S9 | validation order 10.1 | `metric`, `device` | AT-R02 | 2 |
| R-03 | S9 | `ON CONFLICT` in 11.1 | `readings` | AT-R03 | 2 |
| R-04 | S7, S9 | late path 11.1, `sim late` | `readings`, `rollup_dirty_1m` | AT-R04 | 2 |
| R-05 | S7 | batch flush 11.1 | `readings` | AT-R05 | 2 |
| R-06 | S7 | manual acknowledgement 11.1 | `readings` | AT-R06 | 2 |
| R-07 | S5, S8 | partition DDL, `ensure-partitions` | `readings` partitions | AT-R07 | 3 |
| R-08 | S5 | rollup loop, `backfill-rollups` | `rollup_1m`, `rollup_1h`, dirty tables | AT-R08 | 4 |
| R-09 | S9 | dirty queue 11.3 | `rollup_dirty_1m`, `rollup_dirty_1h` | AT-R09 | 4 |
| R-10 | S2, S5 | `GET /devices/{code}/series`, `GET /greenhouses/{code}/series`; greenhouse page chart | `rollup_1m`, `rollup_1h`, `device` | AT-R10 | 4 (chart 6) |
| R-11 | S8 | `retention` command, retention loop | partitions, `rollup_1h`, `retention_policy` | AT-R11 | 7 |
| R-12 | S3 | alert loop 11.5 | `alert_rule`, `alert_instance`, `notification`, `latest_reading` | AT-R12 | 5 |
| R-13 | S4 | alert loop 11.5 | `alert_instance`, `device_status` | AT-R13 | 5 |
| R-14 | S10 | `GET /alerts`, `POST /alerts/{id}/ack`; alerts screen | `alert_instance` | AT-R14 | 5 (screen 8) |
| R-15 | S1 | `POST /stream/tickets`, `GET /stream`; grid and greenhouse page | `latest_reading` | AT-R15 | 6 |
| R-16 | S1 | poller 11.8 | `latest_reading` | AT-R16 | 6 |
| R-17 | S7 | shedding 11.6 | none | AT-R17 | 7 |
| R-18 | S7 | `sim storm` | none | AT-R18 | 7 |
| R-19 | S6 | `/admin/devices` routes; admin page | `device`, `device_status`, `audit_log` | AT-R19 | 6 (page 8) |
| R-20 | S6 | broker role `p08-device` | none | AT-R20 | 1 (re-run 6) |
| R-21 | S1 | all user routes, stream | `user_greenhouse_access` | AT-R21 | 1 and 6 |
| R-22 | S12 | `/metrics`, `/readyz` | none | AT-R22 | 2, 4, 5, 8 |
| R-23 | S11 | `/admin/rules`, `/admin/retention`, `/admin/audit` | `alert_rule`, `retention_policy`, `audit_log` | AT-R23 | 5 and 7 |
| N-01 | S7 | `sim run`, `ingest` | `readings` | AT-N01 | 7 |
| N-02 | S7 | `sim outage` | `readings` | AT-N02 | 7 |
| N-03 | S8 | benchmark report | `readings`, rollups | AT-N03 | 3 (raw part), 4 (rollups) |
| N-04 | S3 | alert loop | `alert_instance` | AT-N04 | 5 |
| N-05 | S7 | `compose.apps.yaml` | none | AT-N05 | 7 |
| N-06 | S9 | validation 10.1 | `readings.quality` | AT-N06 | 2 |

### 14.3 Smoke test (scripted, one command)

Write `scripts/smoke.ps1` (Windows PowerShell) and `scripts/smoke.sh` (bash) that run these steps in order, print `PASS` or `FAIL <step>`, and always run the last step, even after a failure (`try ... finally` in PowerShell, `trap ... EXIT` in bash). It uses a separate Compose project and other host ports, so it can run next to your development stack.

1. Set the port overrides and the broker host (the compose files and the simulator read them). PowerShell: `$env:DB_PORT='55442'; $env:MQTT_PORT='18840'; $env:KEYCLOAK_PORT='8290'; $env:API_PORT='8490'; $env:INGEST_METRICS_PORT='9111'; $env:WORKER_METRICS_PORT='9113'; $env:MQTT_HOST='127.0.0.1'`. bash: the same names with `export`.
2. `docker compose -p p08-smoke -f compose.yaml -f compose.apps.yaml up -d --build --wait`. Expected: six services `Healthy`.
3. `docker compose -p p08-smoke -f compose.yaml -f compose.apps.yaml exec broker sh /bootstrap/bootstrap.sh`. Expected: no output.
4. `sim provision --count 20 --out credentials-smoke.json` in the `simulator` folder (the file name matches `.gitignore`). Expected: exit 0. Every later `sim` call of this smoke test adds `--credentials credentials-smoke.json`, except `sim provision`; delete the file in the last step.
5. `GET http://127.0.0.1:8490/healthz` returns 200; `GET http://127.0.0.1:9111/readyz` returns 200 with `"mqtt":"connected"`.
6. `sim run --devices 20 --interval-ms 10000 --duration-s 30`. Expected: `acked` at least 216 (90 percent of 240); `GET /greenhouses/gh1/latest` as Adam lists 50 devices of which 20 have a non-null `air_temp_c`.
7. Duplicates and garbage: `sim run --codes gh1-d001 --interval-ms 10000 --duration-s 5 --copies 2` increases `p08_ingest_readings_duplicate_total` by 4 and stored rows by 4; `sim run --codes gh1-d001 --interval-ms 10000 --duration-s 5 --garbage-every 1` increases `p08_ingest_rejected_total` by 4 and stored rows by 0.
8. Publish as device `gh1-d001` to `farm/gh1-d002/telemetry` (AT-R20 step 1 with the provisioned password): after 5 seconds no row of `gh1-d002` has the published value.
9. Series: `GET /devices/gh1-d001/series` for the last hour returns 200 with `bucket_seconds` 60; for the last 30 days returns 200 with `bucket_seconds` 3600 (empty buckets are fine).
10. Always: delete `simulator/credentials-smoke.json`, run `docker compose -p p08-smoke -f compose.yaml -f compose.apps.yaml down -v --remove-orphans`, then check that `docker ps -a --filter "name=p08-smoke"`, `docker volume ls --filter "name=p08-smoke"` and `docker network ls --filter "name=p08-smoke"` list nothing.

### 14.4 Measuring latency percentiles

p95 of 200 sequential requests (the 190th smallest value). Windows PowerShell (`$url` and `$token` set):

```powershell
$t = 1..200 | ForEach-Object { (Measure-Command { Invoke-RestMethod -Uri $url -Headers @{ Authorization = "Bearer $token" } | Out-Null }).TotalMilliseconds }
($t | Sort-Object)[189]
```

macOS and Linux (`URL` and `TOKEN` set; prints seconds):

```bash
for i in $(seq 200); do curl -s -o /dev/null -w "%{time_total}\n" -H "Authorization: Bearer $TOKEN" "$URL"; done | sort -n | sed -n 190p
```

Check that the first line of the benchmark report records the machine (CPU, RAM, disk, OS, Docker memory limit).

### 14.5 Demo script (15 minutes)

Preconditions: containers of week 7 running, `sim provision --count 300` done, fixture F2 loaded, dashboard open as Greta in one window and Adam in another.

1. Run `sim run --devices 300 --interval-ms 10000 --duration-s 0`. Expected: Greta's grid shows `gh1` and `gh2` cards updating every few seconds; the greenhouse page shows `connection` online and a 24-hour chart. Stop it with Ctrl+C.
2. Break the cooling: run `sim run --devices 5 --interval-ms 2000 --duration-s 400 --override gh1:air_temp_c=36.0`. Expected: the seed rule `High air temperature` (300 seconds) for `gh1` is `firing` on the alerts screen between 300 and 320 seconds after the first reading, and exactly one `firing` notification row exists for that rule (the rule `AT heat` of AT-R12, if you created it, fires after 30 to 40 seconds and has its own notification).
3. Joao acknowledges it with the note `fan replaced`; the screen shows who and when.
4. Run `sim run --devices 5 --interval-ms 2000 --duration-s 200 --override gh1:air_temp_c=30.0`. Expected: one `resolved` notification for the seed rule between 120 and 140 seconds after the values are below 33.0.
5. Run the no-data reset helper of 14.1, then `sim run --devices 5 --interval-ms 10000 --duration-s 30`, then start `sim run --devices 5 --interval-ms 10000 --duration-s 120 --silence gh1-d003` within 10 seconds after the first run ends (otherwise all five devices are silent and the suppression rule of 11.5 creates no episode). Expected: a `Device silent` alert for `gh1-d003` within 35 seconds after the second run starts (the silence counts from the last reading of the first run).
6. Run `sim outage --devices 300 --minutes 14` while watching `http://127.0.0.1:9101/metrics`: `p08_ingest_queue_depth` rises to about 2,000 and returns to 0 within 5 minutes; the `docker stats` memory of `ingest` stays flat.
7. Show `EXPLAIN` of AT-R07 (partition pruning) and the 365-day chart of `gh1-d001` (365 points).
8. Run `p08 retention --now <today + 10 days at 02:00Z>` (as AT-R11): 10 partitions dropped; the 365-day chart is unchanged.
9. As Greta open `http://127.0.0.1:8480/greenhouses/gh3/latest` through the dashboard URL bar or `curl`: 404; Greta's grid shows no `gh3`.
10. Show `docs/owasp.md`, `docs/benchmark-report.md` and the output of `docker compose -f compose.yaml -f compose.apps.yaml down -v --remove-orphans`.

### 14.6 Test data

| Fixture | How to create | Content |
|---------|---------------|---------|
| F1 smoke | 14.3 | 20 devices, 30 seconds, 240 expected readings |
| F2 month | Week 3 (raw part), in order: `p08 ensure-partitions --from <today - 30 days> --to <today>`; `sim seed-history --devices 20 --days 30 --part raw`. Week 4, after migration `0005` (rollup part), in order: `p08 ensure-partitions --from <today - 30 days> --to <today>` (creates the missing `rollup_1m` partitions); `sim seed-history --devices 20 --days 30 --part rollup --rollup-days 365`; `p08 backfill-rollups --from <today - 30 days> --to <now>`. Run each seed part once on empty tables; a second run conflicts | Devices `gh1-d001` to `gh1-d020`, 4 metrics, 10-second spacing, 30 days: 20 x 4 x 259,200 = 20,736,000 raw rows (about 2 GB, 2 to 6 minutes); `rollup_1m` for 30 days; `rollup_1h` for 365 days (the hours before day 30 are synthetic rows) |
| F3 load | `sim run --devices 300 --interval-ms 600` | 1,200 readings per 600 ms = 2,000 per second, equal rate for all devices, values from the signal model |
| F4 outage | `sim outage --devices 300 --minutes 14` | 300 x 4 x 84 = 100,800 readings with timestamps from 14 minutes ago to now, 10-second spacing per series |

All fixtures use the signal model of 10.6 (uniform noise); no gaps and no outliers unless a flag adds them.

### 14.7 Dashboard screens

| Route | Role | Content and states |
|-------|------|--------------------|
| `/` | any | Grid of one card per greenhouse from `GET /greenhouses`: name, number of open alerts, the mean of the latest `air_temp_c`, `humidity_pct`, `co2_ppm`, `soil_moisture_pct` over the devices; updated by the stream; states: loading, empty ("no greenhouses assigned"), error with retry |
| `/greenhouses/:code` | any | Device table from `latest` (device, connection, last seen, four values), a chart of the greenhouse series for the last 24 hours with a metric selector and a range selector (1 hour, 24 hours, 30 days, 365 days); gaps (`count` 0) are drawn as breaks; live values from the stream; a 404 shows "not found" |
| `/alerts` | any (acknowledge: technician, admin) | Table from `GET /alerts` (default states), filters for state and greenhouse, an Acknowledge button with a note field |
| `/admin` | admin | Devices (list, register, disable or enable, rotate; credentials shown once in a dialog with a copy button and a warning), rules (list with enable toggle), retention (list) |
| login | none | Redirect to Keycloak (code flow with PKCE); on return the token is kept in memory only; logout calls the Keycloak end-session endpoint |

The stream is reconnected as in 10.4. All screens show loading and error states and keyboard-reachable controls.

## 15. Grading rubric

Score each criterion 0 (missing), 1, 3 or 5 (no other values); percent = sum of (weight x score / 5). Pass is 60 percent; 85 percent or more is portfolio grade.

| Criterion | Weight | 1 (beginner) | 3 (solid) | 5 (excellent) |
|-----------|--------|--------------|-----------|---------------|
| Ingestion correctness | 20 | AT-R01 passes; duplicates or garbage break it | AT-R02, R03, R04, R05, R06, N06 pass | Also AT-N01 and AT-N02 pass with the evidence in the report, and the retry and bisection path is tested with an injected failure |
| Storage and rollups | 20 | Partitions exist (AT-R07) | AT-R07, R08, R09, R10 pass | Also AT-R11 and AT-N03 pass; the report explains each measured number |
| Alerting | 10 | A threshold alert fires | AT-R12, R13 pass with one notification per transition | Also AT-R14, AT-N04 and the hover case pass; timelines match the table of 11.5 |
| Backpressure and resilience | 15 | The ingest queue is bounded | AT-R17 passes | Also AT-R18 passes and the report explains the shedding trade-offs with the measured numbers |
| Dashboard and live updates | 10 | Static pages call the API | Grid, chart and live tiles; AT-R15 passes | Also AT-R16 passes; reauth handled; keyboard and screen-reader checks done; all states of 14.7 |
| Security and identity | 15 | Login works, devices have passwords | AT-R19, R20, R21 pass; `docs/owasp.md` covers all ten items | Also AT-R23 passes; secrets, roles and statement timeouts verified with a written test per row of 12.5 |
| Operations and documentation | 10 | Compose starts; README exists | Smoke script passes; `docs/` complete; clean teardown proven | Backup and restore proven; metrics of AT-R22 complete; as-built notes list every deviation from this TDD |

## 16. Stretch goals

Ranked from easiest to hardest.

1. Replace native partitioning by TimescaleDB 2.x hypertables and continuous aggregates and compare insert rate, query time and bytes per reading with your report (read the licence terms of the features you use first).
2. CSV export of a chart with the bucket size in the file name.
3. Convert Celsius to Fahrenheit in the API with a `unit` query parameter.
4. A webhook notification channel with a 3-second timeout, retries and a local sink container.
5. Compress old partitions (for example with `pg_dump` to files or a column-store extension) and report before and after sizes.
6. A moving-average anomaly flag (a plain statistical rule) with a false-positive analysis on the fixtures.
7. A TLS listener on the broker (port 8883) with a local CA and client certificates for devices, with a rotation drill.
8. Two `ingest` instances sharing the load with MQTT shared subscriptions (`$share/ingest/farm/+/telemetry`), proven without loss or duplicates.

## 17. Hints, pitfalls and references

**Traps**

- One insert per message will not reach 2,000 per second: batch (11.1) and use one `unnest` statement.
- A unique index on a partitioned table must include the partition key; here the primary key already does. Do not add another index to `readings`.
- Averages of averages are wrong: store `sum_value` and `sample_count`.
- Bucket in UTC and convert in the UI; local days are 23 or 25 hours at daylight-saving changes.
- A frozen value is not a healthy value: the no-data rule exists for that.
- A value hovering at the threshold sends hundreds of messages without `for_seconds` and hysteresis.
- Acknowledge only after the commit; acknowledging before it loses data on a crash.
- `DETACH PARTITION ... CONCURRENTLY` cannot run inside a transaction block or a function; run it as its own statement.
- Windows line endings break `bootstrap.sh`; keep `.gitattributes`.
- An unbounded in-memory queue turns a slow database into an out-of-memory crash; the inbound queue and the in-flight window are bounded.

**Where to look in Code101**

| Need | Lesson |
|------|--------|
| Aggregations | [Databases 101 lesson 08](../../../tutorials/databases/101-zero-to-hero/phase-2-shaping-data/08-summaries.md) |
| Keys and constraints | [Databases 101 lesson 06](../../../tutorials/databases/101-zero-to-hero/phase-2-shaping-data/06-keys-and-relationships.md) |
| Transactions | [Databases 101 lesson 10](../../../tutorials/databases/101-zero-to-hero/phase-3-designing/10-transactions.md) and [Databases 301 lesson 04](../../../tutorials/databases/301-super-hero-to-legendary/phase-2-concurrency-and-integrity/04-transactions-isolation-and-locking.md) |
| Indexes, `EXPLAIN` | [Databases 101 lesson 11](../../../tutorials/databases/101-zero-to-hero/phase-3-designing/11-indexes-and-explain.md), [Databases 201 lesson 07](../../../tutorials/databases/201-hero-to-super-hero/phase-2-querying/07-indexes-and-explain.md) |
| Partitioning | [Databases 301 lesson 03](../../../tutorials/databases/301-super-hero-to-legendary/phase-1-performance/03-partitioning.md) |
| Connection pooling | [Databases 301 lesson 05](../../../tutorials/databases/301-super-hero-to-legendary/phase-2-concurrency-and-integrity/05-connection-pooling.md) |
| Compose, healthchecks, cleanup | [Docker 101 lessons 06](../../../tutorials/docker/101-zero-to-hero/phase-2-compose/06-networks-and-compose.md), [07](../../../tutorials/docker/101-zero-to-hero/phase-2-compose/07-healthchecks-and-cleanup.md), [08](../../../tutorials/docker/101-zero-to-hero/phase-2-compose/08-two-service-project.md); [Docker 201 lesson 07](../../../tutorials/docker/201-hero-to-super-hero/phase-2-compose-in-depth/07-networking-and-limits.md) |
| Observability of containers | [Docker 301 lesson 07](../../../tutorials/docker/301-super-hero-to-legendary/phase-3-operations/07-observability-for-containers.md) |
| Stack A (Go) | [Go 201 lessons 02](../../../tutorials/go/201-hero-to-super-hero/phase-1-core-skills/02-goroutines-and-channels.md), [03](../../../tutorials/go/201-hero-to-super-hero/phase-1-core-skills/03-sync-context-cancellation.md), [05](../../../tutorials/go/201-hero-to-super-hero/phase-2-http-and-json/05-net-http-server.md), [07](../../../tutorials/go/201-hero-to-super-hero/phase-2-http-and-json/07-config-slog-shutdown.md), [08](../../../tutorials/go/201-hero-to-super-hero/phase-3-data-and-security/08-postgres-with-pgx.md), [09](../../../tutorials/go/201-hero-to-super-hero/phase-3-data-and-security/09-auth-middleware-jwt.md) |
| Stack B (Python) | [Python 201 lessons 05](../../../tutorials/python/201-hero-to-super-hero/phase-2-concurrency-and-packaging/05-async-and-asyncio.md), [08](../../../tutorials/python/201-hero-to-super-hero/phase-3-apis-and-data/08-your-first-fastapi-service.md), [10](../../../tutorials/python/201-hero-to-super-hero/phase-3-apis-and-data/10-authentication-basics.md); [Python 301 lesson 06](../../../tutorials/python/301-super-hero-to-legendary/phase-2-performance-and-concurrency/06-background-work-and-queues.md) |
| Stack C (C#) | [C# 201 lessons 05](../../../tutorials/csharp/201-hero-to-super-hero/phase-2-web-apis/05-first-aspnet-core-api.md), [08](../../../tutorials/csharp/201-hero-to-super-hero/phase-3-data/08-ef-core-and-postgres.md), [10](../../../tutorials/csharp/201-hero-to-super-hero/phase-4-security-and-quality/10-jwt-authentication-and-authorization.md); [C# 301 lesson 07](../../../tutorials/csharp/301-super-hero-to-legendary/phase-3-resilience-and-messaging/07-background-services-outbox-and-sagas.md) |
| Browser basics | [Web 101 lessons 08](../../../tutorials/web/101-zero-to-hero/phase-2-layout-and-javascript/08-javascript-basics.md), [09](../../../tutorials/web/101-zero-to-hero/phase-3-typescript-and-project/09-dom-and-events.md), [11](../../../tutorials/web/101-zero-to-hero/phase-3-typescript-and-project/11-typescript-in-the-browser.md); [Web 201 lesson 07](../../../tutorials/web/201-hero-to-super-hero/phase-3-app-patterns/07-fetching-data.md) |
| React dashboard | [React 201 lesson 06 OIDC](../../../tutorials/react/201-hero-to-super-hero/phase-2-http-and-auth/06-oidc-login-and-protected-routes.md) |
| Angular dashboard | [Angular 201 lesson 06 OIDC](../../../tutorials/angular/201-hero-to-super-hero/phase-2-http-and-auth/06-oidc-login-pkce-and-route-guards.md) |
| Web observability and security | [Web 301 lessons 12](../../../tutorials/web/301-super-hero-to-legendary/phase-4-production/12-observability.md), [13](../../../tutorials/web/301-super-hero-to-legendary/phase-4-production/13-security-hardening.md) |

**Official references** (all pinned to the versions in this TDD)

- PostgreSQL 17: [table partitioning](https://www.postgresql.org/docs/17/ddl-partitioning.html), [INSERT ... ON CONFLICT](https://www.postgresql.org/docs/17/sql-insert.html), [ALTER TABLE ... DETACH PARTITION](https://www.postgresql.org/docs/17/sql-altertable.html), [EXPLAIN](https://www.postgresql.org/docs/17/sql-explain.html)
- Mosquitto: [configuration manual](https://mosquitto.org/man/mosquitto-conf-5.html), [dynamic security plugin](https://mosquitto.org/documentation/dynamic-security/), [Docker image](https://hub.docker.com/_/eclipse-mosquitto); MQTT 3.1.1: https://docs.oasis-open.org/mqtt/mqtt/v3.1.1/mqtt-v3.1.1.html
- Keycloak: [realm import](https://www.keycloak.org/server/importExport), [production configuration](https://www.keycloak.org/server/configuration-production); OpenID Connect Core https://openid.net/specs/openid-connect-core-1_0.html; PKCE https://www.rfc-editor.org/rfc/rfc7636
- Server-sent events: https://html.spec.whatwg.org/multipage/server-sent-events.html
- RFC 9457 problem details https://www.rfc-editor.org/rfc/rfc9457; RFC 3339 timestamps https://www.rfc-editor.org/rfc/rfc3339
- Prometheus text format: https://prometheus.io/docs/instrumenting/exposition_formats/
- OWASP API Security Top 10 2023: https://api-security.owasp.org/editions/2023/en/0x11-t10/
- uPlot: https://github.com/leeoniya/uPlot
- Docker Compose services reference: https://docs.docker.com/reference/compose-file/services/
- Google SRE book, monitoring distributed systems (alert design): https://sre.google/sre-book/monitoring-distributed-systems/

## 18. Deliverables checklist

- [ ] Repository with README: architecture, how to start, how to run the simulator, how to run the smoke script
- [ ] All files of section 8 as specified, plus migrations `0001` to `0007`
- [ ] `contracts/payload.schema.json` and `contracts/openapi.yaml` (OpenAPI 3.1 for every operation of 10.3)
- [ ] Simulator with every command and flag of 10.6
- [ ] `docs/benchmark-report.md`: machine description, batch-size table, throughput and latency (AT-N01), burst drain (AT-N02), bytes per reading and projections (AT-N03), query latency by range (AT-R10), memory per container (AT-N05), shedding experiment (AT-R17)
- [ ] `docs/owasp.md`: the ten items with control and evidence; a test per threat row of 12.5
- [ ] `docs/backup-restore.md`: `pg_dump` and restore proven once (commands and the row counts before and after)
- [ ] Alert timelines of AT-R12 and AT-R13 with expected and observed values
- [ ] `scripts/smoke.ps1` and `scripts/smoke.sh` that always clean up
- [ ] `docs/as-built.md`: every deviation from this TDD, known gaps, next steps
- [ ] The 15-minute demo of 14.5 (recording or live)

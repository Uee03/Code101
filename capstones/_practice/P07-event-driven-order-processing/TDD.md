# Practice capstone: Event-driven order processing (microservices)

| Field | Value |
|-------|-------|
| Id | P07-event-driven-order-processing |
| Level | 301 |
| Sprint length | 12 weeks, 132 hours (11 hours per week on average; weeks 1 and 10 are the heaviest), the longest practice sprint |
| Prerequisites | [docker-101](../../../tutorials/docker/101-zero-to-hero/phase-2-compose/06-networks-and-compose.md) (all 8 lessons; most of all 05 environment and secrets, 06 networks and compose, 07 healthchecks and cleanup, 08 two-service project), [databases-101](../../../tutorials/databases/101-zero-to-hero/phase-3-designing/10-transactions.md) (06 keys, 10 transactions, 11 indexes), the 101 track (all 12 lessons) of the language you pick in the Setup section. Strongly recommended: the 201 level of that language (HTTP APIs, database access, auth basics) and [Design 201](../../../tutorials/design/201-hero-to-super-hero/phase-6-design-choices/16-rest-events-grpc.md) lessons 16, 18 and 19 |
| Stacks | One stack for all eight services, chosen once: **A** C# on .NET 11 (ASP.NET Core minimal APIs), **B** Go 1.27, **C** Python 3.14 (FastAPI). All three use the same infrastructure files; only the Dockerfile and the code differ |
| Worked example | The built capstone [backend-microservices](../../backend-microservices/README.md) (.NET, RabbitMQ, Keycloak, OpenTelemetry) shows the same ideas at a smaller size. Read it, do not copy it: its events, states and tables differ from this TDD |
| Last updated | 2026-12-08 |

**Reading order.** The Decisions and the Glossary come first, then the Setup (long, copy-and-paste: do it once before week 1). The design itself starts at [1. The brief](#1-the-brief); the sprint plan is [9. Sprint plan](#9-sprint-plan).

## Decisions already made

Every design choice is made here. Your ADRs (section 5) record the reasoning in your own words and add the evidence you measure. You do not reopen these choices.

| Id | Decision | Choice | Why |
|----|----------|--------|-----|
| D1 (ADR-1) | Service boundaries | Gateway, Orders, Inventory, Payments, Fulfilment, Order view, plus two fakes. Each owns its own database; no service reads another service's tables | One owner per fact; a slow or broken part cannot corrupt another part's data |
| D2 (ADR-2) | Broker | RabbitMQ 4.4.1: quorum queues for the four business consumers, one stream queue for the read model. NATS JetStream is not used | One mechanism set to specify exactly. Quorum queues give replication, a delivery limit and dead-lettering; a stream lets the read model be rebuilt by replay; a definitions file declares the whole topology |
| D3 (ADR-3) | Saga style | Choreography on the forward path (each service reacts to the previous service's event). Orders alone decides the final state, the 120 second deadline and every cancellation | Few moving parts on the happy path, one place for the timeout and for compensation. ADR-3 compares orchestration with this design using your drill results |
| D4 (ADR-4) | Outbox | Polling publisher: every 200 ms it publishes up to 100 unpublished rows in insert order and waits for the publisher confirm before it marks them sent. Change data capture is not used | A poll is easy to reason about and to test; 200 ms adds at most 0.2 s to each hop |
| D5 (ADR-5) | Idempotent consumers | Both: an inbox table (unique message id) and natural unique keys (one row per order in Inventory, Payments and Fulfilment) | The inbox stops exact redeliveries; the natural keys stop duplicates that carry a new message id |
| D6 (ADR-6) | Message format | JSON envelope with an integer `schema_version`; one JSON Schema 2020-12 file per event type and version; within a version only additive changes are allowed; a breaking change needs a new version that consumers handle side by side with the old one. AsyncAPI is not used | One format, one validator per language |
| D7 (ADR-7) | Read model | PostgreSQL tables in the Order view database, fed from the stream queue `order-view.events`; rebuilt by truncating the tables and replaying the stream from its first message | A stream keeps every event, so a rebuild needs no special export |
| D8 (ADR-8) | Resilience policy | The table in section 7.8 (timeouts, retries, breaker per outbound call) | Numbers fixed in advance so drills are comparable |
| D9 (ADR-9) | Identity | Keycloak 26.8.2, realm `saltmarsh`. The gateway validates the user's access token and forwards it unchanged; each service that serves a user route (Orders, Fulfilment, Order view) validates it again. Payments and Fulfilment call the fakes with their own client-credentials tokens. Every service has its own broker user | Defence in depth without a token-exchange service; service identities are separate from user identities |
| D10 (ADR-10) | Observability | OpenTelemetry over OTLP gRPC to one Collector; traces to Jaeger, metrics to Prometheus; RabbitMQ metrics scraped by Prometheus directly; logs are JSON on stdout | Free tools, all in Compose |
| D11 | Tools language | All scripts (load, drills, checker, contract checks) are Python 3.14 with the packages in `tools/requirements.txt`, for every stack | One language that runs the same on Windows, macOS and Linux |
| D12 | Money, time, ids, text | Amounts are integer cents in EUR (no other currency, no tax, no rounding needed); all times are UTC, stored as `timestamptz`, shown as RFC 3339 with `Z`; ids are UUID version 7 generated by the service that owns the row (RFC 9562); text is UTF-8 | Removes rounding, zone and encoding questions |
| D13 | Cancellation window | An order can be cancelled while it is `pending`, `reserved` or `paid`. Once `confirmed` (courier booked) it can no longer be cancelled: `409 order-not-cancellable` | Cancelling a booked parcel that the warehouse may already be packing needs a second agreement between Orders and Fulfilment; that is stretch goal 12 |
| D14 | Databases | One PostgreSQL 17 container with five databases (`orders`, `inventory`, `payments`, `fulfilment`, `orderview`), one login role per database that cannot connect to the others | Meets "own database per service" with one container |
| D15 | Ports | Host ports 8090, 8190, 5442, 15690, 16690, 9190, 8091, 8092, all on `127.0.0.1`, chosen to avoid the ports of the other Code101 projects | See the ports table in section 5 |

The ids D1 to D15 are decisions. The six chaos drills of section 10.6 are always called "drill D1" to "drill D6" (or `drill.py D1`), never a bare "D1".

## Glossary

| Term | Meaning here |
|------|--------------|
| Saga | A business process that spans several services, each with its own local transaction, with compensating steps when one fails |
| Compensation | The step that undoes an earlier step: release stock, refund a payment, cancel a courier booking |
| Outbox | A table in the same database as the business data; a row is inserted in the same transaction as the data change and a publisher sends it to the broker later |
| Inbox | A table of message ids already processed; inserting an id that exists means "duplicate" |
| Idempotent | Doing it twice has the same effect as doing it once |
| At-least-once delivery | The broker may deliver a message more than once, never silently zero times; so consumers must be idempotent |
| Publisher confirm | The broker's acknowledgement to a publisher that it has taken responsibility for a message |
| Consumer ack | The consumer's acknowledgement to the broker that a message is fully processed; an unacked message is redelivered |
| Quorum queue | A replicated, durable RabbitMQ queue type with a delivery limit and dead-lettering |
| Stream | A RabbitMQ queue type that keeps messages after they are read and lets a consumer start from any offset |
| DLX and DLQ | Dead-letter exchange and dead-letter queue: where messages go that cannot be processed |
| Tombstone | A row created by a cancellation that arrives before the thing it cancels, so that the later arrival is ignored |
| CQRS | Command Query Responsibility Segregation: writes go to one model, reads are served from another model built from events |
| Eventual consistency | The read model is correct after a short delay, not at the same instant as the write |
| Backpressure | A slow consumer limiting how much work it accepts (prefetch, bounded concurrency) instead of letting queues and memory grow without bound |
| Circuit breaker | A guard that stops calling a failing dependency for a while so callers get an error at once instead of waiting |
| Jitter | Random variation of a retry delay so that many callers do not retry at the same instant |
| JWKS | JSON Web Key Set: the public keys a service uses to check token signatures |
| OIDC | OpenID Connect: the login protocol Keycloak speaks |
| Trace, span | A trace is one request's journey; a span is one step in it |
| `traceparent` | The W3C Trace Context header (and AMQP header) that carries the trace id and parent span id |
| p95 | The value below which 95 percent of the measurements fall |
| BOLA | Broken Object Level Authorization: reading or changing another user's object by guessing its id |

## Setup

Do these steps once, top to bottom, before week 1. Every command is run in the folder named in the step.

### Tools to install

| Tool | Version | Why | Install | Check (expected output) |
|------|---------|-----|---------|-------------------------|
| Docker Desktop (Docker Engine plus Compose) | Engine 29 or newer, Compose v2.20 or newer | Runs the whole system | Windows: the installer from https://docs.docker.com/desktop/setup/install/windows-install/ with the WSL 2 backend and Linux containers selected (the installer enables WSL 2 itself; restart Windows when it asks). macOS: https://docs.docker.com/desktop/setup/install/mac-install/ . Linux: https://docs.docker.com/engine/install/ and the Compose plugin | `docker --version` prints `Docker version 29.` followed by digits; `docker compose version` prints `Docker Compose version v2.` or a higher major version |
| Git | 2.40 or newer | Version control | Windows: `winget install --id Git.Git -e --source winget`; macOS: `brew install git`; Debian and Ubuntu: `sudo apt install git` | `git --version` prints `git version 2.` |
| Python | 3.14.x | All tools in `tools/` (and stack C) | Windows: `winget install --id Python.Python.3.14 -e`; macOS: `brew install python@3.14`; Debian and Ubuntu: https://docs.python.org/3/using/unix.html ; download page https://www.python.org/downloads/ | Windows: `python --version`; macOS and Linux: `python3 --version`. Both print `Python 3.14.` followed by digits |
| curl | any | One-line HTTP checks in this TDD | Windows 10 and later and macOS have it. Debian and Ubuntu: `sudo apt install curl` | Windows: `curl.exe --version`; macOS and Linux: `curl --version`. First line starts with `curl 8.` or higher |
| VS Code with the Draw.io Integration extension | latest; extension id `hediet.vscode-drawio` | Opens the `.drawio` files in `diagrams/` (or drag a file onto https://app.diagrams.net) | https://code.visualstudio.com/download ; then `code --install-extension hediet.vscode-drawio` | Open `diagrams/01-context.drawio` in VS Code: the diagram renders |
| Stack A: .NET SDK | 11.0.100 | Compiler for stack A | Windows: `winget install --id Microsoft.DotNet.SDK.11 -e` (if winget finds no such package, use https://dotnet.microsoft.com/en-us/download/dotnet/11.0 ); macOS: `brew install --cask dotnet-sdk`; Linux: https://learn.microsoft.com/dotnet/core/install/linux | `dotnet --version` prints `11.0.` followed by digits |
| Stack B: Go | 1.27.4 | Compiler for stack B | Windows: `winget install --id GoLang.Go -e`; macOS: `brew install go`; Linux: https://go.dev/doc/install | `go version` prints `go version go1.27.` followed by a patch number of 4 or higher and the platform |
| Stack C: Python | 3.14.x, the same install as the Python row | Runs stack C | Nothing more to install | The Python row's check |

Install only the stack row you chose. A different Docker Engine or Compose version is fine if both checks print the versions above or newer.

Accounts and keys: none. The images are pulled from public registries (Docker Hub, quay.io, mcr.microsoft.com, cr.jaegertracing.io, gcr.io), so you need an internet connection for the first `docker compose pull`.

### Give Docker enough memory

The stack's container memory limits add up to 6,528 MiB (section 5, memory table), so Docker needs at least 8 GB.

1. Windows (WSL 2 backend): create or edit `%UserProfile%\.wslconfig` (for example `C:\Users\you\.wslconfig`) so that it contains exactly these two lines, then run `wsl --shutdown` in PowerShell and start Docker Desktop again.

   ```ini
   [wsl2]
   memory=10GB
   ```

2. macOS: Docker Desktop, Settings, Resources, Memory: set 10 GB, then Apply and restart.
3. Linux (Docker Engine): nothing to set.
4. Check: `docker info --format "{{.MemTotal}}"` prints a number of at least `8589934592` (in bash and zsh use single quotes around the format).

### Create the repository

1. Choose a parent folder and run, in PowerShell on Windows or a shell on macOS and Linux:

   ```text
   mkdir p07-saltmarsh
   cd p07-saltmarsh
   git init
   ```

   Expected: `Initialized empty Git repository in .../p07-saltmarsh/.git/`.
2. Create `.gitignore` with exactly this content:

   ```gitignore
   .env
   tools/.venv/
   load-results.jsonl
   bin/
   obj/
   __pycache__/
   *.pyc
   ```

3. Create `.gitattributes` with exactly this content (it keeps the shell script that PostgreSQL runs on LF line endings, which Windows would otherwise change and break):

   ```gitattributes
   *.sh text eol=lf
   ```

4. Create the folder `contracts/events` with an empty file `.gitkeep` inside (every Dockerfile copies this folder, so it must exist from week 1, and Git does not store empty folders). Windows PowerShell: `New-Item -ItemType Directory -Force contracts/events` then `New-Item -ItemType File -Force contracts/events/.gitkeep`. macOS and Linux: `mkdir -p contracts/events && touch contracts/events/.gitkeep`.
5. Keep this TDD open beside you. In the deliverables (section 14) you copy its `diagrams` folder into `docs/diagrams/` of your repository.

### Folder layout

```text
p07-saltmarsh/
  .env.example  .gitignore  .gitattributes  compose.yaml  Dockerfile  .dockerignore
  db/init/01-databases.sh
  rabbitmq/rabbitmq.conf  rabbitmq/definitions.json
  keycloak/saltmarsh-realm.json
  observability/otel-collector.yaml  observability/prometheus.yml
  contracts/events/<EventType>.v<N>.schema.json      (section 7.5)
  contracts/consumers/<service>/<EventType>.json     (section 7.5)
  contracts/baseline/                                (copy of events/ at the last release)
  contracts/samples/                                 (written by producer unit tests)
  contracts/openapi.yaml                             (section 7.1)
  docs/adr/ADR-01.md ... ADR-10.md  docs/runbook.md  docs/drills.md  docs/as-built.md  docs/security.md  docs/queries.md  docs/diagrams/
  tools/requirements.txt  tools/*.py                 (section 10.1)
  your code                                          (layout per stack, below)
  each service that has a database also has migrations/NNN_name.sql inside its source folder
```

### Files to create (infrastructure, the same for every stack)

Create each file with the exact content shown. Passwords in these files are disposable local values for a laptop; never reuse them anywhere real.

**`.env.example`**:

```dotenv
# Host ports (all bound to 127.0.0.1). Change a value only if the port is busy.
GATEWAY_PORT=8090
KEYCLOAK_PORT=8190
POSTGRES_PORT=5442
RABBITMQ_MANAGEMENT_PORT=15690
JAEGER_PORT=16690
PROMETHEUS_PORT=9190
PAYMENT_FAKE_PORT=8091
COURIER_FAKE_PORT=8092

# PostgreSQL: the administrator (used by tools/db.py and the init script) and one password per service database.
POSTGRES_USER=p07_admin
POSTGRES_PASSWORD=p07_admin_local_only
ORDERS_DB_PASSWORD=orders_db_local_only
INVENTORY_DB_PASSWORD=inventory_db_local_only
PAYMENTS_DB_PASSWORD=payments_db_local_only
FULFILMENT_DB_PASSWORD=fulfilment_db_local_only
ORDERVIEW_DB_PASSWORD=orderview_db_local_only

# Keycloak: the console administrator, the password of the five demo users, and the two service client secrets.
KEYCLOAK_ADMIN=kcadmin
KEYCLOAK_ADMIN_PASSWORD=kcadmin_local_only
DEMO_USER_PASSWORD=demo_local_only
PAYMENTS_CLIENT_SECRET=payments_secret_local_only
FULFILMENT_CLIENT_SECRET=fulfilment_secret_local_only

# RabbitMQ broker users. These values MUST equal the passwords in rabbitmq/definitions.json; do not change one without the other.
RABBITMQ_ADMIN_PASSWORD=admin_mq_local_only
BROKER_ORDERS_PASSWORD=orders_mq_local_only
BROKER_INVENTORY_PASSWORD=inventory_mq_local_only
BROKER_PAYMENTS_PASSWORD=payments_mq_local_only
BROKER_FULFILMENT_PASSWORD=fulfilment_mq_local_only
BROKER_ORDERVIEW_PASSWORD=orderview_mq_local_only

# Behaviour switches.
SAGA_DEADLINE_SECONDS=120
ORDER_PLACED_VERSION=2
ORDER_READS_UPSTREAM=order-view
TEST_HOOKS=true
ORDERS_HANDLER_DELAY_MS=0
INVENTORY_HANDLER_DELAY_MS=0
PAYMENTS_HANDLER_DELAY_MS=0
FULFILMENT_HANDLER_DELAY_MS=0
ORDERVIEW_HANDLER_DELAY_MS=0
```

| Key group | Meaning | Change it? |
|-----------|---------|-----------|
| Ports | Host side of each published port (section 5, ports table) | Only when a port is busy |
| `POSTGRES_*`, `*_DB_PASSWORD` | Administrator login and the password of each service's database role (`orders_app`, `inventory_app`, `payments_app`, `fulfilment_app`, `orderview_app`) | No |
| `KEYCLOAK_ADMIN*` | Login for the Keycloak admin console at `http://localhost:8190` | No |
| `DEMO_USER_PASSWORD` | Password of users chloe, carl, sana, dev, ola | No |
| `*_CLIENT_SECRET` | Secrets of the client-credentials clients `payments-service` and `fulfilment-service`; the realm file reads them from the environment | No |
| `RABBITMQ_ADMIN_PASSWORD`, `BROKER_*_PASSWORD` | Must match `definitions.json`; the tools use the admin one | No |
| `SAGA_DEADLINE_SECONDS` | Seconds after which an order that is not confirmed is cancelled with reason `timeout` | No (the drills assume 120) |
| `ORDER_PLACED_VERSION` | Schema version Orders publishes for `OrderPlaced` (1 or 2). Version 2 is built in week 10 | Yes: in week 3 set it to `1` in `.env`; in week 10 set it back to `2`; set it to `1` again only for AT-19 |
| `ORDER_READS_UPSTREAM` | Where the gateway sends `GET /orders/{id}`: `orders` (weeks 1 to 6) or `order-view` (from week 7) | Yes: in week 1 set it to `orders` in `.env`; in week 7 set it back to `order-view` |
| `TEST_HOOKS` | When `true`, a message with the AMQP header `x-test-fail: true` makes its handler throw (used by AT-13). Keep `true` on your laptop | No |
| `*_HANDLER_DELAY_MS` | Milliseconds every handler of that service sleeps before it works (used by AT-17) | Only in AT-17 |

Copy it to `.env` (the file Compose reads; it is git-ignored):

- Windows PowerShell, in `p07-saltmarsh`: `Copy-Item .env.example .env`
- macOS and Linux, in `p07-saltmarsh`: `cp .env.example .env`

Then open `.env` and change the line `ORDER_READS_UPSTREAM=order-view` to `ORDER_READS_UPSTREAM=orders` (it stays so until week 7).

**`db/init/01-databases.sh`** (PostgreSQL runs it once, on the first start of an empty volume; it must have LF line endings):

```sh
#!/bin/sh
set -e
create_database() {
  psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname postgres <<SQL
CREATE ROLE $1_app LOGIN PASSWORD '$2';
CREATE DATABASE $1 OWNER $1_app;
REVOKE ALL ON DATABASE $1 FROM PUBLIC;
GRANT CONNECT ON DATABASE $1 TO $1_app;
SQL
}
create_database orders "$ORDERS_DB_PASSWORD"
create_database inventory "$INVENTORY_DB_PASSWORD"
create_database payments "$PAYMENTS_DB_PASSWORD"
create_database fulfilment "$FULFILMENT_DB_PASSWORD"
create_database orderview "$ORDERVIEW_DB_PASSWORD"
```

Block by block: the function creates a login role `<name>_app`, a database owned by it, removes the default right of everyone to connect, and grants connect to that role only. That is why Inventory's role cannot open the Orders database. The five calls pass the password from the environment.

**`rabbitmq/rabbitmq.conf`**:

```ini
load_definitions = /etc/rabbitmq/definitions.json
prometheus.return_per_object_metrics = true
```

`load_definitions` makes RabbitMQ create the virtual host, users, exchanges, queues and bindings from the file at every start. `return_per_object_metrics` makes the Prometheus endpoint (port 15692, enabled in the image) report one series per queue.

**`rabbitmq/definitions.json`** (the whole topology of section 7.4):

```json
{
  "users": [
    { "name": "admin", "password": "admin_mq_local_only", "tags": "administrator" },
    { "name": "orders", "password": "orders_mq_local_only", "tags": "" },
    { "name": "inventory", "password": "inventory_mq_local_only", "tags": "" },
    { "name": "payments", "password": "payments_mq_local_only", "tags": "" },
    { "name": "fulfilment", "password": "fulfilment_mq_local_only", "tags": "" },
    { "name": "order-view", "password": "orderview_mq_local_only", "tags": "" }
  ],
  "vhosts": [{ "name": "saltmarsh" }],
  "permissions": [
    { "user": "admin", "vhost": "saltmarsh", "configure": ".*", "write": ".*", "read": ".*" },
    { "user": "orders", "vhost": "saltmarsh", "configure": "^$", "write": "^saltmarsh\\.events$", "read": "^orders\\.events$" },
    { "user": "inventory", "vhost": "saltmarsh", "configure": "^$", "write": "^saltmarsh\\.events$", "read": "^inventory\\.events$" },
    { "user": "payments", "vhost": "saltmarsh", "configure": "^$", "write": "^saltmarsh\\.events$", "read": "^payments\\.events$" },
    { "user": "fulfilment", "vhost": "saltmarsh", "configure": "^$", "write": "^saltmarsh\\.events$", "read": "^fulfilment\\.events$" },
    { "user": "order-view", "vhost": "saltmarsh", "configure": "^$", "write": "^saltmarsh\\.dlx$", "read": "^order-view\\.events$" }
  ],
  "topic_permissions": [
    { "user": "orders", "vhost": "saltmarsh", "exchange": "saltmarsh.events", "write": "^order\\.(placed|status_changed|confirmed|cancelled)$", "read": "^$" },
    { "user": "inventory", "vhost": "saltmarsh", "exchange": "saltmarsh.events", "write": "^stock\\.(reserved|rejected|released)$", "read": "^$" },
    { "user": "payments", "vhost": "saltmarsh", "exchange": "saltmarsh.events", "write": "^payment\\.(captured|failed|refunded)$", "read": "^$" },
    { "user": "fulfilment", "vhost": "saltmarsh", "exchange": "saltmarsh.events", "write": "^shipment\\.(created|failed|cancelled|dispatched)$", "read": "^$" }
  ],
  "exchanges": [
    { "name": "saltmarsh.events", "vhost": "saltmarsh", "type": "topic", "durable": true, "auto_delete": false, "internal": false, "arguments": {} },
    { "name": "saltmarsh.dlx", "vhost": "saltmarsh", "type": "direct", "durable": true, "auto_delete": false, "internal": false, "arguments": {} }
  ],
  "queues": [
    { "name": "orders.events", "vhost": "saltmarsh", "durable": true, "auto_delete": false, "arguments": { "x-queue-type": "quorum", "x-dead-letter-exchange": "saltmarsh.dlx", "x-dead-letter-routing-key": "orders.events", "x-delivery-limit": 10 } },
    { "name": "inventory.events", "vhost": "saltmarsh", "durable": true, "auto_delete": false, "arguments": { "x-queue-type": "quorum", "x-dead-letter-exchange": "saltmarsh.dlx", "x-dead-letter-routing-key": "inventory.events", "x-delivery-limit": 10 } },
    { "name": "payments.events", "vhost": "saltmarsh", "durable": true, "auto_delete": false, "arguments": { "x-queue-type": "quorum", "x-dead-letter-exchange": "saltmarsh.dlx", "x-dead-letter-routing-key": "payments.events", "x-delivery-limit": 10 } },
    { "name": "fulfilment.events", "vhost": "saltmarsh", "durable": true, "auto_delete": false, "arguments": { "x-queue-type": "quorum", "x-dead-letter-exchange": "saltmarsh.dlx", "x-dead-letter-routing-key": "fulfilment.events", "x-delivery-limit": 10 } },
    { "name": "order-view.events", "vhost": "saltmarsh", "durable": true, "auto_delete": false, "arguments": { "x-queue-type": "stream", "x-max-age": "7D" } },
    { "name": "orders.events.dlq", "vhost": "saltmarsh", "durable": true, "auto_delete": false, "arguments": { "x-queue-type": "quorum" } },
    { "name": "inventory.events.dlq", "vhost": "saltmarsh", "durable": true, "auto_delete": false, "arguments": { "x-queue-type": "quorum" } },
    { "name": "payments.events.dlq", "vhost": "saltmarsh", "durable": true, "auto_delete": false, "arguments": { "x-queue-type": "quorum" } },
    { "name": "fulfilment.events.dlq", "vhost": "saltmarsh", "durable": true, "auto_delete": false, "arguments": { "x-queue-type": "quorum" } },
    { "name": "order-view.events.dlq", "vhost": "saltmarsh", "durable": true, "auto_delete": false, "arguments": { "x-queue-type": "quorum" } }
  ],
  "bindings": [
    { "source": "saltmarsh.events", "vhost": "saltmarsh", "destination": "orders.events", "destination_type": "queue", "routing_key": "stock.reserved", "arguments": {} },
    { "source": "saltmarsh.events", "vhost": "saltmarsh", "destination": "orders.events", "destination_type": "queue", "routing_key": "stock.rejected", "arguments": {} },
    { "source": "saltmarsh.events", "vhost": "saltmarsh", "destination": "orders.events", "destination_type": "queue", "routing_key": "stock.released", "arguments": {} },
    { "source": "saltmarsh.events", "vhost": "saltmarsh", "destination": "orders.events", "destination_type": "queue", "routing_key": "payment.captured", "arguments": {} },
    { "source": "saltmarsh.events", "vhost": "saltmarsh", "destination": "orders.events", "destination_type": "queue", "routing_key": "payment.failed", "arguments": {} },
    { "source": "saltmarsh.events", "vhost": "saltmarsh", "destination": "orders.events", "destination_type": "queue", "routing_key": "payment.refunded", "arguments": {} },
    { "source": "saltmarsh.events", "vhost": "saltmarsh", "destination": "orders.events", "destination_type": "queue", "routing_key": "shipment.created", "arguments": {} },
    { "source": "saltmarsh.events", "vhost": "saltmarsh", "destination": "orders.events", "destination_type": "queue", "routing_key": "shipment.failed", "arguments": {} },
    { "source": "saltmarsh.events", "vhost": "saltmarsh", "destination": "orders.events", "destination_type": "queue", "routing_key": "shipment.cancelled", "arguments": {} },
    { "source": "saltmarsh.events", "vhost": "saltmarsh", "destination": "orders.events", "destination_type": "queue", "routing_key": "shipment.dispatched", "arguments": {} },
    { "source": "saltmarsh.events", "vhost": "saltmarsh", "destination": "inventory.events", "destination_type": "queue", "routing_key": "order.placed", "arguments": {} },
    { "source": "saltmarsh.events", "vhost": "saltmarsh", "destination": "inventory.events", "destination_type": "queue", "routing_key": "order.cancelled", "arguments": {} },
    { "source": "saltmarsh.events", "vhost": "saltmarsh", "destination": "payments.events", "destination_type": "queue", "routing_key": "stock.reserved", "arguments": {} },
    { "source": "saltmarsh.events", "vhost": "saltmarsh", "destination": "payments.events", "destination_type": "queue", "routing_key": "order.cancelled", "arguments": {} },
    { "source": "saltmarsh.events", "vhost": "saltmarsh", "destination": "fulfilment.events", "destination_type": "queue", "routing_key": "payment.captured", "arguments": {} },
    { "source": "saltmarsh.events", "vhost": "saltmarsh", "destination": "fulfilment.events", "destination_type": "queue", "routing_key": "order.confirmed", "arguments": {} },
    { "source": "saltmarsh.events", "vhost": "saltmarsh", "destination": "fulfilment.events", "destination_type": "queue", "routing_key": "order.cancelled", "arguments": {} },
    { "source": "saltmarsh.events", "vhost": "saltmarsh", "destination": "order-view.events", "destination_type": "queue", "routing_key": "order.placed", "arguments": {} },
    { "source": "saltmarsh.events", "vhost": "saltmarsh", "destination": "order-view.events", "destination_type": "queue", "routing_key": "order.status_changed", "arguments": {} },
    { "source": "saltmarsh.dlx", "vhost": "saltmarsh", "destination": "orders.events.dlq", "destination_type": "queue", "routing_key": "orders.events", "arguments": {} },
    { "source": "saltmarsh.dlx", "vhost": "saltmarsh", "destination": "inventory.events.dlq", "destination_type": "queue", "routing_key": "inventory.events", "arguments": {} },
    { "source": "saltmarsh.dlx", "vhost": "saltmarsh", "destination": "payments.events.dlq", "destination_type": "queue", "routing_key": "payments.events", "arguments": {} },
    { "source": "saltmarsh.dlx", "vhost": "saltmarsh", "destination": "fulfilment.events.dlq", "destination_type": "queue", "routing_key": "fulfilment.events", "arguments": {} },
    { "source": "saltmarsh.dlx", "vhost": "saltmarsh", "destination": "order-view.events.dlq", "destination_type": "queue", "routing_key": "order-view.events", "arguments": {} }
  ]
}
```

Block by block: `users` creates the administrator (the tag `administrator` opens the management console) and one user per service. `permissions` is least privilege: `configure: ^$` means no service may create or delete anything; `write` lists the only exchange a service may publish to; `read` lists the only queue it may consume. Services never declare topology; this file does. `topic_permissions` limit which routing keys each producer may publish to the topic exchange, so a compromised service cannot forge another service's events. The queue arguments are explained in section 7.4. The built-in `guest` account also exists; RabbitMQ refuses it from any non-loopback address (its default), so it cannot be used over the network.

**`keycloak/saltmarsh-realm.json`** (realm `saltmarsh`; Keycloak replaces the `${...}` placeholders from its environment, see https://www.keycloak.org/server/importExport):

```json
{
  "realm": "saltmarsh",
  "displayName": "Saltmarsh Outfitters",
  "enabled": true,
  "sslRequired": "external",
  "registrationAllowed": false,
  "loginWithEmailAllowed": true,
  "duplicateEmailsAllowed": false,
  "bruteForceProtected": true,
  "accessTokenLifespan": 300,
  "revokeRefreshToken": true,
  "defaultSignatureAlgorithm": "RS256",
  "roles": {
    "realm": [
      { "name": "customer", "description": "Places and reads own orders" },
      { "name": "support", "description": "Reads any order, cancels orders" },
      { "name": "warehouse", "description": "Reads the ready queue, marks shipments shipped" },
      { "name": "ops", "description": "Operates the platform; no API route" },
      { "name": "fake-caller", "description": "Service accounts allowed to call the payment and courier fakes" }
    ]
  },
  "clientScopes": [
    {
      "name": "basic",
      "protocol": "openid-connect",
      "attributes": { "include.in.token.scope": "false", "display.on.consent.screen": "false" },
      "protocolMappers": [
        { "name": "sub", "protocol": "openid-connect", "protocolMapper": "oidc-sub-mapper", "consentRequired": false, "config": { "access.token.claim": "true", "introspection.token.claim": "true" } }
      ]
    },
    {
      "name": "profile",
      "protocol": "openid-connect",
      "attributes": { "include.in.token.scope": "true", "display.on.consent.screen": "true" },
      "protocolMappers": [
        { "name": "username", "protocol": "openid-connect", "protocolMapper": "oidc-usermodel-attribute-mapper", "consentRequired": false, "config": { "user.attribute": "username", "claim.name": "preferred_username", "jsonType.label": "String", "access.token.claim": "true", "id.token.claim": "true", "userinfo.token.claim": "true", "introspection.token.claim": "true" } }
      ]
    },
    {
      "name": "roles",
      "protocol": "openid-connect",
      "attributes": { "include.in.token.scope": "false", "display.on.consent.screen": "false" },
      "protocolMappers": [
        { "name": "realm roles", "protocol": "openid-connect", "protocolMapper": "oidc-usermodel-realm-role-mapper", "consentRequired": false, "config": { "claim.name": "realm_access.roles", "jsonType.label": "String", "multivalued": "true", "access.token.claim": "true", "introspection.token.claim": "true" } }
      ]
    },
    {
      "name": "saltmarsh-api-audience",
      "protocol": "openid-connect",
      "attributes": { "include.in.token.scope": "false", "display.on.consent.screen": "false" },
      "protocolMappers": [
        { "name": "saltmarsh-api-audience", "protocol": "openid-connect", "protocolMapper": "oidc-audience-mapper", "consentRequired": false, "config": { "included.client.audience": "saltmarsh-api", "id.token.claim": "false", "access.token.claim": "true", "introspection.token.claim": "true" } }
      ]
    },
    {
      "name": "saltmarsh-fakes-audience",
      "protocol": "openid-connect",
      "attributes": { "include.in.token.scope": "false", "display.on.consent.screen": "false" },
      "protocolMappers": [
        { "name": "saltmarsh-fakes-audience", "protocol": "openid-connect", "protocolMapper": "oidc-audience-mapper", "consentRequired": false, "config": { "included.client.audience": "saltmarsh-fakes", "id.token.claim": "false", "access.token.claim": "true", "introspection.token.claim": "true" } }
      ]
    }
  ],
  "clients": [
    {
      "clientId": "saltmarsh-smoke",
      "name": "Scripts only (password grant)",
      "description": "Used only by tools/token.py. Never use the password grant in an application.",
      "enabled": true,
      "protocol": "openid-connect",
      "publicClient": true,
      "standardFlowEnabled": false,
      "implicitFlowEnabled": false,
      "directAccessGrantsEnabled": true,
      "serviceAccountsEnabled": false,
      "fullScopeAllowed": true,
      "defaultClientScopes": ["basic", "profile", "roles", "saltmarsh-api-audience"],
      "optionalClientScopes": []
    },
    {
      "clientId": "saltmarsh-api",
      "name": "Saltmarsh API (resource server)",
      "description": "Only the audience of user access tokens. Services validate tokens; they never log in with this client.",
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
      "clientId": "saltmarsh-fakes",
      "name": "Payment and courier fakes (resource server)",
      "description": "Only the audience of service tokens that call the fakes.",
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
      "clientId": "payments-service",
      "name": "Payments service identity",
      "enabled": true,
      "protocol": "openid-connect",
      "publicClient": false,
      "clientAuthenticatorType": "client-secret",
      "secret": "${PAYMENTS_CLIENT_SECRET}",
      "standardFlowEnabled": false,
      "implicitFlowEnabled": false,
      "directAccessGrantsEnabled": false,
      "serviceAccountsEnabled": true,
      "fullScopeAllowed": true,
      "defaultClientScopes": ["basic", "roles", "saltmarsh-fakes-audience"],
      "optionalClientScopes": []
    },
    {
      "clientId": "fulfilment-service",
      "name": "Fulfilment service identity",
      "enabled": true,
      "protocol": "openid-connect",
      "publicClient": false,
      "clientAuthenticatorType": "client-secret",
      "secret": "${FULFILMENT_CLIENT_SECRET}",
      "standardFlowEnabled": false,
      "implicitFlowEnabled": false,
      "directAccessGrantsEnabled": false,
      "serviceAccountsEnabled": true,
      "fullScopeAllowed": true,
      "defaultClientScopes": ["basic", "roles", "saltmarsh-fakes-audience"],
      "optionalClientScopes": []
    }
  ],
  "users": [
    { "id": "c1000000-0000-4000-8000-000000000001", "username": "chloe", "email": "chloe@saltmarsh.test", "emailVerified": true, "firstName": "Chloe", "lastName": "Customer", "enabled": true, "credentials": [{ "type": "password", "value": "${DEMO_USER_PASSWORD}", "temporary": false }], "realmRoles": ["customer"] },
    { "id": "c2000000-0000-4000-8000-000000000002", "username": "carl", "email": "carl@saltmarsh.test", "emailVerified": true, "firstName": "Carl", "lastName": "Customer", "enabled": true, "credentials": [{ "type": "password", "value": "${DEMO_USER_PASSWORD}", "temporary": false }], "realmRoles": ["customer"] },
    { "id": "5a000000-0000-4000-8000-000000000003", "username": "sana", "email": "sana@saltmarsh.test", "emailVerified": true, "firstName": "Sana", "lastName": "Support", "enabled": true, "credentials": [{ "type": "password", "value": "${DEMO_USER_PASSWORD}", "temporary": false }], "realmRoles": ["support"] },
    { "id": "de000000-0000-4000-8000-000000000004", "username": "dev", "email": "dev@saltmarsh.test", "emailVerified": true, "firstName": "Dev", "lastName": "Warehouse", "enabled": true, "credentials": [{ "type": "password", "value": "${DEMO_USER_PASSWORD}", "temporary": false }], "realmRoles": ["warehouse"] },
    { "id": "01a00000-0000-4000-8000-000000000005", "username": "ola", "email": "ola@saltmarsh.test", "emailVerified": true, "firstName": "Ola", "lastName": "Ops", "enabled": true, "credentials": [{ "type": "password", "value": "${DEMO_USER_PASSWORD}", "temporary": false }], "realmRoles": ["ops"] },
    { "username": "service-account-payments-service", "enabled": true, "serviceAccountClientId": "payments-service", "realmRoles": ["fake-caller"] },
    { "username": "service-account-fulfilment-service", "enabled": true, "serviceAccountClientId": "fulfilment-service", "realmRoles": ["fake-caller"] }
  ]
}
```

Block by block: the realm settings turn on brute-force protection and set the access token lifetime to 300 seconds. The five client scopes put `sub`, `preferred_username`, `realm_access.roles` and the audience into the access token. `saltmarsh-smoke` is the only client that lets scripts log in with a user name and password (never do that in an app). `saltmarsh-api` and `saltmarsh-fakes` exist only so that their names can appear in the `aud` claim. `payments-service` and `fulfilment-service` are the two service identities (client credentials grant). The users carry fixed ids so that `sub` is the same on every machine: chloe `c1000000-0000-4000-8000-000000000001`, carl `c2000000-0000-4000-8000-000000000002`, sana `5a000000-0000-4000-8000-000000000003`, dev `de000000-0000-4000-8000-000000000004`, ola `01a00000-0000-4000-8000-000000000005`. Change nothing in this file. The issuer of every token is `http://localhost:8190/realms/saltmarsh` (Compose sets `KC_HOSTNAME`).

**`observability/otel-collector.yaml`**:

```yaml
receivers:
  otlp:
    protocols:
      grpc:
        endpoint: 0.0.0.0:4317

processors:
  batch: {}
  transform/service_name:
    metric_statements:
      - context: datapoint
        statements:
          - set(attributes["service_name"], resource.attributes["service.name"])

exporters:
  otlp/jaeger:
    endpoint: jaeger:4317
    tls:
      insecure: true
  prometheus:
    endpoint: 0.0.0.0:8889

service:
  pipelines:
    traces:
      receivers: [otlp]
      processors: [batch]
      exporters: [otlp/jaeger]
    metrics:
      receivers: [otlp]
      processors: [transform/service_name, batch]
      exporters: [prometheus]
```

The Collector receives OTLP on 4317 from every service, batches, sends traces to Jaeger (plain text inside the private network) and exposes metrics on 8889 for Prometheus. The `transform` step copies `service.name` into a label `service_name` because the Prometheus exporter does not turn resource attributes into labels.

**`observability/prometheus.yml`**:

```yaml
global:
  scrape_interval: 10s

scrape_configs:
  - job_name: otel-collector
    static_configs:
      - targets: ["otel-collector:8889"]
  - job_name: rabbitmq
    static_configs:
      - targets: ["rabbitmq:15692"]
```

**`compose.yaml`**:

```yaml
name: p07

x-hardening: &hardening
  restart: unless-stopped
  read_only: true
  tmpfs:
    - /tmp
  cap_drop:
    - ALL
  security_opt:
    - no-new-privileges:true
  networks:
    - saltmarsh

x-auth: &auth
  AUTH_ISSUER: "http://localhost:${KEYCLOAK_PORT:-8190}/realms/saltmarsh"
  AUTH_JWKS_URL: "http://keycloak:8080/realms/saltmarsh/protocol/openid-connect/certs"
  AUTH_AUDIENCE: "saltmarsh-api"

x-otel: &otel
  OTEL_EXPORTER_OTLP_ENDPOINT: "http://otel-collector:4317"
  OTEL_EXPORTER_OTLP_PROTOCOL: "grpc"
  OTEL_METRIC_EXPORT_INTERVAL: "10000"
  OTEL_TRACES_SAMPLER: "always_on"

x-common: &common
  LOG_LEVEL: "info"
  TEST_HOOKS: "${TEST_HOOKS:-true}"

services:
  postgres:
    image: postgres:17-alpine
    environment:
      POSTGRES_USER: ${POSTGRES_USER}
      POSTGRES_PASSWORD: ${POSTGRES_PASSWORD}
      ORDERS_DB_PASSWORD: ${ORDERS_DB_PASSWORD}
      INVENTORY_DB_PASSWORD: ${INVENTORY_DB_PASSWORD}
      PAYMENTS_DB_PASSWORD: ${PAYMENTS_DB_PASSWORD}
      FULFILMENT_DB_PASSWORD: ${FULFILMENT_DB_PASSWORD}
      ORDERVIEW_DB_PASSWORD: ${ORDERVIEW_DB_PASSWORD}
    ports:
      - "127.0.0.1:${POSTGRES_PORT:-5442}:5432"
    volumes:
      - pg_data:/var/lib/postgresql/data
      - ./db/init:/docker-entrypoint-initdb.d:ro
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -h 127.0.0.1 -U $$POSTGRES_USER -d postgres"]
      interval: 3s
      timeout: 3s
      retries: 30
      start_period: 5s
    mem_limit: 768m
    networks:
      - saltmarsh

  keycloak:
    image: quay.io/keycloak/keycloak:26.8.2
    command: ["start-dev", "--import-realm"]
    environment:
      KC_BOOTSTRAP_ADMIN_USERNAME: ${KEYCLOAK_ADMIN}
      KC_BOOTSTRAP_ADMIN_PASSWORD: ${KEYCLOAK_ADMIN_PASSWORD}
      KC_HOSTNAME: http://localhost:${KEYCLOAK_PORT:-8190}
      KC_HOSTNAME_BACKCHANNEL_DYNAMIC: "true"
      KC_HEALTH_ENABLED: "true"
      DEMO_USER_PASSWORD: ${DEMO_USER_PASSWORD}
      PAYMENTS_CLIENT_SECRET: ${PAYMENTS_CLIENT_SECRET}
      FULFILMENT_CLIENT_SECRET: ${FULFILMENT_CLIENT_SECRET}
    ports:
      - "127.0.0.1:${KEYCLOAK_PORT:-8190}:8080"
    volumes:
      - ./keycloak/saltmarsh-realm.json:/opt/keycloak/data/import/saltmarsh-realm.json:ro
    healthcheck:
      test: ["CMD", "bash", "-c", "exec 3<>/dev/tcp/127.0.0.1/9000 && printf 'GET /health/ready HTTP/1.1\\r\\nHost: localhost\\r\\nConnection: close\\r\\n\\r\\n' >&3 && grep -q UP <&3"]
      interval: 5s
      timeout: 5s
      retries: 60
      start_period: 30s
    mem_limit: 1024m
    networks:
      - saltmarsh

  rabbitmq:
    image: rabbitmq:4.4.1-management-alpine
    hostname: rabbitmq
    ports:
      - "127.0.0.1:${RABBITMQ_MANAGEMENT_PORT:-15690}:15672"
    volumes:
      - rabbit_data:/var/lib/rabbitmq
      - ./rabbitmq/rabbitmq.conf:/etc/rabbitmq/conf.d/30-saltmarsh.conf:ro
      - ./rabbitmq/definitions.json:/etc/rabbitmq/definitions.json:ro
    healthcheck:
      test: ["CMD-SHELL", "[ \"$$(rabbitmqctl -s list_queues -p saltmarsh name | wc -l)\" -ge 10 ]"]
      interval: 5s
      timeout: 10s
      retries: 30
      start_period: 15s
    mem_limit: 1024m
    networks:
      - saltmarsh

  otel-collector:
    image: otel/opentelemetry-collector-contrib:0.166.0
    command: ["--config=/etc/otelcol-contrib/config.yaml"]
    volumes:
      - ./observability/otel-collector.yaml:/etc/otelcol-contrib/config.yaml:ro
    depends_on:
      - jaeger
    mem_limit: 256m
    networks:
      - saltmarsh

  jaeger:
    image: cr.jaegertracing.io/jaegertracing/jaeger:2.23.0
    ports:
      - "127.0.0.1:${JAEGER_PORT:-16690}:16686"
    mem_limit: 512m
    networks:
      - saltmarsh

  prometheus:
    image: prom/prometheus:v3.16.0
    command: ["--config.file=/etc/prometheus/prometheus.yml"]
    volumes:
      - ./observability/prometheus.yml:/etc/prometheus/prometheus.yml:ro
    ports:
      - "127.0.0.1:${PROMETHEUS_PORT:-9190}:9090"
    mem_limit: 512m
    networks:
      - saltmarsh

  payment-fake:
    <<: *hardening
    build:
      context: .
      args:
        SERVICE: payment-fake
    image: p07/payment-fake:1.0
    environment:
      <<: [*common, *auth, *otel]
      OTEL_SERVICE_NAME: payment-fake
      AUTH_AUDIENCE: "saltmarsh-fakes"
      AUTH_REQUIRED_ROLE: "fake-caller"
    ports:
      - "127.0.0.1:${PAYMENT_FAKE_PORT:-8091}:8080"
    depends_on:
      keycloak:
        condition: service_healthy
    mem_limit: 128m

  courier-fake:
    <<: *hardening
    build:
      context: .
      args:
        SERVICE: courier-fake
    image: p07/courier-fake:1.0
    environment:
      <<: [*common, *auth, *otel]
      OTEL_SERVICE_NAME: courier-fake
      AUTH_AUDIENCE: "saltmarsh-fakes"
      AUTH_REQUIRED_ROLE: "fake-caller"
    ports:
      - "127.0.0.1:${COURIER_FAKE_PORT:-8092}:8080"
    depends_on:
      keycloak:
        condition: service_healthy
    mem_limit: 128m

  orders:
    <<: *hardening
    build:
      context: .
      args:
        SERVICE: orders
    image: p07/orders:1.0
    environment:
      <<: [*common, *auth, *otel]
      OTEL_SERVICE_NAME: orders
      DB_HOST: postgres
      DB_PORT: "5432"
      DB_NAME: orders
      DB_USER: orders_app
      DB_PASSWORD: ${ORDERS_DB_PASSWORD}
      BROKER_HOST: rabbitmq
      BROKER_PORT: "5672"
      BROKER_VHOST: saltmarsh
      BROKER_USER: orders
      BROKER_PASSWORD: ${BROKER_ORDERS_PASSWORD}
      SAGA_DEADLINE_SECONDS: ${SAGA_DEADLINE_SECONDS:-120}
      ORDER_PLACED_VERSION: ${ORDER_PLACED_VERSION:-2}
      HANDLER_DELAY_MS: ${ORDERS_HANDLER_DELAY_MS:-0}
    depends_on:
      postgres:
        condition: service_healthy
      rabbitmq:
        condition: service_healthy
      keycloak:
        condition: service_healthy
    mem_limit: 384m

  inventory:
    <<: *hardening
    build:
      context: .
      args:
        SERVICE: inventory
    image: p07/inventory:1.0
    environment:
      <<: [*common, *otel]
      OTEL_SERVICE_NAME: inventory
      DB_HOST: postgres
      DB_PORT: "5432"
      DB_NAME: inventory
      DB_USER: inventory_app
      DB_PASSWORD: ${INVENTORY_DB_PASSWORD}
      BROKER_HOST: rabbitmq
      BROKER_PORT: "5672"
      BROKER_VHOST: saltmarsh
      BROKER_USER: inventory
      BROKER_PASSWORD: ${BROKER_INVENTORY_PASSWORD}
      HANDLER_DELAY_MS: ${INVENTORY_HANDLER_DELAY_MS:-0}
    depends_on:
      postgres:
        condition: service_healthy
      rabbitmq:
        condition: service_healthy
    mem_limit: 384m

  payments:
    <<: *hardening
    build:
      context: .
      args:
        SERVICE: payments
    image: p07/payments:1.0
    environment:
      <<: [*common, *otel]
      OTEL_SERVICE_NAME: payments
      DB_HOST: postgres
      DB_PORT: "5432"
      DB_NAME: payments
      DB_USER: payments_app
      DB_PASSWORD: ${PAYMENTS_DB_PASSWORD}
      BROKER_HOST: rabbitmq
      BROKER_PORT: "5672"
      BROKER_VHOST: saltmarsh
      BROKER_USER: payments
      BROKER_PASSWORD: ${BROKER_PAYMENTS_PASSWORD}
      PROVIDER_URL: "http://payment-fake:8080"
      TOKEN_URL: "http://keycloak:8080/realms/saltmarsh/protocol/openid-connect/token"
      CLIENT_ID: payments-service
      CLIENT_SECRET: ${PAYMENTS_CLIENT_SECRET}
      HANDLER_DELAY_MS: ${PAYMENTS_HANDLER_DELAY_MS:-0}
    depends_on:
      postgres:
        condition: service_healthy
      rabbitmq:
        condition: service_healthy
      keycloak:
        condition: service_healthy
      payment-fake:
        condition: service_healthy
    mem_limit: 384m

  fulfilment:
    <<: *hardening
    build:
      context: .
      args:
        SERVICE: fulfilment
    image: p07/fulfilment:1.0
    environment:
      <<: [*common, *auth, *otel]
      OTEL_SERVICE_NAME: fulfilment
      DB_HOST: postgres
      DB_PORT: "5432"
      DB_NAME: fulfilment
      DB_USER: fulfilment_app
      DB_PASSWORD: ${FULFILMENT_DB_PASSWORD}
      BROKER_HOST: rabbitmq
      BROKER_PORT: "5672"
      BROKER_VHOST: saltmarsh
      BROKER_USER: fulfilment
      BROKER_PASSWORD: ${BROKER_FULFILMENT_PASSWORD}
      PROVIDER_URL: "http://courier-fake:8080"
      TOKEN_URL: "http://keycloak:8080/realms/saltmarsh/protocol/openid-connect/token"
      CLIENT_ID: fulfilment-service
      CLIENT_SECRET: ${FULFILMENT_CLIENT_SECRET}
      HANDLER_DELAY_MS: ${FULFILMENT_HANDLER_DELAY_MS:-0}
    depends_on:
      postgres:
        condition: service_healthy
      rabbitmq:
        condition: service_healthy
      keycloak:
        condition: service_healthy
      courier-fake:
        condition: service_healthy
    mem_limit: 384m

  order-view:
    <<: *hardening
    build:
      context: .
      args:
        SERVICE: order-view
    image: p07/order-view:1.0
    environment:
      <<: [*common, *auth, *otel]
      OTEL_SERVICE_NAME: order-view
      DB_HOST: postgres
      DB_PORT: "5432"
      DB_NAME: orderview
      DB_USER: orderview_app
      DB_PASSWORD: ${ORDERVIEW_DB_PASSWORD}
      BROKER_HOST: rabbitmq
      BROKER_PORT: "5672"
      BROKER_VHOST: saltmarsh
      BROKER_USER: order-view
      BROKER_PASSWORD: ${BROKER_ORDERVIEW_PASSWORD}
      HANDLER_DELAY_MS: ${ORDERVIEW_HANDLER_DELAY_MS:-0}
    depends_on:
      postgres:
        condition: service_healthy
      rabbitmq:
        condition: service_healthy
      keycloak:
        condition: service_healthy
    mem_limit: 384m

  gateway:
    <<: *hardening
    build:
      context: .
      args:
        SERVICE: gateway
    image: p07/gateway:1.0
    environment:
      <<: [*common, *auth, *otel]
      OTEL_SERVICE_NAME: gateway
      UPSTREAM_ORDERS: "http://orders:8080"
      UPSTREAM_ORDER_VIEW: "http://order-view:8080"
      UPSTREAM_FULFILMENT: "http://fulfilment:8080"
      ORDER_READS_UPSTREAM: ${ORDER_READS_UPSTREAM:-order-view}
    ports:
      - "127.0.0.1:${GATEWAY_PORT:-8090}:8080"
    depends_on:
      keycloak:
        condition: service_healthy
      orders:
        condition: service_healthy
      order-view:
        condition: service_healthy
      fulfilment:
        condition: service_healthy
    mem_limit: 256m

networks:
  saltmarsh:
    name: p07-net

volumes:
  pg_data:
  rabbit_data:
```

Block by block: the four `x-` blocks are YAML anchors that avoid repeating settings. `x-hardening` gives every image you build a read-only root file system, a writable `/tmp` in memory, no Linux capabilities and no privilege escalation. `x-auth` holds the token-validation settings: the issuer is the address the client used (`localhost:8190`), the keys are fetched from the Keycloak container (`keycloak:8080`). The infrastructure containers have healthchecks except the Collector, Jaeger and Prometheus, whose images have no shell; `depends_on` with `service_healthy` orders the start. `mem_limit` is the per-container memory cap of section 5. Only the `ports:` lines publish to the host, always with the prefix `127.0.0.1:`. The RabbitMQ healthcheck succeeds when the definitions have created at least 10 queues (`rabbitmqctl -s` is the silent mode: it prints no table header, so one line is one queue). No `container_name` is set: Compose names containers `p07-<service>-1`.

**`.dockerignore`**:

```text
.git
.env
.venv
tools/.venv
bin
obj
**/__pycache__
docs
diagrams
```

**`tools/requirements.txt`**:

```text
httpx==0.29.0
psycopg[binary]==3.3.9
jsonschema==4.26.0
PyYAML==6.0.4
openapi-core==0.23.1
```

### Create the tools environment

Run in `p07-saltmarsh`. This installs the Python packages of `tools/requirements.txt` into an isolated environment.

- Windows PowerShell:

  ```text
  python -m venv tools\.venv
  tools\.venv\Scripts\Activate.ps1
  python -m pip install -r tools\requirements.txt
  ```

  If PowerShell says that running scripts is disabled, run `Set-ExecutionPolicy -Scope CurrentUser RemoteSigned` once and repeat the activation line.
- macOS and Linux:

  ```text
  python3 -m venv tools/.venv
  source tools/.venv/bin/activate
  python -m pip install -r tools/requirements.txt
  ```

Expected: the prompt starts with `(.venv)` and pip ends with `Successfully installed` and a list that includes `httpx-0.29.0`. Check: `python -c "import httpx, psycopg, jsonschema, yaml, openapi_core; print('tools ok')"` prints `tools ok`. Activate the environment again (the activation line only) in every new terminal before you run anything in `tools/`.

### Confirm the infrastructure works

Run in `p07-saltmarsh`, with `.env` in place. The application images do not exist yet, so start only the infrastructure.

1. Pull the images: `docker compose pull postgres keycloak rabbitmq otel-collector jaeger prometheus`. Expected: each image ends with `Pulled`.
2. Start them and wait until they are healthy: `docker compose up -d --wait postgres keycloak rabbitmq otel-collector jaeger prometheus`. Expected within about 2 minutes: lines such as `Container p07-postgres-1  Healthy`, `Container p07-keycloak-1  Healthy`, `Container p07-rabbitmq-1  Healthy` (typical wording), and the command returns with exit code 0. Most likely failure: `Bind for 127.0.0.1:8190 failed: port is already allocated`. Find the owner: Windows `Get-NetTCPConnection -LocalPort 8190 -State Listen`, then `Get-Process -Id <OwningProcess>`; macOS and Linux `lsof -nP -iTCP:8190 -sTCP:LISTEN`. Fix: stop that program, or set another port in `.env` (for example `KEYCLOAK_PORT=8195`), run `docker compose down` and repeat, and use that port wherever this TDD says 8190. If a container is unhealthy, read `docker compose logs keycloak` (or the service's name).
3. Databases exist: `docker compose exec postgres psql -U p07_admin -d postgres -c "\l"`. Expected: rows named `fulfilment`, `inventory`, `orders`, `orderview` and `payments` with the owners `fulfilment_app`, `inventory_app`, `orders_app`, `orderview_app`, `payments_app`.
4. Isolation works: `docker compose exec postgres psql -h 127.0.0.1 -U inventory_app -d orders -c "select 1"`. Expected: `FATAL:  permission denied for database "orders"` (typical message; the key words are `permission denied`).
5. Broker topology exists: `docker compose exec rabbitmq rabbitmqctl -s list_queues -p saltmarsh name type`. Expected: ten lines, nine with type `quorum` and the line `order-view.events` with type `stream`.
6. Identity works. Windows PowerShell: `curl.exe -s -X POST http://localhost:8190/realms/saltmarsh/protocol/openid-connect/token -d "grant_type=password" -d "client_id=saltmarsh-smoke" -d "username=chloe" -d "password=demo_local_only"`. macOS and Linux: the same with `curl` instead of `curl.exe`. Expected: one line of JSON that starts `{"access_token":"` and contains `"expires_in":300`. Most likely failure: `{"error":"invalid_grant"...}` means `DEMO_USER_PASSWORD` in `.env` differs from what Keycloak first imported; run `docker compose down -v` and start again.
7. The issuer is the one the services expect: `curl.exe -s http://localhost:8190/realms/saltmarsh/.well-known/openid-configuration` (`curl` on macOS and Linux). Expected: the output contains `"issuer":"http://localhost:8190/realms/saltmarsh"`.
8. Observability is up: open `http://127.0.0.1:9190/targets` in a browser. Expected: two targets, `otel-collector` and `rabbitmq`, state `UP` within 20 seconds. Open `http://127.0.0.1:16690`: the Jaeger search page loads.
9. Clean up (Docker is temporary): `docker compose down -v --remove-orphans`. Expected: `Container ... Removed`, `Volume p07_pg_data Removed`, `Volume p07_rabbit_data Removed`, `Network p07-net Removed`. Confirm nothing is left: `docker ps -a --filter "name=p07-"`, `docker volume ls --filter "name=p07_"` and `docker network ls --filter "name=p07-net"` each print only their header line. `down -v` deletes all data; the init script and the Keycloak import then run again on the next start, which is what you want whenever you change `db/init`, the realm file or a database password.

### Stack files (create only the stack you chose)

All three stacks put their Dockerfile at the repository root; `compose.yaml` passes the service name as the build argument `SERVICE`. In every stack a service listens on port 8080 inside its container and answers `GET /healthz` and `GET /readyz` (section 7.11). The service names are `gateway`, `orders`, `inventory`, `payments`, `fulfilment`, `order-view`, `payment-fake`, `courier-fake`. Every image must copy `contracts/events/` to the folder named by the environment variable `EVENT_SCHEMA_DIR` (the Dockerfiles below do it); services use those files to validate incoming messages.

#### Stack A: C# on .NET 11

Layout: `src/kit/` is a class library shared by all services (configuration, logging, token validation, outbox, inbox, consumer loop, telemetry); `src/<service>/` is one web project per service; `tests/` holds the xUnit projects. Project file names equal the service names (for example `src/order-view/order-view.csproj`, assembly `order-view.dll`).

1. In `p07-saltmarsh`, create `global.json`:

   ```json
   { "sdk": { "version": "11.0.100", "rollForward": "latestFeature" } }
   ```

2. Create `Directory.Build.props`:

   ```xml
   <Project>
     <PropertyGroup>
       <TargetFramework>net11.0</TargetFramework>
       <Nullable>enable</Nullable>
       <ImplicitUsings>enable</ImplicitUsings>
       <InvariantGlobalization>true</InvariantGlobalization>
     </PropertyGroup>
   </Project>
   ```

   `InvariantGlobalization` is required because the Alpine runtime image has no ICU globalization libraries.
3. Create `Directory.Packages.props` (every version is pinned here and nowhere else):

   ```xml
   <Project>
     <PropertyGroup>
       <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
     </PropertyGroup>
     <ItemGroup>
       <PackageVersion Include="Microsoft.AspNetCore.Authentication.JwtBearer" Version="11.0.0" />
       <PackageVersion Include="Npgsql" Version="11.0.0" />
       <PackageVersion Include="RabbitMQ.Client" Version="7.3.0" />
       <PackageVersion Include="Microsoft.Extensions.Http.Resilience" Version="11.0.0" />
       <PackageVersion Include="OpenTelemetry.Extensions.Hosting" Version="1.21.0" />
       <PackageVersion Include="OpenTelemetry.Exporter.OpenTelemetryProtocol" Version="1.21.0" />
       <PackageVersion Include="OpenTelemetry.Instrumentation.AspNetCore" Version="1.21.0" />
       <PackageVersion Include="OpenTelemetry.Instrumentation.Http" Version="1.21.0" />
       <PackageVersion Include="OpenTelemetry.Instrumentation.Runtime" Version="1.21.0" />
       <PackageVersion Include="JsonSchema.Net" Version="9.7.1" />
       <PackageVersion Include="Yarp.ReverseProxy" Version="2.3.0" />
       <PackageVersion Include="Microsoft.NET.Test.Sdk" Version="18.12.0" />
       <PackageVersion Include="xunit" Version="2.9.3" />
       <PackageVersion Include="xunit.runner.visualstudio" Version="3.1.5" />
     </ItemGroup>
   </Project>
   ```

4. Scaffold the projects (PowerShell and bash are identical; run in `p07-saltmarsh`):

   ```text
   dotnet new sln --name saltmarsh
   dotnet new classlib --name kit --output src/kit
   dotnet new web --name gateway --output src/gateway
   dotnet new web --name orders --output src/orders
   dotnet new web --name inventory --output src/inventory
   dotnet new web --name payments --output src/payments
   dotnet new web --name fulfilment --output src/fulfilment
   dotnet new web --name order-view --output src/order-view
   dotnet new web --name payment-fake --output src/payment-fake
   dotnet new web --name courier-fake --output src/courier-fake
   dotnet new xunit --name tests --output tests/tests
   ```

   Then add everything to the solution and reference `kit` from each service. Windows PowerShell:

   ```text
   Get-ChildItem src,tests -Recurse -Filter *.csproj | ForEach-Object { dotnet sln add $_.FullName }
   'gateway','orders','inventory','payments','fulfilment','order-view','payment-fake','courier-fake' | ForEach-Object { dotnet add "src/$_/$_.csproj" reference src/kit/kit.csproj }
   ```

   macOS and Linux:

   ```text
   for f in $(find src tests -name '*.csproj'); do dotnet sln add "$f"; done
   for s in gateway orders inventory payments fulfilment order-view payment-fake courier-fake; do dotnet add "src/$s/$s.csproj" reference src/kit/kit.csproj; done
   ```

   (`dotnet new sln` creates `saltmarsh.slnx` or `saltmarsh.sln` depending on the template version; either works.)
5. Replace the content of `src/kit/kit.csproj` with:

   ```xml
   <Project Sdk="Microsoft.NET.Sdk">
     <ItemGroup>
       <FrameworkReference Include="Microsoft.AspNetCore.App" />
     </ItemGroup>
     <ItemGroup>
       <PackageReference Include="Microsoft.AspNetCore.Authentication.JwtBearer" />
       <PackageReference Include="Npgsql" />
       <PackageReference Include="RabbitMQ.Client" />
       <PackageReference Include="Microsoft.Extensions.Http.Resilience" />
       <PackageReference Include="OpenTelemetry.Extensions.Hosting" />
       <PackageReference Include="OpenTelemetry.Exporter.OpenTelemetryProtocol" />
       <PackageReference Include="OpenTelemetry.Instrumentation.AspNetCore" />
       <PackageReference Include="OpenTelemetry.Instrumentation.Http" />
       <PackageReference Include="OpenTelemetry.Instrumentation.Runtime" />
       <PackageReference Include="JsonSchema.Net" />
     </ItemGroup>
   </Project>
   ```

   In `src/gateway/gateway.csproj` add inside a new `<ItemGroup>`: `<PackageReference Include="Yarp.ReverseProxy" />`. In `tests/tests/tests.csproj` keep the three package references the template created (`Microsoft.NET.Test.Sdk`, `xunit`, `xunit.runner.visualstudio`) but delete their `Version="..."` attributes; the central file supplies them. Delete any other `PackageReference` the template added (for example `coverlet.collector`): a reference with a `Version` attribute fails the build under central package management (error NU1008).
6. Check: `dotnet build` in `p07-saltmarsh` ends with `Build succeeded.` and `0 Error(s)`.
7. Create `Dockerfile`:

   ```dockerfile
   # syntax=docker/dockerfile:1
   FROM mcr.microsoft.com/dotnet/sdk:11.0.100-alpine3.24 AS build
   ARG SERVICE
   WORKDIR /src
   COPY global.json Directory.Build.props Directory.Packages.props ./
   COPY src/kit/kit.csproj src/kit/
   COPY src/${SERVICE}/${SERVICE}.csproj src/${SERVICE}/
   RUN dotnet restore src/${SERVICE}/${SERVICE}.csproj
   COPY src/kit/ src/kit/
   COPY src/${SERVICE}/ src/${SERVICE}/
   RUN dotnet publish src/${SERVICE}/${SERVICE}.csproj -c Release --no-restore -o /app/publish /p:UseAppHost=false

   FROM mcr.microsoft.com/dotnet/aspnet:11.0.0-alpine3.24 AS runtime
   ARG SERVICE
   WORKDIR /app
   COPY --from=build /app/publish ./
   COPY contracts/events/ /app/contracts/events/
   ENV Urls=http://0.0.0.0:8080 \
       DOTNET_EnableDiagnostics=0 \
       EVENT_SCHEMA_DIR=/app/contracts/events \
       APP_DLL=${SERVICE}.dll
   EXPOSE 8080
   USER $APP_UID
   HEALTHCHECK --interval=5s --timeout=3s --start-period=10s --retries=12 \
     CMD ["wget", "-q", "-O", "/dev/null", "http://127.0.0.1:8080/readyz"]
   ENTRYPOINT ["sh", "-c", "exec dotnet $APP_DLL"]
   ```

   Block by block: the first stage restores packages in a cached layer, then publishes one service. The second stage is the small ASP.NET runtime image; `USER $APP_UID` runs as the unprivileged user the base image defines; `wget` (present in Alpine) is the healthcheck client; `exec` makes `dotnet` process 1 so it receives the stop signal.

Library choices for stack A: token validation `Microsoft.AspNetCore.Authentication.JwtBearer`; SQL `Npgsql` with plain SQL (no ORM); broker `RabbitMQ.Client` 7 (async API); breaker and retry `Microsoft.Extensions.Http.Resilience`; rate limit the built-in `System.Threading.RateLimiting`; gateway proxy `Yarp.ReverseProxy`; logging a custom `ConsoleFormatter` that writes the fields of section 7.9; ids `Guid.CreateVersion7()`; tests xUnit.

#### Stack B: Go 1.27

Layout: `cmd/<service>/main.go` is one program per service; `internal/kit/` holds the shared packages (config, logging, auth, outbox, inbox, consumer loop, telemetry); one module `saltmarsh` at the root.

1. In `p07-saltmarsh` run (one command per line, the same in PowerShell and bash):

   ```text
   go mod init saltmarsh
   go get github.com/go-chi/chi/v5@v5.5.0
   go get github.com/jackc/pgx/v5@v5.13.0
   go get github.com/rabbitmq/amqp091-go@v1.17.0
   go get github.com/lestrrat-go/jwx/v3@v3.5.1
   go get github.com/google/uuid@v1.6.0
   go get github.com/sony/gobreaker/v2@v2.4.0
   go get golang.org/x/time@v0.16.0
   go get github.com/santhosh-tekuri/jsonschema/v6@v6.0.3
   go get go.opentelemetry.io/otel@v1.48.0
   go get go.opentelemetry.io/otel/sdk@v1.48.0
   go get go.opentelemetry.io/otel/sdk/metric@v1.48.0
   go get go.opentelemetry.io/otel/exporters/otlp/otlptrace/otlptracegrpc@v1.48.0
   go get go.opentelemetry.io/otel/exporters/otlp/otlpmetric/otlpmetricgrpc@v1.48.0
   go get go.opentelemetry.io/contrib/instrumentation/net/http/otelhttp@v0.73.0
   ```

   Expected: `go.mod` begins `module saltmarsh` and `go 1.27.4` and lists these modules in its `require` block; `go.sum` appears. If your `go.mod` shows a different patch number (you installed a newer Go), run `go mod edit -go=1.27.4` so that it matches the Dockerfile's builder image. After you have written code, `go mod tidy` removes the ones you did not use; keep the versions.
2. Create the folders. Windows PowerShell: `'gateway','orders','inventory','payments','fulfilment','order-view','payment-fake','courier-fake' | ForEach-Object { New-Item -ItemType Directory -Force "cmd/$_" }; New-Item -ItemType Directory -Force internal/kit`. macOS and Linux: `mkdir -p cmd/{gateway,orders,inventory,payments,fulfilment,order-view,payment-fake,courier-fake} internal/kit`.
3. Each `cmd/<service>/main.go` starts as `package main` with an empty `func main() {}`. Check: `go build ./...` prints nothing and exits 0.
4. Create `Dockerfile`:

   ```dockerfile
   # syntax=docker/dockerfile:1
   FROM golang:1.27.4-alpine3.24 AS build
   ARG SERVICE
   WORKDIR /src
   COPY go.mod go.sum ./
   RUN go mod download
   COPY cmd/ cmd/
   COPY internal/ internal/
   RUN CGO_ENABLED=0 GOOS=linux go build -trimpath -ldflags="-s -w" -o /out/service ./cmd/${SERVICE}

   FROM gcr.io/distroless/static-debian13:nonroot
   COPY --from=build /out/service /app/service
   COPY contracts/events/ /app/contracts/events/
   ENV EVENT_SCHEMA_DIR=/app/contracts/events
   USER nonroot:nonroot
   EXPOSE 8080
   HEALTHCHECK --interval=5s --timeout=3s --start-period=10s --retries=12 \
     CMD ["/app/service", "healthcheck"]
   ENTRYPOINT ["/app/service"]
   ```

   Block by block: the build stage compiles a static binary. The runtime image is distroless: no shell and no `wget`, so every Go service must implement the command-line argument `healthcheck`: `/app/service healthcheck` sends `GET http://127.0.0.1:8080/readyz` with a 2 second timeout and exits 0 on status 200, otherwise 1.

Library choices for stack B: router `chi`; SQL `pgx` v5 with `pgxpool` (max 10 connections); broker `amqp091-go`; tokens `jwx` v3 (its JWK cache fetches and refreshes the keys from `AUTH_JWKS_URL`); breaker `gobreaker` v2; rate limit `golang.org/x/time/rate`; logging the standard `log/slog` JSON handler; ids `uuid.NewV7()`; tests the standard `testing` package.

#### Stack C: Python 3.14 with FastAPI

Layout: `src/kit/` shared package; `src/<module>/main.py` one FastAPI application per service, where the module name is the service name with `-` replaced by `_` (`order_view`, `payment_fake`, `courier_fake`); `tests/` pytest tests.

1. In `p07-saltmarsh` add the line `.venv/` to `.gitignore`. Create the environment: Windows PowerShell `python -m venv .venv` then `.venv\Scripts\Activate.ps1`; macOS and Linux `python3 -m venv .venv` then `source .venv/bin/activate`. (Use this environment for the services and `tools/.venv` for the tools.)
2. Create `requirements.txt`:

   ```text
   fastapi==0.165.2
   uvicorn==0.56.0
   pydantic==2.14.4
   httpx==0.29.0
   psycopg[binary]==3.3.9
   psycopg-pool==3.3.3
   aio-pika==10.2.3
   PyJWT[crypto]==2.15.1
   jsonschema==4.26.0
   python-json-logger==4.2.0
   opentelemetry-api==1.46.1
   opentelemetry-sdk==1.46.1
   opentelemetry-exporter-otlp-proto-grpc==1.46.1
   opentelemetry-instrumentation-fastapi==0.67b1
   opentelemetry-instrumentation-httpx==0.67b1
   pytest==9.2.0
   pytest-asyncio==1.5.0
   ```

3. Install: `python -m pip install -r requirements.txt`. Expected: it ends with `Successfully installed` and a list that includes `fastapi-0.165.2`.
4. Create the folders. Windows PowerShell: `'kit','gateway','orders','inventory','payments','fulfilment','order_view','payment_fake','courier_fake' | ForEach-Object { New-Item -ItemType Directory -Force "src/$_"; New-Item -ItemType File -Force "src/$_/__init__.py" }; New-Item -ItemType Directory -Force tests`. macOS and Linux: `for m in kit gateway orders inventory payments fulfilment order_view payment_fake courier_fake; do mkdir -p src/$m; touch src/$m/__init__.py; done; mkdir -p tests`.
5. Create `Dockerfile`:

   ```dockerfile
   # syntax=docker/dockerfile:1
   FROM python:3.14.10-slim-trixie AS builder
   ENV PIP_DISABLE_PIP_VERSION_CHECK=1 PIP_NO_CACHE_DIR=1
   RUN python -m venv /opt/venv
   COPY requirements.txt /tmp/requirements.txt
   RUN /opt/venv/bin/pip install --only-binary=:all: -r /tmp/requirements.txt

   FROM python:3.14.10-slim-trixie AS runtime
   ARG SERVICE
   ENV PYTHONDONTWRITEBYTECODE=1 PYTHONUNBUFFERED=1 PATH="/opt/venv/bin:$PATH" \
       SERVICE=${SERVICE} EVENT_SCHEMA_DIR=/srv/contracts/events
   RUN groupadd --system --gid 10001 app \
    && useradd --uid 10001 --gid app --no-create-home --home-dir /nonexistent --shell /usr/sbin/nologin app
   COPY --from=builder /opt/venv /opt/venv
   WORKDIR /srv
   COPY src ./
   COPY contracts/events/ /srv/contracts/events/
   USER 10001:10001
   EXPOSE 8080
   HEALTHCHECK --interval=5s --timeout=3s --start-period=10s --retries=12 \
     CMD ["python", "-c", "import urllib.request; urllib.request.urlopen('http://127.0.0.1:8080/readyz', timeout=2)"]
   CMD ["sh", "-c", "exec uvicorn $(echo $SERVICE | tr - _).main:app --host 0.0.0.0 --port 8080 --no-server-header"]
   ```

   Block by block: the builder stage installs wheels only (no compiler needed) into a virtual environment; the runtime stage copies it with your code and the event schemas and runs as user id 10001. The healthcheck raises an exception (exit code 1) when `/readyz` does not answer 200. The `CMD` turns the service name into the module name and starts uvicorn.

Library choices for stack C: tokens `PyJWT` (`PyJWKClient` fetches the keys; run it in a worker thread because it is blocking); SQL `psycopg` 3 with `psycopg-pool` (async, max 10 connections); broker `aio-pika`; HTTP client `httpx`; the breaker and the token bucket are written by you from the specs in sections 7.8 and 7.1 (the common breaker library does not support asyncio); logging `python-json-logger` renamed to the fields of section 7.9; ids `uuid.uuid7()`; tests `pytest`.

## 1. The brief

**Client:** *Saltmarsh Outfitters*, an online shop for outdoor gear. Today one big application takes orders, reserves stock, charges the card and books the courier inside one database transaction. During last winter's sale the courier API was slow, the whole checkout froze, stock was reserved twice for the same pair of boots and about 40 orders were charged but never shipped. The team wants small services that talk through events, so that one slow or broken part cannot stop the others, and so that every order always ends in a **clear final state**: confirmed, or cancelled with the money and stock put back.

**What you build:** a gateway and four services (Orders, Inventory, Payments, Fulfilment) connected by RabbitMQ, a read model (Order view) that answers order lookups in under 50 ms (p95), and two small fakes that stand in for the payment provider and the courier and that you can make slow, wrong or duplicate on purpose. Then you prove with **chaos drills** that the system survives, and write down what you learned.

**What you have at the end (demoable):** one `docker compose up -d --wait` starts everything; a script places orders while you kill services, restart the broker and inject duplicate messages; afterwards a checker proves that no order is lost, no stock is oversold, no card is charged twice and every order is in a final state. One trace shows an order travelling through every service. Contract tests fail when a producer changes a message in an incompatible way.

## 2. Goals and non-goals

**Learning goals**

- Decompose by business capability and keep data ownership strict (section 5, component table).
- Use a broker correctly: durable queues, publisher confirms, consumer acks, bounded retries, dead-letter queues.
- Solve the dual-write problem with the **transactional outbox** and consume safely with **idempotent consumers**.
- Coordinate a distributed business process with a **saga**, including compensation and a deadline.
- Build a **CQRS** read model fed by a stream, and rebuild it.
- Make the system observable with **OpenTelemetry** traces, metrics and correlated JSON logs across HTTP and messaging.
- Add resilience (timeouts, retries with backoff and jitter, circuit breaker, bounded concurrency) and prove it by experiment.
- Write ADRs, contract tests, a runbook and a drill log.

**Non-goals**

- No Kubernetes, service mesh, multi-region or cloud deployment (Compose only).
- No real payment, courier or email provider; no card data and no postal address of any kind.
- No product catalogue, search, storefront or any UI.
- No exactly-once delivery claims: you design for at-least-once delivery plus idempotency and explain why.

## 3. Users and scenarios

| Persona | Description | Keycloak user |
|---------|-------------|---------------|
| Chloe, customer | Places an order and checks its status | `chloe` (and `carl`, a second customer for authorization tests) |
| Dev, warehouse operator | Sees which orders are ready to pack and marks them shipped | `dev` |
| Sana, support agent | Looks up any order and its history, can cancel a not-yet-confirmed order | `sana` |
| Ola, on-call engineer | Follows a trace, finds the stuck message, replays it | `ola` (no API route; uses the Jaeger and RabbitMQ consoles) |
| Payment fake and courier fake | Machine participants you control | service clients `payments-service`, `fulfilment-service` |

| Id | Story | Requirements |
|----|-------|--------------|
| S1 | As Chloe, I want my order accepted instantly and its status to update by itself, so that I do not wait on slow partners. | R-02, R-03, R-04, R-11 |
| S2 | As Chloe, I want to be charged once and told clearly if an item sold out, so that I can trust the shop. | R-06, R-07, R-08 |
| S3 | As the business, I want stock never oversold under heavy parallel orders, so that we do not disappoint customers. | R-05, R-06 |
| S4 | As Sana, I want one screen with an order's current state and full timeline that answers in under 50 ms (p95), so that I can answer calls in seconds. | R-11, R-12, R-23 |
| S5 | As Sana, I want to cancel an order before it is confirmed and have payment refunded and stock released, so that cancellation is safe. | R-08, R-09 |
| S6 | As Dev, I want to see only orders that are paid, reserved and booked with the courier, so that I never ship unpaid goods. | R-10 |
| S7 | As Ola, I want one trace id that follows an order across all services and the broker, so that I can locate a failing step from that single id. | R-13, R-14, R-15, R-16, R-17, R-21 |
| S8 | As a developer, I want a failing contract test when I change an event incompatibly, so that I find out before production. | R-18, R-19 |

R-01, R-20, R-22 and the non-functional requirements N-01 to N-06 serve every story; the traceability matrix in section 10 maps all of them.

## 4. Requirements

Priority: **Must** and **Should** requirements are both in scope and both have acceptance tests; the label only says which to cut first if a week overruns.

| Id | Requirement | Priority | Acceptance tests |
|----|-------------|----------|------------------|
| R-01 | The only host ports are the eight of the ports table (section 5), all on `127.0.0.1`. Orders, Inventory, Payments, Fulfilment and Order view publish none; the AMQP port 5672 is not published. Public API traffic enters only through the gateway | Must | AT-01 |
| R-02 | `POST /orders` answers `202` within 150 ms (p95, measured as in section 10.3) and is idempotent per customer and `Idempotency-Key`; the gateway enforces the rate limit and the size and media-type limits of section 7.1 | Must | AT-02, AT-02b |
| R-03 | Orders writes the order, its lines, its history row and the `OrderPlaced` outbox row in one local database transaction, so an order is accepted even when the broker is down | Must | AT-03 |
| R-04 | The outbox publisher marks a row sent only after the broker's publisher confirm for it | Must | AT-04 |
| R-05 | Every consumer is idempotent and tolerates redelivery and reordering | Must | AT-05a, AT-05b |
| R-06 | Inventory reserves stock atomically and never oversells | Must | AT-06 |
| R-07 | Payments charge exactly once per order and cope with provider timeouts and declines | Must | AT-07 |
| R-08 | The saga brings every order to a final state (`confirmed`, `shipped` or `cancelled`) with compensation applied | Must | AT-08 |
| R-09 | Cancellation compensates: refund once, stock released once, courier booking cancelled | Must | AT-09 |
| R-10 | Fulfilment books a shipment only for paid and reserved orders, calls the slow courier safely, and the warehouse sees only confirmed shipments | Must | AT-10 |
| R-11 | Order lookups are served from the CQRS read model; the read model can be rebuilt by replay | Must | AT-11 |
| R-12 | Read-model lag is observable | Should | AT-12 |
| R-13 | Unprocessable messages go to a dead-letter queue with their trace id, after a bounded number of attempts, without stopping other messages | Must | AT-13 |
| R-14 | One trace, using W3C Trace Context, covers HTTP, the outbox publish, every consumer and the final state change | Must | AT-14 |
| R-15 | Every service exports the metrics of section 7.9 and writes the JSON logs of section 7.9 | Must | AT-15 |
| R-16 | Every outbound call follows the timeout, retry and breaker policy of section 7.8 | Must | AT-16 |
| R-17 | A consumer slower than its producer stays bounded: prefetch and handler concurrency limit memory and the queue depth is visible | Should | AT-17 |
| R-18 | Contract tests for messages and for the public HTTP API fail on an incompatible change and pass on a compatible one | Must | AT-18 |
| R-19 | Event schemas are versioned; two versions of `OrderPlaced` are processed side by side | Should | AT-19 |
| R-20 | Authentication and authorization as specified in section 8: user tokens at the gateway and again in each service, service identities toward the fakes, broker credentials per service | Must | AT-20 |
| R-21 | Six chaos drills are scripted, repeatable and recorded with expected and observed results | Must | AT-21 |
| R-22 | The whole system starts from `compose.yaml` with healthchecks and ordered startup | Must | AT-22 |
| R-23 | Every order has an audit timeline: each status change with time, service and event id | Should | AT-23 |

**Non-functional requirements** (measured as described in section 10.3)

| Id | Requirement | Target | Acceptance test |
|----|-------------|--------|-----------------|
| N-01 | Throughput | 20 orders per second for 300 seconds (6,000 orders) from the load script on the author's laptop, every request answered `202`, every order `confirmed` | AT-N01 |
| N-02 | End-to-end confirmation time | p95 of (time of `confirmed` minus order `created_at`) under 2 seconds during the N-01 run, with the fakes in mode `ok` | AT-N02 |
| N-03 | Recovery | After a killed service is started again, all queues are empty and every order is final within 60 seconds | AT-N03 |
| N-04 | Consistency | After every drill, `tools/check_consistency.py --all` exits 0 | AT-N04 |
| N-05 | Resources | The memory limits in `compose.yaml` add up to at most 8,192 MiB (they are 6,528 MiB); during the N-01 run no container is killed for lack of memory | AT-N05 |
| N-06 | Image hygiene | Each of the eight images you build runs as a non-root user and defines a healthcheck | AT-N06 |

### 4.1 Acceptance tests

Names such as `tools/load.py` are the scripts you write in the weeks given in section 9 (their specifications are in section 10.1). "Final" means status `confirmed`, `shipped` or `cancelled`. The SKUs and prices are in section 6.7. Unless a test says otherwise it starts from a freshly started stack (`docker compose down -v --remove-orphans`, then `docker compose up -d --wait`).

- **AT-01 (R-01).** Given the stack is up, when you run `docker compose ps --format "{{.Service}} {{.Ports}}"`, then only gateway 8090, keycloak 8190, postgres 5442, rabbitmq 15690, jaeger 16690, prometheus 9190, payment-fake 8091 and courier-fake 8092 show a host port, each as `127.0.0.1:<port>->...`; orders, inventory, payments, fulfilment and order-view show none. `curl http://127.0.0.1:8080/healthz` and `curl http://127.0.0.1:5672` fail with connection refused. `GET http://127.0.0.1:8090/orders/019a0000-0000-7000-8000-000000000000` without a token returns `401`.
- **AT-02 (R-02).** Given chloe's token and the body `{"lines":[{"sku":"SOCK-WOOL-L","quantity":2}]}`, when 20 `POST /orders` requests with the header `Idempotency-Key: k-0001` run in parallel, then all 20 answers are `202` with the same `order_id`, `customer_order` holds exactly one row for it and `idempotency_record` exactly one row for key `k-0001`. The same key with quantity 3 returns `422` `idempotency-key-reuse`. Over 200 sequential `POST /orders` with distinct keys (the first 20 are warm-up and not counted) the client-measured p95 latency is at most 150 ms.
- **AT-02b (R-02, T-04, T-06).** Part (a), rate limit: `python tools/load.py --burst 300 --parallel 300 --users chloe` prints `accepted` 300 and `throttled` at least 40 (the bucket holds 200 tokens and gains at most 50 per second, so 300 simultaneous requests cannot all pass; the tool waits the `Retry-After` of 1 second and sends the throttled ones again). Part (b), limits that need no token: `curl.exe -s -i http://127.0.0.1:8090/nothing` (macOS and Linux `curl`) shows status `404` and the slug `not-found`; the same with `-X DELETE http://127.0.0.1:8090/orders` shows `405` and `method-not-allowed`. Part (c), limits with a token: run `python -c "open('big.json','w').write('a'*9000)"`, then `python tools/orders.py place --user chloe --body-file big.json` prints `413 payload-too-large`, and `python tools/orders.py place --user chloe --sku SOCK-WOOL-L:1 --content-type text/plain` prints `415 unsupported-media-type`. Delete `big.json` afterwards.
- **AT-03 (R-03).** Given `docker compose stop rabbitmq`, when chloe places 100 orders with `python tools/load.py --count 100 --rate 20 --users chloe`, then all 100 answers are `202`, `customer_order` has 100 rows in status `pending` and `outbox_message` has 100 rows of type `OrderPlaced` with `published_at` empty. After `docker compose start rabbitmq`, within 60 seconds the number of unpublished rows is 0 and the Inventory database has 100 `reservation` rows (a retry may deliver an event twice; the inbox ignores the second copy).
- **AT-03c (R-03, T-04).** Given `docker compose stop rabbitmq`, when `python tools/load.py --count 5200 --rate 90 --users chloe,carl` runs (the tool waits on every `429`), then at least 100 answers are `503` with slug `overloaded` and the header `Retry-After: 5`, no such answer is given while fewer than 5,000 outbox rows are unpublished, and after `docker compose start rabbitmq` the unpublished rows drop to 0 within 120 seconds.
- **AT-04 (R-04).** Given `python tools/load.py --count 200 --rate 20` is running, when `docker compose restart rabbitmq` is executed 3 seconds after the start, then 60 seconds after RabbitMQ is healthy again every outbox table has 0 unpublished rows, `reservation` in Inventory has 200 rows, and the number of Orders outbox rows of type `OrderPlaced` equals the number of Inventory `inbox_message` rows of type `OrderPlaced` (no event lost).
- **AT-05a (R-05).** Given one `confirmed` order O1 and one `cancelled` order O2 (reason `out_of_stock`) and `python tools/snapshot.py <id>` saved for each as S1 and S2, when `python tools/inject.py replay-order <id> --times 3 --shuffle --seed 7` publishes every event of the order (taken from the four outbox tables) three times in shuffled order with the same event ids, and again with `--new-ids` (new event ids, same content), then after 30 seconds `snapshot.py` prints output identical to S1 and S2 and every dead-letter queue is empty.
- **AT-05b (R-05).** Given a random UUID `S` that is not an order, when `python tools/inject.py reorder-probe --order-id S` publishes straight to the queues (not through the exchange) `OrderCancelled(S)` followed by `OrderPlaced(S)` to `inventory.events`, `OrderCancelled(S)` followed by `StockReserved(S)` to `payments.events`, and `OrderCancelled(S)` followed by `PaymentCaptured(S)` to `fulfilment.events`, then within 30 seconds: `reservation(S)` is `released` and `stock_item.reserved` of every SKU is unchanged; `payment(S)` is `voided`; `shipment(S)` is `cancelled`; no `StockReserved`, `PaymentCaptured` or `ShipmentCreated` event for `S` exists in any outbox; the payment fake ledger has no entry for `S`; Orders logs `unknown_order` at level `WARN` for the three answers and acknowledges them.
- **AT-06 (R-06).** Given the stack is fresh (SKU `TENT-2P-LIMITED` has on hand 50, reserved 0), when `python tools/load.py --burst 200 --parallel 200 --sku TENT-2P-LIMITED:1 --users chloe,carl` sends 200 orders at once (100 per customer), then within 60 seconds: `reservation` has 50 rows `held` and 150 rows `rejected`; `stock_item` for the tent shows `on_hand` 50 and `reserved` 50; the Orders database shows 50 orders `confirmed` and 150 `cancelled` with `cancel_reason` `out_of_stock`; `payment` has exactly 50 rows; the check constraints `reserved >= 0` and `reserved <= on_hand` were never violated (no error in the Inventory log); `check_consistency.py --all` exits 0.
- **AT-07 (R-07).** Part (a): given `python tools/fakes.py payment mode timeout --hang-ms 5000 --count 1` and one order of 2 × `SOCK-WOOL-L`, then within 60 seconds the order is `confirmed`, `payment.status` is `captured`, `provider_call` for that payment has at least 2 rows whose first outcome is `timeout` and last is `approved`, and `python tools/fakes.py payment ledger` shows exactly one charge for the order. Part (b): given mode `ok` and one order of 1 × `SOCK-DECLINE-TEST` (total 1,613 cents, which ends in 13), then within 60 seconds the order is `cancelled` with reason `payment_declined`, `payment.status` is `declined`, the ledger shows one charge with status `declined` and no refund, and `reservation.status` is `released`.
- **AT-08 (R-08).** Given the nine cases of section 10.2 (each with its exact steps), when each is run on a fresh stack, then each order is final within 60 seconds after its fault ended, shows the expected final state of the table, and `python tools/check_consistency.py --all` exits 0 after each case.
- **AT-09 (R-09).** Given `python tools/fakes.py courier mode slow --delay-ms 10000` and chloe places 1 order of 2 × `SOCK-WOOL-L`, when she cancels it with `POST /orders/{id}/cancel` 5 seconds later (the order is `paid`, the courier booking is in flight), then within 30 seconds the order is `cancelled` with reason `customer_cancelled`; the payment ledger shows one charge and one refund of 3,500 cents; `reservation` is `released`; `shipment` is `cancelled`; repeating the cancel request returns `202` with `"status":"cancelled"` and creates no second refund.
- **AT-10 (R-10).** Given courier mode `slow` with 10,000 ms and 50 orders placed at 5 per second, then every `POST /orders` answers `202` (p95 at most 150 ms), every order reaches `paid` within 3 seconds of its placement, every order is `confirmed` within 90 seconds of its placement (the courier takes 10 seconds per booking and Fulfilment makes at most 8 calls at a time), the courier ledger holds exactly one booking per order, and `GET /warehouse/ready` as `dev` lists an order only after that order is `confirmed`.
- **AT-11 (R-11).** Given 1,000 `confirmed` orders (`python tools/load.py --count 1000 --rate 20`), when `python tools/read_bench.py` sends 2,000 sequential `GET /orders/{id}` for random ids and 500 sequential `GET /orders?limit=50` as sana (100 warm-up requests of each not counted), then p95 is under 50 ms for both. Then the rebuild procedure of section 10.4 (stop Order view, truncate its tables, start it) gives, after catch-up, the same two hashes as before the rebuild.
- **AT-12 (R-12).** Given `python tools/load.py --count 500 --rate 20` has finished, then in Prometheus `histogram_quantile(0.95, sum(rate(projection_lag_seconds_bucket[2m])) by (le))` evaluated at the end of the run is under 1 (second).
- **AT-13 (R-13).** Part (a): when `python tools/inject.py publish --queue inventory.events --body-text '{"event_id": 5' --header traceparent=00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-01` sends an unparseable message, then within 5 seconds `inventory.events.dlq` holds one message whose `x-death` header names the reason `rejected` and whose `traceparent` header is unchanged; the Inventory log has a line with `"msg":"poison_message"`; a normal order placed afterwards is `confirmed` within 10 seconds. Part (b): when `inject.py publish --queue inventory.events --body-file <valid OrderPlaced for a random order id> --header x-test-fail=true` is sent, then the message is delivered at least 10 times with growing delays and lands in `inventory.events.dlq` within 90 seconds with `x-death` reason `delivery_limit`, while normal orders keep being `confirmed` within 10 seconds.
- **AT-14 (R-14).** Given one order placed with `python tools/orders.py place --user chloe --sku SOCK-WOOL-L:2` that reaches `confirmed`, and the `X-Trace-Id` header of the `POST /orders` response (32 hexadecimal characters), when `GET http://127.0.0.1:16690/api/v3/traces/<trace id>` is called, then the trace contains spans from the services `gateway`, `orders`, `inventory`, `payments`, `fulfilment` and `order-view`, including the span names of section 7.9 for the HTTP request, for publishing on `saltmarsh.events` and for processing on each queue, and one span `orders.events process` with attribute `order.status.to` equal to `confirmed`.
- **AT-15 (R-15).** Given the N-01 run or any 60-second load, then Prometheus returns at least one series for each metric of the table in section 7.9 (names as listed there), and the last 50 lines of `docker compose logs --no-log-prefix <service>` of each of the six services that process orders are valid JSON objects containing the keys `time`, `level`, `msg`, `service`; lines written while handling an order also contain `trace_id` (32 hex characters) and `order_id`. No log line of the eight services you built contains `Bearer` or `eyJ` (the start of every JWT): check each service with `docker compose logs --no-log-prefix <service>` and your shell's text search (`Select-String -Pattern "Bearer|eyJ"` in PowerShell, `grep -E "Bearer|eyJ"` on macOS and Linux); no match is expected.
- **AT-16 (R-16).** Given `python tools/fakes.py payment mode error --rate 100` and 10 orders placed within 5 seconds, when the fault lasts 30 seconds from the first order, then: the gauge `resilience_breaker_state{dependency="payment-provider"}` is 1 (open) within 10 seconds; the payment fake received at most 12 requests during the 30 seconds (`python tools/fakes.py payment stats`: at most 8 calls are in flight when the breaker opens, plus at most 3 half-open probes, one per 15 seconds); `provider_call` has rows with outcome `circuit_open` and `duration_ms` under 5; after `mode ok`, all 10 orders are `confirmed` within 60 seconds and the ledger has one charge per order.
- **AT-17 (R-17).** Given `INVENTORY_HANDLER_DELAY_MS=400` in `.env` and `docker compose up -d inventory`, when `python tools/load.py --rate 20 --duration 60` runs, then every 5 seconds the unacknowledged messages of `inventory.events` stay at most 20 (read from `GET http://127.0.0.1:15690/api/queues/saltmarsh/inventory.events` as `admin`), the ready messages grow (queue depth visible as `rabbitmq_queue_messages_ready{queue="inventory.events"}` in Prometheus), and the memory of the inventory container at second 60 is at most 20 percent above its value at second 30 (`docker stats --no-stream`); after the load and `INVENTORY_HANDLER_DELAY_MS=0` the queue drains and `check_consistency.py --all` exits 0.
- **AT-18 (R-18).** Given `python tools/contract_check.py` and `python tools/http_contract_test.py` pass, when you rename the required property `data.total_cents` of `StockReserved` to `data.total` in the producer's schema file and sample, then `contract_check.py` exits 1 and names the consumer expectation `contracts/consumers/payments/StockReserved.json`; when you instead add an optional property `data.warehouse` (string), it exits 0; when the gateway response of `GET /orders/{id}` loses the field `total_cents`, `http_contract_test.py` exits 1.
- **AT-19 (R-19).** Given `ORDER_PLACED_VERSION=1` in `.env`, `docker compose up -d orders`, one order placed, then `ORDER_PLACED_VERSION=2`, `docker compose up -d orders` and one order placed with `"note":"leave at the door"`, then both orders are `confirmed`; `GET /orders/{id}` of the second shows `"note":"leave at the door"` and of the first `"note":null`; both `OrderPlaced` messages are accepted by Inventory and Order view without a dead letter.
- **AT-20 (R-20).** Given tokens from `python tools/token.py <user>`: each of the six public routes without a token returns `401`; with a token whose payload part was edited (invalid signature) returns `401`; with chloe's token on `GET /warehouse/ready` returns `403`; with dev's token on `POST /orders` returns `403`; carl's token on `GET /orders/<chloe's order id>` and on `POST /orders/<chloe's order id>/cancel` returns `404`; `POST /orders` with a line that has the extra property `unit_price_cents` returns `422` with the pointer `/lines/0/unit_price_cents`; `PUT http://127.0.0.1:8091/charges/<uuid>` without a token returns `401`, with chloe's token returns `401` (wrong audience), with the token from `python tools/token.py --service payments-service` returns `200`. `docker compose exec rabbitmq rabbitmqctl -s list_permissions -p saltmarsh` prints six lines, one for each broker user of `definitions.json` (`admin`, `orders`, `inventory`, `payments`, `fulfilment`, `order-view`) and `docker compose exec rabbitmq rabbitmqctl -s list_topic_permissions -p saltmarsh` prints one line each for orders, inventory, payments and fulfilment.
- **AT-21 (R-21).** Given `python tools/drill.py D1` to `D6` (section 10.6), when each is run on a fresh stack, then each prints `hypothesis`, `expected`, the observed numbers and `PASS` or `FAIL`, and the file `docs/drills.md` has one row per drill with the observed result.
- **AT-22 (R-22).** Given a clean clone of your repository, `.env` copied from `.env.example`, `docker compose build` done and the images pulled, when `docker compose up -d --wait` runs, then it exits 0 within 180 seconds and `docker compose ps --format "{{.Service}} {{.Health}}"` shows `healthy` for every service that has a healthcheck; after `docker compose down -v --remove-orphans` no container, volume or network with the prefix `p07` remains.
- **AT-23 (R-23).** Given one order placed alone on an idle stack that reaches `confirmed` (events from different services can overtake each other under load, and the status then skips `reserved` or `paid`), then `GET /orders/{id}` as sana lists exactly 4 timeline entries with `to_status` `pending`, `reserved`, `paid`, `confirmed` and `order_version` 1, 2, 3, 4, each with `at`, `service` and `event_id`, times not decreasing. For an order cancelled for lack of stock the entries are `pending`, `cancelling` (reason `out_of_stock`), `cancelled` with versions 1, 2, 3.
- **AT-N01 (N-01).** `python tools/load.py --rate 20 --duration 300 --users chloe,carl --seed 7` sends 6,000 orders; the summary shows `accepted` 6,000 and `errors` 0; within 60 seconds after the end all 6,000 are `confirmed`; `check_consistency.py --all` exits 0.
- **AT-N02 (N-02).** After AT-N01, `python tools/db.py orders "select percentile_cont(0.95) within group (order by extract(epoch from (h.at - o.created_at))) from customer_order o join order_status_history h on h.order_id = o.id and h.to_status = 'confirmed'"` prints a value below 2.0.
- **AT-N03 (N-03).** Given `python tools/load.py --rate 20 --duration 60` is running, when `docker compose kill inventory` is run at second 20 and `docker compose start inventory` at second 30, then 60 seconds after the start command the four quorum queues `orders.events`, `inventory.events`, `payments.events` and `fulfilment.events` show 0 ready and 0 unacknowledged messages (the stream `order-view.events` keeps its messages by design; its catch-up is check C9) and `check_consistency.py --all --wait 0` exits 0.
- **AT-N04 (N-04).** `python tools/check_consistency.py --all` exits 0 after each of AT-08 (all nine cases) and AT-21 (all six drills).
- **AT-N05 (N-05).** `docker compose config` shows the `mem_limit` of every service, and they sum to 6,528 MiB (at most 8,192); during AT-N01, `docker stats --no-stream` shows every container below its limit and `docker inspect --format "{{.State.OOMKilled}}"` of every container prints `false`.
- **AT-N06 (N-06).** For each of the eight images (`p07/gateway:1.0`, `p07/orders:1.0`, `p07/inventory:1.0`, `p07/payments:1.0`, `p07/fulfilment:1.0`, `p07/order-view:1.0`, `p07/payment-fake:1.0`, `p07/courier-fake:1.0`), `docker image inspect --format "{{.Config.User}}" <image>` prints a value that is not empty, not `0` and not `root`, and `docker image inspect --format "{{json .Config.Healthcheck}}" <image>` does not print `null`.

## 5. Architecture

**Diagram 1: System context.** Open [diagrams/01-context.drawio](diagrams/01-context.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net). How to read it:

- Dashed rounded boxes are people (Chloe, Dev, Sana, Ola); the blue box is the Order processing system you build; grey boxes are systems you do not build (Keycloak) or only fake (payment provider, courier).
- Arrows are labelled with what travels: customers and staff call the system over HTTP JSON APIs with a token from Keycloak; the system calls the payment provider and the courier (the fakes) over HTTP; Ola reads traces and metrics in the Jaeger and Prometheus UIs; the system sends its telemetry to them.

**Diagram 2: Containers.** Open [diagrams/02-containers.drawio](diagrams/02-containers.drawio). How to read it:

- Blue boxes are the processes you write; green cylinders are data stores; yellow boxes are infrastructure from public images; the dashed box is the Client (scripts).
- A solid arrow is a synchronous call (HTTP or SQL); the arrows labelled AMQP are asynchronous traffic through RabbitMQ; OTLP arrows carry traces and metrics to the Collector.
- The gateway calls three services; every business service talks to RabbitMQ and to its own database; Payments calls the payment fake and Fulfilment calls the courier fake. The arrow from the business services to Keycloak stands for key fetches (Orders, Fulfilment, Order view) and service-token requests (Payments, Fulfilment). To keep the picture readable the gateway and the two fakes are not drawn with their own arrows to the Collector (OTLP) and, for the fakes, to Keycloak (keys); they do both.

**Diagram 4: Deployment on your laptop.** Open [diagrams/04-deployment.drawio](diagrams/04-deployment.drawio). How to read it: the large box is the Compose network `p07-net`; the eight containers on its left side publish a port to `127.0.0.1` (arrow labels give host port and container port); the six containers without an arrow from the host are reachable only inside the network.

**Happy path** (the numbers of section 7.6 apply; broker hops go through the outbox):

```mermaid
sequenceDiagram
    participant C as Client
    participant G as Gateway
    participant O as Orders
    participant I as Inventory
    participant P as Payments
    participant F as Fulfilment
    participant V as Order view
    C->>G: POST /orders (token, Idempotency-Key)
    G->>O: POST /orders
    O->>O: one transaction: order and OrderPlaced outbox row
    O-->>C: 202 order_id
    O->>I: OrderPlaced
    O->>V: OrderPlaced
    I->>I: reserve stock
    I->>P: StockReserved
    I->>O: StockReserved
    O->>V: OrderStatusChanged reserved
    P->>P: PUT /charges/payment_id at the payment fake
    P->>F: PaymentCaptured
    P->>O: PaymentCaptured
    F->>F: PUT /shipments/shipment_id at the courier fake
    F->>O: ShipmentCreated
    O->>O: status confirmed
    O->>F: OrderConfirmed
    O->>V: OrderStatusChanged confirmed
```

**Compensation path** (any of `StockRejected`, `PaymentFailed`, `ShipmentFailed`, the deadline, or a cancel request starts it):

```mermaid
sequenceDiagram
    participant O as Orders
    participant I as Inventory
    participant P as Payments
    participant F as Fulfilment
    O->>O: status cancelling, outbox row OrderCancelled
    O->>I: OrderCancelled
    O->>P: OrderCancelled
    O->>F: OrderCancelled
    I->>O: StockReleased (lines may be empty)
    P->>O: RefundCompleted (0 cents when nothing was charged)
    F->>O: ShipmentCancelled
    O->>O: three answers received, status cancelled
```

**Components and ownership**

| Component | Container | Owns | Database | Talks to | Notes |
|-----------|-----------|------|----------|----------|-------|
| Gateway | `gateway` | Routing, token validation, rate limit, request and trace ids | none | Orders, Order view, Fulfilment (HTTP); Keycloak (JWKS) | No business logic |
| Orders | `orders` | Order aggregate, price list, status machine, saga deadline, idempotency records, outbox | `orders` | RabbitMQ; Keycloak (JWKS) | Decides every final state |
| Inventory | `inventory` | Stock levels and reservations | `inventory` | RabbitMQ | Concurrency-sensitive |
| Payments | `payments` | Payments, refunds, provider call log | `payments` | RabbitMQ; payment fake (HTTP); Keycloak (token) | Idempotent on order id |
| Fulfilment | `fulfilment` | Shipments, courier call log, the ready queue | `fulfilment` | RabbitMQ; courier fake (HTTP); Keycloak (token and JWKS) | Slow external dependency |
| Order view | `order-view` | The read model: order summaries, timelines, projection checkpoint | `orderview` | RabbitMQ (stream); Keycloak (JWKS) | Built only from events; can be rebuilt |
| Payment fake | `payment-fake` | A ledger of charges and refunds in memory | none | none | Section 7.10 |
| Courier fake | `courier-fake` | A ledger of shipments in memory | none | none | Section 7.10 |
| Infrastructure | `postgres`, `rabbitmq`, `keycloak`, `otel-collector`, `jaeger`, `prometheus` | Data, messages, identities, telemetry | | | Public images, versions in `compose.yaml` |

**Ports** (all host ports are bound to `127.0.0.1`; set in `.env`)

| Host port | Container and port | What | Used by |
|-----------|--------------------|------|---------|
| 8090 | `gateway:8080` | The public API | Every client and test |
| 8190 | `keycloak:8080` | Tokens and the admin console | `tools/token.py`, your browser |
| 5442 | `postgres:5432` | PostgreSQL | `tools/db.py` and `tools/check_consistency.py` |
| 15690 | `rabbitmq:15672` | Management console and HTTP API | `tools/inject.py`, you |
| 16690 | `jaeger:16686` | Trace UI and trace API | AT-14, you |
| 9190 | `prometheus:9090` | Metric UI and query API | AT-12, AT-15, AT-16, you |
| 8091 | `payment-fake:8080` | Fake control routes and API | `tools/fakes.py` |
| 8092 | `courier-fake:8080` | Fake control routes and API | `tools/fakes.py` |

Not published: Orders, Inventory, Payments, Fulfilment and Order view (container port 8080 each), RabbitMQ AMQP (5672), the Collector (4317, 8889), RabbitMQ metrics (15692). Port conflicts: see the Setup step "Confirm the infrastructure works".

**Memory limits** (`mem_limit` in `compose.yaml`; N-05)

| Container | MiB | Container | MiB |
|-----------|-----|-----------|-----|
| gateway | 256 | postgres | 768 |
| orders, inventory, payments, fulfilment, order-view (384 each) | 1,920 | keycloak | 1,024 |
| payment-fake, courier-fake (128 each) | 256 | rabbitmq | 1,024 |
| otel-collector | 256 | jaeger, prometheus (512 each) | 1,024 |
| **Total** | | | **6,528** |

**Architecture decision records.** Write ten ADRs, `docs/adr/ADR-01.md` to `ADR-10.md`. Each has: Context (two sentences), Decision (copied from the Decisions table), Consequences, Evidence (a measurement or test result from your build) and Rejected alternative (one option, with a reason and one link to its official documentation). Write them in the week given:

| ADR | Topic | Week | Evidence to cite |
|-----|-------|------|------------------|
| 1 | Service boundaries and data ownership | 1 | The five databases and the isolation check of the Setup section |
| 2 | Broker: RabbitMQ versus NATS JetStream | 3 | AT-03 and AT-04 results |
| 3 | Saga style: choreography with a central decider versus orchestration | 7 | The nine matrix results of AT-08 |
| 4 | Outbox: polling versus change data capture | 3 | Outbox drain time after AT-03 |
| 5 | Idempotent consumers: inbox plus natural keys | 4 | AT-05a and AT-05b results |
| 6 | Message format and schema evolution | 10 | AT-18 and AT-19 results |
| 7 | Read model storage and rebuild | 8 | AT-11 hashes and p95 values |
| 8 | Resilience policy | 10 | AT-16 request count and breaker timeline |
| 9 | Service-to-service identity and tokens | 12 | AT-20 results |
| 10 | Observability: metric versus log versus span, forbidden labels | 9 | The trace of AT-14 and the metric list |

## 6. Data model

**Diagram 3: Write-side data model.** Open [diagrams/03-data-model.drawio](diagrams/03-data-model.drawio). How to read it: each large box is one database; each entity box lists its key columns (PK primary key, FK foreign key, UQ unique); an arrow points from the table that holds the foreign key to the table it references, labelled with the cardinality and the delete rule. The box "inbox_message and outbox_message" stands for the two tables described in section 6.1 that exist in every database that uses the broker. The read-side tables are in diagram 7 (section 7.7).

### 6.1 Conventions and shared tables

- Table and column names are lower snake case. Types: `uuid`, `text`, `integer`, `smallint`, `bigint`, `boolean`, `jsonb`, `timestamptz`, `char(3)`. Every `timestamptz` is UTC. "Null" says whether `NULL` is allowed.
- Each service applies its migrations at start-up: files `migrations/NNN_name.sql` in order, each in one transaction, recorded in the table `schema_migrations(version text primary key, applied_at timestamptz not null default now())`; an already recorded file is skipped; a failing file makes the service exit with code 1. Files: `001_init.sql` in every database service (all tables below), `002_seed.sql` in Orders and Inventory (section 6.7).
- Check constraints written as "check" below are real database constraints, not only code.

**`outbox_message`** (in `orders`, `inventory`, `payments`, `fulfilment`)

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| `seq` | bigint | no | generated always as identity | Primary key; defines publish order |
| `id` | uuid | no | | The event id; unique |
| `event_type` | text | no | | One of the 14 types in section 7.3 |
| `schema_version` | smallint | no | | |
| `routing_key` | text | no | | Section 7.3 |
| `order_id` | uuid | no | | Ordering key of the event |
| `body` | jsonb | no | | The complete envelope (section 7.3) |
| `traceparent` | text | yes | | W3C `traceparent` of the span that wrote the row |
| `created_at` | timestamptz | no | `now()` | |
| `published_at` | timestamptz | yes | | Set only after the broker's confirm |
| `attempts` | integer | no | 0 | Publish attempts so far |

| Index | Columns | Serves |
|-------|---------|--------|
| `ix_outbox_unpublished` | `(seq)` where `published_at is null` | The publisher's poll: oldest 100 unpublished rows; the `outbox.backlog` gauge; Orders' overload check |
| `ix_outbox_published_at` | `(published_at)` where `published_at is not null` | The cleanup job: delete sent rows older than 1 hour |

**`inbox_message`** (in all five databases)

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| `message_id` | uuid | no | | Primary key: the `event_id` of the processed message |
| `event_type` | text | no | | |
| `received_at` | timestamptz | no | `now()` | |

Index `ix_inbox_received_at (received_at)` serves the cleanup job (delete rows older than 7 days).

### 6.2 Orders database (`orders`, role `orders_app`)

**`price_list`**: the only source of prices.

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| `sku` | text | no | | Primary key; check matches `^[A-Z0-9-]{3,32}$` |
| `name` | text | no | | |
| `unit_price_cents` | integer | no | | check > 0 |
| `currency` | char(3) | no | `'EUR'` | check = `'EUR'` |

**`customer_order`** (not `order`, which is a reserved word)

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| `id` | uuid | no | | Primary key, UUIDv7 |
| `customer_id` | uuid | no | | The token's `sub` |
| `status` | text | no | `'pending'` | check in `pending`, `reserved`, `paid`, `confirmed`, `cancelling`, `cancelled`, `shipped` |
| `order_version` | integer | no | 1 | check >= 1; +1 on every status change |
| `subtotal_cents` | integer | no | | check > 0 |
| `shipping_cents` | integer | no | | check in (0, 500) |
| `total_cents` | integer | no | | check = `subtotal_cents + shipping_cents` |
| `currency` | char(3) | no | `'EUR'` | check = `'EUR'` |
| `note` | text | yes | | check null or length <= 200 |
| `stock_reserved`, `payment_captured`, `shipment_created` | boolean | no | false | Forward-progress flags (section 7.6) |
| `cancel_reason` | text | yes | | check null or in `out_of_stock`, `payment_declined`, `shipment_failed`, `timeout`, `customer_cancelled`, `support_cancelled`; check: not null exactly when status is `cancelling` or `cancelled` |
| `stock_released`, `refund_done`, `shipment_cancelled` | boolean | no | false | The three compensation answers received |
| `tracking_code` | text | yes | | Set when `ShipmentCreated` arrives |
| `request_id` | uuid | no | | `X-Request-Id` of the creating request; becomes the events' `correlation_id` |
| `traceparent` | text | yes | | Of the creating request |
| `saga_deadline_at` | timestamptz | no | | `created_at` + `SAGA_DEADLINE_SECONDS` |
| `created_at`, `updated_at` | timestamptz | no | `now()` | |

| Index | Columns | Serves |
|-------|---------|--------|
| `ix_order_deadline` | `(saga_deadline_at)` where status in (`pending`,`reserved`,`paid`) | The deadline scan every 5 seconds |
| `ix_order_status` | `(status)` | The checker and the `orders.by_status` gauge |

**`order_line`**

| Column | Type | Null | Rule |
|--------|------|------|------|
| `order_id` | uuid | no | Foreign key to `customer_order(id)` on delete cascade |
| `line_no` | smallint | no | check >= 1; primary key with `order_id` |
| `sku` | text | no | Foreign key to `price_list(sku)` on delete restrict; unique with `order_id` |
| `quantity` | integer | no | check between 1 and 20 |
| `unit_price_cents` | integer | no | check > 0; copied from `price_list` at order time |

**`order_status_history`**

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| `id` | bigint | no | generated always as identity | Primary key |
| `order_id` | uuid | no | | Foreign key to `customer_order(id)` on delete cascade |
| `order_version` | integer | no | | Unique with `order_id` (this index serves the timeline of `GET /orders/{id}`) |
| `from_status` | text | yes | | Null on the first row |
| `to_status` | text | no | | |
| `reason` | text | yes | | |
| `caused_by_service` | text | no | | check in `orders`, `inventory`, `payments`, `fulfilment` |
| `caused_by_event_id` | uuid | no | | Event that caused the change; for the first row the id of the `OrderPlaced` event; for a cause inside Orders (deadline, cancel request) the id of the `OrderStatusChanged` event written for this transition |
| `at` | timestamptz | no | `now()` | |

**`idempotency_record`**

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| `customer_id` | uuid | no | | Primary key with `idempotency_key` |
| `idempotency_key` | text | no | | check matches `^[A-Za-z0-9_-]{1,64}$` |
| `request_hash` | text | no | | SHA-256 of the raw request body, 64 lowercase hex characters |
| `order_id` | uuid | no | | Foreign key to `customer_order(id)` on delete cascade |
| `response_body` | jsonb | no | | The 202 body that was returned |
| `created_at` | timestamptz | no | `now()` | Index `ix_idem_created_at (created_at)` serves the cleanup (delete older than 24 hours) |

Plus `outbox_message`, `inbox_message`, `schema_migrations`.

### 6.3 Inventory database (`inventory`, role `inventory_app`)

**`stock_item`**: `sku` text primary key; `on_hand` integer not null, check >= 0; `reserved` integer not null default 0, check >= 0; check `reserved <= on_hand`; `updated_at` timestamptz not null default `now()`. Available quantity = `on_hand - reserved`.

**`reservation`** (one row per order, the natural key)

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| `order_id` | uuid | no | | Primary key |
| `status` | text | no | | check in `held`, `rejected`, `released` |
| `cancel_answered` | boolean | no | false | True once `StockReleased` was emitted for this order |
| `created_at`, `updated_at` | timestamptz | no | `now()` | |

Index `ix_reservation_status (status)` serves the checker.

**`reservation_line`**: `order_id` uuid not null, foreign key to `reservation(order_id)` on delete cascade; `sku` text not null, foreign key to `stock_item(sku)` on delete restrict; `quantity` integer not null, check > 0; primary key `(order_id, sku)`. Index `ix_reservation_line_sku (sku)` serves the checker's conservation check (reserved equals the sum of held lines per SKU). A `rejected` reservation has no lines. A tombstone has no lines.

Plus `outbox_message`, `inbox_message`, `schema_migrations`.

### 6.4 Payments database (`payments`, role `payments_app`)

**`payment`** (one row per order)

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| `id` | uuid | no | | Primary key, UUIDv7; also the provider's resource id |
| `order_id` | uuid | no | | Unique |
| `amount_cents` | integer | yes | | check null or > 0; null only on a tombstone |
| `currency` | char(3) | yes | | `EUR`, null only on a tombstone |
| `lines` | jsonb | yes | | The `lines` of `StockReserved`, forwarded in `PaymentCaptured` |
| `status` | text | no | `'pending'` | check in `pending`, `captured`, `declined`, `voided`, `refunded`; check: `pending` requires `amount_cents` not null |
| `provider_charge_id` | text | yes | | From the provider's answer |
| `decline_code` | text | yes | | |
| `attempts` | integer | no | 0 | Provider charge calls started |
| `next_attempt_at` | timestamptz | no | `now()` | Also the lease: while a call is in flight it is `now()` + 30 s |
| `cancel_requested` | boolean | no | false | |
| `cancel_answered` | boolean | no | false | True once `RefundCompleted` was emitted |
| `correlation_id` | uuid | yes | | Copied from the triggering event |
| `traceparent` | text | yes | | Of the triggering message |
| `created_at`, `updated_at` | timestamptz | no | `now()` | |

Index `ix_payment_due (next_attempt_at)` where status = `pending` serves the charge worker's poll.

**`refund`** (at most one per payment): `id` uuid primary key; `payment_id` uuid not null unique, foreign key to `payment(id)` on delete restrict; `amount_cents` integer not null, check > 0; `status` text not null default `'pending'`, check in `pending`, `completed`; `attempts` integer not null default 0; `next_attempt_at` timestamptz not null default `now()`; `provider_refund_id` text null; `created_at` timestamptz not null default `now()`; `completed_at` timestamptz null. Index `ix_refund_due (next_attempt_at)` where status = `pending`.

**`provider_call`** (an audit row written before each call and completed after it)

| Column | Type | Null | Rule |
|--------|------|------|------|
| `id` | bigint | no | Primary key, generated always as identity |
| `payment_id` | uuid | no | Foreign key to `payment(id)` on delete restrict |
| `kind` | text | no | check in `charge`, `refund` |
| `attempt` | integer | no | 1, 2, 3 ... per payment and kind |
| `started_at` | timestamptz | no | default `now()` |
| `duration_ms` | integer | yes | Null until the call ends |
| `outcome` | text | yes | check null or in `approved`, `declined`, `refunded`, `error`, `timeout`, `circuit_open`; null while in flight or after a crash |
| `http_status` | integer | yes | |

Index `ix_provider_call_payment (payment_id, started_at)` serves AT-07 and AT-16.

Plus `outbox_message`, `inbox_message`, `schema_migrations`.

### 6.5 Fulfilment database (`fulfilment`, role `fulfilment_app`)

**`shipment`** (one row per order)

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| `id` | uuid | no | | Primary key, UUIDv7; also the courier's resource id |
| `order_id` | uuid | no | | Unique |
| `status` | text | no | `'pending'` | check in `pending`, `booked`, `failed`, `cancelled`, `shipped` |
| `confirmed_at` | timestamptz | yes | | Set when `OrderConfirmed` arrives |
| `tracking_code` | text | yes | | From the courier |
| `failure_code` | text | yes | | From a courier rejection |
| `attempts` | integer | no | 0 | Courier booking calls started |
| `next_attempt_at` | timestamptz | no | `now()` | Also the lease (now + 30 s while a call is in flight) |
| `cancel_requested` | boolean | no | false | |
| `cancel_answered` | boolean | no | false | True once `ShipmentCancelled` was emitted |
| `correlation_id`, `traceparent` | uuid, text | yes | | As in `payment` |
| `created_at`, `updated_at` | timestamptz | no | `now()` | |
| `shipped_at` | timestamptz | yes | | |

| Index | Columns | Serves |
|-------|---------|--------|
| `ix_shipment_due` | `(next_attempt_at)` where status = `pending` or (status = `booked` and `cancel_requested`) | The booking worker's poll |
| `ix_shipment_ready` | `(created_at, id)` where status = `booked` and `confirmed_at` is not null | `GET /warehouse/ready` |

**`shipment_line`**: `shipment_id` uuid not null, foreign key to `shipment(id)` on delete cascade; `sku` text not null; `quantity` integer not null, check > 0; primary key `(shipment_id, sku)`.

**`courier_call`**: like `provider_call` with `shipment_id` (foreign key to `shipment(id)` on delete restrict), `kind` check in `book`, `cancel`, and `outcome` check null or in `booked`, `cancelled`, `rejected`, `error`, `timeout`, `circuit_open`. Index `ix_courier_call_shipment (shipment_id, started_at)`.

Plus `outbox_message`, `inbox_message`, `schema_migrations`. The read-side tables (`order_summary`, `order_timeline_entry`, `projection_checkpoint`) are in section 7.7.

### 6.6 Order view database (`orderview`, role `orderview_app`)

Tables are in section 7.7 together with the projection rules; the database also has `inbox_message` and `schema_migrations`.

### 6.7 Seed data

Migration `002_seed.sql` of Orders inserts into `price_list`; migration `002_seed.sql` of Inventory inserts into `stock_item` (`reserved` 0). Both use these seven rows exactly:

| sku | name | unit_price_cents | on_hand |
|-----|------|------------------|---------|
| `BOOT-TRAIL-42` | Trail boots, size 42 | 12900 | 100000 |
| `JACKET-RAIN-M` | Rain jacket, size M | 8900 | 100000 |
| `SOCK-WOOL-L` | Wool socks, size L | 1500 | 100000 |
| `STOVE-GAS-1` | Gas stove | 4500 | 100000 |
| `LAMP-HEAD-1` | Head lamp | 2500 | 100000 |
| `TENT-2P-LIMITED` | Two-person tent, limited stock | 24900 | 50 |
| `SOCK-DECLINE-TEST` | Test item whose payment is always declined | 1113 | 100000 |

Load tests use the first five SKUs. `TENT-2P-LIMITED` is for AT-06 and matrix case 1; `SOCK-DECLINE-TEST` for AT-07b and matrix case 2.

## 7. Interfaces and behaviour

### 7.1 Public HTTP API (through the gateway)

You write `contracts/openapi.yaml` (OpenAPI 3.1) from this section: the six routes, the request and response schemas below with `additionalProperties: false` on every object, the security scheme (HTTP bearer, JWT), the problem schema of section 7.2 and every status code listed.

**Rules for every route**

- Base URL `http://127.0.0.1:8090`. Every route except `GET /healthz` and `GET /readyz` needs the header `Authorization: Bearer <access token>` (section 8). Request and response bodies are `application/json; charset=utf-8`; errors are `application/problem+json`. Field names are lower snake case. Amounts end in `_cents`. Timestamps are RFC 3339 UTC with 3 fractional digits and `Z` (for example `2026-12-08T10:15:30.123Z`). Ids are UUIDs in lower case.
- The gateway starts a new trace for every request (it ignores an incoming `traceparent`: the edge is untrusted) and adds to every response the headers `X-Request-Id` (a new UUID version 4; a client-sent value is ignored), `X-Trace-Id` (the 32 hexadecimal characters of the trace id; added in week 9), `X-Content-Type-Options: nosniff` and `Cache-Control: no-store`.
- Order of checks: route exists (else `404 not-found`; wrong method `405 method-not-allowed`), body at most 8,192 bytes (`413 payload-too-large`), token (`401 unauthenticated`), rate limit per token `sub` (`429 rate-limited` with `Retry-After: 1`; it needs the validated token, so requests without a valid token are rejected before it), role (`403 forbidden`), `Content-Type` is `application/json` for requests with a body (`415 unsupported-media-type`), then the service's own checks.
- Rate limit: 50 requests per second per token `sub`, bucket size 200 (token bucket: 200 tokens at start, 50 added per second, one consumed per request), kept in the gateway's memory.
- The gateway forwards the `Authorization` header unchanged, and sends its own `X-Request-Id` and the `traceparent` of its request span to the upstream; the upstream uses them for `request_id` and for tracing.
- The route table is the API inventory. There is no other public route, no debug route and no route to Inventory or Payments.

| # | Method and path | Upstream | Roles | Success |
|---|-----------------|----------|-------|---------|
| 1 | `POST /orders` | Orders | `customer` | `202` |
| 2 | `GET /orders/{id}` | Order view (Orders while `ORDER_READS_UPSTREAM=orders`) | `customer` (own orders), `support` (any) | `200` |
| 3 | `GET /orders` | Order view | `customer` (own orders), `support` (any) | `200` |
| 4 | `POST /orders/{id}/cancel` | Orders | `customer` (own orders), `support` (any) | `202` |
| 5 | `GET /warehouse/ready` | Fulfilment | `warehouse` | `200` |
| 6 | `POST /warehouse/shipments/{shipment_id}/shipped` | Fulfilment | `warehouse` | `200` |
| 7 | `GET /healthz` | Gateway | none | `200` |
| 8 | `GET /readyz` | Gateway | none | `200` or `503` |

**Route 1: `POST /orders`**

Headers: `Idempotency-Key` is required, 1 to 64 characters from `A-Z a-z 0-9 _ -` (otherwise `400 invalid-request`). Body:

| Field | Type | Required | Rule |
|-------|------|----------|------|
| `lines` | array of objects | yes | 1 to 10 items |
| `lines[].sku` | string | yes | Must exist in `price_list`; unique within the array |
| `lines[].quantity` | integer | yes | 1 to 20 |
| `note` | string or null | no | At most 200 characters; no control characters (code points below U+0020) |

Any other property, at any level, is rejected with `422 validation-failed` and a pointer to it (for example `/lines/0/unit_price_cents`): the client never sets prices or status. Malformed JSON gives `400 invalid-request`. Each validation failure is one item of `errors`: `{"pointer": "/lines/0/quantity", "message": "<free text>"}`.

Behaviour, in this order:

1. Compute `request_hash` = SHA-256 of the raw body bytes, as 64 lowercase hex characters.
2. If the number of unpublished rows in Orders' `outbox_message` is 5,000 or more, answer `503 overloaded` with `Retry-After: 5` (backpressure).
3. Look up each SKU's price; compute the amounts with the rules of section 7.6.5.
4. In one database transaction: insert `customer_order` (status `pending`, `order_version` 1, `saga_deadline_at` = now + `SAGA_DEADLINE_SECONDS`, `request_id` = this request's `X-Request-Id`), its `order_line` rows, the first `order_status_history` row (`from_status` null, `to_status` `pending`, `caused_by_service` `orders`, `caused_by_event_id` = the id of the `OrderPlaced` event), the `OrderPlaced` outbox row (section 7.3; `schema_version` = `ORDER_PLACED_VERSION`), and finally the `idempotency_record` (`response_body` = the 202 body). If that last insert violates the primary key (the same customer and key already exist), roll the whole transaction back: if the stored `request_hash` equals this one, answer `202` with the stored body and the header `Idempotent-Replayed: true`; otherwise answer `422` with slug `idempotency-key-reuse`. (When requests race, the unique index makes the later ones wait for the first transaction, so exactly one order is created.)
5. Answer `202`, header `Location: /orders/{id}`, body `{"order_id": "<uuid>", "status": "pending", "status_url": "/orders/<uuid>"}`.

Example request and response (the property `note` is accepted from week 10; leave it out before that):

```http
POST /orders HTTP/1.1
Authorization: Bearer <token of chloe>
Idempotency-Key: k-0001
Content-Type: application/json

{"lines":[{"sku":"SOCK-WOOL-L","quantity":2}],"note":"leave at the door"}
```

```json
{ "order_id": "019b1c2e-4f10-7a3b-8c55-0d9a6e2f1a01", "status": "pending", "status_url": "/orders/019b1c2e-4f10-7a3b-8c55-0d9a6e2f1a01" }
```

Status codes: `202`, `400`, `401`, `403`, `413`, `415`, `422` (`validation-failed`, `idempotency-key-reuse`), `429`, `502`, `503` (`overloaded`, `service-unavailable`), `504`.

**Route 2: `GET /orders/{id}`**

`id` must be a UUID (`400 invalid-request` otherwise). A customer asking for another customer's order gets `404 order-not-found` (the same as for an unknown id, so ids cannot be probed). While the read model has not yet seen a new order (normally under 1 second) the answer is also `404`; clients poll. Response `200` (fields are exact; there are no payment or courier internals):

```json
{
  "order_id": "019b1c2e-4f10-7a3b-8c55-0d9a6e2f1a01",
  "customer_id": "c1000000-0000-4000-8000-000000000001",
  "status": "confirmed",
  "lines": [
    { "sku": "BOOT-TRAIL-42", "quantity": 2, "unit_price_cents": 12900, "line_total_cents": 25800 },
    { "sku": "SOCK-WOOL-L", "quantity": 1, "unit_price_cents": 1500, "line_total_cents": 1500 }
  ],
  "subtotal_cents": 27300,
  "shipping_cents": 0,
  "total_cents": 27300,
  "currency": "EUR",
  "note": null,
  "tracking_code": "SMX-48201937",
  "cancel_reason": null,
  "created_at": "2026-12-08T10:15:30.123Z",
  "updated_at": "2026-12-08T10:15:31.402Z",
  "timeline": [
    { "order_version": 1, "at": "2026-12-08T10:15:30.123Z", "service": "orders", "event_id": "019b1c2e-4f11-7000-8000-000000000001", "from_status": null, "to_status": "pending", "reason": null },
    { "order_version": 2, "at": "2026-12-08T10:15:30.610Z", "service": "inventory", "event_id": "019b1c2e-4f12-7000-8000-000000000002", "from_status": "pending", "to_status": "reserved", "reason": null }
  ]
}
```

(The timeline of a confirmed order has four entries; two are shown.) Status codes: `200`, `400`, `401`, `403` (warehouse and ops tokens), `404`, `429`, `502`, `503`, `504`.

**Route 3: `GET /orders`**

Query parameters: `customer` (UUID; a `customer` caller may omit it or give its own `sub`, anything else is `403 forbidden`; a `support` caller may give any), `status` (one of the seven statuses), `limit` (integer 1 to 100, default 20), `cursor` (opaque, at most 200 characters). Invalid values give `400 invalid-request`. A `customer` caller without `customer` gets their own orders; a `support` caller without `customer` gets all orders. Sort: `created_at` descending, then `order_id` descending. Response:

```json
{ "items": [ { "order_id": "019b1c2e-4f10-7a3b-8c55-0d9a6e2f1a01", "status": "confirmed", "total_cents": 27300, "currency": "EUR", "created_at": "2026-12-08T10:15:30.123Z", "updated_at": "2026-12-08T10:15:31.402Z" } ], "next_cursor": "eyJjIjoiMjAyNi0xMi0wOFQxMDoxNTozMC4xMjM0NTZaIiwiaSI6IjAxOWIxYzJlLTRmMTAtN2EzYi04YzU1LTBkOWE2ZTJmMWEwMSJ9" }
```

`next_cursor` is `null` on the last page. The cursor is the base64url (no padding) encoding of the JSON `{"c": "<created_at with 6 fractional digits>", "i": "<order_id>"}` of the last item returned; the next page contains the items strictly before that pair in the sort order. A cursor that does not decode gives `400 invalid-request`. Status codes: `200`, `400`, `401`, `403`, `429`, `502`, `503`, `504`.

**Route 4: `POST /orders/{id}/cancel`**

The body must be empty or `{}`. Decision by the order's status in Orders' database: `pending`, `reserved`, `paid` become `cancelling` with reason `customer_cancelled` (caller role `customer`) or `support_cancelled` (role `support`) and answer `202 {"order_id": "<id>", "status": "cancelling"}`; `cancelling` and `cancelled` answer `202` with the current status and change nothing; `confirmed` and `shipped` answer `409 order-not-cancellable`; an unknown order, or an order of another customer for a `customer` caller, answers `404 order-not-found`. Status codes: `202`, `400`, `401`, `403`, `404`, `409`, `413`, `415`, `429`, `502`, `503`, `504`.

**Route 5: `GET /warehouse/ready`**

Query `limit` and `cursor` as in route 3. Lists shipments with status `booked` whose order has been confirmed (`confirmed_at` set), oldest first (`created_at` ascending, then `id` ascending; the cursor encodes `{"c": ..., "i": <shipment id>}` the same way and the next page is strictly after it). Item: `{"shipment_id", "order_id", "tracking_code", "created_at", "lines": [{"sku", "quantity"}]}`; the envelope is `{"items": [...], "next_cursor": ...}`. Status codes: `200`, `400`, `401`, `403`, `429`, `502`, `503`, `504`.

**Route 6: `POST /warehouse/shipments/{shipment_id}/shipped`**

Body empty or `{}`. A `booked` shipment with `confirmed_at` set becomes `shipped` (`shipped_at` = now) and a `ShipmentDispatched` event is written to the outbox; answer `200 {"shipment_id": "<id>", "status": "shipped", "shipped_at": "<ts>"}`. An already `shipped` shipment answers `200` with the same body and writes no event. A `cancelled` shipment answers `409 shipment-cancelled`; a `pending`, `failed` or not yet confirmed shipment answers `409 shipment-not-ready`; an unknown id answers `404 shipment-not-found`. Status codes: `200`, `400`, `401`, `403`, `404`, `409`, `413`, `415`, `429`, `502`, `503`, `504`.

**Routes 7 and 8** answer from the gateway itself: `/healthz` always `200 {"status":"ok"}`; `/readyz` is `200 {"status":"ready"}` once the signing keys have been loaded, else `503 {"status":"unavailable","failing":["keys"]}`.

**Orders' own read route.** Orders also serves `GET /orders/{id}` (same rules, same response, timeline from `order_status_history`) because the gateway uses it in weeks 1 to 6. Orders reads its own tables, never the read model.

### 7.2 Errors

Every error body is RFC 9457 problem details: `{"type": "https://saltmarsh.example/problems/<slug>", "title": "<fixed title>", "status": <int>, "detail": "<one sentence, no internals>", "instance": "<request path>", "request_id": "<X-Request-Id>"}`; `422 validation-failed` adds `errors`. Responses never contain stack traces, SQL, host names or tokens.

| Slug | Status | When |
|------|--------|------|
| `invalid-request` | 400 | Malformed JSON, bad UUID, bad query value, bad cursor, missing or invalid `Idempotency-Key` |
| `unauthenticated` | 401 | Token missing, malformed, wrongly signed, expired, wrong issuer or audience; also sets `WWW-Authenticate: Bearer` |
| `forbidden` | 403 | The token's roles do not allow the route, or a `customer` asks for another customer in `GET /orders` |
| `order-not-found` | 404 | Unknown order, another customer's order, or not yet in the read model |
| `shipment-not-found` | 404 | Unknown shipment |
| `not-found` | 404 | No such route |
| `method-not-allowed` | 405 | Route exists, method does not |
| `order-not-cancellable` | 409 | Cancel of a `confirmed` or `shipped` order |
| `shipment-cancelled` | 409 | Dispatch of a cancelled shipment |
| `shipment-not-ready` | 409 | Dispatch of a shipment that is not booked and confirmed |
| `payload-too-large` | 413 | Body over 8,192 bytes |
| `unsupported-media-type` | 415 | Body without `Content-Type: application/json` |
| `validation-failed` | 422 | A body field breaks a rule; `errors` lists each |
| `idempotency-key-reuse` | 422 | Same key, different body |
| `rate-limited` | 429 | Over 50 requests per second per subject; `Retry-After: 1` |
| `internal-error` | 500 | Unexpected failure |
| `upstream-unavailable` | 502 | Upstream refused the connection or its breaker is open |
| `overloaded` | 503 | Orders' outbox backlog is 5,000 or more; `Retry-After: 5` |
| `service-unavailable` | 503 | A required dependency (database) is down; `Retry-After: 5` |
| `upstream-timeout` | 504 | The upstream did not answer within its timeout |

### 7.3 Events

All events are JSON messages published to the exchange `saltmarsh.events` (section 7.4). Every message has this envelope (the whole body is validated against the event's schema file, section 7.5):

| Field | Type | Rule |
|-------|------|------|
| `event_id` | string (uuid) | Unique per event; UUIDv7 made by the producer; equals the outbox row `id` |
| `event_type` | string | One of the 14 names below |
| `schema_version` | integer | 1 or higher; per event type |
| `producer` | string | `orders`, `inventory`, `payments` or `fulfilment` |
| `occurred_at` | string | RFC 3339 UTC with 3 fractional digits, taken when the outbox row is written |
| `correlation_id` | string (uuid) | The `request_id` of the order's creating request; every service copies it from the event that triggered its event |
| `order_id` | string (uuid) | The order the event is about |
| `data` | object | The payload of the table below |

AMQP properties set on every message: `message_id` = `event_id`, `type` = `event_type`, `app_id` = `producer`, `content_type` = `application/json`, `delivery_mode` = 2 (persistent), `timestamp` = `occurred_at` in whole seconds; header `traceparent` = the outbox row's `traceparent`. Consumers read the body only (never the properties) except `traceparent`.

| Event type | Producer | Routing key | Consumers | `data` (all fields required unless marked optional) |
|------------|----------|-------------|-----------|------------------------------------------------------|
| `OrderPlaced` v1 | orders | `order.placed` | inventory, order-view | `customer_id` uuid; `lines` array of 1 to 10 `{sku, quantity 1..20, unit_price_cents}`; `subtotal_cents`; `shipping_cents`; `total_cents`; `currency` `"EUR"`; `saga_deadline_at` timestamp |
| `OrderPlaced` v2 | orders | `order.placed` | inventory, order-view | v1 plus optional `note` (string or null, at most 200 characters) |
| `OrderStatusChanged` v1 | orders | `order.status_changed` | order-view | `from_status` string or null; `to_status`; `order_version` integer; `reason` string or null; `caused_by_service` string; `caused_by_event_id` uuid; `tracking_code` string or null |
| `OrderConfirmed` v1 | orders | `order.confirmed` | fulfilment | `{}` (empty object) |
| `OrderCancelled` v1 | orders | `order.cancelled` | inventory, payments, fulfilment | `reason` one of `out_of_stock`, `payment_declined`, `shipment_failed`, `timeout`, `customer_cancelled`, `support_cancelled` |
| `StockReserved` v1 | inventory | `stock.reserved` | payments, orders | `lines` array of `{sku, quantity}`; `total_cents`; `currency` |
| `StockRejected` v1 | inventory | `stock.rejected` | orders | `reason` `"out_of_stock"`; `unavailable` array of `{sku, requested, available}` |
| `StockReleased` v1 | inventory | `stock.released` | orders | `released_lines` array of `{sku, quantity}` (empty when nothing was held) |
| `PaymentCaptured` v1 | payments | `payment.captured` | fulfilment, orders | `payment_id` uuid; `amount_cents`; `currency`; `lines` array of `{sku, quantity}` |
| `PaymentFailed` v1 | payments | `payment.failed` | orders | `reason` `"card_declined"`; `decline_code` string |
| `RefundCompleted` v1 | payments | `payment.refunded` | orders | `refunded_cents` integer, 0 or more (0 when nothing had been charged) |
| `ShipmentCreated` v1 | fulfilment | `shipment.created` | orders | `shipment_id` uuid; `tracking_code` |
| `ShipmentFailed` v1 | fulfilment | `shipment.failed` | orders | `reason` `"courier_rejected"`; `failure_code` string |
| `ShipmentCancelled` v1 | fulfilment | `shipment.cancelled` | orders | `courier_cancelled` boolean |
| `ShipmentDispatched` v1 | fulfilment | `shipment.dispatched` | orders | `shipment_id` uuid |

Example (`OrderPlaced` version 2):

```json
{
  "event_id": "019b1c2e-4f11-7000-8000-000000000001",
  "event_type": "OrderPlaced",
  "schema_version": 2,
  "producer": "orders",
  "occurred_at": "2026-12-08T10:15:30.123Z",
  "correlation_id": "6f1d3c52-8a0e-4c57-9d3e-2b7a1c0e9f11",
  "order_id": "019b1c2e-4f10-7a3b-8c55-0d9a6e2f1a01",
  "data": {
    "customer_id": "c1000000-0000-4000-8000-000000000001",
    "lines": [ { "sku": "SOCK-WOOL-L", "quantity": 2, "unit_price_cents": 1500 } ],
    "subtotal_cents": 3000,
    "shipping_cents": 500,
    "total_cents": 3500,
    "currency": "EUR",
    "note": "leave at the door",
    "saga_deadline_at": "2026-12-08T10:17:30.123Z"
  }
}
```

Example (`OrderStatusChanged` version 1):

```json
{
  "event_id": "019b1c2e-4f12-7000-8000-000000000002",
  "event_type": "OrderStatusChanged",
  "schema_version": 1,
  "producer": "orders",
  "occurred_at": "2026-12-08T10:15:30.610Z",
  "correlation_id": "6f1d3c52-8a0e-4c57-9d3e-2b7a1c0e9f11",
  "order_id": "019b1c2e-4f10-7a3b-8c55-0d9a6e2f1a01",
  "data": { "from_status": "pending", "to_status": "reserved", "order_version": 2, "reason": null, "caused_by_service": "inventory", "caused_by_event_id": "019b1c2e-4f13-7000-8000-000000000003", "tracking_code": null }
}
```

Personal data: events carry the customer's id (the token `sub`) and nothing else about the person: no name, e-mail or address. Events are copied into queues, a stream, logs and traces, so the minimum is carried.

### 7.4 Broker topology (RabbitMQ)

**Diagram 6: Message topology.** Open [diagrams/06-message-topology.drawio](diagrams/06-message-topology.drawio). How to read it: the left box is the topic exchange `saltmarsh.events`; each arrow to a queue is labelled with the routing keys bound; the four quorum queues and the stream are in the middle; arrows labelled "dead-letter" lead to the direct exchange `saltmarsh.dlx` (the stream's arrow is labelled "app publishes": Order view publishes its own dead letters, section 7.4) and on to the five dead-letter queues, whose arrows are labelled "key = queue name" (the binding key equals the source queue's name).

All of it is created by `rabbitmq/definitions.json` (Setup section); services never declare anything. Vhost `saltmarsh`.

| Object | Type | Purpose | Important arguments |
|--------|------|---------|---------------------|
| `saltmarsh.events` | topic exchange, durable | Every producer publishes here with the routing key of section 7.3 | |
| `saltmarsh.dlx` | direct exchange, durable | Receives dead letters | |
| `orders.events`, `inventory.events`, `payments.events`, `fulfilment.events` | quorum queues | One per business consumer; bindings in the table below | `x-delivery-limit` 10: a message that has been requeued by `basic.reject` more than 10 times (11 deliveries in all) is dead-lettered with reason `delivery_limit`; `x-dead-letter-exchange` `saltmarsh.dlx`; `x-dead-letter-routing-key` = the queue's own name |
| `order-view.events` | stream queue | The read model's feed; keeps all messages | `x-max-age` `7D` |
| `<queue>.dlq` (five) | quorum queues | Collect dead letters; nothing consumes them automatically | |

| Queue | Bound routing keys |
|-------|--------------------|
| `orders.events` | `stock.reserved`, `stock.rejected`, `stock.released`, `payment.captured`, `payment.failed`, `payment.refunded`, `shipment.created`, `shipment.failed`, `shipment.cancelled`, `shipment.dispatched` |
| `inventory.events` | `order.placed`, `order.cancelled` |
| `payments.events` | `stock.reserved`, `order.cancelled` |
| `fulfilment.events` | `payment.captured`, `order.confirmed`, `order.cancelled` |
| `order-view.events` | `order.placed`, `order.status_changed` |

**Publisher rules** (the outbox publisher of each producing service)

1. Open one connection and one channel with publisher confirms on. Publish with `mandatory` true, persistent messages, the properties of section 7.3.
2. Every 200 ms, if the previous batch is finished: read the oldest 100 rows with `published_at` empty in `seq` order; publish them in that order; wait up to 5 seconds for the confirm of every one.
3. For each row confirmed by the broker (ack) set `published_at = now()`. For a row that was nacked, returned as unroutable, or not confirmed within 5 seconds: leave it unpublished, add 1 to `attempts`, log `ERROR`, and wait `full_jitter(attempts, 500, 8000)` (section 7.8) before the next batch.
4. When the connection drops, reconnect after `full_jitter` with base 1,000 ms and cap 10,000 ms; the rows stay unpublished meanwhile.

**Consumer rules** (the four quorum-queue consumers)

1. One connection; `basic.qos(prefetch_count=20)`; manual acknowledgements; at most 4 handlers run at the same time.
2. For each delivery, in this order: parse the JSON and validate it against the schema for its `event_type` and `schema_version` (section 7.5); then one database transaction that inserts the `inbox_message` row (`ON CONFLICT DO NOTHING`), runs the handler and inserts the outbox rows; then acknowledge. If the inbox insert found the id already present, the transaction does nothing else and the message is acknowledged (outcome `duplicate`).
3. Failure handling:

| Situation | Action |
|-----------|--------|
| Body is not JSON, fails its schema, has an unknown `event_type`, or has a `schema_version` that has no schema file | `basic.reject` with `requeue=false` at once (the broker dead-letters it with reason `rejected`); log `ERROR` `poison_message`; counter outcome `dead_letter` |
| The handler or the database fails (exception, deadlock `40P01`, serialization failure `40001`, database unreachable) | Roll back; wait `full_jitter(n + 1, 500, 10000)`, where `n` is the header `x-delivery-count` (0 when the header is absent); then `basic.reject` with `requeue=true` (not `basic.nack`: since RabbitMQ 4.3 a nacked message does not count towards the delivery limit and does not raise `x-delivery-count`, a rejected one does; see https://www.rabbitmq.com/docs/quorum-queues#poison-message-handling); outcome `retry`. Once the message has been requeued more than 10 times the broker dead-letters it with reason `delivery_limit` |
| Handler decides to ignore (late or unknown order) | Commit the inbox row, acknowledge; outcome `ignored`; log `WARN` `unknown_order` or `INFO` `ignored_late` |
| Success | Acknowledge after the commit; outcome `ok` |

4. If the environment variable `TEST_HOOKS` is `true` and the message has the header `x-test-fail` equal to `true`, the handler throws before touching the database (this produces the second row of the table; AT-13).
5. If `HANDLER_DELAY_MS` is above 0, every handler sleeps that many milliseconds before it starts (AT-17).
6. The longest wait before a dead letter is 500 + 1,000 + 2,000 + 4,000 + 8,000 + 6 × 10,000 ms = 75.5 s (the waits before the 11 rejections, each at its maximum), so AT-13b allows 90 seconds.

**Stream consumer rules** (Order view)

1. `basic.qos(prefetch_count=100)`; manual acknowledgements; consume `order-view.events` with the consumer argument `x-stream-offset` set to the integer `stream_offset + 1` from the row `projection_checkpoint` where `consumer = 'order-view'` when that row exists, else to the string `first`.
2. Each delivery carries its offset in the message header `x-stream-offset`. Per delivery, in one transaction: insert the inbox row, apply the projection (section 7.7), set `projection_checkpoint.stream_offset` to this offset (insert the row if absent; never decrease it); commit; acknowledge. Messages are processed one at a time in stream order.
3. A message that is not valid JSON or fails its schema is published unchanged to `saltmarsh.dlx` with routing key `order-view.events` and the headers `x-dead-letter-reason` (`rejected`), `x-original-routing-key` and `traceparent`, its offset is checkpointed, and it is acknowledged. A message whose projection fails is attempted up to 5 times in all (waits of 1, 2, 4 and 8 seconds between the attempts), then dead-lettered the same way with reason `retries_exhausted`.

### 7.5 Event schemas and contract files

- One file per event type and version: `contracts/events/<EventType>.v<N>.schema.json`, JSON Schema draft 2020-12, describing the whole envelope: `$schema` `https://json-schema.org/draft/2020-12/schema`; `$id` `https://saltmarsh.example/events/<EventType>.v<N>`; `type` `object`; `required` listing every envelope field; `properties.event_type` `{"const": "<EventType>"}`; `properties.schema_version` `{"const": N}`; `properties.data` with its own `type`, `required` and `properties` (types, `minimum`, `maximum`, `maxLength`, `enum` as in section 7.3). `additionalProperties` is left at its default (true) so that readers tolerate new fields. 15 files: 14 event types plus `OrderPlaced.v2`.
- Every producer has a unit test that builds one sample of each event it produces with its real serializer and writes it to `contracts/samples/<EventType>.v<N>.json`.
- Every consumer has one expectation file per event it consumes (19 files in total, one per consumer and event type in section 7.3): `contracts/consumers/<service>/<EventType>.json`:

  ```json
  {
    "consumer": "payments",
    "event_type": "StockReserved",
    "schema_versions": [1],
    "reads": {
      "order_id": "string",
      "data.lines[].sku": "string",
      "data.lines[].quantity": "integer",
      "data.total_cents": "integer",
      "data.currency": "string"
    }
  }
  ```

  `reads` lists every path the consumer's code requires; a dot goes into an object, `[]` into each array item; the value is the JSON Schema type (`string`, `integer`, `number`, `boolean`, `object`, `array`). A property whose schema `type` is a list that contains `null` (for example `["string", "null"]`) matches the type name without `null`. A consumer that also reads an optional property lists it under a second key `reads_optional` in the same format (Order view lists `"data.note": "string"` for `OrderPlaced`). For `OrderPlaced`, `schema_versions` is `[1, 2]`.
- `python tools/contract_check.py` exits 1 and prints one line per violation when: (1) a sample does not validate against its schema; (2) a `reads` path is not a required property of the stated type in every listed schema version, or a `reads_optional` path exists in a listed schema version with a different type; (3) a schema differs from its copy in `contracts/baseline/` by losing a property, changing a property's `type`, adding a property to `required`, changing a `const`, or narrowing an `enum`, `minimum`, `maximum` or `maxLength`; (4) a consumer/event pair of section 7.3 has no expectation file. Adding a property that is not in `required`, widening a limit, or adding a new schema file passes. `contract_check.py --accept` copies `contracts/events/` over `contracts/baseline/` (run it when you release a change you want to keep).
- Version rule: within a version only additive changes. A change that would be breaking becomes a new schema version (new file, new `schema_version` value, producer switched by configuration) and every consumer handles both versions until the old one is retired.

### 7.6 State machines and business rules

In every handler table of this section the first row that matches applies, and a handler runs inside the consumer transaction of section 7.4.
#### 7.6.1 Order status (Orders is the only writer)

**Diagram 5: Order status.** Open [diagrams/05-order-state.drawio](diagrams/05-order-state.drawio). How to read it: each rounded box is a status; each arrow is a transition labelled with its trigger. The arrows show the usual path; because events from different services can arrive in another order, the real status follows the flag rule below and may skip `reserved` or `paid`. `confirmed`, `shipped` and `cancelled` are final for the saga (only `confirmed` has an arrow out, to `shipped`; none leaves `cancelled` or `shipped`); three arrows enter `cancelling` from the forward statuses, each labelled with one failure event, but every one of `StockRejected`, `PaymentFailed` and `ShipmentFailed` is allowed from `pending`, `reserved` and `paid` (table below); the dashed note adds the two triggers (deadline, cancel request) that also enter `cancelling` from those three statuses.

Every transition runs in one Orders database transaction that also does these things: `order_version` + 1; one `order_status_history` row (`caused_by_service` and `caused_by_event_id` name the cause; for a cause inside Orders, which is the deadline or a cancel request, `caused_by_event_id` is the id of the `OrderStatusChanged` event written for this transition); one `OrderStatusChanged` outbox row with the same values (section 7.3), whose `tracking_code` is set when the new status is `confirmed` or `shipped`.

| Trigger | Allowed when status is | Result | Also in the same transaction |
|---------|------------------------|--------|------------------------------|
| `StockReserved` | `pending`, `reserved`, `paid` | Set flag `stock_reserved`; then new status by the flag rule below | |
| `PaymentCaptured` | `pending`, `reserved`, `paid` | Set flag `payment_captured`; new status by the flag rule | |
| `ShipmentCreated` | `pending`, `reserved`, `paid` | Set flag `shipment_created`, store `tracking_code`; new status by the flag rule | When the new status is `confirmed`: also an `OrderConfirmed` outbox row |
| `StockRejected` | `pending`, `reserved`, `paid` | `cancelling`, reason `out_of_stock` | `OrderCancelled` outbox row with the reason |
| `PaymentFailed` | `pending`, `reserved`, `paid` | `cancelling`, reason `payment_declined` | `OrderCancelled` outbox row |
| `ShipmentFailed` | `pending`, `reserved`, `paid` | `cancelling`, reason `shipment_failed` | `OrderCancelled` outbox row |
| Deadline passed (`saga_deadline_at` <= now) | `pending`, `reserved`, `paid` | `cancelling`, reason `timeout` | `OrderCancelled` outbox row |
| Cancel request (route 4) | `pending`, `reserved`, `paid` | `cancelling`, reason `customer_cancelled` or `support_cancelled` | `OrderCancelled` outbox row |
| `StockReleased` | any | Set flag `stock_released`; when status is `cancelling` and all three flags `stock_released`, `refund_done`, `shipment_cancelled` are true: `cancelled` | |
| `RefundCompleted` | any | Set flag `refund_done`; same completion rule | |
| `ShipmentCancelled` | any | Set flag `shipment_cancelled`; same completion rule | |
| `ShipmentDispatched` | `confirmed` | `shipped` | |

The **flag rule** (it makes the order independent of the arrival order of events): after setting a flag, the new status is `confirmed` if `stock_reserved`, `payment_captured` and `shipment_created` are all true; else `paid` if `stock_reserved` and `payment_captured` are true; else `reserved` if `stock_reserved` is true; else `pending`. The status is changed (with the transaction contents above) only if it differs from the current one. An event whose "allowed when" column does not match the current status changes no status and writes no event; the three forward events (`StockReserved`, `PaymentCaptured`, `ShipmentCreated`) and the three answers (`StockReleased`, `RefundCompleted`, `ShipmentCancelled`) still set their flag (and `ShipmentCreated` still stores `tracking_code`) in every status.

Forbidden, and how they are enforced: nothing leaves `cancelled` or `shipped`; nothing returns to `pending`; `cancelling` never goes to a forward status (the table has no such row); `confirmed` and `shipped` cannot be cancelled (`409 order-not-cancellable`, D13). An event about an order that does not exist is acknowledged and logged `WARN` `unknown_order`.

Orders processes `OrderCancelled`-triggered answers exactly like any other event (section 7.4 consumer rules).

#### 7.6.2 Inventory

Reservation statuses: `held` (stock is reserved for the order), `rejected` (could not be reserved; nothing held), `released` (was held and given back, or a tombstone). Transitions: none to `held` except at creation; `held` to `released` on `OrderCancelled`; `rejected` stays `rejected`.

`OrderPlaced` handler:

1. If a `reservation` row for the order exists (even a tombstone), do nothing (log `ignored_late`).
2. Set a savepoint. Sort the lines by `sku` ascending (always, to avoid deadlocks). For each line run one update: `reserved = reserved + quantity` where `sku` matches and `on_hand - reserved >= quantity`. If the update changed no row (stock too low, or the SKU has no row) the line is unavailable.
3. If every line was reserved: insert `reservation` (`held`) and its lines, and the outbox row `StockReserved` (`lines`, `total_cents` and `currency` copied from `OrderPlaced`).
4. Otherwise roll back to the savepoint; for each unavailable line read `available = on_hand - reserved` (0 when the SKU has no row); insert `reservation` (`rejected`, `cancel_answered` false) and the outbox row `StockRejected` (`unavailable` lists those lines with `requested` and `available`).

`OrderCancelled` handler (always answers once; `cancel_answered` says whether it already did):

| Reservation row | Action |
|-----------------|--------|
| Does not exist | Insert a tombstone (`released`, `cancel_answered` true, no lines); outbox `StockReleased` with empty `released_lines` |
| `held`, `cancel_answered` false | For each line subtract `quantity` from `stock_item.reserved`; set `released`, `cancel_answered` true; outbox `StockReleased` listing the lines |
| `rejected` or `released`, `cancel_answered` false | Set `cancel_answered` true; outbox `StockReleased` with empty `released_lines` |
| `cancel_answered` true | Nothing |

Worked example: SKU `TENT-2P-LIMITED` has `on_hand` 50 and `reserved` 49. An order for 1 tent updates one row (50 - 49 = 1 >= 1): reserved becomes 50. The next order for 1 tent finds 50 - 50 = 0 < 1: it is `rejected` with `unavailable` `[{"sku":"TENT-2P-LIMITED","requested":1,"available":0}]`. An order for 2 tents when `reserved` is 49 is rejected with `available` 1.

#### 7.6.3 Payments

Payment statuses and transitions: `pending` becomes `captured` (provider approved), `declined` (provider declined), or `voided` (cancelled before any provider call); `captured` becomes `refunded` (refund completed). No other transitions. A tombstone is a `voided` row without amount.

`StockReserved` handler: if a `payment` row for the order exists, do nothing; else insert it (`id` UUIDv7, `status` `pending`, `amount_cents`, `currency`, `lines` from the event, `correlation_id` from the event envelope, `traceparent` of the consumer span).

Charge worker, for each payment with status `pending` and `next_attempt_at <= now()` (at most 8 calls in flight):

1. If the breaker `payment-provider` is open: insert a `provider_call` row (kind `charge`, `attempt` = current `attempts`, outcome `circuit_open`, `duration_ms` 0), set `next_attempt_at` = the moment the breaker may half-open + a random 0 to 1,000 ms (while the breaker is half-open and its single probe call is in flight, every other call counts as open and uses now + 1,000 ms + the same random part), and stop. `attempts` is not changed.
2. Otherwise, in one transaction: lock the row, check it is still `pending`, set `attempts` + 1 and `next_attempt_at` = now + 30 s (this is the lease), insert the `provider_call` row (outcome empty); commit.
3. Call `PUT {PROVIDER_URL}/charges/{payment_id}` (section 7.10) with a service token, body `{"order_id", "amount_cents", "currency"}`, timeout 3 s.
4. Finish in one transaction (lock the row first, finish the `provider_call` row with outcome, `duration_ms`, `http_status`):

| Provider result | Action |
|-----------------|--------|
| `200` with `status` `approved`, `cancel_requested` false | `captured`, store `provider_charge_id`; outbox `PaymentCaptured` |
| `200` approved, `cancel_requested` true | `captured`; insert a `refund` row (`amount_cents` of the payment, `pending`); no `PaymentCaptured` |
| `200` with `status` `declined`, `cancel_requested` false | `declined`, store `decline_code`; outbox `PaymentFailed` (`card_declined`) |
| `200` declined, `cancel_requested` true | `declined`; `cancel_answered` true; outbox `RefundCompleted` with 0 |
| Timeout, connection error, `5xx`, `429` | Outcome `timeout` or `error`; `next_attempt_at` = now + `full_jitter(attempts)` (base 500 ms, cap 8,000 ms); stays `pending` |
| `401` | Fetch a new service token once and repeat the call within the same attempt; if it fails again treat as `error` |
| Another `4xx` | Treat as declined with `decline_code` `provider_rejected` (same two rows as the declined cases) |

`OrderCancelled` handler:

| Payment row | Action |
|-------------|--------|
| Does not exist | Insert a tombstone (`voided`, `cancel_answered` true, no amount); outbox `RefundCompleted` with 0 |
| `cancel_answered` true | Nothing |
| `pending` with `attempts` 0 (no call has started) | `voided`, `cancel_answered` true; outbox `RefundCompleted` with 0 |
| `pending` with `attempts` above 0 | Set `cancel_requested` true (the charge worker finishes it as in the table above) |
| `captured` | Insert a `refund` row (`pending`, amount of the payment) |
| `declined` or `voided`, `cancel_answered` false | `cancel_answered` true; outbox `RefundCompleted` with 0 |

Refund worker, for each `refund` with status `pending` and `next_attempt_at <= now()`: lease as in step 2 (`next_attempt_at` = now + 30 s, `attempts` + 1, a `provider_call` row of kind `refund`); call `POST {PROVIDER_URL}/charges/{payment_id}/refund` with body `{"amount_cents"}`; on `200`: `refund.status` `completed`, `completed_at`, `payment.status` `refunded`, `payment.cancel_answered` true, outbox `RefundCompleted` with `refunded_cents` = the amount; on failure schedule the retry like a charge. The breaker and backoff are the same.

Worked example (refund): order total 3,500 cents was captured; the customer cancels while the order is `paid`; Payments inserts a refund of 3,500; the provider answers; `RefundCompleted` carries `refunded_cents` 3500.

#### 7.6.4 Fulfilment

Shipment statuses and transitions: `pending` to `booked` (courier booked), `failed` (courier rejected), or `cancelled` (cancelled before any call); `booked` to `cancelled` (order cancelled before confirmation) or `shipped` (operator action on a confirmed shipment). Nothing leaves `failed`, `cancelled` or `shipped`.

`PaymentCaptured` handler: if a `shipment` row exists do nothing; else insert it (`id` UUIDv7, `pending`, lines from the event, `correlation_id` from the envelope, `traceparent`).

`OrderConfirmed` handler: if the row exists and `confirmed_at` is empty, set it to now; if the row does not exist log `WARN` `unknown_shipment` and acknowledge.

Booking worker (same loop, lease, breaker `courier`, backoff and 8-call limit as the charge worker), for each shipment that is `pending` and due, or `booked` with `cancel_requested` and due:

1. A `pending` shipment: lease transaction as in payments step 2; call `PUT {PROVIDER_URL}/shipments/{shipment_id}` with body `{"order_id", "lines": [{"sku", "quantity"}]}`.

| Courier result | Action |
|----------------|--------|
| `200` with `tracking_code`, `cancel_requested` false | `booked`, store `tracking_code`; outbox `ShipmentCreated` |
| `200`, `cancel_requested` true | `booked`, store `tracking_code`; set `next_attempt_at` = now so the cancel call below runs; no `ShipmentCreated` |
| `422` (permanent rejection) with `code` | `failed`, store `failure_code`; if `cancel_requested`: `cancel_answered` true and outbox `ShipmentCancelled` with `courier_cancelled` false; else outbox `ShipmentFailed` (`courier_rejected`) |
| Timeout, connection error, `5xx`, `429`, `401` | As in Payments (retry with backoff; one token refresh for `401`) |
| Another `4xx` | As `422` with `failure_code` `provider_rejected` |

2. A `booked` shipment with `cancel_requested`: call `DELETE {PROVIDER_URL}/shipments/{shipment_id}` (expected `204`; retry on failure like a booking); then `cancelled`, `cancel_answered` true, outbox `ShipmentCancelled` with `courier_cancelled` true.

`OrderCancelled` handler:

| Shipment row | Action |
|--------------|--------|
| Does not exist | Tombstone (`cancelled`, `cancel_answered` true); outbox `ShipmentCancelled` with false |
| `cancel_answered` true | Nothing |
| `pending` with `attempts` 0 | `cancelled`, `cancel_answered` true; outbox `ShipmentCancelled` with false |
| `pending` with `attempts` above 0 | `cancel_requested` true (the booking worker finishes it) |
| `booked` | `cancel_requested` true, `next_attempt_at` = now |
| `failed` | `cancel_answered` true; outbox `ShipmentCancelled` with false |
| `shipped` | Log `ERROR` `cancel_after_shipped`; no change (cannot happen: Orders sends `OrderConfirmed` only while the order is not cancelling, and refuses cancellation afterwards) |

#### 7.6.5 Amounts, deadlines and validation

- Line total = `quantity` x `unit_price_cents`. `subtotal_cents` = sum of line totals. `shipping_cents` = 500 when the subtotal is below 10,000, else 0. `total_cents` = subtotal + shipping. No tax, no discount, no rounding.
- Example 1: 2 x `BOOT-TRAIL-42` (12,900) and 1 x `SOCK-WOOL-L` (1,500): line totals 25,800 and 1,500; subtotal 27,300; shipping 0; total 27,300.
- Example 2: 2 x `SOCK-WOOL-L`: subtotal 3,000; shipping 500; total 3,500.
- Example 3: 1 x `SOCK-DECLINE-TEST` (1,113): subtotal 1,113; shipping 500; total 1,613, which the payment fake declines (section 7.10).
- Deadline: `saga_deadline_at` = `created_at` + 120 seconds (`SAGA_DEADLINE_SECONDS`).
- Prices come only from `price_list`; the body can never set them.
- All input is validated at the edge of each service (gateway for size and rate, Orders for body rules, consumers for message schemas); a rule breach never reaches the database.

### 7.7 Read model (Order view)

**Diagram 7: Read model.** Open [diagrams/07-read-model.drawio](diagrams/07-read-model.drawio). How to read it: arrows from left to right follow an event from the Orders outbox through the exchange into the stream; the arrow labelled "consumes" points from the projection to the stream because the projection pulls from it; the arrows from the projection to the four tables are its writes; the arrow from the gateway is the query path; the note box states the rebuild.

**`order_summary`**

| Column | Type | Null | Rule |
|--------|------|------|------|
| `order_id` | uuid | no | Primary key |
| `customer_id` | uuid | no | |
| `status` | text | no | One of the seven statuses |
| `order_version` | integer | no | Highest version applied |
| `lines` | jsonb | no | Array of `{sku, quantity, unit_price_cents, line_total_cents}` |
| `subtotal_cents`, `shipping_cents`, `total_cents` | integer | no | |
| `currency` | char(3) | no | |
| `note` | text | yes | |
| `tracking_code` | text | yes | |
| `cancel_reason` | text | yes | |
| `created_at`, `updated_at` | timestamptz | no | `created_at` = `occurred_at` of `OrderPlaced`; `updated_at` = `occurred_at` of the last applied status event |

| Index | Columns | Serves |
|-------|---------|--------|
| `ix_summary_customer` | `(customer_id, created_at desc, order_id desc)` | Route 3 for a customer |
| `ix_summary_status` | `(status, created_at desc, order_id desc)` | Route 3 with `status` |
| `ix_summary_created` | `(created_at desc, order_id desc)` | Route 3 for support without filters |

**`order_timeline_entry`**: `id` bigint generated always as identity, primary key; `order_id` uuid not null, foreign key to `order_summary(order_id)` on delete cascade; `order_version` integer not null; `at` timestamptz not null; `from_status` text null; `to_status` text not null; `service` text not null; `event_id` uuid not null; `reason` text null; unique `(order_id, order_version)` (serves the timeline read, ordered by version).

**`projection_checkpoint`**: `consumer` text primary key; `stream_offset` bigint not null; `updated_at` timestamptz not null default `now()`.

Projection rules (run inside the stream consumer transaction of section 7.4):

- `OrderPlaced` (v1 or v2): insert the `order_summary` row (`status` `pending`, `order_version` 1, `lines` with each `line_total_cents` computed, amounts and `customer_id` from `data`, `note` from `data.note` or null, `created_at` and `updated_at` = `occurred_at`) and timeline entry version 1 (`from_status` null, `to_status` `pending`, `service` `orders`, `event_id` = the envelope's `event_id`, `at` = `occurred_at`), both with `ON CONFLICT DO NOTHING`.
- `OrderStatusChanged`: if no `order_summary` row exists, fail the message (the retry rules of section 7.4 apply). Otherwise, if `data.order_version` is greater than the stored one: set `status`, `order_version`, `updated_at` = `occurred_at`, `tracking_code` when `data.tracking_code` is not null, `cancel_reason` = `data.reason` when `to_status` is `cancelling` or `cancelled`. In every case insert the timeline entry (`at` = `occurred_at`, `service` = `data.caused_by_service`, `event_id` = `data.caused_by_event_id`, `from_status`, `to_status`, `reason`) with `ON CONFLICT (order_id, order_version) DO NOTHING`. Older or repeated versions therefore change nothing.
- Observe the histogram `projection.lag` (seconds) with now minus `occurred_at` for every message applied or ignored.
- Query rules: route 2 reads the summary and its timeline ordered by `order_version`; a `customer` caller must match `customer_id` (else `404`); route 3 follows section 7.1. The service never calls another service.
- Rebuild: section 10.4.

### 7.8 Resilience policy

`full_jitter(n, base, cap)` = a random integer in `[0, min(cap, base x 2^(n-1))]` milliseconds, for attempt number `n` starting at 1 (a number drawn uniformly, a new draw for every wait).

| Caller to callee | Timeout per attempt | Retries | Circuit breaker |
|------------------|---------------------|---------|-----------------|
| Gateway to Orders or Fulfilment, `POST` routes | 5 s | None (the client retries with its `Idempotency-Key`) | Dependency `orders-upstream` or `fulfilment-upstream`: opens after 10 consecutive failures (connection error, timeout, `5xx`); open for 10 s; then one probe request |
| Gateway to Orders, Order view or Fulfilment, `GET` routes | 2 s | 1 retry after `full_jitter(1, 200, 200)` ms, only on connection error, timeout, `502`, `503`, `504` | Dependencies `orders-upstream`, `order-view-upstream`, `fulfilment-upstream` (same rule as above; one breaker per upstream shared by its routes) |
| Gateway, Orders, Fulfilment, Order view and the fakes to Keycloak (`AUTH_JWKS_URL`) | 3 s | At start-up: 3 attempts with `full_jitter(n, 500, 8000)`, the service is not ready until the keys load. Later: refresh every 10 minutes, and once when a token has an unknown `kid` (at most one such refresh per 30 s); on refresh failure keep the old keys | None |
| Payments to the payment fake (`PUT` charge, `POST` refund) | 3 s | Unbounded by count, scheduled by the worker: `full_jitter(attempts, 500, 8000)`; allowed because the calls are idempotent | Dependency `payment-provider`: opens after 5 consecutive failures; open for 15 s; then exactly one probe call; success closes, failure reopens for 15 s |
| Fulfilment to the courier fake (`PUT`, `DELETE`) | 15 s (the courier may take 10 s, AT-09 and AT-10) | As Payments | Dependency `courier`, same thresholds |
| Payments and Fulfilment to the Keycloak token endpoint | 3 s | 2 retries with `full_jitter(n, 500, 8000)` | None; a failure counts as one failed provider call |
| Any service to PostgreSQL | Connect 3 s; `statement_timeout` 5,000 ms set on every connection and a client-side command timeout of 6,000 ms on every call (a frozen database never answers, so the server cannot enforce it); pool of at most 10 connections; acquiring a connection waits at most 3 s | None inside a request (a database failure answers `503 service-unavailable`); consumers use the retry of section 7.4 | None |
| Any service to RabbitMQ | Connect 5 s; publisher confirm 5 s | Reconnect for ever with `full_jitter(n, 1000, 10000)` | None |

Rules: only idempotent calls are retried (`GET`, `PUT` of a resource id, `DELETE`, JWKS fetch); no two layers retry the same call (the gateway retries a `GET` once, the services behind it never retry on behalf of a request); a call that cannot succeed because its breaker is open fails at once and the failure is not counted again against the breaker. While a breaker is half-open its one probe call is the only call allowed; every other call fails at once as if the breaker were open. Bulkheads: each dependency has its own breaker and the workers allow at most 8 concurrent provider calls, so one slow dependency cannot use all of a service's threads. Backpressure: consumers prefetch 20 and run at most 4 handlers; Orders refuses new orders at 5,000 unpublished outbox rows; the publisher sends at most 100 rows per batch. Each breaker state change logs `INFO` `breaker_state` with `dependency`, `from` and `to`, and the gauge `resilience.breaker.state` shows 0 closed, 1 open, 2 half-open.

Service token cache: Payments and Fulfilment request a token with the client credentials grant (RFC 6749 section 4.4) from `TOKEN_URL` with `CLIENT_ID` and `CLIENT_SECRET`, keep it in memory, and reuse it until 30 seconds before its `exp`.

### 7.9 Observability

**Trace context.** W3C `traceparent` over HTTP headers and over the AMQP header `traceparent`. Every service samples 100 percent (`OTEL_TRACES_SAMPLER=always_on`). Span names and attributes:

| Span | Kind | Name | Created where | Attributes |
|------|------|------|---------------|------------|
| HTTP request | server | `<METHOD> <route template>`, for example `POST /orders` | Every HTTP service (the library's instrumentation) | Standard HTTP attributes |
| HTTP call out | client | the library's default | Gateway, Payments, Fulfilment | Standard HTTP attributes |
| Outbox publish | producer | `saltmarsh.events publish` | Each outbox publisher, once per row; its parent is the context stored in the row's `traceparent`, and the `traceparent` header of the message is the context of this span | `messaging.system` = `rabbitmq`, `messaging.destination.name` = `saltmarsh.events`, `messaging.rabbitmq.destination.routing_key`, `messaging.message.id` = event id, `messaging.operation.type` = `publish`, `order.id`, `event.type` |
| Consume | consumer | `<queue> process`, for example `inventory.events process` | Every consumer, one per delivery; its parent is the incoming `traceparent` header (same trace) | `messaging.system`, `messaging.destination.name` = the queue, `messaging.operation.type` = `process`, `messaging.message.id`, `order.id`, `event.type`; on Orders spans that change the status also `order.status.to` |
| Worker work | internal | `payments.charge`, `payments.refund`, `fulfilment.book`, `fulfilment.cancel` | The workers; parent is the `traceparent` stored in the payment or shipment row | `order.id` |
| Timer | internal | `orders.saga.deadline` | The deadline scan; a new root span per order handled | `order.id` |

Every row written to an outbox stores the `traceparent` of the span active when it was written. Spans for database calls are not required.

**Metrics** (OpenTelemetry names; the Prometheus names follow the rules of the Collector's Prometheus exporter: dots become underscores, a unit of seconds adds `_seconds`, counters add `_total`; confirm the exact names in the Prometheus graph page, where the expression box lists them)

| OTel name | Type | Unit | Attributes (the only allowed) | Emitted by | Prometheus name |
|-----------|------|------|-------------------------------|------------|-----------------|
| `http.server.request.duration` | histogram | s | `http.request.method`, `http.route`, `http.response.status_code` | every HTTP service | `http_server_request_duration_seconds_bucket` (rate and errors are derived from it) |
| `outbox.backlog` | gauge | `{message}` | none | the four services with an outbox | `outbox_backlog` |
| `outbox.publish.duration` | histogram | s | none | the same | `outbox_publish_duration_seconds_bucket` (row creation to broker confirm) |
| `consumer.messages` | counter | `{message}` | `queue`, `outcome` (`ok`, `duplicate`, `retry`, `dead_letter`, `ignored`) | every consumer | `consumer_messages_total` |
| `consumer.handler.duration` | histogram | s | `queue` | every consumer | `consumer_handler_duration_seconds_bucket` |
| `projection.lag` | histogram | s | none | Order view | `projection_lag_seconds_bucket` |
| `resilience.breaker.state` | gauge | none | `dependency` | gateway, Payments, Fulfilment | `resilience_breaker_state` |
| `orders.by_status` | gauge | `{order}` | `status` | Orders | `orders_by_status` |
| `provider.call.duration` | histogram | s | `dependency`, `outcome` | Payments, Fulfilment | `provider_call_duration_seconds_bucket` |

Queue depth and consumer lag come from RabbitMQ itself: `rabbitmq_queue_messages_ready{queue="..."}` and `rabbitmq_queue_messages_unacked{queue="..."}` (Prometheus job `rabbitmq`). Forbidden as metric attributes: `order_id`, `customer_id`, `event_id`, `payment_id`, `shipment_id`, `trace_id`, `sku` and any other unbounded or high-cardinality value; they belong in spans and logs.

**Logs.** One JSON object per line on standard output. Keys: `time` (RFC 3339 UTC with milliseconds and `Z`), `level` (`DEBUG`, `INFO`, `WARN` or `ERROR`; default level `INFO`), `msg` (a short snake_case name), `service` (the value of `OTEL_SERVICE_NAME`), and when available `trace_id`, `span_id`, `order_id`, `event_id`, `event_type`, `request_id`, `error`; the message `breaker_state` also has `dependency`, `from` and `to`. The required `msg` names are `order_accepted`, `status_changed`, `poison_message`, `unknown_order`, `ignored_late`, `breaker_state`. Never log a token, a password, the `Authorization` header or a whole request body.

### 7.10 The fakes

Both fakes are small HTTP servers in your stack, in memory, restarted clean by `docker compose restart <fake>`. Their API routes need a bearer token with audience `saltmarsh-fakes` and the realm role `fake-caller` (else `401`). `/control/*`, `/healthz` and `/readyz` need no token (the control port is bound to `127.0.0.1` on the host).

**Modes** (set through `PUT /control/mode`; apply to every API route of that fake except where noted):

| Mode | Parameter | Behaviour |
|------|-----------|-----------|
| `ok` | none | Process the request at once |
| `slow` | `delay_ms` 0 to 60,000 | Wait `delay_ms`, then process |
| `error` | `rate_percent` 0 to 100 | With that probability answer `500 {"error":"injected"}` and record nothing; otherwise process |
| `timeout` | `hang_ms` 0 to 60,000; `count` 1 or more (default 1) | Process and record, then wait `hang_ms` before sending the answer. Only the next `count` API requests are hung; afterwards the mode returns to `ok` by itself |
| `reject` | none (courier fake only, `PUT /shipments/{id}` only) | Answer `422 {"code":"address_unserviceable"}` and record nothing |

**Control routes** (both fakes): `GET /control/mode` returns `{"mode": "...", ...parameters}`; `PUT /control/mode` takes the same shape and answers `200` with it (`422` for an invalid mode); `GET /control/ledger` returns the ledger below; `GET /control/stats` returns `{"requests_total": <integer>}`, the number of API requests received since the last reset (counted on arrival, whatever the answer); `POST /control/reset` clears ledger and stats and sets mode `ok`, answering `200 {}`.

**Payment fake API**

| Route | Behaviour |
|-------|-----------|
| `PUT /charges/{payment_id}` | Body `{"order_id", "amount_cents" (integer above 0), "currency": "EUR"}`. If a charge for `payment_id` exists, return its stored answer. Otherwise decide: `declined` when `amount_cents % 100 == 13`, else `approved`; store it; answer `200 {"payment_id", "charge_id": "ch_" + 12 random lower-case hex characters, "status": "approved" or "declined", "decline_code": null or "card_declined", "amount_cents"}` |
| `GET /charges/{payment_id}` | The stored answer, else `404` |
| `POST /charges/{payment_id}/refund` | Body `{"amount_cents"}`. `404` when no charge; `409` when the charge was declined; `422` when `amount_cents` differs from the charge's amount; otherwise store one refund and answer `200 {"refund_id": "rf_" + 12 hex, "status": "refunded", "amount_cents"}`; a repeat returns the same answer |
| Ledger | `{"charges": [{"payment_id", "order_id", "amount_cents", "status", "refund_count"}], "refunds": [{"payment_id", "amount_cents"}]}` |

**Courier fake API**

| Route | Behaviour |
|-------|-----------|
| `PUT /shipments/{shipment_id}` | Body `{"order_id", "lines": [{"sku", "quantity"}]}`. If it exists (and is not deleted) return the stored answer; otherwise store it with `tracking_code` = `SMX-` + 8 random digits and answer `200 {"shipment_id", "tracking_code"}` |
| `GET /shipments/{shipment_id}` | The stored record, else `404` |
| `DELETE /shipments/{shipment_id}` | Mark it deleted if it exists; always answer `204` |
| Ledger | `{"shipments": [{"shipment_id", "order_id", "tracking_code", "deleted"}]}` |

### 7.11 Health, background jobs and configuration

**Health.** Every service answers `GET /healthz` with `200 {"status":"ok"}` as long as the process runs, and `GET /readyz` with `200 {"status":"ready"}` when all of these hold, else `503 {"status":"unavailable","failing":[...]}` where `failing` names the failed ones among `migrations`, `database`, `broker`, `keys`: the migrations have been applied; `select 1` on the database succeeds within 1 s; the broker connection and channel are open (services with a broker); the signing keys are loaded (gateway, Orders, Fulfilment, Order view, fakes). The container healthcheck calls `/readyz`. Services without a database or a broker (the gateway and the fakes) skip those checks; the fakes and the gateway are ready once their keys are loaded. Start-up order inside a service: read configuration, apply migrations, open the database pool, load keys, connect to the broker (retrying), start consumers and workers, start answering HTTP.

**Background jobs**

| Service | Job | Interval | What it does |
|---------|-----|----------|--------------|
| Orders, Inventory, Payments, Fulfilment | Outbox publisher | 200 ms | Section 7.4 publisher rules |
| Orders | Deadline scan | 5 s | Take up to 100 orders that match `ix_order_deadline` and are due; for each, in its own transaction lock the row `for update`, re-check status and deadline, then apply the deadline transition of section 7.6.1 |
| Orders | Gauges | at each metric export | `outbox.backlog` and `orders.by_status` from counting queries |
| Payments | Charge worker and refund worker | poll every 500 ms | Section 7.6.3 |
| Fulfilment | Booking worker | poll every 500 ms | Section 7.6.4 |
| Orders, Inventory, Payments, Fulfilment | Cleanup | every 5 minutes | Delete sent outbox rows older than 1 hour; delete inbox rows older than 7 days; Orders also deletes idempotency records older than 24 hours |
| Order view | Cleanup | every 5 minutes | Delete inbox rows older than 7 days |

**Configuration keys** (read from the environment; when a key is absent the default applies)

| Key | Default | Used by | Meaning |
|-----|---------|---------|---------|
| `OTEL_SERVICE_NAME` | none (required) | all | Service name in logs, traces, metrics |
| `LOG_LEVEL` | `info` | all | `debug`, `info`, `warn`, `error` |
| `TEST_HOOKS` | `false` | consumers | Enables the `x-test-fail` header |
| `HANDLER_DELAY_MS` | `0` | consumers | Artificial handler delay |
| `DB_HOST`, `DB_PORT`, `DB_NAME`, `DB_USER`, `DB_PASSWORD` | none (required) | services with a database | Connection to the service's own database |
| `BROKER_HOST`, `BROKER_PORT`, `BROKER_VHOST`, `BROKER_USER`, `BROKER_PASSWORD` | none (required) | services with a broker | Connection to RabbitMQ |
| `AUTH_ISSUER`, `AUTH_JWKS_URL`, `AUTH_AUDIENCE` | none (required) | gateway, Orders, Fulfilment, Order view, fakes | Token validation (section 8) |
| `AUTH_REQUIRED_ROLE` | none | fakes | Role every API caller must have |
| `EVENT_SCHEMA_DIR` | none (required) | consumers and producers | Folder of the event schema files |
| `SAGA_DEADLINE_SECONDS` | `120` | Orders | Section 7.6.5 |
| `ORDER_PLACED_VERSION` | `2` | Orders | 1 or 2 |
| `PROVIDER_URL`, `TOKEN_URL`, `CLIENT_ID`, `CLIENT_SECRET` | none (required) | Payments, Fulfilment | The fake and the identity of the service |
| `UPSTREAM_ORDERS`, `UPSTREAM_ORDER_VIEW`, `UPSTREAM_FULFILMENT`, `ORDER_READS_UPSTREAM` | none (required) | gateway | Base URLs and the read switch (`orders` or `order-view`) |

The numbers of sections 7.4, 7.7, 7.8 and the table above (poll intervals, batch size, prefetch, limits) are fixed values in your code, not settings.

## 8. Security and identity

**What is protected:** order data (the customer's id and what they bought), payment and refund integrity, the broker (anyone who can publish can forge business events), the internal APIs, and the secrets.

**Token validation** (the gateway, Orders, Fulfilment, Order view and the fakes; each does all of it)

| Check | Rule |
|-------|------|
| Algorithm | Only `RS256`; `none` and every HMAC algorithm are rejected |
| Signature | Verified with the key whose `kid` matches the token header, from `AUTH_JWKS_URL` (cache and refresh rules in section 7.8) |
| Issuer | `iss` equals `AUTH_ISSUER` exactly |
| Audience | `aud` contains `AUTH_AUDIENCE` (`saltmarsh-api` for user tokens, `saltmarsh-fakes` at the fakes) |
| Time | `exp` is in the future and `nbf` (when present) in the past, both with 30 seconds of clock skew allowed |
| Claims used | `sub` (the customer id), `realm_access.roles`; nothing else is trusted |

Any failure gives `401 unauthenticated` with no detail about the reason. Access tokens live 300 seconds; services never accept or use refresh tokens. A user's token is forwarded unchanged by the gateway; each service validates it again, so a service that is reached around the gateway still refuses anonymous callers.

**Roles and operations** (deny by default; `X` = allowed; "own" = only the caller's own orders)

| Operation | customer | support | warehouse | ops | service token (`fake-caller`) | no token |
|-----------|----------|---------|-----------|-----|-------------------------------|----------|
| `POST /orders` | X | | | | | |
| `GET /orders/{id}`, `GET /orders` | own | X | | | | |
| `POST /orders/{id}/cancel` | own | X | | | | |
| `GET /warehouse/ready`, `POST /warehouse/shipments/{id}/shipped` | | | X | | | |
| `GET /healthz`, `GET /readyz` | X | X | X | X | X | X |
| Fake API routes (`/charges`, `/shipments`) | | | | | X | |
| Fake `/control/*` | loopback only, no token | | | | | |
| RabbitMQ console | | | | login `admin` | | |
| Keycloak admin console | | | | login `KEYCLOAK_ADMIN` | | |
| Jaeger and Prometheus UIs | loopback only, no login | | | | | |

`ops` has no API route: Ola's powers are the broker and Keycloak admin logins and the telemetry UIs. `support` cannot read payment internals because no response contains them.

**Service identities**

- Payments uses client `payments-service` and Fulfilment uses `fulfilment-service` (client credentials grant). The access token carries `azp` = the client id, `aud` containing `saltmarsh-fakes` and the realm role `fake-caller`. It is not a user token and cannot call the public API (wrong audience).
- Each service has its own broker user (Setup, `definitions.json`): it may publish only to `saltmarsh.events` (Order view only to `saltmarsh.dlx`), consume only its own queue, and create nothing. The `topic_permissions` in `definitions.json` also limit which routing keys it may publish.
- Each service has its own database role that can connect to its own database only.

**Secrets:** `.env` holds every secret, is git-ignored, and is never copied into an image (`.dockerignore`); the repository holds only `.env.example` with disposable values. No secret appears in a log, a trace attribute, a metric label or an error body. `docker compose config` prints interpolated secrets, so do not paste its output. In production the same values would come from a secret manager and the password grant client `saltmarsh-smoke` would not exist.

**Input limits:** request body 8,192 bytes; 1 to 10 lines; quantity 1 to 20; note 200 characters; `limit` at most 100; cursor at most 200 characters; `Idempotency-Key` at most 64 characters; provider responses are read up to 16 KiB; messages are validated against their schema before any handler runs.

**Threats and controls** (every row has a proof; collect them in `docs/security.md` in week 12)

| Id | Threat (OWASP API Security Top 10 2023 item) | Control | Proof |
|----|-----------------------------------------------|---------|-------|
| T-01 | Reading or cancelling another customer's order (API1 Broken Object Level Authorization) | Ownership is checked in the query (`customer_id` equals `sub`); another customer's order is `404` | AT-20 (carl against chloe's order) |
| T-02 | Calling services without authentication, or with a weak token (API2 Broken Authentication) | Token validation table above, at the gateway and again in each service; services are not published | AT-01, AT-20 |
| T-03 | Setting prices or status, or leaking internal fields (API3 Broken Object Property Level Authorization) | Unknown request fields are `422`; prices come from `price_list`; response schemas have `additionalProperties: false` and hold no provider data | AT-20 (a request with `unit_price_cents`), AT-18 |
| T-04 | Floods, huge baskets, huge bodies, replays (API4 Unrestricted Resource Consumption) | Rate limit 50 per second (bucket 200) per subject; input limits; prefetch 20 and 4 handlers; `503 overloaded` at 5,000 unpublished rows | AT-02b, AT-17, AT-03c |
| T-05 | A customer calling warehouse routes, or the reverse (API5 Broken Function Level Authorization) | Role check per route in the gateway and in the service; deny by default | AT-20 |
| T-06 | Scripted ordering or cancelling to block stock (API6 Unrestricted Access to Sensitive Business Flows) | Rate limit per subject; every unconfirmed order is cancelled and its stock released after 120 seconds | AT-08 (deadline case 9 of `tools/matrix.py`), AT-02b |
| T-07 | Server-side request forgery through the provider calls (API7) | Provider and token URLs come only from the environment; no URL is read from a request or a message | Search your source for every outbound HTTP call (stack A `HttpClient`, stack B `http.NewRequest`, stack C `httpx`); each URL is built from a key of section 7.11 and no call takes a URL from a request or a message; `docs/security.md` lists the calls found |
| T-08 | Default credentials, published internal ports, debug routes (API8 Security Misconfiguration) | Only the eight loopback ports; the built-in `guest` account works only from loopback; read-only containers, no capabilities, non-root users; `TEST_HOOKS` is a laptop setting and is documented as off in production | AT-01, AT-N06 |
| T-09 | Forgotten routes and old versions (API9 Improper Inventory Management) | The gateway route table is the inventory; event versions are files in `contracts/events/` | AT-18 |
| T-10 | Trusting provider answers and message content (API10 Unsafe Consumption of APIs) | Messages are validated against schemas; provider answers are parsed strictly, read up to 16 KiB, and a malformed one counts as a failed call | AT-13 |
| T-11 | A compromised service forging another service's events | Broker topic permissions restrict each user's routing keys: orders `order.*`, inventory `stock.*`, payments `payment.*`, fulfilment `shipment.*` | AT-20 (`list_topic_permissions`) |
| T-12 | Duplicate or replayed messages | Inbox plus natural keys | AT-05a, AT-05b, drill D3 (section 10.6) |
| T-13 | A poison message blocking a queue | Reject at once, or dead-letter after the delivery limit of 10 requeues (section 7.4) | AT-13 |
| T-14 | Token theft | 300-second lifetime; tokens are never logged; the API is on loopback. Production would add TLS at the gateway and AMQPS on the broker (TLS between services is stretch goal 11) | AT-15 (no line of any service contains `Bearer` or `eyJ`) |
| T-15 | Personal data spreading through events, logs and traces | Events carry only the customer id; no names, e-mail or address exist in the system | Review of the 15 schema files: no property holds a name, e-mail or address |
| T-16 | Container breakout or tampering | Non-root users, read-only root file systems, no capabilities, `no-new-privileges`, pinned image versions (no `latest`) | AT-N06 |

## 9. Sprint plan

132 hours in 12 weeks (average 11; weeks 1 and 10 are the heaviest). Each week ends with a demo of its exit checks. Every week uses only what earlier weeks built. Test names refer to section 4.1; tool names to section 10.1. Where a week's exit differs from the full test, the difference is stated.

### Week 1: Walking skeleton (14 h)

- **Requirements:** R-01 and R-22 (first pass), R-20 (token validation in the shared code and the gateway).
- **Deliverables:**
  1. The whole Setup section done, including the stack files; ADR-1.
  2. Shared code (`kit`): configuration keys of section 7.11, JSON logging with the fields of section 7.9, `/healthz` and `/readyz` of section 7.11, the database pool and the migration runner of section 6.1, a reconnecting broker connection, token validation of section 8, the problem-details writer of section 7.2.
  3. All eight services exist as programs that start, answer the health routes and appear in `compose.yaml` as healthy; only the services listed next have more behaviour.
  4. Orders: migrations `001_init.sql` and `002_seed.sql` (section 6.2 and 6.7, without the outbox use), route 1 `POST /orders` and Orders' `GET /orders/{id}` (section 7.1) with these omissions: no `note`, no outbox row, a repeated `Idempotency-Key` may fail with `500` (fixed in week 2).
  5. Gateway: routes 1, 2, 7 and 8, token validation, `X-Request-Id`; routes 3 to 6 and the headers `X-Trace-Id`, rate limit, size limit come in later weeks.
  6. Tools: `token.py`, `db.py`, and `orders.py` with `place` and `get`.
  7. `.env` with `ORDER_READS_UPSTREAM=orders`.
- **Exit checks:** (1) `docker compose build` succeeds and `docker compose up -d --wait` exits 0; `docker compose ps --format "{{.Service}} {{.Health}}"` shows `healthy` for the eight services you built and for postgres, keycloak and rabbitmq. (2) `python tools/orders.py place --user chloe --sku SOCK-WOOL-L:2` prints `202` and an order id; `python tools/orders.py get --user chloe <id>` prints status `pending` and `total_cents` 3500. (3) `curl http://127.0.0.1:8090/orders/019a0000-0000-7000-8000-000000000000` (Windows PowerShell: `curl.exe`) prints a problem body with status 401. (4) AT-01. (5) `python tools/db.py orders "select status, total_cents from customer_order"` shows the row.
- **Depends on:** nothing.

### Week 2: Orders properly (9 h)

- **Requirements:** R-02, R-20 (routes 1 and 2), N-06 (first check).
- **Deliverables:** idempotent replay and key reuse (section 7.1 step 4); the error catalogue of section 7.2 for routes 1 and 2 including `404`, `405`, `413`, `415`, `422`, `429`; the rate limit (50 per second, bucket 200) and the 8,192-byte limit in the gateway; role checks per route in the gateway and in Orders; unit tests for the three amount examples of section 7.6.5, for every validation rule of route 1, and for idempotency; `tools/load.py`; a copy of `05-order-state.drawio` in `docs/diagrams/`.
- **Exit checks:** AT-02; AT-02b; AT-20 limited to routes 1 and 2 (no token, edited token, dev's token on `POST /orders`, carl against chloe's order); AT-N06; the unit tests pass (`dotnet test`, `go test ./...` or `python -m pytest`).
- **Depends on:** week 1.

### Week 3: Broker and outbox (11 h)

- **Requirements:** R-03, R-04.
- **Deliverables:** the schema file `OrderPlaced.v1.schema.json`; the outbox writer (Orders inserts `OrderPlaced` version 1 in the transaction of route 1; set `ORDER_PLACED_VERSION=1` in `.env`, version 2 does not exist until week 10); the outbox publisher of section 7.4 and the cleanup job of section 7.11 in shared code; the `503 overloaded` rule; `tools/inject.py publish`; ADR-2 and ADR-4.
- **Exit checks:** AT-03 and AT-04 with the Inventory clause replaced by "`docker compose exec rabbitmq rabbitmqctl -s list_queues -p saltmarsh name messages_ready` shows `inventory.events` with 100 (AT-03) or 200 (AT-04) ready messages" (Inventory does not consume yet); AT-03c.
- **Depends on:** weeks 1 and 2.

### Week 4: Inventory and the consumer kit (11 h)

- **Requirements:** R-06, R-13, R-05 (Inventory).
- **Deliverables:** the consumer code of section 7.4 in shared code (validation against schemas, inbox, failure table, backoff, prefetch 20, 4 handlers, `x-test-fail`, `HANDLER_DELAY_MS`); schema files `OrderCancelled`, `StockReserved`, `StockRejected`, `StockReleased` (version 1); Inventory migrations and both handlers of section 7.6.2; Inventory's outbox publisher; `tools/snapshot.py` for the Inventory part; ADR-5.
- **Exit checks:** AT-06 limited to the Inventory facts (50 `held`, 150 `rejected`, `stock_item.reserved` 50); AT-13 parts (a) and (b) with one change: "a normal order placed afterwards is `confirmed` within 10 seconds" becomes "a normal order placed afterwards gets a `reservation` row in Inventory within 10 seconds" (Orders does not consume yet); one `OrderPlaced` message published three times with `inject.py publish --queue inventory.events --repeat 3` leaves one `reservation` row and one `inbox_message` row.
- **Depends on:** week 3.

### Week 5: Payments and the payment fake (11 h)

- **Requirements:** R-07, R-16 (Payments side).
- **Deliverables:** the payment fake of section 7.10 with modes and control routes; `tools/fakes.py` for the payment fake; schema files `PaymentCaptured`, `PaymentFailed`, `RefundCompleted`; Payments migrations, handlers, charge worker, refund worker, token cache, breaker and backoff (sections 7.6.3 and 7.8), outbox publisher.
- **Exit checks:** AT-07 limited to Payments facts (payment status, `provider_call` rows, ledger, `PaymentCaptured` or `PaymentFailed` rows in Payments' outbox with `published_at` set), starting each order by publishing a `StockReserved` message with `inject.py`; the same with `inject.py publish` of `OrderCancelled` to `payments.events` on a captured order: the ledger shows one refund of the full amount and a `RefundCompleted` row exists; with fake mode `error --rate 100`, a `breaker_state` log line `to":"open"` appears within 10 seconds and in the 10 seconds after that line the fake's `requests_total` (from `fakes.py payment stats`) grows by at most 1.
- **Depends on:** week 4.

### Week 6: Fulfilment and the courier fake (10 h)

- **Requirements:** R-10 (booking, slow courier, warehouse routes).
- **Deliverables:** the courier fake; `tools/fakes.py` for it; schema files `ShipmentCreated`, `ShipmentFailed`, `ShipmentCancelled`, `ShipmentDispatched`, `OrderConfirmed`; Fulfilment migrations, handlers, booking worker, breaker (sections 7.6.4 and 7.8); gateway routes 5 and 6 with Fulfilment's two endpoints and the `warehouse` role check.
- **Exit checks:** AT-10 limited to: `POST /orders` p95 and Fulfilment facts (each published `PaymentCaptured` gives a `shipment` `booked` within 90 seconds, one booking per order in the courier ledger); `GET /warehouse/ready` as dev is empty until `OrderConfirmed` is published to `fulfilment.events` with `inject.py publish`, then lists the shipment; route 6 returns `200` twice and exactly one `ShipmentDispatched` row exists.
- **Depends on:** week 5.

### Week 7: The saga and the checker (12 h)

- **Requirements:** R-08, R-09, R-05 (all consumers), N-04 (the tool).
- **Deliverables:** Orders' consumer and every handler of section 7.6.1 (flag rule, `OrderConfirmed`, `OrderCancelled`, `OrderStatusChanged`, unknown orders), the deadline scan, route 4 in Orders and in the gateway, schema file `OrderStatusChanged`; `tools/check_consistency.py` (checks C1 to C8 and C9 with `--skip-view`), `tools/matrix.py`, `tools/snapshot.py` complete, `tools/inject.py replay-order` and `reorder-probe`; ADR-3.
- **Exit checks:** AT-05a, AT-05b, AT-06 (complete), AT-07 (complete), AT-08 (all nine cases), AT-09; `check_consistency.py --all --skip-view` exits 0 after each. Mid-sprint review with the rubric (rows built so far).
- **Depends on:** weeks 4, 5 and 6.

### Week 8: The read model (10 h)

- **Requirements:** R-11, R-23.
- **Deliverables:** Order view: migrations, stream consumer, projection and routes 2 and 3 (sections 7.4 and 7.7); gateway routes 2 and 3 pointing to Order view (`ORDER_READS_UPSTREAM=order-view` in `.env`); `tools/read_bench.py`; the rebuild procedure of section 10.4 as the first page of `docs/runbook.md`; the checker's C9 turned on by default; ADR-7.
- **Exit checks:** AT-11, AT-23; `check_consistency.py --all` exits 0.
- **Depends on:** week 7.

### Week 9: Observability (11 h)

- **Requirements:** R-12, R-14, R-15.
- **Deliverables:** traces, metrics and logs as in section 7.9 in every service (context propagation over HTTP, the outbox, the consumers and the workers); the gateway header `X-Trace-Id`; `docs/queries.md` with one saved Prometheus query for each of these seven questions, each labelled with its question: the gateway error ratio over 5 minutes; the gateway p95 latency; the outbox backlog per service; the ready and unacknowledged messages per queue; the consumer outcomes (retry and dead_letter) per queue; the projection lag p95; the breaker state per dependency; ADR-10.
- **Exit checks:** AT-14, AT-15, AT-12.
- **Depends on:** week 8.

### Week 10: Resilience and contracts (13 h)

- **Requirements:** R-16 (complete), R-17, R-18, R-19, R-13 (all consumers).
- **Deliverables:** the gateway timeouts, retry and breakers, the JWKS refresh rules and the database command timeout of section 7.8; the version 2 of `OrderPlaced` with the optional `note` (route 1 accepts `note`; set `ORDER_PLACED_VERSION=2` in `.env`); all 15 schema files; the 19 consumer expectation files; `contracts/baseline/` and `contracts/samples/` with the producer tests; `contracts/openapi.yaml`; `tools/contract_check.py` and `tools/http_contract_test.py`; ADR-6 and ADR-8.
- **Exit checks:** AT-16, AT-17, AT-18, AT-19, and AT-13 part (a) once for each of the five consumer queues (for `order-view.events` the dead letter in `order-view.events.dlq` carries the header `x-dead-letter-reason` `rejected` instead of `x-death`, section 7.4). Gateway checks (each answer arrives within 7 seconds, the problem slug is in the body, and the calls work again within 60 seconds after the container is started or unpaused): (1) `docker compose stop orders order-view`: `GET /orders/<id>` (retried once) and `POST /orders` both answer `502 upstream-unavailable`; `docker compose start orders order-view`. (2) `docker compose pause orders`: `POST /orders` answers `504 upstream-timeout`; `docker compose unpause orders`. (3) `docker compose stop postgres`: `POST /orders` answers `503 service-unavailable` with `Retry-After: 5`; `docker compose start postgres`. Mid-sprint review with the rubric.
- **Depends on:** weeks 8 and 9.

### Week 11: Chaos drills and load (11 h)

- **Requirements:** R-21, N-01, N-02, N-03, N-04.
- **Deliverables:** `tools/drill.py` with drills D1 to D6 (section 10.6) and `inject.py replay-outbox`; `docs/drills.md` with one row per drill (hypothesis, command, expected, observed, defect found and fix); the fixes for the defects the drills find.
- **Exit checks:** AT-21, AT-N01, AT-N02, AT-N03, AT-N04.
- **Depends on:** week 10.

### Week 12: Hardening and demo (9 h)

- **Requirements:** R-20 (complete), R-01, R-22, N-05, N-06 (final).
- **Deliverables:** `docs/security.md` (the table of threats T-01 to T-16 with the proof of each), the broker topic permissions of `definitions.json` verified by one forged publish (T-11: a connection as user `orders` that publishes with the routing key `payment.captured` is refused with `ACCESS_REFUSED`; write this check with the AMQP client library of your stack), `README.md`, the as-built notes, the runbook (all four procedures of section 10.4, with `inject.py dlq-list` and `inject.py dlq-replay`), ADR-9, `docs/diagrams/` corrected to what you built, the smoke script and the demo script of section 10.5.
- **Exit checks:** AT-01, AT-20 (complete), AT-22, AT-N05, AT-N06; the demo of section 10.5: steps 1 to 3 within 15 minutes from a clean clone including the image build, the whole demo within 20 minutes.
- **Depends on:** week 11.

Hours: 14 + 9 + 11 + 11 + 11 + 10 + 12 + 10 + 11 + 13 + 11 + 9 = 132.

## 10. Verification

Docker is temporary: every command sequence starts from `docker compose down -v --remove-orphans` when it says "fresh" and ends with the same command.

### 10.1 Tools you write (Python 3.14, packages of `tools/requirements.txt`)

Run them with the tools environment active, from `p07-saltmarsh`. Each reads host ports and passwords from `.env`. A tool exits 0 on success and 1 on failure, with the reason on standard error.

| Tool | Command line | Output |
|------|--------------|--------|
| `token.py` | `python tools/token.py <user>`; `python tools/token.py --service <client id>` | Only the access token on standard output. A user token uses the password grant of client `saltmarsh-smoke` with `DEMO_USER_PASSWORD`; `--service` uses the client credentials grant with that client's secret from `.env`. Token URL `http://localhost:<KEYCLOAK_PORT>/realms/saltmarsh/protocol/openid-connect/token` |
| `db.py` | `python tools/db.py <database> "<sql>"` | Connects to `127.0.0.1:<POSTGRES_PORT>` as `POSTGRES_USER` to `orders`, `inventory`, `payments`, `fulfilment` or `orderview`; prints a header line, then one tab-separated line per row; prints `OK <n> rows` after a statement without rows |
| `orders.py` | `place --user U --sku SKU:QTY [--sku ...] [--key K] [--note T] [--body-file F] [--content-type T]`; `get --user U <id>`; `cancel --user U <id>`; `wait --user U <id> --status final\|<status> --timeout S` | `place` builds the JSON body from the `--sku` and `--note` options, or sends the bytes of `--body-file` instead (any content); `--content-type` defaults to `application/json`; `place` prints `202 <order_id>` (or the status and problem slug on failure, for example `413 payload-too-large`); `get` prints the JSON; `cancel` prints the status and body; `wait` prints the final status or exits 1 on timeout |
| `load.py` | `--rate R --duration S`, or `--count N --rate R`, or `--burst N --parallel P`; options `--users a,b` (default `chloe,carl`, alternating by request number), `--sku SKU:QTY` (repeatable; default: 1 to 3 distinct SKUs of the first five of section 6.7, quantity 1 to 3), `--seed S` (default 7), `--wait-final S` | Requests are evenly spaced (request `n` leaves at start + `n / R` seconds, whatever happened to earlier ones); idempotency key `load-<seed>-<n>`; on `429` it waits `Retry-After` and counts `throttled`; it logs in again when its token has under 60 seconds left. Writes `load-results.jsonl` (`n`, `user`, `order_id`, `status_code`, `latency_ms`, `sent_at`) and prints `{"sent","accepted","errors","throttled","p50_ms","p95_ms","p99_ms","status_counts"}`; with `--wait-final` also `{"final": {"confirmed": n, "cancelled": n, "shipped": n, "not_final": n}}`. Exit 1 when `errors` is above 0 |
| `fakes.py` | `python tools/fakes.py payment\|courier mode ok`; `mode slow --delay-ms N`; `mode error --rate P`; `mode timeout --hang-ms N [--count C]`; `mode reject` (courier only); `ledger`; `stats`; `reset` | Calls the control routes of section 7.10 on `127.0.0.1:<PAYMENT_FAKE_PORT or COURIER_FAKE_PORT>` and prints the JSON answer |
| `inject.py` | `publish (--queue Q \| --routing-key K) (--body-file F \| --body-text T) [--header name=value ...] [--repeat N]`; `replay-order <order_id> [--times N] [--shuffle] [--seed S] [--new-ids] [--only <EventType>]`; `replay-outbox --last N`; `reorder-probe --order-id S`; `dlq-list`; `dlq-replay --queue <dlq> [--count N]` | Uses the RabbitMQ HTTP API on `127.0.0.1:<RABBITMQ_MANAGEMENT_PORT>` as `admin` (`POST /api/exchanges/saltmarsh/<exchange>/publish`; `--queue` publishes to the default exchange `amq.default` with the queue name as routing key; properties `delivery_mode` 2 and `content_type` `application/json`, and `message_id` and `type` from the body). `replay-order` takes the order's events from the four outbox tables, in `seq` order, publishes them to `saltmarsh.events` with their routing keys; `--new-ids` gives each copy a new UUIDv7 as `event_id` and `message_id`; `replay-outbox` re-publishes the newest N rows of the four outbox tables (N/4 per table); `dlq-list` prints each dead-letter queue and its message count; `dlq-replay` moves messages out of a dead-letter queue (HTTP API `get` with `ackmode` `ack_requeue_false`) and publishes each to the default exchange with the source queue's name as routing key, keeping its headers. Exit 1 when a publish is not routed |
| `snapshot.py` | `python tools/snapshot.py <order_id>` | Canonical JSON (sorted keys, 2-space indent, no timestamps, no ids except the order id) of: the Orders row (status, `order_version`, amounts, the six flags, `cancel_reason`, `tracking_code`), its lines and its history (`order_version`, `from_status`, `to_status`, `reason`, `caused_by_service`); the Inventory reservation and lines; the Payments row (status, amount) and refund; the Fulfilment shipment (status, whether `confirmed_at` is set, `tracking_code`); the Order view summary (status, `order_version`, `total_cents`) and the number of timeline entries, or `null` for the whole Order view part while the table `order_summary` does not exist or has no row for the order (so that it works before week 8); and the number of outbox rows per service and event type for the order |
| `check_consistency.py` | `python tools/check_consistency.py [--all \| --order <id>] [--wait S] [--skip-view]` | Default `--all --wait 60`. Prints one line per check, `C1 PASS` or `C1 FAIL <ids>`, and exits 1 if any fails. Checks that depend on orders being final are repeated every 2 seconds until `--wait` seconds have passed. C1: every order is `confirmed`, `shipped` or `cancelled`. C2: every `stock_item` has `0 <= reserved <= on_hand` and `reserved` equals the sum of the lines of `held` reservations for that SKU. C3: at most one `payment` per order, and the payment fake's ledger has at most one charge per payment id. C4: a `cancelled` order's payment is `declined`, `voided` or `refunded` (never `captured`), and the ledger shows at most one refund per charge and a refund for every approved charge of a cancelled order (a declined charge needs none); a `confirmed` or `shipped` order's payment is `captured`. C5: a `cancelled` order's reservation is `released` or `rejected`; a `confirmed` or `shipped` order's reservation is `held`. C6: at most one shipment per order; a `confirmed` or `shipped` order's shipment is `booked` or `shipped` and its ledger entry is not deleted; a `cancelled` order's shipment is not `booked` and its ledger entry, if any, is deleted. C7: no `payment`, `reservation` or `shipment` row refers to an order that does not exist in Orders. C8: no unpublished outbox row in any database and every dead-letter queue is empty. C9 (unless `--skip-view`): every order has a summary in Order view with the same `status` and `order_version` and with as many timeline entries as `order_status_history` rows |
| `matrix.py` | `python tools/matrix.py <1..9>` | Runs the failure-matrix case of section 10.2 on the running stack (it resets the fakes first), prints the observed final state and `PASS` or `FAIL` |
| `drill.py` | `python tools/drill.py <D1..D6>` | Runs the drill of section 10.6 and prints hypothesis, expected, observed and `PASS` or `FAIL`, then a Markdown table row for `docs/drills.md` |
| `read_bench.py` | `python tools/read_bench.py` | As AT-11: prints the p50 and p95 of the two request kinds in milliseconds |
| `contract_check.py` | section 7.5 | One line per violation; `--accept` updates the baseline |
| `http_contract_test.py` | `python tools/http_contract_test.py` | Runs a fixed scenario against the gateway (create an order, read it, list, cancel a second one, ready queue, dispatch, plus the 401, 403, 404, 413 and 422 cases) and validates every response, including its headers `X-Request-Id` and `X-Trace-Id`, against `contracts/openapi.yaml`; exit 1 on the first mismatch it cannot explain |
| `smoke.py` | `python tools/smoke.py` | The smoke checklist of section 10.5 in one command; always cleans up |

### 10.2 Failure matrix for R-08 (AT-08)

Run each case on a fresh stack with `python tools/matrix.py <n>` (n = 1 to 9); the steps are what the script does. "Fault ends" is the moment the fault is removed. Each case must reach its final state within 60 seconds after the fault ends and then pass `check_consistency.py --all`.

| Case | Steps | Expected final state |
|------|-------|----------------------|
| 1 Out of stock | `python tools/db.py inventory "update stock_item set on_hand = 0, reserved = 0 where sku = 'TENT-2P-LIMITED'"`; chloe orders 1 x `TENT-2P-LIMITED` | `cancelled`, `cancel_reason` `out_of_stock`; reservation `rejected`; payment `voided` (tombstone); the payment ledger has no charge |
| 2 Payment declined | chloe orders 1 x `SOCK-DECLINE-TEST` | `cancelled`, `payment_declined`; reservation `released`; payment `declined`; ledger: one declined charge, no refund |
| 3 Provider timeout, then success | `python tools/fakes.py payment mode timeout --hang-ms 5000 --count 1`; chloe orders 2 x `SOCK-WOOL-L` | `confirmed`; payment `captured`; ledger: one approved charge; `provider_call`: first outcome `timeout` |
| 4 Courier fails permanently | `python tools/fakes.py courier mode reject`; chloe orders 2 x `SOCK-WOOL-L` | `cancelled`, `shipment_failed`; ledger: one charge and one refund of 3,500; reservation `released`; shipment `failed` |
| 5 Payments killed after the call started | `payment mode timeout --hang-ms 8000 --count 1`; chloe orders 2 x `SOCK-WOOL-L`; poll `provider_call` until a row with empty `outcome` exists; `docker compose kill payments`; wait 5 seconds; `docker compose start payments` | `confirmed` within 60 seconds after the restart; one charge in the ledger; payment `captured`; `provider_call` has at least 2 rows, the first with empty outcome and the last `approved` |
| 6 Duplicate `OrderPlaced` | chloe orders 2 x `SOCK-WOOL-L` and waits for `confirmed`; `snapshot.py` saved; `python tools/inject.py replay-order <id> --times 3 --only OrderPlaced`; wait 15 seconds | Snapshot unchanged; one reservation; `stock_item.reserved` unchanged |
| 7 Cancel while payment is in flight | `payment mode slow --delay-ms 8000`; chloe orders 2 x `SOCK-WOOL-L`; after 2 seconds she cancels; after the fake answers (`python tools/fakes.py payment ledger` shows the charge), `mode ok` | `cancelled`, `customer_cancelled`; ledger: one charge and one refund of 3,500; reservation `released`; no `PaymentCaptured` row in Payments' outbox |
| 8 Broker restarted during the saga | `python tools/load.py --count 50 --rate 10`; 2 seconds after the start `docker compose restart rabbitmq` | All 50 final, none `pending`, `reserved`, `paid` or `cancelling`; outbox tables drained |
| 9 Deadline | `docker compose stop payments`; chloe orders 1 x `SOCK-WOOL-L`; wait 125 seconds; read the order (it is `cancelling` with reason `timeout`, because Payments cannot answer); `docker compose start payments` | `cancelled`, `timeout` within 60 seconds after the start; reservation `released`; payment `voided` or `refunded` (which one depends on which of the two queued messages Payments handles first); the ledger has at most one charge and, if it has a charge, one refund |

### 10.3 What to measure (record every value in `docs/as-built.md`)

| Quantity | How | Data | Pass threshold |
|----------|-----|------|----------------|
| `POST /orders` p95 latency | `load.py` summary `p95_ms`, or AT-02 | 200 sequential requests after 20 warm-up requests, or the steady part of the N-01 run | At most 150 ms |
| `GET` p95 latency | `read_bench.py` (AT-11) | 1,000 orders; 2,000 and 500 requests | Under 50 ms |
| Sustained throughput | AT-N01 | 20 orders per second for 300 seconds | 6,000 accepted, 0 errors |
| Confirmation latency p50 and p95 | AT-N02 query, with `percentile_cont(0.5)` for p50 | The N-01 orders | p95 under 2.0 s |
| Outbox backlog and drain time | `outbox_backlog` in Prometheus, or the count of unpublished rows, sampled every 2 seconds during AT-03 | 100 orders while the broker is stopped | 100 at the peak; 0 within 60 s after the broker is healthy |
| Projection lag | AT-12 query | 500 orders at 20 per second | p95 under 1 s |
| Breaker open time | Timestamps of the log lines `breaker_state` (`closed` to `open` to `closed`) in AT-16 | 10 orders, 30 s of errors | Opens within 10 s of the first failure; closes within 20 s after the fault ends |
| Memory per container | `docker stats --no-stream --format "{{.Name}} {{.MemUsage}}"` every 10 s during AT-N01 | The N-01 run | Every container below its `mem_limit`; none killed |
| Consistency | `check_consistency.py --all` | After every case and drill | Exit 0 |

**Test data.** Users `chloe` and `carl` alternate by request number; SKUs are the first five of section 6.7; random choices use the seed `--seed` (default 7), so a run is repeatable; arrival times are evenly spaced (open loop). The counts are 6,000 orders (N-01), 1,000 (AT-11), 500 (AT-12), 200 (AT-04, AT-06), 100 (AT-03), 50 (AT-10, case 8).

### 10.4 The runbook procedures (R-11 and week 12)

`docs/runbook.md` has four numbered procedures; the first is also AT-11's rebuild.

1. **Rebuild the read model.** (a) Record the two hashes: `python tools/db.py orderview "select md5(string_agg(order_id::text || '|' || status || '|' || order_version || '|' || total_cents || '|' || coalesce(tracking_code, '') || '|' || coalesce(cancel_reason, ''), E'\n' order by order_id)) from order_summary"` and `python tools/db.py orderview "select md5(string_agg(order_id::text || '|' || order_version || '|' || to_status || '|' || service || '|' || event_id::text, E'\n' order by order_id, order_version)) from order_timeline_entry"`. (b) `docker compose stop order-view`. (c) `python tools/db.py orderview "truncate order_summary, order_timeline_entry, inbox_message, projection_checkpoint cascade"`. (d) `docker compose start order-view`. (e) Wait until `select count(*) from order_summary` equals `select count(*) from customer_order` in the Orders database and stays so for 10 seconds (at most 120 seconds for 1,000 orders). (f) Run the two queries again: both hashes must equal those of step (a).
2. **Find a stuck order.** `python tools/check_consistency.py --order <id> --wait 0`; `python tools/orders.py get --user sana <id>`; open the trace of the order in Jaeger (`http://127.0.0.1:16690`, search by trace id from the `X-Trace-Id` of its creation); `python tools/inject.py dlq-list`.
3. **Replay a dead letter.** Inspect it in the RabbitMQ console (`http://127.0.0.1:15690`, user `admin`, queue `<name>.events.dlq`, Get messages) to learn why it died; fix the cause; then `python tools/inject.py dlq-replay --queue <name>.events.dlq --count 1`; confirm the queue is empty and the order reaches a final state.
4. **Restart a service safely.** `docker compose restart <service>`; why it is safe (outbox rows survive, inbox ignores repeats, worker leases expire after 30 s); confirm with `python tools/check_consistency.py --all`.

### 10.5 Smoke script and demo script

**Smoke (`python tools/smoke.py`, one command, always cleans up):** (1) `docker compose down -v --remove-orphans`, then `docker compose up -d --wait`. (2) `GET http://127.0.0.1:8090/healthz` returns `200`; every service of the project reports `healthy` in `docker compose ps --format "{{.Service}} {{.Health}}"` where it has a healthcheck. (3) chloe places an order with a fresh `Idempotency-Key`, polls until it is `confirmed` (at most 30 seconds) and repeats the same request: the same `order_id` returns. (4) `check_consistency.py --order <id>` exits 0. (5) The trace of the order (`X-Trace-Id`) contains spans of at least four services. (6) In a `finally` step: `docker compose down -v --remove-orphans`; then `docker ps -a --filter "name=p07-"`, `docker volume ls --filter "name=p07_"` and `docker network ls --filter "name=p07-net"` print only their headers.

**Demo script (about 20 minutes, live):**

1. From a clean clone: copy `.env.example` to `.env`, `docker compose build`, `docker compose up -d --wait`. Expected: exit 0, all healthy.
2. `python tools/orders.py place --user chloe --sku BOOT-TRAIL-42:2 --sku SOCK-WOOL-L:1`. Expected: `202` and an order id.
3. `python tools/orders.py wait --user chloe <id> --status confirmed --timeout 30`, then `get`. Expected: `confirmed` within 5 seconds, `total_cents` 27300, a `tracking_code`, four timeline entries.
4. Open the trace in Jaeger. Expected: spans of gateway, orders, inventory, payments, fulfilment and order-view.
5. `python tools/check_consistency.py --order <id>`. Expected: all checks `PASS`.
6. As dev: `GET /warehouse/ready` lists the shipment; `POST /warehouse/shipments/<id>/shipped` returns `200`; the order becomes `shipped`.
7. Slow courier: `python tools/fakes.py courier mode slow --delay-ms 10000`; place an order, cancel it after 5 seconds. Expected: `cancelled`, one refund in `python tools/fakes.py payment ledger`; then `courier mode ok`.
8. Stock: `python tools/load.py --burst 60 --parallel 60 --sku TENT-2P-LIMITED:1 --users chloe,carl --wait-final 60`. Expected: 50 `confirmed`, 10 `cancelled`.
9. Live drill: `python tools/drill.py D2`. Expected: `PASS`.
10. `python tools/check_consistency.py --all`. Expected: all `PASS`.
11. Breaker: `python tools/fakes.py payment mode error --rate 100`, place 3 orders, show the gauge `resilience_breaker_state` in Prometheus, then `mode ok`.
12. Poison message: publish the message of AT-13 part (a); show it in `inventory.events.dlq` in the RabbitMQ console.
13. Rebuild the read model with procedure 1 of section 10.4. Expected: equal hashes.
14. Contract test: rename `data.total_cents` in the `StockReserved` schema; `python tools/contract_check.py` exits 1; undo.
15. `docker compose down -v --remove-orphans`.

### 10.6 Chaos drills for R-21 (`tools/drill.py D1` to `D6`)

Each starts on a fresh stack and ends with `check_consistency.py --all --wait 60` (the PASS criterion) plus the criterion given.

| Drill | Hypothesis | Load and fault (commands) | Expected |
|-------|------------|---------------------------|----------|
| D1 Kill a service mid-saga | Orders keep being accepted; events wait in the queue; after the restart every order is final | `load.py --rate 20 --duration 60`; at 20 s `docker compose kill inventory`; at 30 s `docker compose start inventory` | Every `POST` answers `202`; all orders final within 60 s after the start; `inventory.events` empty; no dead letters |
| D2 Restart the broker under load | No event is lost | `load.py --rate 20 --duration 60`; at 20 s `docker compose restart rabbitmq` | Every `POST` answers `202`; unpublished outbox rows reach 0; all orders final within 60 s after RabbitMQ is healthy; `OrderPlaced` outbox rows equal Inventory `inbox_message` rows of that type |
| D3 Duplicate flood | Replayed events change nothing | `load.py --count 200 --rate 20 --wait-final 60`; `snapshot.py` of 10 random orders saved; `python tools/inject.py replay-outbox --last 1000`; wait 30 s | The 10 snapshots are unchanged; `consumer_messages_total{outcome="duplicate"}` rose by at least 800; dead-letter queues empty |
| D4 Slow dependency | A courier answering in 10 s does not slow order acceptance and all orders still confirm | `courier mode slow --delay-ms 10000`; `load.py --rate 2 --duration 30` | `POST` p95 at most 150 ms; all 60 orders `confirmed` within 120 s after placement; none `cancelled` |
| D5 Database pause | Consumers retry through a 20-second database outage without dead letters | `load.py --rate 20 --duration 60`; at 20 s `docker compose pause postgres`; at 40 s `docker compose unpause postgres` | Answers during the pause may be `503 service-unavailable` or `504`; every `202` order is final within 60 s after the unpause; dead-letter queues empty |
| D6 Delayed messages | A consumer that is away for 40 seconds delays orders but loses none | `load.py --rate 20 --duration 60`; at 10 s `docker compose stop payments`; at 50 s `docker compose start payments` | Every `POST` answers `202`; all orders `confirmed` within 60 s after the start; none cancelled with `timeout` |

### 10.7 Traceability matrix

Every requirement maps to a story, the operations that implement it, the data it touches, its acceptance tests and its weeks (the week of the last piece in bold).

| Req | Stories | Operation or screen | Data entities | Acceptance tests | Week |
|-----|---------|---------------------|---------------|------------------|------|
| R-01 | all | every route; `compose.yaml` ports | none | AT-01 | 1, **12** |
| R-02 | S1 | Route 1; gateway limits | `customer_order`, `idempotency_record` | AT-02, AT-02b | **2** |
| R-03 | S1 | Route 1; Orders outbox | `customer_order`, `outbox_message` | AT-03 | **3** |
| R-04 | S1 | Outbox publisher | `outbox_message` | AT-04 | **3** |
| R-05 | S3 | Every consumer | `inbox_message`, `reservation`, `payment`, `shipment` | AT-05a, AT-05b | 4, **7** |
| R-06 | S2, S3 | `OrderPlaced` handler | `stock_item`, `reservation`, `reservation_line` | AT-06 | **4** |
| R-07 | S2 | Charge worker | `payment`, `provider_call` | AT-07 | **5** |
| R-08 | S2, S5 | Orders handlers, deadline scan | `customer_order`, `order_status_history` | AT-08 | **7** |
| R-09 | S5 | Route 4; `OrderCancelled` handlers; refund worker | `customer_order`, `payment`, `refund`, `reservation`, `shipment` | AT-09 | **7** |
| R-10 | S6 | Booking worker; routes 5 and 6 | `shipment`, `shipment_line`, `courier_call` | AT-10 | **6** |
| R-11 | S1, S4 | Routes 2 and 3; rebuild | `order_summary`, `order_timeline_entry`, `projection_checkpoint` | AT-11 | **8** |
| R-12 | S4 | Metric `projection.lag` | `order_summary` | AT-12 | **9** |
| R-13 | S7 | Consumer failure table; dead-letter queues | none | AT-13 | 4, **10** |
| R-14 | S7 | Spans of section 7.9 | `outbox_message.traceparent` | AT-14 | **9** |
| R-15 | S7 | Metrics and logs of section 7.9 | none | AT-15 | **9** |
| R-16 | S7 | Outbound calls of section 7.8 | `provider_call`, `courier_call` | AT-16 | 5, **10** |
| R-17 | S7 | Consumer prefetch and concurrency | none | AT-17 | **10** |
| R-18 | S8 | `contract_check.py`, `http_contract_test.py` | contract files | AT-18 | **10** |
| R-19 | S8 | `OrderPlaced` v2 | `customer_order.note`, `order_summary.note` | AT-19 | **10** |
| R-20 | all | Token validation, roles, broker permissions | none | AT-20 | 1, 2, **12** |
| R-21 | S7 | `drill.py` | all | AT-21 | **11** |
| R-22 | all | `compose.yaml` | none | AT-22 | 1, **12** |
| R-23 | S4 | Route 2 timeline | `order_status_history`, `order_timeline_entry` | AT-23 | **8** |
| N-01, N-02, N-03 | S1 | `load.py` | all | AT-N01, AT-N02, AT-N03 | **11** |
| N-04 | S2, S3 | `check_consistency.py` | all | AT-N04 | 7, **11** |
| N-05 | all | `compose.yaml` limits | none | AT-N05 | **12** |
| N-06 | all | Dockerfiles | none | AT-N06 | 2, **12** |

## 11. Grading rubric

Score each criterion at level 1, 3 or 5 (0 when not even level 1 is met). Points = weight x level / 5. Pass is 60 points (every criterion at level 3); 85 or more is portfolio-grade. Use the same table for the reviews at the end of weeks 7 and 10 (score only what exists). The levels are cumulative: level 5 includes level 3.

| Criterion | Weight | Level 1 | Level 3 | Level 5 |
|-----------|--------|---------|---------|---------|
| Correctness under failure | 20 | The happy-path tests pass (AT-02, AT-03, AT-06, AT-07) but at least one of the 9 cases of `matrix.py` fails | All 9 `matrix.py` cases pass (AT-08) and `check_consistency.py --all` exits 0 after each | Level 3, and all six drills (AT-21) pass with the checker passing after each, and every defect a drill found has a row with its fix in `docs/drills.md` |
| Messaging design | 15 | An outbox exists but a row can be marked sent before its confirm, or a consumer has no inbox | AT-03, AT-04, AT-05a, AT-05b and AT-13 pass | Level 3, and AT-18 and AT-19 pass, and ADRs 2, 4, 5 and 6 each cite a number you measured (drain time, duplicate counts) |
| Saga and consistency | 15 | Only cases 1 and 2 of the matrix pass | AT-08 and AT-09 pass | Level 3, and a unit test exists for every row and every forbidden transition of section 7.6.1, and ADR-3 compares orchestration with this design using your measured numbers |
| Observability | 10 | Logs are JSON but AT-14 or AT-15 fails | AT-12, AT-14 and AT-15 pass | Level 3, and `docs/queries.md` answers the seven questions of week 9, and no metric of any service has an attribute outside the allowed list of section 7.9 |
| Resilience | 10 | AT-16 fails | AT-16 and AT-17 pass | Level 3, and the gateway rows of section 7.8 were tested (the three week 10 gateway checks) and the request counts of AT-16 are recorded in ADR-8 |
| Security and identity | 10 | AT-01 or AT-20 fails | AT-01 and AT-20 pass and `docs/security.md` has a proof for each of T-01 to T-16 | Level 3, and a forged publish with the wrong routing key was attempted and refused (T-11), and `docker history` of each image shows no secret, and ADR-9 lists the production additions (TLS, mutual TLS, secret manager) |
| Contracts and tests | 10 | Unit tests only | AT-18 passes, and unit tests cover the examples of section 7.6.5 and each rule of route 1 | Level 3, and all 19 consumer expectation files exist, and the last step of `tools/smoke.py` runs `contract_check.py` and `http_contract_test.py` |
| Architecture and ADRs | 5 | Fewer than 10 ADRs | 10 ADRs, each with all five parts | Level 3, and every Evidence line is a number from your own run, and 3 ADRs carry a dated "Update" paragraph written after the drills |
| Operations and documentation | 5 | Start-up needs a step that is not in the README | AT-22 passes and the runbook has the four procedures of section 10.4 | Level 3, and someone else followed the README from a clean clone to the demo without help, and `docs/as-built.md` lists every difference from this TDD and every value of section 10.3 |

## 12. Stretch goals

Ranked from easiest to hardest.

1. Server-sent events: `GET /orders/{id}/events` from Order view that streams new timeline entries.
2. A notification service that consumes events and writes e-mails to its log, with its own inbox and queue (declare them in `definitions.json`).
3. Grafana (pinned image) with dashboards and alert rules for outbox backlog and projection lag.
4. A business limit of 5 non-final orders per customer, enforced in Orders with a test.
5. Priority lane: a separate queue for `order.cancelled` so that cancellations bypass a flooded order queue.
6. Load shedding at the gateway driven by `rabbitmq_queue_messages_ready`.
7. A second read model for the warehouse built from the same stream with its own consumer offset.
8. Port one service to a second stack and prove compatibility with the contract tests only.
9. A dead-letter replay page with an audit log.
10. Replace the polling outbox publisher with change data capture (Debezium) and compare latency and complexity with your measurements.
11. TLS between the gateway, the services and the broker (AMQPS), mutual authentication and certificate rotation notes.
12. Cancel a `confirmed` order: Orders asks Fulfilment, Fulfilment accepts only if the shipment is not shipped, and both agree before refund and release (two new events, a new status, and the race of D13 handled by a state machine you design and test).

## 13. Hints and pitfalls

**Traps**

- **Dual write.** Saving to the database and then publishing leaves a window where a crash loses the event. Use the outbox.
- **Marking an outbox row sent too early.** Only after the confirm; a returned (unroutable) message is not a success.
- **At-least-once means duplicates.** Every handler must be safe to run twice; the inbox insert and the handler's writes belong in one transaction.
- **Out-of-order events.** Different producers have no order between them; this is why the flag rule and the tombstones exist.
- **Retry storms.** Retries without jitter, without limits, or at two layers multiply an outage. Retry only idempotent calls.
- **Unbounded queues.** Watch queue depth before memory runs out; prefetch and the overload rule exist for this.
- **Shared database "just for reads".** It silently couples services; use events and the read model.
- **Metric label explosion.** An order id as a metric attribute breaks the metrics store; put it in spans and logs.
- **Health that lies.** A readiness check that is green while the broker is unreachable hides the failure.
- **`depends_on` is not ready.** Use the healthy condition and still reconnect in code.
- **Windows line endings in `01-databases.sh`.** CRLF makes PostgreSQL's init fail with `bad interpreter`; `.gitattributes` prevents it.
- **Changing a password or the realm file after the first start.** The init script and the realm import run only on an empty volume: `docker compose down -v` first.
- **Hand-waving the saga.** If you cannot draw the state machine including the deadline and the compensation, it is not designed yet (diagram 5 is the answer to compare with).

**Where to look in Code101**

| Need | Lesson |
|------|--------|
| Containers, Compose, healthchecks, cleanup | [docker-101 03](../../../tutorials/docker/101-zero-to-hero/phase-1-containers/03-your-first-dockerfile.md), [06](../../../tutorials/docker/101-zero-to-hero/phase-2-compose/06-networks-and-compose.md), [07](../../../tutorials/docker/101-zero-to-hero/phase-2-compose/07-healthchecks-and-cleanup.md), [08](../../../tutorials/docker/101-zero-to-hero/phase-2-compose/08-two-service-project.md) |
| Environment variables and secrets | [docker-101 05](../../../tutorials/docker/101-zero-to-hero/phase-2-compose/05-environment-and-secrets.md) |
| Keys, transactions, indexes | [databases-101 06](../../../tutorials/databases/101-zero-to-hero/phase-2-shaping-data/06-keys-and-relationships.md), [10](../../../tutorials/databases/101-zero-to-hero/phase-3-designing/10-transactions.md), [11](../../../tutorials/databases/101-zero-to-hero/phase-3-designing/11-indexes-and-explain.md) |
| Errors, types and interfaces in your language | [csharp-101 09](../../../tutorials/csharp/101-zero-to-hero/phase-3-real-programs/09-handling-errors.md) to [11](../../../tutorials/csharp/101-zero-to-hero/phase-3-real-programs/11-null-safety-and-records.md), [go-101 09](../../../tutorials/go/101-zero-to-hero/phase-3-real-programs/09-errors.md) to [11](../../../tutorials/go/101-zero-to-hero/phase-3-real-programs/11-interfaces-and-packages.md), [python-101 09](../../../tutorials/python/101-zero-to-hero/phase-3-real-programs/09-handling-errors.md) to [11](../../../tutorials/python/101-zero-to-hero/phase-3-real-programs/11-classes-basics.md) |
| Messaging, outbox and saga theory | [Design 301 lesson 13](../../../tutorials/design/301-super-hero-to-legendary/phase-4-scale/13-events-outbox-saga.md), [Design 201 lesson 18](../../../tutorials/design/201-hero-to-super-hero/phase-6-design-choices/18-queues-streams-async-work.md) |
| Resilience and observability theory | [Design 301 lesson 14](../../../tutorials/design/301-super-hero-to-legendary/phase-5-resilience-and-operations/14-failure-modes-resilience.md), [lesson 15](../../../tutorials/design/301-super-hero-to-legendary/phase-5-resilience-and-operations/15-observability-slos.md) |
| Identity between services | [Design 201 lesson 19](../../../tutorials/design/201-hero-to-super-hero/phase-6-design-choices/19-authn-authz-architecture.md) |
| A smaller worked example (.NET, RabbitMQ, Keycloak, OpenTelemetry) | [backend-microservices](../../backend-microservices/README.md) |

**Tier 1 references (official documentation)**

- Patterns: transactional outbox <https://microservices.io/patterns/data/transactional-outbox.html>, saga <https://microservices.io/patterns/data/saga.html>, CQRS <https://microservices.io/patterns/data/cqrs.html>
- RabbitMQ: confirms and acknowledgements <https://www.rabbitmq.com/docs/confirms>, publishers <https://www.rabbitmq.com/docs/publishers>, consumers <https://www.rabbitmq.com/docs/consumers>, quorum queues <https://www.rabbitmq.com/docs/quorum-queues>, dead letter exchanges <https://www.rabbitmq.com/docs/dlx>, streams <https://www.rabbitmq.com/docs/streams>, definitions <https://www.rabbitmq.com/docs/definitions>, access control <https://www.rabbitmq.com/docs/access-control>, Prometheus <https://www.rabbitmq.com/docs/prometheus>
- OpenTelemetry: messaging semantic conventions <https://opentelemetry.io/docs/specs/semconv/messaging/>, OTLP <https://opentelemetry.io/docs/specs/otlp/>, Collector <https://opentelemetry.io/docs/collector/>; W3C Trace Context <https://www.w3.org/TR/trace-context/>; Jaeger APIs <https://www.jaegertracing.io/docs/latest/apis/>
- JSON Schema 2020-12 <https://json-schema.org/draft/2020-12>; OpenAPI 3.1 <https://spec.openapis.org/oas/v3.1.0>
- Docker Compose services reference <https://docs.docker.com/reference/compose-file/services/>
- RFC 9457 problem details <https://www.rfc-editor.org/rfc/rfc9457>; OAuth 2.0 RFC 6749 <https://www.rfc-editor.org/rfc/rfc6749>; UUID version 7, RFC 9562 <https://www.rfc-editor.org/rfc/rfc9562>; OpenID Connect Core <https://openid.net/specs/openid-connect-core-1_0.html>
- Keycloak: importing realms <https://www.keycloak.org/server/importExport>, production configuration <https://www.keycloak.org/server/configuration-production>
- PostgreSQL 17 explicit locking <https://www.postgresql.org/docs/17/explicit-locking.html>
- OWASP API Security Top 10 2023 <https://api-security.owasp.org/editions/2023/en/0x11-t10/>
- Google SRE book, monitoring distributed systems (the four golden signals) <https://sre.google/sre-book/monitoring-distributed-systems/>

## 14. Deliverables checklist

- [ ] Repository with `README.md`: architecture, how to start, how to run the smoke script, the drills and the checker
- [ ] `docs/diagrams/`: this TDD's seven diagrams, corrected to what you built
- [ ] Ten ADRs (`docs/adr/ADR-01.md` to `ADR-10.md`) with all five parts, three updated after the drills
- [ ] `compose.yaml`, `.env.example`, the Dockerfile and all configuration files of the Setup section, with healthchecks, memory limits, non-root images and only the eight loopback ports published
- [ ] `contracts/openapi.yaml`, the 15 event schema files, the 19 consumer expectation files, `contracts/baseline/`, `contracts/samples/`
- [ ] Migrations for every database, including outbox and inbox tables
- [ ] All tools of section 10.1 and the unit tests of your stack
- [ ] Failure-matrix results, `docs/drills.md`, and the output of `check_consistency.py --all`
- [ ] Observability evidence: the trace export or screenshot of AT-14, `docs/queries.md`, a log sample
- [ ] `docs/security.md` with the table of threats T-01 to T-16 and a proof for each
- [ ] `docs/runbook.md` with the four procedures of section 10.4
- [ ] `tools/smoke.py` that always cleans up
- [ ] `docs/as-built.md`: every difference from this TDD, every measured value of section 10.3, known gaps
- [ ] Demo: a recording or a 20-minute live demo following section 10.5, including one live drill

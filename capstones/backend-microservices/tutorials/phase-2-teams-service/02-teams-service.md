---
track: capstone
level: 301
phase: 2
phase_name: teams-service
lesson: 02
title: "teams-service and its database"
time: 120 min
prerequisites: [capstone-backend-microservices-01, databases-201, csharp-201]
versions: { dotnet_sdk: "11.0.100", target_framework: "net11.0", ef_core: "11.0.0", npgsql_ef: "11.0.0", postgres: "17" }
verified: not yet run
source: capstones/backend-microservices/source/phase-2-teams-service/02-teams-service/
assets: []
---

# 02. teams-service and its database

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
By the end of this chapter you will be able to:
- Give a service its own database, its own login role and its own schema file, and explain why one server can still hold three databases.
- Implement teams, members, `/v1/me` and `/v1/users` with ETag, `If-Match`, idempotency keys, cursor paging and problem details on Minimal APIs and EF Core.
- Record an event in an **outbox table** in the same transaction as the change that caused it, and say why nothing reads it yet.
- Predict the status of a request with a missing, stale or current `If-Match`.

## Recap
1. (Chapter 1) Which two health endpoints does every process have, and which one does Compose wait for in this chapter? <details><summary>Answer</summary><code>/health/live</code> and <code>/health/ready</code>; <code>teams-service</code> now waits on <em>ready</em>, which includes the database.</details>
2. (Platform chapter 02) What does the audit trigger need from the API for each write? <details><summary>Answer</summary>The setting <code>app.current_user_id</code>, set inside the write transaction.</details>
3. (Chapter 1) What is the rule for table ownership? <details><summary>Answer</summary>Exactly one service writes a table; others ask or keep an event-fed copy.</details>

## Why it matters
A shop that keeps its ledger in the neighbour's drawer cannot close the door. A service that shares a database with another service is not independent: a migration, a lock or a slow query in one stops the other. So `teams-service` gets **its own database**. This chapter builds that service: the same endpoints, headers and error shapes as the monolith, but reading and writing only what it owns, and writing down the *facts others will need* (a team was created, a member was added) for chapter 5.

## What you will build
`teams-service` with 11 of the contract's operations (`/v1/me`, `/v1/users`, five team operations, three member operations, `GET /v1/audit-log` for `team` and `member`) plus the internal membership call that chapter 3 uses. A PostgreSQL container with the database `teams` and the login role `teams_app`. The sign-in is a **stand-in** (a header) until chapter 4.

```mermaid
flowchart LR
    C["client"] -->|"X-Dev-User: alice"| GW["gateway"]
    GW --> TE["teams-service"]
    TE -->|"role teams_app"| DB[("PostgreSQL<br/>database teams")]
    TE -.->|"INSERT outbox_messages<br/>same transaction"| DB
```

Conformance so far: Keycloak is not running yet, so the script cannot sign in. You check the behaviour by hand with `scripts/call.py`. **0 of the 18 checks run.**

## Before you start
- **Chapter 1 finished** in the folder `microservices` (or start here from the finished chapter-1 folder: `phase-1-decomposition/01-decomposition-and-skeleton/code` in the clone or in `packs/backend-microservices.zip`; copy it to `code101/microservices` first).
- **Tools** (versions, install commands and downloads: [README, section 2](../../README.md#2-what-to-install)): Docker Desktop running (`docker version` prints `Client:` and `Server:`), Python 3.10 or newer for `scripts/call.py` (`python --version`; `python3 --version` on macOS and Linux), the .NET SDK 11.0.100 or newer 11.0.x only for the exercise build check (`dotnet --version`). Host ports 8000 and 5432 must be free (README, section 4, table "Ports").
- **Folder:** every command runs in `microservices` unless a step says otherwise.
- **Time:** 120 minutes, two sittings. Break after Step 4 (the SQL), before the C#.
- **Files:** every file is shown in full. The finished code, the exercise starter and the solution are in the clone: `code101/Code101/capstones/backend-microservices/source/phase-2-teams-service/02-teams-service/`.
- Files from chapter 1 that **do not change** here: `global.json`, `Directory.Build.props`, `Directory.Packages.props`, `Microservices.slnx`, `.gitignore`, `.gitattributes`, `.dockerignore`, `Dockerfile`, the gateway project (`Gateway.csproj`, `Program.cs`, `appsettings.json`, `routes.teams.json`, `Edge/GatewayHealth.cs`), `TeamsService.csproj`, the `Kit` files `ServiceDefaults.cs`, `Problems/*`, `Http/Correlation.cs`, `Http/RequestLoggingMiddleware.cs`, `Http/Health.cs`, `Observability/Telemetry.cs`, and the copies in `contract/` and `scripts/conformance.py`. Keep them as they are.

New terms (see the [glossary](../../GLOSSARY.md)): **database per service**, **least-privilege role** (a login that can do only what the service needs), **outbox** (a table of events written with the business change), **ETag / If-Match** (a version tag and the precondition that uses it), **idempotency key** (a client-chosen id that makes a retried create harmless), **stand-in identity** (a deliberately fake sign-in used while learning).

## Steps
### Step 1. Predict, then look at the plan
Before writing code, **predict**: `bob` is a member of both seed teams and not an admin. Which of these will he be allowed to do after this chapter: list teams, create a team, rename the Mobile Team, read the audit log? Write your four answers down (the platform TDD section 6 has the table). You will check them in Step 9.

New folders (folder `microservices`):
```powershell
mkdir db, db/init, requests
mkdir src/Kit/Data, src/Kit/Security
mkdir src/TeamsService/Data, src/TeamsService/Access, src/TeamsService/Endpoints, src/TeamsService/Messaging
```
On macOS and Linux write `mkdir -p db db/init requests` and `mkdir -p src/Kit/Data src/Kit/Security` (spaces, no commas), and the same for the third line. Check: `dir db` (macOS and Linux: `ls db`) lists `init`.

### Step 2. The database script: `db/init/00-init.sh`
The `postgres` image runs every file in `/docker-entrypoint-initdb.d` **once, when the data volume is empty**. This script creates one role and one database per service that has a schema file, and lets only that role connect. Because it only acts on services whose `db/<name>.sql` exists, chapters 3 and 5 add a service by adding files; this script never changes again.

**File: `db/init/00-init.sh`**
```sh
#!/bin/sh
# Runs once, on the first start of an empty data volume (the postgres image runs every file in /docker-entrypoint-initdb.d).
# For each service that has a schema file it creates a login role, a database owned by the admin user,
# and lets ONLY that role connect to it. Then it loads the service's schema and, when there is one, its demo data.
# The schema files are mounted at /schemas. Passwords come from the container's environment (see docker-compose.yml).

for name in teams tasks notifications; do
  [ -f "/schemas/${name}.sql" ] || continue
  case "$name" in
    teams) password="$TEAMS_DB_PASSWORD" ;;
    tasks) password="$TASKS_DB_PASSWORD" ;;
    notifications) password="$NOTIFICATIONS_DB_PASSWORD" ;;
  esac

  psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname postgres <<EOSQL
CREATE ROLE ${name}_app LOGIN PASSWORD '${password}';
CREATE DATABASE ${name} OWNER ${POSTGRES_USER};
REVOKE ALL ON DATABASE ${name} FROM PUBLIC;
GRANT CONNECT ON DATABASE ${name} TO ${name}_app;
EOSQL

  psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname "$name" -f "/schemas/${name}.sql"
  if [ -f "/schemas/${name}-seed.sql" ]; then
    psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname "$name" -f "/schemas/${name}-seed.sql"
  fi
done
```
Line by line: `[ -f ... ] || continue` skips services without a schema yet; `case` picks the password variable; the first `psql` creates the role (it can log in, nothing more), the database (owned by the admin, **not** by the service role: the role cannot alter the schema), then `REVOKE ALL ... FROM PUBLIC` removes the default right of every role to connect, and `GRANT CONNECT` gives it to the one role. The second `psql` loads the schema as the admin; the third loads demo data. `ON_ERROR_STOP=1` makes a SQL error stop the container's first start instead of leaving a half-built database. The file needs Unix line endings (LF). The `.gitattributes` of chapter 1 only acts when the folder is a Git repository (yours is not, and the clone in `Code101` already has it right), so set it yourself: in VS Code, open `db/init/00-init.sh`, click `CRLF` in the status bar at the bottom right, choose `LF` in the list that opens, and save. Check: the status bar now says `LF`. Without VS Code, after saving, convert it (folder `microservices`). Windows (PowerShell): `(Get-Content db\init\00-init.sh -Raw) -replace "`r`n", "`n" | Set-Content -NoNewline db\init\00-init.sh`. macOS and Linux: `sed -i.bak 's/\r$//' db/init/00-init.sh`.

### Step 3. The schema: `db/teams.sql`
It is the platform's `schema.sql` cut down to what this service owns, plus three additions: `teams.deleting_since` (used by the saga in chapter 6), the table `team_deletion_sagas` (chapter 6), and the `outbox_messages` and `inbox_messages` tables. The foreign keys that would cross a database are gone. Read the comments; the triggers and `create_team` are the platform's code unchanged.

**File: `db/teams.sql`**
```sql
-- teams-service database. Run once, by db/init/00-init.sh, on an empty database named "teams".
-- It holds what teams-service owns: users, teams, memberships, the deletion saga, its audit rows,
-- idempotency keys and the outbox/inbox tables. It shares no table and no foreign key with any other database.

-- Tables ---------------------------------------------------------------------

CREATE TABLE users (
    id           uuid PRIMARY KEY,
    username     text        NOT NULL CHECK (length(btrim(username)) BETWEEN 1 AND 100),
    email        text        NOT NULL CHECK (position('@' IN email) > 1),
    display_name text        NOT NULL CHECK (length(btrim(display_name)) BETWEEN 1 AND 120),
    created_at   timestamptz NOT NULL DEFAULT now(),
    updated_at   timestamptz NOT NULL DEFAULT now()
);
CREATE UNIQUE INDEX users_username_key ON users (lower(username));
CREATE UNIQUE INDEX users_email_key ON users (lower(email));

CREATE TABLE teams (
    id             uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    name           text        NOT NULL CHECK (length(btrim(name)) BETWEEN 1 AND 80),
    description    text        NOT NULL DEFAULT '' CHECK (length(description) <= 500),
    created_by     uuid        NOT NULL REFERENCES users (id),
    deleting_since timestamptz,
    version        integer     NOT NULL DEFAULT 1,
    created_at     timestamptz NOT NULL DEFAULT now(),
    updated_at     timestamptz NOT NULL DEFAULT now()
);
CREATE UNIQUE INDEX teams_name_key ON teams (lower(name));
CREATE INDEX teams_created_idx ON teams (created_at DESC, id DESC);

CREATE TABLE team_members (
    team_id   uuid        NOT NULL REFERENCES teams (id) ON DELETE CASCADE,
    user_id   uuid        NOT NULL REFERENCES users (id) ON DELETE CASCADE,
    role      text        NOT NULL DEFAULT 'member' CHECK (role IN ('lead', 'member')),
    joined_at timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (team_id, user_id)
);
CREATE INDEX team_members_user_idx ON team_members (user_id);

-- The state of a team deletion (chapter 6). No foreign key to teams: the team row is gone when the saga is completed.
CREATE TABLE team_deletion_sagas (
    id            uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    team_id       uuid        NOT NULL,
    team_name     text        NOT NULL,
    requested_by  uuid        NOT NULL,
    state         text        NOT NULL DEFAULT 'holding' CHECK (state IN ('holding', 'completed', 'compensated')),
    reason        text,
    project_count integer,
    task_count    integer,
    started_at    timestamptz NOT NULL DEFAULT now(),
    deadline_at   timestamptz NOT NULL,
    finished_at   timestamptz
);
CREATE INDEX team_sagas_state_idx ON team_deletion_sagas (state, deadline_at);
CREATE INDEX team_sagas_team_idx ON team_deletion_sagas (team_id);

CREATE TABLE audit_log (
    id          bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    occurred_at timestamptz NOT NULL DEFAULT now(),
    actor_id    uuid,
    action      text        NOT NULL CHECK (action IN ('create', 'update', 'delete')),
    entity_type text        NOT NULL CHECK (entity_type IN ('team', 'member')),
    entity_id   uuid        NOT NULL,
    details     jsonb       NOT NULL DEFAULT '{}'
);
CREATE INDEX audit_occurred_idx ON audit_log (occurred_at DESC, id DESC);
CREATE INDEX audit_entity_idx ON audit_log (entity_type, entity_id);
CREATE INDEX audit_actor_idx ON audit_log (actor_id) WHERE actor_id IS NOT NULL;

CREATE TABLE idempotency_keys (
    user_id       uuid        NOT NULL,
    key           text        NOT NULL CHECK (length(key) BETWEEN 8 AND 128),
    request_hash  text        NOT NULL,
    status_code   integer,
    response_body jsonb,
    created_at    timestamptz NOT NULL DEFAULT now(),
    expires_at    timestamptz NOT NULL DEFAULT now() + interval '24 hours',
    PRIMARY KEY (user_id, key)
);
CREATE INDEX idempotency_expires_idx ON idempotency_keys (expires_at);

-- Events waiting to be published (chapter 5 adds the relay that publishes them).
CREATE TABLE outbox_messages (
    id             bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    message_id     uuid        NOT NULL UNIQUE,
    type           text        NOT NULL,
    payload        jsonb       NOT NULL,
    trace_parent   text,
    correlation_id text,
    created_at     timestamptz NOT NULL DEFAULT now(),
    published_at   timestamptz
);
CREATE INDEX outbox_pending_idx ON outbox_messages (id) WHERE published_at IS NULL;

-- Messages this service has already handled (chapter 5 and 6 use it): the primary key makes a second delivery a no-op.
CREATE TABLE inbox_messages (
    consumer    text        NOT NULL,
    message_id  uuid        NOT NULL,
    received_at timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (consumer, message_id)
);

-- Trigger functions ----------------------------------------------------------

-- Bumps `version` only when a column really changed, so a no-op PATCH keeps the same ETag.
CREATE FUNCTION bump_version() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    IF NEW IS DISTINCT FROM OLD THEN
        NEW.version := OLD.version + 1;
    END IF;
    RETURN NEW;
END
$$;

CREATE FUNCTION set_updated_at() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    IF NEW IS DISTINCT FROM OLD THEN
        NEW.updated_at := now();
    END IF;
    RETURN NEW;
END
$$;

-- The API sets app.current_user_id inside each write transaction (SELECT set_config(..., true)).
CREATE FUNCTION audit_row_change() RETURNS trigger LANGUAGE plpgsql AS $$
DECLARE
    entity   text := TG_ARGV[0];
    new_row  jsonb;
    old_row  jsonb;
    changed  jsonb;
    actor    uuid := nullif(current_setting('app.current_user_id', true), '')::uuid;
BEGIN
    IF TG_OP = 'INSERT' THEN
        new_row := to_jsonb(NEW);
        INSERT INTO audit_log (actor_id, action, entity_type, entity_id, details)
        VALUES (actor, 'create', entity, COALESCE((new_row->>'id'), new_row->>'user_id')::uuid, new_row);
    ELSIF TG_OP = 'UPDATE' THEN
        new_row := to_jsonb(NEW);
        old_row := to_jsonb(OLD);
        SELECT COALESCE(jsonb_object_agg(n.key, n.value), '{}')
          INTO changed
          FROM jsonb_each(new_row) AS n
          JOIN jsonb_each(old_row) AS o USING (key)
         WHERE n.value IS DISTINCT FROM o.value AND n.key NOT IN ('updated_at', 'version');
        IF changed <> '{}' THEN
            INSERT INTO audit_log (actor_id, action, entity_type, entity_id, details)
            VALUES (actor, 'update', entity, COALESCE((new_row->>'id'), new_row->>'user_id')::uuid, changed);
        END IF;
    ELSE
        old_row := to_jsonb(OLD);
        INSERT INTO audit_log (actor_id, action, entity_type, entity_id, details)
        VALUES (actor, 'delete', entity, COALESCE((old_row->>'id'), old_row->>'user_id')::uuid, old_row);
    END IF;
    RETURN NULL;
END
$$;

-- Triggers -------------------------------------------------------------------
-- BEFORE triggers of one event fire in name order: bump_version, then set_updated_at.

CREATE TRIGGER trg_bump_version BEFORE UPDATE ON teams FOR EACH ROW EXECUTE FUNCTION bump_version();
CREATE TRIGGER trg_set_updated_at BEFORE UPDATE ON users FOR EACH ROW EXECUTE FUNCTION set_updated_at();
CREATE TRIGGER trg_set_updated_at BEFORE UPDATE ON teams FOR EACH ROW EXECUTE FUNCTION set_updated_at();
CREATE TRIGGER trg_audit AFTER INSERT OR UPDATE OR DELETE ON teams
    FOR EACH ROW EXECUTE FUNCTION audit_row_change('team');
CREATE TRIGGER trg_audit AFTER INSERT OR UPDATE OR DELETE ON team_members
    FOR EACH ROW EXECUTE FUNCTION audit_row_change('member');

-- Stored function: one atomic step. Errors carry a custom SQLSTATE the API maps to a problem type:
-- TS404 not found (404), TS409 business rule (409), TS412 stale version (412), TS422 invalid input (422).

CREATE FUNCTION create_team(p_name text, p_description text, p_lead_id uuid, p_actor_id uuid)
RETURNS teams LANGUAGE plpgsql AS $$
DECLARE
    t teams;
BEGIN
    PERFORM set_config('app.current_user_id', p_actor_id::text, true);
    IF NOT EXISTS (SELECT 1 FROM users WHERE id = p_lead_id) THEN
        RAISE EXCEPTION 'lead user % does not exist', p_lead_id USING ERRCODE = 'TS422';
    END IF;
    INSERT INTO teams (name, description, created_by)
    VALUES (p_name, COALESCE(p_description, ''), p_actor_id)
    RETURNING * INTO t;
    INSERT INTO team_members (team_id, user_id, role) VALUES (t.id, p_lead_id, 'lead');
    RETURN t;
END
$$;

-- Privileges: the service role can read and write rows, run the function and append to the audit log,
-- but cannot change the schema and cannot edit or delete audit entries. It cannot even connect to the other databases.

GRANT USAGE ON SCHEMA public TO teams_app;
GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA public TO teams_app;
REVOKE UPDATE, DELETE ON audit_log FROM teams_app;
GRANT EXECUTE ON ALL FUNCTIONS IN SCHEMA public TO teams_app;
```
Why these tables, again: the `outbox_messages` row is the **fact that will be published** (type, JSON payload, the trace and correlation ids of the request that caused it); `published_at` stays null until chapter 5's relay gets a broker confirmation. The partial index `outbox_pending_idx` keeps the relay's "what is still unpublished" query fast however large the table grows.

**File: `db/teams-seed.sql`** (demo data: three users with the Keycloak ids, two teams, five memberships; the audit trigger records each insert with alice as the actor).
```sql
-- Demo data for teams-service. The three users match the Keycloak realm import: the id is the Keycloak `sub`.
-- Every insert is recorded in audit_log with alice as the actor.
SELECT set_config('app.current_user_id', 'a11ce000-0000-4000-8000-000000000001', false);

INSERT INTO users (id, username, email, display_name) VALUES
    ('a11ce000-0000-4000-8000-000000000001', 'alice', 'alice@tasksteams.test', 'Alice Admin'),
    ('b0b00000-0000-4000-8000-000000000002', 'bob', 'bob@tasksteams.test', 'Bob Member'),
    ('ca401000-0000-4000-8000-000000000003', 'carol', 'carol@tasksteams.test', 'Carol Member');

INSERT INTO teams (id, name, description, created_by) VALUES
    ('7ea00000-0000-4000-8000-000000000001', 'Platform Team', 'Builds and runs the shared platform.', 'a11ce000-0000-4000-8000-000000000001'),
    ('7ea00000-0000-4000-8000-000000000002', 'Mobile Team', 'Builds the phone apps.', 'a11ce000-0000-4000-8000-000000000001');

INSERT INTO team_members (team_id, user_id, role) VALUES
    ('7ea00000-0000-4000-8000-000000000001', 'a11ce000-0000-4000-8000-000000000001', 'lead'),
    ('7ea00000-0000-4000-8000-000000000001', 'b0b00000-0000-4000-8000-000000000002', 'member'),
    ('7ea00000-0000-4000-8000-000000000001', 'ca401000-0000-4000-8000-000000000003', 'member'),
    ('7ea00000-0000-4000-8000-000000000002', 'ca401000-0000-4000-8000-000000000003', 'lead'),
    ('7ea00000-0000-4000-8000-000000000002', 'b0b00000-0000-4000-8000-000000000002', 'member');
```

### Step 4. Compose: a database and the service
Replace `.env.example` and `docker-compose.yml`. New in the environment file: the admin user and one **password per service role** (all fake).

**File: `.env.example`**
```text
# Disposable local practice only. Never reuse these values for a real system.
GATEWAY_PORT=8000
TASKS_NETWORK=tasksteams-net
POSTGRES_USER=tasks_admin
POSTGRES_PASSWORD=tasks_admin_local_only
POSTGRES_PORT=5432
TEAMS_DB_PASSWORD=teams_app_local_only
TASKS_DB_PASSWORD=tasks_app_local_only
NOTIFICATIONS_DB_PASSWORD=notifications_app_local_only
```
**File: `docker-compose.yml`**: new is the `db` service. It does not use the `*service` anchor because the Postgres image must write its data directory and starts as root before it drops privileges itself. Its port is published on `127.0.0.1` only: the services reach it over the network by the name `db`, and the platform's conformance script (chapter 7) checks that something answers the Postgres protocol on `127.0.0.1:5432`. The volume `pg_data` keeps the data; the two bind mounts give the container the init script and the schema files, read-only. `teams-service` gets its connection string from the environment (the password comes from `.env`) and **waits for the database to be healthy**; its own health check now asks for `/health/ready`, so a service that cannot reach its database is not "healthy".
```yaml
name: code101-ms

# Settings every service container shares (a YAML anchor): read-only file system, no capabilities, no new privileges.
x-service: &service
  restart: unless-stopped
  read_only: true
  tmpfs:
    - /tmp
  cap_drop:
    - ALL
  security_opt:
    - no-new-privileges:true
  networks:
    - tasksteams

services:
  db:
    image: postgres:17-alpine
    environment:
      POSTGRES_USER: ${POSTGRES_USER}
      POSTGRES_PASSWORD: ${POSTGRES_PASSWORD}
      TEAMS_DB_PASSWORD: ${TEAMS_DB_PASSWORD}
      TASKS_DB_PASSWORD: ${TASKS_DB_PASSWORD}
      NOTIFICATIONS_DB_PASSWORD: ${NOTIFICATIONS_DB_PASSWORD}
    ports:
      - "127.0.0.1:${POSTGRES_PORT:-5432}:5432"
    volumes:
      - pg_data:/var/lib/postgresql/data
      - ./db/init:/docker-entrypoint-initdb.d:ro
      - ./db:/schemas:ro
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -h 127.0.0.1 -U $$POSTGRES_USER -d postgres"]
      interval: 3s
      timeout: 3s
      retries: 30
      start_period: 5s
    networks:
      - tasksteams

  teams-service:
    <<: *service
    build:
      context: .
      args:
        SERVICE: TeamsService
    image: code101/ms-teams-service:1.0
    environment:
      ConnectionStrings__Default: "Host=db;Port=5432;Database=teams;Username=teams_app;Password=${TEAMS_DB_PASSWORD};Timeout=5"
    depends_on:
      db:
        condition: service_healthy
    healthcheck:
      test: ["CMD", "wget", "-q", "-O", "/dev/null", "http://127.0.0.1:8080/health/ready"]
      interval: 5s
      timeout: 3s
      retries: 12
      start_period: 5s

  gateway:
    <<: *service
    build:
      context: .
      args:
        SERVICE: Gateway
    image: code101/ms-gateway:1.0
    environment:
      Urls: "http://0.0.0.0:8000"
    ports:
      - "127.0.0.1:${GATEWAY_PORT:-8000}:8000"
    depends_on:
      teams-service:
        condition: service_healthy
    healthcheck:
      test: ["CMD", "wget", "-q", "-O", "/dev/null", "http://127.0.0.1:8000/health/live"]
      interval: 5s
      timeout: 3s
      retries: 12
      start_period: 5s

networks:
  tasksteams:
    name: ${TASKS_NETWORK:-tasksteams-net}

volumes:
  pg_data:
```
`$$POSTGRES_USER` in the health check: Compose turns `$$` into a literal `$`, so the shell **inside** the container expands the variable.

### Step 5. `Kit` grows: data, HTTP helpers, security
Folder: `microservices`. These are the pieces of the monolith's `Common`, `Data` and `Security` folders that every service needs. They are the most reusable code of the capstone, so read them carefully once.

**File: `src/Kit/Kit.csproj`** (adds EF Core and the Npgsql provider)
```xml
<Project Sdk="Microsoft.NET.Sdk">

  <ItemGroup>
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
  </ItemGroup>

  <ItemGroup>
    <Using Include="Microsoft.AspNetCore.Builder" />
    <Using Include="Microsoft.AspNetCore.Hosting" />
    <Using Include="Microsoft.AspNetCore.Http" />
    <Using Include="Microsoft.AspNetCore.Routing" />
    <Using Include="Microsoft.Extensions.Configuration" />
    <Using Include="Microsoft.Extensions.DependencyInjection" />
    <Using Include="Microsoft.Extensions.Hosting" />
    <Using Include="Microsoft.Extensions.Logging" />
  </ItemGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.EntityFrameworkCore" />
    <PackageReference Include="Npgsql.EntityFrameworkCore.PostgreSQL" />
    <PackageReference Include="Npgsql.OpenTelemetry" />
    <PackageReference Include="OpenTelemetry.Extensions.Hosting" />
    <PackageReference Include="OpenTelemetry.Exporter.OpenTelemetryProtocol" />
    <PackageReference Include="OpenTelemetry.Instrumentation.AspNetCore" />
    <PackageReference Include="OpenTelemetry.Instrumentation.Http" />
    <PackageReference Include="OpenTelemetry.Instrumentation.Runtime" />
  </ItemGroup>

</Project>
```

**File: `src/Kit/Data/Entities.cs`**: the four tables every service database has. `OutboxMessage` is "an event to publish", `InboxMessage` is "a message already handled" (chapter 5), `IdempotencyKey` and `AuditEntry` serve the contract.
```csharp
namespace Code101.Kit;

// Plain classes that mirror the tables every service database has. The database owns the schema; EF Core only maps to it.

public interface ICreated
{
    Guid Id { get; }
    DateTimeOffset CreatedAt { get; }
}

// An event written in the same transaction as the change that caused it. A relay publishes it later (chapter 5).
public sealed class OutboxMessage
{
    public long Id { get; set; }
    public Guid MessageId { get; set; }
    public string Type { get; set; } = "";
    public string Payload { get; set; } = "{}";
    public string? TraceParent { get; set; }
    public string? CorrelationId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? PublishedAt { get; set; }
}

// "This consumer already handled this message": the primary key (Consumer, MessageId) makes a second delivery a no-op.
public sealed class InboxMessage
{
    public string Consumer { get; set; } = "";
    public Guid MessageId { get; set; }
    public DateTimeOffset ReceivedAt { get; set; }
}

public sealed class IdempotencyKey
{
    public Guid UserId { get; set; }
    public string Key { get; set; } = "";
    public string RequestHash { get; set; } = "";
    public int? StatusCode { get; set; }
    public string? ResponseBody { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
}

public sealed class AuditEntry
{
    public long Id { get; set; }
    public DateTimeOffset OccurredAt { get; set; }
    public Guid? ActorId { get; set; }
    public string Action { get; set; } = "";
    public string EntityType { get; set; } = "";
    public Guid EntityId { get; set; }
    public string Details { get; set; } = "{}";
}
```

**File: `src/Kit/Data/ServiceDbContext.cs`**: the base of each service's `DbContext`. It maps the shared tables once. `UseSnakeCaseColumns` turns `TraceParent` into `trace_parent` for every property; a service calls it last in `OnModelCreating`.
```csharp
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;

namespace Code101.Kit;

// The base of every service's DbContext: the tables all four databases share (outbox, inbox, idempotency keys, audit log).
public abstract class ServiceDbContext(DbContextOptions options) : DbContext(options)
{
    public DbSet<OutboxMessage> Outbox => Set<OutboxMessage>();
    public DbSet<InboxMessage> Inbox => Set<InboxMessage>();
    public DbSet<IdempotencyKey> IdempotencyKeys => Set<IdempotencyKey>();
    public DbSet<AuditEntry> AuditLog => Set<AuditEntry>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<OutboxMessage>().ToTable("outbox_messages").Property(m => m.Payload).HasColumnType("jsonb");
        model.Entity<OutboxMessage>().Property(m => m.CreatedAt).ValueGeneratedOnAdd();
        model.Entity<InboxMessage>().ToTable("inbox_messages").HasKey(m => new { m.Consumer, m.MessageId });
        model.Entity<InboxMessage>().Property(m => m.ReceivedAt).ValueGeneratedOnAdd();
        model.Entity<IdempotencyKey>().ToTable("idempotency_keys").HasKey(k => new { k.UserId, k.Key });
        model.Entity<IdempotencyKey>().Property(k => k.ResponseBody).HasColumnType("jsonb");
        model.Entity<AuditEntry>().ToTable("audit_log").Property(a => a.Details).HasColumnType("jsonb");
    }
}

public static class ModelBuilderExtensions
{
    private static readonly Regex SnakeCase = new("([a-z0-9])([A-Z])", RegexOptions.Compiled);

    // The tables use snake_case column names. Call this last in OnModelCreating, after every entity is configured.
    public static void UseSnakeCaseColumns(this ModelBuilder model)
    {
        foreach (var property in model.Model.GetEntityTypes().SelectMany(entity => entity.GetProperties()))
        {
            property.SetColumnName(SnakeCase.Replace(property.Name, "$1_$2").ToLowerInvariant());
        }
    }
}
```

**File: `src/Kit/Data/Transactions.cs`**: the heart of a safe write. `BeginWriteAsync` opens a transaction and **tells the audit trigger who acts** with `set_config(..., true)` (the `true` means "until the transaction ends"). `WriteAsync` runs your work inside it and saves what is still pending. `Emit` adds an `OutboxMessage` to the context: because it is saved by the *same* `SaveChanges` and the same transaction as the business change, the change and its event exist together or not at all. It also stores the current `traceparent` and correlation id, which chapter 5 puts on the message.
```csharp
using System.Diagnostics;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Code101.Kit;

public static class DbTransactions
{
    // Starts a transaction and tells the audit trigger who is acting; the setting lasts until the transaction ends.
    public static async Task<IDbContextTransaction> BeginWriteAsync(this ServiceDbContext db, Guid actorId, CancellationToken ct)
    {
        var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlAsync($"SELECT set_config('app.current_user_id', {actorId.ToString()}, true)", ct);
        return transaction;
    }

    // Runs the work inside one transaction. Changes that are still pending (an outbox row added by Emit, for example) are saved before the commit.
    public static async Task<T> WriteAsync<T>(this ServiceDbContext db, Guid actorId, Func<Task<T>> work, CancellationToken ct)
    {
        await using var transaction = await db.BeginWriteAsync(actorId, ct);
        var result = await work();
        if (db.ChangeTracker.HasChanges())
        {
            await db.SaveChangesAsync(ct);
        }
        await transaction.CommitAsync(ct);
        return result;
    }

    // Records an event in the outbox table. It is saved by the same SaveChanges and the same transaction as the business change,
    // so the change and its event exist together or not at all. The current trace and correlation id travel with it.
    public static void Emit(this ServiceDbContext db, string type, object payload) =>
        db.Outbox.Add(new OutboxMessage
        {
            MessageId = Guid.NewGuid(),
            Type = type,
            Payload = JsonSerializer.Serialize(payload, JsonSerializerOptions.Web),
            TraceParent = Activity.Current?.Id,
            CorrelationId = CorrelationContext.Current,
        });
}
```

**File: `src/Kit/Data/Idempotency.cs`**: makes a retried `POST` harmless. The key row is written **in the same transaction** as the new resource. A second request with the same key blocks on the first one's row (the primary key is unique), then finds the stored response and replays it with `Idempotent-Replayed: true`. The same key with a different body is a 422; a key still in use is a 409. A key older than 24 hours counts as new.
```csharp
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace Code101.Kit;

// Idempotency-Key support for the create operations. The key row is written inside the same transaction as the new
// resource, so either both exist or neither does. A second request with the same key waits on the first one's row,
// then finds the stored response and replays it.
public static class Idempotency
{
    public static string? Key(this HttpContext http) => http.Request.Headers["Idempotency-Key"].FirstOrDefault();

    public static async Task<(T Value, bool Replayed)> RunAsync<T>(ServiceDbContext db, HttpContext http, Guid userId, string? key,
        object request, Func<Task<T>> create, CancellationToken ct)
    {
        await using var transaction = await db.BeginWriteAsync(userId, ct);
        if (key is not null)
        {
            var hash = Hash(http, request);
            var stored = await ReserveAsync(db, userId, key, hash, ct);
            if (stored is not null)
            {
                return (JsonSerializer.Deserialize<T>(stored, JsonSerializerOptions.Web)!, true);
            }
            var created = await create();
            if (db.ChangeTracker.HasChanges())
            {
                await db.SaveChangesAsync(ct);
            }
            var body = JsonSerializer.Serialize(created, JsonSerializerOptions.Web);
            await db.Database.ExecuteSqlAsync(
                $"UPDATE idempotency_keys SET status_code = 201, response_body = {body}::jsonb WHERE user_id = {userId} AND key = {key}",
                ct);
            await transaction.CommitAsync(ct);
            return (created, false);
        }
        var value = await create();
        if (db.ChangeTracker.HasChanges())
        {
            await db.SaveChangesAsync(ct);
        }
        await transaction.CommitAsync(ct);
        return (value, false);
    }

    // Returns the stored response body for a replay, or null when this request is the first one with the key.
    private static async Task<string?> ReserveAsync(ServiceDbContext db, Guid userId, string key, string hash, CancellationToken ct)
    {
        if (key.Length is < 8 or > 128)
        {
            throw ProblemException.Unprocessable("The Idempotency-Key must be 8 to 128 characters long.");
        }
        // A key whose 24 hours are over counts as new: the upsert resets it.
        var reserved = await db.Database.ExecuteSqlAsync(
            $"""
             INSERT INTO idempotency_keys (user_id, key, request_hash) VALUES ({userId}, {key}, {hash})
             ON CONFLICT (user_id, key) DO UPDATE
                SET request_hash = EXCLUDED.request_hash, status_code = NULL, response_body = NULL,
                    created_at = now(), expires_at = now() + interval '24 hours'
              WHERE idempotency_keys.expires_at < now()
             """, ct);
        if (reserved == 1)
        {
            return null;
        }
        var row = await db.IdempotencyKeys.AsNoTracking().SingleAsync(k => k.UserId == userId && k.Key == key, ct);
        if (row.RequestHash != hash)
        {
            throw ProblemException.Unprocessable("The Idempotency-Key was already used with a different request.");
        }
        return row.ResponseBody ?? throw ProblemException.Conflict("A request with this Idempotency-Key is still being processed.");
    }

    private static string Hash(HttpContext http, object request)
    {
        var text = $"{http.Request.Method} {http.Request.Path}\n{JsonSerializer.Serialize(request, request.GetType(), JsonSerializerOptions.Web)}";
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    }
}
```

**File: `src/Kit/Data/DbSupport.cs`**: three things every service with a database registers through `AddKitData<TDb>`: the connection string (from configuration, so from the environment), a mapper from database errors to problem details (a unique-key violation is a 409, the stored function's `TS412` is a 412, and so on), and a readiness probe that runs `SELECT 1`.
```csharp
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Code101.Kit;

// Turns a database error into the problem the contract promises.
public sealed class DbErrorMapper : IProblemMapper
{
    // Custom SQLSTATE codes raised by the stored functions in the schema files.
    public const string NotFound = "TS404";
    public const string RuleViolated = "TS409";
    public const string StaleVersion = "TS412";
    public const string InvalidInput = "TS422";

    public ProblemException? Map(Exception exception)
    {
        if (exception is DbUpdateConcurrencyException)
        {
            return ProblemException.PreconditionFailed("The resource changed since you read it. Fetch it again and retry.");
        }
        for (var inner = exception; inner is not null; inner = inner.InnerException)
        {
            if (inner is PostgresException pg)
            {
                return pg.SqlState switch
                {
                    // Our own functions write messages meant for callers; Postgres messages are not shown.
                    NotFound => new ProblemException(StatusCodes.Status404NotFound, pg.MessageText),
                    RuleViolated => ProblemException.Conflict(pg.MessageText),
                    StaleVersion => ProblemException.PreconditionFailed(pg.MessageText),
                    InvalidInput => ProblemException.Unprocessable(pg.MessageText),
                    PostgresErrorCodes.UniqueViolation => ProblemException.Conflict("A resource with the same name or key already exists."),
                    PostgresErrorCodes.ForeignKeyViolation => ProblemException.Unprocessable("A referenced resource does not exist."),
                    PostgresErrorCodes.CheckViolation => ProblemException.Unprocessable("A value breaks a rule of the database."),
                    _ => null,
                };
            }
        }
        return null;
    }
}

// Ready means the database answers.
public sealed class DbReadinessProbe<TDb>(TDb db) : IReadinessProbe where TDb : ServiceDbContext
{
    public string Name => "database";

    public async Task<bool> CheckAsync(CancellationToken ct)
    {
        await db.Database.ExecuteSqlAsync($"SELECT 1", ct);
        return true;
    }
}

public static class DataSetup
{
    // The database of one service: its connection string (a secret, from the environment), the error mapping and the readiness probe.
    public static IServiceCollection AddKitData<TDb>(this IServiceCollection services, IConfiguration configuration)
        where TDb : ServiceDbContext
    {
        services.AddDbContext<TDb>(options => options.UseNpgsql(configuration.GetConnectionString("Default")));
        services.AddSingleton<IProblemMapper, DbErrorMapper>();
        services.AddScoped<IReadinessProbe, DbReadinessProbe<TDb>>();
        return services;
    }
}
```

**File: `src/Kit/Data/Like.cs`**: builds `LIKE` patterns from user text and escapes `%` and `_`, so a search for `50%` is not a wildcard.
```csharp
namespace Code101.Kit;

// Builds LIKE patterns from user text. Without escaping, a user could type % or _ and match more than they should.
// Pass EscapeChar as the third argument of EF.Functions.ILike, or the database ignores the backslashes.
public static class Like
{
    public const string EscapeChar = "\\";

    private static string Escape(string text) =>
        text.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

    public static string Prefix(string text) => Escape(text) + "%";

    public static string Contains(string text) => "%" + Escape(text) + "%";
}
```

**File: `src/Kit/Data/AuditEndpoint.cs`**: `GET /v1/audit-log`, written once for every service. Each service answers for the audit rows **in its own database**; the gateway sends the request to the owner of the `entityType` (chapter 1's route file). Admin role and scope `tasks:admin` are required.
```csharp
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace Code101.Kit;

public sealed record AuditQuery(string? EntityType, Guid? EntityId, Guid? ActorId, DateTimeOffset? From, DateTimeOffset? To, int? Limit, string? Cursor);

public sealed record AuditEntryDto(long Id, DateTimeOffset OccurredAt, Guid? ActorId, string Action, string EntityType, Guid EntityId, JsonElement Details);

public static class AuditEndpoint
{
    private static readonly string[] AllEntityTypes = ["team", "member", "project", "task", "comment"];

    // GET /v1/audit-log (admin): newest first. The triggers wrote these rows; the API never writes them.
    // Each service answers for the rows in its own database; the gateway sends the request to the owner of the entityType.
    public static IEndpointRouteBuilder MapKitAudit<TDb>(this IEndpointRouteBuilder app) where TDb : ServiceDbContext
    {
        app.MapGet("/v1/audit-log", async ([AsParameters] AuditQuery q, TDb db, CancellationToken ct) =>
        {
            var limit = Paging.CheckLimit(q.Limit);
            if (q.EntityType is not null && !AllEntityTypes.Contains(q.EntityType))
            {
                throw ProblemException.BadRequest("entityType is not one of the allowed values.");
            }
            var query = db.AuditLog.AsNoTracking().AsQueryable();
            if (q.EntityType is not null)
            {
                query = query.Where(a => a.EntityType == q.EntityType);
            }
            if (q.EntityId is { } entityId)
            {
                query = query.Where(a => a.EntityId == entityId);
            }
            if (q.ActorId is { } actorId)
            {
                query = query.Where(a => a.ActorId == actorId);
            }
            if (q.From is { } from)
            {
                query = query.Where(a => a.OccurredAt >= from);
            }
            if (q.To is { } to)
            {
                query = query.Where(a => a.OccurredAt < to);
            }
            if (q.Cursor is not null)
            {
                if (!long.TryParse(Paging.Decode(q.Cursor).Id, out var before))
                {
                    throw ProblemException.BadRequest("The cursor is not valid.");
                }
                query = query.Where(a => a.Id < before);
            }
            var page = await Paging.ToPageAsync(query.OrderByDescending(a => a.Id), limit,
                a => Paging.Encode(null, a.Id.ToString()),
                a => new AuditEntryDto(a.Id, a.OccurredAt, a.ActorId, a.Action, a.EntityType, a.EntityId,
                    JsonDocument.Parse(a.Details).RootElement.Clone()), ct);
            return Results.Ok(page);
        }).RequireAuthorization(AccessPolicies.AdminOnly);
        return app;
    }
}
```

**File: `src/Kit/Http/ETags.cs`**: a strong ETag is the **quoted row version** (`"3"`); the database trigger increments it only when a column really changes. `If-Match` missing is 428; not a quoted number is 400; a different version is 412.
```csharp
using System.Globalization;

namespace Code101.Kit;

// A strong ETag is the quoted row version, for example "3". If-Match carries the version the client last saw.
public static class ETags
{
    public static string Format(int version) => $"\"{version}\"";

    public static void Set(HttpContext context, int version) => context.Response.Headers.ETag = Format(version);

    // Missing header: 428. Anything that is not a quoted number: 400.
    public static int RequireIfMatch(string? ifMatch)
    {
        if (string.IsNullOrWhiteSpace(ifMatch))
        {
            throw ProblemException.PreconditionRequired();
        }
        var text = ifMatch.Trim();
        if (text.Length > 2 && text[0] == '"' && text[^1] == '"'
            && int.TryParse(text.AsSpan(1, text.Length - 2), NumberStyles.None, CultureInfo.InvariantCulture, out var version))
        {
            return version;
        }
        throw ProblemException.BadRequest("If-Match must be an ETag from this API, for example \"3\".");
    }

    public static void EnsureCurrent(int current, int expected, string what)
    {
        if (current != expected)
        {
            throw ProblemException.PreconditionFailed($"The {what} changed since you read it (current version {current}).");
        }
    }

    // True when the client already holds this version (If-None-Match), so the server can answer 304.
    public static bool IsNotModified(string? ifNoneMatch, int version) =>
        ifNoneMatch is not null && ifNoneMatch.Split(',').Any(tag => tag.Trim() == Format(version));
}
```

**File: `src/Kit/Http/Optional.cs`**: JSON Merge Patch (RFC 7396) must tell "field absent" (keep it) from "field is `null`" (clear it). A plain `string?` cannot, so PATCH request classes use `Optional<T>`: `IsSet` is true when the field was in the JSON.
```csharp
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Code101.Kit;

// JSON Merge Patch (RFC 7396) must tell "field absent" (leave it) from "field is null" (clear it).
// A plain nullable property cannot, so PATCH requests use Optional<T>: IsSet is true when the field was in the JSON.
[JsonConverter(typeof(OptionalConverterFactory))]
public readonly record struct Optional<T>(T? Value, bool IsSet);

public sealed class OptionalConverterFactory : JsonConverterFactory
{
    public override bool CanConvert(Type type) => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Optional<>);

    public override JsonConverter CreateConverter(Type type, JsonSerializerOptions options) =>
        (JsonConverter)Activator.CreateInstance(typeof(OptionalConverter<>).MakeGenericType(type.GetGenericArguments()[0]))!;

    private sealed class OptionalConverter<T> : JsonConverter<Optional<T>>
    {
        public override Optional<T> Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options) =>
            new(JsonSerializer.Deserialize<T>(ref reader, options), true);

        public override void Write(Utf8JsonWriter writer, Optional<T> value, JsonSerializerOptions options) =>
            JsonSerializer.Serialize(writer, value.Value, options);
    }
}
```

**File: `src/Kit/Http/Paging.cs`**: **keyset** pagination. The cursor is an opaque base64url string holding the sort value and the id of the last row; the next page asks for "rows after that one", which stays correct while rows are inserted (offset paging would skip or repeat rows). `ToPageAsync` reads `limit + 1` rows: the extra row only tells whether another page exists.
```csharp
using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;

namespace Code101.Kit;

public sealed record PageInfo(int Limit, string? NextCursor);

public sealed record Paged<T>(IReadOnlyList<T> Items, PageInfo Page);

// What a cursor holds: the sort value of the last item (when the sort has one) and its id.
public sealed record CursorData(string? Value, string Id);

// Keyset pagination: "give me the rows after the last one you saw", which stays stable while rows are added.
public static class Paging
{
    public const int DefaultLimit = 25;
    public const int MaxLimit = 100;

    public static int CheckLimit(int? limit) => limit switch
    {
        null => DefaultLimit,
        >= 1 and <= MaxLimit => limit.Value,
        _ => throw ProblemException.BadRequest($"limit must be between 1 and {MaxLimit}."),
    };

    // sort is "-createdAt" (the default), "createdAt", or any value in extra.
    public static string CheckSort(string? sort, params string[] extra)
    {
        sort ??= "-createdAt";
        return sort is "-createdAt" or "createdAt" || extra.Contains(sort)
            ? sort
            : throw ProblemException.BadRequest("sort is not one of the allowed values.");
    }

    public static string Encode(string? value, string id) =>
        WebEncoders.Base64UrlEncode(JsonSerializer.SerializeToUtf8Bytes(new CursorData(value, id), JsonSerializerOptions.Web));

    public static CursorData Decode(string cursor)
    {
        try
        {
            var data = JsonSerializer.Deserialize<CursorData>(WebEncoders.Base64UrlDecode(cursor), JsonSerializerOptions.Web);
            return data is { Id.Length: > 0 } ? data : throw new FormatException();
        }
        catch (Exception ex) when (ex is FormatException or JsonException)
        {
            throw ProblemException.BadRequest("The cursor is not valid.");
        }
    }

    public static string FormatTime(DateTimeOffset value) => value.UtcDateTime.ToString("O", CultureInfo.InvariantCulture);

    public static string CreatedCursor(DateTimeOffset createdAt, Guid id) => Encode(FormatTime(createdAt), id.ToString());

    public static DateTimeOffset ParseTime(string? value) =>
        DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var time)
            ? time
            : throw ProblemException.BadRequest("The cursor is not valid.");

    public static Guid ParseId(string id) =>
        Guid.TryParse(id, out var guid) ? guid : throw ProblemException.BadRequest("The cursor is not valid.");

    // Rows after the cursor in createdAt order, ties broken by id.
    public static IQueryable<T> AfterCreatedCursor<T>(this IQueryable<T> query, string? cursor, bool descending)
        where T : class, ICreated
    {
        if (cursor is null)
        {
            return query;
        }
        var data = Decode(cursor);
        var at = ParseTime(data.Value);
        var id = ParseId(data.Id);
        return descending
            ? query.Where(x => x.CreatedAt < at || (x.CreatedAt == at && x.Id.CompareTo(id) < 0))
            : query.Where(x => x.CreatedAt > at || (x.CreatedAt == at && x.Id.CompareTo(id) > 0));
    }

    public static IOrderedQueryable<T> OrderByCreated<T>(this IQueryable<T> query, bool descending)
        where T : class, ICreated =>
        descending
            ? query.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
            : query.OrderBy(x => x.CreatedAt).ThenBy(x => x.Id);

    // Reads limit + 1 rows: the extra row only tells us whether another page exists.
    public static async Task<Paged<TDto>> ToPageAsync<TRow, TDto>(IQueryable<TRow> ordered, int limit,
        Func<TRow, string> cursorOf, Func<TRow, TDto> map, CancellationToken ct)
    {
        var rows = await ordered.Take(limit + 1).ToListAsync(ct);
        var next = rows.Count > limit ? cursorOf(rows[limit - 1]) : null;
        return new Paged<TDto>(rows.Take(limit).Select(map).ToList(), new PageInfo(limit, next));
    }

    public static Task<Paged<T>> ToPageAsync<T>(IQueryable<T> ordered, int limit, Func<T, string> cursorOf,
        CancellationToken ct) =>
        ToPageAsync(ordered, limit, cursorOf, row => row, ct);
}
```

**File: `src/Kit/Http/ResponseHeaders.cs`**: `Location`, `ETag` and `Idempotent-Replayed` for a create. Behind the gateway a service sees the *gateway's* address, so the public host comes from `X-Forwarded-Host` and `X-Forwarded-Proto`, which YARP adds. (Nothing outside the Docker network can reach a service to forge them.)
```csharp
namespace Code101.Kit;

public static class ResponseHeaders
{
    // Sets Location and, for versioned resources, ETag; adds Idempotent-Replayed when the answer is a replay.
    // Behind the gateway the service sees the gateway's address, so the public host comes from the X-Forwarded headers
    // (set by the proxy; nothing outside the Docker network can reach a service to forge them).
    public static void Created(HttpContext http, string path, int? version, bool replayed)
    {
        var host = http.Request.Headers["X-Forwarded-Host"].FirstOrDefault() ?? http.Request.Host.Value;
        var scheme = http.Request.Headers["X-Forwarded-Proto"].FirstOrDefault() ?? http.Request.Scheme;
        http.Response.Headers.Location = $"{scheme}://{host}{path}";
        if (version is { } v)
        {
            ETags.Set(http, v);
        }
        if (replayed)
        {
            http.Response.Headers["Idempotent-Replayed"] = "true";
        }
    }
}
```

**File: `src/Kit/Http/Bodies.cs`**: reads the JSON body ourselves, strictly: an unknown field or a wrong type is a **400**, never silently ignored (OWASP API3). `Validator` collects field errors and throws one 422 with `errors[]`, each with a JSON Pointer such as `/name`.
```csharp
using System.Text.Json;

namespace Code101.Kit;

public static class Bodies
{
    // Strict: a field the request class does not know is an error, not something to ignore (OWASP API3).
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow,
    };

    // Reads the request body ourselves instead of using the framework's binding, so a PATCH with the
    // content type application/merge-patch+json and every error case behave the same way.
    public static async Task<T> ReadAsync<T>(HttpContext http) where T : class
    {
        try
        {
            var body = await JsonSerializer.DeserializeAsync<T>(http.Request.Body, Options, http.RequestAborted);
            return body ?? throw ProblemException.BadRequest("The request body is required.");
        }
        catch (JsonException)
        {
            throw ProblemException.BadRequest(
                "The request could not be read: the JSON is malformed, or a field is unknown or has the wrong type.");
        }
    }
}

// Collects field errors and throws one 422 with errors[] (JSON Pointers) at the end.
public sealed class Validator
{
    private readonly List<FieldError> _errors = [];

    public Validator Check(bool valid, string pointer, string detail)
    {
        if (!valid)
        {
            _errors.Add(new FieldError(pointer, detail));
        }
        return this;
    }

    public void ThrowIfInvalid()
    {
        if (_errors.Count > 0)
        {
            throw ProblemException.Invalid(_errors);
        }
    }
}
```

**File: `src/Kit/Security/CurrentUser.cs`**: the caller as read from the token's claims: id (`sub`), username, e-mail, display name, **realm roles** (Keycloak puts them in the JSON claim `realm_access`) and **scopes** (the space-separated claim `scope`). It does not care whether the claims came from a real token or from the stand-in below, which is why chapter 4 changes almost nothing here.
```csharp
using System.Security.Claims;
using System.Text.Json;

namespace Code101.Kit;

// The caller, read from the claims of the access token (or of the stand-in identity in chapters 2 and 3).
public sealed class CurrentUser
{
    public Guid Id { get; private init; }
    public string Username { get; private init; } = "";
    public string? Email { get; private init; }
    public string? DisplayName { get; private init; }
    public IReadOnlySet<string> Roles { get; private init; } = new HashSet<string>();
    public IReadOnlySet<string> Scopes { get; private init; } = new HashSet<string>();

    public bool IsAdmin => Roles.Contains("admin");

    public static CurrentUser From(ClaimsPrincipal principal)
    {
        var subject = principal.FindFirstValue("sub");
        return new CurrentUser
        {
            Id = Guid.TryParse(subject, out var id) ? id : Guid.Empty,
            Username = principal.FindFirstValue("preferred_username") ?? subject ?? "",
            Email = principal.FindFirstValue("email"),
            DisplayName = principal.FindFirstValue("name"),
            Roles = RealmRoles(principal.FindFirstValue("realm_access")),
            Scopes = (principal.FindFirstValue("scope") ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet(),
        };
    }

    // Keycloak puts realm roles in the claim realm_access, a JSON object: {"roles":["admin"]}.
    private static HashSet<string> RealmRoles(string? realmAccess)
    {
        var roles = new HashSet<string>();
        if (string.IsNullOrEmpty(realmAccess))
        {
            return roles;
        }
        using var document = JsonDocument.Parse(realmAccess);
        if (document.RootElement.TryGetProperty("roles", out var list) && list.ValueKind == JsonValueKind.Array)
        {
            foreach (var role in list.EnumerateArray())
            {
                if (role.GetString() is { } name)
                {
                    roles.Add(name);
                }
            }
        }
        return roles;
    }
}
```

**File: `src/Kit/Security/AccessPolicies.cs`**: four named policies. **Effective permission is the intersection of scope and role**: `AdminWrite` needs the scope `tasks:write` *and* the role `admin`; `AdminOnly` needs `tasks:admin` *and* `admin`. `ProblemAuthorizationHandler` writes a 403 problem that names what was missing. `AddKitAuthorization` registers all of it and the per-request `CurrentUser`.
```csharp
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;

namespace Code101.Kit;

// Names of the authorization policies. Effective permission is the intersection of the token's scope and the user's role.
public static class AccessPolicies
{
    public const string Read = "TasksRead";
    public const string Write = "TasksWrite";
    public const string AdminWrite = "AdminWrite";
    public const string AdminOnly = "AdminOnly";

    public static void Add(AuthorizationOptions options)
    {
        options.AddPolicy(Read, p => p.RequireAuthenticatedUser().AddRequirements(new TokenRequirement("tasks:read")));
        options.AddPolicy(Write, p => p.RequireAuthenticatedUser().AddRequirements(new TokenRequirement("tasks:write")));
        options.AddPolicy(AdminWrite,
            p => p.RequireAuthenticatedUser().AddRequirements(new TokenRequirement("tasks:write", "admin")));
        options.AddPolicy(AdminOnly,
            p => p.RequireAuthenticatedUser().AddRequirements(new TokenRequirement("tasks:admin", "admin")));
    }
}

public sealed record TokenRequirement(string Scope, string? Role = null) : IAuthorizationRequirement;

public sealed class TokenRequirementHandler : AuthorizationHandler<TokenRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, TokenRequirement requirement)
    {
        var user = CurrentUser.From(context.User);
        if (!user.Scopes.Contains(requirement.Scope))
        {
            context.Fail(new AuthorizationFailureReason(this, $"The scope '{requirement.Scope}' is required."));
        }
        else if (requirement.Role is not null && !user.Roles.Contains(requirement.Role))
        {
            context.Fail(new AuthorizationFailureReason(this, $"The '{requirement.Role}' role is required."));
        }
        else
        {
            context.Succeed(requirement);
        }
        return Task.CompletedTask;
    }
}

// Writes the 403 as a problem that says which scope or role was missing. A 401 is left to the default handler,
// which asks the authentication scheme to challenge.
public sealed class ProblemAuthorizationHandler(ILogger<ProblemAuthorizationHandler> logger) : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _default = new();

    public async Task HandleAsync(RequestDelegate next, HttpContext context, AuthorizationPolicy policy,
        PolicyAuthorizationResult result)
    {
        if (result.Forbidden)
        {
            var reason = result.AuthorizationFailure?.FailureReasons.FirstOrDefault()?.Message
                         ?? "You are not allowed to do this.";
            logger.LogWarning("Access denied for user {UserId} on {Method} {Path}: {Reason}",
                context.User.FindFirstValue("sub"), context.Request.Method, context.Request.Path.Value, reason);
            await ProblemResponses.WriteAsync(context, StatusCodes.Status403Forbidden, reason);
            return;
        }
        await _default.HandleAsync(next, context, policy, result);
    }
}

public static class SecuritySetup
{
    // Policies, the current user (read from the claims of the request) and the 403 writer.
    public static IServiceCollection AddKitAuthorization(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        // The user may be missing when the object is built outside a request, so fall back to an empty principal.
        services.AddScoped(sp =>
            CurrentUser.From(sp.GetRequiredService<IHttpContextAccessor>().HttpContext?.User ?? new ClaimsPrincipal()));
        services.AddAuthorization(AccessPolicies.Add);
        services.AddSingleton<IAuthorizationHandler, TokenRequirementHandler>();
        services.AddSingleton<IAuthorizationMiddlewareResultHandler, ProblemAuthorizationHandler>();
        return services;
    }
}
```

**File: `src/Kit/Security/DevStandInAuth.cs`**: **a stand-in, and a dangerous one.** It authenticates anyone who sends `X-Dev-User: alice` (or bob, carol) and gives them the matching claims, with the same ids as the platform's users. That is exactly what you must never ship, because any client can forge a header. It exists so chapters 2 and 3 can be tried without Keycloak; **chapter 4 deletes this file**. When a request has no header, the handler writes a 401 problem with a `WWW-Authenticate` challenge.
```csharp
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Code101.Kit;

// A STAND-IN for sign-in, used only in chapters 2 and 3 so the services can be tried before Keycloak is wired in (chapter 4).
// It trusts a header, which anyone can forge: it must never run in a real system, and chapter 4 deletes it.
public sealed class DevStandInHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string Scheme = "DevStandIn";
    public const string Header = "X-Dev-User";

    // The same ids as the platform's seed data and Keycloak realm.
    private static readonly Dictionary<string, (string Id, string Name, string Role)> Users = new()
    {
        ["alice"] = ("a11ce000-0000-4000-8000-000000000001", "Alice Admin", "admin"),
        ["bob"] = ("b0b00000-0000-4000-8000-000000000002", "Bob Member", "member"),
        ["carol"] = ("ca401000-0000-4000-8000-000000000003", "Carol Member", "member"),
    };

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(Header, out var values) || !Users.TryGetValue(values.ToString(), out var user))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }
        var username = values.ToString();
        var claims = new[]
        {
            new Claim("sub", user.Id),
            new Claim("preferred_username", username),
            new Claim("name", user.Name),
            new Claim("email", $"{username}@tasksteams.test"),
            new Claim("realm_access", $"{{\"roles\":[\"{user.Role}\"]}}"),
            new Claim("scope", "openid tasks:read tasks:write tasks:admin"),
        };
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(new ClaimsIdentity(claims, Scheme)), Scheme);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }

    protected override async Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.Headers.WWWAuthenticate = "Bearer realm=\"tasksteams\"";
        await ProblemResponses.WriteAsync(Context, StatusCodes.Status401Unauthorized,
            "A sign-in is required. Chapters 2 and 3 accept the header X-Dev-User: alice, bob or carol.");
    }
}

public static class DevStandInSetup
{
    public static IServiceCollection AddDevStandIn(this IServiceCollection services)
    {
        services.AddAuthentication(DevStandInHandler.Scheme)
            .AddScheme<AuthenticationSchemeOptions, DevStandInHandler>(DevStandInHandler.Scheme, null);
        return services;
    }
}
```

### Step 6. The service's data layer
**File: `src/TeamsService/Data/Entities.cs`**: mirrors `teams.sql`. `Team.DeletingSince` is the "being deleted" marker; the extension `Visible()` is the one place that says "a team being deleted does not exist for readers".
```csharp
using Code101.Kit;

namespace Code101.TeamsService.Data;

// Plain classes that mirror the tables in db/teams.sql. The database owns the schema; EF Core only maps to it.

public sealed class User
{
    public Guid Id { get; set; }
    public string Username { get; set; } = "";
    public string Email { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed class Team : ICreated
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public Guid CreatedBy { get; set; }

    // Set while a deletion saga runs (chapter 6): the team is invisible to every read from that moment.
    public DateTimeOffset? DeletingSince { get; set; }
    public int Version { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public List<TeamMember> Members { get; set; } = [];
}

public sealed class TeamMember
{
    public Guid TeamId { get; set; }
    public Guid UserId { get; set; }
    public string Role { get; set; } = "member";
    public DateTimeOffset JoinedAt { get; set; }
    public Team? Team { get; set; }
    public User? User { get; set; }
}

public static class TeamQueries
{
    // A team that is being deleted does not exist for readers.
    public static IQueryable<Team> Visible(this IQueryable<Team> teams) => teams.Where(t => t.DeletingSince == null);
}
```

**File: `src/TeamsService/Data/TeamsDbContext.cs`**: maps the tables. `Version` is the **concurrency token**: EF adds `WHERE version = @expected` to updates, so a stale update changes zero rows (`DbUpdateConcurrencyException`, mapped to 412). Columns the database fills (defaults and triggers) are marked `ValueGeneratedOn...` so EF reads them back instead of sending its own.
```csharp
using Code101.Kit;
using Microsoft.EntityFrameworkCore;

namespace Code101.TeamsService.Data;

public sealed class TeamsDbContext(DbContextOptions<TeamsDbContext> options) : ServiceDbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<TeamMember> TeamMembers => Set<TeamMember>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        base.OnModelCreating(model);

        model.Entity<User>().ToTable("users");
        model.Entity<Team>().ToTable("teams");
        model.Entity<TeamMember>().ToTable("team_members").HasKey(m => new { m.TeamId, m.UserId });

        // Columns the database fills in (defaults and triggers). EF Core leaves them out of INSERT and UPDATE and reads the result back.
        // Version is also the concurrency token: UPDATE ... WHERE version = <the version the client saw>.
        model.Entity<Team>().Property(t => t.Version).IsConcurrencyToken().ValueGeneratedOnAddOrUpdate();
        model.Entity<Team>().Property(t => t.CreatedAt).ValueGeneratedOnAdd();
        model.Entity<Team>().Property(t => t.UpdatedAt).ValueGeneratedOnAddOrUpdate();
        model.Entity<TeamMember>().Property(m => m.JoinedAt).ValueGeneratedOnAdd();

        model.UseSnakeCaseColumns();
    }
}
```

**File: `src/TeamsService/Data/Dtos.cs`**: the response records, named after the OpenAPI schemas, and `Projections`: mappings written as **expression trees** so EF translates them into a `SELECT` of just those columns. `MembershipReply` is the internal call's answer.
```csharp
using System.Linq.Expressions;

namespace Code101.TeamsService.Data;

public sealed record UserSummaryDto(Guid Id, string Username, string DisplayName);

public sealed record MemberDto(Guid UserId, string Username, string DisplayName, string Role, DateTimeOffset JoinedAt);

public sealed record TeamDto(
    Guid Id,
    string Name,
    string Description,
    int MemberCount,
    Guid CreatedBy,
    int Version,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record MeTeamDto(Guid TeamId, string Name, string Role);

public sealed record MeDto(
    Guid Id,
    string Username,
    string Email,
    string DisplayName,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Scopes,
    IReadOnlyList<MeTeamDto> Teams);

// The answer of the internal membership call (not part of the public contract).
public sealed record MembershipReply(Guid TeamId, string TeamName, Guid UserId, string? Role);

// Entity to DTO mappings written as expression trees, so EF Core turns them into a SELECT of just those columns.
public static class Projections
{
    public static readonly Expression<Func<Team, TeamDto>> ToTeam = t =>
        new TeamDto(t.Id, t.Name, t.Description, t.Members.Count, t.CreatedBy, t.Version, t.CreatedAt, t.UpdatedAt);

    public static readonly Expression<Func<TeamMember, MemberDto>> ToMember = m =>
        new MemberDto(m.UserId, m.User!.Username, m.User.DisplayName, m.Role, m.JoinedAt);

    public static readonly Expression<Func<User, UserSummaryDto>> ToUser = u =>
        new UserSummaryDto(u.Id, u.Username, u.DisplayName);
}
```

**File: `src/TeamsService/Messaging/Events.cs`**: the three events this chapter records. Each record **is** the JSON payload of the event with the same name in the [event catalog](../../TDD.md) (`TeamCreated` is the body of `team.created`).
```csharp
namespace Code101.TeamsService.Messaging;

// What teams-service tells the rest of the system. The records are the payload of the event of the same name (TDD section 6.1).
// Chapter 2 only records them in the outbox table; chapter 5 publishes them.
public sealed record TeamCreated(Guid TeamId, string Name, Guid CreatedBy);

public sealed record MemberUpserted(Guid TeamId, string TeamName, Guid UserId, string Role, Guid AddedBy);

public sealed record MemberRemoved(Guid TeamId, Guid UserId);
```

### Step 7. Access rules and endpoints
**File: `src/TeamsService/Access/TeamAccess.cs`**: object-level authorization with **one query**, because here the data is local: a non-member (not an admin) gets **404** for the team (so ids cannot be probed), a member who may not change it gets **403**. In chapter 3 the same job needs a replica; compare then.
```csharp
using Code101.Kit;
using Code101.TeamsService.Data;
using Microsoft.EntityFrameworkCore;

namespace Code101.TeamsService.Access;

public enum TeamLevel
{
    Member,
    Lead,
}

// Object-level authorization. A user who cannot see a team gets 404 for everything in it, so ids cannot be probed;
// a member who may see it but not change it gets 403. Admins may do everything. Here the data is local, so one query is enough.
public sealed class TeamAccess(TeamsDbContext db, CurrentUser user)
{
    public async Task RequireTeamAsync(Guid teamId, TeamLevel level, CancellationToken ct)
    {
        var found = await db.Teams.Visible()
            .Where(t => t.Id == teamId)
            .Select(t => new { Role = t.Members.Where(m => m.UserId == user.Id).Select(m => m.Role).FirstOrDefault() })
            .SingleOrDefaultAsync(ct);
        if (found is null || (found.Role is null && !user.IsAdmin))
        {
            throw ProblemException.NotFound("Team");
        }
        if (level == TeamLevel.Lead && !user.IsAdmin && found.Role != "lead")
        {
            throw ProblemException.Forbidden("Only a team lead or an admin can do this.");
        }
    }
}
```
**File: `src/TeamsService/Access/UserProvisioningMiddleware.cs`**: the first time a signed-in user calls the service, it creates their `users` row (`ON CONFLICT DO NOTHING`), so a new Keycloak user can be added to a team. An in-memory set avoids repeating the insert.
```csharp
using System.Collections.Concurrent;
using Code101.Kit;
using Code101.TeamsService.Data;
using Microsoft.EntityFrameworkCore;

namespace Code101.TeamsService.Access;

// Creates the users row the first time a signed-in user calls the API. Rows made for the three seed users already exist.
// The identity provider owns who a user is; this service keeps the small copy that memberships point at.
public sealed class UserProvisioningMiddleware(RequestDelegate next)
{
    private static readonly ConcurrentDictionary<Guid, bool> Known = new();

    public async Task InvokeAsync(HttpContext context, TeamsDbContext db, CurrentUser user)
    {
        if (context.User.Identity?.IsAuthenticated == true && user.Id != Guid.Empty && !Known.ContainsKey(user.Id))
        {
            var username = Truncate(user.Username, 100);
            var email = user.Email ?? $"{user.Id}@users.invalid";
            var displayName = Truncate(user.DisplayName ?? user.Username, 120);
            await db.Database.ExecuteSqlAsync(
                $"""
                 INSERT INTO users (id, username, email, display_name)
                 VALUES ({user.Id}, {username}, {email}, {displayName})
                 ON CONFLICT DO NOTHING
                 """, context.RequestAborted);
            Known[user.Id] = true;
        }
        await next(context);
    }

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];
}
```

**File: `src/TeamsService/Endpoints/PlatformEndpoints.cs`**: `GET /v1/me` and `GET /v1/users`. Endpoints are static classes with a `Map...` method: a handler is an ordinary method whose parameters (route values, `[AsParameters]` query records, services, the `CancellationToken`) the framework fills in. `.RequireAuthorization(policy)` is where the scope and role rule is attached.
```csharp
using Code101.Kit;
using Code101.TeamsService.Data;
using Microsoft.EntityFrameworkCore;

namespace Code101.TeamsService.Endpoints;

public sealed record ListUsersQuery(string? Q, int? Limit, string? Cursor);

public static class PlatformEndpoints
{
    public static IEndpointRouteBuilder MapPlatform(this IEndpointRouteBuilder app)
    {
        app.MapGet("/v1/me", MeAsync).RequireAuthorization(AccessPolicies.Read);
        app.MapGet("/v1/users", ListUsersAsync).RequireAuthorization(AccessPolicies.Read);
        return app;
    }

    // GET /v1/me: who is calling, with the roles and scopes of the token and the teams the user belongs to.
    private static async Task<IResult> MeAsync(TeamsDbContext db, CurrentUser user, CancellationToken ct)
    {
        var row = await db.Users.AsNoTracking()
            .Where(u => u.Id == user.Id)
            .Select(u => new { u.Username, u.Email, u.DisplayName })
            .SingleAsync(ct);
        var teams = await db.TeamMembers.AsNoTracking()
            .Where(m => m.UserId == user.Id && m.Team!.DeletingSince == null)
            .OrderBy(m => m.Team!.Name)
            .Select(m => new MeTeamDto(m.TeamId, m.Team!.Name, m.Role))
            .ToListAsync(ct);
        var roles = user.Roles.Where(role => role is "admin" or "member").Order().ToList();
        return Results.Ok(new MeDto(user.Id, row.Username, row.Email, row.DisplayName, roles, user.Scopes.Order().ToList(), teams));
    }

    // GET /v1/users: find users, for example to add a team member. Ordered by id, so the cursor is just the last id.
    private static async Task<IResult> ListUsersAsync([AsParameters] ListUsersQuery q, TeamsDbContext db, CancellationToken ct)
    {
        var limit = Paging.CheckLimit(q.Limit);
        var query = db.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q.Q))
        {
            var pattern = Like.Prefix(q.Q.Trim());
            query = query.Where(u => EF.Functions.ILike(u.Username, pattern, Like.EscapeChar)
                                     || EF.Functions.ILike(u.DisplayName, pattern, Like.EscapeChar));
        }
        if (q.Cursor is not null)
        {
            var after = Paging.ParseId(Paging.Decode(q.Cursor).Id);
            query = query.Where(u => u.Id.CompareTo(after) > 0);
        }
        var page = await Paging.ToPageAsync(query.OrderBy(u => u.Id).Select(Projections.ToUser), limit,
            u => Paging.Encode(null, u.Id.ToString()), ct);
        return Results.Ok(page);
    }
}
```

**File: `src/TeamsService/Endpoints/TeamEndpoints.cs`**: four team operations. Read `CreateAsync` slowly: validate, then `Idempotency.RunAsync` opens one transaction in which `create_team` (the stored function: team plus first lead) runs, **two events are recorded** (`team.created`, `member.upserted`), and the finished DTO is read back. If anything fails, nothing is stored, neither the team nor its events. `UpdateAsync` shows the order of checks the contract fixes: 404 or 403 first, then 428 for a missing `If-Match`, then body validation (422), then 412 for a stale version.
```csharp
using Code101.Kit;
using Code101.TeamsService.Access;
using Code101.TeamsService.Data;
using Code101.TeamsService.Messaging;
using Microsoft.EntityFrameworkCore;

namespace Code101.TeamsService.Endpoints;

public sealed record ListTeamsQuery(string? Q, string? Sort, int? Limit, string? Cursor);

public sealed class CreateTeamRequest
{
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public Guid? LeadUserId { get; set; }
}

public sealed class UpdateTeamRequest
{
    public Optional<string> Name { get; set; }
    public Optional<string> Description { get; set; }
}

public static class TeamEndpoints
{
    public static IEndpointRouteBuilder MapTeams(this IEndpointRouteBuilder app)
    {
        var teams = app.MapGroup("/v1/teams");
        teams.MapGet("", ListAsync).RequireAuthorization(AccessPolicies.Read);
        teams.MapPost("", CreateAsync).RequireAuthorization(AccessPolicies.AdminWrite);
        teams.MapGet("/{teamId}", GetAsync).RequireAuthorization(AccessPolicies.Read);
        teams.MapPatch("/{teamId}", UpdateAsync).RequireAuthorization(AccessPolicies.Write);
        teams.MapDelete("/{teamId}", DeleteTeamEndpoint.HandleAsync).RequireAuthorization(AccessPolicies.AdminOnly);
        return app;
    }

    // GET /v1/teams: the caller's teams (admins see every team), filtered by name prefix and paged by cursor.
    private static async Task<IResult> ListAsync([AsParameters] ListTeamsQuery q, TeamsDbContext db, CurrentUser user, CancellationToken ct)
    {
        var limit = Paging.CheckLimit(q.Limit);
        var descending = Paging.CheckSort(q.Sort) == "-createdAt";
        var query = db.Teams.AsNoTracking().Visible();
        if (!user.IsAdmin)
        {
            query = query.Where(t => t.Members.Any(m => m.UserId == user.Id));
        }
        if (!string.IsNullOrWhiteSpace(q.Q))
        {
            var pattern = Like.Prefix(q.Q.Trim());
            query = query.Where(t => EF.Functions.ILike(t.Name, pattern, Like.EscapeChar));
        }
        var ordered = query.AfterCreatedCursor(q.Cursor, descending).OrderByCreated(descending);
        var page = await Paging.ToPageAsync(ordered.Select(Projections.ToTeam), limit,
            t => Paging.CreatedCursor(t.CreatedAt, t.Id), ct);
        return Results.Ok(page);
    }

    // GET /v1/teams/{teamId}: a team the caller belongs to (or any team for an admin), with its ETag.
    private static async Task<IResult> GetAsync(Guid teamId, HttpContext http, TeamsDbContext db, TeamAccess access, CancellationToken ct)
    {
        await access.RequireTeamAsync(teamId, TeamLevel.Member, ct);
        var team = await db.Teams.AsNoTracking().Where(t => t.Id == teamId).Select(Projections.ToTeam).SingleAsync(ct);
        ETags.Set(http, team.Version);
        return Results.Ok(team);
    }

    // POST /v1/teams (admin): the stored function create_team inserts the team and its first lead in one step.
    // Two events are recorded in the same transaction: the team exists, and the lead is a member.
    private static async Task<IResult> CreateAsync(HttpContext http, TeamsDbContext db, CurrentUser user, CancellationToken ct)
    {
        var request = await Bodies.ReadAsync<CreateTeamRequest>(http);
        new Validator()
            .Check(request.Name.Trim().Length is >= 1 and <= 80, "/name", "must be between 1 and 80 characters")
            .Check(request.Description is null || request.Description.Length <= 500, "/description", "must be at most 500 characters")
            .ThrowIfInvalid();
        var leadId = request.LeadUserId ?? user.Id;
        var (team, replayed) = await Idempotency.RunAsync(db, http, user.Id, http.Key(), request, async () =>
        {
            var created = await db.Teams
                .FromSql($"SELECT * FROM create_team({request.Name.Trim()}, {request.Description ?? ""}, {leadId}, {user.Id})")
                .AsNoTracking()
                .ToListAsync(ct);
            db.Emit("team.created", new TeamCreated(created[0].Id, created[0].Name, user.Id));
            db.Emit("member.upserted", new MemberUpserted(created[0].Id, created[0].Name, leadId, "lead", user.Id));
            return await db.Teams.AsNoTracking().Where(t => t.Id == created[0].Id).Select(Projections.ToTeam).SingleAsync(ct);
        }, ct);
        ResponseHeaders.Created(http, $"/v1/teams/{team.Id}", team.Version, replayed);
        return Results.Json(team, statusCode: StatusCodes.Status201Created);
    }

    // PATCH /v1/teams/{teamId} (lead or admin): JSON Merge Patch guarded by If-Match.
    private static async Task<IResult> UpdateAsync(Guid teamId, HttpContext http, TeamsDbContext db, CurrentUser user,
        TeamAccess access, CancellationToken ct)
    {
        await access.RequireTeamAsync(teamId, TeamLevel.Lead, ct);
        var expected = ETags.RequireIfMatch(http.Request.Headers.IfMatch.FirstOrDefault());
        var request = await Bodies.ReadAsync<UpdateTeamRequest>(http);
        new Validator()
            .Check(request.Name.IsSet || request.Description.IsSet, "", "send at least one of name and description")
            .Check(!request.Name.IsSet || request.Name.Value is { } n && n.Trim().Length is >= 1 and <= 80, "/name",
                "must be between 1 and 80 characters")
            .Check(!request.Description.IsSet || request.Description.Value is { Length: <= 500 }, "/description",
                "must be at most 500 characters")
            .ThrowIfInvalid();
        var updated = await db.WriteAsync(user.Id, async () =>
        {
            var team = await db.Teams.SingleAsync(t => t.Id == teamId, ct);
            ETags.EnsureCurrent(team.Version, expected, "team");
            if (request.Name.IsSet)
            {
                team.Name = request.Name.Value!.Trim();
            }
            if (request.Description.IsSet)
            {
                team.Description = request.Description.Value!;
            }
            await db.SaveChangesAsync(ct);
            return await db.Teams.AsNoTracking().Where(t => t.Id == teamId).Select(Projections.ToTeam).SingleAsync(ct);
        }, ct);
        ETags.Set(http, updated.Version);
        return Results.Ok(updated);
    }
}
```

**File: `src/TeamsService/Endpoints/DeleteTeamEndpoint.cs`**: in its own file on purpose. Today a delete is a delete (the database cascades to the members). **Chapter 6 replaces exactly this file** with the saga, because by then another service holds data about the team.
```csharp
using Code101.Kit;
using Code101.TeamsService.Access;
using Code101.TeamsService.Data;
using Microsoft.EntityFrameworkCore;

namespace Code101.TeamsService.Endpoints;

// DELETE /v1/teams/{teamId} (admin).
// Chapter 2: delete at once; the database cascades to the members. Chapter 6 replaces this file with a saga,
// because by then other services hold data about the team and cannot be deleted in the same transaction.
public static class DeleteTeamEndpoint
{
    public static async Task<IResult> HandleAsync(Guid teamId, TeamsDbContext db, CurrentUser user, TeamAccess access, CancellationToken ct)
    {
        await access.RequireTeamAsync(teamId, TeamLevel.Lead, ct);
        await db.WriteAsync(user.Id, () => db.Teams.Where(t => t.Id == teamId).ExecuteDeleteAsync(ct), ct);
        return Results.NoContent();
    }
}
```

**File: `src/TeamsService/Endpoints/MemberEndpoints.cs`**: list, put (201 when added, 200 when the role changed) and remove. Both writes enforce the **last lead rule** (409 with `code: last_lead`) and record the matching event. Note how the tuple returned by the transaction lambda carries the DTO and the "was it new" flag out of it.
```csharp
using Code101.Kit;
using Code101.TeamsService.Access;
using Code101.TeamsService.Data;
using Code101.TeamsService.Messaging;
using Microsoft.EntityFrameworkCore;

namespace Code101.TeamsService.Endpoints;

public sealed record ListMembersQuery(int? Limit, string? Cursor);

public sealed class PutMemberRequest
{
    public string Role { get; set; } = "";
}

public static class MemberEndpoints
{
    public static IEndpointRouteBuilder MapMembers(this IEndpointRouteBuilder app)
    {
        var members = app.MapGroup("/v1/teams/{teamId}/members");
        members.MapGet("", ListAsync).RequireAuthorization(AccessPolicies.Read);
        members.MapPut("/{userId}", PutAsync).RequireAuthorization(AccessPolicies.Write);
        members.MapDelete("/{userId}", RemoveAsync).RequireAuthorization(AccessPolicies.Write);
        return app;
    }

    // GET /v1/teams/{teamId}/members: ordered by join time, then user id; the cursor holds both.
    private static async Task<IResult> ListAsync(Guid teamId, [AsParameters] ListMembersQuery q, TeamsDbContext db,
        TeamAccess access, CancellationToken ct)
    {
        var limit = Paging.CheckLimit(q.Limit);
        await access.RequireTeamAsync(teamId, TeamLevel.Member, ct);
        var query = db.TeamMembers.AsNoTracking().Where(m => m.TeamId == teamId);
        if (q.Cursor is not null)
        {
            var data = Paging.Decode(q.Cursor);
            var joined = Paging.ParseTime(data.Value);
            var userId = Paging.ParseId(data.Id);
            query = query.Where(m => m.JoinedAt > joined || (m.JoinedAt == joined && m.UserId.CompareTo(userId) > 0));
        }
        var page = await Paging.ToPageAsync(query.OrderBy(m => m.JoinedAt).ThenBy(m => m.UserId).Select(Projections.ToMember),
            limit, m => Paging.Encode(Paging.FormatTime(m.JoinedAt), m.UserId.ToString()), ct);
        return Results.Ok(page);
    }

    // PUT /v1/teams/{teamId}/members/{userId} (lead or admin): adds the member (201) or changes the role (200).
    private static async Task<IResult> PutAsync(Guid teamId, Guid userId, HttpContext http, TeamsDbContext db, CurrentUser user,
        TeamAccess access, CancellationToken ct)
    {
        await access.RequireTeamAsync(teamId, TeamLevel.Lead, ct);
        var request = await Bodies.ReadAsync<PutMemberRequest>(http);
        new Validator().Check(request.Role is "lead" or "member", "/role", "must be lead or member").ThrowIfInvalid();
        if (!await db.Users.AnyAsync(u => u.Id == userId, ct))
        {
            throw ProblemException.NotFound("User");
        }
        var (dto, added) = await db.WriteAsync(user.Id, async () =>
        {
            var member = await db.TeamMembers.SingleOrDefaultAsync(m => m.TeamId == teamId && m.UserId == userId, ct);
            var isNew = member is null;
            if (member is null)
            {
                db.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = userId, Role = request.Role });
            }
            else
            {
                if (member.Role == "lead" && request.Role != "lead" && !await HasAnotherLeadAsync(db, teamId, userId, ct))
                {
                    throw ProblemException.Conflict("A team needs at least one lead.", "last_lead");
                }
                member.Role = request.Role;
            }
            await db.SaveChangesAsync(ct);
            var teamName = await db.Teams.Where(t => t.Id == teamId).Select(t => t.Name).SingleAsync(ct);
            db.Emit("member.upserted", new MemberUpserted(teamId, teamName, userId, request.Role, user.Id));
            var memberDto = await db.TeamMembers.AsNoTracking()
                .Where(m => m.TeamId == teamId && m.UserId == userId)
                .Select(Projections.ToMember)
                .SingleAsync(ct);
            return (memberDto, isNew);
        }, ct);
        return Results.Json(dto, statusCode: added ? StatusCodes.Status201Created : StatusCodes.Status200OK);
    }

    // DELETE /v1/teams/{teamId}/members/{userId} (lead or admin): the last lead of a team cannot be removed.
    private static async Task<IResult> RemoveAsync(Guid teamId, Guid userId, TeamsDbContext db, CurrentUser user,
        TeamAccess access, CancellationToken ct)
    {
        await access.RequireTeamAsync(teamId, TeamLevel.Lead, ct);
        await db.WriteAsync(user.Id, async () =>
        {
            var member = await db.TeamMembers.SingleOrDefaultAsync(m => m.TeamId == teamId && m.UserId == userId, ct)
                         ?? throw ProblemException.NotFound("Member");
            if (member.Role == "lead" && !await HasAnotherLeadAsync(db, teamId, userId, ct))
            {
                throw ProblemException.Conflict("A team needs at least one lead.", "last_lead");
            }
            db.TeamMembers.Remove(member);
            db.Emit("member.removed", new MemberRemoved(teamId, userId));
            return 0;
        }, ct);
        return Results.NoContent();
    }

    private static Task<bool> HasAnotherLeadAsync(TeamsDbContext db, Guid teamId, Guid userId, CancellationToken ct) =>
        db.TeamMembers.AnyAsync(m => m.TeamId == teamId && m.Role == "lead" && m.UserId != userId, ct);
}
```

**File: `src/TeamsService/Endpoints/InternalEndpoints.cs`**: the one call another service is allowed to make into this one (used by tasks-service in chapter 3). It lives under `/internal`, which **the gateway does not route**, so only containers on the Docker network can reach it. It answers 200 with the user's role (or `null` when the user is not a member) and 404 when the team does not exist or is being deleted.
```csharp
using Code101.Kit;
using Code101.TeamsService.Data;
using Microsoft.EntityFrameworkCore;

namespace Code101.TeamsService.Endpoints;

public static class InternalEndpoints
{
    // GET /internal/teams/{teamId}/members/{userId}: not routed by the gateway, so it is reachable only from inside the Docker network.
    // tasks-service calls it when its own copy of the membership data does not know a team or a member (ADR-09).
    // Answer: 200 with the user's role in the team (null when the user is not a member), or 404 when the team does not exist.
    public static IEndpointRouteBuilder MapInternal(this IEndpointRouteBuilder app)
    {
        app.MapGet("/internal/teams/{teamId}/members/{userId}", async (Guid teamId, Guid userId, TeamsDbContext db, CancellationToken ct) =>
        {
            var teamName = await db.Teams.AsNoTracking().Visible()
                               .Where(t => t.Id == teamId)
                               .Select(t => t.Name)
                               .SingleOrDefaultAsync(ct)
                           ?? throw ProblemException.NotFound("Team");
            var role = await db.TeamMembers.AsNoTracking()
                .Where(m => m.TeamId == teamId && m.UserId == userId)
                .Select(m => m.Role)
                .FirstOrDefaultAsync(ct);
            return Results.Ok(new MembershipReply(teamId, teamName, userId, role));
        }).RequireAuthorization(AccessPolicies.Read);
        return app;
    }
}
```

**File: `src/TeamsService/Program.cs`**: the whole service in 25 lines. Order of the pipeline matters: Kit defaults (correlation, logging, errors), authentication (who?), authorization (may they?), user provisioning (needs to know who), then the endpoints.
```csharp
using Code101.Kit;
using Code101.TeamsService.Access;
using Code101.TeamsService.Data;
using Code101.TeamsService.Endpoints;

var builder = WebApplication.CreateBuilder(args);
builder.AddKitDefaults("teams-service");
builder.Services.AddKitData<TeamsDbContext>(builder.Configuration);
// A stand-in for sign-in until chapter 4 (see DevStandInAuth.cs): requests carry the header X-Dev-User: alice, bob or carol.
builder.Services.AddDevStandIn();
builder.Services.AddKitAuthorization();
builder.Services.AddScoped<TeamAccess>();

var app = builder.Build();

app.UseKitDefaults();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<UserProvisioningMiddleware>();

app.MapKitHealth();
app.MapPlatform();
app.MapTeams();
app.MapMembers();
app.MapInternal();
app.MapKitAudit<TeamsDbContext>();

app.Run();
```
**File: `src/TeamsService/appsettings.json`**: a default connection string for running the service on your host (the container's environment variable `ConnectionStrings__Default` overrides it; the double underscore is how environment variables spell the `:` of a configuration path).
```json
{
  "ConnectionStrings": {
    "Default": "Host=127.0.0.1;Port=5432;Database=teams;Username=teams_app;Password=teams_app_local_only;Timeout=5"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning",
      "Microsoft.EntityFrameworkCore": "Warning"
    }
  },
  "AllowedHosts": "*"
}
```

### Step 8. A small client and request bodies
Without Keycloak you need a way to send the stand-in header and the awkward quotes of `If-Match`. **File: `scripts/call.py`** does both (standard library only). `--as alice` sends `X-Dev-User: alice`; `--if-match 2` sends `If-Match: "2"`; `--key` sends an `Idempotency-Key`. The exit code is 0 for a status below 400.
```python
#!/usr/bin/env python3
"""Call the API through the gateway. Standard library only.

  python scripts/call.py --as alice GET /v1/teams
  python scripts/call.py --as alice POST /v1/teams --body-file requests/new-team.json --key demo-key-0001
  python scripts/call.py --as alice PATCH /v1/teams/<id> --body-file requests/rename-team.json --if-match 1

Chapters 2 and 3: --as sends the stand-in header X-Dev-User (alice, bob or carol).
Chapter 4 replaces this file with a version that gets a real access token from Keycloak.
--if-match N sends If-Match: "N" and --if-none-match N sends If-None-Match: "N" (the quotes are part of an ETag, and are awkward to type in a shell).
Exit code 0 for a status below 400, 1 otherwise.
"""
import argparse
import json
import os
import sys
import urllib.error
import urllib.request

BASE_URL = os.environ.get("BASE_URL", "http://127.0.0.1:8000").rstrip("/")
SHOWN = ("Content-Type", "ETag", "Location", "Idempotent-Replayed", "X-Correlation-Id", "X-Saga-Id", "Retry-After")


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("method")
    parser.add_argument("path")
    parser.add_argument("--as", dest="user", help="stand-in user: alice, bob or carol")
    parser.add_argument("--body", help="request body as a JSON string")
    parser.add_argument("--body-file", help="request body from a file")
    parser.add_argument("--if-match", help="version number to send as If-Match")
    parser.add_argument("--if-none-match", help="version number to send as If-None-Match")
    parser.add_argument("--key", help="value for the Idempotency-Key header")
    parser.add_argument("-H", "--header", action="append", default=[], help='extra header, for example "X-Correlation-Id: demo-1"')
    args = parser.parse_args()

    headers = {"Accept": "application/json"}
    if args.user:
        headers["X-Dev-User"] = args.user
    if args.if_match:
        headers["If-Match"] = f'"{args.if_match}"'
    if args.if_none_match:
        headers["If-None-Match"] = f'"{args.if_none_match}"'
    if args.key:
        headers["Idempotency-Key"] = args.key
    for line in args.header:
        name, _, value = line.partition(":")
        headers[name.strip()] = value.strip()
    text = args.body
    if args.body_file:
        with open(args.body_file, encoding="utf-8") as handle:
            text = handle.read()
    data = None
    if text is not None:
        data = text.encode("utf-8")
        headers.setdefault("Content-Type", "application/json")

    request = urllib.request.Request(BASE_URL + args.path, data=data, headers=headers, method=args.method.upper())
    try:
        with urllib.request.urlopen(request, timeout=15) as response:
            status, reason, received, raw = response.status, response.reason, response.headers, response.read()
    except urllib.error.HTTPError as err:  # 4xx and 5xx arrive here
        status, reason, received, raw = err.code, err.reason, err.headers, err.read()

    print(f"HTTP {status} {reason}")
    for name in SHOWN:
        value = received.get(name)
        if value:
            print(f"{name}: {value}")
    body = raw.decode("utf-8", errors="replace")
    if body:
        try:
            print(json.dumps(json.loads(body), indent=2))
        except ValueError:
            print(body)
    return 0 if status < 400 else 1


if __name__ == "__main__":
    sys.exit(main())
```
Three request bodies (folder `requests`):

**File: `requests/new-team.json`**
```json
{"name":"Demo Team","description":"Created by the chapter 2 walkthrough"}
```
**File: `requests/rename-team.json`**
```json
{"name":"Demo Team Renamed"}
```
**File: `requests/empty-team.json`**
```json
{"name":""}
```

### Step 9. Run it and check your predictions
Folder `microservices`. If you ran chapter 1 before, remove its stack first: `docker compose -p code101-ms down -v --remove-orphans` (the database script runs only on an empty volume, so **after any change to `db/` you must use `down -v`**).
```powershell
Copy-Item .env.example .env -Force
docker compose -p code101-ms up -d --build --wait
```
Typical output ends with the three containers `Healthy`; the first start of `db` takes a few seconds longer because it runs the init script. Now:
```powershell
python scripts/call.py GET /v1/teams
python scripts/call.py --as alice GET /v1/teams
python scripts/call.py --as bob POST /v1/teams --body-file requests/new-team.json
python scripts/call.py --as alice POST /v1/teams --body-file requests/empty-team.json
```
On macOS and Linux use `python3` if `python` is not found, and `cp .env.example .env`.

Expected (shortened; timestamps differ, and the two seed teams were created in the same statement, so they are ordered by id, newest id first):
```text
HTTP 401 Unauthorized
Content-Type: application/problem+json
X-Correlation-Id: <32 hex characters>
{
  "type": "https://code101.example/problems/unauthorized",
  "title": "Unauthorized",
  "status": 401,
  "detail": "A sign-in is required. Chapters 2 and 3 accept the header X-Dev-User: alice, bob or carol.",
  "instance": "/v1/teams",
  "traceId": "<32 hex characters>"
}
HTTP 200 OK
Content-Type: application/json; charset=utf-8
X-Correlation-Id: <32 hex characters>
{
  "items": [
    { "id": "7ea00000-0000-4000-8000-000000000002", "name": "Mobile Team", "memberCount": 2, "version": 1, "...": "..." },
    { "id": "7ea00000-0000-4000-8000-000000000001", "name": "Platform Team", "memberCount": 3, "version": 1, "...": "..." }
  ],
  "page": { "limit": 25, "nextCursor": null }
}
HTTP 403 Forbidden
...
  "detail": "The 'admin' role is required.",
...
HTTP 422 Unprocessable Entity
...
  "errors": [ { "pointer": "/name", "detail": "must be between 1 and 80 characters" } ]
```
(The real 200 output prints every field on its own line; the `...` above only shortens it.) Check the other predictions of Step 1 (folder `microservices`; bob lists teams, tries to rename the Mobile Team and tries to read the audit log):
```powershell
python scripts/call.py --as bob GET /v1/teams
python scripts/call.py --as bob PATCH /v1/teams/7ea00000-0000-4000-8000-000000000002 --body-file requests/rename-team.json --if-match 1
python scripts/call.py --as bob GET "/v1/audit-log?entityType=team"
```
The status lines are `HTTP 200 OK`, `HTTP 403 Forbidden` and `HTTP 403 Forbidden`. So bob can list teams (he is a member), cannot create one (403: he lacks the realm role `admin`), cannot read the audit log (403: role and scope are both needed), and cannot rename the Mobile Team: he is a plain member, not its **lead**, so the detail is `Only a team lead or an admin can do this.`

Now the concurrency and idempotency story. Use the Mobile Team id from the list:
```powershell
python scripts/call.py --as alice POST /v1/teams --body-file requests/new-team.json --key demo-key-0001
python scripts/call.py --as alice POST /v1/teams --body-file requests/new-team.json --key demo-key-0001
python scripts/call.py --as alice PATCH /v1/teams/7ea00000-0000-4000-8000-000000000002 --body-file requests/rename-team.json --if-match 1
python scripts/call.py --as alice PATCH /v1/teams/7ea00000-0000-4000-8000-000000000002 --body-file requests/rename-team.json --if-match 1
python scripts/call.py --as alice PATCH /v1/teams/7ea00000-0000-4000-8000-000000000002 --body-file requests/rename-team.json
```
**Predict** each status before running. Expected status lines, in order: `HTTP 201 Created` (with `ETag: "1"` and a `Location` ending `/v1/teams/<new id>`), `HTTP 201 Created` with `Idempotent-Replayed: true` and the *same* team id, `HTTP 200 OK` with `ETag: "2"`, `HTTP 412 Precondition Failed` (detail `The team changed since you read it (current version 2).`), `HTTP 428 Precondition Required` (detail `The If-Match header is required for this request.`). Then read the audit log and the outbox rows:
```powershell
python scripts/call.py --as alice GET "/v1/audit-log?entityType=team&limit=3"
docker compose -p code101-ms exec -T -e PGPASSWORD=teams_app_local_only db psql -h 127.0.0.1 -U teams_app -d teams -c "SELECT id, type, published_at FROM outbox_messages ORDER BY id"
```
The audit page lists the rename (`"action": "update"`, details `{"name": "Demo Team Renamed"}`) newest first. The outbox query shows rows of type `team.created` and `member.upserted` for the team created in the first command (and none for the replay: the replay made no change), with an empty `published_at` column: **nothing publishes them yet**; that is chapter 5. Finally prove the role is least-privilege:
```powershell
docker compose -p code101-ms exec -T -e PGPASSWORD=teams_app_local_only db psql -h 127.0.0.1 -U teams_app -d teams -c "UPDATE audit_log SET action = 'create'"
```
Expected: `ERROR:  permission denied for table audit_log`.

**Expected output of the checks in detail (not yet run).** Run these three commands (folder `microservices`):
```powershell
curl.exe -s http://127.0.0.1:8000/health
python scripts/call.py --as bob GET /v1/me
docker compose -p code101-ms ps --format "{{.Service}} {{.Ports}}"
```
The gateway health answers with the one line below. Bob's profile starts like the second block (the scopes list depends on the stand-in identity of this chapter). The `ps` lines show that only the gateway and the database publish a port, both on `127.0.0.1`; `teams-service` publishes none. After you copy the solution of the exercise over the project, `dotnet build src/TeamsService/TeamsService.csproj --nologo` ends with `0 Error(s)`.
```json
{"status":"ok","version":"1.0.0","database":"up"}
```
```text
HTTP 200 OK
{
  "id": "b0b00000-0000-4000-8000-000000000002",
  "username": "bob",
  "email": "bob@tasksteams.test",
  "displayName": "Bob Member",
  "roles": [
    "member"
  ],
  ...
}
```
```text
db 127.0.0.1:5432->5432/tcp
gateway 127.0.0.1:8000->8000/tcp
teams-service 
```

**Clean up** when you stop: `docker compose -p code101-ms down -v --remove-orphans`. The next chapter starts with `up` again.

## How it works
1. **One request, one transaction.** A write enters `Idempotency.RunAsync` or `db.WriteAsync`, which opens a transaction, tells the audit trigger the actor, runs your lambda (business rows, a stored function, `Emit`), saves pending changes and commits. A thrown `ProblemException` rolls everything back, including the idempotency key and the events.
2. **ETag is the row version.** The trigger `bump_version` increments `version` only when a column changed; the response carries it as a strong ETag; `If-Match` compares it twice: once in code (a clear 412 message) and once inside the `UPDATE ... WHERE version = @expected` (EF's concurrency token), which also catches a race between two requests.
3. **Why 404 for non-members.** A 403 would confirm that the team exists. The contract says 404 for what you may not see and 403 for what you may see but not change.
4. **Why the outbox row exists now.** The events are *facts about this service's data*. Writing them in the same transaction is the only moment you can make that atomic; if you waited until chapter 5 you would have to rewrite every endpoint. Who reads the rows is a separate question.
5. **Misconception to correct.** "Database per service means a database server per service." It means separate *data ownership and credentials*. One server with three databases and three roles gives that on a laptop; production may use one server each (ADR-03) when load or blast radius requires it.

## Try it
Starter: `exercise/starter/src/TeamsService/Endpoints/TeamStatsEndpoint.cs`; solution: `exercise/solution/` (it also holds the changed `Program.cs`). Copy the starter file into your project (folder `microservices`). Windows (PowerShell): `Copy-Item ..\Code101\capstones\backend-microservices\source\phase-2-teams-service\02-teams-service\exercise\starter\src\TeamsService\Endpoints\TeamStatsEndpoint.cs src\TeamsService\Endpoints\TeamStatsEndpoint.cs`. macOS and Linux: the same with `cp` and forward slashes. Then:
1. **Guided.** Implement `GET /v1/teams/{teamId}/stats` returning `{ teamId, members, leads, lastJoinedAt }`: a non-member must get 404 (TODO 1), count all members and the leads (TODO 2). Register it with `app.MapTeamStats();` in `Program.cs`. Gateway: `/v1/teams/{**rest}` already routes it.
2. **Change.** Return the time the newest member joined (TODO 3); `null` when the team has no members (hint: aggregate over a nullable value).
3. **Stretch (design).** `stats` is an additive endpoint inside `/v1`. The versioning rules in the platform TDD allow it. Would you instead put the numbers into `Team` (changing a schema) or keep them separate? Write down who would break in each case and how a client finds out.

<details><summary>Solution</summary>

**File: `exercise/solution/src/TeamsService/Endpoints/TeamStatsEndpoint.cs`**
```csharp
using Code101.Kit;
using Code101.TeamsService.Access;
using Code101.TeamsService.Data;
using Microsoft.EntityFrameworkCore;

namespace Code101.TeamsService.Endpoints;

// An additive endpoint (the contract allows new endpoints inside /v1): GET /v1/teams/{teamId}/stats.
public sealed record TeamStatsDto(Guid TeamId, int Members, int Leads, DateTimeOffset? LastJoinedAt);

public static class TeamStatsEndpoint
{
    public static IEndpointRouteBuilder MapTeamStats(this IEndpointRouteBuilder app)
    {
        app.MapGet("/v1/teams/{teamId}/stats", HandleAsync).RequireAuthorization(AccessPolicies.Read);
        return app;
    }

    private static async Task<IResult> HandleAsync(Guid teamId, TeamsDbContext db, TeamAccess access, CancellationToken ct)
    {
        await access.RequireTeamAsync(teamId, TeamLevel.Member, ct);
        var members = db.TeamMembers.AsNoTracking().Where(m => m.TeamId == teamId);
        var count = await members.CountAsync(ct);
        var leads = await members.CountAsync(m => m.Role == "lead", ct);
        var lastJoined = await members.MaxAsync(m => (DateTimeOffset?)m.JoinedAt, ct);
        return Results.Ok(new TeamStatsDto(teamId, count, leads, lastJoined));
    }
}
```
`MaxAsync` over a nullable cast returns `null` for an empty set instead of throwing. `exercise/solution/src/TeamsService/Program.cs` is the Program above with `app.MapTeamStats();` added after `app.MapKitAudit<TeamsDbContext>();`.
</details>

## Check yourself
1. What does the `true` in `set_config('app.current_user_id', ..., true)` mean, and what breaks if you leave the transaction out? <details><summary>Answer</summary>The setting lasts until the end of the transaction. Without an explicit transaction each statement runs alone and the setting is gone before the audit trigger runs, so rows would have a null actor.</details>
2. **Predict:** alice sends `PATCH` with `If-Match: "1"` twice with the same body. Which statuses? <details><summary>Answer</summary>200 then 412: the first change bumped the version to 2.</details>
3. Why is `outbox_messages` in teams-service's own database and not in a shared one? <details><summary>Answer</summary>Only a local transaction can make the change and its event atomic; a shared table would also break data ownership.</details>
4. Why can the role `teams_app` not read the `tasks` database even though both live on one server? <details><summary>Answer</summary><code>REVOKE ALL ... FROM PUBLIC</code> plus <code>GRANT CONNECT</code> to one role only.</details>
5. What would a client see if it sent `{"name":"x","colour":"red"}` to `POST /v1/teams`? <details><summary>Answer</summary>400 problem details: the strict reader rejects the unknown field.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| `password authentication failed for user "teams_app"` (typical, in the service log) | The database volume was created with other passwords, or `.env` differs from the one used at first start | `docker compose -p code101-ms down -v`, fix `.env`, start again |
| `database "teams" does not exist` (typical) | The init script did not run: the volume already existed, or `00-init.sh` has Windows line endings | `down -v --remove-orphans`; make the file LF (Step 2) |
| `/docker-entrypoint-initdb.d/00-init.sh: ... bad interpreter` or `syntax error: unexpected end of file` (typical) | CRLF line endings in the script | Set the file to LF as in Step 2, then `down -v --remove-orphans` and `up -d --build --wait` |
| `GET /v1/teams` returns 401 although you sent a header | Header name or user misspelled: it must be `X-Dev-User` with `alice`, `bob` or `carol` | Use `scripts/call.py --as alice` |
| `PATCH` returns 428 although you sent a body | `If-Match` missing: it is a precondition, not part of the body | Add `--if-match <version>` |
| `PATCH` returns 412 right after a successful `GET` | Another write changed the row in between, or you used an ETag with different quotes | Read the ETag again and send it exactly, with quotes |
| `404` for a team you know exists | You are not a member and not an admin (this is intended) | Use `--as alice` or add the user |
| `relation "outbox_messages" does not exist` (typical) | Old volume from chapter 1 without the new schema | `down -v` |
| Service container restarts forever, log says `Unable to resolve service for type ...TeamAccess` (typical) | `AddScoped<TeamAccess>()` missing in `Program.cs` | Register it as shown |

## Best practice
Make every state change and the record of **why it happened** one local transaction, and give each service credentials that can touch only its own data. Source: Microservices.io, "Database per service" <https://microservices.io/patterns/data/database-per-service.html> and "Transactional outbox" <https://microservices.io/patterns/data/transactional-outbox.html>; PostgreSQL documentation, "Privileges" <https://www.postgresql.org/docs/17/ddl-priv.html>; RFC 9110 section 8.8.3 (ETag) and 13.1.1 (If-Match) <https://www.rfc-editor.org/rfc/rfc9110>.

## Going further
- The platform chapter 02 explains the triggers and stored functions used here in depth.
- Official docs: ASP.NET Core Minimal APIs, parameter binding <https://learn.microsoft.com/aspnet/core/fundamentals/minimal-apis/parameter-binding>; EF Core concurrency tokens <https://learn.microsoft.com/ef/core/saving/concurrency>.
- The [monolith capstone](../../../backend-monolith/README.md) has the same endpoints as FastEndpoints classes; compare one of them with `TeamEndpoints.cs`.

## Summary
- You gave teams-service its own database and a role that can touch nothing else, loaded by an init script that later chapters extend without editing.
- You wrote 11 contract operations with ETags, idempotency keys, cursor paging, merge patch and problem details, on Minimal APIs and EF Core.
- You recorded events in an outbox table in the same transaction as the change, and understood why nothing publishes them yet.
- You ran a stand-in sign-in and know it must be deleted in chapter 4.

## Next lesson
[03. tasks-service: ETag, pagination, problem details](../phase-3-tasks-service/03-tasks-service.md): the second database and service, a replica of team facts and the guarded call that fills its gaps.

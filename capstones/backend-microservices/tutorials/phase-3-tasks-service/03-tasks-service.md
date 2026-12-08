---
track: capstone
level: 301
phase: 3
phase_name: tasks-service
lesson: 03
title: "tasks-service: ETag, pagination, problem details"
time: 150 min
prerequisites: [capstone-backend-microservices-02, databases-201, csharp-201]
versions: { dotnet_sdk: "11.0.100", target_framework: "net11.0", ef_core: "11.0.0", postgres: "17" }
verified: not yet run
source: capstones/backend-microservices/source/phase-3-tasks-service/03-tasks-service/
assets: []
---

# 03. tasks-service: ETag, pagination, problem details

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
By the end of this chapter you will be able to:
- Build a second service with its own database whose rules depend on facts it does **not** own, and explain the replica plus read-through that solves it.
- Keep ETag/`If-Match` (412, 428), `If-None-Match` (304), cursor pagination, filters, merge patch and idempotency correct when projects, tasks and comments live in a different service from teams.
- Predict what each service does when the other is stopped.
- Route one URL (`/v1/audit-log`) to two services by its query string.

## Recap
1. (Chapter 2) What makes a stale `PATCH` fail with 412 and not overwrite? <details><summary>Answer</summary>The ETag is the row version; <code>If-Match</code> is compared in code and again in the <code>UPDATE ... WHERE version = @expected</code>.</details>
2. (Chapter 2) Why is the `outbox_messages` row written in the same transaction as the change? <details><summary>Answer</summary>Only a local transaction makes the change and its event atomic.</details>
3. (Chapter 1) Which table does a service need that it must not own? <details><summary>Answer</summary>Membership: owned by teams-service, needed by tasks-service for authorization.</details>

## Why it matters
Cut a monolith in two and the first thing that breaks is a `JOIN`. The monolith's `TeamAccess` joined `projects` to `team_members` in one query. Here the project lives in the `tasks` database and the membership in `teams`. There are three honest ways out: call the other service every time (slow, and tasks dies when teams is down), share the table (not independent any more), or **keep a small copy and refresh it** (fast, survives an outage, but can be briefly stale). This chapter builds the copy, the rule for when to trust it, and the one synchronous call that fills its gaps.

## What you will build
`tasks-service` with 16 operations: projects (list, create, get, patch, delete), tasks (list with filters, create, get, patch, delete, complete, reassign), comments (list, create, delete) and the audit log for `project`, `task` and `comment`. A database `tasks` with a role `tasks_app` that cannot even connect to `teams`. `TeamDirectory`: local copy first, then **one** call to `teams-service`. Gateway routes for all of it.

```mermaid
flowchart LR
    GW["gateway"] -->|"/v1/projects, /v1/tasks, /v1/comments"| TA["tasks-service"]
    GW -->|"/v1/teams/{id}/projects"| TA
    GW -->|"/v1/audit-log?entityType=task"| TA
    TA --> TDB[("database tasks<br/>team_refs, member_refs, user_refs")]
    TA -.->|"on a miss only: GET /internal/teams/{id}/members/{user}"| TE["teams-service"]
```

Conformance so far: the script still needs Keycloak. By hand, **checks 8 to 13 of the 18 are exercised** (create project and task, idempotency, ETag, `If-Match`, stale, cursor pagination), with the stand-in sign-in.

## Before you start
- **Chapter 2 finished** in the folder `microservices` (or start here from `phase-2-teams-service/02-teams-service/code` in the clone `code101/Code101/capstones/backend-microservices/source/` or in `packs/backend-microservices.zip`; copy it to `code101/microservices` first).
- **Tools** (README, [section 2](../../README.md#2-what-to-install)): Docker Desktop running (`docker version`), Python 3.10 or newer (`python --version`; `python3` on macOS and Linux) for `scripts/call.py`, the .NET SDK 11.0.100 or newer 11.0.x only for the exercise build check (`dotnet --version`). Host ports 8000 and 5432 free.
- **Folder:** every command runs in `microservices`. On macOS and Linux write `mkdir -p a b c` (spaces, no commas) where this chapter shows `mkdir a, b, c`.
- **Time:** 150 minutes in two sittings. Break after Step 4 (SQL and compose).
- **Files:** every file is shown in full. The finished code, the exercise starter and the solution are in `code101/Code101/capstones/backend-microservices/source/phase-3-tasks-service/03-tasks-service/`.
- Unchanged from chapter 2 (keep them): every `Kit` file, `Kit.csproj`, everything under `src/TeamsService`, `db/init/00-init.sh`, `db/teams.sql`, `db/teams-seed.sql`, `.env.example`, `scripts/call.py`, `requests/*team*.json`, the gateway files except those shown below, and the build files from chapter 1.

New terms (see the [glossary](../../GLOSSARY.md)): **replica** (a small copy of another service's data, here `team_refs`, `member_refs`, `user_refs`), **read-through** (on a miss, ask the owner once and store the answer), **eventual consistency** (the copy catches up, it is not instantly equal), **route by query** (the gateway picks the service from a query parameter).

## Steps
### Step 1. Predict
Before any code: `tasks-service` is stopped. Can bob still list the tasks of the Platform project? And if `teams-service` is stopped, can he? Write two answers with a reason each. (Answers in Step 9, after you built the thing.)

### Step 2. The schema: `db/tasks.sql`
Read it as the platform schema with four changes. **(1)** `projects.team_id`, `tasks.created_by`, `tasks.assignee_id` and `comments.author_id` have **no foreign key** to `teams` or `users`: those tables are in another database. **(2)** Three tables of copies: `team_refs` (which teams exist), `member_refs` (who is lead or member), `user_refs` (name of a comment's author). **(3)** `projects.held_at`, the marker the saga of chapter 6 uses to hide a team's projects. **(4)** `reassign_task` checks the new assignee against `member_refs` instead of `team_members`. Everything else (triggers, `complete_task`, audit, idempotency, outbox, inbox) is as in chapter 2.

**File: `db/tasks.sql`**
```sql
-- tasks-service database. Run once, by db/init/00-init.sh, on an empty database named "tasks".
-- It holds what tasks-service owns: projects, tasks, comments and their audit rows, plus small COPIES of facts owned by
-- teams-service (team_refs, member_refs, user_refs) that are kept up to date by events and by a guarded call (ADR-09).
-- Nothing here has a foreign key to a table of another service: team_id, created_by, assignee_id and author_id are plain uuids.

CREATE EXTENSION IF NOT EXISTS pg_trgm;

-- Tables ---------------------------------------------------------------------

-- Copies of facts owned by teams-service.
CREATE TABLE team_refs (
    team_id  uuid PRIMARY KEY,
    known_at timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE member_refs (
    team_id uuid NOT NULL,
    user_id uuid NOT NULL,
    role    text NOT NULL CHECK (role IN ('lead', 'member')),
    PRIMARY KEY (team_id, user_id)
);
CREATE INDEX member_refs_user_idx ON member_refs (user_id);

-- Who wrote a comment: filled from the claims of the token when the comment is written, so comments can show a name.
CREATE TABLE user_refs (
    id           uuid PRIMARY KEY,
    username     text NOT NULL,
    display_name text NOT NULL
);

CREATE TABLE projects (
    id          uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    team_id     uuid        NOT NULL,
    key         text        NOT NULL CHECK (key ~ '^[A-Z][A-Z0-9]{1,9}$'),
    name        text        NOT NULL CHECK (length(btrim(name)) BETWEEN 1 AND 120),
    description text        NOT NULL DEFAULT '' CHECK (length(description) <= 2000),
    archived    boolean     NOT NULL DEFAULT false,
    created_by  uuid        NOT NULL,
    held_at     timestamptz,
    version     integer     NOT NULL DEFAULT 1,
    created_at  timestamptz NOT NULL DEFAULT now(),
    updated_at  timestamptz NOT NULL DEFAULT now(),
    UNIQUE (team_id, key)
);
CREATE INDEX projects_team_created_idx ON projects (team_id, created_at DESC, id DESC);

CREATE TABLE tasks (
    id           uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    project_id   uuid        NOT NULL REFERENCES projects (id) ON DELETE CASCADE,
    title        text        NOT NULL CHECK (length(btrim(title)) BETWEEN 1 AND 200),
    description  text        NOT NULL DEFAULT '' CHECK (length(description) <= 10000),
    status       text        NOT NULL DEFAULT 'todo'
                 CHECK (status IN ('todo', 'in_progress', 'blocked', 'done', 'cancelled')),
    priority     text        NOT NULL DEFAULT 'medium' CHECK (priority IN ('low', 'medium', 'high', 'urgent')),
    assignee_id  uuid,
    due_date     date,
    completed_at timestamptz,
    created_by   uuid        NOT NULL,
    version      integer     NOT NULL DEFAULT 1,
    created_at   timestamptz NOT NULL DEFAULT now(),
    updated_at   timestamptz NOT NULL DEFAULT now(),
    CHECK ((status = 'done') = (completed_at IS NOT NULL))
);
CREATE INDEX tasks_project_created_idx ON tasks (project_id, created_at DESC, id DESC);
CREATE INDEX tasks_project_status_idx ON tasks (project_id, status);
CREATE INDEX tasks_project_due_idx ON tasks (project_id, due_date, id) WHERE due_date IS NOT NULL;
CREATE INDEX tasks_assignee_idx ON tasks (assignee_id) WHERE assignee_id IS NOT NULL;
CREATE INDEX tasks_title_trgm_idx ON tasks USING gin (title gin_trgm_ops);

CREATE TABLE comments (
    id         uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    task_id    uuid        NOT NULL REFERENCES tasks (id) ON DELETE CASCADE,
    author_id  uuid        NOT NULL,
    body       text        NOT NULL CHECK (length(btrim(body)) BETWEEN 1 AND 2000),
    created_at timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX comments_task_created_idx ON comments (task_id, created_at, id);

CREATE TABLE audit_log (
    id          bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    occurred_at timestamptz NOT NULL DEFAULT now(),
    actor_id    uuid,
    action      text        NOT NULL CHECK (action IN ('create', 'update', 'delete')),
    entity_type text        NOT NULL CHECK (entity_type IN ('project', 'task', 'comment')),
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

-- Messages this service has already handled (chapter 5): the primary key makes a second delivery a no-op.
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

-- Keeps completed_at in step with status, so the CHECK on tasks always holds.
CREATE FUNCTION sync_completed_at() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    IF NEW.status = 'done' THEN
        IF TG_OP = 'UPDATE' AND OLD.status = 'done' THEN
            NEW.completed_at := OLD.completed_at;
        ELSE
            NEW.completed_at := now();
        END IF;
    ELSE
        NEW.completed_at := NULL;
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
        VALUES (actor, 'create', entity, (new_row->>'id')::uuid, new_row);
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
            VALUES (actor, 'update', entity, (new_row->>'id')::uuid, changed);
        END IF;
    ELSE
        old_row := to_jsonb(OLD);
        INSERT INTO audit_log (actor_id, action, entity_type, entity_id, details)
        VALUES (actor, 'delete', entity, (old_row->>'id')::uuid, old_row);
    END IF;
    RETURN NULL;
END
$$;

-- Triggers -------------------------------------------------------------------
-- BEFORE triggers of one event fire in name order: bump_version, set_updated_at, sync_completed_at.

CREATE TRIGGER trg_bump_version BEFORE UPDATE ON projects FOR EACH ROW EXECUTE FUNCTION bump_version();
CREATE TRIGGER trg_bump_version BEFORE UPDATE ON tasks FOR EACH ROW EXECUTE FUNCTION bump_version();
CREATE TRIGGER trg_set_updated_at BEFORE UPDATE ON projects FOR EACH ROW EXECUTE FUNCTION set_updated_at();
CREATE TRIGGER trg_set_updated_at BEFORE UPDATE ON tasks FOR EACH ROW EXECUTE FUNCTION set_updated_at();
CREATE TRIGGER trg_sync_completed_at BEFORE INSERT OR UPDATE ON tasks
    FOR EACH ROW EXECUTE FUNCTION sync_completed_at();
CREATE TRIGGER trg_audit AFTER INSERT OR UPDATE OR DELETE ON projects
    FOR EACH ROW EXECUTE FUNCTION audit_row_change('project');
CREATE TRIGGER trg_audit AFTER INSERT OR UPDATE OR DELETE ON tasks
    FOR EACH ROW EXECUTE FUNCTION audit_row_change('task');
CREATE TRIGGER trg_audit AFTER INSERT OR UPDATE OR DELETE ON comments
    FOR EACH ROW EXECUTE FUNCTION audit_row_change('comment');

-- Stored functions: one atomic step each. Errors carry a custom SQLSTATE the API maps to a problem type:
-- TS404 not found (404), TS409 business rule (409), TS412 stale version (412), TS422 invalid input (422).

CREATE FUNCTION complete_task(p_task_id uuid, p_actor_id uuid, p_expected_version integer DEFAULT NULL)
RETURNS tasks LANGUAGE plpgsql AS $$
DECLARE
    t tasks;
BEGIN
    SELECT * INTO t FROM tasks WHERE id = p_task_id FOR UPDATE;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'task % not found', p_task_id USING ERRCODE = 'TS404';
    END IF;
    IF p_expected_version IS NOT NULL AND t.version <> p_expected_version THEN
        RAISE EXCEPTION 'task changed (current version %)', t.version USING ERRCODE = 'TS412';
    END IF;
    IF t.status = 'cancelled' THEN
        RAISE EXCEPTION 'a cancelled task cannot be completed' USING ERRCODE = 'TS409';
    END IF;
    IF t.status = 'done' THEN
        RETURN t;
    END IF;
    PERFORM set_config('app.current_user_id', p_actor_id::text, true);
    UPDATE tasks SET status = 'done' WHERE id = p_task_id RETURNING * INTO t;
    RETURN t;
END
$$;

-- The assignee must be a member of the project's team. The membership comes from the local copy member_refs.
CREATE FUNCTION reassign_task(p_task_id uuid, p_assignee_id uuid, p_actor_id uuid, p_expected_version integer DEFAULT NULL)
RETURNS tasks LANGUAGE plpgsql AS $$
DECLARE
    t tasks;
BEGIN
    SELECT * INTO t FROM tasks WHERE id = p_task_id FOR UPDATE;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'task % not found', p_task_id USING ERRCODE = 'TS404';
    END IF;
    IF p_expected_version IS NOT NULL AND t.version <> p_expected_version THEN
        RAISE EXCEPTION 'task changed (current version %)', t.version USING ERRCODE = 'TS412';
    END IF;
    IF t.status IN ('done', 'cancelled') THEN
        RAISE EXCEPTION 'a % task cannot be reassigned', t.status USING ERRCODE = 'TS409';
    END IF;
    IF p_assignee_id IS NOT NULL AND NOT EXISTS (
        SELECT 1 FROM projects p
          JOIN member_refs m ON m.team_id = p.team_id
         WHERE p.id = t.project_id AND m.user_id = p_assignee_id
    ) THEN
        RAISE EXCEPTION 'user % is not a member of the project team', p_assignee_id USING ERRCODE = 'TS422';
    END IF;
    PERFORM set_config('app.current_user_id', p_actor_id::text, true);
    UPDATE tasks SET assignee_id = p_assignee_id WHERE id = p_task_id RETURNING * INTO t;
    RETURN t;
END
$$;

-- Privileges: the service role can read and write rows, run the functions and append to the audit log,
-- but cannot change the schema and cannot edit or delete audit entries. It cannot even connect to the other databases.

GRANT USAGE ON SCHEMA public TO tasks_app;
GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA public TO tasks_app;
REVOKE UPDATE, DELETE ON audit_log FROM tasks_app;
GRANT EXECUTE ON ALL FUNCTIONS IN SCHEMA public TO tasks_app;
```
**File: `db/tasks-seed.sql`**: the platform's demo data plus the **snapshot of the copies**. A topic exchange keeps no history (TDD ADR-04), so a service born today has to start from a snapshot; here the snapshot is part of the seed, and the read-through fills any gap.
```sql
-- Demo data for tasks-service: the platform's three projects, eight tasks and three comments, plus the copies of
-- team, membership and user facts that teams-service owns (a topic exchange keeps no history, so a new service starts from a snapshot).
-- Every insert is recorded in audit_log with alice as the actor.
SELECT set_config('app.current_user_id', 'a11ce000-0000-4000-8000-000000000001', false);

INSERT INTO team_refs (team_id) VALUES
    ('7ea00000-0000-4000-8000-000000000001'),
    ('7ea00000-0000-4000-8000-000000000002');

INSERT INTO member_refs (team_id, user_id, role) VALUES
    ('7ea00000-0000-4000-8000-000000000001', 'a11ce000-0000-4000-8000-000000000001', 'lead'),
    ('7ea00000-0000-4000-8000-000000000001', 'b0b00000-0000-4000-8000-000000000002', 'member'),
    ('7ea00000-0000-4000-8000-000000000001', 'ca401000-0000-4000-8000-000000000003', 'member'),
    ('7ea00000-0000-4000-8000-000000000002', 'ca401000-0000-4000-8000-000000000003', 'lead'),
    ('7ea00000-0000-4000-8000-000000000002', 'b0b00000-0000-4000-8000-000000000002', 'member');

INSERT INTO user_refs (id, username, display_name) VALUES
    ('a11ce000-0000-4000-8000-000000000001', 'alice', 'Alice Admin'),
    ('b0b00000-0000-4000-8000-000000000002', 'bob', 'Bob Member'),
    ('ca401000-0000-4000-8000-000000000003', 'carol', 'Carol Member');

INSERT INTO projects (id, team_id, key, name, description, created_by) VALUES
    ('9a000000-0000-4000-8000-000000000001', '7ea00000-0000-4000-8000-000000000001', 'PLAT', 'Platform Launch', 'Get the first release out.', 'a11ce000-0000-4000-8000-000000000001'),
    ('9a000000-0000-4000-8000-000000000002', '7ea00000-0000-4000-8000-000000000001', 'DOCS', 'Documentation', 'Guides and API reference.', 'a11ce000-0000-4000-8000-000000000001'),
    ('9a000000-0000-4000-8000-000000000003', '7ea00000-0000-4000-8000-000000000002', 'MOB', 'Mobile App', 'The Flutter client.', 'ca401000-0000-4000-8000-000000000003');

INSERT INTO tasks (id, project_id, title, description, status, priority, assignee_id, due_date, created_by) VALUES
    ('7a500000-0000-4000-8000-000000000001', '9a000000-0000-4000-8000-000000000001', 'Write the OpenAPI contract', 'Every endpoint and schema.', 'done', 'high', 'a11ce000-0000-4000-8000-000000000001', '2027-01-15', 'a11ce000-0000-4000-8000-000000000001'),
    ('7a500000-0000-4000-8000-000000000002', '9a000000-0000-4000-8000-000000000001', 'Design the database', 'Tables, indexes, stored procedures.', 'done', 'high', 'b0b00000-0000-4000-8000-000000000002', '2027-01-22', 'a11ce000-0000-4000-8000-000000000001'),
    ('7a500000-0000-4000-8000-000000000003', '9a000000-0000-4000-8000-000000000001', 'Configure Keycloak', 'Realm, clients, roles and users.', 'in_progress', 'urgent', 'ca401000-0000-4000-8000-000000000003', '2027-02-05', 'a11ce000-0000-4000-8000-000000000001'),
    ('7a500000-0000-4000-8000-000000000004', '9a000000-0000-4000-8000-000000000001', 'Run the conformance script', 'All checks green on every backend.', 'todo', 'medium', NULL, '2027-02-19', 'b0b00000-0000-4000-8000-000000000002'),
    ('7a500000-0000-4000-8000-000000000005', '9a000000-0000-4000-8000-000000000001', 'Add rate limiting', 'RateLimit headers and 429 responses.', 'blocked', 'medium', 'b0b00000-0000-4000-8000-000000000002', NULL, 'a11ce000-0000-4000-8000-000000000001'),
    ('7a500000-0000-4000-8000-000000000006', '9a000000-0000-4000-8000-000000000002', 'Write the getting started guide', 'From clone to first request.', 'todo', 'low', 'ca401000-0000-4000-8000-000000000003', '2027-03-01', 'a11ce000-0000-4000-8000-000000000001'),
    ('7a500000-0000-4000-8000-000000000007', '9a000000-0000-4000-8000-000000000003', 'Sign in with PKCE', 'Authorization code flow on a phone.', 'in_progress', 'high', 'ca401000-0000-4000-8000-000000000003', '2027-02-12', 'ca401000-0000-4000-8000-000000000003'),
    ('7a500000-0000-4000-8000-000000000008', '9a000000-0000-4000-8000-000000000003', 'Cache tasks offline', 'Show the last list without a network.', 'todo', 'medium', 'b0b00000-0000-4000-8000-000000000002', NULL, 'ca401000-0000-4000-8000-000000000003');

INSERT INTO comments (id, task_id, author_id, body) VALUES
    ('c0000000-0000-4000-8000-000000000001', '7a500000-0000-4000-8000-000000000003', 'a11ce000-0000-4000-8000-000000000001', 'Remember to turn on brute-force protection.'),
    ('c0000000-0000-4000-8000-000000000002', '7a500000-0000-4000-8000-000000000003', 'ca401000-0000-4000-8000-000000000003', 'Done in the realm file, checking the token lifetimes next.'),
    ('c0000000-0000-4000-8000-000000000003', '7a500000-0000-4000-8000-000000000007', 'b0b00000-0000-4000-8000-000000000002', 'The emulator needs adb reverse for port 8180.');
```

### Step 3. Compose
Folder `microservices`. The only changes are a new `tasks-service` block (its own connection string, role and password; it waits for the database **and** for `teams-service`, because it calls it on a miss) and `depends_on` for the gateway. The init script of chapter 2 notices `db/tasks.sql` and creates the `tasks` database and the role `tasks_app` by itself.

**File: `docker-compose.yml`**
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

  tasks-service:
    <<: *service
    build:
      context: .
      args:
        SERVICE: TasksService
    image: code101/ms-tasks-service:1.0
    environment:
      ConnectionStrings__Default: "Host=db;Port=5432;Database=tasks;Username=tasks_app;Password=${TASKS_DB_PASSWORD};Timeout=5"
      Services__Teams__BaseUrl: "http://teams-service:8080"
    depends_on:
      db:
        condition: service_healthy
      teams-service:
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
      tasks-service:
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
The environment variable `Services__Teams__BaseUrl` is the configuration key `Services:Teams:BaseUrl`: **the address of another service is configuration, never a constant in code**.

### Step 4. The gateway learns the tasks routes
**File: `src/Gateway/routes.tasks.json`**: the routes for tasks-service. `/v1/teams/{teamId}/projects` has `Order: 10`, which beats chapter 1's `teams-teams-sub` (`/v1/teams/{**rest}`, order 20): a more specific path with a lower order number wins, so **the same URL prefix goes to two services**. The audit route matches `entityType` against `project`, `task` or `comment` (order 5), the mirror of the teams one.
```json
{
  "ReverseProxy": {
    "Routes": {
      "tasks-team-projects": {
        "ClusterId": "tasks",
        "AuthorizationPolicy": "authenticated",
        "Order": 10,
        "Match": { "Path": "/v1/teams/{teamId}/projects" }
      },
      "tasks-projects": {
        "ClusterId": "tasks",
        "AuthorizationPolicy": "authenticated",
        "Match": { "Path": "/v1/projects/{**rest}" }
      },
      "tasks-tasks": {
        "ClusterId": "tasks",
        "AuthorizationPolicy": "authenticated",
        "Match": { "Path": "/v1/tasks/{**rest}" }
      },
      "tasks-comments": {
        "ClusterId": "tasks",
        "AuthorizationPolicy": "authenticated",
        "Match": { "Path": "/v1/comments/{**rest}" }
      },
      "audit-tasks": {
        "ClusterId": "tasks",
        "AuthorizationPolicy": "authenticated",
        "Order": 5,
        "Match": {
          "Path": "/v1/audit-log",
          "QueryParameters": [
            { "Name": "entityType", "Values": [ "project", "task", "comment" ], "Mode": "Exact" }
          ]
        }
      }
    },
    "Clusters": {
      "tasks": {
        "Destinations": {
          "tasks-service": { "Address": "http://tasks-service:8080/" }
        },
        "HttpRequest": { "ActivityTimeout": "00:00:30" }
      }
    }
  },
  "Health": {
    "Services": {
      "tasks": { "Url": "http://tasks-service:8080/health/ready", "Critical": true }
    }
  }
}
```
**File: `src/Gateway/Program.cs`** (one new line)
```csharp
using Code101.Gateway;
using Code101.Kit;

var builder = WebApplication.CreateBuilder(args);

// One routes file per service: a chapter that adds a service adds a file and one line here.
builder.Configuration.AddJsonFile("routes.teams.json", optional: false, reloadOnChange: false);
builder.Configuration.AddJsonFile("routes.tasks.json", optional: false, reloadOnChange: false);

builder.AddKitDefaults("gateway");
builder.Services.AddGatewayHealth();
// The routes carry the policy name "authenticated". Until chapter 4 it lets everyone in, so the route files never have to change.
builder.Services.AddAuthorization(options => options.AddPolicy("authenticated", policy => policy.RequireAssertion(_ => true)));
builder.Services.AddReverseProxy().LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

var app = builder.Build();

app.UseKitDefaults();
app.UseAuthorization();
app.MapKitHealth();
app.MapGatewayHealth();
app.MapReverseProxy();

app.Run();
```
**File: `Microservices.slnx`**
```xml
<Solution>
  <Folder Name="/src/">
    <Project Path="src/Kit/Kit.csproj" />
    <Project Path="src/Gateway/Gateway.csproj" />
    <Project Path="src/TeamsService/TeamsService.csproj" />
    <Project Path="src/TasksService/TasksService.csproj" />
  </Folder>
</Solution>
```

### Step 5. The tasks-service project and data layer
Folder `microservices`:
```powershell
mkdir src/TasksService, src/TasksService/Data, src/TasksService/Access, src/TasksService/Endpoints, src/TasksService/Messaging
```
**File: `src/TasksService/TasksService.csproj`**
```xml
<Project Sdk="Microsoft.NET.Sdk.Web">

  <ItemGroup>
    <ProjectReference Include="..\Kit\Kit.csproj" />
  </ItemGroup>

</Project>
```
**File: `src/TasksService/Data/Entities.cs`**: the tables as classes. Note `Comment.Author` points to a `UserRef`, a *copy*, and `Project.HeldAt`.
```csharp
using Code101.Kit;

namespace Code101.TasksService.Data;

// Plain classes that mirror the tables in db/tasks.sql. The database owns the schema; EF Core only maps to it.

public sealed class Project : ICreated
{
    public Guid Id { get; set; }
    public Guid TeamId { get; set; }
    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public bool Archived { get; set; }
    public Guid CreatedBy { get; set; }

    // Set while a team deletion saga holds the project (chapter 6): it is invisible to every read from then on.
    public DateTimeOffset? HeldAt { get; set; }
    public int Version { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

// Named TaskItem so it never clashes with System.Threading.Tasks.Task.
public sealed class TaskItem : ICreated
{
    public Guid Id { get; set; }
    public Guid ProjectId { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string Status { get; set; } = "todo";
    public string Priority { get; set; } = "medium";
    public Guid? AssigneeId { get; set; }
    public DateOnly? DueDate { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public Guid CreatedBy { get; set; }
    public int Version { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed class Comment : ICreated
{
    public Guid Id { get; set; }
    public Guid TaskId { get; set; }
    public Guid AuthorId { get; set; }
    public string Body { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public UserRef? Author { get; set; }
}

// Copies of facts owned by teams-service. They are written by events and by the guarded read-through, never by a client request.
public sealed class TeamRef
{
    public Guid TeamId { get; set; }
}

public sealed class MemberRef
{
    public Guid TeamId { get; set; }
    public Guid UserId { get; set; }
    public string Role { get; set; } = "member";
}

public sealed class UserRef
{
    public Guid Id { get; set; }
    public string Username { get; set; } = "";
    public string DisplayName { get; set; } = "";
}
```
**File: `src/TasksService/Data/TasksDbContext.cs`**: the relationship `Comment.Author` exists **in the model only** (the database has no foreign key); it lets EF project a comment with its author's name in one query.
```csharp
using Code101.Kit;
using Microsoft.EntityFrameworkCore;

namespace Code101.TasksService.Data;

public sealed class TasksDbContext(DbContextOptions<TasksDbContext> options) : ServiceDbContext(options)
{
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<TaskItem> Tasks => Set<TaskItem>();
    public DbSet<Comment> Comments => Set<Comment>();
    public DbSet<TeamRef> TeamRefs => Set<TeamRef>();
    public DbSet<MemberRef> MemberRefs => Set<MemberRef>();
    public DbSet<UserRef> UserRefs => Set<UserRef>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        base.OnModelCreating(model);

        model.Entity<Project>().ToTable("projects");
        model.Entity<TaskItem>().ToTable("tasks");
        model.Entity<Comment>().ToTable("comments");
        model.Entity<TeamRef>().ToTable("team_refs").HasKey(t => t.TeamId);
        model.Entity<MemberRef>().ToTable("member_refs").HasKey(m => new { m.TeamId, m.UserId });
        model.Entity<UserRef>().ToTable("user_refs");

        // The relationship exists in the model only (there is no foreign key in the database): it lets a comment be projected with its author.
        model.Entity<Comment>().HasOne(c => c.Author).WithMany().HasForeignKey(c => c.AuthorId);

        // Columns the database fills in (defaults and triggers). Version is also the concurrency token.
        foreach (var versioned in new[] { typeof(Project), typeof(TaskItem) })
        {
            model.Entity(versioned).Property(nameof(Project.Version)).IsConcurrencyToken().ValueGeneratedOnAddOrUpdate();
            model.Entity(versioned).Property(nameof(Project.CreatedAt)).ValueGeneratedOnAdd();
            model.Entity(versioned).Property(nameof(Project.UpdatedAt)).ValueGeneratedOnAddOrUpdate();
        }
        model.Entity<TaskItem>().Property(t => t.CompletedAt).ValueGeneratedOnAddOrUpdate();
        model.Entity<Comment>().Property(c => c.CreatedAt).ValueGeneratedOnAdd();

        model.UseSnakeCaseColumns();
    }
}
```
**File: `src/TasksService/Data/Dtos.cs`**
```csharp
using System.Linq.Expressions;

namespace Code101.TasksService.Data;

public sealed record UserSummaryDto(Guid Id, string Username, string DisplayName);

public sealed record ProjectDto(
    Guid Id,
    Guid TeamId,
    string Key,
    string Name,
    string Description,
    bool Archived,
    int Version,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record TaskDto(
    Guid Id,
    Guid ProjectId,
    string Title,
    string Description,
    string Status,
    string Priority,
    Guid? AssigneeId,
    DateOnly? DueDate,
    DateTimeOffset? CompletedAt,
    Guid CreatedBy,
    int Version,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record CommentDto(Guid Id, Guid TaskId, UserSummaryDto Author, string Body, DateTimeOffset CreatedAt);

// Entity to DTO mappings written as expression trees, so EF Core turns them into a SELECT of just those columns.
public static class Projections
{
    public static readonly Expression<Func<Project, ProjectDto>> ToProject = p =>
        new ProjectDto(p.Id, p.TeamId, p.Key, p.Name, p.Description, p.Archived, p.Version, p.CreatedAt, p.UpdatedAt);

    public static readonly Expression<Func<TaskItem, TaskDto>> ToTask = t =>
        new TaskDto(t.Id, t.ProjectId, t.Title, t.Description, t.Status, t.Priority, t.AssigneeId, t.DueDate,
            t.CompletedAt, t.CreatedBy, t.Version, t.CreatedAt, t.UpdatedAt);

    public static readonly Expression<Func<Comment, CommentDto>> ToComment = c =>
        new CommentDto(c.Id, c.TaskId, new UserSummaryDto(c.Author!.Id, c.Author.Username, c.Author.DisplayName), c.Body,
            c.CreatedAt);
}
```
**File: `src/TasksService/Messaging/Events.cs`**: the two events tasks-service will publish (chapter 5): a task was assigned, a task was completed. They are only recorded in the outbox for now.
```csharp
namespace Code101.TasksService.Messaging;

// What tasks-service tells the rest of the system. The records are the payload of the event of the same name (TDD section 6.1).
// Chapter 3 only records them in the outbox table; chapter 5 publishes them.
public sealed record TaskAssigned(Guid TaskId, Guid ProjectId, Guid TeamId, string Title, Guid AssigneeId, Guid AssignedBy);

public sealed record TaskCompleted(Guid TaskId, Guid ProjectId, Guid TeamId, string Title, Guid CompletedBy, Guid CreatedBy);
```

### Step 6. Who may do what: the replica and the read-through
This is the heart of the chapter. Three small classes.

**File: `src/TasksService/Access/TeamsClient.cs`**: the **only** synchronous call this service makes. It relays the caller's credentials (so teams-service authorizes the same user; chapter 4 explains), returns `null` for a 404 (team unknown or being deleted) and turns a network failure into a **503 problem** instead of an unexplained 500. `MembershipReply` is this service's *own* copy of the answer's shape: the consumer owns its expectation (chapter 7 tests that the producer still matches).
```csharp
using System.Net;
using Code101.Kit;

namespace Code101.TasksService.Access;

// The answer of teams-service's internal membership call. This is tasks-service's OWN copy of the shape (the consumer owns it);
// the contract test in chapter 7 checks that teams-service still produces it.
public sealed record MembershipReply(Guid TeamId, string TeamName, Guid UserId, string? Role);

// The only synchronous call tasks-service makes to another service (ADR-09). Chapter 6 adds timeouts, retries, a circuit breaker and a bulkhead to it.
public sealed class TeamsClient(HttpClient http, IHttpContextAccessor accessor)
{
    // Null when the team does not exist (or is being deleted). Otherwise the user's role in it, null when not a member.
    public async Task<MembershipReply?> GetMembershipAsync(Guid teamId, Guid userId, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/internal/teams/{teamId}/members/{userId}");
        // Relay the caller's own credentials, so the callee authorizes the same user (ADR-10).
        var incoming = accessor.HttpContext?.Request.Headers;
        if (incoming is not null)
        {
            foreach (var name in new[] { "Authorization", DevStandInHandler.Header })
            {
                if (incoming.TryGetValue(name, out var value))
                {
                    request.Headers.TryAddWithoutValidation(name, value.ToString());
                }
            }
        }
        try
        {
            using var response = await http.SendAsync(request, ct);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<MembershipReply>(ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            throw ProblemException.Unavailable("teams-service did not answer in time.");
        }
    }
}
```
**File: `src/TasksService/Access/TeamDirectory.cs`**: **read the two numbered paths.** (1) The copy answers: return at once, no network. (2) The copy cannot answer: ask teams-service **once**, store the answer (`ON CONFLICT` makes the insert safe under concurrency), return it. `needMembership` says whether a missing membership row is a gap (a normal user, or an assignee check) or fine (an admin only needs the team to exist).
```csharp
using Code101.Kit;
using Code101.TasksService.Data;
using Microsoft.EntityFrameworkCore;

namespace Code101.TasksService.Access;

public sealed record TeamStanding(bool TeamExists, string? Role);

// What does tasks-service know about a user in a team? It looks at its own copy first (team_refs, member_refs). Only when the
// copy cannot answer does it ask teams-service, once, and it stores the answer. That is the whole price of not sharing a database.
public sealed class TeamDirectory(TasksDbContext db, TeamsClient teams)
{
    // needMembership: the caller needs to know the user's role (a non-admin caller, or an assignee check).
    // An admin only needs the team to exist, so a missing membership row is not a reason to call teams-service.
    public async Task<TeamStanding> StandingAsync(Guid teamId, Guid userId, bool needMembership, CancellationToken ct)
    {
        var known = await db.TeamRefs.AnyAsync(t => t.TeamId == teamId, ct);
        var role = await db.MemberRefs.Where(m => m.TeamId == teamId && m.UserId == userId)
            .Select(m => m.Role)
            .FirstOrDefaultAsync(ct);
        if (known && (role is not null || !needMembership))
        {
            return new TeamStanding(true, role);
        }

        // A miss: the team is new to us, or the member was added moments ago and the event has not arrived.
        var reply = await teams.GetMembershipAsync(teamId, userId, ct);
        if (reply is null)
        {
            return new TeamStanding(false, null);
        }
        await db.Database.ExecuteSqlAsync($"INSERT INTO team_refs (team_id) VALUES ({teamId}) ON CONFLICT DO NOTHING", ct);
        if (reply.Role is not null)
        {
            await db.Database.ExecuteSqlAsync(
                $"""
                 INSERT INTO member_refs (team_id, user_id, role) VALUES ({teamId}, {userId}, {reply.Role})
                 ON CONFLICT (team_id, user_id) DO UPDATE SET role = EXCLUDED.role
                 """, ct);
        }
        return new TeamStanding(true, reply.Role);
    }
}
```
**File: `src/TasksService/Access/TeamAccess.cs`**: the same 404/403 rules as chapter 2, now built on `TeamDirectory`. A project, or a task, is first mapped to its team id from **local** data (and a project that a saga holds, `HeldAt` set, answers 404 like a missing one).
```csharp
using Code101.Kit;
using Code101.TasksService.Data;
using Microsoft.EntityFrameworkCore;

namespace Code101.TasksService.Access;

public enum TeamLevel
{
    Member,
    Lead,
}

// Object-level authorization, as in teams-service, but the facts come from TeamDirectory (a local copy plus a guarded call)
// instead of a local table. A user who cannot see a team gets 404 for everything in it; a member who may see it but not change
// it gets 403. Admins may do everything. Projects that a deletion saga holds do not exist for anyone.
public sealed class TeamAccess(TasksDbContext db, TeamDirectory directory, CurrentUser user)
{
    public async Task RequireTeamAsync(Guid teamId, TeamLevel level, CancellationToken ct, string what = "Team")
    {
        var standing = await directory.StandingAsync(teamId, user.Id, !user.IsAdmin, ct);
        if (!standing.TeamExists || (standing.Role is null && !user.IsAdmin))
        {
            throw ProblemException.NotFound(what);
        }
        if (level == TeamLevel.Lead && !user.IsAdmin && standing.Role != "lead")
        {
            throw ProblemException.Forbidden("Only a team lead or an admin can do this.");
        }
    }

    public async Task<Guid> RequireProjectAsync(Guid projectId, TeamLevel level, CancellationToken ct, string what = "Project")
    {
        var teamId = await db.Projects.Where(p => p.Id == projectId && p.HeldAt == null)
                         .Select(p => (Guid?)p.TeamId)
                         .SingleOrDefaultAsync(ct)
                     ?? throw ProblemException.NotFound(what);
        await RequireTeamAsync(teamId, level, ct, what);
        return teamId;
    }

    public async Task<Guid> RequireTaskAsync(Guid taskId, TeamLevel level, CancellationToken ct, string what = "Task")
    {
        var projectId = await db.Tasks.Where(t => t.Id == taskId)
                            .Select(t => (Guid?)t.ProjectId)
                            .SingleOrDefaultAsync(ct)
                        ?? throw ProblemException.NotFound(what);
        return await RequireProjectAsync(projectId, level, ct, what);
    }

    // A task may only be given to someone who belongs to the project's team.
    public async Task EnsureAssigneeAsync(Guid teamId, Guid? assigneeId, CancellationToken ct)
    {
        if (assigneeId is { } id && (await directory.StandingAsync(teamId, id, true, ct)).Role is null)
        {
            throw ProblemException.Unprocessable("The assignee is not a member of the project's team.");
        }
    }
}
```

### Step 7. The endpoints
Same patterns as chapter 2: a static class with a `Map...` method, handlers as methods, `RequireAuthorization(policy)` for scope and role, `TeamAccess` for the team rules.

**File: `src/TasksService/Endpoints/ProjectEndpoints.cs`**
```csharp
using System.Text.RegularExpressions;
using Code101.Kit;
using Code101.TasksService.Access;
using Code101.TasksService.Data;
using Microsoft.EntityFrameworkCore;

namespace Code101.TasksService.Endpoints;

public sealed record ListProjectsQuery(bool? Archived, string? Sort, int? Limit, string? Cursor);

public sealed class CreateProjectRequest
{
    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Description { get; set; }
}

public sealed class UpdateProjectRequest
{
    public Optional<string> Name { get; set; }
    public Optional<string> Description { get; set; }
    public Optional<bool?> Archived { get; set; }
}

public static partial class ProjectEndpoints
{
    public static IEndpointRouteBuilder MapProjects(this IEndpointRouteBuilder app)
    {
        var inTeam = app.MapGroup("/v1/teams/{teamId}/projects");
        inTeam.MapGet("", ListAsync).RequireAuthorization(AccessPolicies.Read);
        inTeam.MapPost("", CreateAsync).RequireAuthorization(AccessPolicies.Write);

        var projects = app.MapGroup("/v1/projects");
        projects.MapGet("/{projectId}", GetAsync).RequireAuthorization(AccessPolicies.Read);
        projects.MapPatch("/{projectId}", UpdateAsync).RequireAuthorization(AccessPolicies.Write);
        projects.MapDelete("/{projectId}", DeleteAsync).RequireAuthorization(AccessPolicies.Write);
        return app;
    }

    [GeneratedRegex("^[A-Z][A-Z0-9]{1,9}$")]
    private static partial Regex KeyPattern();

    // GET /v1/teams/{teamId}/projects: archived projects are hidden unless archived=true.
    private static async Task<IResult> ListAsync(Guid teamId, [AsParameters] ListProjectsQuery q, TasksDbContext db,
        TeamAccess access, CancellationToken ct)
    {
        var limit = Paging.CheckLimit(q.Limit);
        var descending = Paging.CheckSort(q.Sort) == "-createdAt";
        await access.RequireTeamAsync(teamId, TeamLevel.Member, ct);
        var archived = q.Archived ?? false;
        var ordered = db.Projects.AsNoTracking()
            .Where(p => p.TeamId == teamId && p.Archived == archived && p.HeldAt == null)
            .AfterCreatedCursor(q.Cursor, descending)
            .OrderByCreated(descending);
        var page = await Paging.ToPageAsync(ordered.Select(Projections.ToProject), limit,
            p => Paging.CreatedCursor(p.CreatedAt, p.Id), ct);
        return Results.Ok(page);
    }

    // POST /v1/teams/{teamId}/projects (lead or admin): a duplicate key in the team is a 409 from the unique constraint.
    private static async Task<IResult> CreateAsync(Guid teamId, HttpContext http, TasksDbContext db, CurrentUser user,
        TeamAccess access, CancellationToken ct)
    {
        var request = await Bodies.ReadAsync<CreateProjectRequest>(http);
        new Validator()
            .Check(KeyPattern().IsMatch(request.Key), "/key", "must be 2 to 10 characters: A to Z first, then A to Z or 0 to 9")
            .Check(request.Name.Trim().Length is >= 1 and <= 120, "/name", "must be between 1 and 120 characters")
            .Check(request.Description is null || request.Description.Length <= 2000, "/description", "must be at most 2000 characters")
            .ThrowIfInvalid();
        await access.RequireTeamAsync(teamId, TeamLevel.Lead, ct);
        var (project, replayed) = await Idempotency.RunAsync(db, http, user.Id, http.Key(), request, async () =>
        {
            var entity = new Project
            {
                TeamId = teamId,
                Key = request.Key,
                Name = request.Name.Trim(),
                Description = request.Description ?? "",
                CreatedBy = user.Id,
            };
            db.Projects.Add(entity);
            await db.SaveChangesAsync(ct);
            return await db.Projects.AsNoTracking().Where(p => p.Id == entity.Id).Select(Projections.ToProject).SingleAsync(ct);
        }, ct);
        ResponseHeaders.Created(http, $"/v1/projects/{project.Id}", project.Version, replayed);
        return Results.Json(project, statusCode: StatusCodes.Status201Created);
    }

    // GET /v1/projects/{projectId}: a project of one of the caller's teams, with its ETag.
    private static async Task<IResult> GetAsync(Guid projectId, HttpContext http, TasksDbContext db, TeamAccess access, CancellationToken ct)
    {
        await access.RequireProjectAsync(projectId, TeamLevel.Member, ct);
        var project = await db.Projects.AsNoTracking().Where(p => p.Id == projectId).Select(Projections.ToProject).SingleAsync(ct);
        ETags.Set(http, project.Version);
        return Results.Ok(project);
    }

    // PATCH /v1/projects/{projectId} (lead or admin): rename, describe, archive or restore; guarded by If-Match.
    private static async Task<IResult> UpdateAsync(Guid projectId, HttpContext http, TasksDbContext db, CurrentUser user,
        TeamAccess access, CancellationToken ct)
    {
        await access.RequireProjectAsync(projectId, TeamLevel.Lead, ct);
        var expected = ETags.RequireIfMatch(http.Request.Headers.IfMatch.FirstOrDefault());
        var request = await Bodies.ReadAsync<UpdateProjectRequest>(http);
        new Validator()
            .Check(request.Name.IsSet || request.Description.IsSet || request.Archived.IsSet, "",
                "send at least one of name, description and archived")
            .Check(!request.Name.IsSet || request.Name.Value is { } n && n.Trim().Length is >= 1 and <= 120, "/name",
                "must be between 1 and 120 characters")
            .Check(!request.Description.IsSet || request.Description.Value is { Length: <= 2000 }, "/description",
                "must be at most 2000 characters")
            .Check(!request.Archived.IsSet || request.Archived.Value is not null, "/archived", "must be true or false")
            .ThrowIfInvalid();
        var updated = await db.WriteAsync(user.Id, async () =>
        {
            var project = await db.Projects.SingleAsync(p => p.Id == projectId, ct);
            ETags.EnsureCurrent(project.Version, expected, "project");
            if (request.Name.IsSet)
            {
                project.Name = request.Name.Value!.Trim();
            }
            if (request.Description.IsSet)
            {
                project.Description = request.Description.Value!;
            }
            if (request.Archived.IsSet)
            {
                project.Archived = request.Archived.Value!.Value;
            }
            await db.SaveChangesAsync(ct);
            return await db.Projects.AsNoTracking().Where(p => p.Id == projectId).Select(Projections.ToProject).SingleAsync(ct);
        }, ct);
        ETags.Set(http, updated.Version);
        return Results.Ok(updated);
    }

    // DELETE /v1/projects/{projectId} (lead or admin): the database cascades to the project's tasks and comments.
    private static async Task<IResult> DeleteAsync(Guid projectId, TasksDbContext db, CurrentUser user, TeamAccess access, CancellationToken ct)
    {
        await access.RequireProjectAsync(projectId, TeamLevel.Lead, ct);
        await db.WriteAsync(user.Id, () => db.Projects.Where(p => p.Id == projectId).ExecuteDeleteAsync(ct), ct);
        return Results.NoContent();
    }
}
```
**File: `src/TasksService/Endpoints/TaskEndpoints.cs`**: seven operations. Notice: list filters (`status` and `priority` repeatable, `dueBefore`, `dueAfter`, `q`), three sort orders (`dueDate` puts undated tasks last, and its cursor must say so); `GetAsync` answers **304** when `If-None-Match` still matches; `CompleteAsync` and `ReassignAsync` call the stored functions and record `task.completed` / `task.assigned` **in the same transaction**, `task.completed` only when the task was not already done (so a retried `complete` does not repeat the event); `ReassignAsync` calls `EnsureAssigneeAsync` first, which refreshes the membership copy that the SQL function reads.
```csharp
using Code101.Kit;
using Code101.TasksService.Access;
using Code101.TasksService.Data;
using Code101.TasksService.Messaging;
using Microsoft.EntityFrameworkCore;

namespace Code101.TasksService.Endpoints;

// The allowed values; they match the CHECK constraints on the tasks table.
public static class TaskRules
{
    public static readonly string[] Statuses = ["todo", "in_progress", "blocked", "done", "cancelled"];
    public static readonly string[] Priorities = ["low", "medium", "high", "urgent"];

    public static bool IsTitle(string? title) => title is not null && title.Trim().Length is >= 1 and <= 200;

    public static bool IsDescription(string? text) => text is not null && text.Length <= 10000;
}

public sealed record ListTasksQuery(string[]? Status, string[]? Priority, Guid? AssigneeId, DateOnly? DueBefore, DateOnly? DueAfter,
    string? Q, string? Sort, int? Limit, string? Cursor);

public sealed class CreateTaskRequest
{
    public string Title { get; set; } = "";
    public string? Description { get; set; }
    public string? Priority { get; set; }
    public Guid? AssigneeId { get; set; }
    public DateOnly? DueDate { get; set; }
}

public sealed class UpdateTaskRequest
{
    public Optional<string> Title { get; set; }
    public Optional<string> Description { get; set; }
    public Optional<string> Status { get; set; }
    public Optional<string> Priority { get; set; }
    public Optional<Guid?> AssigneeId { get; set; }
    public Optional<DateOnly?> DueDate { get; set; }
}

public sealed class ReassignRequest
{
    // Optional<T> so that a missing assigneeId (an error) differs from an explicit null (unassign).
    public Optional<Guid?> AssigneeId { get; set; }
}

public static class TaskEndpoints
{
    public static IEndpointRouteBuilder MapTasks(this IEndpointRouteBuilder app)
    {
        var inProject = app.MapGroup("/v1/projects/{projectId}/tasks");
        inProject.MapGet("", ListAsync).RequireAuthorization(AccessPolicies.Read);
        inProject.MapPost("", CreateAsync).RequireAuthorization(AccessPolicies.Write);

        var tasks = app.MapGroup("/v1/tasks");
        tasks.MapGet("/{taskId}", GetAsync).RequireAuthorization(AccessPolicies.Read);
        tasks.MapPatch("/{taskId}", UpdateAsync).RequireAuthorization(AccessPolicies.Write);
        tasks.MapDelete("/{taskId}", DeleteAsync).RequireAuthorization(AccessPolicies.Write);
        tasks.MapPost("/{taskId}/complete", CompleteAsync).RequireAuthorization(AccessPolicies.Write);
        tasks.MapPost("/{taskId}/reassign", ReassignAsync).RequireAuthorization(AccessPolicies.Write);
        return app;
    }

    // GET /v1/projects/{projectId}/tasks: filters, three sort orders and keyset paging.
    private static async Task<IResult> ListAsync(Guid projectId, [AsParameters] ListTasksQuery q, TasksDbContext db,
        TeamAccess access, CancellationToken ct)
    {
        var limit = Paging.CheckLimit(q.Limit);
        var sort = Paging.CheckSort(q.Sort, "dueDate");
        var statuses = q.Status ?? [];
        var priorities = q.Priority ?? [];
        if (statuses.Any(s => !TaskRules.Statuses.Contains(s)) || priorities.Any(p => !TaskRules.Priorities.Contains(p)))
        {
            throw ProblemException.BadRequest("status or priority is not one of the allowed values.");
        }
        await access.RequireProjectAsync(projectId, TeamLevel.Member, ct);

        var query = db.Tasks.AsNoTracking().Where(t => t.ProjectId == projectId);
        if (statuses.Length > 0)
        {
            query = query.Where(t => statuses.Contains(t.Status));
        }
        if (priorities.Length > 0)
        {
            query = query.Where(t => priorities.Contains(t.Priority));
        }
        if (q.AssigneeId is { } assignee)
        {
            query = query.Where(t => t.AssigneeId == assignee);
        }
        if (q.DueBefore is { } before)
        {
            query = query.Where(t => t.DueDate <= before);
        }
        if (q.DueAfter is { } after)
        {
            query = query.Where(t => t.DueDate >= after);
        }
        if (!string.IsNullOrWhiteSpace(q.Q))
        {
            var pattern = Like.Contains(q.Q.Trim());
            query = query.Where(t => EF.Functions.ILike(t.Title, pattern, Like.EscapeChar));
        }

        var page = sort == "dueDate"
            ? await Paging.ToPageAsync(AfterDueCursor(query, q.Cursor)
                    .OrderBy(t => t.DueDate == null).ThenBy(t => t.DueDate).ThenBy(t => t.Id)
                    .Select(Projections.ToTask), limit,
                t => Paging.Encode(t.DueDate?.ToString("O"), t.Id.ToString()), ct)
            : await Paging.ToPageAsync(query.AfterCreatedCursor(q.Cursor, sort == "-createdAt")
                    .OrderByCreated(sort == "-createdAt")
                    .Select(Projections.ToTask), limit,
                t => Paging.CreatedCursor(t.CreatedAt, t.Id), ct);
        return Results.Ok(page);
    }

    // Order is due date ascending with undated tasks last, so "after" the last undated task means only undated tasks.
    private static IQueryable<TaskItem> AfterDueCursor(IQueryable<TaskItem> query, string? cursor)
    {
        if (cursor is null)
        {
            return query;
        }
        var data = Paging.Decode(cursor);
        var id = Paging.ParseId(data.Id);
        if (data.Value is null)
        {
            return query.Where(t => t.DueDate == null && t.Id.CompareTo(id) > 0);
        }
        if (!DateOnly.TryParseExact(data.Value, "O", out var due))
        {
            throw ProblemException.BadRequest("The cursor is not valid.");
        }
        return query.Where(t => t.DueDate == null || t.DueDate > due || (t.DueDate == due && t.Id.CompareTo(id) > 0));
    }

    // GET /v1/tasks/{taskId}: answers 304 with no body when the client's If-None-Match is still the current ETag.
    private static async Task<IResult> GetAsync(Guid taskId, HttpContext http, TasksDbContext db, TeamAccess access, CancellationToken ct)
    {
        await access.RequireTaskAsync(taskId, TeamLevel.Member, ct);
        var task = await db.Tasks.AsNoTracking().Where(t => t.Id == taskId).Select(Projections.ToTask).SingleAsync(ct);
        ETags.Set(http, task.Version);
        if (ETags.IsNotModified(http.Request.Headers.IfNoneMatch.FirstOrDefault(), task.Version))
        {
            return Results.StatusCode(StatusCodes.Status304NotModified);
        }
        return Results.Ok(task);
    }

    // POST /v1/projects/{projectId}/tasks (any member): an archived project accepts no new tasks.
    private static async Task<IResult> CreateAsync(Guid projectId, HttpContext http, TasksDbContext db, CurrentUser user,
        TeamAccess access, CancellationToken ct)
    {
        var request = await Bodies.ReadAsync<CreateTaskRequest>(http);
        new Validator()
            .Check(TaskRules.IsTitle(request.Title), "/title", "must be between 1 and 200 characters")
            .Check(request.Description is null || TaskRules.IsDescription(request.Description), "/description",
                "must be at most 10000 characters")
            .Check(request.Priority is null || TaskRules.Priorities.Contains(request.Priority), "/priority",
                "must be low, medium, high or urgent")
            .ThrowIfInvalid();
        var teamId = await access.RequireProjectAsync(projectId, TeamLevel.Member, ct);
        if (await db.Projects.AnyAsync(p => p.Id == projectId && p.Archived, ct))
        {
            throw ProblemException.Conflict("The project is archived.", "project_archived");
        }
        await access.EnsureAssigneeAsync(teamId, request.AssigneeId, ct);
        var (task, replayed) = await Idempotency.RunAsync(db, http, user.Id, http.Key(), request, async () =>
        {
            var entity = new TaskItem
            {
                ProjectId = projectId,
                Title = request.Title.Trim(),
                Description = request.Description ?? "",
                Priority = request.Priority ?? "medium",
                AssigneeId = request.AssigneeId,
                DueDate = request.DueDate,
                CreatedBy = user.Id,
            };
            db.Tasks.Add(entity);
            await db.SaveChangesAsync(ct);
            if (entity.AssigneeId is { } assignee)
            {
                db.Emit("task.assigned", new TaskAssigned(entity.Id, projectId, teamId, entity.Title, assignee, user.Id));
            }
            return await db.Tasks.AsNoTracking().Where(t => t.Id == entity.Id).Select(Projections.ToTask).SingleAsync(ct);
        }, ct);
        ResponseHeaders.Created(http, $"/v1/tasks/{task.Id}", task.Version, replayed);
        return Results.Json(task, statusCode: StatusCodes.Status201Created);
    }

    // PATCH /v1/tasks/{taskId} (any member): JSON Merge Patch. A field that is absent stays; null clears assigneeId and dueDate.
    // If-Match is checked twice: against the row we just read (a clear 412) and again by the UPDATE itself (version = expected).
    private static async Task<IResult> UpdateAsync(Guid taskId, HttpContext http, TasksDbContext db, CurrentUser user,
        TeamAccess access, CancellationToken ct)
    {
        var teamId = await access.RequireTaskAsync(taskId, TeamLevel.Member, ct);
        var expected = ETags.RequireIfMatch(http.Request.Headers.IfMatch.FirstOrDefault());
        var request = await Bodies.ReadAsync<UpdateTaskRequest>(http);
        new Validator()
            .Check(request.Title.IsSet || request.Description.IsSet || request.Status.IsSet || request.Priority.IsSet
                   || request.AssigneeId.IsSet || request.DueDate.IsSet, "", "send at least one field to change")
            .Check(!request.Title.IsSet || TaskRules.IsTitle(request.Title.Value), "/title", "must be between 1 and 200 characters")
            .Check(!request.Description.IsSet || TaskRules.IsDescription(request.Description.Value), "/description",
                "must be at most 10000 characters")
            .Check(!request.Status.IsSet || (request.Status.Value is not null && TaskRules.Statuses.Contains(request.Status.Value)),
                "/status", "must be todo, in_progress, blocked, done or cancelled")
            .Check(!request.Priority.IsSet || (request.Priority.Value is not null && TaskRules.Priorities.Contains(request.Priority.Value)),
                "/priority", "must be low, medium, high or urgent")
            .ThrowIfInvalid();
        if (request.AssigneeId.IsSet)
        {
            await access.EnsureAssigneeAsync(teamId, request.AssigneeId.Value, ct);
        }
        var updated = await db.WriteAsync(user.Id, async () =>
        {
            var task = await db.Tasks.SingleAsync(t => t.Id == taskId, ct);
            ETags.EnsureCurrent(task.Version, expected, "task");
            var previousAssignee = task.AssigneeId;
            if (request.Title.IsSet)
            {
                task.Title = request.Title.Value!.Trim();
            }
            if (request.Description.IsSet)
            {
                task.Description = request.Description.Value!;
            }
            if (request.Status.IsSet)
            {
                task.Status = request.Status.Value!;
            }
            if (request.Priority.IsSet)
            {
                task.Priority = request.Priority.Value!;
            }
            if (request.AssigneeId.IsSet)
            {
                task.AssigneeId = request.AssigneeId.Value;
            }
            if (request.DueDate.IsSet)
            {
                task.DueDate = request.DueDate.Value;
            }
            await db.SaveChangesAsync(ct);
            if (task.AssigneeId is { } assignee && assignee != previousAssignee)
            {
                db.Emit("task.assigned", new TaskAssigned(task.Id, task.ProjectId, teamId, task.Title, assignee, user.Id));
            }
            return await db.Tasks.AsNoTracking().Where(t => t.Id == taskId).Select(Projections.ToTask).SingleAsync(ct);
        }, ct);
        ETags.Set(http, updated.Version);
        return Results.Ok(updated);
    }

    // DELETE /v1/tasks/{taskId} (lead or admin): If-Match is optional here; when sent, the DELETE itself checks the version.
    private static async Task<IResult> DeleteAsync(Guid taskId, HttpContext http, TasksDbContext db, CurrentUser user,
        TeamAccess access, CancellationToken ct)
    {
        await access.RequireTaskAsync(taskId, TeamLevel.Lead, ct);
        var ifMatch = http.Request.Headers.IfMatch.FirstOrDefault();
        int? expected = ifMatch is null ? null : ETags.RequireIfMatch(ifMatch);
        var deleted = await db.WriteAsync(user.Id, () => db.Tasks
            .Where(t => t.Id == taskId && (expected == null || t.Version == expected))
            .ExecuteDeleteAsync(ct), ct);
        if (deleted == 0)
        {
            throw expected is null
                ? ProblemException.NotFound("Task")
                : ProblemException.PreconditionFailed("The task changed since you read it.");
        }
        return Results.NoContent();
    }

    // POST /v1/tasks/{taskId}/complete (any member): the stored function locks the row, checks the version and the rules.
    private static async Task<IResult> CompleteAsync(Guid taskId, HttpContext http, TasksDbContext db, CurrentUser user,
        TeamAccess access, CancellationToken ct)
    {
        var teamId = await access.RequireTaskAsync(taskId, TeamLevel.Member, ct);
        var expected = ETags.RequireIfMatch(http.Request.Headers.IfMatch.FirstOrDefault());
        var task = await db.WriteAsync(user.Id, async () =>
        {
            var wasDone = await db.Tasks.AsNoTracking().Where(t => t.Id == taskId).Select(t => t.Status == "done").SingleAsync(ct);
            await db.Tasks.FromSql($"SELECT * FROM complete_task({taskId}, {user.Id}, {expected})").AsNoTracking().ToListAsync(ct);
            var dto = await db.Tasks.AsNoTracking().Where(t => t.Id == taskId).Select(Projections.ToTask).SingleAsync(ct);
            if (!wasDone)
            {
                db.Emit("task.completed", new TaskCompleted(dto.Id, dto.ProjectId, teamId, dto.Title, user.Id, dto.CreatedBy));
            }
            return dto;
        }, ct);
        ETags.Set(http, task.Version);
        return Results.Ok(task);
    }

    // POST /v1/tasks/{taskId}/reassign (lead or admin): the stored function also checks the new assignee is in the team.
    private static async Task<IResult> ReassignAsync(Guid taskId, HttpContext http, TasksDbContext db, CurrentUser user,
        TeamAccess access, CancellationToken ct)
    {
        var teamId = await access.RequireTaskAsync(taskId, TeamLevel.Lead, ct);
        var expected = ETags.RequireIfMatch(http.Request.Headers.IfMatch.FirstOrDefault());
        var request = await Bodies.ReadAsync<ReassignRequest>(http);
        new Validator().Check(request.AssigneeId.IsSet, "/assigneeId", "is required; send null to unassign").ThrowIfInvalid();
        // Refreshes the local membership copy first, so the stored function (which reads the copy) sees a member added a moment ago.
        await access.EnsureAssigneeAsync(teamId, request.AssigneeId.Value, ct);
        var task = await db.WriteAsync(user.Id, async () =>
        {
            await db.Tasks.FromSql($"SELECT * FROM reassign_task({taskId}, {request.AssigneeId.Value}::uuid, {user.Id}, {expected})")
                .AsNoTracking().ToListAsync(ct);
            var dto = await db.Tasks.AsNoTracking().Where(t => t.Id == taskId).Select(Projections.ToTask).SingleAsync(ct);
            if (dto.AssigneeId is { } assignee)
            {
                db.Emit("task.assigned", new TaskAssigned(dto.Id, dto.ProjectId, teamId, dto.Title, assignee, user.Id));
            }
            return dto;
        }, ct);
        ETags.Set(http, task.Version);
        return Results.Ok(task);
    }
}
```
**File: `src/TasksService/Endpoints/CommentEndpoints.cs`**: the comment's author name is not a join to a `users` table (there is none here): `CreateAsync` upserts the author into `user_refs` **from the token's claims** in the same transaction, and the list projects the name from there.
```csharp
using Code101.Kit;
using Code101.TasksService.Access;
using Code101.TasksService.Data;
using Microsoft.EntityFrameworkCore;

namespace Code101.TasksService.Endpoints;

public sealed record ListCommentsQuery(int? Limit, string? Cursor);

public sealed class CreateCommentRequest
{
    public string Body { get; set; } = "";
}

public static class CommentEndpoints
{
    public static IEndpointRouteBuilder MapComments(this IEndpointRouteBuilder app)
    {
        var onTask = app.MapGroup("/v1/tasks/{taskId}/comments");
        onTask.MapGet("", ListAsync).RequireAuthorization(AccessPolicies.Read);
        onTask.MapPost("", CreateAsync).RequireAuthorization(AccessPolicies.Write);
        app.MapDelete("/v1/comments/{commentId}", DeleteAsync).RequireAuthorization(AccessPolicies.Write);
        return app;
    }

    // GET /v1/tasks/{taskId}/comments: oldest first, so a conversation reads from the top.
    private static async Task<IResult> ListAsync(Guid taskId, [AsParameters] ListCommentsQuery q, TasksDbContext db,
        TeamAccess access, CancellationToken ct)
    {
        var limit = Paging.CheckLimit(q.Limit);
        await access.RequireTaskAsync(taskId, TeamLevel.Member, ct);
        var ordered = db.Comments.AsNoTracking()
            .Where(c => c.TaskId == taskId)
            .AfterCreatedCursor(q.Cursor, descending: false)
            .OrderByCreated(descending: false);
        var page = await Paging.ToPageAsync(ordered.Select(Projections.ToComment), limit,
            c => Paging.CreatedCursor(c.CreatedAt, c.Id), ct);
        return Results.Ok(page);
    }

    // POST /v1/tasks/{taskId}/comments (any member): the author is always the caller. The author's name comes from the token's claims
    // and is stored in user_refs, because the users table belongs to teams-service.
    private static async Task<IResult> CreateAsync(Guid taskId, HttpContext http, TasksDbContext db, CurrentUser user,
        TeamAccess access, CancellationToken ct)
    {
        var request = await Bodies.ReadAsync<CreateCommentRequest>(http);
        new Validator().Check(request.Body.Trim().Length is >= 1 and <= 2000, "/body", "must be between 1 and 2000 characters")
            .ThrowIfInvalid();
        await access.RequireTaskAsync(taskId, TeamLevel.Member, ct);
        var (comment, replayed) = await Idempotency.RunAsync(db, http, user.Id, http.Key(), request, async () =>
        {
            var username = user.Username.Length <= 100 ? user.Username : user.Username[..100];
            var displayName = user.DisplayName ?? username;
            await db.Database.ExecuteSqlAsync(
                $"""
                 INSERT INTO user_refs (id, username, display_name) VALUES ({user.Id}, {username}, {displayName})
                 ON CONFLICT (id) DO UPDATE SET username = EXCLUDED.username, display_name = EXCLUDED.display_name
                 """, ct);
            var entity = new Comment { TaskId = taskId, AuthorId = user.Id, Body = request.Body.Trim() };
            db.Comments.Add(entity);
            await db.SaveChangesAsync(ct);
            return await db.Comments.AsNoTracking().Where(c => c.Id == entity.Id).Select(Projections.ToComment).SingleAsync(ct);
        }, ct);
        ResponseHeaders.Created(http, $"/v1/comments/{comment.Id}", null, replayed);
        return Results.Json(comment, statusCode: StatusCodes.Status201Created);
    }

    // DELETE /v1/comments/{commentId}: the author may delete their own comment; otherwise a team lead or an admin is needed.
    private static async Task<IResult> DeleteAsync(Guid commentId, TasksDbContext db, CurrentUser user, TeamAccess access, CancellationToken ct)
    {
        var comment = await db.Comments.AsNoTracking()
            .Where(c => c.Id == commentId)
            .Select(c => new { c.AuthorId, c.TaskId })
            .SingleOrDefaultAsync(ct) ?? throw ProblemException.NotFound("Comment");
        await access.RequireTaskAsync(comment.TaskId, comment.AuthorId == user.Id ? TeamLevel.Member : TeamLevel.Lead, ct, "Comment");
        await db.WriteAsync(user.Id, () => db.Comments.Where(c => c.Id == commentId).ExecuteDeleteAsync(ct), ct);
        return Results.NoContent();
    }
}
```
**File: `src/TasksService/Program.cs`**: `AddHttpClient<TeamsClient>` registers a typed client: the base address comes from configuration and the plain `Timeout` of 5 seconds is a first, crude guard (chapter 6 replaces it with a proper resilience pipeline).
```csharp
using Code101.Kit;
using Code101.TasksService.Access;
using Code101.TasksService.Data;
using Code101.TasksService.Endpoints;

var builder = WebApplication.CreateBuilder(args);
builder.AddKitDefaults("tasks-service");
builder.Services.AddKitData<TasksDbContext>(builder.Configuration);
// A stand-in for sign-in until chapter 4 (see DevStandInAuth.cs): requests carry the header X-Dev-User: alice, bob or carol.
builder.Services.AddDevStandIn();
builder.Services.AddKitAuthorization();

// The one synchronous call to another service. Chapter 6 adds the resilience handler here.
builder.Services.AddHttpClient<TeamsClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Services:Teams:BaseUrl"] ?? "http://teams-service:8080");
    client.Timeout = TimeSpan.FromSeconds(5);
});
builder.Services.AddScoped<TeamDirectory>();
builder.Services.AddScoped<TeamAccess>();

var app = builder.Build();

app.UseKitDefaults();
app.UseAuthentication();
app.UseAuthorization();

app.MapKitHealth();
app.MapProjects();
app.MapTasks();
app.MapComments();
app.MapKitAudit<TasksDbContext>();

app.Run();
```
**File: `src/TasksService/appsettings.json`**
```json
{
  "ConnectionStrings": {
    "Default": "Host=127.0.0.1;Port=5432;Database=tasks;Username=tasks_app;Password=tasks_app_local_only;Timeout=5"
  },
  "Services": {
    "Teams": { "BaseUrl": "http://teams-service:8080" }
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
Four request bodies for `scripts/call.py` (folder `requests`):

**File: `requests/new-project.json`**
```json
{"key":"DEMO","name":"Demo Project","description":"Created by the chapter 3 walkthrough"}
```
**File: `requests/new-task.json`**
```json
{"title":"First demo task","priority":"high","dueDate":"2027-06-30"}
```
**File: `requests/update-task.json`**
```json
{"status":"in_progress","assigneeId":"b0b00000-0000-4000-8000-000000000002"}
```
**File: `requests/new-comment.json`**
```json
{"body":"Looks good to me."}
```

### Step 8. Run it
Folder `microservices`. The database script runs only on an empty volume and now has a second database to create, so start from scratch:
```powershell
docker compose -p code101-ms down -v --remove-orphans
Copy-Item .env.example .env -Force
docker compose -p code101-ms up -d --build --wait
```
Then (user ids and ids of the seed data are fixed, so you can paste them):
```powershell
python scripts/call.py --as bob GET /v1/teams/7ea00000-0000-4000-8000-000000000001/projects
python scripts/call.py --as bob GET "/v1/projects/9a000000-0000-4000-8000-000000000001/tasks?limit=2&sort=createdAt"
python scripts/call.py --as alice GET /v1/tasks/7a500000-0000-4000-8000-000000000004
python scripts/call.py --as alice PATCH /v1/tasks/7a500000-0000-4000-8000-000000000004 --body-file requests/update-task.json --if-match 1
python scripts/call.py --as alice PATCH /v1/tasks/7a500000-0000-4000-8000-000000000004 --body-file requests/update-task.json --if-match 1
python scripts/call.py --as alice GET /v1/tasks/7a500000-0000-4000-8000-000000000004 --if-none-match 2
```
**Predict** the status of each. Expected: `HTTP 200 OK` with two projects (keys `DOCS` newest id first and `PLAT`; both created by one statement, so ties break by id, newest first: `9a...02` DOCS then `9a...01` PLAT); `200` with two tasks and `"nextCursor": "<opaque string>"` (the cursor is base64url text: do not parse it); `200` with `ETag: "1"` and the task `Run the conformance script`; `200` with `ETag: "2"` and `"status": "in_progress"`; `412 Precondition Failed` (the second `PATCH` still sent version 1); `HTTP 304 Not Modified` (the version `"2"` that you send is current). For the second page copy the value of `nextCursor` from the second answer and run (replace `<value>` by it; base64url needs no URL-encoding):
```powershell
python scripts/call.py --as bob GET "/v1/projects/9a000000-0000-4000-8000-000000000001/tasks?limit=2&sort=createdAt&cursor=<value>"
```
Expected: `HTTP 200 OK` with the next tasks; repeat with the new `nextCursor` until it is `null`, which marks the last page.

The audit log goes to the owner of the entity type, which you can verify through the logs of the two services:
```powershell
python scripts/call.py --as alice GET "/v1/audit-log?entityType=task&entityId=7a500000-0000-4000-8000-000000000004"
python scripts/call.py --as alice GET "/v1/audit-log?entityType=team&limit=2"
docker compose -p code101-ms logs tasks-service teams-service --no-log-prefix --tail 4
```
The first answer lists the `update` (details `status` and `assigneeId`); the second one is served by teams-service. Each service logged only its own request.

### Step 9. See the replica work (and your Step 1 prediction)
The outbox row for the assignment is in the **tasks** database, and the teams role cannot even look at that database:
```powershell
docker compose -p code101-ms exec -T -e PGPASSWORD=tasks_app_local_only db psql -h 127.0.0.1 -U tasks_app -d tasks -c "SELECT type, published_at FROM outbox_messages"
docker compose -p code101-ms exec -T -e PGPASSWORD=teams_app_local_only db psql -h 127.0.0.1 -U teams_app -d tasks -c "SELECT 1"
```
Expected: one row of type `task.assigned` with an empty `published_at`; and `FATAL:  permission denied for database "tasks"` with `DETAIL:  User does not have CONNECT privilege.` Now make the copy forget everything and read again:
```powershell
docker compose -p code101-ms exec -T -e PGPASSWORD=tasks_app_local_only db psql -h 127.0.0.1 -U tasks_app -d tasks -c "DELETE FROM member_refs" -c "DELETE FROM team_refs"
python scripts/call.py --as bob GET /v1/teams/7ea00000-0000-4000-8000-000000000001/projects
docker compose -p code101-ms exec -T -e PGPASSWORD=tasks_app_local_only db psql -h 127.0.0.1 -U tasks_app -d tasks -c "SELECT user_id, role FROM member_refs"
```
Expected: `DELETE 5`, `DELETE 2`; the read still answers `200` (the miss made one call to teams-service); then exactly one row: bob, `member`. The copy fills itself as it is needed. Now the failure drills for your prediction:
```powershell
docker compose -p code101-ms stop teams-service
python scripts/call.py --as bob GET /v1/teams/7ea00000-0000-4000-8000-000000000001/projects
python scripts/call.py --as bob GET /v1/teams/7ea00000-0000-4000-8000-000000000002/projects
python scripts/call.py --as bob GET /v1/teams
docker compose -p code101-ms start teams-service
```
Expected: `200` (the copy knows Platform and bob), then `503` with `"detail": "teams-service did not answer in time."` and `Retry-After: 5` (the copy does not know the Mobile Team, and the read-through cannot be made), then `502 Bad Gateway` from the gateway for `/v1/teams` (that route needs the stopped service; chapter 4 makes the gateway answer a proper 503). Your Step 1 answers: tasks-service stopped means no task can be listed (the route needs it); teams-service stopped means tasks still work for everything the copy knows. **That asymmetry is the reason for the copy.**

**Expected output of the checks in detail (not yet run).** The gateway health answers `{"status":"ok","version":"1.0.0","database":"up"}`. Bob lists the projects of the Platform Team:
```text
HTTP 200 OK
{
  "items": [
    {
      "key": "DOCS",
      ...
    },
    {
      "key": "PLAT",
      ...
    }
  ],
  ...
}
```
The status lines of the other calls: a stale `If-Match` gives `HTTP 412 Precondition Failed`; no `If-Match` gives `HTTP 428`; the first `POST` of a project gives `HTTP 201 Created`; the same key again gives `HTTP 409 Conflict`. The audit log of a task (routed to tasks-service by `entityType=task`) contains entries like:
```json
{
  "action": "update",
  "entityType": "task",
  ...
}
```
After the local copy was wiped and bob read the projects once, the read-through refilled exactly one membership row: the `psql` query of the copy prints `(1 row)`. With teams-service unreachable, a team the copy does not know answers `HTTP 503`. After you copy the solution of the exercise over the project, `dotnet build src/TasksService/TasksService.csproj --nologo` ends with `0 Error(s)`.

**Clean up** when you stop: `docker compose -p code101-ms down -v --remove-orphans`. The next chapter starts with `up` again.

## How it works
1. **Where each rule is decided.** Scope and role: the policy on the endpoint. "Is the caller in this team?": `TeamAccess` asks `TeamDirectory`, which asks the local copy, and only on a miss the owner. "Is this assignee allowed?": the same directory, plus the SQL function reading the (just refreshed) copy.
2. **Why the read-through stores its answer.** A cache that is filled by a failing neighbour is no cache. Storing makes the next call local. The seed and (chapter 5) the events keep the copy fresh without anyone calling.
3. **What can go wrong, said plainly.** A member removed in teams-service stays a member in tasks-service until the event arrives (chapter 5): a window of seconds in which access is too generous. A member added moments ago is handled (the miss triggers the call). The first risk is accepted and measured (TDD section 7); if it is not acceptable for your product, check teams-service on every write.
4. **Why the route can go to two services.** The gateway matches a request against routes ordered by `Order`, then by specificity: `/v1/teams/{teamId}/projects` (order 10) beats `/v1/teams/{**rest}` (order 20); the audit routes (order 5) look at the query string.
5. **Misconception to correct.** "The gateway aggregates." Here it does not: it forwards. If one operation needed data from two services (a task list with team names) it would be a **composition** (a new service or an API-composition layer), and you would pay for it in latency and failure modes.

## Try it
Starter: `exercise/starter/src/TasksService/Endpoints/ProjectStatsEndpoint.cs`; solution: `exercise/solution/` (it also holds the changed `Program.cs`). Copy the starter file into your project (folder `microservices`). Windows (PowerShell): `Copy-Item ..\Code101\capstones\backend-microservices\source\phase-3-tasks-service\03-tasks-service\exercise\starter\src\TasksService\Endpoints\ProjectStatsEndpoint.cs src\TasksService\Endpoints\ProjectStatsEndpoint.cs`. macOS and Linux: the same with `cp` and forward slashes. Then:
1. **Guided.** Implement `GET /v1/projects/{projectId}/stats`: members of the project's team only (TODO 1; `TeamAccess` has the method), the number of tasks per status (TODO 2). Register it with `app.MapProjectStats();`. The gateway route `/v1/projects/{**rest}` already forwards it.
2. **Change.** Add `overdue`: tasks with a due date before today that are neither `done` nor `cancelled` (TODO 3).
3. **Stretch (design).** A client wants the stats **per team** (all projects). Which service should answer, what does it need from the other one, and which of the three options (call, copy, event) would you choose? What would you measure to know you chose wrong?

<details><summary>Solution</summary>

**File: `exercise/solution/src/TasksService/Endpoints/ProjectStatsEndpoint.cs`**
```csharp
using Code101.Kit;
using Code101.TasksService.Access;
using Code101.TasksService.Data;
using Microsoft.EntityFrameworkCore;

namespace Code101.TasksService.Endpoints;

// An additive endpoint: GET /v1/projects/{projectId}/stats (the gateway route /v1/projects/{**rest} already forwards it).
public sealed record ProjectStatsDto(Guid ProjectId, Dictionary<string, int> ByStatus, int Overdue);

public static class ProjectStatsEndpoint
{
    public static IEndpointRouteBuilder MapProjectStats(this IEndpointRouteBuilder app)
    {
        app.MapGet("/v1/projects/{projectId}/stats", HandleAsync).RequireAuthorization(AccessPolicies.Read);
        return app;
    }

    private static async Task<IResult> HandleAsync(Guid projectId, TasksDbContext db, TeamAccess access, CancellationToken ct)
    {
        await access.RequireProjectAsync(projectId, TeamLevel.Member, ct);
        var tasks = db.Tasks.AsNoTracking().Where(t => t.ProjectId == projectId);
        var byStatus = await tasks.GroupBy(t => t.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToDictionaryAsync(row => row.Status, row => row.Count, ct);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var overdue = await tasks.CountAsync(t => t.DueDate < today && t.Status != "done" && t.Status != "cancelled", ct);
        return Results.Ok(new ProjectStatsDto(projectId, byStatus, overdue));
    }
}
```
`exercise/solution/src/TasksService/Program.cs` is the Program above with `app.MapProjectStats();` after `app.MapKitAudit<TasksDbContext>();`.
</details>

## Check yourself
1. **Predict:** bob (member of Platform) calls `GET /v1/projects/{PLAT}/tasks` while `teams-service` is stopped and the copy is empty. Status? <details><summary>Answer</summary>503 problem: the miss needs the owner and the owner is down.</details>
2. Why is there no foreign key from `projects.team_id` to a teams table? <details><summary>Answer</summary>The table is in another database; a cross-database key cannot exist, and the rule "one owner per table" forbids sharing.</details>
3. Why does `ReassignAsync` call `EnsureAssigneeAsync` before the stored function? <details><summary>Answer</summary>The function reads the local copy; the call refreshes it so a member added a moment ago is not rejected.</details>
4. Why is `task.completed` emitted only when the task was not already done? <details><summary>Answer</summary>`complete_task` is idempotent for done tasks; without the check every retry would add a duplicate event.</details>
5. What decides that `/v1/teams/{id}/projects` goes to tasks-service and `/v1/teams/{id}` to teams-service? <details><summary>Answer</summary>The route `Order` (10 against 20) and path specificity in `routes.tasks.json` and `routes.teams.json`.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| `database "tasks" does not exist` (typical) | The volume predates this chapter; the init script ran with only `teams.sql` | `docker compose -p code101-ms down -v --remove-orphans`, then up |
| `403` for a lead who just got the role | The copy says `member`; the miss rule only covers a missing row | Wait for chapter 5's events, or delete the row in `member_refs` to force the read-through |
| `404` on `/v1/teams/{id}/projects` for a team created a second ago | The gateway sent it to teams-service: check `routes.tasks.json` is loaded (`Program.cs` line) | Add the `AddJsonFile("routes.tasks.json" ...)` line and rebuild the gateway |
| `500` and a log line `The LINQ expression ... could not be translated` (typical) | A C# method EF cannot translate was used in a query (for example a custom helper) | Move it out of the query or use the patterns shown |
| `400` when sending `?status=todo&status=done` | A value outside the allowed list, or a misspelling | Use the five status values exactly |
| `503` `teams-service did not answer in time.` on a fresh team | The read-through could not reach teams-service | Check `docker compose ps`; start it; the next call fills the copy |
| `PATCH` returns 422 `The assignee is not a member of the project's team.` | The assignee is not in `member_refs` and teams-service says not a member either | Add the member first (`PUT /v1/teams/{id}/members/{user}`) |
| `The Idempotency-Key was already used with a different request.` (422) | Same key, different body | Use a new key per distinct request |

## Best practice
Authorize with data you own. When you must use data you do not own, **copy the minimum, say who owns it, say how stale it may be, and have exactly one guarded way to refresh it.** Source: Microservices.io, "Database per service" and "API composition" <https://microservices.io/patterns/data/api-composition.html>; Sam Newman's guidance is summarised there; RFC 9110 section 13.1.2 (If-None-Match) <https://www.rfc-editor.org/rfc/rfc9110>.

## Going further
- Compare `TeamAccess` here with the monolith capstone's single-query version: that difference is the cost of the split, in one file.
- YARP routing precedence: <https://learn.microsoft.com/aspnet/core/fundamentals/servers/yarp/config-files>.
- Chapter 5 turns the outbox rows into messages and the copy into something that stays fresh by itself.

## Summary
- You gave tasks-service its own database and a role that cannot touch teams' data.
- You wrote 16 operations with ETag, `If-Match`, 304, cursors, filters, merge patch and idempotency.
- You replaced a join by a local copy plus one guarded read-through, and saw it work when the other service is down.
- You routed one URL prefix and one query string to two different services.

## Next lesson
[04. Identity at the edge and between services](../phase-4-identity/04-identity.md): real Keycloak tokens validated at the gateway and again in each service, the end of the stand-in, rate limits at the edge and what the relayed token buys.

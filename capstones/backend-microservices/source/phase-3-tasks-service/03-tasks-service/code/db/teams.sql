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

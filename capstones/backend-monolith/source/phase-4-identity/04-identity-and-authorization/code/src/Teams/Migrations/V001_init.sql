CREATE TABLE teams.teams (
    id          uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    name        text        NOT NULL CHECK (length(btrim(name)) BETWEEN 1 AND 80),
    description text        NOT NULL DEFAULT '' CHECK (length(description) <= 500),
    created_by  uuid        NOT NULL,
    version     integer     NOT NULL DEFAULT 1,
    created_at  timestamptz NOT NULL DEFAULT now(),
    updated_at  timestamptz NOT NULL DEFAULT now()
);
CREATE UNIQUE INDEX teams_name_key ON teams.teams (lower(name));
CREATE INDEX teams_created_idx ON teams.teams (created_at DESC, id DESC);

-- user_id has no foreign key: users belong to the Identity module and live in another schema.
CREATE TABLE teams.team_members (
    team_id   uuid        NOT NULL REFERENCES teams.teams (id) ON DELETE CASCADE,
    user_id   uuid        NOT NULL,
    role      text        NOT NULL DEFAULT 'member' CHECK (role IN ('lead', 'member')),
    joined_at timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (team_id, user_id)
);
CREATE INDEX team_members_user_idx ON teams.team_members (user_id);

-- The outbox: events of this module, written in the same transaction as the rows they describe. Chapter 5 delivers them.
CREATE TABLE teams.outbox_messages (
    id           uuid        PRIMARY KEY,
    seq          bigint      GENERATED ALWAYS AS IDENTITY,
    type         text        NOT NULL,
    payload      jsonb       NOT NULL,
    occurred_at  timestamptz NOT NULL DEFAULT now(),
    available_at timestamptz NOT NULL DEFAULT now(),
    attempts     integer     NOT NULL DEFAULT 0,
    last_error   text,
    processed_at timestamptz,
    dead_at      timestamptz
);
CREATE INDEX outbox_pending_idx ON teams.outbox_messages (seq) WHERE processed_at IS NULL AND dead_at IS NULL;

CREATE TABLE teams.idempotency_keys (
    user_id       uuid        NOT NULL,
    key           text        NOT NULL CHECK (length(key) BETWEEN 8 AND 128),
    request_hash  text        NOT NULL,
    status_code   integer,
    response_body jsonb,
    created_at    timestamptz NOT NULL DEFAULT now(),
    expires_at    timestamptz NOT NULL DEFAULT now() + interval '24 hours',
    PRIMARY KEY (user_id, key)
);
CREATE INDEX idempotency_expires_idx ON teams.idempotency_keys (expires_at);

-- Bumps `version` only when a column really changed, so a no-op PATCH keeps the same ETag.
CREATE FUNCTION teams.bump_version() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    IF NEW IS DISTINCT FROM OLD THEN
        NEW.version := OLD.version + 1;
    END IF;
    RETURN NEW;
END
$$;

CREATE FUNCTION teams.set_updated_at() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    IF NEW IS DISTINCT FROM OLD THEN
        NEW.updated_at := now();
    END IF;
    RETURN NEW;
END
$$;

-- BEFORE triggers of one event fire in name order: bump_version, then set_updated_at.
CREATE TRIGGER trg_bump_version BEFORE UPDATE ON teams.teams FOR EACH ROW EXECUTE FUNCTION teams.bump_version();
CREATE TRIGGER trg_set_updated_at BEFORE UPDATE ON teams.teams FOR EACH ROW EXECUTE FUNCTION teams.set_updated_at();

GRANT USAGE ON SCHEMA teams TO tasks_app;
GRANT SELECT, INSERT, UPDATE, DELETE ON teams.teams, teams.team_members, teams.outbox_messages, teams.idempotency_keys TO tasks_app;

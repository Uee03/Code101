-- notifications-service database. Run once, by db/init/00-init.sh, on an empty database named "notifications".
-- It holds what notifications-service owns: one row per notification, built from events, and the inbox table.
-- It publishes nothing, so it has no outbox table.

CREATE TABLE notifications (
    id                uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id           uuid        NOT NULL,
    kind              text        NOT NULL CHECK (kind IN ('member-added', 'task-assigned', 'task-completed', 'team-deleted', 'team-deletion-cancelled')),
    title             text        NOT NULL CHECK (length(title) BETWEEN 1 AND 200),
    body              text        NOT NULL DEFAULT '',
    source_message_id uuid        NOT NULL,
    created_at        timestamptz NOT NULL DEFAULT now(),
    read_at           timestamptz,
    -- A second line of defence next to the inbox: one message makes at most one notification of a kind for a user.
    UNIQUE (source_message_id, user_id, kind)
);
CREATE INDEX notifications_user_idx ON notifications (user_id, created_at DESC, id DESC);

-- Messages this service has already handled: the primary key makes a second delivery a no-op.
CREATE TABLE inbox_messages (
    consumer    text        NOT NULL,
    message_id  uuid        NOT NULL,
    received_at timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (consumer, message_id)
);

-- Privileges: the service role can read and write rows, but cannot change the schema.
-- It cannot even connect to the other databases.

GRANT USAGE ON SCHEMA public TO notifications_app;
GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA public TO notifications_app;

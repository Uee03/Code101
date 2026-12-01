CREATE TABLE notifications.notifications (
    id         uuid PRIMARY KEY,
    user_id    uuid        NOT NULL,
    kind       text        NOT NULL,
    task_id    uuid        NOT NULL,
    message    text        NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    read_at    timestamptz
);
CREATE INDEX notifications_user_created_idx ON notifications.notifications (user_id, created_at DESC);

-- The audit trail. The ids are plain values: the entities they describe belong to other modules and may be gone.
CREATE TABLE notifications.audit_log (
    id          bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    occurred_at timestamptz NOT NULL,
    actor_id    uuid,
    action      text        NOT NULL CHECK (action IN ('create', 'update', 'delete')),
    entity_type text        NOT NULL CHECK (entity_type IN ('team', 'member', 'project', 'task', 'comment')),
    entity_id   uuid        NOT NULL,
    details     jsonb       NOT NULL DEFAULT '{}'
);
CREATE INDEX audit_occurred_idx ON notifications.audit_log (occurred_at DESC, id DESC);
CREATE INDEX audit_entity_idx ON notifications.audit_log (entity_type, entity_id);
CREATE INDEX audit_actor_idx ON notifications.audit_log (actor_id) WHERE actor_id IS NOT NULL;

CREATE TABLE notifications.processed_messages (
    message_id   uuid        NOT NULL,
    handler      text        NOT NULL,
    processed_at timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (message_id, handler)
);

-- The application may add notifications and mark them read, and it may only append to the audit trail: no UPDATE, no DELETE.
GRANT USAGE ON SCHEMA notifications TO tasks_app;
GRANT SELECT, INSERT, UPDATE, DELETE ON notifications.notifications TO tasks_app;
GRANT SELECT, INSERT ON notifications.audit_log, notifications.processed_messages TO tasks_app;

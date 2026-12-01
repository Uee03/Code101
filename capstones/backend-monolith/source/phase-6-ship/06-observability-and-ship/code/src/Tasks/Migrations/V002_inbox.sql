-- The inbox of this module: which messages each handler has already handled (see InboxHandler in BuildingBlocks).
CREATE TABLE tasks.processed_messages (
    message_id   uuid        NOT NULL,
    handler      text        NOT NULL,
    processed_at timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (message_id, handler)
);

GRANT SELECT, INSERT ON tasks.processed_messages TO tasks_app;

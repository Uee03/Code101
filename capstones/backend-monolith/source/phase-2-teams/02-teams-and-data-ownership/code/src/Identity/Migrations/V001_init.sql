CREATE TABLE identity.users (
    id           uuid PRIMARY KEY,
    username     text        NOT NULL CHECK (length(btrim(username)) BETWEEN 1 AND 100),
    email        text        NOT NULL CHECK (position('@' IN email) > 1),
    display_name text        NOT NULL CHECK (length(btrim(display_name)) BETWEEN 1 AND 120),
    created_at   timestamptz NOT NULL DEFAULT now(),
    updated_at   timestamptz NOT NULL DEFAULT now()
);
CREATE UNIQUE INDEX users_username_key ON identity.users (lower(username));
CREATE UNIQUE INDEX users_email_key ON identity.users (lower(email));

-- Each schema owns its own copy of the helper functions it needs; no module calls another module's function.
CREATE FUNCTION identity.set_updated_at() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    IF NEW IS DISTINCT FROM OLD THEN
        NEW.updated_at := now();
    END IF;
    RETURN NEW;
END
$$;

CREATE TRIGGER trg_set_updated_at BEFORE UPDATE ON identity.users
    FOR EACH ROW EXECUTE FUNCTION identity.set_updated_at();

-- The runtime role may use the schema and read and write rows. It cannot change the schema.
GRANT USAGE ON SCHEMA identity TO tasks_app;
GRANT SELECT, INSERT, UPDATE ON identity.users TO tasks_app;

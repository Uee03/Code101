-- Runs once, when the Postgres data volume is empty (docker-entrypoint-initdb.d). The schemas, tables and grants are created
-- by the modules' own migrations at application start, with the admin role; this file only creates the limited runtime role.
-- Disposable local role: create it from a secret store in any real environment.
DO $$
BEGIN
    IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'tasks_app') THEN
        CREATE ROLE tasks_app LOGIN PASSWORD 'tasks_app_local_only';
    END IF;
END
$$;

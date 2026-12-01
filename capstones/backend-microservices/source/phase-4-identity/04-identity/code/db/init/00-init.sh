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

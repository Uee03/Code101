# Databases 201: phase-3-programmable-database

## Contents
- `08-views-and-materialized-views/`: [Views and materialized views](https://github.com/Uee03/Code101/blob/main/tutorials/databases/201-hero-to-super-hero/phase-3-programmable-database/08-views-and-materialized-views.md).
- `09-functions-and-procedures/`: [Functions and stored procedures](https://github.com/Uee03/Code101/blob/main/tutorials/databases/201-hero-to-super-hero/phase-3-programmable-database/09-functions-and-procedures.md).
- `10-triggers-and-auditing/`: [Triggers for updated_at and an audit trail](https://github.com/Uee03/Code101/blob/main/tutorials/databases/201-hero-to-super-hero/phase-3-programmable-database/10-triggers-and-auditing.md).

Each lesson folder contains `code/`, `exercise/starter/`, `exercise/solution/` and `verify.json` (read by the course's automated checker; you can ignore it). The files match the listings in the matching lesson. No host PostgreSQL or host psql install is needed.

## Prerequisites and extraction
Finish Databases 101 first; its [lesson 01, "What to install"](https://github.com/Uee03/Code101/blob/main/tutorials/databases/101-zero-to-hero/phase-1-first-queries/01-what-a-database-is.md) installs Docker. You need Docker 29.9.3 and Compose 5.7.0 (newer releases work), the image `postgres:17-alpine` (Docker downloads it on first start) and a text editor. Check with `docker --version`, `docker compose version` and `docker info --format "{{.ServerVersion}} | {{.OSType}}"`; expect `Docker version 29.9.3, build ...`, `Docker Compose version v5.7.0` and `29.9.3 | linux`. On Linux put `sudo` before every `docker` command. Every lab publishes only `127.0.0.1:5432:5432`, so run one lab at a time; if port 5432 is busy, run `docker ps --filter publish=5432` and stop that lab with its own `down -v --remove-orphans`.

Download from https://github.com/Uee03/Code101 (**Code > Download ZIP**) or use `packs/databases.zip` (this pack is the folder `databases/201-hero-to-super-hero/phase-3-programmable-database/` inside it). On Windows right-click the ZIP > Extract All; macOS double-click; Linux use Extract Here in the archive manager. Keep each lesson/code and lesson/exercise as siblings. Open the corresponding lesson under tutorials/databases/201-hero-to-super-hero for the complete walkthrough. Each phase ends with mixed retrieval questions.

## Run one lesson
In the extracted phase folder choose one lesson, then open a terminal in its `code` subfolder. Copy `.env.example` to `.env` (no output on success; do not change the values):

```powershell
Copy-Item .env.example .env
```

macOS/Linux alternative, same code folder:

```bash
cp .env.example .env
```

Use the per-lesson project name and SQL entry script:

From `08-views-and-materialized-views/code` (all OS):

```powershell
docker compose -p code101-db201-08 up -d --wait
docker compose -p code101-db201-08 ps --format "{{.Service}} {{.State}} {{.Health}}"
docker compose -p code101-db201-08 logs --no-log-prefix --tail 10 db
docker compose -p code101-db201-08 exec -T db psql -X -q -v ON_ERROR_STOP=1 -U learner -d code101 -f /scripts/lesson.sql
```

From `09-functions-and-procedures/code` (all OS):

```powershell
docker compose -p code101-db201-09 up -d --wait
docker compose -p code101-db201-09 ps --format "{{.Service}} {{.State}} {{.Health}}"
docker compose -p code101-db201-09 logs --no-log-prefix --tail 10 db
docker compose -p code101-db201-09 exec -T db psql -X -q -v ON_ERROR_STOP=1 -U learner -d code101 -f /scripts/lesson.sql
```

From `10-triggers-and-auditing/code` (all OS):

```powershell
docker compose -p code101-db201-10 up -d --wait
docker compose -p code101-db201-10 ps --format "{{.Service}} {{.State}} {{.Health}}"
docker compose -p code101-db201-10 logs --no-log-prefix --tail 10 db
docker compose -p code101-db201-10 exec -T db psql -X -q -v ON_ERROR_STOP=1 -U learner -d code101 -f /scripts/lesson.sql
```

Expected output: `db running healthy` from the `ps` command, PostgreSQL log lines that end with the server being ready to accept connections, and the result tables printed in the matching lesson. Each reset destroys its private sample schema; never point the files at real data. Copy the single starter exercise.sql into the selected code folder, fill TODOs, and run `/scripts/exercise.sql` with the same psql command. Compare with the adjacent solution only after trying.

## Stop and clean up
Close IDE connections. The following exact pairs run in each lesson's own code folder, after its exercise. stop retains data; down -v removes that named disposable project's container/network and **all saved database data**, not unrelated projects. Do not use -v on valuable data.

From `08-views-and-materialized-views/code` (all OS):

```powershell
docker compose -p code101-db201-08 stop
docker compose -p code101-db201-08 down -v --remove-orphans
```

From `09-functions-and-procedures/code` (all OS):

```powershell
docker compose -p code101-db201-09 stop
docker compose -p code101-db201-09 down -v --remove-orphans
```

From `10-triggers-and-auditing/code` (all OS):

```powershell
docker compose -p code101-db201-10 stop
docker compose -p code101-db201-10 down -v --remove-orphans
```

Expected output: stop and removal progress lines; no service remains in this project. Nothing is built (no Dockerfile). Credentials are disposable local examples; do not commit `.env` or dump files. Reusing an initialized volume does not apply changed `.env` credentials. Optional IDE connection fields: host 127.0.0.1, port 5432, database code101, user learner, password learn_local_only, SSL disabled only for this loopback lab; the steps are in Databases 101 lesson 02, Step 6.

Lesson 09 includes a top-level procedure with explicit COMMIT to demonstrate limits. Do not wrap lesson.sql in --single-transaction or an IDE transaction. The usual pay_order routine remains caller-transactional.

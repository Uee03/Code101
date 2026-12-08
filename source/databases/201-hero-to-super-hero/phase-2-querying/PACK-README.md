# Databases 201: phase-2-querying

## Contents
- `04-ctes-and-recursive-queries/`: [CTEs and recursive queries](https://github.com/Uee03/Code101/blob/main/tutorials/databases/201-hero-to-super-hero/phase-2-querying/04-ctes-and-recursive-queries.md).
- `05-window-functions/`: [Window functions](https://github.com/Uee03/Code101/blob/main/tutorials/databases/201-hero-to-super-hero/phase-2-querying/05-window-functions.md).
- `06-jsonb/`: [JSONB without abandoning a schema](https://github.com/Uee03/Code101/blob/main/tutorials/databases/201-hero-to-super-hero/phase-2-querying/06-jsonb.md).
- `07-indexes-and-explain/`: [Indexes in depth and reading EXPLAIN](https://github.com/Uee03/Code101/blob/main/tutorials/databases/201-hero-to-super-hero/phase-2-querying/07-indexes-and-explain.md).

Each lesson folder contains `code/`, `exercise/starter/`, `exercise/solution/` and `verify.json` (read by the course's automated checker; you can ignore it). The files match the listings in the matching lesson. No host PostgreSQL or host psql install is needed.

## Prerequisites and extraction
Finish Databases 101 first; its [lesson 01, "What to install"](https://github.com/Uee03/Code101/blob/main/tutorials/databases/101-zero-to-hero/phase-1-first-queries/01-what-a-database-is.md) installs Docker. You need Docker 29.9.3 and Compose 5.7.0 (newer releases work), the image `postgres:17-alpine` (Docker downloads it on first start) and a text editor. Check with `docker --version`, `docker compose version` and `docker info --format "{{.ServerVersion}} | {{.OSType}}"`; expect `Docker version 29.9.3, build ...`, `Docker Compose version v5.7.0` and `29.9.3 | linux`. On Linux put `sudo` before every `docker` command. Every lab publishes only `127.0.0.1:5432:5432`, so run one lab at a time; if port 5432 is busy, run `docker ps --filter publish=5432` and stop that lab with its own `down -v --remove-orphans`.

Download from https://github.com/Uee03/Code101 (**Code > Download ZIP**) or use `packs/databases.zip` (this pack is the folder `databases/201-hero-to-super-hero/phase-2-querying/` inside it). On Windows right-click the ZIP > Extract All; macOS double-click; Linux use Extract Here in the archive manager. Keep each lesson/code and lesson/exercise as siblings. Open the corresponding lesson under tutorials/databases/201-hero-to-super-hero for the complete walkthrough. Each phase ends with mixed retrieval questions.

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

From `04-ctes-and-recursive-queries/code` (all OS):

```powershell
docker compose -p code101-db201-04 up -d --wait
docker compose -p code101-db201-04 ps --format "{{.Service}} {{.State}} {{.Health}}"
docker compose -p code101-db201-04 logs --no-log-prefix --tail 10 db
docker compose -p code101-db201-04 exec -T db psql -X -q -v ON_ERROR_STOP=1 -U learner -d code101 -f /scripts/lesson.sql
```

From `05-window-functions/code` (all OS):

```powershell
docker compose -p code101-db201-05 up -d --wait
docker compose -p code101-db201-05 ps --format "{{.Service}} {{.State}} {{.Health}}"
docker compose -p code101-db201-05 logs --no-log-prefix --tail 10 db
docker compose -p code101-db201-05 exec -T db psql -X -q -v ON_ERROR_STOP=1 -U learner -d code101 -f /scripts/lesson.sql
```

From `06-jsonb/code` (all OS):

```powershell
docker compose -p code101-db201-06 up -d --wait
docker compose -p code101-db201-06 ps --format "{{.Service}} {{.State}} {{.Health}}"
docker compose -p code101-db201-06 logs --no-log-prefix --tail 10 db
docker compose -p code101-db201-06 exec -T db psql -X -q -v ON_ERROR_STOP=1 -U learner -d code101 -f /scripts/lesson.sql
```

From `07-indexes-and-explain/code` (all OS):

```powershell
docker compose -p code101-db201-07 up -d --wait
docker compose -p code101-db201-07 ps --format "{{.Service}} {{.State}} {{.Health}}"
docker compose -p code101-db201-07 logs --no-log-prefix --tail 10 db
docker compose -p code101-db201-07 exec -T db psql -X -q -v ON_ERROR_STOP=1 -U learner -d code101 -f /scripts/lesson.sql
```

Expected output: `db running healthy` from the `ps` command, PostgreSQL log lines that end with the server being ready to accept connections, and the result tables printed in the matching lesson. Each reset destroys its private sample schema; never point the files at real data. Copy the single starter exercise.sql into the selected code folder, fill TODOs, and run `/scripts/exercise.sql` with the same psql command. Compare with the adjacent solution only after trying.

## Stop and clean up
Close IDE connections. The following exact pairs run in each lesson's own code folder, after its exercise. stop retains data; down -v removes that named disposable project's container/network and **all saved database data**, not unrelated projects. Do not use -v on valuable data.

From `04-ctes-and-recursive-queries/code` (all OS):

```powershell
docker compose -p code101-db201-04 stop
docker compose -p code101-db201-04 down -v --remove-orphans
```

From `05-window-functions/code` (all OS):

```powershell
docker compose -p code101-db201-05 stop
docker compose -p code101-db201-05 down -v --remove-orphans
```

From `06-jsonb/code` (all OS):

```powershell
docker compose -p code101-db201-06 stop
docker compose -p code101-db201-06 down -v --remove-orphans
```

From `07-indexes-and-explain/code` (all OS):

```powershell
docker compose -p code101-db201-07 stop
docker compose -p code101-db201-07 down -v --remove-orphans
```

Expected output: stop and removal progress lines; no service remains in this project. Nothing is built (no Dockerfile). Credentials are disposable local examples; do not commit `.env` or dump files. Reusing an initialized volume does not apply changed `.env` credentials. Optional IDE connection fields: host 127.0.0.1, port 5432, database code101, user learner, password learn_local_only, SSL disabled only for this loopback lab; the steps are in Databases 101 lesson 02, Step 6.

Lesson 07 keeps plans.sql separate from the deterministic report. No EXPLAIN plans/costs are presented as captured evidence. Inspect your own plan. Four seed rows cannot establish performance.

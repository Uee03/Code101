# Databases 301: phase-1-performance

Three lessons of Databases 301, phase 1. Each lesson's own **Before you start** section lists its tools, versions and check commands; the full lesson text is the guide, this file only tells you what is in the folder.

## Contents
- `01-query-tuning-method/`: [Query tuning as a method](https://github.com/Uee03/Code101/blob/main/tutorials/databases/301-super-hero-to-legendary/phase-1-performance/01-query-tuning-method.md). Its Compose file adds `command:` to load `pg_stat_statements`.
- `02-statistics-vacuum-and-bloat/`: [Statistics, vacuum, autovacuum and bloat](https://github.com/Uee03/Code101/blob/main/tutorials/databases/301-super-hero-to-legendary/phase-1-performance/02-statistics-vacuum-and-bloat.md).
- `03-partitioning/`: [Partitioning](https://github.com/Uee03/Code101/blob/main/tutorials/databases/301-super-hero-to-legendary/phase-1-performance/03-partitioning.md).

Each lesson folder contains `code/`, `exercise/starter/`, `exercise/solution/` and a `verify.json` (used by the course's own checker; you can ignore it). The source matches the full listings in the matching tutorial. No icons, custom image, host PostgreSQL or host psql are required. `plans.sql` in lesson 01 prints plans whose text depends on your machine.

## Prerequisites and extraction
Finish Databases 201. Install Docker (Docker Engine 29.9.3 and Compose v5.7.0 or newer; steps in [Databases 101 lesson 01](https://github.com/Uee03/Code101/blob/main/tutorials/databases/101-zero-to-hero/phase-1-first-queries/01-what-a-database-is.md)); the image `postgres:17-alpine` is downloaded automatically. Lesson 01 additionally loads the built-in `pg_stat_statements` 1.11 module through its Compose `command:` block. Every lab publishes only `127.0.0.1:5432:5432`, so run only one lab at a time.

Download from https://github.com/Uee03/Code101 (**Code > Download ZIP**) or use `packs/databases.zip` (this pack is the folder `databases/301-super-hero-to-legendary/phase-1-performance/` inside it). On Windows right-click the ZIP > Extract All; macOS double-click; Linux use Extract Here. Keep each lesson's `code` and `exercise` folders as siblings.

## Run one lesson
In the extracted phase folder choose one lesson, open its `code` subfolder in your terminal and copy `.env.example` to `.env` (`Copy-Item .env.example .env` on Windows, `cp .env.example .env` on macOS or Linux). Then, with the project name of that lesson (`code101-db301-01`, `code101-db301-02` or `code101-db301-03`):

```powershell
docker compose -p code101-db301-01 up -d --wait
docker compose -p code101-db301-01 exec -T db psql -X -q -v ON_ERROR_STOP=1 -U learner -d code101 -f /scripts/lesson.sql
```

Clean up (this deletes only that disposable project's data):

```powershell
docker compose -p code101-db301-01 stop
docker compose -p code101-db301-01 down -v --remove-orphans
```

Credentials are disposable local examples; do not commit `.env` or dump files.

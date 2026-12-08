# Databases 301: phase-2-concurrency-and-integrity

Two lessons of Databases 301, phase 2. Each lesson's own **Before you start** section lists its tools, versions and check commands; the full lesson text is the guide, this file only tells you what is in the folder.

## Contents
- `04-transactions-isolation-and-locking/`: [Transactions, isolation levels and locking](https://github.com/Uee03/Code101/blob/main/tutorials/databases/301-super-hero-to-legendary/phase-2-concurrency-and-integrity/04-transactions-isolation-and-locking.md). Needs **two terminals** for the lock, lost-update and deadlock scenarios.
- `05-connection-pooling/`: [Connection pooling](https://github.com/Uee03/Code101/blob/main/tutorials/databases/301-super-hero-to-legendary/phase-2-concurrency-and-integrity/05-connection-pooling.md). `code/pgbouncer.ini` is an explained example that nothing starts.

Each lesson folder contains `code/`, `exercise/starter/`, `exercise/solution/` and a `verify.json` (used by the course's own checker; you can ignore it). The source matches the full listings in the matching tutorial. No icons, custom image, host PostgreSQL or host psql are required.

## Prerequisites and extraction
Finish Databases 201 and phase 1 of this level. Install Docker (Docker Engine 29.9.3 and Compose v5.7.0 or newer; steps in [Databases 101 lesson 01](https://github.com/Uee03/Code101/blob/main/tutorials/databases/101-zero-to-hero/phase-1-first-queries/01-what-a-database-is.md)); the image `postgres:17-alpine` is downloaded automatically. PgBouncer (lesson 05) is explained but never started, so it is not required. Every lab publishes only `127.0.0.1:5432:5432`, so run only one lab at a time.

Download from https://github.com/Uee03/Code101 (**Code > Download ZIP**) or use `packs/databases.zip` (this pack is the folder `databases/301-super-hero-to-legendary/phase-2-concurrency-and-integrity/` inside it). On Windows right-click the ZIP > Extract All; macOS double-click; Linux use Extract Here. Keep each lesson's `code` and `exercise` folders as siblings.

## Run one lesson
In the extracted phase folder choose one lesson, open its `code` subfolder in your terminal and copy `.env.example` to `.env` (`Copy-Item .env.example .env` on Windows, `cp .env.example .env` on macOS or Linux). With the project name of that lesson (`code101-db301-04` or `code101-db301-05`):

```powershell
docker compose -p code101-db301-04 up -d --wait
docker compose -p code101-db301-04 exec -T db psql -X -q -v ON_ERROR_STOP=1 -U learner -d code101 -f /scripts/lesson.sql
```

Lesson 04 resets its data with `/scripts/setup.sql` before each two-terminal scenario; its timing (`pg_sleep`) is what makes the interleaving repeatable, so start the second terminal within the stated seconds.

Clean up (this deletes only that disposable project's data):

```powershell
docker compose -p code101-db301-04 stop
docker compose -p code101-db301-04 down -v --remove-orphans
```

Credentials are disposable local examples; do not commit `.env` or dump files.

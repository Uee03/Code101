# Databases 101, Phase 1: First Queries

PostgreSQL only in Docker. Four independent lessons for complete beginners. Each includes runnable code, a starter, a full solution and verify.json. Status: **verified** on 2026-11-23: all four lesson smoke checks PASS, including their exercise solutions. See the matching tutorial for real output.

| Folder | Lesson | Outcome |
|---|---|---|
| `01-what-a-database-is` | What a database is | A PostgreSQL database running inside Docker, with its saved data in a named volume and a first message returned by SQL. |
| `02-connect-with-a-tool` | Connect with a tool | One verified connection using psql, then an optional IDE connection using exact local settings. |
| `03-tables-and-data-types` | Tables and data types | A four-row book catalogue with text, whole numbers, exact decimal prices, yes/no values and dates. |
| `04-reading-data` | Reading data | Three focused reading queries: cheapest available books, titles beginning with F, and books with an unknown publication date. |

## Prerequisites and extraction
- Install Docker first: follow the section "What to install" of Databases 101 lesson 01 (`tutorials/databases/101-zero-to-hero/phase-1-first-queries/01-what-a-database-is.md` in https://github.com/Uee03/Code101). Check with `docker info --format "{{.ServerVersion}} | {{.OSType}}"`; the output must end in `linux`. On Linux put `sudo` before every `docker` command.
- Nothing else is installed: PostgreSQL 17 (image `postgres:17-alpine`) and `psql` run inside the container. Connection values for any client on your computer: host `localhost`, port `5432`, database `code101`, user `learner`, password `learn_local_only` (lesson 02 shows the IDE steps).
- Extract the pack. Windows: right-click `databases.zip` > **Extract All**, open `databases\101-zero-to-hero\phase-1-first-queries`, copy that folder into `C:\Users\<you>\code101\` and rename the copy `databases-101-phase-1-first-queries`. macOS: double-click `databases.zip`, then copy and rename the same folder into `~/code101/` in Finder. Linux: right-click > **Extract Here**, then copy and rename the same way into `~/code101/`. The Run commands below use exactly that folder name.
- Open a lesson's code folder; keep the adjacent exercise folder. A code folder alone is not the complete lab because Compose also mounts ../exercise.
- Only one database lab at a time: every lesson binds 127.0.0.1:5432:5432. Docker 101 does not publish this port. Finish the previous project with down -v before the next.

## Run (PowerShell 5.1; macOS/Linux differences shown)
**Terminal (folder: `01-what-a-database-is/code`)**
```powershell
Set-Location "$HOME\code101\databases-101-phase-1-first-queries\01-what-a-database-is\code"
Copy-Item .env.example .env
docker compose -p code101-db01 up -d --wait
docker compose -p code101-db01 ps --format "{{.Service}} {{.State}} {{.Health}}"
docker compose -p code101-db01 logs --no-log-prefix --tail 2 db
docker compose -p code101-db01 exec -T db psql -X -q -v ON_ERROR_STOP=1 -U learner -d code101 -f /scripts/lesson.sql
```

On macOS/Linux use `cd "$HOME/code101/databases-101-phase-1-first-queries/01-what-a-database-is/code"` and `cp .env.example .env`; Docker commands are identical. For another lesson, change the folder and use its project code101-dbNN (NN is the two-digit lesson number). Lessons 01-11 run lesson.sql; lesson 12 runs run.sql. Do not change only one command's project name.

## Exercises
Copy exercise/starter/exercise.sql into code/exercise.sql. Read the matching tutorial, replace its TODO and save. Run the same psql command with -f /scripts/exercise.sql. The solution is exercise/solution/exercise.sql. It can also be run from code with -f /exercises/solution/exercise.sql. Exercise include files reset the sample so repeated attempts are independent. Lesson 12's full project is a first-run script; reset its disposable volume before running run.sql again.

## Safety and cleanup
The example password is public, disposable and local-only; never reuse it. Copy .env.example to .env; .gitignore excludes .env and dump archives. POSTGRES_USER is an administrative bootstrap role, not an application login recommendation. SQL setup resets the named sample schema. Never run these scripts against real data. stop keeps the data; down -v deletes it. After your exercise:
**Terminal (folder: `01-what-a-database-is/code`; substitute the correct code101-dbNN for other lessons)**
```powershell
docker compose -p code101-db01 stop
docker compose -p code101-db01 down -v --remove-orphans
```

---
track: databases
level: 201
phase: 2
phase_name: querying
lesson: 06
title: "JSONB without abandoning a schema"
time: 45 min
prerequisites: [201.2.05]
versions: { postgres_image: "17-alpine", postgresql: "17", compose: "5.7.0", docker: "29.9.3" }
verified: 2026-12-06 on Windows 11, Docker 29.9.3 (run by the maintainer)
source: source/databases/201-hero-to-super-hero/phase-2-querying/06-jsonb/
assets: []
---

# 06. JSONB without abandoning a schema


## What you will be able to do
- Choose relational columns versus optional JSONB attributes.
- Use extraction, containment and existence with correct NULL semantics.
- Match a JSONB predicate to a GIN or expression index.

## Recap
- What enforces a relationship to another table?
  <details><summary>Answer</summary>A foreign key, not a JSON-shaped object.</details>
- Why do query predicates matter for an index?
  <details><summary>Answer</summary>The planner needs a supported operation on the indexed column or expression.</details>

## Why it matters
Catalogue metadata varies by product: a notebook has pages, a pen has ink. Optional JSONB avoids hundreds of rarely used columns. Putting every fact into JSONB would throw away convenient types, relationships and stable query contracts.

## What you will build
Three products with optional metadata, a missing-versus-JSON-null check, typed page extraction and two candidate indexes.

## Before you start
- Finished [Databases 101](../../101-zero-to-hero/phase-3-designing/12-library-project.md): Docker PostgreSQL, psql/IDE connections, joins, transactions and basic indexes. No host PostgreSQL or psql install is needed.
- Tools: nothing new to install. Docker, Compose and the PostgreSQL image `postgres:17-alpine` are the same as in Databases 101 ([lesson 01, "What to install"](../../101-zero-to-hero/phase-1-first-queries/01-what-a-database-is.md#what-to-install)); a text editor is the only other tool. JSONB and GIN indexes are built into PostgreSQL 17, so no extension is needed. The lessons use Docker 29.9.3 and Compose 5.7.0 (newer releases work). On Linux put `sudo` before every `docker` command in this lesson.
- Time: 45 minutes including reading, typing and exercise. Allow extra time if retyping files.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the course repository https://github.com/Uee03/Code101 under `source/databases/201-hero-to-super-hero/phase-2-querying/06-jsonb/` (on that page choose **Code, Download ZIP**, or run `git clone https://github.com/Uee03/Code101.git`). The same folder is in `packs/databases.zip` at `databases/201-hero-to-super-hero/phase-2-querying/`.
- **One database lab at a time:** stop the previous 101/201 or capstone lab before using 127.0.0.1:5432. Do not stop unrelated services. These lessons are independent; do not carry a schema forward.
- All reset scripts/passwords are disposable local examples. Never aim them at work data. `learner` is the official image's initial administrative user, not an application login design.

**Check your tools before Step 1.** Open a terminal in any folder (Docker Desktop must be running on Windows and macOS) and run:

**Terminal (PowerShell or shell; folder: any)**
```powershell
docker --version
docker compose version
docker info --format "{{.ServerVersion}} | {{.OSType}}"
```

Expected output: `Docker version 29.9.3, build ...`, `Docker Compose version v5.7.0` and `29.9.3 | linux` (your numbers may be higher; the last word must be `linux`). If the third command cannot connect to the Docker daemon, start Docker Desktop and wait for **Engine running**; if a command is not found, install Docker with the 101 lesson linked above.

## Steps
### Step 1. Prepare the lesson workspace
1. In your home folder create `code101` with your file manager. Obtain the source folder from the repository link above, or extract `packs/databases.zip`: Windows **right-click > Extract All**; macOS double-click; Linux use your archive manager's **Extract Here**. Move the phase folder `databases/201-hero-to-super-hero/phase-2-querying` into `code101` and rename it `databases-201-phase-2-querying`. Keep `06-jsonb/code` and its sibling `exercise` together.
2. Without a pack, create the same `databases-201-phase-2-querying/06-jsonb/code` structure and sibling `exercise/starter` and `exercise/solution` folders using **New Folder**. You will create every file shown below. Leave the finished solution unopened until you try the exercise.
3. Open a terminal (Windows: type `powershell` in File Explorer's address bar in the code folder; macOS/Linux: open Terminal). Do not type a prompt's `>` or `$`. The text before the prompt shows your current directory. Recover to this exact folder if needed:

**Terminal (PowerShell; folder: this lesson `code/`)**
```powershell
Set-Location "$HOME\code101\databases-201-phase-2-querying\06-jsonb\code"
```

**Terminal (macOS/Linux; folder: this lesson `code/`)**
```bash
cd "$HOME/code101/databases-201-phase-2-querying/06-jsonb/code"
```

Expected result (typical): the prompt is in this lesson code folder; Set-Location/cd normally print no text. Using the repository directly is also fine: open its matching source code folder and use the same subsequent relative commands.

4. Open that folder in your editor. For each file caption choose **File > New File > Save As** at the shown path relative to the lesson root (`code/` is where your terminal is). If supplied, open and compare instead of creating duplicates. Create displayed subfolders first. Save as UTF-8 without BOM; use LF for shell files. On Windows enable **View > Show > File name extensions** so `.sql.txt` cannot hide. Save with Ctrl+S (Cmd+S on macOS); an editor-tab dot often means unsaved changes.

### Step 2. Save the complete Compose configuration
**File: `code/docker-compose.yml`**
```yaml
services:
  db:
    image: postgres:17-alpine
    environment:
      POSTGRES_DB: ${POSTGRES_DB}
      POSTGRES_USER: ${POSTGRES_USER}
      POSTGRES_PASSWORD: ${POSTGRES_PASSWORD}
      PGDATABASE: ${POSTGRES_DB}
      PGUSER: ${POSTGRES_USER}
    ports:
      - "127.0.0.1:5432:5432"
    volumes:
      - pg_data:/var/lib/postgresql/data
      - .:/scripts:ro
      - ../exercise:/exercises:ro
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -U $$POSTGRES_USER -d $$POSTGRES_DB"]
      interval: 2s
      timeout: 3s
      retries: 30
      start_period: 5s
volumes:
  pg_data:
```

This file is genuinely identical to [201 lesson 01, Step 2](../phase-1-schema-design/01-data-modeling-and-3nf.md#step-2-save-the-complete-compose-configuration). Repeat that step with only these differences: workspace `06-jsonb` instead of `01-data-modeling-and-3nf`, project `code101-db201-06` instead of `code101-db201-01`, and this lesson's SQL. **No YAML line changes.** Full configuration is repeated to keep this pack standalone.

| Configuration line(s) | Meaning and consequence of changing it |
|---|---|
| `services:`, `db:` | Define one service named db; commands below must use that name. |
| `image: postgres:17-alpine` | Use the unchanged official image. A different major version changes the data-directory compatibility contract. |
| `environment:` and POSTGRES_DB/USER/PASSWORD | Initialize the database/admin/password from .env only when the data volume is empty. |
| `PGDATABASE`, `PGUSER` | Set container-client defaults; commands also name user/database explicitly for clarity. |
| `ports:` with `127.0.0.1:5432:5432` | Publish only IPv4 loopback on host port 5432, not every host interface. Host tools use 127.0.0.1; another Compose service would use db. |
| `volumes:` and `pg_data:/var/lib/postgresql/data` | Keep data in this project's named volume. Removing the container alone does not erase it. |
| `.:/scripts:ro` | Mount this code folder read-only; saved host edits are visible to psql. It is not a writable backup location. |
| `../exercise:/exercises:ro` | Mount the sibling exercise folder read-only. Flattening the pack breaks the path. |
| `healthcheck:` and `test:` | Run pg_isready inside db. `$$` defers variable expansion to its shell, not Compose. Readiness is not a password/security test. |
| `interval: 2s`, `timeout: 3s` | Check every two seconds, allowing three seconds per probe. |
| `retries: 30`, `start_period: 5s` | Allow startup time before declaring failure; --wait uses health status. |
| Final `volumes:`, `pg_data:` | Declare the volume, scoped by the explicit project name. |

Indent with spaces. No Dockerfile/.dockerignore: nothing is built. No art is used (`assets: []`).

### Step 3. Create the local environment file
**File: `code/.env.example`**
```dotenv
# Disposable local practice only. Never reuse this password elsewhere.
POSTGRES_DB=code101
POSTGRES_USER=learner
POSTGRES_PASSWORD=learn_local_only
```

The comment marks local-only credentials. POSTGRES_DB names the initial database, POSTGRES_USER its administrator, and POSTGRES_PASSWORD its disposable password. Compose substitutes `${...}` in YAML using a file named exactly `.env`.

**Terminal (PowerShell; folder: this lesson `code/`)**
```powershell
Copy-Item .env.example .env
```

**Terminal (macOS/Linux; folder: this lesson `code/`)**
```bash
cp .env.example .env
```

Expected output (typical): a successful copy prints no text. The complete generated local file is:

**File: `code/.env`** (local copy, not shipped)
```dotenv
# Disposable local practice only. Never reuse this password elsewhere.
POSTGRES_DB=code101
POSTGRES_USER=learner
POSTGRES_PASSWORD=learn_local_only
```

**File: `code/.gitignore`**
```gitignore
.env
*.dump
```

These patterns exclude .env and dump archives from Git; they do not encrypt them or remove already tracked files. Editing .env later does not change an initialized database password. Reset only this disposable volume if reinitializing.

### Step 4. Model the feature, then save its files
**JSONB** is PostgreSQL binary JSON storage: it validates JSON syntax and supports indexing but does not preserve input whitespace, object-key order or duplicate keys. Treat one document as a coherent unit; updates still lock the containing row.

`->` returns a JSONB value. `->>` returns text. `?` tests top-level key existence. `@>` tests containment of a JSONB pattern. SQL NULL (missing extraction) and JSON null (an actual document value) are not the same. `->>` maps both missing and JSON null to SQL NULL, so use `?` or `->` when that distinction matters.

Keep identity, SKU, price, foreign keys and commonly constrained facts in typed columns. Optional presentation metadata is a better document boundary. The object-type CHECK prevents arrays/scalars at the top level, but does not validate every nested attribute.

Read/save all files before running. SQL ends statements with semicolons. Backslash commands are **psql client commands**, not server SQL: ON_ERROR_STOP stops at the first unexpected error; `\ir` includes relative to its containing script; unaligned format uses `|` between columns; footer off removes row-count footers; the null setting displays SQL NULL as `(null)`. Use psql for whole scripts; in an IDE select server SQL, not the backslash commands. The entry script arranges setup automatically. Never execute sample reset files on valuable data.

Defines the isolated example and seed. DROP SCHEMA app CASCADE removes the sample schema and its dependent objects. Use a disposable database.

**File: `code/setup.sql`**
```sql
DROP SCHEMA IF EXISTS app CASCADE;
CREATE SCHEMA app;
CREATE TABLE app.products (
    product_id bigint GENERATED ALWAYS AS IDENTITY,
    sku text NOT NULL,
    attributes jsonb NOT NULL DEFAULT '{}'::jsonb,
    CONSTRAINT pk_products PRIMARY KEY (product_id),
    CONSTRAINT uq_products_sku UNIQUE (sku),
    CONSTRAINT ck_products_attributes_object CHECK (jsonb_typeof(attributes) = 'object')
);
INSERT INTO app.products (sku, attributes) VALUES
    ('N1', '{"color":"blue","pages":80,"tags":["paper","gift"]}'),
    ('N2', '{"color":"red","pages":40,"gift_note":null}'),
    ('P1', '{"ink":"blue","tags":["writing"]}');
CREATE INDEX ix_products_attributes ON app.products USING gin (attributes);
CREATE INDEX ix_products_color ON app.products ((attributes ->> 'color'));
```

The entry script includes setup or the migration driver, then performs the worked example.

**File: `code/lesson.sql`**
```sql
\set ON_ERROR_STOP on
\pset format unaligned
\pset footer off
\pset null '(null)'
\ir setup.sql
SELECT sku, attributes ->> 'color' AS color,
       attributes -> 'gift_note' IS NULL AS note_missing,
       attributes ? 'gift_note' AS has_note_key
FROM app.products ORDER BY product_id;
SELECT sku FROM app.products
WHERE attributes @> '{"tags":["gift"]}'::jsonb ORDER BY product_id;
SELECT sku, (attributes ->> 'pages')::integer AS pages
FROM app.products WHERE attributes ? 'pages' ORDER BY product_id;
```

### Step 5. Start and inspect PostgreSQL
From this code folder use project `code101-db201-06` consistently. `-p` isolates names/volumes, not the shared host port. Keep Docker Desktop running. `up -d --wait` starts the service and waits for readiness; an initial image download takes extra time.

**Terminal (all OS; folder: this lesson `code/`)**
```powershell
docker compose -p code101-db201-06 up -d --wait
```

Expected output: Compose creates the network, volume and `db` container, then reports the container healthy. The line order and IDs vary. If port 5432 is already taken, see Common mistakes.

**Terminal (all OS; folder: this lesson `code/`)**
```powershell
docker compose -p code101-db201-06 ps --format "{{.Service}} {{.State}} {{.Health}}"
```

**Expected output (typical):**

```text
db running healthy
```

**Terminal (all OS; folder: this lesson `code/`)**
```powershell
docker compose -p code101-db201-06 logs --no-log-prefix --tail 10 db
```

Expected output: timestamped PostgreSQL log lines, the last ones saying the database system is ready to accept connections. Timestamps and process IDs differ on your machine. If startup failed, the log names the reason.

Confirm the server version:

**Terminal (all OS; folder: this lesson `code/`)**
```powershell
docker compose -p code101-db201-06 exec -T db postgres --version
```

Expected output: `postgres (PostgreSQL) 17.x` (any 17 patch release).

### Step 6. Connect from an IDE (optional)
The psql commands in this lesson are enough; skip this step if you do not use an IDE. To connect an IDE, follow [Databases 101 lesson 02, Step 6](../../101-zero-to-hero/phase-1-first-queries/02-connect-with-a-tool.md) (JetBrains and VS Code extension `ms-ossdata.vscode-pgsql`) with these field values:

| Field | Value |
|---|---|
| Host / Server | `127.0.0.1` |
| Port | `5432` |
| Database | `code101` |
| User | `learner` |
| Password | `learn_local_only` |
| SSL mode | Disable (only for this loopback lab) |
| Display name | `Code101 DB201 06` |

Run only selected server SQL in an IDE, never the backslash lines; run whole `.sql` files with psql. Require TLS for any remote production connection.

## Run it
**Predict first:** For N2, does gift_note exist? Is attributes -> gift_note SQL NULL? Contrast N1, which has no gift_note key.


From this code folder run the entry file. `exec -T` runs the container client without a pseudo-terminal; `-X` ignores psql startup customization; `-q` suppresses routine tags; ON_ERROR_STOP fails fast; `-U`/`-d` name role/database; `-f` is the container file path. Quiet mode does not hide server errors/notices on stderr.

**Terminal (all OS; folder: this lesson `code/`)**
```powershell
docker compose -p code101-db201-06 exec -T db psql -X -q -v ON_ERROR_STOP=1 -U learner -d code101 -f /scripts/lesson.sql
```

**Expected output (typical):**

```text
sku|color|note_missing|has_note_key
N1|blue|t|f
N2|red|f|t
P1|(null)|t|f
sku
N1
sku|pages
N1|80
N2|40
```

N2 has an explicit JSON null: its key exists and -> does not return SQL NULL. N1/P1 lack the key. Only N1 contains the gift tag. Only N1/N2 have pages, cast from text to integers 80/40.

On the first run psql may also print `NOTICE:  schema "app" does not exist, skipping` on stderr: it is a notice, not a data row. If an error appears instead, fix the first failing statement before continuing (see Common mistakes).

## How it works
The seed gives all documents an object shape. The first result deliberately uses -> for the note check and ->> for color. The second uses containment on the entire indexed document, matching the default GIN operator class. A **GIN index** is an inverted lookup structure that maps document components to rows. It is useful for containment/existence, not an automatic accelerator for every expression.

The B-tree expression index matches `attributes ->> 'color'` text equality; a whole-document GIN does not directly accelerate every `->>` equality query. An **operator class** defines which operations an index supports. Default jsonb_ops supports @> and ?; jsonb_path_ops is often smaller for containment, but does not support ?. Lesson 07 reads plans rather than assuming either index is used on three rows.

**Why this, not that:** use JSONB for optional, coherent attributes, not foreign keys hidden inside documents. Promote frequently validated fields to columns. The pages cast is safe for this seed, not proof all external JSON has an integer there. Validate inputs before casting; a schema-on-read convention is not a data-quality guarantee.

## Try it
Keep db running after Run it. The starter includes `setup.sql`, so it resets the disposable schema itself.

1. **Guided:** Find the blue-ink pen with whole-document containment. The result should contain only P1.
2. Copy the single starter file into your code folder. This is a file copy, not a folder copy; setup includes use the absolute container /scripts path. Without a pack create the file from the complete starter listing. Edit only your working copy and save it.

**Terminal (PowerShell; folder: this lesson `code/`)**
```powershell
Copy-Item ..\exercise\starter\exercise.sql .\exercise.sql
```

**Terminal (macOS/Linux; folder: this lesson `code/`)**
```bash
cp ../exercise/starter/exercise.sql ./exercise.sql
```

Expected output (typical): no text after a successful copy.

**File: `exercise/starter/exercise.sql`** (copy to `code/exercise.sql`)
```sql
\set ON_ERROR_STOP on
\pset format unaligned
\pset footer off
\pset null '(null)'
\ir /scripts/setup.sql
-- TODO: return sku for documents containing the ink key with value blue.
-- TODO: use @> on attributes, then order by product_id.
SELECT sku FROM app.products WHERE false ORDER BY product_id;
```

3. Fill the TODOs, save, then run your working file from this code folder.

**Terminal (all OS; folder: this lesson `code/`)**
```powershell
docker compose -p code101-db201-06 exec -T db psql -X -q -v ON_ERROR_STOP=1 -U learner -d code101 -f /scripts/exercise.sql
```

Target after completing the TODOs:

**Expected output (typical):**

```text
sku
P1
```

The target is for the completed program, not the untouched starter, which deliberately may return no rows or an uncorrected value.

4. **Change:** Find products whose color text equals blue. In your working `code/exercise.sql` replace the final `SELECT` with the query below, save, and run it with the step 3 command. Expected output is `sku` then `N1`. The expression index `ix_products_color` is built on exactly `attributes ->> 'color'`, so this predicate matches it; the whole-document GIN index `ix_products_attributes` supports `@>` and `?`, not this `->>` equality.

```sql
SELECT sku FROM app.products WHERE attributes ->> 'color' = 'blue' ORDER BY product_id;
```

5. **Stretch (optional):** Choose which notebook attribute to promote to a typed column if it becomes a required reporting dimension, and describe a compatible migration. The answer is in the solution section.

<details><summary>Solution (open after trying)</summary>

**File: `exercise/solution/exercise.sql`**
```sql
\set ON_ERROR_STOP on
\pset format unaligned
\pset footer off
\pset null '(null)'
\ir /scripts/setup.sql
SELECT sku FROM app.products
WHERE attributes @> '{"ink":"blue"}'::jsonb ORDER BY product_id;
```

The solution implements the guided TODOs using the worked example's constructs. Compare its rows with the target above. To compare in your workspace, repeat the starter-copy step with only the source directory changed from starter to solution, then run the exact exercise command above:

**Terminal (PowerShell; folder: this lesson `code/`)**
```powershell
Copy-Item ..\exercise\solution\exercise.sql .\exercise.sql
```

**Terminal (macOS/Linux; folder: this lesson `code/`)**
```bash
cp ../exercise/solution/exercise.sql ./exercise.sql
```

Stretch answer: promote `pages`. Expand: `ALTER TABLE app.products ADD COLUMN pages integer;`. Backfill: `UPDATE app.products SET pages = (attributes ->> 'pages')::integer WHERE attributes ? 'pages';`. Then make the application write the column, add `CHECK (pages > 0)`, and only after every reader uses the column remove the old key with `UPDATE app.products SET attributes = attributes - 'pages';` (contract).

</details>

### Stop and clean up before the next lab
Close IDE connections first. These commands apply only to this named disposable project.

**Terminal (all OS; folder: this lesson `code/`)**
```powershell
docker compose -p code101-db201-06 stop
docker compose -p code101-db201-06 ps -a --format "{{.Service}} {{.State}}"
```

Expected output (typical): variable stop progress, then:

```text
db exited
```

**Terminal (all OS; folder: this lesson `code/`)**
```powershell
docker compose -p code101-db201-06 down -v --remove-orphans
```

Expected output: Compose removes this project's container, network and volume; the progress text varies. **-v destroys the saved database data** of this disposable lab. It does not touch other projects. Never use it on valuable data.

**Terminal (all OS; folder: this lesson `code/`)**
```powershell
docker compose -p code101-db201-06 ps -a --format "{{.Service}} {{.State}}"
```

Expected output (typical): no service rows; port 5432 is no longer held by this project.

## Check yourself
1. Should customer_id be hidden in JSONB?
   <details><summary>Answer</summary>Normally no: keep a typed column with a foreign key for integrity and joins.</details>
2. Predict N2 note_missing and has_note_key.
   <details><summary>Answer</summary>f and t: explicit JSON null is a value, and the key exists.</details>
3. Does jsonb_path_ops support the ? operator?
   <details><summary>Answer</summary>No. Default jsonb_ops does; choose according to actual predicates.</details>

## Common mistakes
Real messages are quoted; "(typical message)" means the wording varies by version.

| Symptom | Cause | Fix |
|---|---|---|
| `no configuration file provided: not found` | Terminal is in the wrong folder | Run the Step 1 `Set-Location`/`cd` command; keep `code` and `exercise` as siblings. |
| Old behavior persists | Unsaved file, hidden .sql.txt extension or wrong project | Save, check filename extensions and use the exact -p name in every command. |
| `Bind for 127.0.0.1:5432 failed: port is already allocated` (typical message) | Another lab owns the host port | Run `docker ps --filter publish=5432`, then stop that lab with `down -v --remove-orphans` from its own code folder. For a non-Docker owner see [101 lesson 01, Step 5](../../101-zero-to-hero/phase-1-first-queries/01-what-a-database-is.md). Never kill unrelated processes. |
| A missing key and JSON null look identical | ->> converts both to SQL NULL | Use ? to test existence or -> to distinguish the JSON null value. |
| An index exists but a color query still scans | Wrong expression/operator match, or tiny data | Match the predicate to the expression index and inspect a plan; do not force index use. |
| An IDE rejects a backslash line (typical message) | psql meta-commands were sent as SQL | Use psql for whole scripts; select only server SQL in an IDE. |

## Best practice
Keep JSON documents reasonably predictable and choose indexes for the operators you actually query. Source: [PostgreSQL 17: JSON types and indexing](https://www.postgresql.org/docs/17/datatype-json.html).

## Going further
Official PostgreSQL **17** references:
- [PostgreSQL 17: JSON types and indexing](https://www.postgresql.org/docs/17/datatype-json.html)
- [JSON operators](https://www.postgresql.org/docs/17/functions-json.html)

## Summary
- You worked through how to choose relational columns versus optional JSONB attributes.
- You worked through how to use extraction, containment and existence with correct NULL semantics.
- You worked through how to match a JSONB predicate to a GIN or expression index.

## Next lesson
[07. Indexes in depth and reading EXPLAIN](../phase-2-querying/07-indexes-and-explain.md): Match B-tree, partial, covering and GIN indexes to predicates.

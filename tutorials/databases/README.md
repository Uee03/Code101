# Databases (PostgreSQL): Zero to Hero, Hero to Super Hero, Super Hero to Legendary

SQL and PostgreSQL 17 in three levels. 101 teaches queries, tables, keys, joins, transactions and indexes and ends with a library database. 201 covers schema design, advanced queries and a programmable database. 301 covers tuning, concurrency, security, multi-tenancy and operations. PostgreSQL always runs in Docker, so you install no database on your computer. Pick the level that fits you; the order is your choice. Every lesson shows all files, so you can type everything yourself; the source is optional.

<!-- requirements-link -->
**What to install:** every tool, SDK, package and Docker image this track needs is listed in [REQUIREMENTS.md](REQUIREMENTS.md).

<!-- verify-status:start -->
> **Verification (generated from the verify record):** 101: 12 of 12 labs pass; 201: 11 of 11 labs pass; 301: 10 of 10 labs pass. Last run 2026-12-07, Windows 11. A lab counts as verified when its code ran in a clean folder and printed what the lesson shows. Live state: [VERIFY-STATUS](../../docs/VERIFY-STATUS.md).
<!-- verify-status:end -->

## What to install (once, for all three levels)
| Tool | Version the lessons use | Why | Install and check |
|---|---|---|---|
| Docker Desktop (Windows, macOS) or Docker Engine with the Compose plugin (Linux) | Engine 29.9.3, Compose v5.7.0; newer releases work | Runs PostgreSQL in a container | Step-by-step install for Windows (WSL 2 + `winget`), macOS (`brew`) and Linux (`apt`), with the check commands and expected output, is in [101 lesson 01, What to install](101-zero-to-hero/phase-1-first-queries/01-what-a-database-is.md#what-to-install). Official download page: https://docs.docker.com/get-started/get-docker/ |
| PostgreSQL 17 and `psql` | Image `postgres:17-alpine` (301 lesson 09 uses a pgvector image) | The database server and its text client | Nothing to install: Docker downloads the image the first time a lab starts, and you run `psql` inside the container with `docker compose exec` |
| A plain-text editor | Any | Creates the lesson files | Notepad, TextEdit (plain-text mode) or VS Code |

All of this, plus every Docker image the track pulls, is also listed in the generated [REQUIREMENTS.md](REQUIREMENTS.md). On Linux put `sudo` before every `docker` command.

**Ports and credentials (identical in every lab).** The database is published only on `127.0.0.1:5432` (reachable from your computer, not from the network). Connection values: host `localhost`, port `5432`, database `code101`, user `learner`, password `learn_local_only`, as a URI `postgresql://learner:learn_local_only@localhost:5432/code101`. They are disposable local examples; each lab creates them from its own `.env.example` (`Copy-Item .env.example .env` on Windows, `cp .env.example .env` on macOS/Linux). Run **one lab at a time**: every lab uses port 5432, so finish a lab with `docker compose -p <project> down -v --remove-orphans` before starting the next. 101 lesson 01, Step 5 shows how to see what owns port 5432 if a start fails.

## What you learn
- **101:** what a database is, connecting with a tool, tables and data types, `SELECT`, changing data, keys, joins, summaries, good design, transactions, indexes and `EXPLAIN`.
- **201:** normalization to 3NF, constraints and types, plain-SQL migrations, CTEs, window functions, JSONB, indexes in depth, views, functions and procedures, triggers and audit trails, roles, row-level security, backups and pooling.
- **301:** query tuning method, statistics and vacuum, partitioning, isolation and locking, connection pooling, row-level security in depth, multi-tenant designs, replication, pgvector and search, other engines.

## Prerequisites (recommendations, not gates)
| Level | It helps if you can already |
|---|---|
| 101 | Nothing about databases. Lesson 01 contains the full Docker install and setup |
| 201 | Write joins and grouped queries, know transactions and a first index (everything in 101) |
| 301 | Know constraints, CTEs, window functions, JSONB, `EXPLAIN`, functions, triggers and roles (everything in 201); the [platform capstone](../../capstones/platform/README.md) is a good companion |

## Levels and lessons

### 101 Zero to Hero (12 lessons, about 6 h)
| Phase | Lesson | Time |
|---|---|---|
| 1 | [01. What a database is](101-zero-to-hero/phase-1-first-queries/01-what-a-database-is.md) | 45 min |
| 1 | [02. Connect with a tool](101-zero-to-hero/phase-1-first-queries/02-connect-with-a-tool.md) | 25 min |
| 1 | [03. Tables and data types](101-zero-to-hero/phase-1-first-queries/03-tables-and-data-types.md) | 25 min |
| 1 | [04. Reading data](101-zero-to-hero/phase-1-first-queries/04-reading-data.md) | 25 min |
| 2 | [05. Changing data](101-zero-to-hero/phase-2-shaping-data/05-changing-data.md) | 25 min |
| 2 | [06. Keys and relationships](101-zero-to-hero/phase-2-shaping-data/06-keys-and-relationships.md) | 25 min |
| 2 | [07. Joining tables](101-zero-to-hero/phase-2-shaping-data/07-joining-tables.md) | 25 min |
| 2 | [08. Summaries](101-zero-to-hero/phase-2-shaping-data/08-summaries.md) | 25 min |
| 3 | [09. Good design](101-zero-to-hero/phase-3-designing/09-good-design.md) | 25 min |
| 3 | [10. Transactions](101-zero-to-hero/phase-3-designing/10-transactions.md) | 25 min |
| 3 | [11. Indexes and EXPLAIN](101-zero-to-hero/phase-3-designing/11-indexes-and-explain.md) | 25 min |
| 3 | [12. Project: a library database](101-zero-to-hero/phase-3-designing/12-library-project.md) | 75 min (two sittings) |

### 201 Hero to Super Hero (11 lessons, about 10 h)
| Phase | Lesson | Time |
|---|---|---|
| 1 | [01. Data modeling and normalization to 3NF](201-hero-to-super-hero/phase-1-schema-design/01-data-modeling-and-3nf.md) | 55 min |
| 1 | [02. Constraints, domains, enums and types done right](201-hero-to-super-hero/phase-1-schema-design/02-constraints-domains-and-types.md) | 55 min |
| 1 | [03. Migrations with plain SQL and a small runner](201-hero-to-super-hero/phase-1-schema-design/03-plain-sql-migrations.md) | 60 min |
| 2 | [04. CTEs and recursive queries](201-hero-to-super-hero/phase-2-querying/04-ctes-and-recursive-queries.md) | 45 min |
| 2 | [05. Window functions](201-hero-to-super-hero/phase-2-querying/05-window-functions.md) | 45 min |
| 2 | [06. JSONB without abandoning a schema](201-hero-to-super-hero/phase-2-querying/06-jsonb.md) | 45 min |
| 2 | [07. Indexes in depth and reading EXPLAIN](201-hero-to-super-hero/phase-2-querying/07-indexes-and-explain.md) | 60 min |
| 3 | [08. Views and materialized views](201-hero-to-super-hero/phase-3-programmable-database/08-views-and-materialized-views.md) | 45 min |
| 3 | [09. Functions and stored procedures](201-hero-to-super-hero/phase-3-programmable-database/09-functions-and-procedures.md) | 65 min |
| 3 | [10. Triggers for updated_at and an audit trail](201-hero-to-super-hero/phase-3-programmable-database/10-triggers-and-auditing.md) | 50 min |
| 4 | [11. Roles, row-level security, backups and pooling](201-hero-to-super-hero/phase-4-operations-and-security/11-roles-rls-backup-and-pooling.md) | 90 min (two sittings) |

### 301 Super Hero to Legendary (10 lessons, about 16.5 h)
| Phase | Lesson | Time |
|---|---|---|
| 1 | [01. Query tuning as a method](301-super-hero-to-legendary/phase-1-performance/01-query-tuning-method.md) | 90 min |
| 1 | [02. Statistics, vacuum, autovacuum and bloat](301-super-hero-to-legendary/phase-1-performance/02-statistics-vacuum-and-bloat.md) | 90 min |
| 1 | [03. Partitioning](301-super-hero-to-legendary/phase-1-performance/03-partitioning.md) | 90 min |
| 2 | [04. Transactions, isolation levels and locking](301-super-hero-to-legendary/phase-2-concurrency-and-integrity/04-transactions-isolation-and-locking.md) | 120 min |
| 2 | [05. Connection pooling](301-super-hero-to-legendary/phase-2-concurrency-and-integrity/05-connection-pooling.md) | 75 min |
| 3 | [06. Row-level security in depth](301-super-hero-to-legendary/phase-3-security-and-multitenancy/06-row-level-security-in-depth.md) | 105 min |
| 3 | [07. Multi-tenant designs](301-super-hero-to-legendary/phase-3-security-and-multitenancy/07-multi-tenant-designs.md) | 90 min |
| 4 | [08. Replication and high availability](301-super-hero-to-legendary/phase-4-scale-and-operations/08-replication-and-high-availability.md) | 105 min |
| 4 | [09. pgvector and search](301-super-hero-to-legendary/phase-4-scale-and-operations/09-pgvector-and-search.md) | 105 min |
| 4 | [10. Other engines and a production readiness review](301-super-hero-to-legendary/phase-4-scale-and-operations/10-other-engines-and-readiness.md) | 120 min |

Times are first-timer estimates from the lesson front matter; 301 times include your own measurements.

## Get the source (optional)
The ready-made source is in ONE ZIP, [`packs/databases.zip`](../../packs/databases.zip): unzip it once and open `databases/<level-folder>/<phase-folder>/<lesson>/`. Or open https://github.com/Uee03/Code101, choose **Code > Download ZIP**, and use `source/databases/<level-folder>/...`. Each lesson has its own Compose file, `.env.example` and SQL, plus `exercise/starter/` and `exercise/solution/`. Type your own work in a fresh folder outside the download. 101 lesson 01, Step 1 shows exactly where to create the folders.

## Optional: a graphical SQL tool
`psql` inside the container is enough for every lesson. [101 lesson 02, Step 6](101-zero-to-hero/phase-1-first-queries/02-connect-with-a-tool.md#step-6-connect-from-your-ide-optional) shows the exact connection fields for JetBrains DataGrip and VS Code (extension `ms-ossdata.vscode-pgsql`).

Terms are defined in the [glossary](GLOSSARY.md).

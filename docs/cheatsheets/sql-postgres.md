# SQL and PostgreSQL cheat sheet

> **Written for:** PostgreSQL 17 (`postgres:17-alpine`, 17.12 in the capstone) run in Docker Compose; learner user `learner`, database `code101`. 201 optional: `pgvector/pgvector:0.8.7-pg17`. Official docs: [PostgreSQL 17 docs](https://www.postgresql.org/docs/17/), [SQL commands](https://www.postgresql.org/docs/17/sql-commands.html), [psql](https://www.postgresql.org/docs/17/app-psql.html), [Using EXPLAIN](https://www.postgresql.org/docs/17/using-explain.html).

## Connect (psql in the container)

```powershell
docker compose -p code101-db up -d --wait
docker compose -p code101-db exec db psql                                   # interactive
docker compose -p code101-db exec -T db psql -X -q -v ON_ERROR_STOP=1 -U learner -d code101 -f /scripts/lesson.sql
```

| psql | Meaning |
|------|---------|
| `\set ON_ERROR_STOP on` | Stop a script at the first error |
| `\pset null '(none)'` | Show NULL visibly |
| `\ir setup.sql` | Run another file relative to this one |
| `\dt`, `\d table`, `\q` | List tables, describe one, quit |

## Query shapes

```sql
SELECT b.title, a.name, count(*) AS loans
FROM books b
JOIN authors a ON a.author_id = b.author_id          -- INNER: only matches
LEFT JOIN loans l ON l.book_id = b.book_id           -- LEFT: keep every book, NULL where no loan
WHERE b.published >= DATE '2020-01-01' AND b.title ILIKE '%map%'
GROUP BY b.title, a.name
HAVING count(*) > 1                                  -- filter groups; WHERE filters rows
ORDER BY loans DESC, b.title
LIMIT 10;

INSERT INTO books (title, author_id) VALUES ($1, $2) RETURNING book_id;     -- $n = bound parameter in app code
UPDATE accounts SET balance = balance - 50 WHERE account_id = 1;
DELETE FROM loans WHERE returned_at < now() - interval '1 year';
INSERT INTO tags (name) VALUES ('sql') ON CONFLICT (name) DO NOTHING;
```

| Need | Use |
|------|-----|
| Keys | `PRIMARY KEY`, `FOREIGN KEY ... REFERENCES`, `UNIQUE`, `NOT NULL`, `CHECK` |
| Reuse a subquery | `WITH recent AS (...) SELECT ...`; `WITH RECURSIVE` for trees |
| Row numbers, running totals | `row_number() OVER (PARTITION BY team ORDER BY created_at)` |
| JSON | `jsonb`, operators `->`, `->>`, `@>`; index with `USING gin` |
| Views | `CREATE VIEW`, `CREATE MATERIALIZED VIEW` + `REFRESH MATERIALIZED VIEW` |

## Indexes and EXPLAIN

```sql
CREATE INDEX ix_books_title ON practice.books (title);                 -- speeds equality and sort on title
CREATE INDEX CONCURRENTLY ix_loans_book ON loans (book_id);           -- no long write lock (not in a transaction)
EXPLAIN (COSTS OFF) SELECT book_id FROM books WHERE title = 'City Maps';       -- plan only
EXPLAIN (ANALYZE, BUFFERS) SELECT ...;                                         -- really runs the statement
```

Read the plan bottom-up: `Seq Scan` reads the whole table, `Index Scan` / `Index Only Scan` uses an index. `ANALYZE` actually executes (wrap writes in `BEGIN; ... ROLLBACK;`). Index the columns you filter, join and sort on; every index slows writes.

## Transactions and stored functions

```sql
BEGIN;
UPDATE bank.accounts SET balance = balance - 50 WHERE account_id = 1;
UPDATE bank.accounts SET balance = balance + 50 WHERE account_id = 2;
COMMIT;                                              -- or ROLLBACK; to undo both
SELECT * FROM jobs WHERE state = 'new' FOR UPDATE SKIP LOCKED LIMIT 1;     -- lock a row for one worker

CREATE FUNCTION app.line_total(p_quantity integer, p_unit_price numeric)
RETURNS numeric LANGUAGE plpgsql IMMUTABLE STRICT SECURITY INVOKER AS $$
BEGIN
    IF p_quantity <= 0 OR p_unit_price < 0 THEN
        RAISE EXCEPTION 'quantity must be positive and price nonnegative' USING ERRCODE = 'P2011';
    END IF;
    RETURN p_quantity * p_unit_price;
END;
$$;
REVOKE EXECUTE ON FUNCTION app.line_total(integer, numeric) FROM PUBLIC;   -- grant only to the app role
```

Also: `CREATE TRIGGER`, `CREATE ROLE`, `CREATE POLICY` (row-level security), `pg_dump` / `pg_restore` for backups.

## Common mistakes

> - **Building SQL with string concatenation or f-strings**: pass parameters (`$1`, `:id`, `%s`, `?`), never values glued into the text.
> - **`= NULL`**: use `IS NULL` / `IS NOT NULL`.
> - **`UPDATE` or `DELETE` without `WHERE`**: run it inside `BEGIN;` first and check the row count.
> - **Money in `float`**: use `numeric` or whole cents.
> - **Running `EXPLAIN ANALYZE` on a write** in production data: it executes the statement.

**Learn it:** [What a database is](../../tutorials/databases/101-zero-to-hero/phase-1-first-queries/01-what-a-database-is.md), [Reading data](../../tutorials/databases/101-zero-to-hero/phase-1-first-queries/04-reading-data.md), [Joining tables](../../tutorials/databases/101-zero-to-hero/phase-2-shaping-data/07-joining-tables.md), [Transactions](../../tutorials/databases/101-zero-to-hero/phase-3-designing/10-transactions.md), [Indexes and EXPLAIN](../../tutorials/databases/101-zero-to-hero/phase-3-designing/11-indexes-and-explain.md), [Plain SQL migrations](../../tutorials/databases/201-hero-to-super-hero/phase-1-schema-design/03-plain-sql-migrations.md), [Window functions](../../tutorials/databases/201-hero-to-super-hero/phase-2-querying/05-window-functions.md), [Functions and procedures](../../tutorials/databases/201-hero-to-super-hero/phase-3-programmable-database/09-functions-and-procedures.md), [Roles, RLS, backup](../../tutorials/databases/201-hero-to-super-hero/phase-4-operations-and-security/11-roles-rls-backup-and-pooling.md). Terms: [Databases glossary](../../tutorials/databases/GLOSSARY.md).

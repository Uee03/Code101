# Practice capstone: Inventory and Orders Back Office

| Field | Value |
|-------|-------|
| Id | P01-inventory-and-orders |
| Level | 201 |
| Sprint length | 4 weeks (12 hours per week, 48 hours in total) |
| Prerequisites | Databases 101 (all), Docker 101 (all), and the 101 track of the language of the stack you choose (Python 101, C# 101 or Go 101) |
| Stacks (choose one) | **A:** Python 3.14 + FastAPI + SQLAlchemy + psycopg. **B:** C# on .NET 11 + ASP.NET Core minimal APIs + EF Core + Npgsql. **C:** Go 1.27 + `net/http` + pgx. All three use PostgreSQL 17, Keycloak 26.8.2 and Docker Compose |
| Last updated | 2026-12-08 |

No source code ships with this capstone. This document is the whole specification: every table, endpoint, rule, number and file is decided here.
You write the code, run it, test it and demo it alone. The ids in this document (`R-` requirement, `AT-` acceptance test, `OP-` operation,
`S-` story, `D-` decision, `N-` non-functional requirement) are used by the tests, the sprint plan and the rubric.

## Contents

0. Decisions · 1. The brief · 2. Goals and non-goals · 3. Users and stories · 4. Requirements, acceptance tests, traceability · 5. Architecture ·
6. Setup · 7. Data model · 8. API contract · 9. Security and identity · 10. Sprint plan · 11. Verification · 12. Grading rubric · 13. Stretch goals ·
14. Hints and references · 15. Deliverables checklist · Glossary

## 0. Decisions

Every choice that the original brief left open is made here. Do not reopen them; if you deviate, record it in your as-built notes (section 15).

| Id | Decision | Choice | Why |
|----|----------|--------|-----|
| D-01 | Where stock quantities live | A `stock_level` summary table, changed in the same transaction that inserts the movement. The drift check (R-24) recomputes it from the ledger. | Reads need no summing; the ledger stays the proof. |
| D-02 | How overselling is prevented | `SELECT ... FOR UPDATE` on the affected `stock_level` rows in ascending `product_id` order, isolation level READ COMMITTED, plus CHECK constraints as a second wall. | A fixed lock order cannot deadlock; the CHECK constraints catch a bug in your code. |
| D-03 | State machine placement | A table `order_transition` plus a BEFORE UPDATE trigger on `sales_order`, and the same check in code. | The database refuses an illegal change even when the code is wrong (R-07). |
| D-04 | Business logic | Service-layer transactions in your language. SQL holds only constraints, the two triggers and the grants. | One language to test and debug. |
| D-05 | Import design | Read the whole file into memory (at most 5 MiB), validate row by row, apply everything in ONE transaction, answer synchronously. | The caps (5 MiB, 20,000 rows) keep it inside one request; one transaction leaves nothing half imported. |
| D-06 | Schema delivery | Plain SQL files in `db/init/`, applied by the PostgreSQL image when the data volume is empty. No ORM migrations. | Identical for all three stacks; `down -v` plus `up` rebuilds the database. |
| D-07 | User interface | None. The product is the API. You drive it with the `hb` helper (section 6.6) and your automated tests. | Keeps the sprint on data, concurrency and security. A UI is stretch goal 9. |
| D-08 | Which warehouse an order draws from | One fulfilment warehouse per order, chosen when the draft is created (`sales_order.warehouse_id`). | No allocation algorithm; reservation is deterministic. |
| D-09 | Edit conflicts | `ETag: "<version>"` on responses, `If-Match` required on product and order edits (missing: 428, stale: 412). | Standard HTTP, no extra body field. |
| D-10 | Hidden objects | A role that may not call an operation gets 403. A sales user who asks for an order created by another user gets 404. | The existence of other people's orders is not revealed. |
| D-11 | Pagination | Offset paging: `limit` 1 to 200 (default 50), `offset` 0 or more, fixed sort order per list. | Simple to test. |
| D-12 | Money | Integer cents in one currency (EUR). CSV shows `D.DD`. | No rounding errors; no currency conversion. |
| D-13 | Report formats | `?format=json` (default) or `?format=csv`. No `Accept` negotiation. | Easy to call from curl and a spreadsheet. |
| D-14 | Idempotency keys | Not used. Each POST creates a new row. Only the CSV import is idempotent (per SKU). | Scope. Stretch goal 8. |
| D-15 | CORS | No CORS headers at all. | There is no browser client. |
| D-16 | Rate limits | In-process fixed window per user; the system runs as one API instance. | Scope; a shared store is not needed with one instance. |
| D-17 | Identity setup | A realm file imported at start. Tests and the `hb` helper use the test-only client `harbor-smoke` (password grant). | No manual clicking; reproducible. Never use the password grant in a real app. |
| D-18 | Time | All timestamps are `timestamptz`, shown in UTC. A "month" is a UTC calendar month. | One rule everywhere. |
| D-19 | Reservation expiry | None. A confirmed order keeps its reservation until it ships or is cancelled. | Stretch goal 2. |

## 1. The brief

**Client:** Harbor and Pine Supply, a fictional wholesaler of camping and hiking gear with 14 staff, one main warehouse and one small
overflow warehouse. Today they run on three shared spreadsheets: one for stock, one for customer orders, one for monthly reports.
Last quarter two people sold the last 6 tents at the same time, a stock count was overwritten by a copy-paste, and nobody could say who
changed a price.

**Your job:** build their back office as an HTTP API. Staff sign in with Keycloak, see current stock per warehouse, record every stock change as a
movement, take customer orders that reserve stock, move orders through picking and shipping, and read reports. The owner imports the product list
from CSV and the accountant downloads reports as CSV.

**At the end you can demo** (10 minutes, section 11.4): a running system where a warehouse worker receives goods, a sales user places an order that
reserves stock, the order is picked and shipped, stock levels and reports update correctly, a second order that would oversell is refused, and a viewer
cannot change anything. The whole system starts with one command and is removed with one command.

## 2. Goals and non-goals

**Learning goals**
- Design a relational schema with real constraints (keys, checks, foreign keys, unique rules) and prove each index with `EXPLAIN`.
- Model stock as an append-only ledger of movements and keep the derived quantities correct under concurrency.
- Implement an order state machine whose illegal transitions are impossible in the database, not only discouraged in code.
- Use transactions and row locks so that simultaneous requests cannot oversell.
- Validate Keycloak access tokens and enforce role-based access on the server for every operation.
- Import and export CSV safely: validation, per-row result report, idempotent re-import, formula-injection protection.
- Write grouped SQL reports and measure them.

**Non-goals**
- No payments, invoicing, tax, shipping-carrier integration, barcode hardware or purchase orders.
- No customer-facing shop. Customers are records, not users.
- No user interface (decision D-07), no login page, no CORS.
- No microservices: one deployable backend, one database.
- No multi-currency: EUR only.

## 3. Users and stories

| Persona | Keycloak username | Realm role | Needs |
|---------|-------------------|------------|-------|
| Mara, owner | `mara` | `admin` | Manages products, warehouses and prices; imports the catalogue; reads every report and the audit log |
| Tomas, warehouse worker | `tomas` | `warehouse` | Receives goods, adjusts and transfers stock, picks and ships orders |
| Ines, sales rep | `ines` | `sales` | Creates customers and orders, confirms and cancels her own orders |
| Sofia, second sales rep | `sofia` | `sales` | Exists to prove that sales users cannot see each other's orders |
| Pavel, accountant | `pavel` | `viewer` | Read-only access to products, stock and the three reports; exports CSV |

| Story | As ... I want ... so that ... |
|-------|-------------------------------|
| S-01 | As Tomas, I want to record goods received against a product and warehouse, so that the stock level goes up and the receipt is traceable. |
| S-02 | As Tomas, I want to transfer 20 units from the main warehouse to overflow in one action, so that both sides stay consistent even if it fails halfway. |
| S-03 | As Ines, I want to confirm an order and have the stock reserved at today's price, so that nobody else can sell the same units and the price cannot change later. |
| S-04 | As Ines, I want a clear error that names every short product when an order cannot be reserved, so that I can offer the customer an alternative. |
| S-05 | As Tomas, I want to mark an order picked and then shipped, so that reserved stock turns into stock that has left the building. |
| S-06 | As Ines, I want to cancel an order I created, so that its reserved units return to the shelf. |
| S-07 | As Mara, I want to import 1,000 products from CSV and get a row-by-row report of what failed, so that I can fix the file and import again without duplicates. |
| S-08 | As Pavel, I want a low-stock report, a stock valuation report and a sales-by-month report as CSV, so that I can open them in a spreadsheet that cannot be hijacked by a product name. |
| S-09 | As Mara, I want to see who changed a price or cancelled an order and when, so that mistakes can be traced. |
| S-10 | As Mara and Ines, I want to maintain products and customers, with a warning when two people edit the same product, so that nobody overwrites a colleague. |
| S-11 | As Mara, I want each person to see and do only what their role allows, so that cost data and order state are protected. |
| S-12 | As Mara, I want to start and remove the whole system with one command each, and every list to arrive in bounded pages, so that a new laptop or a 20,000-product catalogue never blocks me. |

## 4. Requirements, acceptance tests, traceability

Priority uses MoSCoW: Must, Should, Could. Fixture `F` is the small deterministic data set of section 11.2. Tokens are named after the user (`mara`, `tomas`, `ines`, `sofia`, `pavel`).

### 4.1 Functional requirements

| Id | Requirement | Priority | Acceptance tests |
|----|-------------|----------|------------------|
| R-01 | Product catalogue: SKU (unique, case-insensitive), name, unit, unit cost, unit price, active flag, reorder level | Must | AT-01, AT-31 |
| R-02 | Two warehouses (`MAIN`, `OVERFLOW`) exist from the first start; more are added through the API with no code change | Must | AT-10 |
| R-03 | Every stock change is an immutable movement row of type `receipt`, `issue`, `transfer_out`, `transfer_in`, `adjustment`, `reserve` or `release` | Must | AT-11, AT-12, AT-15 |
| R-04 | On-hand and reserved quantities per product and warehouse are always correct: never negative, reserved never above on-hand, equal to the ledger sums | Must | AT-13, AT-16, AT-22 |
| R-05 | A transfer moves stock between two warehouses atomically | Must | AT-14, AT-15 |
| R-06 | Customers with name, email, phone and shipping address; invalid input gives a field-level error | Must | AT-02 |
| R-07 | Orders follow draft, confirmed, picked, shipped, cancelled; every other transition is refused | Must | AT-18, AT-25 |
| R-08 | Confirming an order reserves stock for all lines or for none | Must | AT-19 |
| R-09 | Cancelling a confirmed or picked order releases its reservations | Must | AT-20 |
| R-10 | The price on a line is copied at confirmation and never changes afterwards | Must | AT-21 |
| R-11 | Low-stock report | Must | AT-28 |
| R-12 | Stock valuation report (quantity times unit cost) per warehouse and in total | Must | AT-29 |
| R-13 | Sales report grouped by month and product with a date filter, shipped orders only | Should | AT-30 |
| R-14 | Role-based access for `admin`, `warehouse`, `sales`, `viewer`, with object-level rules for sales users | Must | AT-04, AT-24, AT-27 |
| R-15 | The roles `warehouse` and `sales` never receive cost or margin fields | Should | AT-05 |
| R-16 | CSV product import with per-row validation and a result report | Must | AT-31, AT-34 |
| R-17 | CSV product import is idempotent per SKU | Must | AT-32 |
| R-18 | CSV export is protected against spreadsheet formula injection | Must | AT-33 |
| R-19 | Audit log of price changes, order state changes and imports | Should | AT-23 |
| R-20 | Every list is paginated with a hard maximum page size of 200 | Must | AT-06 |
| R-21 | Optimistic concurrency on product and order edits | Should | AT-07, AT-26 |
| R-22 | Every error response is RFC 9457 problem details | Must | AT-08 |
| R-23 | One command starts the stack, one command removes it with its data | Must | AT-09 |
| R-24 | Drift check: an admin endpoint lists every `stock_level` row that differs from the ledger sums | Must | AT-17 |
| R-25 | Request limits: JSON body at most 1 MiB, rate limits per user | Should | AT-35 |
| R-26 | The contract file `openapi.yaml` lists exactly the implemented operations | Should | AT-36 |
| R-27 | Every operation except `GET /health` requires a valid Keycloak access token | Must | AT-03 |

### 4.2 Non-functional requirements

How each is measured, with tool, data size and threshold, is in section 11.3.

| Id | Requirement | Threshold |
|----|-------------|-----------|
| N-01 | Latency of list and detail operations on the load seed (11.2): 20,000 products, 30,000 orders, 209,500 movements | p95 below 250 ms over 200 sequential requests |
| N-02 | Report duration on the load seed | Each report below 1.5 s; the sales report for one month uses `ix_sales_order_shipped_at` |
| N-03 | CSV import throughput | 5,000 valid rows in below 30 s |
| N-04 | Reproducible environment | Images pinned (`postgres:17-alpine`, `quay.io/keycloak/keycloak:26.8.2`); the database builds from an empty volume in below 30 s |
| N-05 | Automated tests | All 35 acceptance tests marked `auto` in 4.3 run with one command and fail the run when one fails |
| N-06 | No secret in Git | `.env` is ignored; the three disposable passwords appear only in `.env.example` and the README |

### 4.3 Acceptance tests

Each test states Given (data), When (call), Then (observable result). Every test starts from a freshly loaded fixture `F` unless it says otherwise. "Auto" means an automated test you write; "manual" means a scripted check you run and paste into your as-built notes.
Calls use the operations of section 8; tokens are obtained as in section 6.6.

| Id | Req | Wk | Kind | Given / When / Then |
|----|-----|----|------|---------------------|
| AT-01 | R-01 | 1 | auto | Given `F` (product 1 has SKU `TENT-2P`). When `mara` calls `POST /api/v1/products` with `{"sku":"tent-2p","name":"Duplicate","unit":"each","unit_cost_cents":1,"unit_price_cents":2}`. Then 409 with `type` ending `/conflict-duplicate` and `field` equal to `sku`. And as table owner, `INSERT INTO product (sku,name,unit,unit_cost_cents,unit_price_cents) VALUES ('TENT-2P','x','each',1,2)` fails with SQLSTATE 23505 on constraint `uq_product_sku`. |
| AT-02 | R-06 | 1 | auto | Given `F`. When `ines` calls `POST /api/v1/customers` with name `Test Shop`, email `not-an-email`, and a valid address. Then 422, content type `application/problem+json`, `errors` contains `{"field":"email","code":"invalid-format"}`, and no customer was created. |
| AT-03 | R-27 | 1 | auto | Given the API is running. When a call to `GET /api/v1/products` carries (a) no token, (b) `Bearer abc`, (c) a token with header `alg` set to `none`, (d) an HS256 token signed with the string `harbor`, (e) an RS256 token signed by a key the test generated, (f) a real token of client `harbor-noaud` (wrong audience), (g) a real token of client `harbor-short` after waiting 12 s (expired). Then every call returns 401 and `WWW-Authenticate: Bearer`. A real `mara` token returns 200. |
| AT-04 | R-14 | 1 | auto | Given `F`. When `pavel` calls every POST, PUT and PATCH operation listed in `openapi.yaml` with an empty body. Then every call returns 403 (the role check runs before validation and before the lookup). And `DELETE /api/v1/products/1` by any role returns 405. |
| AT-05 | R-15 | 1 | auto | Given `F`. When `tomas` and `ines` call `GET /api/v1/products/1`. Then 200 and the JSON has no key `unit_cost_cents` and no key `margin_cents` (absent, not null). When `mara` and `pavel` call it, then both keys are present: `unit_cost_cents` 8000, `margin_cents` 6900. |
| AT-06 | R-20 | 1 | auto | Given `F`. When `mara` calls `GET /api/v1/products?limit=100000`. Then 422 with `errors[0]` equal to `{"field":"limit","code":"out-of-range",...}`. `GET /api/v1/products` returns `limit` 50 and `offset` 0; `?limit=200` returns 200 OK with `limit` 200 and at most 200 items. `GET /api/v1/products?q=%27%20OR%201%3D1--` (the text `' OR 1=1--`) returns 200 with `total` 0. |
| AT-07 | R-21 | 1 | auto | Given `F`. When `mara` gets product 1 (header `ETag: "1"`), then patches it with `If-Match: "1"` and `{"name":"Trail Tent 2P"}`: 200 and `ETag: "2"`. Patching again with `If-Match: "1"`: 412 and the name is unchanged. Patching with no `If-Match`: 428. |
| AT-08 | R-22 | 1 | auto | Given `F`. When these calls are made (every call without a named user is made by `mara`): no token (401), `pavel` POST product (403), `GET /api/v1/products/999999` (404), body `{` (400), `ines` POST customer with empty name (422), `GET /nope` (404), `DELETE /api/v1/products/1` (405), `docker compose stop db` then `GET /api/v1/products` (503; restart db afterwards). Then every response has `Content-Type: application/problem+json`, a body with `type`, `title`, `status` and `request_id`, `status` equals the HTTP status, and `type` starts with `https://harbor-and-pine.example/problems/`. |
| AT-09 | R-23 | 1 | manual | Given a checkout with `.env` copied from `.env.example` and images built once. When `docker compose up -d --wait` runs. Then it exits 0 within 120 s and `curl -s http://localhost:8110/health` prints `{"status":"ok","database":"up"}`. When `docker compose down -v --remove-orphans` runs, then the three label commands of 6.8 (`docker ps -a`, `docker volume ls`, `docker network ls`, each with `--filter "label=com.docker.compose.project=harbor"`) print only their header line. |
| AT-10 | R-02 | 2 | auto | Given `F`. When `mara` creates warehouse `{"code":"dock2","name":"Dock 2"}` (201, `code` stored as `DOCK2`, id 3), then `tomas` receives 5 units of product 1 into warehouse 3. Then `GET /api/v1/stock?warehouse_id=3` returns one row: product 1, `on_hand` 5, `reserved` 0, `available` 5. |
| AT-11 | R-03 | 2 | auto | Given the stack is running. When connected to the database as role `harbor_app`, each of `UPDATE stock_movement SET reason = 'x'`, `DELETE FROM stock_movement`, `TRUNCATE stock_movement`, `UPDATE audit_entry SET action = action` and `CREATE TABLE t (a int)` runs. Then each fails with `permission denied` (for the last: `permission denied for schema public`). |
| AT-12 | R-03 | 2 | auto | Given `F`. When `mara` calls PUT, PATCH and DELETE on `/api/v1/stock-movements`. Then every call returns 405 and the `Allow` header is `GET, POST`. When `mara` calls GET, PUT, PATCH and DELETE on `/api/v1/stock-movements/1` (a path that does not exist), every call returns 404. |
| AT-13 | R-04 | 2 | auto | Given `F` (product 3 `BAG-0C`: MAIN on-hand 10, available 10). When 50 threads at the same moment call `POST /api/v1/transfers` for product 3, 1 unit, MAIN to OVERFLOW. Then exactly 10 calls return 201 and 40 return 409 `insufficient-stock`; afterwards product 3 has MAIN `on_hand` 0 and OVERFLOW `on_hand` 10; `GET /api/v1/stock/drift` returns no items. |
| AT-14 | R-05 | 2 | auto | Given `F` and a test trigger `trg_test_fail_transfer_in` created as table owner that raises an exception on every INSERT of a `transfer_in` movement. When `tomas` transfers 5 units of product 1 from MAIN to OVERFLOW. Then 500 `internal-error` whose `detail` is exactly `An unexpected error occurred.` (no word of the trigger or SQL); product 1 is still MAIN 12 and OVERFLOW 3; `stock_movement` has the same row count as it had before the call. Drop the trigger in test teardown. |
| AT-15 | R-03, R-05 | 2 | auto | Given `F`. When `tomas` receives 100 units of product 1 into MAIN (201, `stock.on_hand` 112) then transfers 20 units MAIN to OVERFLOW (201). Then MAIN is 92 and OVERFLOW is 23; the transfer response has two `movement_ids`; `GET /api/v1/stock-movements?product_id=1&type=transfer_out` shows `on_hand_delta` -20 and the `transfer_in` row shows +20 with the same `transfer_id`; `GET /api/v1/stock/drift` returns no items. |
| AT-16 | R-04 | 2 | auto | Given `F`. When `tomas` adjusts product 1 in MAIN by -3 with reason `Damaged in handling`: 201 and `stock.on_hand` 9. Adjusting with no `reason`: 422 `required` on `reason`. Adjusting with reason `ab`: 422 `too-short`. Adjusting by 0: 422 `out-of-range` on `quantity`. Adjusting product 1 by -10 when on-hand is 9: 409 `insufficient-stock` with `shortages[0]` `{"product_id":1,"sku":"TENT-2P","requested":10,"available":9}` and on-hand stays 9. |
| AT-17 | R-24 | 2 | auto | Given `F`. When the test runs, as table owner, `UPDATE stock_level SET on_hand = on_hand + 1 WHERE product_id = 1 AND warehouse_id = 1` and `mara` calls `GET /api/v1/stock/drift`. Then `total` is 1 and `items[0]` equals `{"product_id":1,"warehouse_id":1,"stored_on_hand":13,"ledger_on_hand":12,"stored_reserved":0,"ledger_reserved":0}`. After the owner reverses the update, `total` is 0. |
| AT-18 | R-07 | 3 | auto | Given one order in each status (draft, confirmed, picked, shipped, cancelled). When each of the four actions `confirm`, `pick`, `ship`, `cancel` is called on each order by `mara`. Then exactly the six pairs draft+confirm, draft+cancel, confirmed+pick, confirmed+cancel, picked+ship, picked+cancel succeed (200); the other 14 pairs return 409 `invalid-transition` and the order is unchanged (same `status` and `version`). Every pair uses its own order (fixture orders 1 and 4 serve as the shipped and cancelled ones). And `POST /api/v1/orders` always returns `status` `draft`, and `PATCH /api/v1/orders/{id}` with `{"status":"shipped"}` returns 422 with `unknown-field`. |
| AT-19 | R-08 | 3 | auto | Given `F` and a draft order by `ines` for customer 1, warehouse 1, lines product 1 x 2 (available 12) and product 2 x 3 (available 2). When `ines` confirms it. Then 409 `insufficient-stock` with `shortages` equal to `[{"product_id":2,"sku":"TENT-4P","requested":3,"available":2}]`; the order is still `draft`; product 1 MAIN `reserved` is 0; no `reserve` movement exists for the order. |
| AT-20 | R-09 | 3 | auto | Given `F` and a confirmed order for product 1 x 2 (product 1 MAIN `reserved` 2). When `ines` cancels it with reason `Customer changed mind`. Then 200 `cancelled`; `reserved` is 0 and `on_hand` is 12; a `release` movement with `reserved_delta` -2 and the order id exists; `GET /api/v1/orders/{id}/events` has three entries (null to draft, draft to confirmed, confirmed to cancelled) and the last has the reason. In a second run of the same setup, while the order is confirmed (reserved 2) and before any cancel, `tomas` adjusting product 1 in MAIN by -11 returns 409 `insufficient-stock` with `shortages[0]` `{"product_id":1,"sku":"TENT-2P","requested":11,"available":10}`, and by -10 returns 201. |
| AT-21 | R-10 | 3 | auto | Given `F` and a draft order for product 1 x 2. When `ines` confirms it (line `unit_price_cents` 14900, `total_cents` 29800), then `mara` patches product 1 to `unit_price_cents` 15900. Then `GET /api/v1/orders/{id}` still shows line price 14900 and total 29800. |
| AT-22 | R-04 | 3 | auto | Given `F` and 50 draft orders by `ines`, each for product 3 x 1 at warehouse 1 (available 10). When 50 threads confirm them at the same moment. Then exactly 10 calls return 200 and 40 return 409 `insufficient-stock`; product 3 MAIN is `on_hand` 10, `reserved` 10, `available` 0; exactly 10 `reserve` movements exist; `GET /api/v1/stock/drift` returns no items. |
| AT-23 | R-19 | 3 | auto | Given `F`. When `mara` patches product 1 `unit_price_cents` from 14900 to 15900, then an order is confirmed and shipped. Then `GET /api/v1/audit?entity_type=product&entity_id=1` (by `mara`) contains one entry with `action` `product.price_changed`, `old_value` `{"unit_price_cents":14900}`, `new_value` `{"unit_price_cents":15900}` and `actor_id` of `mara`; `GET /api/v1/audit?entity_type=order&entity_id={id}` contains `order.confirmed` and `order.shipped`, each with `old_value`/`new_value` of the form `{"status":"..."}`. `pavel` calling `GET /api/v1/audit` gets 403. |
| AT-24 | R-14 | 3 | auto | Given a draft order created by `ines`. When `sofia` calls `GET /api/v1/orders/{id}`, `POST .../confirm`, `POST .../cancel` and `GET .../events`. Then every call returns 404. `mara` and `tomas` calling `GET /api/v1/orders/{id}` get 200; `sofia`'s `GET /api/v1/orders` does not list it; `pavel` calling `GET /api/v1/orders` gets 403. |
| AT-25 | R-07 | 3 | auto | Given `F` and a confirmed order for product 1 x 2 (MAIN on-hand 12, reserved 2). When `tomas` picks it: 200 `picked`, stock unchanged (12 / 2). When `tomas` ships it: 200 `shipped`, `shipped_at` set, MAIN `on_hand` 10 and `reserved` 0, and an `issue` movement with `on_hand_delta` -2 and `reserved_delta` -2. |
| AT-26 | R-21 | 3 | auto | Given a draft order (`ETag: "1"`). When `ines` calls `PUT /api/v1/orders/{id}/lines` with `If-Match: "1"` (200, `ETag: "2"`), repeats it with `If-Match: "1"` (412), sends it with no `If-Match` (428), then confirms the order and calls it again with `If-Match: "3"`. Then the last call returns 409 `order-not-draft`. |
| AT-27 | R-14 | 3 | auto | Given a draft order of `ines` and a confirmed order of `ines`. When `tomas` calls `confirm` on the draft and `cancel` on the confirmed one; `ines` calls `pick` on the confirmed one. Then every call returns 403. Given a picked order of `ines`, when `ines` calls `cancel`: 403; when `mara` calls `cancel`: 200 and the reservation is released. |
| AT-28 | R-11 | 4 | auto | Given `F`. When `pavel` calls `GET /api/v1/reports/low-stock`. Then `total` is 5 and `items` are, in order, `TENT-4P` available 2, `BAG-0C` 10, `LAMP-H` 14, `BOT-1L` 24, `FUEL-230` 40. Inactive product 10 is absent. |
| AT-29 | R-12 | 4 | auto | Given `F`. When `pavel` calls `GET /api/v1/reports/stock-valuation`. Then `warehouses` is `[{"warehouse_id":1,"warehouse_code":"MAIN","value_cents":314300},{"warehouse_id":2,"warehouse_code":"OVERFLOW","value_cents":71100}]` and `total_cents` is 385400. With `?format=csv` the `value_eur` column sums to 3854.00. |
| AT-30 | R-13 | 4 | auto | Given `F` (orders 1 to 3 shipped, order 4 cancelled). When `pavel` calls `GET /api/v1/reports/sales?from=2026-10-01&to=2026-10-31`. Then `rows` are, in order, `2026-10` `MAT-R` 4 / 13960, `2026-10` `STOVE-1` 3 / 11970, `2026-10` `TENT-2P` 3 / 44700 and `totals` is `[{"month":"2026-10","quantity":10,"revenue_cents":70630}]`. With `from=2026-11-01&to=2026-11-30` the totals are quantity 3 and revenue 11470. With `from=2026-10-16&to=2026-10-28` only order 2 counts (quantity 5, revenue 28860). The cancelled order 4 never counts. |
| AT-31 | R-16, R-01 | 4 | auto | Given the generated file of 11.2 (1,000 data rows, 7 invalid). When `mara` posts it to `POST /api/v1/imports/products`. Then 201 with `total_rows` 1000, `created_count` 993, `updated_count` 0, `unchanged_count` 0, `rejected_count` 7; `GET /api/v1/imports/products/{id}/rows?outcome=rejected` lists exactly the row numbers 14, 65, 129, 257, 334, 513, 1000 with the field and code of the table in 11.2; the database has 993 products with SKU starting `IMP-`. |
| AT-32 | R-17 | 4 | auto | Given AT-31 was run. When the same file is posted again: 201 with `created_count` 0, `updated_count` 0, `unchanged_count` 993, `rejected_count` 7, and still 993 `IMP-` products. When the price in row 2 is changed to `2.60` and the file is posted again: `updated_count` 1, `unchanged_count` 992, and the audit log has one `product.price_changed` for `IMP-0001` with 250 and 260. |
| AT-33 | R-18 | 4 | auto | Given product `EVIL-1` created with name `=HYPERLINK("http://x")` and 1 unit received into MAIN. When `pavel` calls `GET /api/v1/stock?product_id={id}&format=csv`. Then after the BOM the body is exactly the header line `sku,product_name,warehouse_code,on_hand,reserved,available` and the line `EVIL-1,"'=HYPERLINK(""http://x"")",MAIN,1,0,1`, each ended by CRLF. |
| AT-34 | R-16 | 4 | auto | Given the API is running. When `mara` posts (a) a file of 5,242,881 bytes: 413 `payload-too-large`; (b) a file whose header is `sku,name`: 422 with `errors[0].code` `invalid-header`; (c) a file with 20,001 data rows: 422 `too-many-rows`; (d) a file that is not UTF-8: 422 `invalid-encoding`. When `tomas` posts a valid file: 403. After (a) to (d) no `import_job` row exists. |
| AT-35 | R-25 | 4 | auto | Given the default limits (`RATE_LIMIT_HEAVY_PER_MINUTE=10`) and no heavy call by `sofia` in the last 60 s. When `sofia` calls `GET /api/v1/stock?format=csv` 11 times within 60 s. Then calls 1 to 10 return 200 and call 11 returns 429 `rate-limited` with a `Retry-After` header holding an integer from 1 to 60. And `ines` calling `POST /api/v1/customers` with a body of 1,048,577 bytes gets 413. |
| AT-36 | R-26 | 4 | auto | Given `openapi.yaml`. When the test calls every operation it lists without a token. Then every call returns 401 (not 404 or 405), except `GET /health` which returns 200. And `GET /docs`, `/redoc`, `/openapi.json`, `/metrics`, `/debug` and `/api/v1/admin` return 404 with a problem body. |

### 4.4 Traceability matrix

Week = the sprint week in which the requirement is first complete.

| Req | Story | Operations | Entities | Acceptance tests | Wk |
|-----|-------|------------|----------|------------------|----|
| R-01 | S-07, S-10 | OP-02 to OP-05, OP-32 | product | AT-01, AT-31 | 1 |
| R-02 | S-01 | OP-06 to OP-08, OP-12 | warehouse, stock_level | AT-10 | 2 |
| R-03 | S-01 | OP-11, OP-12, OP-13 | stock_movement | AT-11, AT-12, AT-15 | 2 |
| R-04 | S-01, S-02, S-03 | OP-12, OP-13, OP-24 | stock_level, stock_movement | AT-13, AT-16, AT-22 | 2 and 3 |
| R-05 | S-02 | OP-13, OP-14 | stock_movement, stock_level | AT-14, AT-15 | 2 |
| R-06 | S-10 | OP-15 to OP-18 | customer | AT-02 | 1 |
| R-07 | S-03, S-05 | OP-21 to OP-27 | sales_order, order_transition, order_event | AT-18, AT-25 | 3 |
| R-08 | S-03, S-04 | OP-24 | sales_order, order_line, stock_level, stock_movement | AT-19 | 3 |
| R-09 | S-06 | OP-27 | sales_order, stock_movement, order_event | AT-20 | 3 |
| R-10 | S-03 | OP-24 | order_line, product | AT-21 | 3 |
| R-11 | S-08 | OP-29 | product, stock_level | AT-28 | 4 |
| R-12 | S-08 | OP-30 | product, stock_level, warehouse | AT-29 | 4 |
| R-13 | S-08 | OP-31 | sales_order, order_line, product | AT-30 | 4 |
| R-14 | S-11 | OP-02 to OP-35 | app_user | AT-04, AT-24, AT-27 | 1 and 3 |
| R-15 | S-11 | OP-02, OP-03 | product | AT-05 | 1 |
| R-16 | S-07 | OP-32 to OP-34 | import_job, import_row_result, product | AT-31, AT-34 | 4 |
| R-17 | S-07 | OP-32 | import_job, import_row_result, product, audit_entry | AT-32 | 4 |
| R-18 | S-08 | OP-09, OP-29 to OP-31 | product, stock_level | AT-33 | 4 |
| R-19 | S-09 | OP-05, OP-24 to OP-27, OP-32, OP-35 | audit_entry | AT-23 | 3 |
| R-20 | S-12 | every list operation | none (all lists) | AT-06 | 1 |
| R-21 | S-10, S-03 | OP-05, OP-22, OP-23 | product, sales_order | AT-07, AT-26 | 1 and 3 |
| R-22 | S-04 | every operation | none (all errors) | AT-08 | 1 |
| R-23 | S-12 | OP-01 | none (Compose stack) | AT-09 | 1 |
| R-24 | S-01, S-02 | OP-10 | stock_level, stock_movement | AT-17 | 2 |
| R-25 | S-12 | every operation | none (HTTP layer) | AT-35 | 4 |
| R-26 | S-12 | every operation | none (contract file) | AT-36 | 4 |
| R-27 | S-11 | every operation | app_user | AT-03 | 1 |
| N-01 | S-12 | OP-02, OP-03, OP-09, OP-20 | product, sales_order, stock_level | measurement 11.3 | 4 |
| N-02 | S-08 | OP-29 to OP-31 | sales_order, order_line | measurement 11.3 | 4 |
| N-03 | S-07 | OP-32 | product, import_row_result | measurement 11.3 | 4 |
| N-04 | S-12 | OP-01 | all tables | measurement 11.3 | 1 |
| N-05 | S-11 | all operations | all tables | the test run | 4 |
| N-06 | S-11 | none (repository check) | none | check 11.3 | 1 |

## 5. Architecture

**Diagram 1: system context.** Open [diagrams/01-context.drawio](diagrams/01-context.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it:
- Grey dashed boxes are people or files outside the system: Mara (admin), Tomas (warehouse), Ines and Sofia (sales), Pavel (viewer), the product list CSV file and the accountant's spreadsheet.
- The blue box is the system you build: the Harbor Back Office API with one database.
- The yellow dashed box is Keycloak, the external identity provider. Every person first gets a token from Keycloak, then calls the API with it; the API only fetches Keycloak's public keys to verify tokens.
- Arrows are labelled with the main interaction. CSV upload goes into the system, CSV download comes out.

**Diagram 2: containers and components.** Open [diagrams/02-containers.drawio](diagrams/02-containers.drawio) (same viewer).

How to read it:
- The big grey box is the API container (port 8110). Inside it: **HTTP layer** (routing, JSON parsing, validation, problem details, headers), **Auth and policy** (token check, the role table), **Application services** (one function per use case: receive stock, transfer, confirm order, import products; they also write the audit and order-event rows), **CSV module** (import parser, export writer, formula neutralising) and **Data access** (queries, transactions, locks, report SQL).
- Outside it: the client (curl helper or test suite), Keycloak (yellow) and PostgreSQL 17 (green).
- Arrows: the client calls the HTTP layer; the HTTP layer asks Auth and policy to check the token and calls the services; Auth and policy fetches Keycloak's keys; services use the CSV module and Data access; Data access talks SQL to PostgreSQL.

**Diagram 4: local deployment.** Open [diagrams/04-deployment.drawio](diagrams/04-deployment.drawio) (same viewer). Diagram 3 (data model) is in section 7 and Diagram 5 (order states) in section 8.6.

How to read it:
- The grey box is the Docker Compose project `harbor` with its network `harbor-net`. It holds three containers, `keycloak`, `api` and `db`, plus the volume `pg_data`.
- Edge labels are addresses: `127.0.0.1:8110` and `127.0.0.1:8180` are the only ports published to your computer. `db` and `keycloak` are reachable from `api` only inside the network (`db:5432`, `keycloak:8080`).
- Dashed boxes are files mounted read-only: `keycloak/realm-harbor.json` is imported by Keycloak at start; `db/init` runs once on an empty volume and `db/fixtures` is only read by the `psql` commands of section 11.

**Sequence 1: obtaining and checking a token.**

```mermaid
sequenceDiagram
    participant C as Client (hb helper or test)
    participant K as Keycloak (8180)
    participant A as API (8110)
    participant D as PostgreSQL
    C->>K: POST token endpoint (client harbor-smoke, username, password)
    K-->>C: access_token (RS256, 300 s)
    C->>A: GET /api/v1/products with Authorization Bearer token
    A->>K: GET certs (only when the key set is not cached)
    K-->>A: signing keys
    A->>A: check signature, iss, aud, exp, then role against the policy table
    A->>D: SELECT products
    D-->>A: rows
    A-->>C: 200 with ETag, X-Request-Id
```

**Sequence 2: confirming an order (one transaction).**

```mermaid
sequenceDiagram
    participant C as Client
    participant A as API
    participant D as PostgreSQL
    C->>A: POST /orders/{id}/confirm
    A->>D: BEGIN
    A->>D: SELECT sales_order FOR UPDATE (check owner and status)
    A->>D: lock stock_level rows, ascending product_id, FOR UPDATE
    A->>A: available = on_hand - reserved for every line
    alt any line is short
        A->>D: ROLLBACK
        A-->>C: 409 insufficient-stock with every short line
    else all lines available
        A->>D: INSERT reserve movements, UPDATE stock_level, set line prices, UPDATE sales_order
        A->>D: INSERT order_event and audit_entry, COMMIT
        A-->>C: 200 order with status confirmed
    end
```

**Ports (host side, all bound to 127.0.0.1):**

| Port | Service | Used by | If it is already taken |
|------|---------|---------|------------------------|
| 8110 | API | `hb` helper, tests, demo | Find the process: Windows `Get-NetTCPConnection -LocalPort 8110`; macOS and Linux `lsof -i :8110`. Stop it, or set `API_PORT` in `.env` to a free port and change `8110` in `hb` and in the tests. |
| 8180 | Keycloak | token requests, API issuer | Same commands with 8180. Other Code101 labs also use 8180: stop them first (`docker compose down` in their folder). After changing `KEYCLOAK_PORT` in `.env`, also change `8180` in `hb` and in the tests. |
| none | PostgreSQL | only inside Docker | Not published. Use `docker compose exec db psql` (section 6.8). |

## 6. Setup

Follow this section top to bottom on a clean machine. Nothing here needs an account or an API key.

### 6.1 What to install

| Tool | Version | Why | Install | Check and expected output | Download |
|------|---------|-----|---------|---------------------------|----------|
| Docker Desktop (Engine + Compose) | Engine 29.x, Compose 5.x, Linux containers | Runs PostgreSQL, Keycloak and your API | Windows: `wsl --install`, restart, then `winget install --id Docker.DockerDesktop -e`. macOS: `brew install --cask docker`. Linux: install Docker Engine and the Compose plugin from the page in the last column (not inside WSL) | `docker --version` prints `Docker version 29.` followed by numbers; `docker compose version` prints `Docker Compose version v5.`; `docker info` prints a report and no line starting `ERROR` (start Docker Desktop first if it does) | https://docs.docker.com/get-started/get-docker/ |
| Git | 2.28 or newer | Version control (`git init -b main`) | Windows: `winget install --id Git.Git -e --source winget`, then open a new terminal. macOS: `brew install git`. Debian and Ubuntu: `sudo apt install git` | `git --version` prints `git version 2.` followed by numbers | https://git-scm.com/downloads |
| curl | 7.55 or newer | Calls the API; reads headers from a file (`-H @file`) | Windows 10 and 11 include `curl.exe`. macOS includes `curl`. Debian and Ubuntu: `sudo apt install curl` | Windows: `curl.exe --version`; macOS and Linux: `curl --version`. First line starts `curl 8.` or `curl 7.` | https://curl.se/download.html |
| Stack A: Python | 3.12 or newer on your computer (the API image uses 3.14.10) | Runs the tests and gives your editor completion | Windows: `winget install --id Python.PythonInstallManager -e`, then open a new terminal; if `python --version` says no runtime is installed, run `py install 3.14` once. macOS: `brew install python`. Debian and Ubuntu: `sudo apt update` then `sudo apt install python3 python3-venv` | Windows: `python --version`; macOS and Linux: `python3 --version`. Prints `Python 3.` with minor version 12 or higher | https://www.python.org/downloads/ |
| Stack B: .NET SDK | 11.0.100 or a later 11.0.1xx | Builds and tests the API on your computer | Windows: `winget install Microsoft.DotNet.SDK.11`. macOS: the `.pkg` installer from the download page. Linux: `curl -sSL https://dot.net/v1/dotnet-install.sh -o dotnet-install.sh`, then `bash dotnet-install.sh --channel 11.0`, then add `~/.dotnet` to `PATH` as the script prints | `dotnet --version` prints `11.0.100` or a later `11.0.1xx` | https://dotnet.microsoft.com/en-us/download/dotnet/11.0 |
| Stack C: Go | 1.27.4 | Builds and tests the API on your computer | Windows: `winget install --id GoLang.Go -e`. macOS: `brew install go`. Linux: download the archive for your CPU from the page below and follow https://go.dev/doc/install | `go version` prints `go version go1.27.4` followed by your OS and CPU | https://go.dev/dl/ |
| Editor (optional) | any current release | Edits files and opens the `.drawio` diagrams | Windows: `winget install --id Microsoft.VisualStudioCode -e`. macOS: `brew install --cask visual-studio-code`. Linux: download from the page below. Then run `code --install-extension hediet.vscode-drawio` | `code --version` prints three lines | https://code.visualstudio.com/download |

You install only the stack tool of the stack you chose (A, B or C). The images `postgres:17-alpine`, `quay.io/keycloak/keycloak:26.8.2` and the base images of your Dockerfile are downloaded by Docker on first use.

### 6.2 Create the repository skeleton

Do this in a new folder outside the Code101 folder. All commands run from the folder `harbor-and-pine` unless a step says otherwise.

1. Create the folder and the repository.
   - Windows (PowerShell): `mkdir harbor-and-pine; cd harbor-and-pine; git init -b main`
   - macOS and Linux (bash or zsh): `mkdir harbor-and-pine && cd harbor-and-pine && git init -b main`
   - You see `Initialized empty Git repository in .../harbor-and-pine/.git/`.
2. Create the sub-folders.
   - Windows (PowerShell): `New-Item -ItemType Directory -Force db\init, db\fixtures, keycloak, api, tests, tools, samples, docs, diagrams | Out-Null`
   - macOS and Linux: `mkdir -p db/init db/fixtures keycloak api tests tools samples docs diagrams`
   - You see no output. Check with `ls` (or `dir`): eight top-level folders exist (`api`, `db`, `diagrams`, `docs`, `keycloak`, `samples`, `tests`, `tools`) and `db` holds `fixtures` and `init`. For stack C the folder `tests` stays empty because Go tests live in `api/tests` (6.5).
3. Create the files of section 6.3 and the stack files of section 6.5, exactly as shown.
4. Create your private settings file from the example.
   - Windows (PowerShell): `Copy-Item .env.example .env`
   - macOS and Linux: `cp .env.example .env`
   - Check it is ignored: `git check-ignore .env` prints `.env`.

### 6.3 Configuration files (shown in full)

#### `.gitignore`

```
.env
hb-headers.tmp
.venv/
__pycache__/
.pytest_cache/
bin/
obj/
TestResults/
```

#### `.env.example`

```
# Disposable local practice values only. Copy to .env (Git ignores .env). Never reuse these values anywhere else.
POSTGRES_DB=harbor
POSTGRES_USER=harbor_owner
POSTGRES_PASSWORD=harbor_owner_local_only
APP_DB_PASSWORD=harbor_app_local_only
KEYCLOAK_ADMIN=kcadmin
KEYCLOAK_ADMIN_PASSWORD=kcadmin_local_only
API_PORT=8110
KEYCLOAK_PORT=8180
LOG_LEVEL=INFO
DB_POOL_SIZE=20
MAX_UPLOAD_BYTES=5242880
RATE_LIMIT_PER_MINUTE=300
RATE_LIMIT_HEAVY_PER_MINUTE=10
```

| Variable | Read by | Meaning | Change allowed |
|----------|---------|---------|------------|
| `POSTGRES_DB` | db, api | Database name | No |
| `POSTGRES_USER` | db | Owner role. It is a superuser inside the container and runs the init files, the fixtures and your measurements. The API never uses it | No |
| `POSTGRES_PASSWORD` | db | Password of the owner role | No (local only) |
| `APP_DB_PASSWORD` | db (creates the role), api | Password of the role `harbor_app` that the API uses; that role has the limited grants of section 7 | No (local only) |
| `KEYCLOAK_ADMIN`, `KEYCLOAK_ADMIN_PASSWORD` | keycloak | Bootstrap admin of the Keycloak console at http://localhost:8180. The API and the tests never use it | No (local only) |
| `API_PORT` | compose | Host port of the API (container port stays 8110) | Only if 8110 is taken |
| `KEYCLOAK_PORT` | compose | Host port of Keycloak (container port stays 8080); also part of the token issuer | Only if 8180 is taken |
| `LOG_LEVEL` | api | One of `DEBUG`, `INFO`, `WARNING`, `ERROR` | No |
| `DB_POOL_SIZE` | api | Maximum database connections of the API pool | No. 20 covers the 50-thread tests: the other threads wait up to 30 s for a connection |
| `MAX_UPLOAD_BYTES` | api | Largest accepted CSV upload: 5 MiB = 5,242,880 bytes | No |
| `RATE_LIMIT_PER_MINUTE` | api | Requests per user per 60 s window, all operations except `GET /health` | Only for measurements (11.3) |
| `RATE_LIMIT_HEAVY_PER_MINUTE` | api | Requests per user per 60 s window for the heavy operations: every `/reports/*` call, every call with `format=csv`, and `POST /api/v1/imports/products` | Only for measurements (11.3) |

The other settings of the API are fixed in `docker-compose.yml` (next section): `DB_HOST`, `DB_PORT`, `DB_NAME`, `DB_USER`, `DB_PASSWORD`, `OIDC_ISSUER`, `OIDC_JWKS_URL`, `OIDC_AUDIENCE`, `TZ`.
Your code reads exactly these names. Confirm the file works with 6.7.

#### `db/init/000_roles.sql`

```sql
\getenv app_password APP_DB_PASSWORD
CREATE ROLE harbor_app LOGIN PASSWORD :'app_password' NOSUPERUSER NOCREATEDB NOCREATEROLE;
```

Line 1 copies the container variable `APP_DB_PASSWORD` into the psql variable `app_password` (psql meta-command `\getenv`, PostgreSQL 15 and later). Line 2 creates the limited role; `:'app_password'` inserts the value as a quoted string. The PostgreSQL image runs every file in `/docker-entrypoint-initdb.d` in file-name order, once, when the data volume is empty.

#### `docker-compose.yml`

```yaml
name: harbor
services:
  db:
    image: postgres:17-alpine
    environment:
      POSTGRES_DB: ${POSTGRES_DB}
      POSTGRES_USER: ${POSTGRES_USER}
      POSTGRES_PASSWORD: ${POSTGRES_PASSWORD}
      APP_DB_PASSWORD: ${APP_DB_PASSWORD}
      TZ: UTC
      PGTZ: UTC
    volumes:
      - pg_data:/var/lib/postgresql/data
      - ./db/init:/docker-entrypoint-initdb.d:ro
      - ./db/fixtures:/fixtures:ro
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -h 127.0.0.1 -U $$POSTGRES_USER -d $$POSTGRES_DB"]
      interval: 3s
      timeout: 3s
      retries: 30
      start_period: 5s
    networks:
      - harbor-net
  keycloak:
    image: quay.io/keycloak/keycloak:26.8.2
    command: ["start-dev", "--import-realm"]
    environment:
      KC_BOOTSTRAP_ADMIN_USERNAME: ${KEYCLOAK_ADMIN}
      KC_BOOTSTRAP_ADMIN_PASSWORD: ${KEYCLOAK_ADMIN_PASSWORD}
      KC_HOSTNAME: http://localhost:${KEYCLOAK_PORT:-8180}
      KC_HOSTNAME_BACKCHANNEL_DYNAMIC: "true"
      KC_HEALTH_ENABLED: "true"
    ports:
      - "127.0.0.1:${KEYCLOAK_PORT:-8180}:8080"
    volumes:
      - ./keycloak/realm-harbor.json:/opt/keycloak/data/import/realm-harbor.json:ro
    healthcheck:
      test: ["CMD", "bash", "-c", "exec 3<>/dev/tcp/127.0.0.1/9000 && printf 'GET /health/ready HTTP/1.1\\r\\nHost: localhost\\r\\nConnection: close\\r\\n\\r\\n' >&3 && grep -q UP <&3"]
      interval: 5s
      timeout: 5s
      retries: 60
      start_period: 30s
    networks:
      - harbor-net
  api:
    build: ./api
    environment:
      DB_HOST: db
      DB_PORT: "5432"
      DB_NAME: ${POSTGRES_DB}
      DB_USER: harbor_app
      DB_PASSWORD: ${APP_DB_PASSWORD}
      DB_POOL_SIZE: ${DB_POOL_SIZE:-20}
      OIDC_ISSUER: http://localhost:${KEYCLOAK_PORT:-8180}/realms/harbor
      OIDC_JWKS_URL: http://keycloak:8080/realms/harbor/protocol/openid-connect/certs
      OIDC_AUDIENCE: harbor-api
      LOG_LEVEL: ${LOG_LEVEL:-INFO}
      MAX_UPLOAD_BYTES: ${MAX_UPLOAD_BYTES:-5242880}
      RATE_LIMIT_PER_MINUTE: ${RATE_LIMIT_PER_MINUTE:-300}
      RATE_LIMIT_HEAVY_PER_MINUTE: ${RATE_LIMIT_HEAVY_PER_MINUTE:-10}
      TZ: UTC
    ports:
      - "127.0.0.1:${API_PORT:-8110}:8110"
    depends_on:
      db:
        condition: service_healthy
      keycloak:
        condition: service_healthy
    networks:
      - harbor-net
networks:
  harbor-net: {}
volumes:
  pg_data:
```

| Block | What it does |
|-------|--------------|
| `name: harbor` | Project name. Compose labels every container, network and volume with `com.docker.compose.project=harbor`; the cleanup checks use that label |
| `db` image and `environment` | PostgreSQL 17 (major version pinned, N-04). The first four variables create the database, the owner role and (through `000_roles.sql`) the role `harbor_app`. `TZ` and `PGTZ` force UTC (D-18) |
| `db` volumes | `pg_data` keeps the data between `down` and `up`; `down -v` deletes it. `./db/init` is read once on an empty volume. `./db/fixtures` is only read by your `psql -f` commands |
| `db` healthcheck | `pg_isready` over TCP on 127.0.0.1. During first-start initialisation the server listens only on a socket, so the check turns healthy only after all init files ran |
| `keycloak` | `start-dev` is the development mode (no TLS, embedded H2 database inside the container, lost when the container is removed by `down`); `--import-realm` imports `realm-harbor.json` at start. `KC_HOSTNAME` makes the token issuer `http://localhost:<KEYCLOAK_PORT>/realms/harbor` no matter which address the caller used; `KC_HOSTNAME_BACKCHANNEL_DYNAMIC` lets the API call Keycloak as `keycloak:8080`; `KC_HEALTH_ENABLED` enables the readiness endpoint on port 9000 that the healthcheck reads |
| `api` environment | The fixed settings listed under `.env.example`. `OIDC_ISSUER` must equal the `iss` claim character for character; `OIDC_JWKS_URL` is where signing keys are fetched inside the network |
| `api` ports and `depends_on` | Published only on 127.0.0.1 so other computers cannot reach it. The API starts after `db` and `keycloak` are healthy |
| `networks`, `volumes` | One private network and one named volume, both removed by `down -v` |

#### `keycloak/realm-harbor.json`

```json
{
  "realm": "harbor",
  "displayName": "Harbor and Pine",
  "enabled": true,
  "sslRequired": "external",
  "registrationAllowed": false,
  "resetPasswordAllowed": false,
  "editUsernameAllowed": false,
  "loginWithEmailAllowed": true,
  "duplicateEmailsAllowed": false,
  "bruteForceProtected": true,
  "permanentLockout": false,
  "failureFactor": 5,
  "waitIncrementSeconds": 60,
  "maxFailureWaitSeconds": 900,
  "minimumQuickLoginWaitSeconds": 60,
  "maxDeltaTimeSeconds": 43200,
  "accessTokenLifespan": 300,
  "accessCodeLifespan": 60,
  "ssoSessionIdleTimeout": 1800,
  "ssoSessionMaxLifespan": 36000,
  "defaultSignatureAlgorithm": "RS256",
  "roles": {
    "realm": [
      { "name": "admin", "description": "Owner: products, warehouses, imports, audit, every report" },
      { "name": "warehouse", "description": "Receives, adjusts, transfers, picks and ships" },
      { "name": "sales", "description": "Customers and own orders" },
      { "name": "viewer", "description": "Read-only: products, stock, reports" }
    ]
  },
  "clientScopes": [
    {
      "name": "basic",
      "description": "Adds the sub and auth_time claims",
      "protocol": "openid-connect",
      "attributes": { "include.in.token.scope": "false", "display.on.consent.screen": "false" },
      "protocolMappers": [
        {
          "name": "sub",
          "protocol": "openid-connect",
          "protocolMapper": "oidc-sub-mapper",
          "consentRequired": false,
          "config": { "access.token.claim": "true", "introspection.token.claim": "true" }
        },
        {
          "name": "auth_time",
          "protocol": "openid-connect",
          "protocolMapper": "oidc-usersessionmodel-note-mapper",
          "consentRequired": false,
          "config": {
            "user.session.note": "AUTH_TIME",
            "claim.name": "auth_time",
            "jsonType.label": "long",
            "access.token.claim": "true",
            "id.token.claim": "true",
            "introspection.token.claim": "true"
          }
        }
      ]
    },
    {
      "name": "profile",
      "description": "Name and username claims",
      "protocol": "openid-connect",
      "attributes": { "include.in.token.scope": "true", "display.on.consent.screen": "true" },
      "protocolMappers": [
        {
          "name": "full name",
          "protocol": "openid-connect",
          "protocolMapper": "oidc-full-name-mapper",
          "consentRequired": false,
          "config": {
            "access.token.claim": "true",
            "id.token.claim": "true",
            "userinfo.token.claim": "true",
            "introspection.token.claim": "true"
          }
        },
        {
          "name": "username",
          "protocol": "openid-connect",
          "protocolMapper": "oidc-usermodel-attribute-mapper",
          "consentRequired": false,
          "config": {
            "user.attribute": "username",
            "claim.name": "preferred_username",
            "jsonType.label": "String",
            "access.token.claim": "true",
            "id.token.claim": "true",
            "userinfo.token.claim": "true",
            "introspection.token.claim": "true"
          }
        }
      ]
    },
    {
      "name": "email",
      "description": "Email claims",
      "protocol": "openid-connect",
      "attributes": { "include.in.token.scope": "true", "display.on.consent.screen": "true" },
      "protocolMappers": [
        {
          "name": "email",
          "protocol": "openid-connect",
          "protocolMapper": "oidc-usermodel-attribute-mapper",
          "consentRequired": false,
          "config": {
            "user.attribute": "email",
            "claim.name": "email",
            "jsonType.label": "String",
            "access.token.claim": "true",
            "id.token.claim": "true",
            "userinfo.token.claim": "true",
            "introspection.token.claim": "true"
          }
        }
      ]
    },
    {
      "name": "roles",
      "description": "Realm roles in realm_access.roles and the audience of client roles",
      "protocol": "openid-connect",
      "attributes": { "include.in.token.scope": "false", "display.on.consent.screen": "false" },
      "protocolMappers": [
        {
          "name": "realm roles",
          "protocol": "openid-connect",
          "protocolMapper": "oidc-usermodel-realm-role-mapper",
          "consentRequired": false,
          "config": {
            "claim.name": "realm_access.roles",
            "jsonType.label": "String",
            "multivalued": "true",
            "access.token.claim": "true",
            "introspection.token.claim": "true"
          }
        },
        {
          "name": "audience resolve",
          "protocol": "openid-connect",
          "protocolMapper": "oidc-audience-resolve-mapper",
          "consentRequired": false,
          "config": { "access.token.claim": "true", "introspection.token.claim": "true" }
        }
      ]
    },
    {
      "name": "harbor-api-audience",
      "description": "Adds harbor-api to the aud claim of access tokens",
      "protocol": "openid-connect",
      "attributes": { "include.in.token.scope": "false", "display.on.consent.screen": "false" },
      "protocolMappers": [
        {
          "name": "harbor-api-audience",
          "protocol": "openid-connect",
          "protocolMapper": "oidc-audience-mapper",
          "consentRequired": false,
          "config": {
            "included.client.audience": "harbor-api",
            "id.token.claim": "false",
            "access.token.claim": "true",
            "introspection.token.claim": "true"
          }
        }
      ]
    }
  ],
  "clients": [
    {
      "clientId": "harbor-api",
      "name": "Harbor API (resource server)",
      "description": "Only the audience of access tokens. The API validates tokens; it never logs in with this client.",
      "enabled": true,
      "protocol": "openid-connect",
      "publicClient": false,
      "standardFlowEnabled": false,
      "implicitFlowEnabled": false,
      "directAccessGrantsEnabled": false,
      "serviceAccountsEnabled": false,
      "fullScopeAllowed": false,
      "defaultClientScopes": [],
      "optionalClientScopes": []
    },
    {
      "clientId": "harbor-smoke",
      "name": "Tests and hb helper only (password grant)",
      "description": "Test-only. Never use the password grant in a real application.",
      "enabled": true,
      "protocol": "openid-connect",
      "publicClient": true,
      "standardFlowEnabled": false,
      "implicitFlowEnabled": false,
      "directAccessGrantsEnabled": true,
      "serviceAccountsEnabled": false,
      "fullScopeAllowed": true,
      "defaultClientScopes": ["basic", "profile", "email", "roles", "harbor-api-audience"],
      "optionalClientScopes": []
    },
    {
      "clientId": "harbor-short",
      "name": "AT-03 only: valid audience, token lifetime 5 seconds",
      "enabled": true,
      "protocol": "openid-connect",
      "publicClient": true,
      "standardFlowEnabled": false,
      "implicitFlowEnabled": false,
      "directAccessGrantsEnabled": true,
      "serviceAccountsEnabled": false,
      "fullScopeAllowed": true,
      "attributes": { "access.token.lifespan": "5" },
      "defaultClientScopes": ["basic", "profile", "email", "roles", "harbor-api-audience"],
      "optionalClientScopes": []
    },
    {
      "clientId": "harbor-noaud",
      "name": "AT-03 only: no harbor-api audience",
      "enabled": true,
      "protocol": "openid-connect",
      "publicClient": true,
      "standardFlowEnabled": false,
      "implicitFlowEnabled": false,
      "directAccessGrantsEnabled": true,
      "serviceAccountsEnabled": false,
      "fullScopeAllowed": true,
      "defaultClientScopes": ["basic", "profile", "email", "roles"],
      "optionalClientScopes": []
    }
  ],
  "users": [
    {
      "id": "a0000000-0000-4000-8000-000000000001",
      "username": "mara",
      "email": "mara@harbor-and-pine.test",
      "emailVerified": true,
      "firstName": "Mara",
      "lastName": "Owner",
      "enabled": true,
      "credentials": [{ "type": "password", "value": "mara_local_only", "temporary": false }],
      "realmRoles": ["admin"]
    },
    {
      "id": "a0000000-0000-4000-8000-000000000002",
      "username": "tomas",
      "email": "tomas@harbor-and-pine.test",
      "emailVerified": true,
      "firstName": "Tomas",
      "lastName": "Warehouse",
      "enabled": true,
      "credentials": [{ "type": "password", "value": "tomas_local_only", "temporary": false }],
      "realmRoles": ["warehouse"]
    },
    {
      "id": "a0000000-0000-4000-8000-000000000003",
      "username": "ines",
      "email": "ines@harbor-and-pine.test",
      "emailVerified": true,
      "firstName": "Ines",
      "lastName": "Sales",
      "enabled": true,
      "credentials": [{ "type": "password", "value": "ines_local_only", "temporary": false }],
      "realmRoles": ["sales"]
    },
    {
      "id": "a0000000-0000-4000-8000-000000000004",
      "username": "pavel",
      "email": "pavel@harbor-and-pine.test",
      "emailVerified": true,
      "firstName": "Pavel",
      "lastName": "Accountant",
      "enabled": true,
      "credentials": [{ "type": "password", "value": "pavel_local_only", "temporary": false }],
      "realmRoles": ["viewer"]
    },
    {
      "id": "a0000000-0000-4000-8000-000000000005",
      "username": "sofia",
      "email": "sofia@harbor-and-pine.test",
      "emailVerified": true,
      "firstName": "Sofia",
      "lastName": "Sales",
      "enabled": true,
      "credentials": [{ "type": "password", "value": "sofia_local_only", "temporary": false }],
      "realmRoles": ["sales"]
    }
  ]
}
```

| Block | Meaning | Change allowed |
|-------|---------|------------|
| `realm`, `enabled`, `sslRequired` | Realm `harbor`; plain HTTP is accepted only for localhost and private addresses | No |
| login and brute-force settings | No self-registration, no password reset by mail; five wrong passwords lock a user for 60 s. The tests never send a wrong password | No |
| `accessTokenLifespan: 300` | Access tokens live 300 seconds. Tests fetch a fresh token when theirs is older than 240 s | No |
| `defaultSignatureAlgorithm: RS256` | Asymmetric signatures; the API verifies with public keys and accepts only RS256 | No |
| `roles.realm` | The four roles of section 3. Keycloak also adds its own default roles to every user (`default-roles-harbor`, `offline_access`, `uma_authorization`); the API ignores any role that is not one of the four | No |
| client scope `basic` | Puts `sub` (user id) and `auth_time` into the token | No |
| client scopes `profile`, `email` | Put `preferred_username`, `name` and `email` into the token | No |
| client scope `roles` | Puts the realm roles into `realm_access.roles`; its "audience resolve" mapper may add `account` to `aud` | No |
| client scope `harbor-api-audience` | Adds `harbor-api` to `aud`; the API refuses a token without it | No |
| client `harbor-api` | Names the API as an audience. No flow is enabled, nobody logs in with it | No |
| client `harbor-smoke` | Public client with the password grant on, used by `hb` and the tests; token has the audience | No |
| clients `harbor-short`, `harbor-noaud` | Only for AT-03: a token that lives 5 seconds, and a validly signed token without the audience | No |
| `users` | Five users with fixed ids (so tests and fixtures can name them), fixed test passwords `<username>_local_only` and one role each | No |

### 6.4 Where each file lives

```
harbor-and-pine/
  .env.example  .gitignore  docker-compose.yml  openapi.yaml  README.md
  db/init/000_roles.sql  010_core.sql  020_stock.sql  030_orders.sql  040_audit.sql  050_imports.sql
  db/fixtures/reset.sql  fixture-core.sql  fixture-stock.sql  fixture-orders.sql  load-seed.sql
  keycloak/realm-harbor.json
  api/        (your API and its Dockerfile, layout in 6.5)
  tests/      (stacks A and B; stack C keeps its tests in api/tests)
  tools/      (your measurement and file-generating scripts, 11.3)
  samples/    products-clean.csv  products-errors.csv  products-formula.csv  (11.2)
  docs/       (as-built notes, performance notes, test-run.txt)
  diagrams/   (your own diagrams, section 15)
```

The SQL files of `db/init` are specified in section 7 (a new file in each of the weeks 1 to 4, except `040_audit.sql`, which comes in week 3 with `030_orders.sql`); the files of `db/fixtures` in section 11.2.

### 6.5 Stack setup (choose one)

Create the files of your stack exactly as shown, then run the check at the end of your stack block.

#### Stack A: Python

| Library | Version | Why |
|---------|---------|-----|
| Python (image) | `python:3.14.10-slim-trixie` | Runtime of the API container |
| fastapi | 0.165.0 | HTTP layer |
| uvicorn | 0.54.0 | Server |
| pydantic, pydantic-settings | 2.14.4, 2.16.3 | Request models and settings |
| SQLAlchemy | 2.1.9 | Connection pool and `text()` SQL (Core; no ORM mapping needed) |
| psycopg[binary] | 3.3.9 | PostgreSQL driver (URL scheme `postgresql+psycopg://`) |
| PyJWT[crypto] | 2.15.1 | Token validation (`PyJWKClient` fetches the keys) |
| python-multipart | 0.0.34 | Reads the CSV upload |
| pytest, httpx | 9.2.0, 0.29.0 | Tests (black box over HTTP) |

`api/requirements.txt`:

```
fastapi==0.165.0
uvicorn==0.54.0
pydantic==2.14.4
pydantic-settings==2.16.3
SQLAlchemy==2.1.9
psycopg[binary]==3.3.9
PyJWT[crypto]==2.15.1
python-multipart==0.0.34
```

`tests/requirements-test.txt`:

```
pytest==9.2.0
httpx==0.29.0
PyJWT[crypto]==2.15.1
```

`api/Dockerfile`:

```dockerfile
# syntax=docker/dockerfile:1
FROM python:3.14.10-slim-trixie AS builder
ENV PIP_DISABLE_PIP_VERSION_CHECK=1 \
    PIP_NO_CACHE_DIR=1
RUN python -m venv /opt/venv
COPY requirements.txt /tmp/requirements.txt
RUN /opt/venv/bin/pip install --only-binary=:all: -r /tmp/requirements.txt

FROM python:3.14.10-slim-trixie AS runtime
ENV PYTHONDONTWRITEBYTECODE=1 \
    PYTHONUNBUFFERED=1 \
    PATH="/opt/venv/bin:$PATH"
RUN groupadd --system --gid 10001 app \
 && useradd --uid 10001 --gid app --no-create-home --home-dir /nonexistent --shell /usr/sbin/nologin app
COPY --from=builder /opt/venv /opt/venv
WORKDIR /srv
COPY app ./app
USER 10001:10001
EXPOSE 8110
HEALTHCHECK --interval=10s --timeout=3s --start-period=10s --retries=5 \
    CMD ["python", "-c", "import urllib.request; urllib.request.urlopen('http://127.0.0.1:8110/health', timeout=2)"]
CMD ["uvicorn", "app.main:app", "--host", "0.0.0.0", "--port", "8110", "--no-server-header"]
```

`api/.dockerignore`:

```
.venv
**/__pycache__
**/*.pyc
.env
Dockerfile
.dockerignore
```

Folder layout:

```
api/
  Dockerfile  .dockerignore  requirements.txt
  app/
    __init__.py   main.py       app object; docs_url, redoc_url and openapi_url set to None (AT-36)
    config.py     reads the variables of 6.3
    db.py         engine (pool_size = DB_POOL_SIZE, max_overflow 0, pool_timeout 30), transaction helper with the retry rules of 8.1
    auth.py       token validation, Principal (user id, username, email, roles)
    policy.py     the Roles column of section 8 as one table
    problems.py   problem types, exception handlers (also for 404, 405, validation errors)
    schemas.py    request and response models, every request model with extra="forbid"
    routers/      one module per resource group of section 8
    services/     one module per use case
    csvio.py      import parser, export writer, formula neutralising
tests/
  requirements-test.txt  conftest.py  test_*.py
```

Setup on your computer (for the tests and editor completion). Run from `harbor-and-pine`:
- Windows (PowerShell): `python -m venv .venv`, then `.\.venv\Scripts\Activate.ps1`, then `pip install -r api/requirements.txt -r tests/requirements-test.txt`. If PowerShell refuses the activation script ("running scripts is disabled"), run `Set-ExecutionPolicy -Scope Process -ExecutionPolicy RemoteSigned` once in that window and repeat.
- macOS and Linux: `python3 -m venv .venv`, then `source .venv/bin/activate`, then `pip install -r api/requirements.txt -r tests/requirements-test.txt`.
- You see `Successfully installed` followed by the package names. Check: `pytest --version` prints `pytest 9.2.0`.
- Run the tests: `pytest -q tests` (from `harbor-and-pine`, with the stack running).

#### Stack B: C# and .NET

| Package or image | Version | Why |
|------------------|---------|-----|
| .NET SDK / `mcr.microsoft.com/dotnet/sdk:11.0.100-alpine3.24` | 11.0.100 | Build |
| `mcr.microsoft.com/dotnet/aspnet:11.0.0-alpine3.24` | 11.0.0 | Runtime of the API container |
| Microsoft.AspNetCore.Authentication.JwtBearer | 11.0.0 | Token validation |
| Microsoft.EntityFrameworkCore, Npgsql.EntityFrameworkCore.PostgreSQL | 11.0.0 | Data access (raw SQL for locks; no migrations, no model-first) |
| CsvHelper | 34.1.0 | CSV import and export |
| xunit template | the versions `dotnet new xunit` writes; do not change them | Tests |

Scaffold, from `harbor-and-pine`:

1. `dotnet new globaljson --sdk-version 11.0.100 --roll-forward latestFeature` creates `global.json`.
2. `dotnet new web -n Harbor.Api -o api -f net11.0` creates `api/Harbor.Api.csproj`, `api/Program.cs` and `api/appsettings.json`.
3. Add the packages (each prints `info : Adding PackageReference`):
   - `dotnet add api/Harbor.Api.csproj package Microsoft.AspNetCore.Authentication.JwtBearer --version 11.0.0`
   - `dotnet add api/Harbor.Api.csproj package Microsoft.EntityFrameworkCore --version 11.0.0`
   - `dotnet add api/Harbor.Api.csproj package Npgsql.EntityFrameworkCore.PostgreSQL --version 11.0.0`
   - `dotnet add api/Harbor.Api.csproj package CsvHelper --version 34.1.0`
4. `dotnet new xunit -n Harbor.Tests -o tests -f net11.0` creates the test project.

`api/Harbor.Api.csproj` must read:

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">

  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <InvariantGlobalization>true</InvariantGlobalization>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="CsvHelper" Version="34.1.0" />
    <PackageReference Include="Microsoft.AspNetCore.Authentication.JwtBearer" Version="11.0.0" />
    <PackageReference Include="Microsoft.EntityFrameworkCore" Version="11.0.0" />
    <PackageReference Include="Npgsql.EntityFrameworkCore.PostgreSQL" Version="11.0.0" />
  </ItemGroup>

</Project>
```

`api/Dockerfile`:

```dockerfile
# syntax=docker/dockerfile:1
FROM mcr.microsoft.com/dotnet/sdk:11.0.100-alpine3.24 AS build
WORKDIR /src
COPY Harbor.Api.csproj ./
RUN dotnet restore Harbor.Api.csproj
COPY . .
RUN dotnet publish Harbor.Api.csproj -c Release --no-restore -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:11.0.0-alpine3.24 AS runtime
WORKDIR /app
COPY --from=build /app/publish ./
ENV Urls=http://0.0.0.0:8110 \
    DOTNET_EnableDiagnostics=0
EXPOSE 8110
HEALTHCHECK --interval=10s --timeout=3s --start-period=10s --retries=5 \
    CMD wget -q -O /dev/null http://127.0.0.1:8110/health || exit 1
USER $APP_UID
ENTRYPOINT ["dotnet", "Harbor.Api.dll"]
```

`api/.dockerignore`:

```
bin/
obj/
.git
.env
Dockerfile
.dockerignore
```

Folder layout:

```
global.json
api/
  Harbor.Api.csproj  Program.cs  appsettings.json  Dockerfile  .dockerignore
  Config/      reads the variables of 6.3 (environment variables only)
  Auth/        token validation parameters (RS256 only), Principal, role mapping from realm_access.roles
  Policy/      the Roles column of section 8 as one table
  Problems/    problem types and the exception handler (also for 404, 405, binding errors)
  Endpoints/   one static class per resource group of section 8
  Services/    one class per use case
  Data/        NpgsqlDataSource or DbContext, transaction helper with the retry rules of 8.1
  Csv/         import parser, export writer, formula neutralising
tests/
  Harbor.Tests.csproj  *Tests.cs
```

Notes: set `JsonUnmappedMemberHandling.Disallow` on the JSON options (unknown members are errors, 8.1); set `AddServerHeader = false` on Kestrel; set `Maximum Pool Size` in the connection string from `DB_POOL_SIZE`; keep `JwtBearerOptions.MapInboundClaims = false` so claim names stay as in the token.
Check: `dotnet build api/Harbor.Api.csproj` ends with `Build succeeded.` Run the tests: `dotnet test tests` (from `harbor-and-pine`, with the stack running).

#### Stack C: Go

| Module or image | Version | Why |
|-----------------|---------|-----|
| Go / `golang:1.27.4-alpine3.24` | 1.27.4 | Build |
| `gcr.io/distroless/static-debian13:nonroot` | tag as written | Runtime of the API container (no shell) |
| `github.com/jackc/pgx/v5` | v5.13.0 | PostgreSQL driver and pool (`pgxpool`) |
| `github.com/golang-jwt/jwt/v5` | v5.3.1 | Token validation |
| Go standard library | 1.27.4 | `net/http` router (method patterns such as `GET /api/v1/products/{id}`), `encoding/csv`, `encoding/json`, `testing` |

Scaffold, from `harbor-and-pine`:

1. `cd api`
2. `go mod init harbor.example/api` (you see `go: creating new go.mod: module harbor.example/api`).
3. `go get github.com/jackc/pgx/v5@v5.13.0` and `go get github.com/golang-jwt/jwt/v5@v5.3.1`.
4. After your first code compiles, run `go mod tidy`. `go.mod` then contains `go 1.27.4` and these direct requirements (indirect ones are added by Go): `github.com/golang-jwt/jwt/v5 v5.3.1` and `github.com/jackc/pgx/v5 v5.13.0`.

`api/Dockerfile`:

```dockerfile
# syntax=docker/dockerfile:1
FROM golang:1.27.4-alpine3.24 AS build
WORKDIR /src
COPY go.mod go.sum ./
RUN go mod download
COPY . .
RUN CGO_ENABLED=0 GOOS=linux go build -trimpath -ldflags="-s -w" -o /out/api ./cmd/api

FROM gcr.io/distroless/static-debian13:nonroot
COPY --from=build /out/api /app/api
USER nonroot:nonroot
EXPOSE 8110
ENV LISTEN_ADDR=0.0.0.0:8110
HEALTHCHECK --interval=10s --timeout=3s --start-period=10s --retries=5 CMD ["/app/api", "-healthcheck"]
ENTRYPOINT ["/app/api"]
```

The binary must support the flag `-healthcheck`: it sends `GET http://127.0.0.1:8110/health` and exits 0 on status 200, otherwise 1 (the image has no shell and no curl). It listens on the address in `LISTEN_ADDR`.

`api/.dockerignore`:

```
.git
.env
tests
Dockerfile
.dockerignore
```

Folder layout:

```
api/
  go.mod  go.sum  Dockerfile  .dockerignore
  cmd/api/main.go        reads config, builds the server, handles the -healthcheck flag and graceful shutdown
  internal/config/       reads the variables of 6.3
  internal/auth/         token validation (jwt.WithValidMethods RS256, issuer, audience, 5 s leeway), key cache, Principal
  internal/policy/       the Roles column of section 8 as one table
  internal/problems/     problem types and writers (also for 404 and 405 responses)
  internal/httpapi/      handlers and middleware (request id, limits, headers, rate limit)
  internal/service/      one file per use case
  internal/store/        pgxpool (MaxConns = DB_POOL_SIZE), transaction helper with the retry rules of 8.1
  internal/csvio/        import parser, export writer, formula neutralising
  tests/                 *_test.go, black box over HTTP
```

Notes: decode JSON with `DisallowUnknownFields`; wrap request bodies with `http.MaxBytesReader`; register the routes so that a known path with another method answers 405 with an `Allow` header.
Check: `go build ./...` (inside `api`) prints nothing. Run the tests: `go test ./tests/...` (inside `api`, with the stack running).

### 6.6 The `hb` helper (calling the API by hand)

`hb <user> <METHOD> <path> [json-body] [if-match]` fetches a fresh token for the user and prints the status line, the response headers and the body. `hbtoken <user>` prints only the token. Paste the block into your terminal; it lasts until you close the window. If you changed a port in `.env`, change `8110` and `8180` in the block.

Windows (PowerShell 5.1 or 7):

```powershell
function hbtoken($user) {
  $r = curl.exe -s -X POST "http://localhost:8180/realms/harbor/protocol/openid-connect/token" -d "grant_type=password" -d "client_id=harbor-smoke" -d "username=$user" -d "password=${user}_local_only"
  ($r | ConvertFrom-Json).access_token
}
function hb($user, $method, $path, $body, $ifmatch) {
  $tmp = Join-Path $PWD.Path 'hb-headers.tmp'
  $lines = @("Authorization: Bearer $(hbtoken $user)")
  if ($ifmatch) { $lines += "If-Match: $ifmatch" }
  if ($body) { $lines += "Content-Type: application/json" }
  [IO.File]::WriteAllLines($tmp, $lines)
  if ($body) { $body | curl.exe -s -i -X $method -H "@$tmp" --data-binary "@-" "http://localhost:8110$path" }
  else { curl.exe -s -i -X $method -H "@$tmp" "http://localhost:8110$path" }
  Remove-Item $tmp
}
```

macOS and Linux (bash or zsh):

```bash
hbtoken() {
  curl -s -X POST http://localhost:8180/realms/harbor/protocol/openid-connect/token \
    -d grant_type=password -d client_id=harbor-smoke -d "username=$1" -d "password=${1}_local_only" \
    | sed -E 's/.*"access_token":"([^"]+)".*/\1/'
}
hb() {
  local user="$1" method="$2" path="$3" body="${4:-}" ifmatch="${5:-}" tok
  tok="$(hbtoken "$user")"
  local args=(-s -i -X "$method" -H "Authorization: Bearer $tok")
  [ -n "$ifmatch" ] && args+=(-H "If-Match: $ifmatch")
  if [ -n "$body" ]; then
    printf '%s' "$body" | curl "${args[@]}" -H "Content-Type: application/json" --data-binary @- "http://localhost:8110$path"
  else
    curl "${args[@]}" "http://localhost:8110$path"
  fi
}
```

Examples (the same in both shells; JSON in single quotes; only ASCII characters in the body when you use PowerShell 5.1):

```
hb mara GET /api/v1/products
hb mara POST /api/v1/products '{"sku":"demo-tent","name":"Demo Tent","unit":"each","unit_cost_cents":5000,"unit_price_cents":9900}'
hb mara PATCH /api/v1/products/1 '{"name":"Trail Tent 2P"}' '"1"'
```

The first line of the output is the status line, for example `HTTP/1.1 200 OK`. CSV upload does not use `hb`; get a token and call curl directly:
- Windows: `$t = hbtoken mara; curl.exe -s -i -H "Authorization: Bearer $t" -F "file=@samples/products-clean.csv;type=text/csv" http://localhost:8110/api/v1/imports/products`
- macOS and Linux: `t=$(hbtoken mara); curl -s -i -H "Authorization: Bearer $t" -F "file=@samples/products-clean.csv;type=text/csv" http://localhost:8110/api/v1/imports/products`

### 6.7 Confirm the environment works (before you write any API code)

Run from `harbor-and-pine`, after 6.2 and 6.3 (you only need `docker-compose.yml`, `.env`, `db/init/000_roles.sql` and `keycloak/realm-harbor.json` for this check).

1. Start the two infrastructure containers: `docker compose up -d --wait db keycloak`. The first run downloads the images (a few minutes). You see lines ending `Container harbor-db-1  Healthy` and `Container harbor-keycloak-1  Healthy` and the command returns. Typical failure: `port is already allocated` for 8180; see section 5, ports.
2. Check the database roles: `docker compose exec -T db psql -U harbor_owner -d harbor -At -c "SELECT rolname FROM pg_roles WHERE rolname LIKE 'harbor%' ORDER BY 1"`. You see two lines: `harbor_app` and `harbor_owner`. If `harbor_app` is missing, the volume existed before `000_roles.sql` did: run `docker compose down -v` and repeat step 1.
3. Check Keycloak and the realm.
   - Windows: `curl.exe -s http://localhost:8180/realms/harbor/.well-known/openid-configuration | Select-String -Pattern '"issuer":"[^"]*"' -AllMatches | ForEach-Object { $_.Matches.Value }`
   - macOS and Linux: `curl -s http://localhost:8180/realms/harbor/.well-known/openid-configuration | grep -o '"issuer":"[^"]*"'`
   - You see `"issuer":"http://localhost:8180/realms/harbor"`. A 404 page means the realm file was not imported: check the mount path and `docker compose logs keycloak`.
4. Paste the `hb` helper of 6.6, then run `hbtoken mara`. You see one long line starting `eyJ`.
5. Read the claims of that token.
   - Windows: `$p = (hbtoken mara).Split('.')[1].Replace('-','+').Replace('_','/'); while ($p.Length % 4) { $p += '=' }; [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($p))`
   - macOS and Linux: `p=$(hbtoken mara | cut -d. -f2 | tr '_-' '/+'); while [ $((${#p} % 4)) -ne 0 ]; do p="$p="; done; echo "$p" | base64 -d` (on macOS before 13 use `base64 -D`)
   - You see JSON that contains `"iss":"http://localhost:8180/realms/harbor"`, `"sub":"a0000000-0000-4000-8000-000000000001"`, `"preferred_username":"mara"`, `"aud"` containing `harbor-api` (it may also contain `account`), and `"realm_access":{"roles":[...]}` containing `admin` (the list also holds Keycloak's default roles).
6. Stop the containers but keep the data: `docker compose down`. You see the two containers removed.

Environment variables of the API and their values are in 6.3. The full API container comes up in week 1 (section 10).

### 6.8 Daily commands and cleanup

Run from `harbor-and-pine`.

| Purpose | Command | You see |
|---------|---------|---------|
| Build and start everything, wait until healthy | `docker compose up -d --build --wait` | Three lines ending `Healthy` (or `Started`) and the prompt returns |
| See container state | `docker compose ps` | `db`, `keycloak`, `api` with `healthy` |
| Read API logs | `docker compose logs -f api` | One JSON object per request (8.1); stop with Ctrl+C |
| Open a SQL prompt as owner | `docker compose exec db psql -U harbor_owner -d harbor` | Prompt `harbor=#`; leave with `\q` |
| Run one SQL statement | `docker compose exec -T db psql -U harbor_owner -d harbor -c "SELECT count(*) FROM product"` | A one-column table |
| Run a SQL file from `db/fixtures` | `docker compose exec -T db psql -v ON_ERROR_STOP=1 -U harbor_owner -d harbor -f /fixtures/fixture-core.sql` | `INSERT 0 n` lines and no `ERROR` |
| Rebuild the database after you changed a `db/init` file | `docker compose down -v` then `docker compose up -d --build --wait` | Empty database again; init files run again |
| Stop, keep the data | `docker compose down` | Containers and network removed, volume kept |
| **Full cleanup: remove containers, network, volume and the image built for the API** | `docker compose down -v --remove-orphans --rmi local` | Lines ending `Removed` |
| Remove the downloaded base images too (optional) | `docker image rm postgres:17-alpine quay.io/keycloak/keycloak:26.8.2` | `Untagged:` lines |

Cleanup proof (AT-09). After the full cleanup run the three commands below (identical in all shells). Each must print only its header line:

```
docker ps -a --filter "label=com.docker.compose.project=harbor"
docker volume ls --filter "label=com.docker.compose.project=harbor"
docker network ls --filter "label=com.docker.compose.project=harbor"
```

Headers are `CONTAINER ID   IMAGE   COMMAND ...`, `DRIVER   VOLUME NAME` and `NETWORK ID   NAME   DRIVER   SCOPE`.

## 7. Data model

**Diagram 3: data model.** Open [diagrams/03-data-model.drawio](diagrams/03-data-model.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it:
- Each box is one table; the lines inside list the keys and the main columns (PK primary key, FK foreign key, UQ unique). The full column lists are in the tables below.
- A line labelled `1:N <verb>` starts at the parent table and ends at the child table with a crow's foot. Blue boxes are master and order data, green boxes are stock data, yellow boxes are audit and import data, the red box is the transition table, grey is the user mirror.
- The dashed line `guards status` is not a foreign key: a trigger reads `order_transition` before every status change of `sales_order`.
- Every `created_by` and `actor_id` column points to `app_user.id`; those lines are listed in the boxes and not drawn.

### 7.1 Conventions

- Table and column names are `snake_case`. Ids are `bigint GENERATED ALWAYS AS IDENTITY` unless stated. Every point in time is `timestamptz`. Money is `bigint` cents.
- Constraint names: `pk_<table>`, `uq_<table>_<what>`, `ck_<table>_<what>`, `fk_<table>_<column>`, indexes `ix_<table>_<what>`. The names in the tables below are the ones the tests and the error mapping refer to.
- Text columns: the API trims leading and trailing whitespace before storing; the database `CHECK`s on length count characters.
- SQL files run in name order on an empty volume as the owner role `harbor_owner` (D-06); the business logic stays in your service layer (D-04). Each file creates its tables, constraints, indexes, grants and reference data. The role `harbor_app` (created by `000_roles.sql`) gets exactly the grants listed; nothing else.
- `harbor_app` has no `CREATE` right on schema `public` (PostgreSQL 15 and later withhold it by default; AT-11 proves it).

### 7.2 `db/init/010_core.sql` (week 1): `warehouse`, `product`, `customer`, `app_user`

**`warehouse`**

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| `id` | bigint | no | identity | `pk_warehouse` |
| `code` | text | no | | `uq_warehouse_code`; `ck_warehouse_code`: matches `^[A-Z0-9-]{2,12}$` |
| `name` | text | no | | `ck_warehouse_name`: length 1 to 100 |
| `created_at` | timestamptz | no | `now()` | |

Reference data, inserted in this order so the ids are 1 and 2: `('MAIN','Main warehouse')`, `('OVERFLOW','Overflow warehouse')`. Grants to `harbor_app`: SELECT, INSERT.

**`product`**

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| `id` | bigint | no | identity | `pk_product` |
| `sku` | text | no | | `uq_product_sku`; `ck_product_sku`: matches `^[A-Z0-9._-]{1,32}$` (so only upper case is storable; the API upper-cases input) |
| `name` | text | no | | `ck_product_name`: length 1 to 200 |
| `unit` | text | no | | `ck_product_unit`: one of `each`, `pack`, `box`, `kg`, `m` |
| `unit_cost_cents` | bigint | no | | `ck_product_cost`: 0 to 99,999,999 |
| `unit_price_cents` | bigint | no | | `ck_product_price`: 0 to 99,999,999 |
| `reorder_level` | integer | no | 0 | `ck_product_reorder`: 0 to 1,000,000 |
| `active` | boolean | no | true | |
| `version` | integer | no | 1 | `ck_product_version`: 1 or more; the API adds 1 on every successful change |
| `created_at`, `updated_at` | timestamptz | no | `now()` | The API sets `updated_at` on every change |

Grants: SELECT, INSERT, UPDATE.

**`customer`**

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| `id` | bigint | no | identity | `pk_customer` |
| `name` | text | no | | `ck_customer_name`: length 1 to 120 |
| `email` | text | no | | `uq_customer_email`; `ck_customer_email`: equals `lower(email)` and length at most 254 |
| `phone` | text | yes | | `ck_customer_phone`: matches `^\+?[0-9 ()-]{5,30}$` |
| `address_line1` | text | no | | length 1 to 120 |
| `address_line2` | text | yes | | length 1 to 120 |
| `postal_code` | text | no | | length 1 to 20 |
| `city` | text | no | | length 1 to 80 |
| `country` | char(2) | no | | `ck_customer_country`: matches `^[A-Z]{2}$` |
| `created_at`, `updated_at` | timestamptz | no | `now()` | |

Grants: SELECT, INSERT, UPDATE. No `version` column: customer edits are last-write-wins (R-21 covers products and orders only).

**`app_user`** (mirror of the Keycloak user; no password)

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| `id` | uuid | no | | `pk_app_user`; equals the token claim `sub` |
| `username` | text | no | | length 1 to 100 (claim `preferred_username`) |
| `email` | text | no | | length 1 to 254 (claim `email`) |
| `display_name` | text | no | | length 1 to 200 (claim `name`, or the username when the claim is absent) |
| `first_seen_at`, `last_seen_at` | timestamptz | no | `now()` | |

Grants: SELECT, INSERT, UPDATE. The API upserts the caller on every authenticated request whose method is not GET (`INSERT ... ON CONFLICT (id) DO UPDATE SET username, email, display_name, last_seen_at = now()`), before any write, so the foreign keys `created_by` and `actor_id` always find the row.

Indexes of this file:

| Index | Definition | Query it serves |
|-------|------------|-----------------|
| `uq_product_sku` | unique on `sku` | Duplicate check on create; lookup by SKU during import; ordering by SKU |
| `ix_product_sku_active` | on `sku` where `active` | `GET /api/v1/products` with the default `active=true`, sorted by `sku`, with `LIMIT/OFFSET` |
| `uq_customer_email` | unique on `email` | Duplicate check on create and edit |
| `uq_warehouse_code` | unique on `code` | Duplicate check on create |

### 7.3 `db/init/020_stock.sql` (week 2): `stock_level`, `stock_movement`

**`stock_level`** (derived: always equals the ledger sums, D-01)

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| `product_id` | bigint | no | | FK to `product(id)` ON DELETE RESTRICT |
| `warehouse_id` | bigint | no | | FK to `warehouse(id)` ON DELETE RESTRICT |
| `on_hand` | integer | no | 0 | `ck_stock_level_on_hand`: 0 to 1,000,000,000 |
| `reserved` | integer | no | 0 | `ck_stock_level_reserved`: 0 or more |
| `updated_at` | timestamptz | no | `now()` | |

Primary key `pk_stock_level` on (`product_id`, `warehouse_id`). `ck_stock_level_reserved_le_on_hand`: `reserved <= on_hand`. A row is created by the first receipt or positive adjustment (`INSERT ... ON CONFLICT DO NOTHING`, then lock); a missing row counts as 0 on-hand everywhere. Grants: SELECT, INSERT, UPDATE.

**`stock_movement`** (append-only ledger)

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| `id` | bigint | no | identity | `pk_stock_movement` |
| `product_id` | bigint | no | | FK to `product(id)` ON DELETE RESTRICT |
| `warehouse_id` | bigint | no | | FK to `warehouse(id)` ON DELETE RESTRICT |
| `movement_type` | text | no | | `ck_movement_type`: one of the seven types below |
| `on_hand_delta` | integer | no | | change of on-hand; shape per type below |
| `reserved_delta` | integer | no | | change of reserved; shape per type below |
| `order_id` | bigint | yes | | FK to `sales_order(id)` ON DELETE RESTRICT; the FK is added by `030_orders.sql` with `ALTER TABLE ... ADD CONSTRAINT fk_stock_movement_order_id` |
| `transfer_id` | uuid | yes | | Generated by the API, shared by the two movements of one transfer |
| `reason` | text | yes | | length 3 to 200 when present |
| `reference` | text | yes | | length 1 to 60 when present (supplier delivery note, receipts only) |
| `created_by` | uuid | no | | FK to `app_user(id)` ON DELETE RESTRICT |
| `created_at` | timestamptz | no | `now()` | |

Shape per type (`ck_movement_shape`, one CHECK that covers all rows):

| `movement_type` | `on_hand_delta` | `reserved_delta` | `order_id` | `transfer_id` | `reason` |
|-----------------|-----------------|------------------|------------|---------------|----------|
| `receipt` | more than 0 | 0 | null | null | null |
| `adjustment` | not 0 | 0 | null | null | not null |
| `transfer_out` | less than 0 | 0 | null | not null | null |
| `transfer_in` | more than 0 | 0 | null | not null | null |
| `reserve` | 0 | more than 0 | not null | null | null |
| `release` | 0 | less than 0 | not null | null | null (the cancel reason lives in `order_event`) |
| `issue` | less than 0 | equal to `on_hand_delta` | not null | null | null |

Other rules: partial unique index `uq_stock_movement_transfer_type` on (`transfer_id`, `movement_type`) where `transfer_id` is not null (at most one out and one in per transfer); partial unique index `uq_stock_movement_transfer_warehouse` on (`transfer_id`, `warehouse_id`) where `transfer_id` is not null (a transfer cannot use the same warehouse twice, which makes "same warehouse" impossible in the database). `reference` is allowed only on `receipt` rows (`ck_movement_reference`). Grants: SELECT and INSERT only; no UPDATE, DELETE or TRUNCATE (R-03, AT-11).

Indexes:

| Index | Definition | Query it serves |
|-------|------------|-----------------|
| `ix_stock_level_warehouse` | on `stock_level` (`warehouse_id`, `product_id`) | `GET /api/v1/stock?warehouse_id=...` and the per-warehouse valuation |
| `ix_stock_movement_product_wh` | on (`product_id`, `warehouse_id`, `created_at` DESC, `id` DESC) | `GET /api/v1/stock-movements?product_id=...&warehouse_id=...` and the drift check per product |
| `ix_stock_movement_created` | on (`created_at` DESC, `id` DESC) | `GET /api/v1/stock-movements` unfiltered or with `from` and `to`, newest first |
| `ix_stock_movement_order` | on (`order_id`) where `order_id` is not null | Movements of one order (ship, cancel, tests) |
| `ix_stock_movement_transfer` | on (`transfer_id`) where `transfer_id` is not null | `GET /api/v1/transfers/{transfer_id}` |

### 7.4 `db/init/030_orders.sql` (week 3): `order_transition`, `sales_order`, `order_line`, `order_event`

**`order_transition`** (reference data read by the guard trigger)

| Column | Type | Null | Rule |
|--------|------|------|------|
| `from_status` | text | no | `ck_order_transition_from`: one of the five statuses |
| `to_status` | text | no | `ck_order_transition_to`: one of the five statuses |

Primary key `pk_order_transition` on both columns. Exactly these six rows: (`draft`,`confirmed`), (`draft`,`cancelled`), (`confirmed`,`picked`), (`confirmed`,`cancelled`), (`picked`,`shipped`), (`picked`,`cancelled`). Grants: SELECT.

**`sales_order`**

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| `id` | bigint | no | identity | `pk_sales_order` |
| `customer_id` | bigint | no | | FK to `customer(id)` ON DELETE RESTRICT |
| `warehouse_id` | bigint | no | | FK to `warehouse(id)` ON DELETE RESTRICT (the fulfilment warehouse, D-08) |
| `status` | text | no | `'draft'` | `ck_sales_order_status`: `draft`, `confirmed`, `picked`, `shipped`, `cancelled` |
| `total_cents` | bigint | yes | | `ck_sales_order_total`: 0 or more; set at confirmation |
| `version` | integer | no | 1 | 1 or more; +1 on every successful change including every status change |
| `created_by` | uuid | no | | FK to `app_user(id)` ON DELETE RESTRICT |
| `created_at`, `updated_at` | timestamptz | no | `now()` | |
| `confirmed_at`, `picked_at`, `shipped_at`, `cancelled_at` | timestamptz | yes | | Set by the transition that reaches the state (`now()`) |

`ck_sales_order_status_columns` forces the columns to match the status:

| status | `total_cents` | `confirmed_at` | `picked_at` | `shipped_at` | `cancelled_at` |
|--------|---------------|----------------|-------------|--------------|----------------|
| `draft` | null | null | null | null | null |
| `confirmed` | not null | not null | null | null | null |
| `picked` | not null | not null | not null | null | null |
| `shipped` | not null | not null | not null | not null | null |
| `cancelled` | null if `confirmed_at` is null, otherwise not null | null if cancelled from draft | null unless cancelled from picked (then `confirmed_at` is also set) | null | not null |

Grants: SELECT, INSERT, UPDATE.

**`order_line`**

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| `order_id` | bigint | no | | FK to `sales_order(id)` ON DELETE CASCADE (a line has no meaning without its order) |
| `product_id` | bigint | no | | FK to `product(id)` ON DELETE RESTRICT |
| `quantity` | integer | no | | `ck_order_line_quantity`: 1 to 1,000,000 |
| `unit_price_cents` | bigint | yes | | 0 to 99,999,999; null while the order is a draft; copied from the product at confirmation (R-10) |

Primary key `pk_order_line` on (`order_id`, `product_id`): one line per product and order. Grants: SELECT, INSERT, UPDATE, DELETE (replacing the lines of a draft deletes and re-inserts them).

**`order_event`** (history of one order)

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| `id` | bigint | no | identity | `pk_order_event` |
| `order_id` | bigint | no | | FK to `sales_order(id)` ON DELETE RESTRICT |
| `from_status` | text | yes | | null only for the creation event |
| `to_status` | text | no | | one of the five statuses; `ck_order_event_creation`: `from_status` is null exactly when `to_status` is `draft` |
| `actor_id` | uuid | no | | FK to `app_user(id)` ON DELETE RESTRICT |
| `reason` | text | yes | | length 3 to 200 when present (cancel reason) |
| `occurred_at` | timestamptz | no | `now()` | |

Grants: SELECT, INSERT.

**Triggers of this file** (D-03; both created `BEFORE`, `FOR EACH ROW`, raising SQLSTATE `P0001`; the API maps `P0001` to 409 `invalid-transition` as a safety net)

| Trigger | On | Behaviour |
|---------|----|-----------|
| `trg_order_status_guard` | UPDATE of `sales_order` | (1) If `OLD.status` is `shipped` or `cancelled`: raise `order is final`. (2) If `NEW.status` differs from `OLD.status` and no row (`OLD.status`, `NEW.status`) exists in `order_transition`: raise `illegal order transition`. (3) If `OLD.status` is not `draft` and `NEW.customer_id` or `NEW.warehouse_id` differs from the old value: raise `order is not editable` |
| `trg_order_line_guard` | INSERT, UPDATE, DELETE of `order_line` | If the parent `sales_order` row has a status other than `draft`: raise `order is not editable`. The confirm step therefore sets the line prices BEFORE it changes the order status |

The trigger runs with the caller's rights, so `harbor_app` needs the SELECT on `order_transition` and on `sales_order` that it already has.

Indexes:

| Index | Definition | Query it serves |
|-------|------------|-----------------|
| `ix_sales_order_status` | on `sales_order` (`status`, `id` DESC) | `GET /api/v1/orders?status=...` |
| `ix_sales_order_customer` | on (`customer_id`, `id` DESC) | `GET /api/v1/orders?customer_id=...` |
| `ix_sales_order_created_by` | on (`created_by`, `id` DESC) | The order list of a sales user (own orders only) |
| `ix_sales_order_shipped_at` | on (`shipped_at`) where `status = 'shipped'` | `GET /api/v1/reports/sales` (date range over shipped orders) |
| `ix_order_event_order` | on `order_event` (`order_id`, `id`) | `GET /api/v1/orders/{id}/events` |

The primary key of `order_line` serves "all lines of one order"; the unfiltered order list is served by `pk_sales_order` read backwards.

### 7.5 `db/init/040_audit.sql` (week 3): `audit_entry`

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| `id` | bigint | no | identity | `pk_audit_entry` |
| `occurred_at` | timestamptz | no | `now()` | |
| `actor_id` | uuid | no | | FK to `app_user(id)` ON DELETE RESTRICT |
| `action` | text | no | | `ck_audit_action`: `product.price_changed`, `order.confirmed`, `order.picked`, `order.shipped`, `order.cancelled`, `import.completed` |
| `entity_type` | text | no | | `ck_audit_entity_type`: `product`, `order`, `import_job` |
| `entity_id` | text | no | | length 1 to 40; the id of the product, order or import job as text (no foreign key: one column serves three tables) |
| `old_value`, `new_value` | jsonb | yes | | Content per action: section 8.7 |

Grants: SELECT, INSERT. Indexes: `ix_audit_entity` on (`entity_type`, `entity_id`, `id` DESC) serves `GET /api/v1/audit?entity_type=...&entity_id=...`; `ix_audit_occurred` on (`occurred_at` DESC, `id` DESC) serves the unfiltered list and the `from`/`to` filter.

### 7.6 `db/init/050_imports.sql` (week 4): `import_job`, `import_row_result`

**`import_job`**

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| `id` | bigint | no | identity | `pk_import_job` |
| `filename` | text | no | | length 1 to 255 (the base name of the uploaded file; path parts removed) |
| `file_sha256` | char(64) | no | | `ck_import_job_sha`: 64 lower-case hex characters |
| `total_rows`, `created_count`, `updated_count`, `unchanged_count`, `rejected_count` | integer | no | | 0 or more; `ck_import_job_counts`: `total_rows` equals the sum of the other four |
| `started_at`, `finished_at` | timestamptz | no | | |
| `created_by` | uuid | no | | FK to `app_user(id)` ON DELETE RESTRICT |

Only completed imports are stored; a failed import rolls back and leaves no row (D-05). Grants: SELECT, INSERT.

**`import_row_result`**

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| `job_id` | bigint | no | | FK to `import_job(id)` ON DELETE CASCADE |
| `row_number` | integer | no | | 2 or more: the spreadsheet row, header = 1, first data row = 2 |
| `sku` | text | yes | | The SKU as written in the file, cut to 64 characters; null when the cell was empty |
| `outcome` | text | no | | `ck_import_row_outcome`: `created`, `updated`, `unchanged`, `rejected` |
| `errors` | jsonb | yes | | `ck_import_row_errors`: not null exactly when `outcome` is `rejected`; array of `{"field","code","message"}` |

Primary key `pk_import_row_result` on (`job_id`, `row_number`). Index `ix_import_row_result_outcome` on (`job_id`, `outcome`, `row_number`) serves `GET /api/v1/imports/products/{job_id}/rows?outcome=rejected`. Grants: SELECT, INSERT.

### 7.7 Ledger rules and worked numbers

1. Invariant: for every (`product_id`, `warehouse_id`), `stock_level.on_hand` equals the sum of `on_hand_delta` and `stock_level.reserved` equals the sum of `reserved_delta` over `stock_movement`. Every operation inserts its movements and updates `stock_level` in ONE transaction. R-24 lists the pairs where the invariant is broken.
2. `available` = `on_hand` - `reserved`. It is never stored.
3. Worked example, product 1 in MAIN with on-hand 12, reserved 0:

| Step | Movement written | `on_hand` | `reserved` | `available` |
|------|------------------|-----------|------------|-------------|
| Start (fixture) | receipt +12 | 12 | 0 | 12 |
| Confirm an order for 2 | reserve (0, +2) | 12 | 2 | 10 |
| Pick the order | none | 12 | 2 | 10 |
| Ship the order | issue (-2, -2) | 10 | 0 | 10 |
| Receive 100 | receipt +100 | 110 | 0 | 110 |
| Transfer 20 to OVERFLOW | transfer_out -20 (MAIN), transfer_in +20 (OVERFLOW) | 90 | 0 | 90 |
| Cancel instead of ship (from the confirm row) | release (0, -2) | 12 | 0 | 12 |

4. Order total = sum over lines of `quantity` x `unit_price_cents`, in integer arithmetic. Example: product 1 x 2 at 14,900 and product 4 x 3 at 3,990 give 29,800 + 11,970 = 41,770.
5. Margin = `unit_price_cents` - `unit_cost_cents` (6,900 for product 1); it is computed per response, never stored.
6. Valuation = sum of `on_hand` x `unit_cost_cents`; reserved units are still in the building and count.
7. No division and no rounding exists anywhere: every amount stays an integer number of cents. Cents become euros only when a CSV is written (`314300` becomes `3143.00`, `4` becomes `0.04`), by integer division and remainder.
8. Encoding: UTF-8 in the database, in JSON and in CSV.

## 8. API contract

You write `openapi.yaml` (OpenAPI 3.1) from this section in week 1 and complete it as you add operations. This section is the source of truth: every path, field, limit and status code below must appear in your contract and in your behaviour. Roles: **A** admin, **W** warehouse, **S** sales, **V** viewer; "S (own)" means a sales user sees and changes only orders she created (D-10).

### 8.1 Conventions

| Topic | Rule |
|-------|------|
| Address | `http://localhost:8110`. Business operations live under `/api/v1`; `GET /health` is at the root. A trailing slash is not part of any path (404) |
| Methods | Only the methods listed per path exist. Any other method (including `HEAD` and `OPTIONS`) returns 405 with an `Allow` header listing the methods of that path. There is no `DELETE` anywhere |
| Request body | JSON with `Content-Type: application/json` (a `charset=utf-8` parameter is allowed); another type returns 415. A body over 1,048,576 bytes returns 413. A body that is not valid JSON, not UTF-8 or starts with a byte order mark returns 400. Imports use `multipart/form-data` |
| Unknown members | A JSON member or query parameter that the operation does not define returns 422 with code `unknown-field`. This blocks mass assignment (for example `status` or `reserved` sent by a client). A query parameter given twice returns 422 `invalid-value` |
| Strings | The API trims leading and trailing whitespace, then checks the length in characters. Any control character (Unicode category Cc, for example tab or newline) inside a string returns code `invalid-characters` |
| Numbers | Integers are JSON numbers without fraction or exponent. A string such as `"5"` or a number such as `5.0` returns `invalid-type` |
| Ids | Path ids are decimal digits, at least 1 and at most 9223372036854775807; anything else returns 404. `transfer_id` is a UUID in 8-4-4-4-12 hexadecimal form (either letter case); anything else returns 404. User ids are UUIDs |
| Times | JSON timestamps: `YYYY-MM-DDTHH:MM:SSZ`, UTC, whole seconds (truncate). Query dates: `YYYY-MM-DD` (UTC); a bad date returns 422 `invalid-format` |
| Money | Fields ending `_cents` are integer cents of EUR (D-12) |
| Pagination | (D-11) Every operation that returns a Page: query `limit` (integer 1 to 200, default 50) and `offset` (integer 0 to 1,000,000, default 0), otherwise 422 `out-of-range` or `invalid-type`. Body: `{"items":[...],"total":<count of all matching rows>,"limit":<n>,"offset":<n>}`. The sort order is fixed per operation (8.5) |
| Optimistic concurrency | (D-09) Every response with a product or an order carries `ETag: "<version>"` (a decimal number in double quotes). `PATCH` of a product, `PATCH` and `PUT .../lines` of an order require `If-Match` with exactly one such value. Header missing: 428 `precondition-required`. Header not of the form `"<digits>"`: 400 `malformed-request`. Version differs from the stored one: 412 `precondition-failed` and nothing changes. The compare happens inside the transaction after the row is locked |
| Create | A successful create returns 201 and `Location: /api/v1/<resource>/<id>` (for OP-13 the `transfer_id`; OP-12 sends no `Location` because movements have no by-id route) |
| Headers on every response | `X-Request-Id: <new UUID v4 per request>` (a value sent by the client is ignored), `Cache-Control: no-store`, `X-Content-Type-Options: nosniff`. No `Server` header that names a framework or version |
| Rate limits (R-25) | (D-16) Fixed window of 60 s per user (`sub`) and class. Class normal: every operation except `GET /health` and the heavy ones; limit `RATE_LIMIT_PER_MINUTE` (300). Class heavy: every `/reports/*` call, every `GET` with `format=csv` and `POST /api/v1/imports/products`; limit `RATE_LIMIT_HEAVY_PER_MINUTE` (10); heavy calls do not count against normal. The window starts at the first counted call of that user and class and ends 60 s later. The call over the limit returns 429 `rate-limited` with `Retry-After` = whole seconds until the window ends (at least 1) |
| Transactions | READ COMMITTED. Every transaction starts with `SET LOCAL lock_timeout = '5s'` and `SET LOCAL statement_timeout = '5s'` (`'10s'` for reports and imports). On SQLSTATE 40P01 or 40001 the whole transaction is retried at most 3 times after waits of 50, 100 and 200 ms. On 55P03, 57014, a refused connection or a wait of more than 30 s for a pooled connection the answer is 503 `service-unavailable` with `Retry-After: 5`. Any other unexpected error is 500 `internal-error`; the stack trace goes to the log, never to the client |
| Retries by clients | `GET` is safe to repeat. A `POST` creates again when repeated (D-14); a client that did not see the answer must read the list before posting again |
| Logging | One JSON object per request on stdout with `ts` (UTC, milliseconds), `level`, `msg` (`request`), `request_id`, `method`, `route` (the path pattern, for example `/api/v1/orders/{id}`, never the query string), `status`, `duration_ms` (integer), `user_id` (`sub` or null). Errors add `error`. Never log a token, a password, CSV content, a phone number or a full email. When an email must appear it is masked as first character, `***`, `@`, domain (`i***@harbor-and-pine.test`); a phone number as `*****` plus its last two digits |
| Content types | JSON answers use `application/json`; errors use `application/problem+json`; CSV answers use `text/csv; charset=utf-8` |

### 8.2 Order of checks

Every operation runs these steps in this order and stops at the first failure.

| Step | Check | Failure |
|------|-------|---------|
| 0 | Routing: path exists, method exists | 404 `not-found` or 405 `method-not-allowed` (before authentication) |
| 1 | Token: signature, algorithm RS256, `iss`, `aud`, `exp`, `nbf` (section 9) | 401 `unauthenticated` with `WWW-Authenticate: Bearer` |
| 2 | Rate limit of the user and class | 429 `rate-limited` |
| 3 | Role: the Roles column of the operation (a user with none of the four roles is denied everywhere except `/health`) | 403 `forbidden` |
| 4 | Body envelope: size, content type, JSON syntax | 413, 415, 400 |
| 5 | Target object exists and is visible to the caller (a sales user asking for an order created by someone else sees "does not exist") | 404 `not-found` |
| 6 | Field and query validation, all errors collected | 422 `validation-failed` |
| 7 | Precondition header | 428, 400, 412 |
| 8 | Business rules in this order: state of the order (`invalid-transition`, `order-not-draft`), actor rule that depends on the state (403 `forbidden`), referenced objects usable (422 `product-inactive`), stock (409 `insufficient-stock`) | 409, 403, 422 |

### 8.3 Errors

Every error has the media type `application/problem+json` and a body with `type` (`https://harbor-and-pine.example/problems/<slug>`), `title`, `status` (equal to the HTTP status), `detail` (one sentence for a human), `instance` (the request path without the query string) and `request_id` (equal to `X-Request-Id`).

| Slug | Status | Title | Used when | Extra members |
|------|--------|-------|-----------|---------------|
| `malformed-request` | 400 | Malformed request | Body is not JSON or not UTF-8; `If-Match` is not `"<digits>"` | none |
| `unauthenticated` | 401 | Authentication required | Step 1 fails | none |
| `forbidden` | 403 | Forbidden | Role or actor rule denies | none |
| `not-found` | 404 | Not found | Unknown path, id not found, order not visible to a sales user | none |
| `method-not-allowed` | 405 | Method not allowed | Method not defined for the path | header `Allow` |
| `conflict-duplicate` | 409 | Duplicate value | Unique constraint: product SKU, warehouse code, customer email | `field` (`sku`, `code`, `email`) |
| `invalid-transition` | 409 | Invalid order transition | The pair (status, action) is not one of the six allowed | none; `detail` names order, status and action |
| `order-not-draft` | 409 | Order is not a draft | Editing lines, customer or warehouse of a non-draft order | none |
| `insufficient-stock` | 409 | Insufficient stock | A reservation, transfer or adjustment would break `reserved <= on_hand` or `available >= 0` | `shortages`: array of `{"product_id","sku","requested","available"}`, one entry per short line |
| `import-in-progress` | 409 | Import in progress | Another import holds the import lock | none |
| `precondition-failed` | 412 | Version mismatch | `If-Match` differs from the stored version | none |
| `payload-too-large` | 413 | Payload too large | JSON body over 1,048,576 bytes; upload over `MAX_UPLOAD_BYTES` | none |
| `unsupported-media-type` | 415 | Unsupported media type | JSON body without `application/json`; import without `multipart/form-data` | none |
| `validation-failed` | 422 | Validation failed | Step 6 or a validation code of 8.3 | `errors`: array of `{"field","code","message"}`; `field` is a dotted path such as `shipping_address.city` or `lines[2].quantity`; `$` for the whole body |
| `precondition-required` | 428 | If-Match required | `If-Match` missing where required | none |
| `rate-limited` | 429 | Too many requests | Step 2 fails | header `Retry-After` |
| `internal-error` | 500 | Internal error | Any unexpected failure; `detail` is always `An unexpected error occurred.` | none |
| `service-unavailable` | 503 | Service unavailable | Database unreachable, lock or statement timeout, pool exhausted, health check fails, signing keys cannot be fetched and none are cached | header `Retry-After: 5` |

Validation codes (field level):

| Code | Meaning |
|------|---------|
| `required` | Member missing, empty after trimming, or explicitly null where null is not allowed |
| `invalid-type` | Wrong JSON type (string for a number, number for a string, fraction for an integer) |
| `invalid-format` | Pattern, date, email or phone format broken |
| `invalid-value` | Not one of the allowed values, or a member that is not allowed for this variant (for example `reason` on a receipt) |
| `too-short`, `too-long` | Length below the minimum or above the maximum |
| `out-of-range` | Number outside its range, `limit` or `offset` outside 1 to 200 or 0 to 1,000,000, `to` before `from` |
| `unknown-field` | Member or query parameter that the operation does not define |
| `immutable-field` | A product member that exists but may not change (`id`, `sku`, `version`, `created_at`, `updated_at`) |
| `empty-body` | `PATCH` without any member (`field` is `$`) |
| `invalid-characters` | Control character inside a string |
| `unknown-reference` | An id in the body (product, warehouse, customer) that does not exist |
| `duplicate-line` | Two order lines with the same product (`field` of the second: `lines[i].product_id`) |
| `same-warehouse` | Transfer with equal source and destination (`field` `to_warehouse_id`) |
| `product-inactive` | An order line names an inactive product (`field` `lines[i].product_id`) |
| `invalid-header`, `invalid-encoding`, `too-many-rows` | Import file problems (`field` `file`); and `too-many-rows` for a CSV export of more than 100,000 data rows (`field` `format`) |

Two examples (the second shows `shortages`):

```json
{"type":"https://harbor-and-pine.example/problems/validation-failed","title":"Validation failed","status":422,"detail":"The request has 1 invalid field.","instance":"/api/v1/customers","request_id":"0b3c1f6e-6c1a-4f7c-9d1e-5a7f2f4d9b10","errors":[{"field":"email","code":"invalid-format","message":"Email must look like name@domain.tld."}]}
```

```json
{"type":"https://harbor-and-pine.example/problems/insufficient-stock","title":"Insufficient stock","status":409,"detail":"1 line cannot be reserved.","instance":"/api/v1/orders/7/confirm","request_id":"5c0f8c0e-2b0d-4b57-8a52-6f0f0f6a0c11","shortages":[{"product_id":2,"sku":"TENT-4P","requested":3,"available":2}]}
```

### 8.4 Field rules

| Field | Used by | Type | Required | Rule | Codes |
|-------|---------|------|----------|------|-------|
| `sku` | OP-04 | string | yes | 1 to 32 characters from `A-Z a-z 0-9 . _ -`; stored upper-case | `required`, `too-long`, `invalid-format` |
| `name` | OP-04, OP-05 (product) | string | OP-04 yes | 1 to 200 characters | `required`, `too-long`, `invalid-characters` |
| `unit` | OP-04, OP-05 | string | OP-04 yes | one of `each`, `pack`, `box`, `kg`, `m` | `required`, `invalid-value` |
| `unit_cost_cents`, `unit_price_cents` | OP-04, OP-05 | integer | OP-04 yes | 0 to 99,999,999 | `required`, `invalid-type`, `out-of-range` |
| `reorder_level` | OP-04, OP-05 | integer | no (default 0) | 0 to 1,000,000 | `invalid-type`, `out-of-range` |
| `active` | OP-05 | boolean | no | true or false | `invalid-type` |
| `code` | OP-08 | string | yes | 2 to 12 characters from `A-Z a-z 0-9 -`; stored upper-case | `required`, `too-short`, `too-long`, `invalid-format` |
| `name` | OP-08 (warehouse) | string | yes | 1 to 100 characters | `required`, `too-long`, `invalid-characters` |
| `name` | OP-17, OP-18 | string | OP-17 yes | 1 to 120 characters | `required`, `too-long`, `invalid-characters` |
| `email` | OP-17, OP-18 | string | OP-17 yes | at most 254 characters, matches `^[^@\s]+@[^@\s]+\.[^@\s]+$`; stored lower-case | `required`, `too-long`, `invalid-format` |
| `phone` | OP-17, OP-18 | string or null | no | matches `^\+?[0-9 ()-]{5,30}$`; `null` clears it in OP-18 | `invalid-format` |
| `shipping_address` | OP-17, OP-18 | object | OP-17 yes | members `line1` (1 to 120, required), `line2` (1 to 120, optional, `null` clears), `postal_code` (1 to 20, required), `city` (1 to 80, required), `country` (two letters, stored upper-case, required). OP-18 replaces the whole object, so all required members are needed. Stored in the columns `address_line1`, `address_line2`, `postal_code`, `city`, `country` | `required`, `too-long`, `invalid-format` |
| `type` | OP-12 | string | yes | `receipt` or `adjustment` | `required`, `invalid-value` |
| `product_id`, `warehouse_id`, `from_warehouse_id`, `to_warehouse_id` | OP-12, OP-13 | integer | yes | at least 1 and an existing row | `required`, `invalid-type`, `unknown-reference`, `same-warehouse` |
| `quantity` | OP-12, OP-13, order lines | integer | yes | receipt, transfer and order line: 1 to 1,000,000. Adjustment: -1,000,000 to -1 or 1 to 1,000,000 (never 0) | `required`, `invalid-type`, `out-of-range` |
| `reason` | OP-12 (adjustment), OP-27 | string | adjustment yes; cancel no | 3 to 200 characters. Not allowed on a receipt | `required`, `too-short`, `too-long`, `invalid-value` |
| `reference` | OP-12 (receipt) | string | no | 1 to 60 characters. Not allowed on an adjustment | `too-long`, `invalid-value` |
| `customer_id`, `warehouse_id` | OP-21, OP-22 | integer | OP-21 yes | existing row | `required`, `unknown-reference` |
| `lines` | OP-21, OP-23 | array | OP-23 yes; OP-21 no (default empty) | 0 to 50 items `{"product_id","quantity"}`; one item per product | `required`, `too-long`, `duplicate-line`, `product-inactive` |
| `format` | list and report operations that offer it | string | no | `json` (default) or `csv` | `invalid-value` |
| `q` | OP-02, OP-15 | string | no | 1 to 100 characters | `too-short`, `too-long` |
| `active` (query) | OP-02 | string | no | `true` (default), `false` or `all` | `invalid-value` |
| `status` (query) | OP-19 | string | no | one of the five order statuses | `invalid-value` |
| `type` (query) | OP-11 | string | no | one of the seven movement types | `invalid-value` |
| `outcome` (query) | OP-34 | string | no | `created`, `updated`, `unchanged`, `rejected` | `invalid-value` |
| `action`, `entity_type`, `entity_id` (query) | OP-35 | string | no | one of the six actions; one of `product`, `order`, `import_job`; 1 to 40 characters | `invalid-value`, `too-long` |
| `product_id`, `warehouse_id`, `customer_id` (query) | OP-09, OP-11, OP-19 | integer | no | at least 1; an id that does not exist returns an empty page, not an error | `invalid-type`, `out-of-range` |
| `from`, `to` (query) | OP-11, OP-31, OP-35 | date | OP-31 yes; others no | `YYYY-MM-DD`; `from` on or before `to`; for OP-31 the range is at most 731 days. The range covers `from` 00:00:00 UTC up to but excluding the day after `to` | `required`, `invalid-format`, `out-of-range` |

### 8.5 Operations

Common to every row below: the global errors 401, 403, 429, 500 and 503 of 8.2 and 8.3. "Page of X" is the Page envelope of 8.1.

#### Schemas

| Name | Members |
|------|---------|
| Product | `id`, `sku`, `name`, `unit`, `unit_price_cents`, `reorder_level`, `active`, `version`, `created_at`, `updated_at`; and, only for roles A and V, `unit_cost_cents` and `margin_cents` (= price minus cost). For W and S these two keys are absent (R-15) |
| Warehouse | `id`, `code`, `name`, `created_at` |
| StockRow | `product_id`, `sku`, `product_name`, `warehouse_id`, `warehouse_code`, `on_hand`, `reserved`, `available` |
| Movement | `id`, `product_id`, `warehouse_id`, `type` (the `movement_type`), `on_hand_delta`, `reserved_delta`, `order_id` or null, `transfer_id` or null, `reason` or null, `reference` or null, `created_by`, `created_at` |
| Transfer | `transfer_id`, `product_id`, `from_warehouse_id`, `to_warehouse_id`, `quantity`, `movement_ids` (`[out id, in id]`), `created_by`, `created_at` |
| Customer | `id`, `name`, `email`, `phone` or null, `shipping_address` (`line1`, `line2` or null, `postal_code`, `city`, `country`), `created_at`, `updated_at` |
| OrderLine | `product_id`, `sku`, `product_name`, `quantity`, `unit_price_cents` (null while draft) |
| Order | `id`, `status`, `customer_id`, `warehouse_id`, `total_cents` (null until confirmed), `lines` (array of OrderLine, ordered by `product_id`), `version`, `created_by`, `created_at`, `updated_at`, `confirmed_at`, `picked_at`, `shipped_at`, `cancelled_at` (null until reached) |
| OrderSummary | Order without `lines`, plus `line_count` |
| OrderEvent | `id`, `order_id`, `from_status` (null for creation), `to_status`, `actor_id`, `reason` or null, `occurred_at` |
| DriftRow | `product_id`, `warehouse_id`, `stored_on_hand`, `ledger_on_hand`, `stored_reserved`, `ledger_reserved` |
| LowStockRow | `product_id`, `sku`, `product_name`, `reorder_level`, `on_hand`, `reserved`, `available` (sums over all warehouses) |
| ValuationReport | `currency` (`EUR`), `warehouses` (array of `{"warehouse_id","warehouse_code","value_cents"}` ordered by `warehouse_id`, every warehouse present, 0 when empty), `total_cents` |
| SalesReport | `from`, `to`, `rows` (Page items `{"month":"YYYY-MM","product_id","sku","product_name","quantity","revenue_cents"}` ordered by `month`, `sku`), `totals` (array of `{"month","quantity","revenue_cents"}` for the whole range, ordered by `month`, not paginated), plus the Page members `total`, `limit`, `offset` counting `rows` |
| ImportJob | `id`, `filename`, `file_sha256`, `total_rows`, `created_count`, `updated_count`, `unchanged_count`, `rejected_count`, `started_at`, `finished_at`, `created_by` |
| ImportRow | `row_number`, `sku` or null, `outcome`, `errors` (array of `{"field","code","message"}` or null) |
| AuditEntry | `id`, `occurred_at`, `actor_id`, `actor_username` (from `app_user`), `action`, `entity_type`, `entity_id`, `old_value`, `new_value` |

Example Product as seen by role A (`GET /api/v1/products/1` on the fixture):

```json
{"id":1,"sku":"TENT-2P","name":"Trail Tent 2 Person","unit":"each","unit_price_cents":14900,"unit_cost_cents":8000,"margin_cents":6900,"reorder_level":5,"active":true,"version":1,"created_at":"2026-09-01T08:00:00Z","updated_at":"2026-09-01T08:00:00Z"}
```

#### Operations

| Op | Call | Roles | Request | Success | Specific errors |
|----|------|-------|---------|---------|-----------------|
| OP-01 | `GET /health` | public | none | 200 `{"status":"ok","database":"up"}`; no token; not rate limited; runs `SELECT 1` with a 2 s limit | 503 `service-unavailable` |
| OP-02 | `GET /api/v1/products` | A W S V | query `q`, `active`, `limit`, `offset` | 200 Page of Product sorted by `sku`. `q` is a case-insensitive substring of `sku` or `name`; `%`, `_` and `\` in `q` match themselves | 422 |
| OP-03 | `GET /api/v1/products/{id}` | A W S V | none | 200 Product with `ETag` | 404 |
| OP-04 | `POST /api/v1/products` | A | body: `sku`, `name`, `unit`, `unit_cost_cents`, `unit_price_cents`, optional `reorder_level` | 201 Product, `ETag: "1"`, `active` true | 409 `conflict-duplicate` (`field` `sku`), 422 |
| OP-05 | `PATCH /api/v1/products/{id}` | A | header `If-Match`; body with at least one of `name`, `unit`, `unit_cost_cents`, `unit_price_cents`, `reorder_level`, `active` | 200 Product with the new `ETag`. When cost or price changed, an audit entry is written (8.7) in the same transaction (the table `audit_entry` exists from week 3: in week 1 skip the audit write and add it in week 3, sprint step 3.5) | 404, 412, 428, 422 (`empty-body`, `immutable-field`, `unknown-field`) |
| OP-06 | `GET /api/v1/warehouses` | A W S V | `limit`, `offset` | 200 Page of Warehouse sorted by `id` | 422 |
| OP-07 | `GET /api/v1/warehouses/{id}` | A W S V | none | 200 Warehouse | 404 |
| OP-08 | `POST /api/v1/warehouses` | A | body: `code`, `name` | 201 Warehouse | 409 `conflict-duplicate` (`field` `code`), 422 |
| OP-09 | `GET /api/v1/stock` | A W S V | `product_id`, `warehouse_id`, `limit`, `offset`, `format` | 200 Page of StockRow sorted by `sku`, `warehouse_code`; only pairs that have a `stock_level` row. `format=csv`: CSV of 8.8 (heavy class) | 422 |
| OP-10 | `GET /api/v1/stock/drift` | A | `limit`, `offset` | 200 Page of DriftRow (pairs where `stock_level` differs from the ledger sums, in either column; the pairs of both sources are compared and a missing side counts as 0, so a ledger pair with no `stock_level` row is reported too) sorted by `product_id`, `warehouse_id`. An empty page means healthy | 422 |
| OP-11 | `GET /api/v1/stock-movements` | A W | `product_id`, `warehouse_id`, `type`, `from`, `to`, `limit`, `offset` | 200 Page of Movement sorted by `created_at` DESC, `id` DESC | 422 |
| OP-12 | `POST /api/v1/stock-movements` | A W | body: `type`, `product_id`, `warehouse_id`, `quantity`, `reason` (adjustment), `reference` (receipt). Algorithm in 8.6 | 201 `{"movement": Movement, "stock": {"on_hand","reserved","available"}}` | 422 (`unknown-reference`, `out-of-range`, `required`, `invalid-value`), 409 `insufficient-stock` |
| OP-13 | `POST /api/v1/transfers` | A W | body: `product_id`, `from_warehouse_id`, `to_warehouse_id`, `quantity`. Algorithm in 8.6 | 201 Transfer | 422 (`same-warehouse`, `unknown-reference`, `out-of-range`), 409 `insufficient-stock` |
| OP-14 | `GET /api/v1/transfers/{transfer_id}` | A W | none | 200 Transfer built from the two movements | 404 |
| OP-15 | `GET /api/v1/customers` | A W S | `q` (substring of `name` or `email`), `limit`, `offset` | 200 Page of Customer sorted by `name`, `id` | 422 |
| OP-16 | `GET /api/v1/customers/{id}` | A W S | none | 200 Customer | 404 |
| OP-17 | `POST /api/v1/customers` | A S | body: `name`, `email`, optional `phone`, `shipping_address` | 201 Customer | 409 `conflict-duplicate` (`field` `email`), 422 |
| OP-18 | `PATCH /api/v1/customers/{id}` | A S | body with at least one of `name`, `email`, `phone`, `shipping_address`; no `If-Match` (last write wins) | 200 Customer; `updated_at` set | 404, 409 (`email`), 422 (`empty-body`) |
| OP-19 | `GET /api/v1/orders` | A W S (own) | `status`, `customer_id`, `limit`, `offset`. For role S the list is always limited to orders created by the caller, whatever the filters | 200 Page of OrderSummary sorted by `id` DESC | 422 |
| OP-20 | `GET /api/v1/orders/{id}` | A W S (own) | none | 200 Order with `ETag` | 404 |
| OP-21 | `POST /api/v1/orders` | A S | body: `customer_id`, `warehouse_id`, optional `lines`. Inserts the order (status `draft`, `created_by` = caller), its lines (price null) and the creation event | 201 Order, `ETag: "1"` | 422 (`unknown-reference`, `duplicate-line`, `product-inactive`, `too-long`) |
| OP-22 | `PATCH /api/v1/orders/{id}` | A S (own) | header `If-Match`; body with at least one of `customer_id`, `warehouse_id` | 200 Order, new `ETag` | 404, 409 `order-not-draft`, 412, 428, 422 |
| OP-23 | `PUT /api/v1/orders/{id}/lines` | A S (own) | header `If-Match`; body `{"lines":[...]}` replaces all lines | 200 Order, new `ETag` | 404, 409 `order-not-draft`, 412, 428, 422 |
| OP-24 | `POST /api/v1/orders/{id}/confirm` | A S (own) | no body (an empty body or `{}`; anything else is 422 `unknown-field`) | 200 Order with status `confirmed`. Effects in 8.6 | 404, 409 `invalid-transition`, 409 `insufficient-stock`, 422 (`required` on `lines` when the order has no lines; `product-inactive`) |
| OP-25 | `POST /api/v1/orders/{id}/pick` | A W | no body | 200 Order with status `picked` | 404, 409 `invalid-transition` |
| OP-26 | `POST /api/v1/orders/{id}/ship` | A W | no body | 200 Order with status `shipped` | 404, 409 `invalid-transition` |
| OP-27 | `POST /api/v1/orders/{id}/cancel` | A S (own) | optional body `{"reason":"..."}` | 200 Order with status `cancelled`. Role S may cancel only from `draft` or `confirmed`; from `picked` only A may (403 for S) | 404, 403, 409 `invalid-transition`, 422 |
| OP-28 | `GET /api/v1/orders/{id}/events` | A W S (own) | `limit`, `offset` | 200 Page of OrderEvent sorted by `id` | 404, 422 |
| OP-29 | `GET /api/v1/reports/low-stock` | A V | `limit`, `offset`, `format` | 200 Page of LowStockRow: active products whose summed `available` over all warehouses is at most `reorder_level` (a product without stock rows has 0). Sorted by `available`, `sku` | 422 |
| OP-30 | `GET /api/v1/reports/stock-valuation` | A V | `format` | 200 ValuationReport (all products, active or not; not paginated) | 422 |
| OP-31 | `GET /api/v1/reports/sales` | A V | `from`, `to`, `limit`, `offset`, `format` | 200 SalesReport: orders with status `shipped` and `shipped_at` in the range, grouped by UTC month and product | 422 |
| OP-32 | `POST /api/v1/imports/products` | A | multipart field `file` (CSV). Algorithm in 8.8 | 201 ImportJob, `Location: /api/v1/imports/products/{id}` | 409 `import-in-progress`, 413, 415, 422 (`invalid-header`, `invalid-encoding`, `too-many-rows`, `required` on `file`, `invalid-format` on `file`) |
| OP-33 | `GET /api/v1/imports/products/{job_id}` | A | none | 200 ImportJob | 404 |
| OP-34 | `GET /api/v1/imports/products/{job_id}/rows` | A | `outcome`, `limit`, `offset` | 200 Page of ImportRow sorted by `row_number` | 404, 422 |
| OP-35 | `GET /api/v1/audit` | A | `action`, `entity_type`, `entity_id`, `from`, `to`, `limit`, `offset` | 200 Page of AuditEntry sorted by `id` DESC | 422 |

### 8.6 Order lifecycle and the transactions

**Diagram 5: order states.** Open [diagrams/05-order-state.drawio](diagrams/05-order-state.drawio) (open it in the same viewer as the other diagrams).

How to read it:
- Boxes are the five statuses: blue `draft` (lines may change), yellow `confirmed` and `picked` (stock is reserved), green `shipped` and red `cancelled` (final: nothing changes afterwards).
- Arrows are the action endpoints and are the only allowed transitions: confirm, pick, ship, cancel from draft, cancel from confirmed, cancel from picked (admin only).
- Any other pair of (status, action) is answered with 409 `invalid-transition` and changes nothing; the trigger `trg_order_status_guard` (7.4) refuses the same changes in the database.

Effects of the actions (D-19: a reservation never expires; each runs in one transaction and ends with `version` + 1, `updated_at = now()`, one `order_event` row and one `audit_entry` row):

| Action | From | To | Stock effect | Other columns |
|--------|------|----|--------------|---------------|
| confirm | `draft` | `confirmed` | One `reserve` movement per line; `stock_level.reserved` + `quantity` | Line `unit_price_cents` = the product's current `unit_price_cents`; `total_cents` = sum of `quantity` x price; `confirmed_at` = `now()` |
| pick | `confirmed` | `picked` | none (still reserved) | `picked_at` = `now()` |
| ship | `picked` | `shipped` | One `issue` movement per line: `on_hand` - `quantity` and `reserved` - `quantity` | `shipped_at` = `now()` |
| cancel | `draft` | `cancelled` | none | `cancelled_at` = `now()`; `total_cents` stays null |
| cancel | `confirmed` or `picked` | `cancelled` | One `release` movement per line: `reserved` - `quantity` | `cancelled_at` = `now()`; `total_cents` and the line prices stay |

Who may call (checked after the state, step 8): confirm and cancel from `draft` or `confirmed`: A or the S who created the order; cancel from `picked`: A only; pick and ship: A or W.

**Receipt and adjustment (OP-12), numbered steps**
1. BEGIN; set the timeouts (8.1).
2. Check that the product and the warehouse exist (else 422 `unknown-reference`).
3. `INSERT` a `stock_level` row for the pair with `ON CONFLICT DO NOTHING`.
4. `SELECT on_hand, reserved ... FOR UPDATE` on that row.
5. New on-hand = on-hand + `quantity`. If it exceeds 1,000,000,000: ROLLBACK, 422 `out-of-range` on `quantity`. If it is below `reserved`: ROLLBACK, 409 `insufficient-stock` with `requested` = -`quantity` and `available` = on-hand - reserved.
6. `INSERT` the movement (`receipt` with `reference`, or `adjustment` with `reason`); `UPDATE stock_level` (`on_hand`, `updated_at`).
7. COMMIT; answer 201 with the movement and the resulting stock.

**Transfer (OP-13), numbered steps**
1. BEGIN; set the timeouts. 2. Check product and both warehouses exist (422 `unknown-reference`) and that they differ (422 `same-warehouse`).
3. Insert missing `stock_level` rows for both pairs (`ON CONFLICT DO NOTHING`).
4. Lock both rows `FOR UPDATE` in ascending `warehouse_id` order.
5. If the source's on-hand - reserved is below `quantity`: ROLLBACK, 409 `insufficient-stock`. If the destination's on-hand + `quantity` exceeds 1,000,000,000: ROLLBACK, 422 `out-of-range`.
6. Generate a UUID v4 `transfer_id`; insert the `transfer_out` movement (source, -`quantity`) and then the `transfer_in` movement (destination, +`quantity`); update both rows.
7. COMMIT; answer 201 with the Transfer. Worked example: product 1, MAIN 12, OVERFLOW 3, transfer 5: MAIN 7, OVERFLOW 8, movement ids n (out) and n+1 (in).

**Confirm (OP-24), numbered steps** (Sequence 2 in section 5 shows the same)
1. BEGIN; set the timeouts. `SELECT ... FROM sales_order WHERE id = $1 FOR UPDATE`. The order must exist and be visible to the caller (else 404, step 5 of 8.2); its status must be `draft` (else 409 `invalid-transition`).
2. Load the lines ordered by `product_id`. No lines: ROLLBACK, 422 `required` on `lines`. Any line with an inactive product: ROLLBACK, 422 `product-inactive` on `lines[i].product_id`.
3. Insert missing `stock_level` rows for (`product_id`, order warehouse); then `SELECT ... FOR UPDATE` all these rows ordered by `product_id`.
4. Read each product's `unit_price_cents`.
5. A line is short when on-hand - reserved is below its `quantity`. Collect every short line; if any: ROLLBACK, 409 `insufficient-stock` with all shortages.
6. For each line: insert the `reserve` movement, `UPDATE stock_level SET reserved = reserved + quantity`, `UPDATE order_line SET unit_price_cents = <price>`.
7. `UPDATE sales_order` (status, `total_cents`, `confirmed_at`, `version`, `updated_at`); insert the `order_event` and the `audit_entry`; COMMIT.

**Ship and cancel** use the same opening (lock the order row, check the status), lock the `stock_level` rows in ascending `product_id` order, insert one movement per line, update the rows, update the order, insert event and audit, COMMIT.

**Worked confirm example:** order for customer 1, warehouse 1, lines product 1 x 2 and product 4 x 3 on fixture `F`. Available: 12 and 25. Reserved becomes 2 and 3. Prices 14,900 and 3,990. `total_cents` = 29,800 + 11,970 = 41,770. Two `reserve` movements, one `order_event` (draft to confirmed), one `audit_entry` `order.confirmed`.

### 8.7 Audit entries

| `action` | `entity_type` | `entity_id` | `old_value` | `new_value` |
|----------|---------------|-------------|-------------|-------------|
| `product.price_changed` | `product` | product id | only the changed members among `unit_price_cents`, `unit_cost_cents`, for example `{"unit_price_cents":14900}` | the same members with the new values, for example `{"unit_price_cents":15900}` |
| `order.confirmed` | `order` | order id | `{"status":"draft"}` | `{"status":"confirmed"}` |
| `order.picked` | `order` | order id | `{"status":"confirmed"}` | `{"status":"picked"}` |
| `order.shipped` | `order` | order id | `{"status":"picked"}` | `{"status":"shipped"}` |
| `order.cancelled` | `order` | order id | `{"status":"<status before>"}` | `{"status":"cancelled"}` |
| `import.completed` | `import_job` | job id | null | `{"total_rows":n,"created":n,"updated":n,"unchanged":n,"rejected":n}` |

`actor_id` is the caller. A price or cost change made by an import writes one `product.price_changed` entry per product with the importing user as actor. A change of any other product member writes no audit entry.

### 8.8 CSV rules

**Export** (`format=csv` on OP-09, OP-29, OP-30, OP-31; `json` is the default, D-13):
- Bytes: UTF-8 with a byte order mark (EF BB BF) first, comma separator, CRLF after every line including the last, a header row always (even with no data rows). A field is quoted only when it contains a comma, a double quote, CR or LF; a double quote inside is doubled (RFC 4180).
- Formula neutralising (R-18): in every TEXT column (`sku`, `product_name`, `warehouse_code`, `month`) a value whose first character is `=`, `+`, `-`, `@`, tab or carriage return gets a single quote `'` put in front of it before quoting. Number columns are produced by the system and are never changed.
- Money columns are euros with a dot and two decimals, built from the integer cents (`314300` is `3143.00`, `4` is `0.04`); count columns are plain integers.
- Response headers: `Content-Type: text/csv; charset=utf-8`, `Content-Disposition: attachment; filename="<name>-YYYYMMDD.csv"` with the UTC date and `<name>` one of `stock`, `low-stock`, `stock-valuation`, `sales`.
- No paging: all rows in the sort order of 8.5, at most 100,000 data rows; `limit` and `offset` are still validated (8.1) and then ignored; more than 100,000 rows returns 422 `too-many-rows` on `format`.

| Report | Header line |
|--------|-------------|
| stock (OP-09) | `sku,product_name,warehouse_code,on_hand,reserved,available` |
| low-stock (OP-29) | `sku,product_name,reorder_level,on_hand,reserved,available` |
| stock-valuation (OP-30) | `warehouse_code,sku,product_name,on_hand,unit_cost_eur,value_eur` (one row per warehouse and product with `on_hand` above 0, sorted by warehouse id then `sku`; no total row) |
| sales (OP-31) | `month,sku,product_name,quantity,revenue_eur` (the `rows` of the SalesReport; no totals) |

**Import** (OP-32), numbered steps:
1. Role A (403), heavy rate limit (429). Content type `multipart/form-data` (else 415) with exactly one part named `file` (else 422 `required` on `file`). Read at most `MAX_UPLOAD_BYTES` = 5,242,880 bytes of the file part (the multipart envelope is not counted); one more byte: 413 `payload-too-large`.
2. Decode UTF-8 and remove one leading byte order mark. Invalid UTF-8: 422 `invalid-encoding`. Compute `file_sha256` over the uploaded bytes.
3. Parse as RFC 4180 CSV: comma separator, `"` quote, CRLF or LF line ends, line breaks inside quotes allowed. A parse error (for example an unterminated quote): 422 `invalid-format` on `file`. Completely empty lines are skipped and not counted.
4. The first record must be exactly `sku,name,unit,unit_cost_eur,unit_price_eur,reorder_level` (case-sensitive, this order); otherwise 422 `invalid-header`. More than 20,000 data records: 422 `too-many-rows`. A file with a valid header and no data records is accepted: `total_rows` 0.
5. BEGIN; set the timeouts (10 s); `SELECT pg_try_advisory_xact_lock(727001)`. When it returns false: ROLLBACK, 409 `import-in-progress`.
6. For every data record in file order, row number = record index + 1 (the header is row 1):
   - A record without exactly 6 fields: rejected, error `{"field":"row","code":"wrong-field-count"}`.
   - Otherwise validate all six fields (table below) and collect every error; if there is any error: rejected.
   - A valid record whose upper-cased `sku` appeared in an earlier data record: rejected, `{"field":"sku","code":"duplicate-in-file"}` (the first occurrence wins, even if the first was rejected).
   - Otherwise look the SKU up. Not found: insert it (outcome `created`, `active` true). Found and `name`, `unit`, cost, price and `reorder_level` are all equal: `unchanged`. Found and different: update those five members (never `active`), `version` + 1, `updated_at = now()`; outcome `updated`; when cost or price changed write a `product.price_changed` audit entry.
7. Insert the `import_job` row, one `import_row_result` row per data record (rejected rows with their `errors`), and the audit entry `import.completed`; COMMIT. Answer 201 with the ImportJob. Any unexpected failure rolls everything back (500 or 503) and leaves no job; repeating the same file is safe because the import is idempotent per SKU.

| Column | Rule | Row error codes |
|--------|------|-----------------|
| `sku` | 1 to 32 characters from `A-Z a-z 0-9 . _ -`; upper-cased | `required`, `too-long`, `invalid-format` |
| `name` | 1 to 200 characters after trimming; no control characters | `required`, `too-long`, `invalid-characters` |
| `unit` | `each`, `pack`, `box`, `kg` or `m` | `required`, `invalid-value` |
| `unit_cost_eur`, `unit_price_eur` | matches `^[0-9]{1,6}(\.[0-9]{1,2})?$`; converted to cents by text handling, never through floating point (`12.5` is 1250, `12` is 1200, `0.60` is 60); the largest value 999999.99 equals the cap of 99,999,999 cents | `required`, `invalid-format` |
| `reorder_level` | matches `^[0-9]{1,7}$` and at most 1,000,000 | `required`, `invalid-format`, `out-of-range` |

Formula-looking text (`=`, `+`, `-`, `@` first) is stored unchanged on import; it is neutralised on export.

## 9. Security and identity

**What is protected:** cost and margin data (A and V only), price changes, the stock ledger (append-only), order state and ownership, the right to import and read the audit log, and customer personal data (name, email, phone, address; only A, W and S read customers).

### 9.1 Identity design

- One Keycloak realm `harbor` (6.3). Users are created only by the realm file. Each user has exactly one realm role: `admin`, `warehouse`, `sales` or `viewer`.
- The API is a resource server: it never logs anybody in and never stores a password. `harbor-api` is only the audience. `harbor-smoke` is the test client that gets tokens with the password grant (D-17); `harbor-short` and `harbor-noaud` exist for AT-03.
- A token that the API accepts must pass every check below, in this order. Any failure is 401 `unauthenticated` (and a key set that cannot be fetched and is not cached is 503 `service-unavailable`).

| Check | Rule |
|-------|------|
| Format | `Authorization: Bearer <jwt>`; exactly one header; the token never appears in a URL, a log line or an error body |
| Algorithm | Header `alg` must be `RS256` (an allow-list of one; `none` and HS256 are refused); header `kid` must be present |
| Signature | Verified with the public key of that `kid` from `OIDC_JWKS_URL`. Keys are cached 10 minutes; an unknown `kid` triggers one refetch, at most once per 60 s |
| Issuer | `iss` equals `OIDC_ISSUER` exactly (`http://localhost:8180/realms/harbor` by default) |
| Audience | `aud` (string or array) contains `OIDC_AUDIENCE` (`harbor-api`) |
| Time | `exp` required; `nbf` honoured when present; 5 seconds of leeway on both. Realm lifetime is 300 s |
| Subject | `sub` present and a UUID; it becomes `app_user.id` |
| Roles | Taken only from `realm_access.roles`, keeping only the four known names. A role named in a request body, header or query is never used |

- The role check is ONE table (`policy` in your code: operation id to the set of allowed roles) read by one middleware at step 3 of 8.2. A route missing from the table is denied. The `Roles` column of section 8.5 is that table.
- Realm settings that matter: signature RS256, `accessTokenLifespan` 300, brute-force protection on, no self-registration (6.3).

### 9.2 Authorisation rules beyond the role table

1. Object level (OWASP API1, broken object level authorisation, BOLA): a sales user reads and changes only orders where `created_by` equals her user id; any other order does not exist for her (404) in OP-19 to OP-28.
2. State dependent: only A may cancel a `picked` order (403 for S). W cannot confirm or cancel; S cannot pick or ship.
3. Property level (OWASP API3): the Product response omits `unit_cost_cents` and `margin_cents` for W and S. Request models contain only the members of 8.4 and reject any other member (`unknown-field`), so `status`, `reserved`, `version`, `total_cents` and `created_by` cannot be written by a client.
4. Data visibility: V cannot read customers, orders, movements or the audit log; W and S cannot read the audit log; only A reads `stock/drift`.

### 9.3 Secrets, configuration, limits

- Secrets come only from the environment (6.3). `.env` is ignored by Git and by the Docker build context; `.env.example` holds disposable local values; real deployments inject their own. The test user passwords exist only in the realm file and are test-only.
- The API database role has no DDL right and no DELETE or UPDATE on the ledger, the audit log, order events and import rows (section 7). Every query uses bound parameters; no SQL text is built from input. `q` is matched with `LIKE` after escaping `%`, `_` and `\`.
- Limits (R-25): JSON body 1,048,576 bytes; upload 5,242,880 bytes and 20,000 rows; `q` 100 characters; 50 order lines; page size 200; offset 1,000,000; statement timeout 5 s (10 s for reports and imports); lock timeout 5 s; database pool 20 connections with a 30 s wait; rate limits 300 and 10 requests per user per 60 s (8.1).
- Binding: the API and Keycloak listen on 127.0.0.1 of the host only. TLS is not used locally; a real deployment terminates TLS in front of the API and sets HSTS there.
- No CORS headers are sent (D-15). OpenAPI/Swagger UI routes do not exist (AT-36). Error bodies never contain stack traces.

### 9.4 Standards

OpenID Connect Core and OAuth 2.0 (access tokens as JWT, RFC 7519); OAuth 2.0 Security Best Current Practice (RFC 9700); problem details (RFC 9457); HTTP semantics for `ETag`, `If-Match`, 412 (RFC 9110) and 428 (RFC 6585); CSV (RFC 4180); OWASP API Security Top 10 2023.

### 9.5 Threats and controls

| Id | Threat | Control (specified above) | Proof |
|----|--------|---------------------------|-------|
| T-01 | Forged, wrong-audience or expired token (OWASP API2) | 9.1 checks; 300 s lifetime | AT-03 |
| T-02 | Client sets `status`, `reserved`, `version`, a role or an owner in a body (API3) | `unknown-field` on every request model; roles only from the token; state changes only through action endpoints | AT-18 (tail), AT-04 |
| T-03 | Viewer writes; sales calls pick; warehouse confirms (API5) | Policy table at step 3; deny by default | AT-04, AT-27 |
| T-04 | Sales user reads or cancels another user's order (API1) | Creator check, answer 404 | AT-24 |
| T-05 | Cost and margin leak to W or S (API3) | Role-specific Product response | AT-05 |
| T-06 | Overselling by concurrent requests | Row locks in fixed order, CHECK constraints (D-02) | AT-13, AT-22 |
| T-07 | Rewriting history: edit or delete movements, audit entries | No UPDATE, DELETE, TRUNCATE grants; no such routes | AT-11, AT-12 |
| T-08 | SQL injection through `q` or any field | Bound parameters; LIKE escaping | AT-06 (tail) |
| T-09 | CSV formula injection (`=HYPERLINK(...)`) in a spreadsheet | Apostrophe prefix on text cells (8.8) | AT-33 |
| T-10 | Resource exhaustion: huge body, huge upload, huge page, report loops (API4) | Size limits, row caps, page cap, timeouts, rate limits | AT-06, AT-34, AT-35 |
| T-11 | Information leak through errors and logs (API8) | Generic 500 body, no `Server` version, masked logs | AT-14 (tail), AT-08 |
| T-12 | Misconfiguration: open CORS, docs routes, default credentials in Git (API8) | No CORS, no docs routes, loopback binding, `.env` ignored | AT-36, N-06 |
| T-13 | Forgotten or undocumented routes (API9) | `openapi.yaml` equals the implemented operations | AT-36 |
| T-14 | A double-submitted POST creates two receipts | Accepted risk, written in D-14: clients must not retry a POST blindly | none |
| T-15 | Bulk scripted order create and cancel to lock stock (API6) | Rate limit of 300 per user per minute (class normal); a reservation expiry is stretch goal 2 | AT-35 proves the heavy class. Normal class, manual check for the as-built notes: set `RATE_LIMIT_PER_MINUTE=5` in `.env`, run `docker compose up -d`, call `hb mara GET /api/v1/warehouses` six times within a minute (the sixth prints `HTTP/1.1 429`), then restore the default and run `docker compose up -d` again |

## 10. Sprint plan

Four weeks of 12 hours (48 hours). Each week builds only on the weeks before it: week 1 needs nothing; week 2 needs the products, warehouses, auth and `app_user` of week 1; week 3 needs the stock ledger of week 2 and the product prices of week 1; week 4 needs the orders of week 3 and the products of week 1. SQL files are added when their tables are needed (week 1: `010_core.sql`; week 2: `020_stock.sql`; week 3: `030_orders.sql` and `040_audit.sql`; week 4: `050_imports.sql`), so after adding a file always rebuild the database: `docker compose down -v`, then `docker compose up -d --build --wait`.

**Rule when a week slips by more than 3 hours:** drop requirements in this order and record it in your as-built notes: R-26, R-25, R-13, R-21 (orders part), R-19, R-15. Never drop a Must, and never drop R-04.

### Week 1: walking skeleton and catalogue

Requirements done: R-01, R-02 (warehouse create), R-06, R-14 (first part), R-15, R-20, R-21 (products), R-22, R-23, R-27, N-04, N-06.
Deliverables: Compose stack (db, keycloak, api) from one command; `010_core.sql`; the API with `GET /health`, token validation, the policy table, problem details for every error path, products, warehouses and customers (OP-01 to OP-08, OP-15 to OP-18) and a first `openapi.yaml`; tests AT-01 to AT-08.

| # | Step | Hours | How you know it worked |
|---|------|-------|------------------------|
| 1 | Install the tools of 6.1 and create the skeleton (6.2) | 1.0 | `docker --version`, your stack's check command, `git check-ignore .env` prints `.env` |
| 2 | Create `.env.example`, `docker-compose.yml`, `000_roles.sql`, `realm-harbor.json`; run 6.7 | 1.0 | Every "you see" line of 6.7 matches |
| 3 | Write `db/init/010_core.sql` from 7.2; rebuild the database | 1.5 | `docker compose exec -T db psql -U harbor_owner -d harbor -At -c "SELECT count(*) FROM information_schema.tables WHERE table_schema='public'"` prints `4`; `SELECT code FROM warehouse ORDER BY id` prints `MAIN` and `OVERFLOW`; `SELECT has_table_privilege('harbor_app','product','DELETE')` prints `f` |
| 4 | Scaffold the API (6.5): configuration from the environment, JSON logging (8.1), request id and headers, problem details for 404, 405, 400, 413, 415, 422, 500 and 503, `GET /health`; build the container | 2.0 | `docker compose up -d --build --wait` exits 0; `curl -s http://localhost:8110/health` prints `{"status":"ok","database":"up"}`; `curl -s -i http://localhost:8110/nope` shows `404` and `application/problem+json` |
| 5 | Token validation (9.1), the policy table, the `app_user` upsert, the pagination helper (8.1), and OP-06 (warehouse list) as the first protected route | 2.0 | `hb mara GET /api/v1/warehouses` answers 200 with 2 items; `curl -s -i http://localhost:8110/api/v1/warehouses` (no token) answers 401 with `WWW-Authenticate: Bearer` |
| 6 | The rest of products, warehouses and customers (OP-02 to OP-05, OP-07, OP-08, OP-15 to OP-18): validation (8.4), duplicate mapping to 409, role-specific Product, `ETag` and `If-Match` on products | 2.5 | `hb mara POST /api/v1/products ...` 201; the same as `pavel` 403; the same SKU again 409; `hb tomas GET /api/v1/products/1` has no cost key |
| 7 | Write `fixture-core.sql` and `reset.sql` (11.2), tests AT-01 to AT-08 and `openapi.yaml` for OP-01 to OP-08 and OP-15 to OP-18 | 2.0 | Your test command passes; AT-09: `docker compose down -v --remove-orphans --rmi local` and the three label checks print only headers |

Exit criteria: AT-01 to AT-08 pass; AT-09 manual check done; sign in as each of the five users and call `GET /api/v1/products` (200 for all four roles).

### Week 2: stock ledger

Requirements done: R-02, R-03, R-04 (transfers), R-05, R-24. Deliverables: `020_stock.sql`, receipts, adjustments, transfers, stock and movement lists, drift check, tests AT-10 to AT-17.

| # | Step | Hours | How you know it worked |
|---|------|-------|------------------------|
| 1 | Write `db/init/020_stock.sql` from 7.3; rebuild | 1.5 | 6 tables in `public`; `SELECT has_table_privilege('harbor_app','stock_movement','UPDATE')` prints `f`; inserting a `receipt` with `on_hand_delta` -1 as owner fails with `ck_movement_shape` |
| 2 | Write `fixture-stock.sql`, extend `reset.sql` (11.2); load them | 1.0 | `SELECT count(*) FROM stock_level` prints `14` |
| 3 | OP-12 receipt and adjustment (8.6 steps), OP-09 stock list, OP-11 movement list | 3.0 | `hb tomas POST /api/v1/stock-movements '{"type":"receipt","product_id":1,"warehouse_id":1,"quantity":100}'` returns 201 with `stock.on_hand` 112 on the fixture |
| 4 | OP-13 and OP-14 transfers (8.6 steps) | 2.0 | A transfer of 20 gives MAIN 92 and OVERFLOW 23 |
| 5 | OP-10 drift check | 1.0 | Fresh fixture: empty page; after the owner edits one `stock_level` row: one item |
| 6 | Tests AT-10 to AT-17 (50-thread test and forced-failure trigger included); extend `openapi.yaml` | 3.5 | Your test command passes |

Exit criteria: AT-10 to AT-17 pass; the 50-thread transfer test shows exactly 10 successes.

### Week 3: orders and audit

Requirements done: R-04 (reservations), R-07 to R-10, R-14 (object level), R-19, R-21 (orders). Deliverables: `030_orders.sql`, `040_audit.sql`, drafts, confirm, pick, ship, cancel, events, audit log and the audit of price changes, tests AT-18 to AT-27.

| # | Step | Hours | How you know it worked |
|---|------|-------|------------------------|
| 1 | Write `030_orders.sql` (7.4) and `040_audit.sql` (7.5) with the triggers; write `fixture-orders.sql`, extend `reset.sql`; rebuild and load | 2.0 | As owner, `UPDATE sales_order SET status = 'shipped' WHERE id = 4` fails with `order is final`; `SELECT count(*) FROM order_transition` prints `6` |
| 2 | Draft orders: OP-19 to OP-23 with ownership (404) and `If-Match` | 2.5 | `hb ines POST /api/v1/orders ...` 201 draft; `hb sofia GET /api/v1/orders/<id>` 404 |
| 3 | OP-24 confirm and OP-27 cancel with the transaction steps of 8.6, `insufficient-stock` body | 2.5 | Confirm of an order with product 1 x 2 on the fixture: 200, reserved 2; cancel: reserved 0 |
| 4 | OP-25 pick and OP-26 ship | 1.0 | After ship: MAIN on-hand 10, reserved 0 |
| 5 | OP-28 events, audit writes for every action, OP-35, and the price-change audit in OP-05 | 1.5 | `hb mara GET "/api/v1/audit?entity_type=order&entity_id=<id>"` lists the actions |
| 6 | Tests AT-18 to AT-27 (50-thread confirm test included); extend `openapi.yaml` | 2.5 | Your test command passes |

Exit criteria: AT-18 to AT-27 pass; walk one order from draft to shipped with `hb`; a short order returns 409 naming the product; the full state matrix is refused.

### Week 4: reports, CSV, hardening, demo

Requirements done: R-11, R-12, R-13, R-16, R-17, R-18, R-25, R-26, N-01, N-02, N-03, N-05. Deliverables: three reports, CSV import and export, `050_imports.sql`, rate and body limits, load seed, measurements, final `openapi.yaml`, README, as-built notes, demo run.

| # | Step | Hours | How you know it worked |
|---|------|-------|------------------------|
| 1 | OP-29 to OP-31 and tests AT-28 to AT-30 | 2.5 | The numbers of AT-28 to AT-30 match |
| 2 | CSV export (8.8) for OP-09 and the reports, test AT-33 | 1.0 | `hb pavel GET "/api/v1/stock?format=csv"` prints the header line after the BOM |
| 3 | Write `050_imports.sql` (7.6), the sample files (11.2), OP-32 to OP-34, tests AT-31, AT-32, AT-34 | 3.5 | Importing `samples/products-errors.csv` twice gives the numbers of demo step 17 |
| 4 | Rate limits and body limits (8.1), tests AT-35 and AT-36, final `openapi.yaml` | 1.5 | AT-35 and AT-36 pass |
| 5 | `load-seed.sql`, the measurements of 11.3, `EXPLAIN` before and after the index | 2.0 | The counts of 11.2 match; the thresholds of N-01 to N-03 hold |
| 6 | README, as-built notes, threat table with proof (9.5), the demo of 11.4 | 1.5 | The demo runs end to end in 10 minutes or less |

Exit criteria: all 35 automated tests pass in one run (output saved); thresholds N-01 to N-06 met and recorded; the demo script of 11.4 runs without a failure except the three deliberate refusals (steps 3, 10 and 11).

## 11. Verification

### 11.1 How the tests run

- One command per stack, run from `harbor-and-pine` with the stack up (`docker compose up -d --build --wait`):
  - A (Windows PowerShell): `pytest -q tests 2>&1 | Tee-Object -FilePath docs\test-run.txt`; A (macOS, Linux): `pytest -q tests | tee docs/test-run.txt`
  - B: `dotnet test tests --logger "console;verbosity=normal" | tee docs/test-run.txt` (Windows: `| Tee-Object -FilePath docs\test-run.txt`)
  - C (inside `api`): `go test -v ./tests/... | tee ../docs/test-run.txt` (Windows: `| Tee-Object -FilePath ..\docs\test-run.txt`)
- The tests are black box: they call `http://localhost:8110` (override with the environment variable `HARBOR_API_URL`) and fetch tokens from `http://localhost:8180` (override with `HARBOR_KEYCLOAK_URL`) with client `harbor-smoke`; a token is reused for at most 240 s.
- Before each test the test reloads the fixture: `docker compose exec -T db psql -v ON_ERROR_STOP=1 -U harbor_owner -d harbor -f /fixtures/reset.sql` and then the fixture files that exist in the current week (11.2). Tests that need table-owner SQL run it the same way with `-c`.
- A test that needs a fresh heavy rate-limit window waits until 60 s have passed since the previous heavy call of that user (the suite makes at most 8 heavy calls per user in total: `pavel` 8 in AT-04, AT-28, AT-29, AT-30 and AT-33, `mara` 7 in AT-31, AT-32 and AT-34; AT-35 uses `sofia`, who makes 11). `docker compose` finds `docker-compose.yml` by searching the current folder and its parents, so the commands work from `tests`, `api/tests` and the .NET output folder.
- Concurrency tests start 50 threads that wait on one barrier and then call the API in the same moment.
- A test passes only when every Then clause of its row in 4.3 holds. The run fails (non-zero exit code) when one test fails.

### 11.2 Test data

#### Fixture `F`

`F` is the result of running, in this order: `reset.sql`, `fixture-core.sql`, `fixture-stock.sql`, `fixture-orders.sql` (in a week before a file's tables exist, run only the files whose tables exist). All timestamps below are UTC. Every inserted row gets `version` 1 unless stated; ids come from the identity columns in insert order after `reset.sql`.

**`reset.sql`:** one `TRUNCATE ... RESTART IDENTITY CASCADE` and then `INSERT INTO warehouse (code, name) VALUES ('MAIN','Main warehouse'), ('OVERFLOW','Overflow warehouse')`. Tables in the TRUNCATE list: week 1: `warehouse`, `product`, `customer`, `app_user`; add in week 2: `stock_level`, `stock_movement`; add in week 3: `sales_order`, `order_line`, `order_event`, `audit_entry`; add in week 4: `import_job`, `import_row_result`. `order_transition` is never truncated.

**`fixture-core.sql`**

`app_user` (6 rows; `display_name` is first name plus last name of 6.3):

| id | username | email |
|----|----------|-------|
| `a0000000-0000-4000-8000-000000000001` | `mara` | `mara@harbor-and-pine.test` |
| `a0000000-0000-4000-8000-000000000002` | `tomas` | `tomas@harbor-and-pine.test` |
| `a0000000-0000-4000-8000-000000000003` | `ines` | `ines@harbor-and-pine.test` |
| `a0000000-0000-4000-8000-000000000004` | `pavel` | `pavel@harbor-and-pine.test` |
| `a0000000-0000-4000-8000-000000000005` | `sofia` | `sofia@harbor-and-pine.test` |
| `00000000-0000-4000-8000-000000000000` | `fixture` | `fixture@harbor-and-pine.test` (display name `Fixture Loader`) |

`product` (10 rows, `created_at` and `updated_at` 2026-09-01T08:00:00Z):

| id | sku | name | unit | unit_cost_cents | unit_price_cents | reorder_level | active |
|----|-----|------|------|-----------------|------------------|---------------|--------|
| 1 | `TENT-2P` | Trail Tent 2 Person | each | 8000 | 14900 | 5 | true |
| 2 | `TENT-4P` | Family Tent 4 Person | each | 12000 | 21900 | 3 | true |
| 3 | `BAG-0C` | Sleeping Bag 0C | each | 3500 | 7900 | 10 | true |
| 4 | `STOVE-1` | Pocket Stove | each | 1800 | 3990 | 8 | true |
| 5 | `FUEL-230` | Gas Cartridge 230 g | each | 450 | 899 | 40 | true |
| 6 | `LAMP-H` | Headlamp 300 lm | each | 900 | 2490 | 15 | true |
| 7 | `MAT-R` | Sleeping Mat | each | 1500 | 3490 | 10 | true |
| 8 | `BOT-1L` | Water Bottle 1 L | each | 300 | 790 | 30 | true |
| 9 | `ROPE-30` | Rope 30 m | each | 1200 | 2590 | 5 | true |
| 10 | `OLD-TARP` | Old Tarp | each | 1000 | 2000 | 5 | false |

`customer` (2 rows, `created_at` and `updated_at` 2026-09-01T08:00:00Z):

| id | name | email | phone | line1 | line2 | postal_code | city | country |
|----|------|-------|-------|-------|-------|-------------|------|---------|
| 1 | Alpine Outfitters | `alpine@harbor-and-pine.test` | `+49 30 1234567` | Bergstrasse 1 | null | 10115 | Berlin | DE |
| 2 | Birch Trail Shop | `birch@harbor-and-pine.test` | null | Waldweg 22 | null | 80331 | Munich | DE |

Check after this file: `docker compose exec -T db psql -U harbor_owner -d harbor -At -c "SELECT (SELECT count(*) FROM product), (SELECT count(*) FROM customer), (SELECT count(*) FROM warehouse), (SELECT count(*) FROM app_user)"` prints `10|2|2|6`.

**`fixture-stock.sql`:** one `receipt` movement per row of this table, inserted ordered by product then warehouse (so movement ids are 1 to 14), with `reference` `FIXTURE`, `created_by` the fixture user, `created_at` 2026-09-01T08:00:00Z, plus the matching `stock_level` rows (`on_hand` = quantity, `reserved` 0).

| Product | MAIN (1) | OVERFLOW (2) |
|---------|----------|--------------|
| 1 `TENT-2P` | 12 | 3 |
| 2 `TENT-4P` | 2 | no row |
| 3 `BAG-0C` | 10 | no row |
| 4 `STOVE-1` | 25 | 5 |
| 5 `FUEL-230` | 30 | 10 |
| 6 `LAMP-H` | 14 | no row |
| 7 `MAT-R` | 50 | 20 |
| 8 `BOT-1L` | 12 | 12 |
| 9 `ROPE-30` | 8 | no row |
| 10 `OLD-TARP` | no row | no row |

Check: `SELECT (SELECT count(*) FROM stock_level), (SELECT count(*) FROM stock_movement), (SELECT sum(on_hand) FROM stock_level)` prints `14|14|213`.

**`fixture-orders.sql`:** wraps its inserts in `ALTER TABLE order_line DISABLE TRIGGER trg_order_line_guard;` and `ALTER TABLE order_line ENABLE TRIGGER trg_order_line_guard;` (it inserts lines of orders that are already final). Four historical orders, all `created_by` Ines (`a0000000-0000-4000-8000-000000000003`), warehouse 1, with no order events and no movements (the stock levels above are already net of them):

| id | customer | status | version | total_cents | created_at | confirmed_at | picked_at | shipped_at | cancelled_at |
|----|----------|--------|---------|-------------|------------|--------------|-----------|------------|--------------|
| 1 | 1 | shipped | 4 | 41770 | 2026-10-12T10:00:00Z | 2026-10-13T10:00:00Z | 2026-10-14T10:00:00Z | 2026-10-15T10:00:00Z | null |
| 2 | 2 | shipped | 4 | 28860 | 2026-10-25T09:00:00Z | 2026-10-26T09:00:00Z | 2026-10-27T09:00:00Z | 2026-10-28T09:00:00Z | null |
| 3 | 1 | shipped | 4 | 11470 | 2026-10-31T12:00:00Z | 2026-11-01T12:00:00Z | 2026-11-02T12:00:00Z | 2026-11-03T12:00:00Z | null |
| 4 | 2 | cancelled | 3 | 74500 | 2026-11-09T10:00:00Z | 2026-11-10T10:00:00Z | null | null | 2026-11-12T10:00:00Z |

`updated_at` equals the last non-null timestamp of the row. Lines (7 rows):

| Order | Product | Quantity | unit_price_cents |
|-------|---------|----------|------------------|
| 1 | 1 | 2 | 14900 |
| 1 | 4 | 3 | 3990 |
| 2 | 1 | 1 | 14900 |
| 2 | 7 | 4 | 3490 |
| 3 | 4 | 2 | 3990 |
| 3 | 7 | 1 | 3490 |
| 4 | 1 | 5 | 14900 |

Check: `SELECT (SELECT count(*) FROM sales_order), (SELECT count(*) FROM order_line)` prints `4|7`.

Derived expectations used by the acceptance tests: low-stock products (available at or below `reorder_level`, active only): `TENT-4P` 2 of 3, `BAG-0C` 10 of 10, `LAMP-H` 14 of 15, `BOT-1L` 24 of 30, `FUEL-230` 40 of 40 (5 products). Valuation MAIN: 96,000 + 24,000 + 35,000 + 45,000 + 13,500 + 12,600 + 75,000 + 3,600 + 9,600 = 314,300; OVERFLOW: 24,000 + 9,000 + 4,500 + 30,000 + 3,600 = 71,100; total 385,400 cents (3,854.00 EUR). Sales: October 2026 quantity 10, revenue 70,630; November quantity 3, revenue 11,470.

#### Sample CSV files (create exactly as shown in `samples/`)

`samples/products-clean.csv`

```
sku,name,unit,unit_cost_eur,unit_price_eur,reorder_level
CAMP-CHAIR,Folding Camp Chair,each,12.50,24.90,10
CAMP-TABLE,"Table, Folding 80 cm",each,18.00,39.90,5
MUG-STEEL,Steel Mug 350 ml,each,2.10,6.50,25
TARP-3X3,Tarp 3 m by 3 m,each,6.40,14.90,8
LACE-120,Boot Laces 120 cm,pack,0.60,2.50,50
```

Expected first import (empty catalogue): `total_rows` 5, `created_count` 5, others 0. Second import: `unchanged_count` 5.

`samples/products-errors.csv`

```
sku,name,unit,unit_cost_eur,unit_price_eur,reorder_level
CAMP-CHAIR,Folding Camp Chair,each,12.50,24.90,10
CAMP-TABLE,"Table, Folding 80 cm",each,18.00,39.90,5
MUG-STEEL,Steel Mug 350 ml,each,2.10,6.50,25
,Missing SKU Item,each,1.00,2.00,0
TARP-3X3,Tarp 3 m by 3 m,pallet,6.40,14.90,8
LACE-120,Boot Laces 120 cm,pack,0,60,2.50,50
MUG-STEEL,Duplicate Mug,each,2.10,6.50,25
HOOK-S,S Hook,each,0.30,1.20,100
```

Expected on an empty catalogue: `total_rows` 8, `created_count` 4 (rows 2, 3, 4, 9), `rejected_count` 4: row 5 `{"field":"sku","code":"required"}`; row 6 `{"field":"unit","code":"invalid-value"}`; row 7 `{"field":"row","code":"wrong-field-count"}` (7 fields); row 8 `{"field":"sku","code":"duplicate-in-file"}`. Importing it again: `unchanged_count` 4, `rejected_count` 4.

`samples/products-formula.csv`

```
sku,name,unit,unit_cost_eur,unit_price_eur,reorder_level
EVIL-1,"=HYPERLINK(""http://x"")",each,1.00,2.00,0
EVIL-2,+1+1,each,1.00,2.00,0
EVIL-3,@SUM(A1),each,1.00,2.00,0
EVIL-4,-2+3,each,1.00,2.00,0
```

Expected: 4 rows `created`; the names are stored exactly as written.

#### Generated files

`tools/make-import-csv` (your script, in your language) takes a kind and an output path.

- Kind `acceptance` writes 1,000 data records (spreadsheet rows 2 to 1001) for AT-31. A valid row n has `sku` = `IMP-` plus the number n-1 as 4 digits with leading zeros (row 2 is `IMP-0001`), `name` = `Import product ` plus the same 4 digits, `unit` `each`, `unit_cost_eur` `1.00`, `unit_price_eur` `2.50`, `reorder_level` `5`. Seven rows are changed:

| Row | Change | Expected error |
|-----|--------|----------------|
| 14 | `unit_cost_eur` = `12.505` | `unit_cost_eur`, `invalid-format` |
| 65 | `sku` empty | `sku`, `required` |
| 129 | `name` = 201 times the letter `x` | `name`, `too-long` |
| 257 | `unit` = `pallet` | `unit`, `invalid-value` |
| 334 | `unit_price_eur` = `-1.00` | `unit_price_eur`, `invalid-format` |
| 513 | `reorder_level` = `abc` | `reorder_level`, `invalid-format` |
| 1000 | `sku` = `IMP-0001` (the SKU of row 2) | `sku`, `duplicate-in-file` |

- Kind `perf` writes 5,000 valid data records for N-03: `sku` `PERF-00001` to `PERF-05000` (5 digits), `name` `Perf product ` plus the same 5 digits, `unit` `each`, `unit_cost_eur` `1.00`, `unit_price_eur` `2.50`, `reorder_level` `5`.

#### Load seed (`db/fixtures/load-seed.sql`, for N-01 to N-03 only)

Run after `reset.sql` (never together with the fixture): `docker compose exec -T db psql -v ON_ERROR_STOP=1 -U harbor_owner -d harbor -f /fixtures/reset.sql`, then the same with `/fixtures/load-seed.sql`, then `docker compose exec -T db psql -U harbor_owner -d harbor -c "ANALYZE"`. It uses no random numbers: every value below is a formula of the row number, so every learner gets identical data. It also disables `trg_order_line_guard` while it inserts lines and enables it at the end. Write it with `generate_series`; it must finish in under 60 s.

| Data | Rule |
|------|------|
| `app_user` | the six rows of `fixture-core.sql` |
| `product` (20,000) | i = 1 to 20000: `sku` `LP-` plus i as 5 digits; `name` `Load product ` plus i as 5 digits; `unit` `each`; `unit_cost_cents` = 100 + (i x 37 mod 49901); `unit_price_cents` = `unit_cost_cents` x 160 / 100 (integer division); `reorder_level` = i mod 51; `active` false when i mod 20 = 0, otherwise true |
| `customer` (2,000) | i = 1 to 2000: `name` `Load customer ` plus i as 4 digits; `email` `load-` plus i as 4 digits plus `@example.test`; `line1` `1 Test Street`; `postal_code` `10000`; `city` `Testville`; `country` `DE` |
| Receipts (40,000 movements) | every product i and warehouse w in (1, 2): `receipt` of 100 + ((i x 7 + w x 13) mod 400) units, `created_by` the fixture user, `created_at` 2025-01-01T00:00:00Z |
| Orders (30,000) | j = 1 to 30000. `customer_id` = 1 + (j x 17 mod 2000). `warehouse_id` = 2 when j mod 5 = 0, otherwise 1. `created_by` Ines for odd j, Sofia for even j. `created_at` = 2025-01-01T08:00:00Z + (j - 1) x 2102 seconds. Status by range: j 1 to 24,000 `shipped`; 24,001 to 27,000 `cancelled`; 27,001 to 28,500 `confirmed`; 28,501 to 29,500 `picked`; 29,501 to 30,000 `draft`. `confirmed_at` = `created_at` + 1 day, `picked_at` = + 2 days, `shipped_at` = + 3 days, and for cancelled orders `cancelled_at` = + 2 days. `total_cents` = sum of the lines (null for drafts). `version` 1 |
| Lines (90,000) | order j has 1 + (j mod 5) lines; line k (1 to that count) has `product_id` = 1 + ((j x 31 + k x 997) mod 20000), `quantity` = 1 + ((j + k) mod 3), `unit_price_cents` = the product's price (null for drafts) |
| Order movements (169,500) | for every line of a shipped order: `reserve` at `confirmed_at` and `issue` at `shipped_at`; of a cancelled order: `reserve` at `confirmed_at` and `release` at `cancelled_at`; of a confirmed or picked order: `reserve` at `confirmed_at`. `created_by` is the order's creator; draft lines write nothing |
| `stock_level` | after all movements: one row per (`product_id`, `warehouse_id`) with the sums of `on_hand_delta` and `reserved_delta` (so the drift check is empty) |

Check: `docker compose exec -T db psql -U harbor_owner -d harbor -At -c "SELECT (SELECT count(*) FROM product), (SELECT count(*) FROM sales_order), (SELECT count(*) FROM order_line), (SELECT count(*) FROM stock_movement), (SELECT count(*) FROM stock_level)"` prints `20000|30000|90000|209500|40000`. Shipped orders per month are about 1,200 (24,000 orders over 20 months, January 2025 to August 2026).

### 11.3 Measurements (week 4)

For N-01 to N-03 set `RATE_LIMIT_PER_MINUTE=10000` and `RATE_LIMIT_HEAVY_PER_MINUTE=1000` in `.env`, run `docker compose up -d` to apply them, load the seed, and restore the defaults afterwards. Record in `docs/performance.md`: CPU model, RAM, OS, Docker Desktop memory setting and every number below.

| Id | Tool and procedure | Data | Pass |
|----|--------------------|------|------|
| N-01 | A script in your language with one persistent HTTP connection and a `mara` token (refresh after 240 s). Make 20 warm-up calls (not counted), then 200 sequential timed calls: 50 x `GET /api/v1/products?limit=50&offset=<50 x i>` (i = 0 to 49), 50 x `GET /api/v1/products/<1 + 400 x i>`, 50 x `GET /api/v1/stock?warehouse_id=1&limit=50&offset=<50 x i>`, 50 x `GET /api/v1/orders/<1 + 600 x i>`. Time each call from sending the request to reading the last body byte. Sort the 200 times; p95 is the 190th smallest | Load seed | p95 below 250 ms |
| N-02 | Call each report 5 times with `mara`: low-stock (`limit=200`), stock-valuation, sales with `from=2025-01-01&to=2026-08-31` (`limit=200`). Take the largest of the 5 times per report. Plan check: run the SQL of your sales report for `2026-01-01` to `2026-01-31` inside `EXPLAIN (ANALYZE, BUFFERS)` through `psql` | Load seed | Each largest time below 1.5 s; the plan uses `ix_sales_order_shipped_at` (Index Scan or Bitmap Index Scan). If the planner still chooses a sequential scan, run `SET enable_seqscan = off;` in the same session first, record both plans, and the second must use the index |
| N-02 (index proof) | Record the `EXPLAIN (ANALYZE, BUFFERS)` of the same query with `ix_sales_order_shipped_at` dropped and again after `CREATE INDEX` of it | Load seed | Both plans and times saved in `docs/performance.md`; the plan with the index is faster |
| N-03 | `tools/make-import-csv perf samples/perf-5000.csv` (do not commit it), `reset.sql`, then upload it with `curl.exe -s -o NUL -w "%{time_total}\n" -H "Authorization: Bearer $t" -F "file=@samples/perf-5000.csv;type=text/csv" http://localhost:8110/api/v1/imports/products` (Windows; `$t = hbtoken mara`) or `curl -s -o /dev/null -w "%{time_total}\n" ...` (macOS and Linux; `t=$(hbtoken mara)`) | Empty catalogue | Printed seconds below 30; the job shows `created_count` 5000 |
| N-04 | `docker compose down -v`, then time `docker compose up -d --wait db` (Windows: `Measure-Command { docker compose up -d --wait db }`; macOS and Linux: `time docker compose up -d --wait db`), images already downloaded. Then `docker compose config --images` | Empty volume | The up command returns in below 30 s; the image list shows `postgres:17-alpine` and `quay.io/keycloak/keycloak:26.8.2` (and the built API image) |
| N-05 | Run the command of 11.1 | Fixture `F` | Exit code 0 and 35 or more tests reported passed, output in `docs/test-run.txt` |
| N-06 | `git ls-files .env` prints nothing. Then run `git grep -l -e kcadmin_local_only -e harbor_owner_local_only -e harbor_app_local_only` | The repository | The first command prints nothing; the second prints only `.env.example` and, if you quote the values, `README.md` |

### 11.4 Demo script (10 minutes)

Start from nothing: `docker compose down -v`, then `docker compose up -d --build --wait`; paste the `hb` helper (6.6). The clock starts at step 1. Windows users write `curl.exe`, others `curl`. "You see" lists what must appear; ids are those of a fresh database. Steps 3, 10 and 11 are the deliberate refusals.

| # | Story | Input | You see |
|---|-------|-------|---------|
| 1 | S-12 | `curl -s http://localhost:8110/health` | `{"status":"ok","database":"up"}` |
| 2 | S-11 | `hb pavel GET /api/v1/products` | `HTTP/1.1 200 OK` and `{"items":[],"total":0,"limit":50,"offset":0}` |
| 3 | S-11 | `hb pavel POST /api/v1/products '{"sku":"demo-tent","name":"Demo Tent","unit":"each","unit_cost_cents":5000,"unit_price_cents":9900}'` | `HTTP/1.1 403 Forbidden`, content type `application/problem+json`, `type` ending `/forbidden` |
| 4 | S-10 | The same call as `mara` | `HTTP/1.1 201 Created`, `ETag: "1"`, body with `"id":1`, `"sku":"DEMO-TENT"`, `"unit_cost_cents":5000` |
| 5 | S-11 | `hb tomas GET /api/v1/products/1` then `hb pavel GET /api/v1/products/1` | Tomas: 200 and no `unit_cost_cents`, no `margin_cents`. Pavel: both present (`margin_cents` 4900) |
| 6 | S-01 | `hb tomas POST /api/v1/stock-movements '{"type":"receipt","product_id":1,"warehouse_id":1,"quantity":10,"reference":"DN-1001"}'` | 201 and `"stock":{"on_hand":10,"reserved":0,"available":10}` |
| 7 | S-10 | `hb ines POST /api/v1/customers '{"name":"Alpine Outfitters","email":"alpine@example.test","shipping_address":{"line1":"Bergstrasse 1","postal_code":"10115","city":"Berlin","country":"DE"}}'` | 201 and `"id":1` |
| 8 | S-03 | `hb ines POST /api/v1/orders '{"customer_id":1,"warehouse_id":1,"lines":[{"product_id":1,"quantity":4}]}'` then `hb ines POST /api/v1/orders/1/confirm` | First: 201, `"id":1`, `"status":"draft"`. Second: 200, `"status":"confirmed"`, `"total_cents":39600`, line `unit_price_cents` 9900 |
| 9 | S-01 | `hb tomas GET "/api/v1/stock?product_id=1"` | One item: `on_hand` 10, `reserved` 4, `available` 6 |
| 10 | S-04 | `hb ines POST /api/v1/orders '{"customer_id":1,"warehouse_id":1,"lines":[{"product_id":1,"quantity":7}]}'` (id 2) then `hb ines POST /api/v1/orders/2/confirm` | Second call: 409, `type` ending `/insufficient-stock`, `"shortages":[{"product_id":1,"sku":"DEMO-TENT","requested":7,"available":6}]` |
| 11 | S-11 | `hb sofia GET /api/v1/orders/1` | 404 (Ines's order does not exist for Sofia) |
| 12 | S-05 | `hb tomas POST /api/v1/orders/1/pick`, then `.../ship`, then `hb tomas GET "/api/v1/stock?product_id=1"` | 200 `"status":"picked"`; 200 `"status":"shipped"`; stock `on_hand` 6, `reserved` 0, `available` 6 |
| 13 | S-02 | `hb tomas POST /api/v1/transfers '{"product_id":1,"from_warehouse_id":1,"to_warehouse_id":2,"quantity":2}'` then the stock list of step 9 | 201 with two `movement_ids`; stock rows MAIN `on_hand` 4 and OVERFLOW `on_hand` 2 |
| 14 | S-01 | `hb mara GET /api/v1/stock/drift` | `"items":[]` and `"total":0` |
| 15 | S-06 | `hb ines POST /api/v1/orders/2/cancel '{"reason":"Not enough stock"}'` | 200 and `"status":"cancelled"` |
| 16 | S-09, S-03 | `hb mara PATCH /api/v1/products/1 '{"unit_price_cents":10900}' '"1"'`, then `hb ines GET /api/v1/orders/1`, then `hb mara GET "/api/v1/audit?entity_type=product&entity_id=1"` | 200 with `ETag: "2"`; order 1 still `"total_cents":39600`; one entry `product.price_changed` with `old_value` `{"unit_price_cents":9900}` and `new_value` `{"unit_price_cents":10900}` |
| 17 | S-07 | Upload `samples/products-errors.csv` as `mara` (6.6), then `hb mara GET "/api/v1/imports/products/1/rows?outcome=rejected"`, then upload the file again | First: 201 with `created_count` 4, `rejected_count` 4. Rows: 5 `required`, 6 `invalid-value`, 7 `wrong-field-count`, 8 `duplicate-in-file`. Second upload: `unchanged_count` 4, `created_count` 0 |
| 18 | S-08 | `hb pavel GET "/api/v1/reports/stock-valuation?format=csv"` and `hb pavel GET "/api/v1/reports/sales?from=<today>&to=<today>"` with `<today>` the UTC date (Windows: `(Get-Date).ToUniversalTime().ToString('yyyy-MM-dd')`; macOS and Linux: `date -u +%F`) | CSV: header `warehouse_code,sku,product_name,on_hand,unit_cost_eur,value_eur` and rows `MAIN,DEMO-TENT,Demo Tent,4,50.00,200.00` and `OVERFLOW,DEMO-TENT,Demo Tent,2,50.00,100.00`. Sales: one row for `DEMO-TENT` with `quantity` 4 and `revenue_cents` 39600 |
| 19 | S-08 | `hb mara POST /api/v1/products '{"sku":"EVIL-1","name":"=1+1","unit":"each","unit_cost_cents":100,"unit_price_cents":200}'` (id 6), `hb tomas POST /api/v1/stock-movements '{"type":"receipt","product_id":6,"warehouse_id":1,"quantity":1}'`, then `hb pavel GET "/api/v1/stock?product_id=6&format=csv"` | The data line is `EVIL-1,'=1+1,MAIN,1,0,1` (apostrophe in front of the formula) |
| 20 | S-12 | `docker compose down -v --remove-orphans --rmi local`, then the three label commands of 6.8 | Only the three header lines |

## 12. Grading rubric

Score each criterion 1, 3 or 5 by the evidence below. Give 2 or 4 when everything of the lower level holds and at least half of the clauses (separated by semicolons) of the next level hold, rounded up. Weighted score = sum of weight x score / 5. Pass at 60. An oversell seen in the demo caps "Correctness" at 2. Each criterion uses its own evidence; nothing is scored twice.

| Criterion | Weight | Level 1 | Level 3 | Level 5 |
|-----------|--------|---------|---------|---------|
| Correctness of stock and orders | 25 | AT-15 and AT-25 pass; AT-13 or AT-22 does not yet give exactly 10 successes | AT-15, AT-16, AT-19, AT-20, AT-21, AT-25 pass; AT-13 and AT-22 pass at least once | AT-13 to AT-22 and AT-25 pass in three consecutive runs; AT-17 returns an empty drift page after AT-22; the demo (steps 8 to 15) shows the refusal and the cancel |
| Data design | 15 | Every table of section 7 exists with primary and foreign keys | Every CHECK, UNIQUE, index, trigger and grant of section 7 exists under the specified name | Level 3 plus AT-11 passes; for `ck_movement_shape` and `ck_sales_order_status_columns` you show four rejected wrong inserts each; `docs/performance.md` shows an `EXPLAIN` using each index for the query named in section 7 |
| Security and identity | 15 | AT-03 cases (a) to (e) and AT-04 pass | AT-03 (all seven cases), AT-04, AT-05, AT-24, AT-27 pass | Level 3 plus AT-35 passes, N-06 holds, and every threat T-01 to T-15 has its proof (test name or command output) in the README |
| API quality | 10 | AT-08 passes | AT-06, AT-07, AT-08, AT-26 pass and every response has the members of 8.5 | Level 3 plus AT-36 passes and `pip install openapi-spec-validator` followed by `openapi-spec-validator openapi.yaml` reports no error |
| Tests | 10 | At least 10 automated tests pass | All 35 automated tests exist and pass; the output is in `docs/test-run.txt` | Level 3 plus each test reloads the fixture and passes when run alone; three full runs in a row give the same result |
| CSV and reports | 10 | AT-28 and AT-29 pass; `samples/products-clean.csv` imports | AT-28 to AT-32 pass | AT-28 to AT-34 pass and N-02 and N-03 hold |
| Operations | 10 | One command starts the stack and `/health` answers (AT-09 first half) | AT-09 complete including the cleanup proof; images pinned (N-04); `.env.example` complete | Level 3 plus N-01 holds and `docs/performance.md` holds N-01 to N-03 with machine description |
| Docs and demo | 5 | README with the start and stop commands | README with run steps and test command, plus `docs/as-built.md` listing every deviation from this TDD and why | The 20 demo steps of 11.4 run in 10 minutes or less with the stated results; the five diagrams are in `diagrams/` |

## 13. Stretch goals

Ranked easiest to hardest. Each has a "done when" check.

1. **Reuse of the SKU of an inactive product.** Done when `uq_product_sku` is replaced by a partial unique index `uq_product_sku_active` on `sku` where `active`, creating a product with the SKU of an inactive product returns 201, creating one with the SKU of an active product still returns 409 (AT-01), and SKU lookups in the import use active rows only.
2. **Reservation expiry.** Done when a scheduled job in your API cancels `confirmed` orders whose `confirmed_at` is older than 48 hours (event reason `expired`, audit action `order.cancelled`) and a test with `confirmed_at` set to 49 hours ago shows the release.
3. **Cycle count.** Done when `POST /api/v1/stock-counts` with counted quantities per product writes `adjustment` movements for every difference (reason `cycle count`) and a second call with the same counts writes none.
4. **Full-text product search.** Done when a GIN index on a `tsvector` of `name` serves `q`, and `docs/performance.md` compares its p95 with the `LIKE` version on the load seed.
5. **Row-level security.** Done when a `warehouse` user is tied to one warehouse (a Keycloak attribute copied into a session setting) and PostgreSQL row-level security makes `stock_level` rows of other warehouses invisible, proven with a test.
6. **Materialised view for the sales report.** Done when `GET /api/v1/reports/sales` reads a materialised view refreshed after every shipment batch and the maximum staleness (seconds) is measured and written down.
7. **Outbox.** Done when every `order.shipped` writes an `outbox` row in the shipping transaction and a worker appends one JSON line per row to a log file at least once, with a consumer script that ignores a line it has seen.
8. **Idempotency keys.** Done when `POST /api/v1/stock-movements` and `POST /api/v1/transfers` accept an `Idempotency-Key` header (UUID), a repeat with the same key and body returns the original 201 body and header `Idempotent-Replayed: true`, and the same key with another body returns 422.
9. **A small web UI with the authorization code flow and PKCE.** Add this client to `realm-harbor.json` `clients` (and its scopes to `defaultClientScopes`), build a page on port 5173 that signs in with PKCE (S256) and lists products. Done when the page shows the product list for `mara`.

```json
{
  "clientId": "harbor-ui",
  "name": "Harbor web UI",
  "enabled": true,
  "protocol": "openid-connect",
  "publicClient": true,
  "standardFlowEnabled": true,
  "implicitFlowEnabled": false,
  "directAccessGrantsEnabled": false,
  "fullScopeAllowed": true,
  "redirectUris": ["http://localhost:5173/*"],
  "webOrigins": ["http://localhost:5173"],
  "attributes": { "pkce.code.challenge.method": "S256", "post.logout.redirect.uris": "http://localhost:5173/*" },
  "defaultClientScopes": ["basic", "profile", "email", "roles", "harbor-api-audience"],
  "optionalClientScopes": []
}
```

Because the browser then calls the API from another origin, add CORS for `http://localhost:5173` only and extend AT-36 and T-12 accordingly.

## 14. Hints and references

**Common traps**
- Reading a quantity and writing it back in application code: two requests read 10 and both write 6. Lock the `stock_level` row in the same transaction (8.6).
- Locking rows in different orders in two operations: that is how deadlocks start. Always ascending `product_id` (orders) or ascending `warehouse_id` (transfers).
- Updating the order lines after the order is no longer a draft: `trg_order_line_guard` refuses it. Set line prices first, then the status.
- Treating a transfer as one row: it is two movements with one `transfer_id`.
- Sending `status` or `quantity_reserved` in a PATCH: both must be refused (`unknown-field`), not ignored.
- Writing a CSV import that fails silently on a byte order mark, a quoted comma or a line break inside quotes: `products-clean.csv` holds a quoted comma; test the byte order mark and the line break inside quotes with two small files of your own in your unit tests.
- Putting `localhost` in the token issuer check and `keycloak` in the JWKS address inconsistently: the issuer is what the browser or client used (`localhost:8180`); the key address is what the API container can reach (`keycloak:8080`).
- Running the tests against a database that still holds the load seed: reload the fixture first (11.1).

**Code101 lessons to revisit**
- Databases 101: [06 keys and relationships](../../../tutorials/databases/101-zero-to-hero/phase-2-shaping-data/06-keys-and-relationships.md), [07 joining tables](../../../tutorials/databases/101-zero-to-hero/phase-2-shaping-data/07-joining-tables.md), [08 summaries](../../../tutorials/databases/101-zero-to-hero/phase-2-shaping-data/08-summaries.md), [09 good design](../../../tutorials/databases/101-zero-to-hero/phase-3-designing/09-good-design.md), [10 transactions](../../../tutorials/databases/101-zero-to-hero/phase-3-designing/10-transactions.md), [11 indexes and explain](../../../tutorials/databases/101-zero-to-hero/phase-3-designing/11-indexes-and-explain.md).
- Databases 201: [02 constraints, domains and types](../../../tutorials/databases/201-hero-to-super-hero/phase-1-schema-design/02-constraints-domains-and-types.md), [03 plain SQL migrations](../../../tutorials/databases/201-hero-to-super-hero/phase-1-schema-design/03-plain-sql-migrations.md), [07 indexes and explain](../../../tutorials/databases/201-hero-to-super-hero/phase-2-querying/07-indexes-and-explain.md), [10 triggers and auditing](../../../tutorials/databases/201-hero-to-super-hero/phase-3-programmable-database/10-triggers-and-auditing.md), [11 roles, RLS, backup and pooling](../../../tutorials/databases/201-hero-to-super-hero/phase-4-operations-and-security/11-roles-rls-backup-and-pooling.md).
- Docker 101: [04 data that survives](../../../tutorials/docker/101-zero-to-hero/phase-1-containers/04-data-that-survives.md), [05 environment and secrets](../../../tutorials/docker/101-zero-to-hero/phase-2-compose/05-environment-and-secrets.md), [06 networks and compose](../../../tutorials/docker/101-zero-to-hero/phase-2-compose/06-networks-and-compose.md), [07 healthchecks and cleanup](../../../tutorials/docker/101-zero-to-hero/phase-2-compose/07-healthchecks-and-cleanup.md), [08 two-service project](../../../tutorials/docker/101-zero-to-hero/phase-2-compose/08-two-service-project.md); Docker 201: [01 multi-stage builds](../../../tutorials/docker/201-hero-to-super-hero/phase-1-better-images/01-multi-stage-builds.md), [03 non-root and hardening](../../../tutorials/docker/201-hero-to-super-hero/phase-1-better-images/03-non-root-and-hardening.md), [06 secrets and configs](../../../tutorials/docker/201-hero-to-super-hero/phase-2-compose-in-depth/06-secrets-and-configs.md).
- Stack A: Python 101 [08 files](../../../tutorials/python/101-zero-to-hero/phase-2-building-blocks/08-files.md) and [09 handling errors](../../../tutorials/python/101-zero-to-hero/phase-3-real-programs/09-handling-errors.md); Python 201 [08 your first FastAPI service](../../../tutorials/python/201-hero-to-super-hero/phase-3-apis-and-data/08-your-first-fastapi-service.md), [09 SQLAlchemy and stored procedures](../../../tutorials/python/201-hero-to-super-hero/phase-3-apis-and-data/09-sqlalchemy-and-stored-procedures.md), [10 authentication basics](../../../tutorials/python/201-hero-to-super-hero/phase-3-apis-and-data/10-authentication-basics.md), [11 testing](../../../tutorials/python/201-hero-to-super-hero/phase-4-quality/11-testing-and-notes-api.md).
- Stack B: C# 101 [08 files](../../../tutorials/csharp/101-zero-to-hero/phase-2-building-blocks/08-files.md) and [09 handling errors](../../../tutorials/csharp/101-zero-to-hero/phase-3-real-programs/09-handling-errors.md); C# 201 [06 DTOs, validation, Result and ProblemDetails](../../../tutorials/csharp/201-hero-to-super-hero/phase-2-web-apis/06-dtos-validation-result-problemdetails.md), [08 EF Core and Postgres](../../../tutorials/csharp/201-hero-to-super-hero/phase-3-data/08-ef-core-and-postgres.md), [09 stored procedures and raw SQL](../../../tutorials/csharp/201-hero-to-super-hero/phase-3-data/09-stored-procedures-and-raw-sql.md), [10 JWT authentication and authorization](../../../tutorials/csharp/201-hero-to-super-hero/phase-4-security-and-quality/10-jwt-authentication-and-authorization.md), [11 testing](../../../tutorials/csharp/201-hero-to-super-hero/phase-4-security-and-quality/11-testing-and-notes-api.md).
- Stack C: Go 101 [08 files](../../../tutorials/go/101-zero-to-hero/phase-2-building-blocks/08-files.md) and [09 errors](../../../tutorials/go/101-zero-to-hero/phase-3-real-programs/09-errors.md); Go 201 [05 net/http server](../../../tutorials/go/201-hero-to-super-hero/phase-2-http-and-json/05-net-http-server.md), [06 JSON DTOs and problems](../../../tutorials/go/201-hero-to-super-hero/phase-2-http-and-json/06-json-dtos-and-problems.md), [08 Postgres with pgx](../../../tutorials/go/201-hero-to-super-hero/phase-3-data-and-security/08-postgres-with-pgx.md), [09 auth middleware and JWT](../../../tutorials/go/201-hero-to-super-hero/phase-3-data-and-security/09-auth-middleware-jwt.md), [10 testing](../../../tutorials/go/201-hero-to-super-hero/phase-4-quality-and-ship/10-testing-and-notes-api.md).

**Official references**
- OWASP API Security Top 10 (2023): https://api-security.owasp.org/editions/2023/en/0x11-t10/
- RFC 9457 Problem Details: https://www.rfc-editor.org/info/rfc9457 · RFC 9110 HTTP semantics (`ETag`, `If-Match`, 412): https://www.rfc-editor.org/info/rfc9110 · RFC 6585 (428): https://www.rfc-editor.org/info/rfc6585
- RFC 7519 JWT: https://www.rfc-editor.org/info/rfc7519 · RFC 9700 OAuth 2.0 Security BCP: https://www.rfc-editor.org/info/rfc9700 · RFC 7636 PKCE: https://www.rfc-editor.org/info/rfc7636
- RFC 4180 CSV: https://www.rfc-editor.org/info/rfc4180
- Keycloak realm import: https://www.keycloak.org/server/importExport · securing applications: https://www.keycloak.org/securing-apps/overview
- PostgreSQL 17: explicit locking https://www.postgresql.org/docs/17/explicit-locking.html, transaction isolation https://www.postgresql.org/docs/17/transaction-iso.html, constraints https://www.postgresql.org/docs/17/ddl-constraints.html, triggers https://www.postgresql.org/docs/17/sql-createtrigger.html, psql `\getenv` https://www.postgresql.org/docs/17/app-psql.html
- Docker Compose file reference: https://docs.docker.com/reference/compose-file/
- FastAPI https://fastapi.tiangolo.com/ · ASP.NET Core minimal APIs https://learn.microsoft.com/en-us/aspnet/core/fundamentals/apis?view=aspnetcore-11.0 · Go `net/http` https://pkg.go.dev/net/http

## 15. Deliverables checklist

- [ ] Git repository with a `README.md`: what it is, how to start and stop, how to run the tests, how to run the demo
- [ ] `openapi.yaml` (OpenAPI 3.1) that passes AT-36
- [ ] `db/init/000_roles.sql` to `050_imports.sql`, `db/fixtures/reset.sql`, `fixture-core.sql`, `fixture-stock.sql`, `fixture-orders.sql`, `load-seed.sql` (the seed is a script, never a committed data dump)
- [ ] `docker-compose.yml`, `api/Dockerfile`, `api/.dockerignore`, `.env.example`, `.gitignore`, `keycloak/realm-harbor.json`
- [ ] The five diagrams of this capstone copied from `capstones/_practice/P01-inventory-and-orders/diagrams` into `diagrams/`, corrected where your as-built design differs
- [ ] The 35 automated tests and `docs/test-run.txt` (one passing run)
- [ ] `docs/performance.md`: N-01 to N-03 numbers, machine description, `EXPLAIN` with and without `ix_sales_order_shipped_at`
- [ ] `docs/as-built.md`: every place you deviated from this TDD, and why; the requirements you dropped under the slip rule of section 10
- [ ] Threat table T-01 to T-15 with the proof of each (test name or command output) in the README
- [ ] `samples/products-clean.csv`, `products-errors.csv`, `products-formula.csv` and `tools/make-import-csv`
- [ ] A recording or terminal log of the demo of 11.4 and the cleanup proof of 6.8

## Glossary

| Term | Meaning |
|------|---------|
| Ledger, movement | The append-only table `stock_movement`; one row per change of stock |
| On-hand, reserved, available | Units physically in a warehouse; units promised to confirmed or picked orders; on-hand minus reserved |
| Fulfilment warehouse | The warehouse an order draws stock from (`sales_order.warehouse_id`) |
| Drift | A `stock_level` row that differs from the sums of the ledger |
| SKU | Stock keeping unit: the unique product code |
| Fixture | The small deterministic data set `F` that tests load; the load seed is the large one |
| Walking skeleton | The thinnest end-to-end version that runs: start, health, sign in, one route |
| ETag, `If-Match` | HTTP headers that carry a version so a stale edit is refused (optimistic concurrency) |
| Problem details | RFC 9457 JSON error format with `type`, `title`, `status`, `detail` |
| JWT, JWKS | A signed access token; the published public keys that verify its signature |
| OIDC, PKCE | OpenID Connect sign-in on top of OAuth 2.0; the extra proof (S256) a browser or mobile app sends with the authorization code flow |
| RS256 | JWT signature algorithm with an RSA key pair (SHA-256) |
| Role-based access | Permission decided by the realm role in the token |
| BOLA | Broken object level authorisation: reaching another user's object by its id |
| Trigger | A function the database runs automatically before or after a row change |
| Advisory lock | A named lock the application asks PostgreSQL for (used so only one import runs) |
| Idempotent | Doing it twice has the same result as doing it once |
| CSV formula injection | A spreadsheet cell starting with `=`, `+`, `-` or `@` that Excel or Sheets runs as a formula |
| BOM, CRLF | Byte order mark (three bytes at the start of a UTF-8 file); carriage return plus line feed line ending |
| p95 (nearest rank) | The value at position ceil(0.95 x n) of the sorted list; for 200 measurements the 190th |
| MoSCoW | Must, Should, Could priority labels |
| UTC | Coordinated Universal Time, the only time zone used here |
| Cents | One hundredth of a euro; all money is stored as integer cents |
| `EXPLAIN` | PostgreSQL command that shows the execution plan of a query |

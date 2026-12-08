# Practice capstones (TDD only, no source code)

Each project is a complete **Technical Design Document** (TDD): client brief, decisions already made, setup, requirements with numbered acceptance
tests, architecture, the full data model, every interface, security, a sprint plan with hours per week, verification, a traceability matrix,
a grading rubric, stretch goals, pitfalls and a deliverables checklist. **There is no solution code.** You build it yourself in a 1 to 3 month sprint,
split into weekly phases that each end with something you can demo. Use the Code101 lessons linked inside each TDD as your reference.

| Id | Project | Sprint | Level | Main skills |
|----|---------|--------|-------|-------------|
| [P01](P01-inventory-and-orders/TDD.md) | Inventory and orders back office (API only; a small web UI is stretch goal 9) | 4 weeks, 48 h | 201 | relational design with real constraints, stock ledger, order state machine, oversell prevention with row locks, CSV import and reports, Keycloak roles |
| [P02](P02-booking-and-scheduling/TDD.md) | Booking and scheduling (API and worker; a calendar web page is stretch goal 2) | 4 weeks, 48 h | 201 | exclusion constraints against double booking, UTC and time zones with daylight saving, slot generation, holds, reminders by two workers |
| [P03](P03-team-chat-and-notifications/TDD.md) | Team chat and notifications | 6 weeks, 72 h | 201 to 301 | WebSockets only (no SSE, no SignalR), one-time socket ticket, gapless per-channel sequence, keyset pagination, unread counts, presence, rate limits, two instances |
| [P04](P04-offline-first-field-service/TDD.md) | Offline-first field-service mobile app (Flutter on Android, ASP.NET Core server) | 8 weeks, 112 h | 301 | local encrypted database, durable sync queue, conflicts, WorkManager background sync, resumable photo upload, OIDC with PKCE |
| [P05](P05-multi-tenant-saas-billing/TDD.md) | Multi-tenant SaaS billing | 8 weeks, 88 h | 301 | tenant isolation with row-level security and an attack suite, subscriptions and proration, metered billing, signed idempotent webhooks, audit log |
| [P06](P06-document-search-and-rag/TDD.md) | Document search and RAG (embedding model + pgvector, Python only) | 8 weeks, 96 h | 301 | ingestion pipeline, embeddings and HNSW, hybrid search, cited answers and refusal, evaluation with a gold set, prompt injection |
| [P07](P07-event-driven-order-processing/TDD.md) | Event-driven order processing (microservices) | 12 weeks, 132 h | 301 | RabbitMQ, outbox and inbox, choreographed saga with a deadline, CQRS read model, OpenTelemetry, resilience policy, chaos drills, contract tests |
| [P08](P08-iot-telemetry-dashboard/TDD.md) | IoT telemetry dashboard | 8 weeks, 90 h | 301 | MQTT ingestion, partitioned time series, rollups and retention, alert engine, backpressure and load shedding, server-sent events |
| [P09](P09-cpp-desktop-app/TDD.md) | C++ desktop application (Windows 11 only) | 6 weeks, 72 h | 201 to 301 | RAII, CMake presets and vcpkg, SQLite with FTS5, threads, Dear ImGui + SDL3, AddressSanitizer, NSIS installer |
| [P10](P10-c-systems-utility/TDD.md) | C systems utility with a desktop front end (Windows, WSL for the sanitizer runs) | 4 weeks, 40 h | 201 | ownership and allocators, a binary archive format, a portability layer, SDL3 window, ASan and UBSan, `/analyze` |

The sprint length, hours and level above are the values in each TDD's header table; if they ever differ, the header table wins.

## What each TDD contains

- **Decisions already made:** every open choice is decided with a one-sentence reason, so you never have to guess; your ADRs record the reasoning and your measured evidence.
- **Setup:** the tools to install with exact versions, the check command and expected output for each, the repository layout, the configuration files with the commands to use them, and the cleanup commands.
- **Requirements and acceptance tests:** numbered requirements and non-functional requirements, each tied to numbered acceptance tests written as given, when, then with exact numbers (each TDD defines its own id prefixes, for example `R-xx`, `N-xx` and `AT-xx`).
- **Architecture:** components, ownership, ports and the draw.io diagrams (see below).
- **Full data model:** every table, column, type, key, index, constraint and the seed data.
- **Interfaces:** every route, message or command with its fields, rules, status codes and error format.
- **Security and identity:** what is protected, who may do what, and the threats with their controls.
- **Sprint plan:** week by week, hours, deliverables and an exit check that ends in a demo.
- **Verification and traceability matrix:** the tools to write, what to measure, and a matrix that maps each requirement to its story, operation, data, acceptance tests and week.
- **Grading rubric, stretch goals, pitfalls and a deliverables checklist.**

## Diagrams

Each project folder has a `diagrams` folder with draw.io files (`01-context.drawio`, `02-containers.drawio` and so on). The TDD describes each diagram in words ("How to read it"), so the document is complete without them.
To open one, use the VS Code extension **Draw.io Integration** (id `hediet.vscode-drawio`; install with `code --install-extension hediet.vscode-drawio`) or drag the file onto <https://app.diagrams.net>.

## How to use a practice capstone

1. Read the whole TDD first (the Decisions, then the Setup), then choose the stack it offers (some TDDs fix one stack).
2. Copy the sprint plan into your own tracker and work week by week; each week ends with a demo against the exit criteria.
3. Check yourself with the rubric at the end and try the stretch goals.
4. Keep the lessons referenced in the hints nearby; the TDD names the lessons it expects you to have finished.

Docker, where used, is temporary: start it for your work and remove it afterwards (`docker compose down -v`).
Host ports differ between projects; check the TDD you chose and stop one project before starting another.

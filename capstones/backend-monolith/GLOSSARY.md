# Glossary: backend-monolith

Plain-language definitions for the modular monolith capstone. Terms from the C# track, the platform capstone and [backend-dotnet](../backend-dotnet/GLOSSARY.md) (endpoint, REPR, problem details, middleware, dependency injection, database first) are not repeated.

| Term | Meaning | Chapter |
|------|---------|---------|
| Monolith | One program that is built, tested and deployed as a single unit. | 01 |
| Modular monolith | A monolith whose inside is split into modules with strict boundaries, so it can be understood, changed and later cut apart one module at a time. | 01 |
| Module | A part of the system that owns its data and its rules and shows one small public face to the others (here: `Identity`, `Teams`, `Tasks`, `Notifications`). | 01 |
| Contracts assembly | A small project that holds only what other modules may use of a module: interfaces, request and response records, event types. | 01 |
| Internal | The C# access level that hides a type from every other project. Most types of a module are `internal`. | 01 |
| Architecture test | An automated test that reads the compiled projects and fails if a rule is broken (for example, Teams referencing the internals of Tasks). | 01 |
| NetArchTest | The library the architecture tests use to ask questions such as "which types depend on this namespace?". | 01 |
| Host | The one project that starts the process: it builds the pipeline, registers every module and contains no business rules. | 01 |
| Composition root | The single place where all parts are wired together (`Program.cs` and the module `Add...` methods). | 01 |
| Building blocks | Small shared technical helpers (problem details, ETags, paging, outbox) that know nothing about the domain. | 01 |
| Shared kernel | The tiny set of types every module may share (ids, the audit event). Kept as small as possible because everything in it couples all modules. | 01 |
| Schema (PostgreSQL) | A named folder of tables inside one database. Here each module has its own (`identity`, `teams`, `tasks`, `notifications`). | 02 |
| Data ownership | The rule that only the owning module reads and writes its tables; others ask through its contract. | 02 |
| Database role / grants | The permissions of a database user. The API runs as `tasks_app` with only the rights it needs; migrations run as an admin. | 02 |
| Migration | A numbered SQL file that moves the schema one step forward and is applied exactly once. | 02 |
| Advisory lock | A PostgreSQL lock with a number you choose, used so only one process runs the migrations at a time. | 02 |
| Seed data | Example rows loaded by a migration so the API has something to show. | 02 |
| Idempotency key | A header (`Idempotency-Key`) that lets a client repeat a create request safely: the same key returns the first answer. | 03 |
| ETag | A short label for one version of a resource, sent in a response header. | 03 |
| If-Match | A request header that says "only change this if its ETag is still this one"; otherwise the server answers 412. | 03 |
| Optimistic concurrency | Letting several people edit and rejecting a write based on stale data, instead of locking the row while someone thinks. | 03 |
| Concurrency token | A column (`version`) EF Core adds to the `WHERE` of every update so a stale write changes zero rows. | 03 |
| JSON Merge Patch | A way to change part of a document by sending only the changed fields (RFC 7386); `null` clears a field. | 03 |
| Keyset (cursor) pagination | Paging by "give me the items after this one" using sort values, which stays stable while rows are added. | 03 |
| JWT | A signed token (JSON Web Token) the client sends as `Authorization: Bearer ...`; it carries who the user is and their roles. | 04 |
| Issuer / audience | Who created the token and who it is meant for; the API rejects tokens with other values. | 04 |
| Claim | One fact inside a token (for example `sub`, `realm_access.roles`). | 04 |
| Policy | A named authorization rule (for example "needs scope `tasks:write`"). | 04 |
| Team scoping | Letting a user touch only the teams they belong to; non-members get 404, members with too little power get 403. | 04 |
| Domain event | A fact that happened in the business ("task assigned"), named in the past tense. | 05 |
| Integration event | A domain event whose shape and name are a stable contract between modules (`tasks.task-assigned.v1`). | 05 |
| Transactional outbox | Saving the event in the same database transaction as the change, then delivering it afterwards; no lost and no phantom events. | 05 |
| Dispatcher | The background service that reads pending outbox rows and hands them to the handlers. | 05 |
| Inbox (processed messages) | A table of event ids a module has already handled, so a repeated delivery does nothing. | 05 |
| At-least-once delivery | Every event is delivered one or more times; handlers must therefore be idempotent. | 05 |
| Backoff / dead letter | Waiting longer after each failure; after the last attempt the message is parked for a person to look at. | 05 |
| Audit trail | An append-only record of who changed what and when; here written by the Notifications module from events. | 05 |
| Eventual consistency | Two places agree after a short delay, not at the same instant. | 05 |
| Read-your-writes | After you write, your next read shows your write. The audit endpoint drains the outbox first to give this. | 05 |
| Structured log | A log line made of named fields (JSON) instead of free text, so it can be searched. | 06 |
| Correlation id | One id attached to every log line and response of a request (`X-Request-Id`) so you can follow it. | 06 |
| Trace / span | A trace is the path of one request; a span is one timed step in it. | 06 |
| OpenTelemetry | The vendor-neutral standard and libraries for traces, metrics and logs. | 06 |
| OTLP | The protocol OpenTelemetry uses to send telemetry to a collector or Jaeger. | 06 |
| Health endpoint | A URL that says whether the process is alive (`/health/live`) and ready to serve (`/health/ready`). | 06 |
| Multi-stage image | A Dockerfile that builds in a big image and copies only the result into a small one. | 06 |
| Seam | A place where a system can be cut apart with little damage; the contracts and events of a module. | 06 |
| Strangler | Extracting one module at a time behind the same public address until the old code can be removed. | 06 |
| Coupling metric | A number that says how entangled two parts are (for example, how many types of A use types of B). | 06 |

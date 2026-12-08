# Learning path: Backend

Goal: build the Tasks and Teams API in one language, then pass the shared conformance script. **Choose one language** (Python, C#, Go or Rust) and follow the steps in order. Tick each box as you finish.

Lessons carry a draft notice (written, not yet run); see [START-HERE](../START-HERE.md#how-to-read-the-draft-notice) and [VERIFIED](../VERIFIED.md). Set up your machine with [SETUP](../SETUP.md).

## Time estimate

First-timer estimate, summed from the front-matter times of the real lesson files (ranges are the low and high end of the lessons' own ranges). The shared lessons are the same for every language: 4 primers (2 h 55 min), Databases 101 (12 lessons, 6 h 10 min), Docker 101 (8 lessons, 5 h 45 min), Databases 201 (11 lessons, 10 h 15 min), Docker 201 lessons 01 to 07 (7 lessons, 3 h 50 min) and the 4 platform chapters (5 h). Together that is 46 lessons and about 34 hours.

| Language | 101 + 201 lessons | Language time | Shared lessons | Backend capstone | Total |
|----------|-------------------|---------------|----------------|------------------|-------|
| Python | 12 + 11 = 23 | about 24 h 35 min | 46 lessons, about 34 h | 5 chapters, about 8 h 15 min | 74 lessons, about 67 h |
| C# (ASP.NET Core) | 12 + 11 = 23 | about 22 to 26 h | 46 lessons, about 34 h | 5 chapters, 8 h | 74 lessons, about 64 to 68 h |
| Go | 12 + 10 = 22 | about 18 h 25 min | 46 lessons, about 34 h | 7 chapters, 12 h | 75 lessons, about 64 h |
| Rust | 12 + 10 = 22 | about 18 to 22 h | 46 lessons, about 34 h | 5 chapters, about 8 h 15 min | 73 lessons, about 60 to 64 h |

Optional 301 (Step 10), not counted above: Python 9 lessons (13 h 35 min), C# 10 lessons (12 h 40 min to 16 h 20 min), Go 9 lessons (13 h 15 min), Rust 9 lessons (10 h 35 min to 13 h 35 min), Databases 301 10 lessons (16 h 30 min), Docker 301 9 lessons (14 h 5 min). Docker 201 lessons 08 to 10 (2 h) are also optional and not counted.

## Step 1: Git primer

- [ ] [Git and GitHub](../../capstones/platform/tutorials/phase-0-primers/01-git-and-github.md)

## Step 2: Language 101 (pick one)

### Python 101

- [ ] [01 Hello Python](../../tutorials/python/101-zero-to-hero/phase-1-foundations/01-hello-python.md)
- [ ] [02 Variables and types](../../tutorials/python/101-zero-to-hero/phase-1-foundations/02-variables-and-types.md)
- [ ] [03 Input and math](../../tutorials/python/101-zero-to-hero/phase-1-foundations/03-input-and-math.md)
- [ ] [04 Making decisions](../../tutorials/python/101-zero-to-hero/phase-1-foundations/04-making-decisions.md)
- [ ] [05 Loops](../../tutorials/python/101-zero-to-hero/phase-2-building-blocks/05-loops.md)
- [ ] [06 Functions](../../tutorials/python/101-zero-to-hero/phase-2-building-blocks/06-functions.md)
- [ ] [07 Lists and dictionaries](../../tutorials/python/101-zero-to-hero/phase-2-building-blocks/07-lists-and-dictionaries.md)
- [ ] [08 Files](../../tutorials/python/101-zero-to-hero/phase-2-building-blocks/08-files.md)
- [ ] [09 Handling errors](../../tutorials/python/101-zero-to-hero/phase-3-real-programs/09-handling-errors.md)
- [ ] [10 Modules and packages](../../tutorials/python/101-zero-to-hero/phase-3-real-programs/10-modules-and-packages.md)
- [ ] [11 Classes basics](../../tutorials/python/101-zero-to-hero/phase-3-real-programs/11-classes-basics.md)
- [ ] [12 Expense tracker](../../tutorials/python/101-zero-to-hero/phase-3-real-programs/12-expense-tracker.md)

### C# 101

- [ ] [01 Hello C#](../../tutorials/csharp/101-zero-to-hero/phase-1-foundations/01-hello-csharp.md)
- [ ] [02 Variables and types](../../tutorials/csharp/101-zero-to-hero/phase-1-foundations/02-variables-and-types.md)
- [ ] [03 Input and math](../../tutorials/csharp/101-zero-to-hero/phase-1-foundations/03-input-and-math.md)
- [ ] [04 Making decisions](../../tutorials/csharp/101-zero-to-hero/phase-1-foundations/04-making-decisions.md)
- [ ] [05 Loops](../../tutorials/csharp/101-zero-to-hero/phase-2-building-blocks/05-loops.md)
- [ ] [06 Methods](../../tutorials/csharp/101-zero-to-hero/phase-2-building-blocks/06-methods.md)
- [ ] [07 Arrays, lists and dictionaries](../../tutorials/csharp/101-zero-to-hero/phase-2-building-blocks/07-arrays-lists-and-dictionaries.md)
- [ ] [08 Files](../../tutorials/csharp/101-zero-to-hero/phase-2-building-blocks/08-files.md)
- [ ] [09 Handling errors](../../tutorials/csharp/101-zero-to-hero/phase-3-real-programs/09-handling-errors.md)
- [ ] [10 Classes and objects](../../tutorials/csharp/101-zero-to-hero/phase-3-real-programs/10-classes-and-objects.md)
- [ ] [11 Null safety and records](../../tutorials/csharp/101-zero-to-hero/phase-3-real-programs/11-null-safety-and-records.md)
- [ ] [12 Expense tracker](../../tutorials/csharp/101-zero-to-hero/phase-3-real-programs/12-expense-tracker.md)

### Go 101

- [ ] [01 Hello Go](../../tutorials/go/101-zero-to-hero/phase-1-foundations/01-hello-go.md)
- [ ] [02 Variables and types](../../tutorials/go/101-zero-to-hero/phase-1-foundations/02-variables-and-types.md)
- [ ] [03 Input and math](../../tutorials/go/101-zero-to-hero/phase-1-foundations/03-input-and-math.md)
- [ ] [04 Making decisions](../../tutorials/go/101-zero-to-hero/phase-1-foundations/04-making-decisions.md)
- [ ] [05 Loops](../../tutorials/go/101-zero-to-hero/phase-2-building-blocks/05-loops.md)
- [ ] [06 Functions](../../tutorials/go/101-zero-to-hero/phase-2-building-blocks/06-functions.md)
- [ ] [07 Slices and maps](../../tutorials/go/101-zero-to-hero/phase-2-building-blocks/07-slices-and-maps.md)
- [ ] [08 Files](../../tutorials/go/101-zero-to-hero/phase-2-building-blocks/08-files.md)
- [ ] [09 Errors](../../tutorials/go/101-zero-to-hero/phase-3-real-programs/09-errors.md)
- [ ] [10 Structs and methods](../../tutorials/go/101-zero-to-hero/phase-3-real-programs/10-structs-and-methods.md)
- [ ] [11 Interfaces and packages](../../tutorials/go/101-zero-to-hero/phase-3-real-programs/11-interfaces-and-packages.md)
- [ ] [12 Expense tracker](../../tutorials/go/101-zero-to-hero/phase-3-real-programs/12-expense-tracker.md)

### Rust 101

- [ ] [01 Hello Rust](../../tutorials/rust/101-zero-to-hero/phase-1-foundations/01-hello-rust.md)
- [ ] [02 Variables and types](../../tutorials/rust/101-zero-to-hero/phase-1-foundations/02-variables-and-types.md)
- [ ] [03 Input and math](../../tutorials/rust/101-zero-to-hero/phase-1-foundations/03-input-and-math.md)
- [ ] [04 Making decisions](../../tutorials/rust/101-zero-to-hero/phase-1-foundations/04-making-decisions.md)
- [ ] [05 Loops](../../tutorials/rust/101-zero-to-hero/phase-2-building-blocks/05-loops.md)
- [ ] [06 Functions](../../tutorials/rust/101-zero-to-hero/phase-2-building-blocks/06-functions.md)
- [ ] [07 Vectors and hashmaps](../../tutorials/rust/101-zero-to-hero/phase-2-building-blocks/07-vectors-and-hashmaps.md)
- [ ] [08 Files](../../tutorials/rust/101-zero-to-hero/phase-2-building-blocks/08-files.md)
- [ ] [09 Handling errors](../../tutorials/rust/101-zero-to-hero/phase-3-real-programs/09-handling-errors.md)
- [ ] [10 Ownership and borrowing](../../tutorials/rust/101-zero-to-hero/phase-3-real-programs/10-ownership-and-borrowing.md)
- [ ] [11 Structs, enums and impl](../../tutorials/rust/101-zero-to-hero/phase-3-real-programs/11-structs-enums-and-impl.md)
- [ ] [12 Expense tracker](../../tutorials/rust/101-zero-to-hero/phase-3-real-programs/12-expense-tracker.md)

## Step 3: Databases 101

- [ ] [01 What a database is](../../tutorials/databases/101-zero-to-hero/phase-1-first-queries/01-what-a-database-is.md)
- [ ] [02 Connect with a tool](../../tutorials/databases/101-zero-to-hero/phase-1-first-queries/02-connect-with-a-tool.md)
- [ ] [03 Tables and data types](../../tutorials/databases/101-zero-to-hero/phase-1-first-queries/03-tables-and-data-types.md)
- [ ] [04 Reading data](../../tutorials/databases/101-zero-to-hero/phase-1-first-queries/04-reading-data.md)
- [ ] [05 Changing data](../../tutorials/databases/101-zero-to-hero/phase-2-shaping-data/05-changing-data.md)
- [ ] [06 Keys and relationships](../../tutorials/databases/101-zero-to-hero/phase-2-shaping-data/06-keys-and-relationships.md)
- [ ] [07 Joining tables](../../tutorials/databases/101-zero-to-hero/phase-2-shaping-data/07-joining-tables.md)
- [ ] [08 Summaries](../../tutorials/databases/101-zero-to-hero/phase-2-shaping-data/08-summaries.md)
- [ ] [09 Good design](../../tutorials/databases/101-zero-to-hero/phase-3-designing/09-good-design.md)
- [ ] [10 Transactions](../../tutorials/databases/101-zero-to-hero/phase-3-designing/10-transactions.md)
- [ ] [11 Indexes and EXPLAIN](../../tutorials/databases/101-zero-to-hero/phase-3-designing/11-indexes-and-explain.md)
- [ ] [12 Library project](../../tutorials/databases/101-zero-to-hero/phase-3-designing/12-library-project.md)

## Step 4: Docker 101

- [ ] [01 What is a container](../../tutorials/docker/101-zero-to-hero/phase-1-containers/01-what-is-a-container.md)
- [ ] [02 Images and containers](../../tutorials/docker/101-zero-to-hero/phase-1-containers/02-images-and-containers.md)
- [ ] [03 Your first Dockerfile](../../tutorials/docker/101-zero-to-hero/phase-1-containers/03-your-first-dockerfile.md)
- [ ] [04 Data that survives](../../tutorials/docker/101-zero-to-hero/phase-1-containers/04-data-that-survives.md)
- [ ] [05 Environment and secrets](../../tutorials/docker/101-zero-to-hero/phase-2-compose/05-environment-and-secrets.md)
- [ ] [06 Networks and Compose](../../tutorials/docker/101-zero-to-hero/phase-2-compose/06-networks-and-compose.md)
- [ ] [07 Healthchecks and cleanup](../../tutorials/docker/101-zero-to-hero/phase-2-compose/07-healthchecks-and-cleanup.md)
- [ ] [08 Two-service project](../../tutorials/docker/101-zero-to-hero/phase-2-compose/08-two-service-project.md)

## Step 5: Language 201 (the same language as step 2)

### Python 201

- [ ] [01 Classes in depth](../../tutorials/python/201-hero-to-super-hero/phase-1-core-skills/01-classes-in-depth.md)
- [ ] [02 Type hints and mypy](../../tutorials/python/201-hero-to-super-hero/phase-1-core-skills/02-type-hints-and-mypy.md)
- [ ] [03 Iterators and generators](../../tutorials/python/201-hero-to-super-hero/phase-1-core-skills/03-iterators-and-generators.md)
- [ ] [04 Decorators and context managers](../../tutorials/python/201-hero-to-super-hero/phase-1-core-skills/04-decorators-and-context-managers.md)
- [ ] [05 Async and asyncio](../../tutorials/python/201-hero-to-super-hero/phase-2-concurrency-and-packaging/05-async-and-asyncio.md)
- [ ] [06 Packaging with uv](../../tutorials/python/201-hero-to-super-hero/phase-2-concurrency-and-packaging/06-packaging-with-uv.md)
- [ ] [07 Logging, configuration and secrets](../../tutorials/python/201-hero-to-super-hero/phase-2-concurrency-and-packaging/07-logging-configuration-and-secrets.md)
- [ ] [08 Your first FastAPI service](../../tutorials/python/201-hero-to-super-hero/phase-3-apis-and-data/08-your-first-fastapi-service.md)
- [ ] [09 SQLAlchemy and stored procedures](../../tutorials/python/201-hero-to-super-hero/phase-3-apis-and-data/09-sqlalchemy-and-stored-procedures.md)
- [ ] [10 Authentication basics](../../tutorials/python/201-hero-to-super-hero/phase-3-apis-and-data/10-authentication-basics.md)
- [ ] [11 Testing and notes API](../../tutorials/python/201-hero-to-super-hero/phase-4-quality/11-testing-and-notes-api.md)

### C# 201

- [ ] [01 Interfaces, inheritance, polymorphism](../../tutorials/csharp/201-hero-to-super-hero/phase-1-core-skills/01-interfaces-inheritance-polymorphism.md)
- [ ] [02 Generics and collections](../../tutorials/csharp/201-hero-to-super-hero/phase-1-core-skills/02-generics-and-collections.md)
- [ ] [03 LINQ](../../tutorials/csharp/201-hero-to-super-hero/phase-1-core-skills/03-linq.md)
- [ ] [04 Async, await and Task](../../tutorials/csharp/201-hero-to-super-hero/phase-1-core-skills/04-async-await-and-task.md)
- [ ] [05 First ASP.NET Core API](../../tutorials/csharp/201-hero-to-super-hero/phase-2-web-apis/05-first-aspnet-core-api.md)
- [ ] [06 DTOs, validation, Result, ProblemDetails](../../tutorials/csharp/201-hero-to-super-hero/phase-2-web-apis/06-dtos-validation-result-problemdetails.md)
- [ ] [07 Dependency injection and options](../../tutorials/csharp/201-hero-to-super-hero/phase-2-web-apis/07-dependency-injection-and-options.md)
- [ ] [08 EF Core and Postgres](../../tutorials/csharp/201-hero-to-super-hero/phase-3-data/08-ef-core-and-postgres.md)
- [ ] [09 Stored procedures and raw SQL](../../tutorials/csharp/201-hero-to-super-hero/phase-3-data/09-stored-procedures-and-raw-sql.md)
- [ ] [10 JWT authentication and authorization](../../tutorials/csharp/201-hero-to-super-hero/phase-4-security-and-quality/10-jwt-authentication-and-authorization.md)
- [ ] [11 Testing and notes API](../../tutorials/csharp/201-hero-to-super-hero/phase-4-security-and-quality/11-testing-and-notes-api.md)

### Go 201

- [ ] [01 Interfaces and embedding](../../tutorials/go/201-hero-to-super-hero/phase-1-core-skills/01-interfaces-and-embedding.md)
- [ ] [02 Goroutines and channels](../../tutorials/go/201-hero-to-super-hero/phase-1-core-skills/02-goroutines-and-channels.md)
- [ ] [03 sync, context, cancellation](../../tutorials/go/201-hero-to-super-hero/phase-1-core-skills/03-sync-context-cancellation.md)
- [ ] [04 Generics](../../tutorials/go/201-hero-to-super-hero/phase-1-core-skills/04-generics.md)
- [ ] [05 net/http server](../../tutorials/go/201-hero-to-super-hero/phase-2-http-and-json/05-net-http-server.md)
- [ ] [06 JSON, DTOs and problems](../../tutorials/go/201-hero-to-super-hero/phase-2-http-and-json/06-json-dtos-and-problems.md)
- [ ] [07 Config, slog, shutdown](../../tutorials/go/201-hero-to-super-hero/phase-2-http-and-json/07-config-slog-shutdown.md)
- [ ] [08 Postgres with pgx](../../tutorials/go/201-hero-to-super-hero/phase-3-data-and-security/08-postgres-with-pgx.md)
- [ ] [09 Auth middleware and JWT](../../tutorials/go/201-hero-to-super-hero/phase-3-data-and-security/09-auth-middleware-jwt.md)
- [ ] [10 Testing and notes API](../../tutorials/go/201-hero-to-super-hero/phase-4-quality-and-ship/10-testing-and-notes-api.md)

### Rust 201

- [ ] [01 Lifetimes demystified](../../tutorials/rust/201-hero-to-super-hero/phase-1-core-skills/01-lifetimes-demystified.md)
- [ ] [02 Traits and generics](../../tutorials/rust/201-hero-to-super-hero/phase-1-core-skills/02-traits-and-generics.md)
- [ ] [03 Iterators and closures](../../tutorials/rust/201-hero-to-super-hero/phase-1-core-skills/03-iterators-and-closures.md)
- [ ] [04 Errors in libraries and apps](../../tutorials/rust/201-hero-to-super-hero/phase-1-core-skills/04-errors-in-libraries-and-apps.md)
- [ ] [05 Async Rust and Tokio](../../tutorials/rust/201-hero-to-super-hero/phase-2-async-and-web/05-async-rust-and-tokio.md)
- [ ] [06 A web API with Axum](../../tutorials/rust/201-hero-to-super-hero/phase-2-async-and-web/06-a-web-api-with-axum.md)
- [ ] [07 Postgres with SQLx](../../tutorials/rust/201-hero-to-super-hero/phase-3-data-and-security/07-postgres-with-sqlx.md)
- [ ] [08 Authentication middleware with Tower](../../tutorials/rust/201-hero-to-super-hero/phase-3-data-and-security/08-authentication-middleware-with-tower.md)
- [ ] [09 Testing Rust code](../../tutorials/rust/201-hero-to-super-hero/phase-4-quality-and-ship/09-testing-rust-code.md)
- [ ] [10 Mini project: notes API](../../tutorials/rust/201-hero-to-super-hero/phase-4-quality-and-ship/10-mini-project-notes-api.md)

## Step 6: Databases 201

- [ ] [01 Data modeling and 3NF](../../tutorials/databases/201-hero-to-super-hero/phase-1-schema-design/01-data-modeling-and-3nf.md)
- [ ] [02 Constraints, domains and types](../../tutorials/databases/201-hero-to-super-hero/phase-1-schema-design/02-constraints-domains-and-types.md)
- [ ] [03 Plain SQL migrations](../../tutorials/databases/201-hero-to-super-hero/phase-1-schema-design/03-plain-sql-migrations.md)
- [ ] [04 CTEs and recursive queries](../../tutorials/databases/201-hero-to-super-hero/phase-2-querying/04-ctes-and-recursive-queries.md)
- [ ] [05 Window functions](../../tutorials/databases/201-hero-to-super-hero/phase-2-querying/05-window-functions.md)
- [ ] [06 JSONB](../../tutorials/databases/201-hero-to-super-hero/phase-2-querying/06-jsonb.md)
- [ ] [07 Indexes and EXPLAIN](../../tutorials/databases/201-hero-to-super-hero/phase-2-querying/07-indexes-and-explain.md)
- [ ] [08 Views and materialized views](../../tutorials/databases/201-hero-to-super-hero/phase-3-programmable-database/08-views-and-materialized-views.md)
- [ ] [09 Functions and procedures](../../tutorials/databases/201-hero-to-super-hero/phase-3-programmable-database/09-functions-and-procedures.md)
- [ ] [10 Triggers and auditing](../../tutorials/databases/201-hero-to-super-hero/phase-3-programmable-database/10-triggers-and-auditing.md)
- [ ] [11 Roles, RLS, backup and pooling](../../tutorials/databases/201-hero-to-super-hero/phase-4-operations-and-security/11-roles-rls-backup-and-pooling.md)

## Step 7: Docker 201 (images and Compose)

- [ ] [01 Multi-stage builds](../../tutorials/docker/201-hero-to-super-hero/phase-1-better-images/01-multi-stage-builds.md)
- [ ] [02 Build cache and BuildKit](../../tutorials/docker/201-hero-to-super-hero/phase-1-better-images/02-build-cache-and-buildkit.md)
- [ ] [03 Non-root and hardening](../../tutorials/docker/201-hero-to-super-hero/phase-1-better-images/03-non-root-and-hardening.md)
- [ ] [04 Scanning and supply chain](../../tutorials/docker/201-hero-to-super-hero/phase-1-better-images/04-scanning-and-supply-chain.md)
- [ ] [05 Profiles, overrides, extensions](../../tutorials/docker/201-hero-to-super-hero/phase-2-compose-in-depth/05-profiles-overrides-extensions.md)
- [ ] [06 Secrets and configs](../../tutorials/docker/201-hero-to-super-hero/phase-2-compose-in-depth/06-secrets-and-configs.md)
- [ ] [07 Networking and limits](../../tutorials/docker/201-hero-to-super-hero/phase-2-compose-in-depth/07-networking-and-limits.md)

Docker 201 phase 3 (dev containers, CI, backups) is optional: lessons 08 to 10 are in the [data and DevOps path](data-and-devops.md#step-4-docker-201).

## Step 8: Platform capstone (4 chapters, 5 h)

Chapter 0 primers (the Git primer is already done):

- [ ] [02 HTTP and REST](../../capstones/platform/tutorials/phase-0-primers/02-http-and-rest.md)
- [ ] [03 Reading an OpenAPI file](../../capstones/platform/tutorials/phase-0-primers/03-reading-an-openapi-file.md)
- [ ] [04 OAuth2, OIDC and Keycloak](../../capstones/platform/tutorials/phase-0-primers/04-oauth2-oidc-and-keycloak.md)

Chapters (see the [platform README](../../capstones/platform/README.md)):

- [ ] [01 OpenAPI contract](../../capstones/platform/tutorials/phase-1-contract/01-openapi-contract.md)
- [ ] [02 Database and procedures](../../capstones/platform/tutorials/phase-2-data/02-database-and-procedures.md)
- [ ] [03 Keycloak identity](../../capstones/platform/tutorials/phase-3-identity/03-keycloak-identity.md)
- [ ] [04 Conformance script](../../capstones/platform/tutorials/phase-4-conformance/04-conformance-script.md)

## Step 9: The matching backend capstone

| Language | Capstone | Time (sum of the chapters' front matter) |
|----------|----------|------------|
| Python | [backend-python](../../capstones/backend-python/README.md) | about 8 h 15 min, 5 chapters |
| C# | [backend-dotnet](../../capstones/backend-dotnet/README.md) | 8 h, 5 chapters |
| Go | [backend-go](../../capstones/backend-go/README.md) | 12 h, 7 chapters |
| Rust | [backend-rust](../../capstones/backend-rust/README.md) | about 8 h 15 min, 5 chapters |

You are done when the capstone's conformance run prints `18 passed, 0 failed`.

## Step 10 (optional): 301 Super Hero to Legendary

Pick the same language you chose above. Each 301 lesson assumes the 201 lessons of its track and covers trade-offs, failure modes and production checklists.

### Python 301

- [ ] [01 Clean and hexagonal architecture in Python](../../tutorials/python/301-super-hero-to-legendary/phase-1-architecture/01-clean-and-hexagonal-architecture.md)
- [ ] [02 Domain modeling and SOLID in practice](../../tutorials/python/301-super-hero-to-legendary/phase-1-architecture/02-domain-modeling-and-solid.md)
- [ ] [03 API design at scale: versioning, pagination, idempotency and contract tests](../../tutorials/python/301-super-hero-to-legendary/phase-1-architecture/03-api-design-at-scale.md)
- [ ] [04 Concurrency models: GIL, threads, processes, asyncio and free-threaded builds](../../tutorials/python/301-super-hero-to-legendary/phase-2-performance-and-concurrency/04-concurrency-models.md)
- [ ] [05 Profiling and optimisation: measure first, cache second](../../tutorials/python/301-super-hero-to-legendary/phase-2-performance-and-concurrency/05-profiling-and-optimisation.md)
- [ ] [06 Background work and queues: outbox, retries and idempotent workers](../../tutorials/python/301-super-hero-to-legendary/phase-2-performance-and-concurrency/06-background-work-and-queues.md)
- [ ] [07 Observability: structured logs, metrics and OpenTelemetry traces](../../tutorials/python/301-super-hero-to-legendary/phase-3-production/07-observability.md)
- [ ] [08 Security hardening: dependencies, secrets, validation, SSRF and the OWASP API Top 10](../../tutorials/python/301-super-hero-to-legendary/phase-3-production/08-security-hardening.md)
- [ ] [09 Packaging, release and a production readiness review](../../tutorials/python/301-super-hero-to-legendary/phase-3-production/09-packaging-release-and-readiness.md)

### C# 301

- [ ] [01 Clean architecture and vertical slices](../../tutorials/csharp/301-super-hero-to-legendary/phase-1-architecture/01-clean-architecture-and-vertical-slices.md)
- [ ] [02 CQRS without ceremony](../../tutorials/csharp/301-super-hero-to-legendary/phase-1-architecture/02-cqrs-without-ceremony.md)
- [ ] [03 Domain-driven design essentials](../../tutorials/csharp/301-super-hero-to-legendary/phase-1-architecture/03-domain-driven-design-essentials.md)
- [ ] [04 Performance fundamentals](../../tutorials/csharp/301-super-hero-to-legendary/phase-2-performance/04-performance-fundamentals.md)
- [ ] [05 Caching](../../tutorials/csharp/301-super-hero-to-legendary/phase-2-performance/05-caching.md)
- [ ] [06 Resilience with Polly](../../tutorials/csharp/301-super-hero-to-legendary/phase-3-resilience-and-messaging/06-resilience-with-polly.md)
- [ ] [07 Background services, the outbox pattern and sagas](../../tutorials/csharp/301-super-hero-to-legendary/phase-3-resilience-and-messaging/07-background-services-outbox-and-sagas.md)
- [ ] [08 Observability with OpenTelemetry](../../tutorials/csharp/301-super-hero-to-legendary/phase-3-resilience-and-messaging/08-observability-with-opentelemetry.md)
- [ ] [09 Modular monolith to microservices](../../tutorials/csharp/301-super-hero-to-legendary/phase-4-production/09-modular-monolith-to-microservices.md)
- [ ] [10 Native AOT, analyzers, EditorConfig and a production readiness review](../../tutorials/csharp/301-super-hero-to-legendary/phase-4-production/10-native-aot-analyzers-and-production-readiness.md)

### Go 301

- [ ] [01 Concurrency patterns: worker pools, pipelines, fan-out and fan-in, errgroup, leak prevention](../../tutorials/go/301-super-hero-to-legendary/phase-1-concurrency-and-performance/01-concurrency-patterns.md)
- [ ] [02 The memory model, data races and the race detector](../../tutorials/go/301-super-hero-to-legendary/phase-1-concurrency-and-performance/02-memory-model-and-race-detector.md)
- [ ] [03 Profiling with pprof and benchmarks: measure first, then change one thing](../../tutorials/go/301-super-hero-to-legendary/phase-1-concurrency-and-performance/03-profiling-and-benchmarks.md)
- [ ] [04 Clean architecture in Go: packages, interfaces at the consumer, dependency direction](../../tutorials/go/301-super-hero-to-legendary/phase-2-architecture-and-services/04-clean-architecture.md)
- [ ] [05 gRPC services: protobuf, unary and streaming calls, buf](../../tutorials/go/301-super-hero-to-legendary/phase-2-architecture-and-services/05-grpc-services.md)
- [ ] [06 Resilience: timeouts, retries with backoff, circuit breakers, rate limiting and idempotency](../../tutorials/go/301-super-hero-to-legendary/phase-2-architecture-and-services/06-resilience.md)
- [ ] [07 Observability: slog logs, Prometheus metrics and OpenTelemetry traces](../../tutorials/go/301-super-hero-to-legendary/phase-3-production/07-observability.md)
- [ ] [08 Security and supply chain: govulncheck, secrets, input validation, TLS and service-to-service JWT](../../tutorials/go/301-super-hero-to-legendary/phase-3-production/08-security-and-supply-chain.md)
- [ ] [09 Release engineering and the production checklist: build flags, reproducible builds, SBOM, multi-arch images, versioning](../../tutorials/go/301-super-hero-to-legendary/phase-3-production/09-release-engineering.md)

### Rust 301

- [ ] [01 Advanced traits and the type-state pattern](../../tutorials/rust/301-super-hero-to-legendary/phase-1-advanced-language/01-advanced-traits-and-type-state.md)
- [ ] [02 Unsafe Rust and FFI](../../tutorials/rust/301-super-hero-to-legendary/phase-1-advanced-language/02-unsafe-rust-and-ffi.md)
- [ ] [03 Declarative and procedural macros](../../tutorials/rust/301-super-hero-to-legendary/phase-1-advanced-language/03-macros.md)
- [ ] [04 Send, Sync and fearless concurrency](../../tutorials/rust/301-super-hero-to-legendary/phase-1-advanced-language/04-send-sync-and-fearless-concurrency.md)
- [ ] [05 Hexagonal architecture in Rust](../../tutorials/rust/301-super-hero-to-legendary/phase-2-architecture-and-performance/05-hexagonal-architecture.md)
- [ ] [06 Performance and benchmarks](../../tutorials/rust/301-super-hero-to-legendary/phase-2-architecture-and-performance/06-performance-and-benchmarks.md)
- [ ] [07 gRPC with tonic](../../tutorials/rust/301-super-hero-to-legendary/phase-2-architecture-and-performance/07-grpc-with-tonic.md)
- [ ] [08 Supply chain and security](../../tutorials/rust/301-super-hero-to-legendary/phase-3-production/08-supply-chain-and-security.md)
- [ ] [09 WebAssembly, release engineering and the production review](../../tutorials/rust/301-super-hero-to-legendary/phase-3-production/09-webassembly-and-release-engineering.md)

### Databases 301

- [ ] [01 Query tuning as a method: pg_stat_statements, EXPLAIN (ANALYZE, BUFFERS) and anti-patterns](../../tutorials/databases/301-super-hero-to-legendary/phase-1-performance/01-query-tuning-method.md)
- [ ] [02 Statistics, vacuum, autovacuum and bloat](../../tutorials/databases/301-super-hero-to-legendary/phase-1-performance/02-statistics-vacuum-and-bloat.md)
- [ ] [03 Partitioning: range, list, hash, pruning and maintenance](../../tutorials/databases/301-super-hero-to-legendary/phase-1-performance/03-partitioning.md)
- [ ] [04 Transactions, isolation levels and locking](../../tutorials/databases/301-super-hero-to-legendary/phase-2-concurrency-and-integrity/04-transactions-isolation-and-locking.md)
- [ ] [05 Connection pooling: PgBouncer concepts and pool sizing by reasoning](../../tutorials/databases/301-super-hero-to-legendary/phase-2-concurrency-and-integrity/05-connection-pooling.md)
- [ ] [06 Row-level security in depth: policies, performance rules and testing](../../tutorials/databases/301-super-hero-to-legendary/phase-3-security-and-multitenancy/06-row-level-security-in-depth.md)
- [ ] [07 Multi-tenant designs: shared tables, schema per tenant, database per tenant](../../tutorials/databases/301-super-hero-to-legendary/phase-3-security-and-multitenancy/07-multi-tenant-designs.md)
- [ ] [08 Replication and high availability: streaming replication, failover and WAL/PITR backups](../../tutorials/databases/301-super-hero-to-legendary/phase-4-scale-and-operations/08-replication-and-high-availability.md)
- [ ] [09 pgvector and search: embeddings, ivfflat and hnsw indexes, full-text search](../../tutorials/databases/301-super-hero-to-legendary/phase-4-scale-and-operations/09-pgvector-and-search.md)
- [ ] [10 Other engines: SQL Server and SQLite differences, and a production readiness review](../../tutorials/databases/301-super-hero-to-legendary/phase-4-scale-and-operations/10-other-engines-and-readiness.md)

### Docker 301

- [ ] [01 Threat model for containers and images](../../tutorials/docker/301-super-hero-to-legendary/phase-1-secure-supply-chain/01-threat-model-for-containers.md)
- [ ] [02 Image provenance - SBOM, signing, digest pinning and base-image policy](../../tutorials/docker/301-super-hero-to-legendary/phase-1-secure-supply-chain/02-image-provenance-sbom-and-signing.md)
- [ ] [03 Runtime hardening - seccomp, AppArmor, user namespaces, rootless Docker and read-only roots](../../tutorials/docker/301-super-hero-to-legendary/phase-1-secure-supply-chain/03-runtime-hardening.md)
- [ ] [04 Registries and promotion pipelines - tags, digests, retention and private registries](../../tutorials/docker/301-super-hero-to-legendary/phase-2-registries-and-orchestration/04-registries-and-promotion-pipelines.md)
- [ ] [05 From Compose to Kubernetes - the mental model with every manifest in full](../../tutorials/docker/301-super-hero-to-legendary/phase-2-registries-and-orchestration/05-from-compose-to-kubernetes.md)
- [ ] [06 Helm, Kustomize and rollout strategies](../../tutorials/docker/301-super-hero-to-legendary/phase-2-registries-and-orchestration/06-helm-kustomize-and-rollouts.md)
- [ ] [07 Observability for containers - logs, metrics and traces with Prometheus, Grafana and an OpenTelemetry collector](../../tutorials/docker/301-super-hero-to-legendary/phase-3-operations/07-observability-for-containers.md)
- [ ] [08 Resource management, autoscaling concepts and cost](../../tutorials/docker/301-super-hero-to-legendary/phase-3-operations/08-resources-autoscaling-and-cost.md)
- [ ] [09 Production readiness - runbooks, backup and restore drills, upgrades and a review](../../tutorials/docker/301-super-hero-to-legendary/phase-3-operations/09-production-readiness.md)

## Optional next steps

- Design: the [design path](design.md) covers the Software Design track (patterns, SOLID and system architecture at 101, 201 and 301).
- Identity: the [identity path](identity.md) goes deeper on Keycloak, Authentik and OIDC.
- Pair your backend with a client: [Web path](web.md), [Mobile path](mobile.md) or [Desktop path](desktop.md).
- More paths: [data and DevOps](data-and-devops.md) and [design](design.md).

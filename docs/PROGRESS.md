# Learner progress tracker

Tick the boxes as you finish lessons. You may learn in **any order** (free choice); the levels and phases are suggestions, not gates. Lessons marked `verified: not yet run` are drafts: see [TROUBLESHOOTING.md](TROUBLESHOOTING.md) if your output differs, and [VERIFIED.md](VERIFIED.md) for what was run.

## How to use this page

1. **Copy it** so your ticks are yours and the original stays clean. Windows PowerShell, from the repository folder:

   ```powershell
   Copy-Item docs\PROGRESS.md docs\my-progress.md
   ```

   macOS and Linux:

   ```bash
   cp docs/PROGRESS.md docs/my-progress.md
   ```

   Keep the copy in the `docs` folder so the relative links keep working. Do not commit your copy to someone else's repository; in a fork it is fine.
2. Open `docs/my-progress.md` in VS Code, press **Ctrl+Shift+V** (Mac: **Cmd+Shift+V**) to see the preview, and change `- [ ]` to `- [x]` for each lesson you finish. GitHub also lets you tick boxes in the rendered view of your own copy.
3. When every box of a level is ticked, copy its badge text (for example `Python 101 done`) into the **Badges** section at the end.
4. A lesson counts as finished when you ran its code, did the exercise and could answer the "Check yourself" questions.

Where to start: [START-HERE.md](START-HERE.md). Set-up help: [SETUP.md](SETUP.md).

Lesson counts below were read from the `tutorials/` folders; The Supabase track is at the end of the tracks list, and C 301 is still to come.

## Contents

[Python](#python) | [C#](#c) | [Web (HTML, CSS, TypeScript)](#web-html-css-javascript-and-typescript) | [Go](#go) | [Rust](#rust) | [C](#c-language) | [C++](#c-1) | [Docker](#docker) | [Databases (PostgreSQL)](#databases-postgresql) | [Angular](#angular) | [React](#react) | [Flutter](#flutter) | [Kotlin](#kotlin-and-jetpack-compose) | [Ollama](#ollama) | [Architecture](#system-architecture) | [Design patterns](#design-patterns-and-solid) | [Authentik](#authentik) | [Capstones](#capstones) | [Badges](#badges)

## Python

Track overview: [tutorials/python/](../tutorials/python/).

### Python 101 Zero to Hero (12 lessons)

**Phase 1: foundations**
- [ ] [01 Hello, Python](../tutorials/python/101-zero-to-hero/phase-1-foundations/01-hello-python.md)
- [ ] [02 Variables and types](../tutorials/python/101-zero-to-hero/phase-1-foundations/02-variables-and-types.md)
- [ ] [03 Input and math](../tutorials/python/101-zero-to-hero/phase-1-foundations/03-input-and-math.md)
- [ ] [04 Making decisions](../tutorials/python/101-zero-to-hero/phase-1-foundations/04-making-decisions.md)

**Phase 2: building blocks**
- [ ] [05 Loops](../tutorials/python/101-zero-to-hero/phase-2-building-blocks/05-loops.md)
- [ ] [06 Functions](../tutorials/python/101-zero-to-hero/phase-2-building-blocks/06-functions.md)
- [ ] [07 Lists and dictionaries](../tutorials/python/101-zero-to-hero/phase-2-building-blocks/07-lists-and-dictionaries.md)
- [ ] [08 Files](../tutorials/python/101-zero-to-hero/phase-2-building-blocks/08-files.md)

**Phase 3: real programs**
- [ ] [09 Handling errors](../tutorials/python/101-zero-to-hero/phase-3-real-programs/09-handling-errors.md)
- [ ] [10 Modules and packages](../tutorials/python/101-zero-to-hero/phase-3-real-programs/10-modules-and-packages.md)
- [ ] [11 Classes basics](../tutorials/python/101-zero-to-hero/phase-3-real-programs/11-classes-basics.md)
- [ ] [12 Project: expense tracker](../tutorials/python/101-zero-to-hero/phase-3-real-programs/12-expense-tracker.md)

Badge when all 12 are ticked: **Python 101 done**

### Python 201 Hero to Super Hero (11 lessons)

**Phase 1: core skills**
- [ ] [01 Classes in depth](../tutorials/python/201-hero-to-super-hero/phase-1-core-skills/01-classes-in-depth.md)
- [ ] [02 Type hints and mypy](../tutorials/python/201-hero-to-super-hero/phase-1-core-skills/02-type-hints-and-mypy.md)
- [ ] [03 Iterators and generators](../tutorials/python/201-hero-to-super-hero/phase-1-core-skills/03-iterators-and-generators.md)
- [ ] [04 Decorators and context managers](../tutorials/python/201-hero-to-super-hero/phase-1-core-skills/04-decorators-and-context-managers.md)

**Phase 2: concurrency and packaging**
- [ ] [05 async/await and asyncio](../tutorials/python/201-hero-to-super-hero/phase-2-concurrency-and-packaging/05-async-and-asyncio.md)
- [ ] [06 Packaging with pyproject.toml, venv and uv](../tutorials/python/201-hero-to-super-hero/phase-2-concurrency-and-packaging/06-packaging-with-uv.md)
- [ ] [07 Logging, configuration and secrets](../tutorials/python/201-hero-to-super-hero/phase-2-concurrency-and-packaging/07-logging-configuration-and-secrets.md)

**Phase 3: APIs and data**
- [ ] [08 Your first FastAPI service](../tutorials/python/201-hero-to-super-hero/phase-3-apis-and-data/08-your-first-fastapi-service.md)
- [ ] [09 Data with SQLAlchemy 2 and a stored procedure](../tutorials/python/201-hero-to-super-hero/phase-3-apis-and-data/09-sqlalchemy-and-stored-procedures.md)
- [ ] [10 Authentication basics: hashing, bearer tokens and JWT validation](../tutorials/python/201-hero-to-super-hero/phase-3-apis-and-data/10-authentication-basics.md)

**Phase 4: quality**
- [ ] [11 Testing with pytest and a small notes API](../tutorials/python/201-hero-to-super-hero/phase-4-quality/11-testing-and-notes-api.md)

Badge when all 11 are ticked: **Python 201 done**

### Python 301 Super Hero to Legendary (9 lessons)

**Phase 1: architecture**
- [ ] [01 Clean and hexagonal architecture in Python](../tutorials/python/301-super-hero-to-legendary/phase-1-architecture/01-clean-and-hexagonal-architecture.md)
- [ ] [02 Domain modeling and SOLID in practice](../tutorials/python/301-super-hero-to-legendary/phase-1-architecture/02-domain-modeling-and-solid.md)
- [ ] [03 API design at scale: versioning, pagination, idempotency and contract tests](../tutorials/python/301-super-hero-to-legendary/phase-1-architecture/03-api-design-at-scale.md)

**Phase 2: performance and concurrency**
- [ ] [04 Concurrency models: GIL, threads, processes, asyncio and free-threaded builds](../tutorials/python/301-super-hero-to-legendary/phase-2-performance-and-concurrency/04-concurrency-models.md)
- [ ] [05 Profiling and optimisation: measure first, cache second](../tutorials/python/301-super-hero-to-legendary/phase-2-performance-and-concurrency/05-profiling-and-optimisation.md)
- [ ] [06 Background work and queues: outbox, retries and idempotent workers](../tutorials/python/301-super-hero-to-legendary/phase-2-performance-and-concurrency/06-background-work-and-queues.md)

**Phase 3: production**
- [ ] [07 Observability: structured logs, metrics and OpenTelemetry traces](../tutorials/python/301-super-hero-to-legendary/phase-3-production/07-observability.md)
- [ ] [08 Security hardening: dependencies, secrets, validation, SSRF and the OWASP API Top 10](../tutorials/python/301-super-hero-to-legendary/phase-3-production/08-security-hardening.md)
- [ ] [09 Packaging, release and a production readiness review](../tutorials/python/301-super-hero-to-legendary/phase-3-production/09-packaging-release-and-readiness.md)

Badge when all 9 are ticked: **Python 301 done**

## C#

Track overview: [tutorials/csharp/](../tutorials/csharp/).

### C# 101 Zero to Hero (12 lessons)

**Phase 1: foundations**
- [ ] [01 Hello, C#](../tutorials/csharp/101-zero-to-hero/phase-1-foundations/01-hello-csharp.md)
- [ ] [02 Variables and types](../tutorials/csharp/101-zero-to-hero/phase-1-foundations/02-variables-and-types.md)
- [ ] [03 Input and math](../tutorials/csharp/101-zero-to-hero/phase-1-foundations/03-input-and-math.md)
- [ ] [04 Making decisions](../tutorials/csharp/101-zero-to-hero/phase-1-foundations/04-making-decisions.md)

**Phase 2: building blocks**
- [ ] [05 Loops](../tutorials/csharp/101-zero-to-hero/phase-2-building-blocks/05-loops.md)
- [ ] [06 Methods](../tutorials/csharp/101-zero-to-hero/phase-2-building-blocks/06-methods.md)
- [ ] [07 Arrays, lists and dictionaries](../tutorials/csharp/101-zero-to-hero/phase-2-building-blocks/07-arrays-lists-and-dictionaries.md)
- [ ] [08 Files](../tutorials/csharp/101-zero-to-hero/phase-2-building-blocks/08-files.md)

**Phase 3: real programs**
- [ ] [09 Handling errors](../tutorials/csharp/101-zero-to-hero/phase-3-real-programs/09-handling-errors.md)
- [ ] [10 Classes and objects](../tutorials/csharp/101-zero-to-hero/phase-3-real-programs/10-classes-and-objects.md)
- [ ] [11 Null safety and records](../tutorials/csharp/101-zero-to-hero/phase-3-real-programs/11-null-safety-and-records.md)
- [ ] [12 Project: expense tracker](../tutorials/csharp/101-zero-to-hero/phase-3-real-programs/12-expense-tracker.md)

Badge when all 12 are ticked: **C# 101 done**

### C# 201 Hero to Super Hero (11 lessons)

**Phase 1: core skills**
- [ ] [01 Interfaces, inheritance and polymorphism](../tutorials/csharp/201-hero-to-super-hero/phase-1-core-skills/01-interfaces-inheritance-polymorphism.md)
- [ ] [02 Generics and collections in depth](../tutorials/csharp/201-hero-to-super-hero/phase-1-core-skills/02-generics-and-collections.md)
- [ ] [03 LINQ](../tutorials/csharp/201-hero-to-super-hero/phase-1-core-skills/03-linq.md)
- [ ] [04 async/await and Task](../tutorials/csharp/201-hero-to-super-hero/phase-1-core-skills/04-async-await-and-task.md)

**Phase 2: web APIs**
- [ ] [05 First ASP.NET Core API: minimal APIs, controllers and FastEndpoints](../tutorials/csharp/201-hero-to-super-hero/phase-2-web-apis/05-first-aspnet-core-api.md)
- [ ] [06 DTOs, validation, the Result pattern and ProblemDetails](../tutorials/csharp/201-hero-to-super-hero/phase-2-web-apis/06-dtos-validation-result-problemdetails.md)
- [ ] [07 Dependency injection and configuration](../tutorials/csharp/201-hero-to-super-hero/phase-2-web-apis/07-dependency-injection-and-options.md)

**Phase 3: data**
- [ ] [08 EF Core and PostgreSQL](../tutorials/csharp/201-hero-to-super-hero/phase-3-data/08-ef-core-and-postgres.md)
- [ ] [09 Stored procedures and raw SQL](../tutorials/csharp/201-hero-to-super-hero/phase-3-data/09-stored-procedures-and-raw-sql.md)

**Phase 4: security and quality**
- [ ] [10 JWT bearer authentication and authorization policies](../tutorials/csharp/201-hero-to-super-hero/phase-4-security-and-quality/10-jwt-authentication-and-authorization.md)
- [ ] [11 Testing with xUnit and the notes API mini project](../tutorials/csharp/201-hero-to-super-hero/phase-4-security-and-quality/11-testing-and-notes-api.md)

Badge when all 11 are ticked: **C# 201 done**

### C# 301 Super Hero to Legendary (10 lessons)

**Phase 1: architecture**
- [ ] [01 Clean architecture and vertical slices](../tutorials/csharp/301-super-hero-to-legendary/phase-1-architecture/01-clean-architecture-and-vertical-slices.md)
- [ ] [02 CQRS without ceremony](../tutorials/csharp/301-super-hero-to-legendary/phase-1-architecture/02-cqrs-without-ceremony.md)
- [ ] [03 Domain-driven design essentials](../tutorials/csharp/301-super-hero-to-legendary/phase-1-architecture/03-domain-driven-design-essentials.md)

**Phase 2: performance**
- [ ] [04 Performance fundamentals](../tutorials/csharp/301-super-hero-to-legendary/phase-2-performance/04-performance-fundamentals.md)
- [ ] [05 Caching](../tutorials/csharp/301-super-hero-to-legendary/phase-2-performance/05-caching.md)

**Phase 3: resilience and messaging**
- [ ] [06 Resilience with Polly](../tutorials/csharp/301-super-hero-to-legendary/phase-3-resilience-and-messaging/06-resilience-with-polly.md)
- [ ] [07 Background services, the outbox pattern and sagas](../tutorials/csharp/301-super-hero-to-legendary/phase-3-resilience-and-messaging/07-background-services-outbox-and-sagas.md)
- [ ] [08 Observability with OpenTelemetry](../tutorials/csharp/301-super-hero-to-legendary/phase-3-resilience-and-messaging/08-observability-with-opentelemetry.md)

**Phase 4: production**
- [ ] [09 Modular monolith to microservices](../tutorials/csharp/301-super-hero-to-legendary/phase-4-production/09-modular-monolith-to-microservices.md)
- [ ] [10 Native AOT, analyzers, EditorConfig and a production readiness review](../tutorials/csharp/301-super-hero-to-legendary/phase-4-production/10-native-aot-analyzers-and-production-readiness.md)

Badge when all 10 are ticked: **C# 301 done**

## Web (HTML, CSS, JavaScript and TypeScript)

Track folder: [tutorials/web/](../tutorials/web/).

### Web 101 Zero to Hero (12 lessons)

**Phase 1: HTML and CSS**
- [ ] [01 How the web works + your first HTML page](../tutorials/web/101-zero-to-hero/phase-1-html-and-css/01-first-html-page.md)
- [ ] [02 Text, links, images, lists](../tutorials/web/101-zero-to-hero/phase-1-html-and-css/02-text-links-images-lists.md)
- [ ] [03 Forms and semantic HTML](../tutorials/web/101-zero-to-hero/phase-1-html-and-css/03-forms-and-semantic-html.md)
- [ ] [04 CSS basics](../tutorials/web/101-zero-to-hero/phase-1-html-and-css/04-css-basics.md)

**Phase 2: layout and JavaScript**
- [ ] [05 Box model and spacing](../tutorials/web/101-zero-to-hero/phase-2-layout-and-javascript/05-box-model-and-spacing.md)
- [ ] [06 Flexbox](../tutorials/web/101-zero-to-hero/phase-2-layout-and-javascript/06-flexbox.md)
- [ ] [07 Grid and responsive design](../tutorials/web/101-zero-to-hero/phase-2-layout-and-javascript/07-grid-and-responsive-design.md)
- [ ] [08 JavaScript basics](../tutorials/web/101-zero-to-hero/phase-2-layout-and-javascript/08-javascript-basics.md)

**Phase 3: TypeScript and project**
- [ ] [09 The DOM and events](../tutorials/web/101-zero-to-hero/phase-3-typescript-and-project/09-dom-and-events.md)
- [ ] [10 TypeScript first steps](../tutorials/web/101-zero-to-hero/phase-3-typescript-and-project/10-typescript-first-steps.md)
- [ ] [11 TypeScript in the browser](../tutorials/web/101-zero-to-hero/phase-3-typescript-and-project/11-typescript-in-the-browser.md)
- [ ] [12 Project: personal landing page + todo list](../tutorials/web/101-zero-to-hero/phase-3-typescript-and-project/12-personal-page-and-todos.md)

Badge when all 12 are ticked: **Web 101 done**

### Web 201 Hero to Super Hero (12 lessons)

**Phase 1: modern CSS**
- [ ] [01 Custom properties and theming](../tutorials/web/201-hero-to-super-hero/phase-1-modern-css/01-custom-properties-and-theming.md)
- [ ] [02 Modern layout: container queries, clamp() and logical properties](../tutorials/web/201-hero-to-super-hero/phase-1-modern-css/02-modern-layout.md)
- [ ] [03 CSS architecture and animation](../tutorials/web/201-hero-to-super-hero/phase-1-modern-css/03-css-architecture-and-animation.md)

**Phase 2: TypeScript in depth**
- [ ] [04 Unions, narrowing and utility types](../tutorials/web/201-hero-to-super-hero/phase-2-typescript-in-depth/04-unions-narrowing-utility-types.md)
- [ ] [05 Generics and type-safe API clients](../tutorials/web/201-hero-to-super-hero/phase-2-typescript-in-depth/05-generics-and-typed-api-clients.md)
- [ ] [06 Modules, Vite and the dev workflow](../tutorials/web/201-hero-to-super-hero/phase-2-typescript-in-depth/06-modules-vite-and-dev-workflow.md)

**Phase 3: app patterns**
- [ ] [07 Fetching data: fetch, AbortController, loading and error states](../tutorials/web/201-hero-to-super-hero/phase-3-app-patterns/07-fetching-data.md)
- [ ] [08 State and events without a framework](../tutorials/web/201-hero-to-super-hero/phase-3-app-patterns/08-state-and-events-without-a-framework.md)
- [ ] [09 Forms and accessibility](../tutorials/web/201-hero-to-super-hero/phase-3-app-patterns/09-forms-and-accessibility.md)

**Phase 4: quality and ship**
- [ ] [10 Web security basics: XSS, CSP, CORS and safe DOM APIs](../tutorials/web/201-hero-to-super-hero/phase-4-quality-and-ship/10-web-security-basics.md)
- [ ] [11 Performance and Core Web Vitals](../tutorials/web/201-hero-to-super-hero/phase-4-quality-and-ship/11-performance-and-core-web-vitals.md)
- [ ] [12 Testing with Vitest, and a mini project: the task board](../tutorials/web/201-hero-to-super-hero/phase-4-quality-and-ship/12-testing-and-task-board-project.md)

Badge when all 12 are ticked: **Web 201 done**

### Web 301 Super Hero to Legendary (9 lessons)

**Phase 1: type-level TypeScript**
- [ ] [01 Advanced generics, conditional and mapped types](../tutorials/web/301-super-hero-to-legendary/phase-1-type-level-typescript/01-advanced-generics.md)
- [ ] [02 Template literal types, type-safe routing and exhaustive checks](../tutorials/web/301-super-hero-to-legendary/phase-1-type-level-typescript/02-template-literal-types.md)
- [ ] [03 Library-quality TypeScript: declaration files, strictness flags, API design](../tutorials/web/301-super-hero-to-legendary/phase-1-type-level-typescript/03-library-quality-typescript.md)

**Phase 2: systems**
- [ ] [04 Design systems and design tokens](../tutorials/web/301-super-hero-to-legendary/phase-2-systems/04-design-systems-tokens.md)
- [ ] [05 Monorepos and build tooling](../tutorials/web/301-super-hero-to-legendary/phase-2-systems/05-monorepos-build-tooling.md)
- [ ] [06 API clients generated from OpenAPI](../tutorials/web/301-super-hero-to-legendary/phase-2-systems/06-openapi-clients.md)

**Phase 3: production web**
- [ ] [07 Performance budgets and browser internals](../tutorials/web/301-super-hero-to-legendary/phase-3-production-web/07-performance-budgets.md)
- [ ] [08 Security hardening](../tutorials/web/301-super-hero-to-legendary/phase-3-production-web/08-security-hardening.md)
- [ ] [09 Micro-frontends, release strategy and a production readiness checklist](../tutorials/web/301-super-hero-to-legendary/phase-3-production-web/09-micro-frontends-release-readiness.md)

Badge when all 9 are ticked: **Web 301 done**

## Go

Track overview: [tutorials/go/](../tutorials/go/).

### Go 101 Zero to Hero (12 lessons)

**Phase 1: foundations**
- [ ] [01 Hello, Go](../tutorials/go/101-zero-to-hero/phase-1-foundations/01-hello-go.md)
- [ ] [02 Variables and types](../tutorials/go/101-zero-to-hero/phase-1-foundations/02-variables-and-types.md)
- [ ] [03 Input and math](../tutorials/go/101-zero-to-hero/phase-1-foundations/03-input-and-math.md)
- [ ] [04 Making decisions](../tutorials/go/101-zero-to-hero/phase-1-foundations/04-making-decisions.md)

**Phase 2: building blocks**
- [ ] [05 Loops](../tutorials/go/101-zero-to-hero/phase-2-building-blocks/05-loops.md)
- [ ] [06 Functions](../tutorials/go/101-zero-to-hero/phase-2-building-blocks/06-functions.md)
- [ ] [07 Slices and maps](../tutorials/go/101-zero-to-hero/phase-2-building-blocks/07-slices-and-maps.md)
- [ ] [08 Files](../tutorials/go/101-zero-to-hero/phase-2-building-blocks/08-files.md)

**Phase 3: real programs**
- [ ] [09 Errors](../tutorials/go/101-zero-to-hero/phase-3-real-programs/09-errors.md)
- [ ] [10 Structs and methods](../tutorials/go/101-zero-to-hero/phase-3-real-programs/10-structs-and-methods.md)
- [ ] [11 Interfaces and packages](../tutorials/go/101-zero-to-hero/phase-3-real-programs/11-interfaces-and-packages.md)
- [ ] [12 Project: expense tracker](../tutorials/go/101-zero-to-hero/phase-3-real-programs/12-expense-tracker.md)

Badge when all 12 are ticked: **Go 101 done**

### Go 201 Hero to Super Hero (10 lessons)

**Phase 1: core skills**
- [ ] [01 Interfaces, embedding and small interfaces](../tutorials/go/201-hero-to-super-hero/phase-1-core-skills/01-interfaces-and-embedding.md)
- [ ] [02 Goroutines and channels](../tutorials/go/201-hero-to-super-hero/phase-1-core-skills/02-goroutines-and-channels.md)
- [ ] [03 sync, context and cancellation](../tutorials/go/201-hero-to-super-hero/phase-1-core-skills/03-sync-context-cancellation.md)
- [ ] [04 Generics](../tutorials/go/201-hero-to-super-hero/phase-1-core-skills/04-generics.md)

**Phase 2: HTTP and JSON**
- [ ] [05 net/http server: ServeMux patterns, handlers and middleware](../tutorials/go/201-hero-to-super-hero/phase-2-http-and-json/05-net-http-server.md)
- [ ] [06 JSON DTOs, validation and problem+json errors](../tutorials/go/201-hero-to-super-hero/phase-2-http-and-json/06-json-dtos-and-problems.md)
- [ ] [07 Configuration, slog logging and graceful shutdown](../tutorials/go/201-hero-to-super-hero/phase-2-http-and-json/07-config-slog-shutdown.md)

**Phase 3: data and security**
- [ ] [08 Postgres with pgx: pool, queries, transactions and a stored function](../tutorials/go/201-hero-to-super-hero/phase-3-data-and-security/08-postgres-with-pgx.md)
- [ ] [09 Authentication middleware: JWT validation basics](../tutorials/go/201-hero-to-super-hero/phase-3-data-and-security/09-auth-middleware-jwt.md)

**Phase 4: quality and ship**
- [ ] [10 Testing, and a mini project: the notes API in a container](../tutorials/go/201-hero-to-super-hero/phase-4-quality-and-ship/10-testing-and-notes-api.md)

Badge when all 10 are ticked: **Go 201 done**

### Go 301 Super Hero to Legendary (9 lessons)

**Phase 1: concurrency and performance**
- [ ] [01 Concurrency patterns: worker pools, pipelines, fan-out and fan-in, errgroup, leak prevention](../tutorials/go/301-super-hero-to-legendary/phase-1-concurrency-and-performance/01-concurrency-patterns.md)
- [ ] [02 The memory model, data races and the race detector](../tutorials/go/301-super-hero-to-legendary/phase-1-concurrency-and-performance/02-memory-model-and-race-detector.md)
- [ ] [03 Profiling with pprof and benchmarks: measure first, then change one thing](../tutorials/go/301-super-hero-to-legendary/phase-1-concurrency-and-performance/03-profiling-and-benchmarks.md)

**Phase 2: architecture and services**
- [ ] [04 Clean architecture in Go: packages, interfaces at the consumer, dependency direction](../tutorials/go/301-super-hero-to-legendary/phase-2-architecture-and-services/04-clean-architecture.md)
- [ ] [05 gRPC services: protobuf, unary and streaming calls, buf](../tutorials/go/301-super-hero-to-legendary/phase-2-architecture-and-services/05-grpc-services.md)
- [ ] [06 Resilience: timeouts, retries with backoff, circuit breakers, rate limiting and idempotency](../tutorials/go/301-super-hero-to-legendary/phase-2-architecture-and-services/06-resilience.md)

**Phase 3: production**
- [ ] [07 Observability: slog logs, Prometheus metrics and OpenTelemetry traces](../tutorials/go/301-super-hero-to-legendary/phase-3-production/07-observability.md)
- [ ] [08 Security and supply chain: govulncheck, secrets, input validation, TLS and service-to-service JWT](../tutorials/go/301-super-hero-to-legendary/phase-3-production/08-security-and-supply-chain.md)
- [ ] [09 Release engineering and the production checklist: build flags, reproducible builds, SBOM, multi-arch images, versioning](../tutorials/go/301-super-hero-to-legendary/phase-3-production/09-release-engineering.md)

Badge when all 9 are ticked: **Go 301 done**

## Rust

Track overview: [tutorials/rust/](../tutorials/rust/).

### Rust 101 Zero to Hero (12 lessons)

**Phase 1: foundations**
- [ ] [01 Hello, Rust](../tutorials/rust/101-zero-to-hero/phase-1-foundations/01-hello-rust.md)
- [ ] [02 Variables and types](../tutorials/rust/101-zero-to-hero/phase-1-foundations/02-variables-and-types.md)
- [ ] [03 Input and math](../tutorials/rust/101-zero-to-hero/phase-1-foundations/03-input-and-math.md)
- [ ] [04 Making decisions](../tutorials/rust/101-zero-to-hero/phase-1-foundations/04-making-decisions.md)

**Phase 2: building blocks**
- [ ] [05 Loops](../tutorials/rust/101-zero-to-hero/phase-2-building-blocks/05-loops.md)
- [ ] [06 Functions](../tutorials/rust/101-zero-to-hero/phase-2-building-blocks/06-functions.md)
- [ ] [07 Vectors and HashMaps](../tutorials/rust/101-zero-to-hero/phase-2-building-blocks/07-vectors-and-hashmaps.md)
- [ ] [08 Files](../tutorials/rust/101-zero-to-hero/phase-2-building-blocks/08-files.md)

**Phase 3: real programs**
- [ ] [09 Handling errors](../tutorials/rust/101-zero-to-hero/phase-3-real-programs/09-handling-errors.md)
- [ ] [10 Ownership and borrowing basics](../tutorials/rust/101-zero-to-hero/phase-3-real-programs/10-ownership-and-borrowing.md)
- [ ] [11 Structs, enums and impl blocks](../tutorials/rust/101-zero-to-hero/phase-3-real-programs/11-structs-enums-and-impl.md)
- [ ] [12 Project: expense tracker](../tutorials/rust/101-zero-to-hero/phase-3-real-programs/12-expense-tracker.md)

Badge when all 12 are ticked: **Rust 101 done**

### Rust 201 Hero to Super Hero (10 lessons)

**Phase 1: core skills**
- [ ] [01 Lifetimes demystified](../tutorials/rust/201-hero-to-super-hero/phase-1-core-skills/01-lifetimes-demystified.md)
- [ ] [02 Traits and generics](../tutorials/rust/201-hero-to-super-hero/phase-1-core-skills/02-traits-and-generics.md)
- [ ] [03 Iterators and closures](../tutorials/rust/201-hero-to-super-hero/phase-1-core-skills/03-iterators-and-closures.md)
- [ ] [04 Error handling in libraries and apps](../tutorials/rust/201-hero-to-super-hero/phase-1-core-skills/04-errors-in-libraries-and-apps.md)

**Phase 2: async and web**
- [ ] [05 Async Rust and Tokio](../tutorials/rust/201-hero-to-super-hero/phase-2-async-and-web/05-async-rust-and-tokio.md)
- [ ] [06 A web API with Axum](../tutorials/rust/201-hero-to-super-hero/phase-2-async-and-web/06-a-web-api-with-axum.md)

**Phase 3: data and security**
- [ ] [07 Postgres with SQLx](../tutorials/rust/201-hero-to-super-hero/phase-3-data-and-security/07-postgres-with-sqlx.md)
- [ ] [08 Authentication middleware with Tower](../tutorials/rust/201-hero-to-super-hero/phase-3-data-and-security/08-authentication-middleware-with-tower.md)

**Phase 4: quality and ship**
- [ ] [09 Testing Rust code](../tutorials/rust/201-hero-to-super-hero/phase-4-quality-and-ship/09-testing-rust-code.md)
- [ ] [10 Mini project: notes API](../tutorials/rust/201-hero-to-super-hero/phase-4-quality-and-ship/10-mini-project-notes-api.md)

Badge when all 10 are ticked: **Rust 201 done**

### Rust 301 Super Hero to Legendary (9 lessons)

**Phase 1: advanced language**
- [ ] [01 Advanced traits and the type-state pattern](../tutorials/rust/301-super-hero-to-legendary/phase-1-advanced-language/01-advanced-traits-and-type-state.md)
- [ ] [02 Unsafe Rust and FFI](../tutorials/rust/301-super-hero-to-legendary/phase-1-advanced-language/02-unsafe-rust-and-ffi.md)
- [ ] [03 Declarative and procedural macros](../tutorials/rust/301-super-hero-to-legendary/phase-1-advanced-language/03-macros.md)
- [ ] [04 Send, Sync and fearless concurrency](../tutorials/rust/301-super-hero-to-legendary/phase-1-advanced-language/04-send-sync-and-fearless-concurrency.md)

**Phase 2: architecture and performance**
- [ ] [05 Hexagonal architecture in Rust](../tutorials/rust/301-super-hero-to-legendary/phase-2-architecture-and-performance/05-hexagonal-architecture.md)
- [ ] [06 Performance and benchmarks](../tutorials/rust/301-super-hero-to-legendary/phase-2-architecture-and-performance/06-performance-and-benchmarks.md)
- [ ] [07 gRPC with tonic](../tutorials/rust/301-super-hero-to-legendary/phase-2-architecture-and-performance/07-grpc-with-tonic.md)

**Phase 3: production**
- [ ] [08 Supply chain and security](../tutorials/rust/301-super-hero-to-legendary/phase-3-production/08-supply-chain-and-security.md)
- [ ] [09 WebAssembly, release engineering and the production review](../tutorials/rust/301-super-hero-to-legendary/phase-3-production/09-webassembly-and-release-engineering.md)

Badge when all 9 are ticked: **Rust 301 done**

## C language

Track overview: [tutorials/c/](../tutorials/c/). The C 301 level is not written yet.

### C 101 Zero to Hero (12 lessons)

**Phase 1: foundations**
- [ ] [01 Hello, C: install and first program](../tutorials/c/101-zero-to-hero/phase-1-foundations/01-hello-c.md)
- [ ] [02 Types, printf and scanf](../tutorials/c/101-zero-to-hero/phase-1-foundations/02-types-printf-scanf.md)
- [ ] [03 Making decisions](../tutorials/c/101-zero-to-hero/phase-1-foundations/03-making-decisions.md)
- [ ] [04 Loops](../tutorials/c/101-zero-to-hero/phase-1-foundations/04-loops.md)

**Phase 2: building blocks**
- [ ] [05 Functions](../tutorials/c/101-zero-to-hero/phase-2-building-blocks/05-functions.md)
- [ ] [06 Arrays and strings](../tutorials/c/101-zero-to-hero/phase-2-building-blocks/06-arrays-and-strings.md)
- [ ] [07 Pointers](../tutorials/c/101-zero-to-hero/phase-2-building-blocks/07-pointers.md)
- [ ] [08 Structs](../tutorials/c/101-zero-to-hero/phase-2-building-blocks/08-structs.md)
- [ ] [09 Headers and multiple files](../tutorials/c/101-zero-to-hero/phase-2-building-blocks/09-headers-and-multiple-files.md)

**Phase 3: real programs**
- [ ] [10 Memory and common bugs](../tutorials/c/101-zero-to-hero/phase-3-real-programs/10-memory-and-bugs.md)
- [ ] [11 Files](../tutorials/c/101-zero-to-hero/phase-3-real-programs/11-files.md)
- [ ] [12 Project: expense tracker](../tutorials/c/101-zero-to-hero/phase-3-real-programs/12-expense-tracker.md)

Badge when all 12 are ticked: **C 101 done**

### C 201 Hero to Super Hero (11 lessons)

**Phase 1: data and errors**
- [ ] [01 Dynamic arrays and linked lists](../tutorials/c/201-hero-to-super-hero/phase-1-data-and-errors/01-dynamic-arrays-and-lists.md)
- [ ] [02 Hash tables](../tutorials/c/201-hero-to-super-hero/phase-1-data-and-errors/02-hash-tables.md)
- [ ] [03 Error-handling patterns: return codes, errno and goto cleanup](../tutorials/c/201-hero-to-super-hero/phase-1-data-and-errors/03-error-handling-patterns.md)

**Phase 2: safety and tools**
- [ ] [04 Modules and opaque types](../tutorials/c/201-hero-to-super-hero/phase-2-safety-and-tools/04-modules-and-opaque-types.md)
- [ ] [05 Undefined behavior](../tutorials/c/201-hero-to-super-hero/phase-2-safety-and-tools/05-undefined-behavior.md)
- [ ] [06 Sanitizers and Valgrind](../tutorials/c/201-hero-to-super-hero/phase-2-safety-and-tools/06-sanitizers-and-valgrind.md)
- [ ] [07 Unit testing with a tiny harness](../tutorials/c/201-hero-to-super-hero/phase-2-safety-and-tools/07-unit-testing-with-a-tiny-harness.md)
- [ ] [08 Static analysis and warnings](../tutorials/c/201-hero-to-super-hero/phase-2-safety-and-tools/08-static-analysis-and-warnings.md)

**Phase 3: desktop**
- [ ] [09 File formats: binary and text, byte order, versions](../tutorials/c/201-hero-to-super-hero/phase-3-desktop/09-file-formats.md)
- [ ] [10 A window and an event loop with SDL3](../tutorials/c/201-hero-to-super-hero/phase-3-desktop/10-window-and-event-loop-sdl3.md)
- [ ] [11 Project: Dot Pad, a desktop drawing program](../tutorials/c/201-hero-to-super-hero/phase-3-desktop/11-project-dot-pad.md)

Badge when all 11 are ticked: **C 201 done**

## C++

Track overview: [tutorials/cpp/](../tutorials/cpp/). C++ 301 is written (draft); C 301 is not.

### C++ 101 Zero to Hero (12 lessons)

**Phase 1: foundations**
- [ ] [01 Hello, C++](../tutorials/cpp/101-zero-to-hero/phase-1-foundations/01-hello-cpp.md)
- [ ] [02 Types and output](../tutorials/cpp/101-zero-to-hero/phase-1-foundations/02-types-and-output.md)
- [ ] [03 Input and decisions](../tutorials/cpp/101-zero-to-hero/phase-1-foundations/03-input-and-decisions.md)
- [ ] [04 Loops](../tutorials/cpp/101-zero-to-hero/phase-1-foundations/04-loops.md)

**Phase 2: building blocks**
- [ ] [05 Functions and references](../tutorials/cpp/101-zero-to-hero/phase-2-building-blocks/05-functions-and-references.md)
- [ ] [06 Strings and vectors](../tutorials/cpp/101-zero-to-hero/phase-2-building-blocks/06-strings-and-vectors.md)
- [ ] [07 Maps and algorithms](../tutorials/cpp/101-zero-to-hero/phase-2-building-blocks/07-maps-and-algorithms.md)
- [ ] [08 Pointers and references](../tutorials/cpp/101-zero-to-hero/phase-2-building-blocks/08-pointers-and-references.md)

**Phase 3: real programs**
- [ ] [09 Classes and RAII](../tutorials/cpp/101-zero-to-hero/phase-3-real-programs/09-classes-and-raii.md)
- [ ] [10 Smart pointers](../tutorials/cpp/101-zero-to-hero/phase-3-real-programs/10-smart-pointers.md)
- [ ] [11 Files and errors](../tutorials/cpp/101-zero-to-hero/phase-3-real-programs/11-files-and-errors.md)
- [ ] [12 Project: expense tracker](../tutorials/cpp/101-zero-to-hero/phase-3-real-programs/12-expense-tracker.md)

Badge when all 12 are ticked: **C++ 101 done**

### C++ 201 Hero to Super Hero (11 lessons)

**Phase 1: modern language**
- [ ] [01 Optional, variant and structured bindings](../tutorials/cpp/201-hero-to-super-hero/phase-1-modern-language/01-optional-variant-bindings.md)
- [ ] [02 Views: string_view and span](../tutorials/cpp/201-hero-to-super-hero/phase-1-modern-language/02-views-string-view-span.md)
- [ ] [03 STL algorithms and ranges](../tutorials/cpp/201-hero-to-super-hero/phase-1-modern-language/03-algorithms-and-ranges.md)
- [ ] [04 Templates and concepts](../tutorials/cpp/201-hero-to-super-hero/phase-1-modern-language/04-templates-and-concepts.md)
- [ ] [05 Move semantics and smart pointers](../tutorials/cpp/201-hero-to-super-hero/phase-1-modern-language/05-move-semantics-and-smart-pointers.md)

**Phase 2: tools and quality**
- [ ] [06 Errors: exceptions and std::expected](../tutorials/cpp/201-hero-to-super-hero/phase-2-tools-and-quality/06-errors-exceptions-and-expected.md)
- [ ] [07 Dependencies and CMake presets with vcpkg](../tutorials/cpp/201-hero-to-super-hero/phase-2-tools-and-quality/07-vcpkg-and-cmake-presets.md)
- [ ] [08 Unit tests and sanitizers](../tutorials/cpp/201-hero-to-super-hero/phase-2-tools-and-quality/08-unit-tests-and-sanitizers.md)

**Phase 3: desktop and data**
- [ ] [09 SQLite from C++](../tutorials/cpp/201-hero-to-super-hero/phase-3-desktop-and-data/09-sqlite-from-cpp.md)
- [ ] [10 A desktop window with Dear ImGui](../tutorials/cpp/201-hero-to-super-hero/phase-3-desktop-and-data/10-desktop-window-imgui.md)
- [ ] [11 Project: Pocket Notes](../tutorials/cpp/201-hero-to-super-hero/phase-3-desktop-and-data/11-project-pocket-notes.md)

Badge when all 11 are ticked: **C++ 201 done**

### C++ 301 Super Hero to Legendary (9 lessons)

- [ ] [01 Compile-time programming: constexpr, consteval and fold expressions](../tutorials/cpp/301-super-hero-to-legendary/phase-1-advanced-language/01-compile-time-programming.md)
- [ ] [02 Concepts, type traits and CRTP](../tutorials/cpp/301-super-hero-to-legendary/phase-1-advanced-language/02-concepts-traits-and-crtp.md)
- [ ] [03 Coroutines: generators, tasks and awaitables](../tutorials/cpp/301-super-hero-to-legendary/phase-1-advanced-language/03-coroutines.md)
- [ ] [04 Threads, stop tokens and synchronisation](../tutorials/cpp/301-super-hero-to-legendary/phase-2-concurrency-and-performance/04-threads-and-synchronisation.md)
- [ ] [05 Atomics, the memory model and ThreadSanitizer](../tutorials/cpp/301-super-hero-to-legendary/phase-2-concurrency-and-performance/05-atomics-and-the-memory-model.md)
- [ ] [06 Measure first: benchmarks, allocation and caches](../tutorials/cpp/301-super-hero-to-legendary/phase-2-concurrency-and-performance/06-measure-first-performance.md)
- [ ] [07 The C ABI, shared libraries and plugins](../tutorials/cpp/301-super-hero-to-legendary/phase-3-interop-and-production/07-c-abi-shared-libraries-and-plugins.md)
- [ ] [08 Enforcement, hardening and fuzzing](../tutorials/cpp/301-super-hero-to-legendary/phase-3-interop-and-production/08-enforcement-hardening-and-fuzzing.md)
- [ ] [09 Packaging, supply chain and the production review](../tutorials/cpp/301-super-hero-to-legendary/phase-3-interop-and-production/09-packaging-and-the-production-review.md)

Badge when all 9 are ticked: **C++ 301 done**

## Docker

Track folder: [tutorials/docker/](../tutorials/docker/).

### Docker 101 Zero to Hero (8 lessons)

**Phase 1: containers**
- [ ] [01 What is a container + install Docker](../tutorials/docker/101-zero-to-hero/phase-1-containers/01-what-is-a-container.md)
- [ ] [02 Images and containers](../tutorials/docker/101-zero-to-hero/phase-1-containers/02-images-and-containers.md)
- [ ] [03 Your first Dockerfile](../tutorials/docker/101-zero-to-hero/phase-1-containers/03-your-first-dockerfile.md)
- [ ] [04 Data that survives](../tutorials/docker/101-zero-to-hero/phase-1-containers/04-data-that-survives.md)

**Phase 2: Compose**
- [ ] [05 Environment variables and secrets](../tutorials/docker/101-zero-to-hero/phase-2-compose/05-environment-and-secrets.md)
- [ ] [06 Networks and Compose basics](../tutorials/docker/101-zero-to-hero/phase-2-compose/06-networks-and-compose.md)
- [ ] [07 Healthchecks, logs and cleaning up](../tutorials/docker/101-zero-to-hero/phase-2-compose/07-healthchecks-and-cleanup.md)
- [ ] [08 Project: a two-service app](../tutorials/docker/101-zero-to-hero/phase-2-compose/08-two-service-project.md)

Badge when all 8 are ticked: **Docker 101 done**

### Docker 201 Hero to Super Hero (10 lessons)

**Phase 1: better images**
- [ ] [01 Multi-stage builds](../tutorials/docker/201-hero-to-super-hero/phase-1-better-images/01-multi-stage-builds.md)
- [ ] [02 Build cache, BuildKit and .dockerignore tuning](../tutorials/docker/201-hero-to-super-hero/phase-1-better-images/02-build-cache-and-buildkit.md)
- [ ] [03 Non-root users, read-only filesystems, capabilities and hardening](../tutorials/docker/201-hero-to-super-hero/phase-1-better-images/03-non-root-and-hardening.md)
- [ ] [04 Image scanning and supply-chain basics](../tutorials/docker/201-hero-to-super-hero/phase-1-better-images/04-scanning-and-supply-chain.md)

**Phase 2: Compose in depth**
- [ ] [05 Compose profiles, overrides and extension fields](../tutorials/docker/201-hero-to-super-hero/phase-2-compose-in-depth/05-profiles-overrides-extensions.md)
- [ ] [06 Secrets and configs](../tutorials/docker/201-hero-to-super-hero/phase-2-compose-in-depth/06-secrets-and-configs.md)
- [ ] [07 Networking in depth and resource limits](../tutorials/docker/201-hero-to-super-hero/phase-2-compose-in-depth/07-networking-and-limits.md)

**Phase 3: workflows**
- [ ] [08 Dev containers and bind-mount dev loops](../tutorials/docker/201-hero-to-super-hero/phase-3-workflows/08-dev-containers.md)
- [ ] [09 CI builds with GitHub Actions and registries](../tutorials/docker/201-hero-to-super-hero/phase-3-workflows/09-ci-with-github-actions.md)
- [ ] [10 Backups, upgrades and cleanup](../tutorials/docker/201-hero-to-super-hero/phase-3-workflows/10-backups-and-upgrades.md)

Badge when all 10 are ticked: **Docker 201 done**

### Docker 301 Super Hero to Legendary (9 lessons)

**Phase 1: secure supply chain**
- [ ] [01 Threat model for containers and images](../tutorials/docker/301-super-hero-to-legendary/phase-1-secure-supply-chain/01-threat-model-for-containers.md)
- [ ] [02 Image provenance: SBOM, signing, digest pinning and base-image policy](../tutorials/docker/301-super-hero-to-legendary/phase-1-secure-supply-chain/02-image-provenance-sbom-and-signing.md)
- [ ] [03 Runtime hardening: seccomp, AppArmor, user namespaces, rootless Docker and read-only roots](../tutorials/docker/301-super-hero-to-legendary/phase-1-secure-supply-chain/03-runtime-hardening.md)

**Phase 2: registries and orchestration**
- [ ] [04 Registries and promotion pipelines: tags, digests, retention and private registries](../tutorials/docker/301-super-hero-to-legendary/phase-2-registries-and-orchestration/04-registries-and-promotion-pipelines.md)
- [ ] [05 From Compose to Kubernetes: the mental model with every manifest in full](../tutorials/docker/301-super-hero-to-legendary/phase-2-registries-and-orchestration/05-from-compose-to-kubernetes.md)
- [ ] [06 Helm, Kustomize and rollout strategies](../tutorials/docker/301-super-hero-to-legendary/phase-2-registries-and-orchestration/06-helm-kustomize-and-rollouts.md)

**Phase 3: operations**
- [ ] [07 Observability for containers: logs, metrics and traces with Prometheus, Grafana and an OpenTelemetry collector](../tutorials/docker/301-super-hero-to-legendary/phase-3-operations/07-observability-for-containers.md)
- [ ] [08 Resource management, autoscaling concepts and cost](../tutorials/docker/301-super-hero-to-legendary/phase-3-operations/08-resources-autoscaling-and-cost.md)
- [ ] [09 Production readiness: runbooks, backup and restore drills, upgrades and a review](../tutorials/docker/301-super-hero-to-legendary/phase-3-operations/09-production-readiness.md)

Badge when all 9 are ticked: **Docker 301 done**

## Databases (PostgreSQL)

Track folder: [tutorials/databases/](../tutorials/databases/).

### Databases 101 Zero to Hero (12 lessons)

**Phase 1: first queries**
- [ ] [01 What a database is](../tutorials/databases/101-zero-to-hero/phase-1-first-queries/01-what-a-database-is.md)
- [ ] [02 Connect with a tool](../tutorials/databases/101-zero-to-hero/phase-1-first-queries/02-connect-with-a-tool.md)
- [ ] [03 Tables and data types](../tutorials/databases/101-zero-to-hero/phase-1-first-queries/03-tables-and-data-types.md)
- [ ] [04 Reading data](../tutorials/databases/101-zero-to-hero/phase-1-first-queries/04-reading-data.md)

**Phase 2: shaping data**
- [ ] [05 Changing data](../tutorials/databases/101-zero-to-hero/phase-2-shaping-data/05-changing-data.md)
- [ ] [06 Keys and relationships](../tutorials/databases/101-zero-to-hero/phase-2-shaping-data/06-keys-and-relationships.md)
- [ ] [07 Joining tables](../tutorials/databases/101-zero-to-hero/phase-2-shaping-data/07-joining-tables.md)
- [ ] [08 Summaries](../tutorials/databases/101-zero-to-hero/phase-2-shaping-data/08-summaries.md)

**Phase 3: designing**
- [ ] [09 Good design](../tutorials/databases/101-zero-to-hero/phase-3-designing/09-good-design.md)
- [ ] [10 Transactions](../tutorials/databases/101-zero-to-hero/phase-3-designing/10-transactions.md)
- [ ] [11 Indexes and EXPLAIN](../tutorials/databases/101-zero-to-hero/phase-3-designing/11-indexes-and-explain.md)
- [ ] [12 Project: a library database](../tutorials/databases/101-zero-to-hero/phase-3-designing/12-library-project.md)

Badge when all 12 are ticked: **Databases 101 done**

### Databases 201 Hero to Super Hero (11 lessons)

**Phase 1: schema design**
- [ ] [01 Data modeling and normalization to 3NF](../tutorials/databases/201-hero-to-super-hero/phase-1-schema-design/01-data-modeling-and-3nf.md)
- [ ] [02 Constraints, domains, enums and types done right](../tutorials/databases/201-hero-to-super-hero/phase-1-schema-design/02-constraints-domains-and-types.md)
- [ ] [03 Migrations with plain SQL and a small runner](../tutorials/databases/201-hero-to-super-hero/phase-1-schema-design/03-plain-sql-migrations.md)

**Phase 2: querying**
- [ ] [04 CTEs and recursive queries](../tutorials/databases/201-hero-to-super-hero/phase-2-querying/04-ctes-and-recursive-queries.md)
- [ ] [05 Window functions](../tutorials/databases/201-hero-to-super-hero/phase-2-querying/05-window-functions.md)
- [ ] [06 JSONB without abandoning a schema](../tutorials/databases/201-hero-to-super-hero/phase-2-querying/06-jsonb.md)
- [ ] [07 Indexes in depth and reading EXPLAIN](../tutorials/databases/201-hero-to-super-hero/phase-2-querying/07-indexes-and-explain.md)

**Phase 3: the programmable database**
- [ ] [08 Views and materialized views](../tutorials/databases/201-hero-to-super-hero/phase-3-programmable-database/08-views-and-materialized-views.md)
- [ ] [09 Functions and stored procedures](../tutorials/databases/201-hero-to-super-hero/phase-3-programmable-database/09-functions-and-procedures.md)
- [ ] [10 Triggers for updated_at and an audit trail](../tutorials/databases/201-hero-to-super-hero/phase-3-programmable-database/10-triggers-and-auditing.md)

**Phase 4: operations and security**
- [ ] [11 Roles, row-level security, backups and pooling](../tutorials/databases/201-hero-to-super-hero/phase-4-operations-and-security/11-roles-rls-backup-and-pooling.md)

Badge when all 11 are ticked: **Databases 201 done**

### Databases 301 Super Hero to Legendary (10 lessons)

**Phase 1: performance**
- [ ] [01 Query tuning as a method: pg_stat_statements, EXPLAIN (ANALYZE, BUFFERS) and anti-patterns](../tutorials/databases/301-super-hero-to-legendary/phase-1-performance/01-query-tuning-method.md)
- [ ] [02 Statistics, vacuum, autovacuum and bloat](../tutorials/databases/301-super-hero-to-legendary/phase-1-performance/02-statistics-vacuum-and-bloat.md)
- [ ] [03 Partitioning: range, list, hash, pruning and maintenance](../tutorials/databases/301-super-hero-to-legendary/phase-1-performance/03-partitioning.md)

**Phase 2: concurrency and integrity**
- [ ] [04 Transactions, isolation levels and locking](../tutorials/databases/301-super-hero-to-legendary/phase-2-concurrency-and-integrity/04-transactions-isolation-and-locking.md)
- [ ] [05 Connection pooling: PgBouncer concepts and pool sizing by reasoning](../tutorials/databases/301-super-hero-to-legendary/phase-2-concurrency-and-integrity/05-connection-pooling.md)

**Phase 3: security and multi-tenancy**
- [ ] [06 Row-level security in depth: policies, performance rules and testing](../tutorials/databases/301-super-hero-to-legendary/phase-3-security-and-multitenancy/06-row-level-security-in-depth.md)
- [ ] [07 Multi-tenant designs: shared tables, schema per tenant, database per tenant](../tutorials/databases/301-super-hero-to-legendary/phase-3-security-and-multitenancy/07-multi-tenant-designs.md)

**Phase 4: scale and operations**
- [ ] [08 Replication and high availability: streaming replication, failover and WAL/PITR backups](../tutorials/databases/301-super-hero-to-legendary/phase-4-scale-and-operations/08-replication-and-high-availability.md)
- [ ] [09 pgvector and search: embeddings, ivfflat and hnsw indexes, full-text search](../tutorials/databases/301-super-hero-to-legendary/phase-4-scale-and-operations/09-pgvector-and-search.md)
- [ ] [10 Other engines: SQL Server and SQLite differences, and a production readiness review](../tutorials/databases/301-super-hero-to-legendary/phase-4-scale-and-operations/10-other-engines-and-readiness.md)

Badge when all 10 are ticked: **Databases 301 done**

## Angular

Track overview: [tutorials/angular/](../tutorials/angular/).

### Angular 101 Zero to Hero (12 lessons)

**Phase 1: first app**
- [ ] [01 Install Node and the Angular CLI, create and run your first app](../tutorials/angular/101-zero-to-hero/phase-1-first-app/01-install-node-and-first-app.md)
- [ ] [02 Project tour and standalone components](../tutorials/angular/101-zero-to-hero/phase-1-first-app/02-project-tour-and-standalone-components.md)
- [ ] [03 Templates and data binding](../tutorials/angular/101-zero-to-hero/phase-1-first-app/03-templates-and-data-binding.md)
- [ ] [04 Control flow (@if, @for, @switch) and signals basics](../tutorials/angular/101-zero-to-hero/phase-1-first-app/04-control-flow-and-signals-basics.md)

**Phase 2: building**
- [ ] [05 Component inputs and outputs](../tutorials/angular/101-zero-to-hero/phase-2-building/05-component-inputs-and-outputs.md)
- [ ] [06 Forms: template-driven first, then a reactive introduction](../tutorials/angular/101-zero-to-hero/phase-2-building/06-forms-template-driven-then-reactive.md)
- [ ] [07 Routing](../tutorials/angular/101-zero-to-hero/phase-2-building/07-routing.md)
- [ ] [08 Services and dependency injection](../tutorials/angular/101-zero-to-hero/phase-2-building/08-services-and-dependency-injection.md)

**Phase 3: data and polish**
- [ ] [09 HttpClient and calling an API](../tutorials/angular/101-zero-to-hero/phase-3-data-and-polish/09-httpclient-and-calling-an-api.md)
- [ ] [10 Styling and accessibility](../tutorials/angular/101-zero-to-hero/phase-3-data-and-polish/10-styling-and-accessibility.md)
- [ ] [11 Pipes and component lifecycle basics](../tutorials/angular/101-zero-to-hero/phase-3-data-and-polish/11-pipes-and-lifecycle-basics.md)
- [ ] [12 Project: a task list app](../tutorials/angular/101-zero-to-hero/phase-3-data-and-polish/12-project-task-list-app.md)

Badge when all 12 are ticked: **Angular 101 done**

### Angular 201 Hero to Super Hero (10 lessons)

**Phase 1: signals and state**
- [ ] [01 Signals in depth: computed, effect and linkedSignal](../tutorials/angular/201-hero-to-super-hero/phase-1-signals-and-state/01-signals-in-depth.md)
- [ ] [02 RxJS essentials and signal interop](../tutorials/angular/201-hero-to-super-hero/phase-1-signals-and-state/02-rxjs-essentials-and-signal-interop.md)
- [ ] [03 State patterns: a store service with signals](../tutorials/angular/201-hero-to-super-hero/phase-1-signals-and-state/03-state-patterns-service-with-signals.md)

**Phase 2: HTTP and auth**
- [ ] [04 HTTP interceptors and problem+json error handling](../tutorials/angular/201-hero-to-super-hero/phase-2-http-and-auth/04-http-interceptors-and-problem-json.md)
- [ ] [05 A typed API client from OpenAPI (ng-openapi-gen)](../tutorials/angular/201-hero-to-super-hero/phase-2-http-and-auth/05-typed-api-client-from-openapi.md)
- [ ] [06 OIDC login with PKCE and route guards (angular-oauth2-oidc, Keycloak realm tasksteams)](../tutorials/angular/201-hero-to-super-hero/phase-2-http-and-auth/06-oidc-login-pkce-and-route-guards.md)

**Phase 3: architecture and quality**
- [ ] [07 Reactive forms and validation](../tutorials/angular/201-hero-to-super-hero/phase-3-architecture-and-quality/07-reactive-forms-and-validation.md)
- [ ] [08 Lazy routes, resolvers and performance (OnPush, zoneless note)](../tutorials/angular/201-hero-to-super-hero/phase-3-architecture-and-quality/08-lazy-routes-resolvers-and-performance.md)
- [ ] [09 Accessibility and i18n basics](../tutorials/angular/201-hero-to-super-hero/phase-3-architecture-and-quality/09-accessibility-and-i18n-basics.md)
- [ ] [10 Project: a task board against the platform contract](../tutorials/angular/201-hero-to-super-hero/phase-3-architecture-and-quality/10-project-task-board.md)

Badge when all 10 are ticked: **Angular 201 done**

### Angular 301 Super Hero to Legendary (10 lessons)

**Phase 1: architecture and performance**
- [ ] [01 Feature slices, boundaries and workspace libraries](../tutorials/angular/301-super-hero-to-legendary/phase-1-architecture-and-performance/01-feature-slices-and-boundaries.md)
- [ ] [02 A design system with tokens and themes](../tutorials/angular/301-super-hero-to-legendary/phase-1-architecture-and-performance/02-design-system-and-tokens.md)
- [ ] [03 Performance: zoneless, OnPush, @defer, budgets and Core Web Vitals](../tutorials/angular/301-super-hero-to-legendary/phase-1-architecture-and-performance/03-performance-zoneless-defer-and-vitals.md)

**Phase 2: rendering and delivery**
- [ ] [04 SSR, hydration, incremental hydration and render modes](../tutorials/angular/301-super-hero-to-legendary/phase-2-rendering-and-delivery/04-ssr-hydration-and-render-modes.md)
- [ ] [05 Accessibility at scale: focus, announcements, dialogs and audits](../tutorials/angular/301-super-hero-to-legendary/phase-2-rendering-and-delivery/05-accessibility-at-scale.md)
- [ ] [06 Micro frontends with Native Federation](../tutorials/angular/301-super-hero-to-legendary/phase-2-rendering-and-delivery/06-micro-frontends-with-native-federation.md)

**Phase 3: production**
- [ ] [07 Observability: errors, logs, traces and privacy](../tutorials/angular/301-super-hero-to-legendary/phase-3-production/07-observability.md)
- [ ] [08 Security: CSP, Trusted Types, token handling and the supply chain](../tutorials/angular/301-super-hero-to-legendary/phase-3-production/08-security-csp-trusted-types-and-supply-chain.md)
- [ ] [09 Upgrade strategy: ng update, migration schematics and a deprecation policy](../tutorials/angular/301-super-hero-to-legendary/phase-3-production/09-upgrade-strategy-and-schematics.md)
- [ ] [10 The production review: a release gate, evidence and a go/no-go](../tutorials/angular/301-super-hero-to-legendary/phase-3-production/10-production-review.md)

Badge when all 10 are ticked: **Angular 301 done**

## React

Track overview: [tutorials/react/](../tutorials/react/).

### React 101 Zero to Hero (12 lessons)

**Phase 1: first app**
- [ ] [01 Install Node, create a Vite React app and run it](../tutorials/react/101-zero-to-hero/phase-1-first-app/01-install-node-and-run-a-vite-app.md)
- [ ] [02 JSX and components](../tutorials/react/101-zero-to-hero/phase-1-first-app/02-jsx-and-components.md)
- [ ] [03 Props and rendering lists](../tutorials/react/101-zero-to-hero/phase-1-first-app/03-props-and-lists.md)
- [ ] [04 State with useState and events](../tutorials/react/101-zero-to-hero/phase-1-first-app/04-state-and-events.md)

**Phase 2: building**
- [ ] [05 Forms and controlled inputs](../tutorials/react/101-zero-to-hero/phase-2-building/05-forms-and-controlled-inputs.md)
- [ ] [06 Effects and fetching data](../tutorials/react/101-zero-to-hero/phase-2-building/06-effects-and-fetching-data.md)
- [ ] [07 Routing with React Router](../tutorials/react/101-zero-to-hero/phase-2-building/07-routing-with-react-router.md)
- [ ] [08 Sharing state: lifting up and context](../tutorials/react/101-zero-to-hero/phase-2-building/08-sharing-state-lifting-and-context.md)

**Phase 3: data and polish**
- [ ] [09 Calling an API with fetch (and a first look at TanStack Query)](../tutorials/react/101-zero-to-hero/phase-3-data-and-polish/09-calling-an-api-with-fetch.md)
- [ ] [10 Styling and accessibility](../tutorials/react/101-zero-to-hero/phase-3-data-and-polish/10-styling-and-accessibility.md)
- [ ] [11 Custom hooks](../tutorials/react/101-zero-to-hero/phase-3-data-and-polish/11-custom-hooks.md)
- [ ] [12 Project: a task list app](../tutorials/react/101-zero-to-hero/phase-3-data-and-polish/12-project-task-list.md)

Badge when all 12 are ticked: **React 101 done**

### React 201 Hero to Super Hero (10 lessons)

**Phase 1: hooks and state**
- [ ] [01 Hooks in depth: useReducer, useRef, useMemo and useCallback](../tutorials/react/201-hero-to-super-hero/phase-1-hooks-and-state/01-hooks-in-depth.md)
- [ ] [02 TanStack Query: queries, mutations and cache invalidation](../tutorials/react/201-hero-to-super-hero/phase-1-hooks-and-state/02-tanstack-query.md)
- [ ] [03 State management options: context versus Zustand](../tutorials/react/201-hero-to-super-hero/phase-1-hooks-and-state/03-state-management-options.md)

**Phase 2: HTTP and auth**
- [ ] [04 A typed API client: openapi-typescript and openapi-fetch](../tutorials/react/201-hero-to-super-hero/phase-2-http-and-auth/04-typed-api-client.md)
- [ ] [05 Error handling: problem+json, status messages and error boundaries](../tutorials/react/201-hero-to-super-hero/phase-2-http-and-auth/05-error-handling.md)
- [ ] [06 OIDC login with PKCE and protected routes](../tutorials/react/201-hero-to-super-hero/phase-2-http-and-auth/06-oidc-login-and-protected-routes.md)

**Phase 3: architecture and quality**
- [ ] [07 Forms and validation](../tutorials/react/201-hero-to-super-hero/phase-3-architecture-and-quality/07-forms-and-validation.md)
- [ ] [08 Performance (memo, code splitting, Suspense)](../tutorials/react/201-hero-to-super-hero/phase-3-architecture-and-quality/08-performance.md)
- [ ] [09 Accessibility](../tutorials/react/201-hero-to-super-hero/phase-3-architecture-and-quality/09-accessibility.md)
- [ ] [10 Project: a task board against the platform contract](../tutorials/react/201-hero-to-super-hero/phase-3-architecture-and-quality/10-project-task-board.md)

Badge when all 10 are ticked: **React 201 done**

### React 301 Super Hero to Legendary (10 lessons)

**Phase 1: architecture and systems**
- [ ] [01 Feature slices and enforced boundaries](../tutorials/react/301-super-hero-to-legendary/phase-1-architecture-and-systems/01-feature-slices-and-boundaries.md)
- [ ] [02 Design tokens and a shared component library](../tutorials/react/301-super-hero-to-legendary/phase-1-architecture-and-systems/02-design-tokens-and-components.md)
- [ ] [03 Accessibility at scale](../tutorials/react/301-super-hero-to-legendary/phase-1-architecture-and-systems/03-accessibility-at-scale.md)
- [ ] [04 Micro-frontends with Module Federation](../tutorials/react/301-super-hero-to-legendary/phase-1-architecture-and-systems/04-micro-frontends.md)

**Phase 2: performance and rendering**
- [ ] [05 React Compiler, memoization and transitions](../tutorials/react/301-super-hero-to-legendary/phase-2-performance-and-rendering/05-react-compiler-and-transitions.md)
- [ ] [06 Virtualization, code splitting and bundle budgets](../tutorials/react/301-super-hero-to-legendary/phase-2-performance-and-rendering/06-virtualization-and-bundle-budgets.md)
- [ ] [07 Server rendering, hydration and Server Components](../tutorials/react/301-super-hero-to-legendary/phase-2-performance-and-rendering/07-server-rendering-and-server-components.md)

**Phase 3: production**
- [ ] [08 Observability: errors, Web Vitals and traces](../tutorials/react/301-super-hero-to-legendary/phase-3-production/08-observability.md)
- [ ] [09 Security and the supply chain](../tutorials/react/301-super-hero-to-legendary/phase-3-production/09-security-and-supply-chain.md)
- [ ] [10 Upgrades and the production review](../tutorials/react/301-super-hero-to-legendary/phase-3-production/10-upgrades-and-production-review.md)

Badge when all 10 are ticked: **React 301 done**

## Flutter

Track folder: [tutorials/flutter/](../tutorials/flutter/). The Flutter 301 level is not written yet.

### Flutter 101 Zero to Hero (12 lessons)

**Phase 1: first app**
- [ ] [01 Install Flutter and the Android toolchain, create and run a first app](../tutorials/flutter/101-zero-to-hero/phase-1-first-app/01-install-and-first-app.md)
- [ ] [02 Dart basics: types, null safety and functions](../tutorials/flutter/101-zero-to-hero/phase-1-first-app/02-dart-basics.md)
- [ ] [03 Dart collections, classes and async basics](../tutorials/flutter/101-zero-to-hero/phase-1-first-app/03-dart-collections-classes-async.md)
- [ ] [04 Widgets and layout](../tutorials/flutter/101-zero-to-hero/phase-1-first-app/04-widgets-and-layout.md)

**Phase 2: building**
- [ ] [05 StatelessWidget, StatefulWidget and setState](../tutorials/flutter/101-zero-to-hero/phase-2-building/05-state-and-setstate.md)
- [ ] [06 Lists, forms and input](../tutorials/flutter/101-zero-to-hero/phase-2-building/06-lists-forms-and-input.md)
- [ ] [07 Navigation](../tutorials/flutter/101-zero-to-hero/phase-2-building/07-navigation.md)
- [ ] [08 Theming and assets](../tutorials/flutter/101-zero-to-hero/phase-2-building/08-theming-and-assets.md)

**Phase 3: data and polish**
- [ ] [09 HTTP and JSON](../tutorials/flutter/101-zero-to-hero/phase-3-data-and-polish/09-http-and-json.md)
- [ ] [10 Local storage with shared_preferences](../tutorials/flutter/101-zero-to-hero/phase-3-data-and-polish/10-local-storage.md)
- [ ] [11 Accessibility and adaptive layout](../tutorials/flutter/101-zero-to-hero/phase-3-data-and-polish/11-accessibility-and-adaptive-layout.md)
- [ ] [12 Project: a task list app](../tutorials/flutter/101-zero-to-hero/phase-3-data-and-polish/12-project-task-list.md)

Badge when all 12 are ticked: **Flutter 101 done**

### Flutter 201 Hero to Super Hero (10 lessons)

**Phase 1: architecture and state**
- [ ] [01 Feature-first structure and MVVM with repositories](../tutorials/flutter/201-hero-to-super-hero/phase-1-architecture-and-state/01-feature-first-and-mvvm.md)
- [ ] [02 State with Riverpod](../tutorials/flutter/201-hero-to-super-hero/phase-1-architecture-and-state/02-state-with-riverpod.md)
- [ ] [03 Navigation with go_router](../tutorials/flutter/201-hero-to-super-hero/phase-1-architecture-and-state/03-navigation-with-go-router.md)

**Phase 2: network and auth**
- [ ] [04 A generated API client (swagger_parser) with dio](../tutorials/flutter/201-hero-to-super-hero/phase-2-network-and-auth/04-generated-api-client.md)
- [ ] [05 Errors and RFC 9457 problem details](../tutorials/flutter/201-hero-to-super-hero/phase-2-network-and-auth/05-errors-and-problem-details.md)
- [ ] [06 OIDC PKCE login with flutter_appauth and secure storage](../tutorials/flutter/201-hero-to-super-hero/phase-2-network-and-auth/06-oidc-pkce-login.md)

**Phase 3: offline and quality**
- [ ] [07 A local database](../tutorials/flutter/201-hero-to-super-hero/phase-3-offline-and-quality/07-local-database.md)
- [ ] [08 Offline cache and a sync queue](../tutorials/flutter/201-hero-to-super-hero/phase-3-offline-and-quality/08-offline-cache-and-sync-queue.md)
- [ ] [09 Accessibility and performance basics](../tutorials/flutter/201-hero-to-super-hero/phase-3-offline-and-quality/09-accessibility-and-performance.md)
- [ ] [10 Project: a task app against the platform contract](../tutorials/flutter/201-hero-to-super-hero/phase-3-offline-and-quality/10-project-task-app.md)

Badge when all 10 are ticked: **Flutter 201 done**

## Kotlin and Jetpack Compose

Track folder: [tutorials/kotlin/](../tutorials/kotlin/). The Kotlin 301 level is not written yet.

### Kotlin 101 Zero to Hero (12 lessons)

**Phase 1: Kotlin basics**
- [ ] [01 Install Android Studio and run your first Kotlin program](../tutorials/kotlin/101-zero-to-hero/phase-1-kotlin-basics/01-install-and-first-program.md)
- [ ] [02 Variables, types and null safety](../tutorials/kotlin/101-zero-to-hero/phase-1-kotlin-basics/02-variables-types-null-safety.md)
- [ ] [03 Functions, collections and lambdas](../tutorials/kotlin/101-zero-to-hero/phase-1-kotlin-basics/03-functions-collections-lambdas.md)
- [ ] [04 Classes, data classes and objects](../tutorials/kotlin/101-zero-to-hero/phase-1-kotlin-basics/04-classes-data-classes-objects.md)

**Phase 2: Compose basics**
- [ ] [05 Your first Compose app](../tutorials/kotlin/101-zero-to-hero/phase-2-compose-basics/05-first-compose-app.md)
- [ ] [06 Layouts and Material 3](../tutorials/kotlin/101-zero-to-hero/phase-2-compose-basics/06-layouts-and-material-3.md)
- [ ] [07 State and recomposition (remember)](../tutorials/kotlin/101-zero-to-hero/phase-2-compose-basics/07-state-and-recomposition.md)
- [ ] [08 Lists (LazyColumn) and navigation](../tutorials/kotlin/101-zero-to-hero/phase-2-compose-basics/08-lists-and-navigation.md)

**Phase 3: data and polish**
- [ ] [09 ViewModel and StateFlow](../tutorials/kotlin/101-zero-to-hero/phase-3-data-and-polish/09-viewmodel-and-stateflow.md)
- [ ] [10 Coroutines intro and calling an HTTP API](../tutorials/kotlin/101-zero-to-hero/phase-3-data-and-polish/10-coroutines-and-http-api.md)
- [ ] [11 Saving data (DataStore, intro to Room)](../tutorials/kotlin/101-zero-to-hero/phase-3-data-and-polish/11-saving-data.md)
- [ ] [12 Project: a task list app](../tutorials/kotlin/101-zero-to-hero/phase-3-data-and-polish/12-project-task-list.md)

Badge when all 12 are ticked: **Kotlin 101 done**

### Kotlin 201 Hero to Super Hero (10 lessons)

**Phase 1: architecture**
- [ ] [01 MVVM and clean layers](../tutorials/kotlin/201-hero-to-super-hero/phase-1-architecture/01-mvvm-and-clean-layers.md)
- [ ] [02 Dependency injection with Hilt](../tutorials/kotlin/201-hero-to-super-hero/phase-1-architecture/02-dependency-injection-hilt.md)
- [ ] [03 Coroutines and Flow in depth](../tutorials/kotlin/201-hero-to-super-hero/phase-1-architecture/03-coroutines-and-flow-in-depth.md)

**Phase 2: network and auth**
- [ ] [04 A generated API client with Retrofit and OkHttp](../tutorials/kotlin/201-hero-to-super-hero/phase-2-network-and-auth/04-generated-api-client.md)
- [ ] [05 Errors and RFC 9457 problem details](../tutorials/kotlin/201-hero-to-super-hero/phase-2-network-and-auth/05-errors-and-problem-details.md)
- [ ] [06 OIDC PKCE login with AppAuth and secure token storage](../tutorials/kotlin/201-hero-to-super-hero/phase-2-network-and-auth/06-oidc-pkce-appauth.md)

**Phase 3: offline and quality**
- [ ] [07 Room](../tutorials/kotlin/201-hero-to-super-hero/phase-3-offline-and-quality/07-room.md)
- [ ] [08 WorkManager and an offline sync queue](../tutorials/kotlin/201-hero-to-super-hero/phase-3-offline-and-quality/08-workmanager-offline-sync.md)
- [ ] [09 Accessibility and performance basics](../tutorials/kotlin/201-hero-to-super-hero/phase-3-offline-and-quality/09-accessibility-and-performance.md)
- [ ] [10 Project: a task app against the platform contract](../tutorials/kotlin/201-hero-to-super-hero/phase-3-offline-and-quality/10-project-task-app.md)

Badge when all 10 are ticked: **Kotlin 201 done**

## Ollama

Track folder: [tutorials/ollama/](../tutorials/ollama/). Ollama runs natively, never in Docker.

### Ollama 101 Zero to Hero (8 lessons)

**Phase 1: first steps**
- [ ] [01 What a local LLM is](../tutorials/ollama/101-zero-to-hero/phase-1-first-steps/01-what-a-local-llm-is.md)
- [ ] [02 Install and check Ollama on your OS](../tutorials/ollama/101-zero-to-hero/phase-1-first-steps/02-install-and-check.md)
- [ ] [03 Pull and chat with a model in the terminal](../tutorials/ollama/101-zero-to-hero/phase-1-first-steps/03-pull-and-chat.md)
- [ ] [04 Talking to the REST API with curl and PowerShell](../tutorials/ollama/101-zero-to-hero/phase-1-first-steps/04-rest-api.md)

**Phase 2: building with Ollama**
- [ ] [05 Python: a chat client with the standard library](../tutorials/ollama/101-zero-to-hero/phase-2-building-with-ollama/05-python-chat-client.md)
- [ ] [06 Prompting basics: roles, examples and structured JSON](../tutorials/ollama/101-zero-to-hero/phase-2-building-with-ollama/06-prompting-basics.md)
- [ ] [07 Embeddings and a tiny semantic search](../tutorials/ollama/101-zero-to-hero/phase-2-building-with-ollama/07-embeddings-search.md)
- [ ] [08 Project: a command-line assistant with conversation memory](../tutorials/ollama/101-zero-to-hero/phase-2-building-with-ollama/08-conversation-assistant.md)

Badge when all 8 are ticked: **Ollama 101 done**

### Ollama 201 Hero to Super Hero (9 lessons)

**Phase 1: customising**
- [ ] [01 Modelfile in depth: parameters, system prompt and template](../tutorials/ollama/201-hero-to-super-hero/phase-1-customising/01-modelfile-in-depth.md)
- [ ] [02 Choosing and comparing models: size, quantisation, context length](../tutorials/ollama/201-hero-to-super-hero/phase-1-customising/02-choosing-and-comparing-models.md)
- [ ] [03 Structured output with JSON schema, and validating it anyway](../tutorials/ollama/201-hero-to-super-hero/phase-1-customising/03-structured-output-and-validation.md)

**Phase 2: integrating**
- [ ] [04 Calling Ollama from C#: HttpClient and streaming](../tutorials/ollama/201-hero-to-super-hero/phase-2-integrating/04-calling-ollama-from-csharp.md)
- [ ] [05 Calling Ollama from TypeScript: fetch and streaming NDJSON](../tutorials/ollama/201-hero-to-super-hero/phase-2-integrating/05-calling-ollama-from-typescript.md)
- [ ] [06 The OpenAI-compatible endpoint, and when to use it](../tutorials/ollama/201-hero-to-super-hero/phase-2-integrating/06-openai-compatible-endpoint.md)

**Phase 3: embeddings**
- [ ] [07 Embeddings in depth: similarity, normalisation and chunk size](../tutorials/ollama/201-hero-to-super-hero/phase-3-embeddings/07-embeddings-in-depth.md)
- [ ] [08 Vector search with Postgres and pgvector](../tutorials/ollama/201-hero-to-super-hero/phase-3-embeddings/08-vector-search-with-pgvector.md)
- [ ] [09 Project: a local semantic search CLI](../tutorials/ollama/201-hero-to-super-hero/phase-3-embeddings/09-project-semantic-search-cli.md)

Badge when all 9 are ticked: **Ollama 201 done**

### Ollama 301 Super Hero to Legendary (8 lessons)

**Phase 1: RAG**
- [ ] [01 RAG architecture: ingest, chunk, embed, retrieve, generate, and how each stage fails](../tutorials/ollama/301-super-hero-to-legendary/phase-1-rag/01-rag-architecture.md)
- [ ] [02 Building the RAG pipeline with citations](../tutorials/ollama/301-super-hero-to-legendary/phase-1-rag/02-pipeline-with-citations.md)
- [ ] [03 Evaluating RAG: golden questions, hit rate, MRR and answer checks](../tutorials/ollama/301-super-hero-to-legendary/phase-1-rag/03-evaluation.md)

**Phase 2: agents and tools**
- [ ] [04 Tool calling with Ollama: schemas, the loop, and safe tool design](../tutorials/ollama/301-super-hero-to-legendary/phase-2-agents-and-tools/04-tool-calling.md)
- [ ] [05 Guardrails: prompt injection, output validation, privacy and logging policy](../tutorials/ollama/301-super-hero-to-legendary/phase-2-agents-and-tools/05-guardrails-and-privacy.md)

**Phase 3: operating**
- [ ] [06 Serving and scaling a local model service](../tutorials/ollama/301-super-hero-to-legendary/phase-3-operating/06-serving-and-scaling.md)
- [ ] [07 Security and deployment: loopback, a reverse proxy with auth and rate limits](../tutorials/ollama/301-super-hero-to-legendary/phase-3-operating/07-security-and-deployment.md)
- [ ] [08 Capstone: a RAG service over the Tasks and Teams docs](../tutorials/ollama/301-super-hero-to-legendary/phase-3-operating/08-capstone-rag-service.md)

Badge when all 8 are ticked: **Ollama 301 done**

## System architecture

Track folder: [tutorials/architecture/](../tutorials/architecture/).

### Architecture 101 Zero to Hero (10 lessons)

**Phase 1: thinking in systems**
- [ ] [01 What architecture is and why diagrams](../tutorials/architecture/101-zero-to-hero/phase-1-thinking-in-systems/01-what-architecture-is.md)
- [ ] [02 Client, server and the request journey](../tutorials/architecture/101-zero-to-hero/phase-1-thinking-in-systems/02-client-server-request-journey.md)
- [ ] [03 Layers and responsibilities](../tutorials/architecture/101-zero-to-hero/phase-1-thinking-in-systems/03-layers-and-responsibilities.md)
- [ ] [04 Data and storage](../tutorials/architecture/101-zero-to-hero/phase-1-thinking-in-systems/04-data-and-storage.md)

**Phase 2: diagram toolkit**
- [ ] [05 Mermaid in depth](../tutorials/architecture/101-zero-to-hero/phase-2-diagram-toolkit/05-mermaid-in-depth.md)
- [ ] [06 The C4 model: context and containers](../tutorials/architecture/101-zero-to-hero/phase-2-diagram-toolkit/06-c4-context-and-containers.md)
- [ ] [07 draw.io: editable diagrams](../tutorials/architecture/101-zero-to-hero/phase-2-diagram-toolkit/07-drawio-editable-diagrams.md)

**Phase 3: documenting decisions**
- [ ] [08 Architecture decision records](../tutorials/architecture/101-zero-to-hero/phase-3-documenting-decisions/08-architecture-decision-records.md)
- [ ] [09 Quality attributes and trade-offs](../tutorials/architecture/101-zero-to-hero/phase-3-documenting-decisions/09-quality-attributes-and-trade-offs.md)
- [ ] [10 Project: document a system end to end](../tutorials/architecture/101-zero-to-hero/phase-3-documenting-decisions/10-document-a-system.md)

Badge when all 10 are ticked: **Architecture 101 done**

### Architecture 201 Hero to Super Hero (10 lessons)

**Phase 1: diagram depth**
- [ ] [01 Sequence diagrams for real flows](../tutorials/architecture/201-hero-to-super-hero/phase-1-diagram-depth/01-sequence-diagrams-real-flows.md)
- [ ] [02 ER and data-flow diagrams](../tutorials/architecture/201-hero-to-super-hero/phase-1-diagram-depth/02-er-and-data-flow-diagrams.md)
- [ ] [03 Deployment and network diagrams in draw.io](../tutorials/architecture/201-hero-to-super-hero/phase-1-diagram-depth/03-deployment-and-network-diagrams.md)

**Phase 2: design choices**
- [ ] [04 REST, events or gRPC: when each](../tutorials/architecture/201-hero-to-super-hero/phase-2-design-choices/04-rest-events-grpc.md)
- [ ] [05 Caching and CDNs](../tutorials/architecture/201-hero-to-super-hero/phase-2-design-choices/05-caching-and-cdns.md)
- [ ] [06 Queues, streams and async work](../tutorials/architecture/201-hero-to-super-hero/phase-2-design-choices/06-queues-streams-async-work.md)
- [ ] [07 Authentication and authorisation architecture](../tutorials/architecture/201-hero-to-super-hero/phase-2-design-choices/07-authn-authz-architecture.md)

**Phase 3: documenting and reviewing**
- [ ] [08 arc42 and architecture documentation as code](../tutorials/architecture/201-hero-to-super-hero/phase-3-documenting-and-reviewing/08-arc42-docs-as-code.md)
- [ ] [09 Quality scenarios and risk analysis (ATAM-lite)](../tutorials/architecture/201-hero-to-super-hero/phase-3-documenting-and-reviewing/09-quality-scenarios-and-risks.md)
- [ ] [10 Project: an architecture package for a system](../tutorials/architecture/201-hero-to-super-hero/phase-3-documenting-and-reviewing/10-project-architecture-package.md)

Badge when all 10 are ticked: **Architecture 201 done**

### Architecture 301 Super Hero to Legendary (9 lessons)

**Phase 1: scale**
- [ ] [01 Scaling from one server to millions](../tutorials/architecture/301-super-hero-to-legendary/phase-1-scale/01-scaling-to-millions.md)
- [ ] [02 Consistency, availability and the CAP and PACELC trade-offs](../tutorials/architecture/301-super-hero-to-legendary/phase-1-scale/02-consistency-cap-pacelc.md)
- [ ] [03 Event-driven architecture, outbox and saga at design level](../tutorials/architecture/301-super-hero-to-legendary/phase-1-scale/03-events-outbox-saga.md)

**Phase 2: resilience and operations**
- [ ] [04 Failure modes, timeouts, retries, bulkheads and graceful degradation](../tutorials/architecture/301-super-hero-to-legendary/phase-2-resilience-and-operations/04-failure-modes-resilience.md)
- [ ] [05 Observability and SLOs: golden signals and error budgets](../tutorials/architecture/301-super-hero-to-legendary/phase-2-resilience-and-operations/05-observability-slos.md)
- [ ] [06 Security architecture: zero trust, STRIDE, secrets and tenant isolation](../tutorials/architecture/301-super-hero-to-legendary/phase-2-resilience-and-operations/06-security-architecture.md)

**Phase 3: evolution**
- [ ] [07 Monolith, modular monolith and microservices: decision and migration](../tutorials/architecture/301-super-hero-to-legendary/phase-3-evolution/07-monolith-to-microservices.md)
- [ ] [08 Cost, capacity and performance modelling](../tutorials/architecture/301-super-hero-to-legendary/phase-3-evolution/08-cost-capacity-performance.md)
- [ ] [09 Capstone review: critique the platform and P07 designs](../tutorials/architecture/301-super-hero-to-legendary/phase-3-evolution/09-capstone-review.md)

Badge when all 9 are ticked: **Architecture 301 done**

## Design patterns and SOLID

Track folder: [tutorials/patterns/](../tutorials/patterns/).

### Patterns 101 Zero to Hero (9 lessons)

**Phase 1: SOLID**
- [ ] [01 Why design matters](../tutorials/patterns/101-zero-to-hero/phase-1-solid/01-why-design-matters.md)
- [ ] [02 Single Responsibility](../tutorials/patterns/101-zero-to-hero/phase-1-solid/02-single-responsibility.md)
- [ ] [03 Open/Closed](../tutorials/patterns/101-zero-to-hero/phase-1-solid/03-open-closed.md)
- [ ] [04 Liskov Substitution](../tutorials/patterns/101-zero-to-hero/phase-1-solid/04-liskov-substitution.md)
- [ ] [05 Interface Segregation](../tutorials/patterns/101-zero-to-hero/phase-1-solid/05-interface-segregation.md)
- [ ] [06 Dependency Inversion and injection by hand](../tutorials/patterns/101-zero-to-hero/phase-1-solid/06-dependency-inversion.md)

**Phase 2: everyday principles**
- [ ] [07 DRY, KISS and YAGNI](../tutorials/patterns/101-zero-to-hero/phase-2-everyday-principles/07-dry-kiss-yagni.md)
- [ ] [08 Composition over inheritance](../tutorials/patterns/101-zero-to-hero/phase-2-everyday-principles/08-composition-over-inheritance.md)
- [ ] [09 Reading and drawing class diagrams, and a mixed review](../tutorials/patterns/101-zero-to-hero/phase-2-everyday-principles/09-class-diagrams-and-review.md)

Badge when all 9 are ticked: **Patterns 101 done**

### Patterns 201 Hero to Super Hero (12 lessons)

**Phase 1: creational**
- [ ] [01 Factory Method and Abstract Factory](../tutorials/patterns/201-hero-to-super-hero/phase-1-creational/01-factory-method-and-abstract-factory.md)
- [ ] [02 Builder and Prototype](../tutorials/patterns/201-hero-to-super-hero/phase-1-creational/02-builder-and-prototype.md)
- [ ] [03 Singleton and why dependency injection is usually better](../tutorials/patterns/201-hero-to-super-hero/phase-1-creational/03-singleton-and-dependency-injection.md)

**Phase 2: structural**
- [ ] [04 Adapter and Facade](../tutorials/patterns/201-hero-to-super-hero/phase-2-structural/04-adapter-and-facade.md)
- [ ] [05 Decorator and Proxy](../tutorials/patterns/201-hero-to-super-hero/phase-2-structural/05-decorator-and-proxy.md)
- [ ] [06 Composite and Flyweight](../tutorials/patterns/201-hero-to-super-hero/phase-2-structural/06-composite-and-flyweight.md)
- [ ] [07 Bridge](../tutorials/patterns/201-hero-to-super-hero/phase-2-structural/07-bridge.md)

**Phase 3: behavioral**
- [ ] [08 Strategy and State](../tutorials/patterns/201-hero-to-super-hero/phase-3-behavioral/08-strategy-and-state.md)
- [ ] [09 Observer and Mediator](../tutorials/patterns/201-hero-to-super-hero/phase-3-behavioral/09-observer-and-mediator.md)
- [ ] [10 Command and Memento](../tutorials/patterns/201-hero-to-super-hero/phase-3-behavioral/10-command-and-memento.md)
- [ ] [11 Iterator, Template Method, Visitor and Chain of Responsibility](../tutorials/patterns/201-hero-to-super-hero/phase-3-behavioral/11-iterator-template-method-visitor-chain.md)

**Phase 4: choosing patterns**
- [ ] [12 Choosing, combining and refactoring toward patterns](../tutorials/patterns/201-hero-to-super-hero/phase-4-choosing-patterns/12-choosing-combining-refactoring.md)

Badge when all 12 are ticked: **Patterns 201 done**

### Patterns 301 Super Hero to Legendary (10 lessons)

**Phase 1: application patterns**
- [ ] [01 Dependency injection containers and composition roots](../tutorials/patterns/301-super-hero-to-legendary/phase-1-application-patterns/01-di-containers-and-composition-roots.md)
- [ ] [02 Repository and Unit of Work (and when an ORM already is one)](../tutorials/patterns/301-super-hero-to-legendary/phase-1-application-patterns/02-repository-and-unit-of-work.md)
- [ ] [03 Specification and Query Object](../tutorials/patterns/301-super-hero-to-legendary/phase-1-application-patterns/03-specification-and-query-object.md)
- [ ] [04 CQRS and the mediator in practice](../tutorials/patterns/301-super-hero-to-legendary/phase-1-application-patterns/04-cqrs-and-the-mediator.md)
- [ ] [05 Domain events, outbox and saga (orchestration vs choreography)](../tutorials/patterns/301-super-hero-to-legendary/phase-1-application-patterns/05-domain-events-outbox-and-saga.md)

**Phase 2: smells and refactoring**
- [ ] [06 Code smells catalog (bloaters, couplers, change preventers, dispensables)](../tutorials/patterns/301-super-hero-to-legendary/phase-2-smells-and-refactoring/06-code-smells-catalog.md)
- [ ] [07 Refactoring moves with tests as a safety net](../tutorials/patterns/301-super-hero-to-legendary/phase-2-smells-and-refactoring/07-refactoring-moves-with-tests.md)
- [ ] [08 Anti-patterns with before and after](../tutorials/patterns/301-super-hero-to-legendary/phase-2-smells-and-refactoring/08-anti-patterns-before-and-after.md)

**Phase 3: judgement**
- [ ] [09 Choosing patterns: a decision framework and one realistic service](../tutorials/patterns/301-super-hero-to-legendary/phase-3-judgement/09-choosing-patterns-in-one-service.md)
- [ ] [10 Architecture-level patterns and a design review](../tutorials/patterns/301-super-hero-to-legendary/phase-3-judgement/10-architecture-level-patterns-and-design-review.md)

Badge when all 10 are ticked: **Patterns 301 done**

## Authentik

Identity with Authentik is a one-lesson track plus a [guide](../tutorials/authentik/GUIDE.md) and a capstone:

### Authentik 101 Zero to Hero

**Phase 1: identity with Authentik**
- [ ] [Authentik guide (reference, read first)](../tutorials/authentik/GUIDE.md)
- [ ] [01 Authentik zero to hero](../tutorials/authentik/101-zero-to-hero/phase-1-identity-with-authentik/01-authentik-zero-to-hero.md)

Badge when every Authentik 101 lesson in its folder is ticked: **Authentik 101 done**

## Supabase

The Supabase track has 101 and 201 only (no 301 by decision). Lessons are drafts (not run).

### Supabase 101 Zero to Hero

- [ ] [01 What is Supabase, and your first project](../tutorials/supabase/101-zero-to-hero/phase-1-first-project/01-what-is-supabase-and-your-first-project.md)
- [ ] [02 Tables and the SQL editor](../tutorials/supabase/101-zero-to-hero/phase-1-first-project/02-tables-and-the-sql-editor.md)
- [ ] [03 Querying with the Data API](../tutorials/supabase/101-zero-to-hero/phase-1-first-project/03-querying-with-the-data-api.md)
- [ ] [04 Auth: sign up and sign in](../tutorials/supabase/101-zero-to-hero/phase-2-auth-and-security/04-auth-sign-up-and-sign-in.md)
- [ ] [05 Row Level Security basics](../tutorials/supabase/101-zero-to-hero/phase-2-auth-and-security/05-row-level-security-basics.md)
- [ ] [06 Storage buckets and policies](../tutorials/supabase/101-zero-to-hero/phase-2-auth-and-security/06-storage-buckets-and-policies.md)
- [ ] [07 Realtime basics](../tutorials/supabase/101-zero-to-hero/phase-3-realtime-and-app/07-realtime-basics.md)
- [ ] [08 Project: a task app](../tutorials/supabase/101-zero-to-hero/phase-3-realtime-and-app/08-project-a-task-app.md)

Badge when all are ticked: **Supabase 101 done**

### Supabase 201 Hero to Super Hero

- [ ] [01 Local development with the CLI](../tutorials/supabase/201-hero-to-super-hero/phase-1-local-development-and-migrations/01-local-development-with-the-cli.md)
- [ ] [02 Migrations and environments](../tutorials/supabase/201-hero-to-super-hero/phase-1-local-development-and-migrations/02-migrations-and-environments.md)
- [ ] [03 Database functions, triggers and RPC](../tutorials/supabase/201-hero-to-super-hero/phase-1-local-development-and-migrations/03-database-functions-triggers-and-rpc.md)
- [ ] [04 RLS design patterns and performance](../tutorials/supabase/201-hero-to-super-hero/phase-2-rls-and-auth/04-rls-design-patterns-and-performance.md)
- [ ] [05 Testing RLS with pgTAP](../tutorials/supabase/201-hero-to-super-hero/phase-2-rls-and-auth/05-testing-rls-with-pgtap.md)
- [ ] [06 Auth deep dive: JWT claims and hooks](../tutorials/supabase/201-hero-to-super-hero/phase-2-rls-and-auth/06-auth-deep-dive-jwt-claims-and-hooks.md)
- [ ] [07 Edge Functions](../tutorials/supabase/201-hero-to-super-hero/phase-3-functions-realtime-and-ship/07-edge-functions.md)
- [ ] [08 Realtime: Presence and Broadcast](../tutorials/supabase/201-hero-to-super-hero/phase-3-functions-realtime-and-ship/08-realtime-presence-and-broadcast.md)
- [ ] [09 Security and performance checklist](../tutorials/supabase/201-hero-to-super-hero/phase-3-functions-realtime-and-ship/09-security-and-performance-checklist.md)
- [ ] [10 Project: multi-tenant task board](../tutorials/supabase/201-hero-to-super-hero/phase-3-functions-realtime-and-ship/10-project-multi-tenant-task-board.md)

Badge when all are ticked: **Supabase 201 done**

## Tracks not written yet

The Flutter, Kotlin and C 301 levels are still to come. Client-framework unit-test lessons are deliberately not written. Check [CONTEXT.md](../CONTEXT.md) for the live state.

## Capstones

Free choice: pick any backend and any client ([capstones/README.md](../capstones/README.md)). The platform comes first because every other capstone needs its contract, database and Keycloak realm. Use the [rubric](../capstones/RUBRIC.md) to decide when a capstone is done.

### Platform (contract, database, Keycloak, conformance)

Overview: [capstones/platform/README.md](../capstones/platform/README.md), design: [TDD](../capstones/platform/TDD.md).

**Phase 0: primers (optional, about 3 hours in total)**
- [ ] [Primer 01 Git and GitHub](../capstones/platform/tutorials/phase-0-primers/01-git-and-github.md)
- [ ] [Primer 02 HTTP and REST](../capstones/platform/tutorials/phase-0-primers/02-http-and-rest.md)
- [ ] [Primer 03 Reading an OpenAPI file](../capstones/platform/tutorials/phase-0-primers/03-reading-an-openapi-file.md)
- [ ] [Primer 04 OAuth 2, OIDC and Keycloak](../capstones/platform/tutorials/phase-0-primers/04-oauth2-oidc-and-keycloak.md)

**Phases 1 to 4: the platform**
- [ ] [Chapter 01 The OpenAPI contract](../capstones/platform/tutorials/phase-1-contract/01-openapi-contract.md)
- [ ] [Chapter 02 The database and stored procedures](../capstones/platform/tutorials/phase-2-data/02-database-and-procedures.md)
- [ ] [Chapter 03 Identity with Keycloak](../capstones/platform/tutorials/phase-3-identity/03-keycloak-identity.md)
- [ ] [Chapter 04 The conformance script](../capstones/platform/tutorials/phase-4-conformance/04-conformance-script.md)

Badge when all 8 are ticked: **Platform capstone done**

### Platform-Authentik (the Authentik twin of the identity chapter)

Overview: [capstones/platform-authentik/README.md](../capstones/platform-authentik/README.md), design: [TDD](../capstones/platform-authentik/TDD.md).

- [ ] [Chapter 01 The Authentik stack](../capstones/platform-authentik/tutorials/phase-1-stack/01-authentik-stack.md)
- [ ] [Chapter 02 Blueprint as code](../capstones/platform-authentik/tutorials/phase-2-blueprint/02-blueprint-as-code.md)
- [ ] [Chapter 03 Backend switch and conformance](../capstones/platform-authentik/tutorials/phase-3-backend-switch/03-backend-switch.md)
- [ ] [Chapter 04 Web clients switch](../capstones/platform-authentik/tutorials/phase-4-web-switch/04-web-clients-switch.md)
- [ ] [Chapter 05 Mobile and desktop switch](../capstones/platform-authentik/tutorials/phase-5-mobile-desktop/05-mobile-desktop-switch.md)
- [ ] [Chapter 06 Hardening and migration](../capstones/platform-authentik/tutorials/phase-6-production/06-hardening-and-migration.md)

Badge when all 6 are ticked: **Platform-Authentik capstone done**

### Backend: Python (FastAPI)

Overview: [capstones/backend-python/README.md](../capstones/backend-python/README.md), design: [TDD](../capstones/backend-python/TDD.md), [glossary](../capstones/backend-python/GLOSSARY.md).

- [ ] [01 Skeleton](../capstones/backend-python/tutorials/phase-1-skeleton/01-skeleton.md)
- [ ] [02 Data](../capstones/backend-python/tutorials/phase-2-data/02-data.md)
- [ ] [03 Identity](../capstones/backend-python/tutorials/phase-3-identity/03-identity.md)
- [ ] [04 Run and ship](../capstones/backend-python/tutorials/phase-4-run-and-ship/04-run-and-ship.md)
- [ ] [05 Hardening](../capstones/backend-python/tutorials/phase-5-hardening/05-hardening.md)

Badge when all 5 are ticked and conformance prints `18 passed, 0 failed`: **Backend Python done**

### Backend: ASP.NET Core

Overview: [capstones/backend-dotnet/README.md](../capstones/backend-dotnet/README.md), design: [TDD](../capstones/backend-dotnet/TDD.md).

- [ ] [01 Skeleton](../capstones/backend-dotnet/tutorials/phase-1-skeleton/01-skeleton.md)
- [ ] [02 Data access](../capstones/backend-dotnet/tutorials/phase-2-data/02-data-access.md)
- [ ] [03 Identity](../capstones/backend-dotnet/tutorials/phase-3-identity/03-identity.md)
- [ ] [04 Run and ship](../capstones/backend-dotnet/tutorials/phase-4-run-and-ship/04-run-and-ship.md)
- [ ] [05 Hardening](../capstones/backend-dotnet/tutorials/phase-5-hardening/05-hardening.md)

Badge when all 5 are ticked and conformance prints `18 passed, 0 failed`: **Backend ASP.NET done**

### Backend: Go

Overview: [capstones/backend-go/README.md](../capstones/backend-go/README.md), design: [TDD](../capstones/backend-go/TDD.md).

- [ ] [01 Skeleton](../capstones/backend-go/tutorials/phase-1-skeleton/01-skeleton.md)
- [ ] [02 Store and teams](../capstones/backend-go/tutorials/phase-2-data/02-store-and-teams.md)
- [ ] [03 Tasks and stored procedures](../capstones/backend-go/tutorials/phase-2-data/03-tasks-and-procedures.md)
- [ ] [04 Idempotency](../capstones/backend-go/tutorials/phase-2-data/04-idempotency.md)
- [ ] [05 JWT and roles](../capstones/backend-go/tutorials/phase-3-identity/05-jwt-and-roles.md)
- [ ] [06 Docker](../capstones/backend-go/tutorials/phase-4-run-and-ship/06-docker.md)
- [ ] [07 Hardening](../capstones/backend-go/tutorials/phase-5-hardening/07-hardening.md)

Badge when all 7 are ticked and conformance prints `18 passed, 0 failed`: **Backend Go done**

### Backend: Rust (Axum)

Overview: [capstones/backend-rust/README.md](../capstones/backend-rust/README.md), design: [TDD](../capstones/backend-rust/TDD.md).

- [ ] [01 Skeleton](../capstones/backend-rust/tutorials/phase-1-skeleton/01-skeleton.md)
- [ ] [02 Data and stored functions](../capstones/backend-rust/tutorials/phase-2-data/02-data-and-stored-functions.md)
- [ ] [03 Keycloak token validation](../capstones/backend-rust/tutorials/phase-3-identity/03-keycloak-token-validation.md)
- [ ] [04 Docker image and Compose](../capstones/backend-rust/tutorials/phase-4-run-and-ship/04-docker-image-and-compose.md)
- [ ] [05 Hardening and OWASP](../capstones/backend-rust/tutorials/phase-5-hardening/05-hardening-and-owasp.md)

Badge when all 5 are ticked and conformance prints `18 passed, 0 failed`: **Backend Rust done**

### Web client: Angular

Overview: [capstones/web-angular/README.md](../capstones/web-angular/README.md), design: [TDD](../capstones/web-angular/TDD.md).

- [ ] [01 Create the app and generate the client](../capstones/web-angular/tutorials/phase-1-setup/01-create-app-generate-client.md)
- [ ] [02 Sign in with Keycloak](../capstones/web-angular/tutorials/phase-2-auth/02-sign-in-keycloak.md)
- [ ] [03 Screens, stores and pagination](../capstones/web-angular/tutorials/phase-3-screens/03-screens-stores-pagination.md)
- [ ] [04 Problem details, conflicts, offline and WCAG](../capstones/web-angular/tutorials/phase-4-errors/04-problem-details-conflicts-offline-wcag.md)
- [ ] [05 Build, run and ship](../capstones/web-angular/tutorials/phase-5-ship/05-build-run-ship.md)

Badge when all 5 are ticked: **Web Angular capstone done**

### Web client: React

Overview: [capstones/web-react/README.md](../capstones/web-react/README.md), design: [TDD](../capstones/web-react/TDD.md).

- [ ] [01 Create the app](../capstones/web-react/tutorials/phase-1-setup/01-create-app.md)
- [ ] [02 Sign in](../capstones/web-react/tutorials/phase-2-auth/02-sign-in.md)
- [ ] [03 Screens and state](../capstones/web-react/tutorials/phase-3-screens/03-screens-and-state.md)
- [ ] [04 Errors and accessibility](../capstones/web-react/tutorials/phase-4-errors/04-errors-and-accessibility.md)
- [ ] [05 Build, run and ship](../capstones/web-react/tutorials/phase-5-ship/05-build-run-ship.md)

Badge when all 5 are ticked: **Web React capstone done**

### Mobile client: Flutter

Overview: [capstones/mobile-flutter/README.md](../capstones/mobile-flutter/README.md), design: [TDD](../capstones/mobile-flutter/TDD.md).

- [ ] [01 Setup](../capstones/mobile-flutter/tutorials/phase-1-setup/01-setup.md)
- [ ] [02 Auth](../capstones/mobile-flutter/tutorials/phase-2-auth/02-auth.md)
- [ ] [03 Screens](../capstones/mobile-flutter/tutorials/phase-3-screens/03-screens.md)
- [ ] [04 Offline](../capstones/mobile-flutter/tutorials/phase-4-offline/04-offline.md)
- [ ] [05 Build, run and ship](../capstones/mobile-flutter/tutorials/phase-5-ship/05-build-run-ship.md)

Badge when all 5 are ticked: **Mobile Flutter capstone done**

### Mobile client: Kotlin and Jetpack Compose

Overview: [capstones/mobile-kotlin/README.md](../capstones/mobile-kotlin/README.md), design: [TDD](../capstones/mobile-kotlin/TDD.md).

- [ ] [01 Setup](../capstones/mobile-kotlin/tutorials/phase-1-setup/01-setup.md)
- [ ] [02 Auth](../capstones/mobile-kotlin/tutorials/phase-2-auth/02-auth.md)
- [ ] [03 Screens](../capstones/mobile-kotlin/tutorials/phase-3-screens/03-screens.md)
- [ ] [04 Offline](../capstones/mobile-kotlin/tutorials/phase-4-offline/04-offline.md)
- [ ] [05 Build, run and ship](../capstones/mobile-kotlin/tutorials/phase-5-ship/05-build-run-ship.md)

Badge when all 5 are ticked: **Mobile Kotlin capstone done**

### Desktop client: C (SDL3, Nuklear, libcurl)

Overview: [capstones/desktop-c/README.md](../capstones/desktop-c/README.md), design: [TDD](../capstones/desktop-c/TDD.md).

- [ ] [01 Setup and window](../capstones/desktop-c/tutorials/phase-1-setup/01-setup-and-window.md)
- [ ] [02 HTTP and JSON](../capstones/desktop-c/tutorials/phase-2-http-json/02-http-and-json.md)
- [ ] [03 Authorization code with PKCE](../capstones/desktop-c/tutorials/phase-3-auth/03-auth-pkce.md)
- [ ] [04 Screens and state](../capstones/desktop-c/tutorials/phase-4-screens/04-screens-and-state.md)
- [ ] [05 Hardening and packaging](../capstones/desktop-c/tutorials/phase-5-ship/05-hardening-and-packaging.md)

Badge when all 5 are ticked: **Desktop C capstone done**

### Desktop client: C++ (SDL3, Dear ImGui)

Overview: [capstones/desktop-cpp/README.md](../capstones/desktop-cpp/README.md), design: [TDD](../capstones/desktop-cpp/TDD.md).

- [ ] [01 Setup and window](../capstones/desktop-cpp/tutorials/phase-1-setup/01-setup-and-window.md)
- [ ] [02 HTTP and JSON client](../capstones/desktop-cpp/tutorials/phase-2-http/02-http-and-json-client.md)
- [ ] [03 Authorization code with PKCE](../capstones/desktop-cpp/tutorials/phase-3-auth/03-auth-pkce.md)
- [ ] [04 Screens, threading and state](../capstones/desktop-cpp/tutorials/phase-4-screens/04-screens-threading-state.md)
- [ ] [05 Hardening and packaging](../capstones/desktop-cpp/tutorials/phase-5-ship/05-hardening-and-packaging.md)

Badge when all 5 are ticked: **Desktop C++ capstone done**

### Backend on Supabase (backend-supabase)

Overview: [capstones/backend-supabase/README.md](../capstones/backend-supabase/README.md), design: [TDD](../capstones/backend-supabase/TDD.md).

- [ ] [01 The Supabase project, the baseline migration and the seed](../capstones/backend-supabase/tutorials/phase-1-project-and-schema/01-project-and-schema.md)
- [ ] [02 Auth, the token hook and row level security](../capstones/backend-supabase/tutorials/phase-2-auth-and-rls/02-auth-and-rls.md)
- [ ] [03 The API core: an Edge Function with Hono, tokens, problem details and teams](../capstones/backend-supabase/tutorials/phase-3-api/03-api-core.md)
- [ ] [04 The API resources: projects, tasks, comments and the audit log](../capstones/backend-supabase/tutorials/phase-3-api/04-api-resources.md)
- [ ] [05 Conformance in two token modes and the client switch](../capstones/backend-supabase/tutorials/phase-4-conformance-and-clients/05-conformance-and-clients.md)
- [ ] [06 Production hardening: secrets, hosting, limits and backups](../capstones/backend-supabase/tutorials/phase-5-production/06-production-hardening.md)

Badge when every chapter is ticked: **Backend on Supabase capstone done**

### Backend as a modular monolith (backend-monolith)

Overview: [capstones/backend-monolith/README.md](../capstones/backend-monolith/README.md), design: [TDD](../capstones/backend-monolith/TDD.md).

- [ ] [01 Skeleton and module layout with architecture tests](../capstones/backend-monolith/tutorials/phase-1-skeleton/01-skeleton-and-modules.md)
- [ ] [02 Teams module and data ownership](../capstones/backend-monolith/tutorials/phase-2-teams/02-teams-and-data-ownership.md)
- [ ] [03 Tasks module: ETag, cursors and problem details](../capstones/backend-monolith/tutorials/phase-3-tasks/03-tasks-module.md)
- [ ] [04 Identity and authorization: Keycloak tokens, policies and team scoping](../capstones/backend-monolith/tutorials/phase-4-identity/04-identity-and-authorization.md)
- [ ] [05 Events, the outbox and the Notifications module](../capstones/backend-monolith/tutorials/phase-5-events/05-events-and-notifications.md)
- [ ] [06 Observability, Docker, conformance and the path to microservices](../capstones/backend-monolith/tutorials/phase-6-ship/06-observability-and-ship.md)

Badge when every chapter is ticked: **Backend as a modular monolith capstone done**

### Backend as microservices (backend-microservices)

Overview: [capstones/backend-microservices/README.md](../capstones/backend-microservices/README.md), design: [TDD](../capstones/backend-microservices/TDD.md).

- [ ] [01 Decomposition and the walking skeleton](../capstones/backend-microservices/tutorials/phase-1-decomposition/01-decomposition-and-skeleton.md)
- [ ] [02 teams-service and its database](../capstones/backend-microservices/tutorials/phase-2-teams-service/02-teams-service.md)
- [ ] [03 tasks-service: ETag, pagination, problem details](../capstones/backend-microservices/tutorials/phase-3-tasks-service/03-tasks-service.md)
- [ ] [04 Identity at the edge and between services](../capstones/backend-microservices/tutorials/phase-4-identity/04-identity.md)
- [ ] [05 Events: broker, outbox, inbox and the notifications-service](../capstones/backend-microservices/tutorials/phase-5-events/05-events-and-notifications.md)
- [ ] [06 The saga and resilience: deleting a team across services, and surviving a dead dependency](../capstones/backend-microservices/tutorials/phase-6-saga-and-resilience/06-saga-and-resilience.md)
- [ ] [07 Observability, contract tests, conformance and operating it](../capstones/backend-microservices/tutorials/phase-7-observability-and-operations/07-observability-and-operations.md)

Badge when every chapter is ticked: **Backend as microservices capstone done**

### Practice capstones (design document only, you write the code)

Each is a 1 to 3 month sprint described by a design document: [capstones/_practice/README.md](../capstones/_practice/README.md). Tick one when you have built it and checked it against its TDD and the [rubric](../capstones/RUBRIC.md).

- [ ] [P01 Inventory and orders](../capstones/_practice/P01-inventory-and-orders/TDD.md)
- [ ] [P02 Booking and scheduling](../capstones/_practice/P02-booking-and-scheduling/TDD.md)
- [ ] [P03 Team chat and notifications](../capstones/_practice/P03-team-chat-and-notifications/TDD.md)
- [ ] [P04 Offline-first field service](../capstones/_practice/P04-offline-first-field-service/TDD.md)
- [ ] [P05 Multi-tenant SaaS billing](../capstones/_practice/P05-multi-tenant-saas-billing/TDD.md)
- [ ] [P06 Document search and RAG](../capstones/_practice/P06-document-search-and-rag/TDD.md)
- [ ] [P07 Event-driven order processing](../capstones/_practice/P07-event-driven-order-processing/TDD.md)
- [ ] [P08 IoT telemetry dashboard](../capstones/_practice/P08-iot-telemetry-dashboard/TDD.md)
- [ ] [P09 C++ desktop app](../capstones/_practice/P09-cpp-desktop-app/TDD.md)
- [ ] [P10 C systems utility](../capstones/_practice/P10-c-systems-utility/TDD.md)

## Badges

When every box of a level is ticked, write its badge text here. The lines are plain text so you can paste them into a README, a profile or a CV. Delete the lines you have not earned.

```text
Python 101 done
Python 201 done
Python 301 done
C# 101 done
C# 201 done
C# 301 done
Web 101 done
Web 201 done
Web 301 done
Go 101 done
Go 201 done
Go 301 done
Rust 101 done
Rust 201 done
Rust 301 done
C 101 done
C 201 done
C++ 101 done
C++ 201 done
Docker 101 done
Docker 201 done
Docker 301 done
Databases 101 done
Databases 201 done
Databases 301 done
Angular 101 done
Angular 201 done
Angular 301 done
React 101 done
React 201 done
React 301 done
Flutter 101 done
Flutter 201 done
Kotlin 101 done
Kotlin 201 done
Ollama 101 done
Ollama 201 done
Ollama 301 done
Architecture 101 done
Architecture 201 done
Architecture 301 done
Patterns 101 done
Patterns 201 done
Patterns 301 done
Authentik 101 done
```

Overall: **101 done** when every 101 level you chose is ticked, **201 done** for 201, **301 done** for 301. Write your own overall line here: `____`.

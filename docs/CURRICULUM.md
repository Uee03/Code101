# Curriculum map

Topic outline per track and level. Module names are placeholders for lesson lists written in each
track's `_BRIEF-<level>.md` during Wave 0/1. "Best-practice" sources are tier-1/2 links in [LINKS.md](LINKS.md).
Counts per track are in [PLAN.md](PLAN.md) section 4.

## Status and decisions (2026-12-01)

The outline below is the **plan**. What is written today:

| Item | Status |
|------|--------|
| 101 + 201 + 301 | Python, C#, Web, Go, Rust, Databases, Docker and Software Design (patterns and architecture, one track): written. Angular and React: 101 and 201 written; their 301 topics are in the general Web 301 (16 lessons, Angular and React parts), since 2026-12-07. |
| C | 101 and 201 written. **301 later.** |
| C++ | 101, 201 and 301 written (301 not run). |
| Flutter, Kotlin | 101 and 201 written. Flutter 301 later; **Kotlin 301 is not planned.** Kotlin has no capstone (the mobile capstone is Flutter). |
| Authentik | One overall zero-to-hero lesson (a one-lesson track), written instead of a full 101/201/301. |
| Supabase | **Tutorial track deleted 2026-12-08 (user decision: the official Supabase docs are enough).** Only the `backend-supabase` capstone remains. |
| Capstones | Written: platform, 4 backends, 2 web clients, 1 mobile client, 2 desktop clients, 10 practice designs. Also written (not run, 2026-12-01): `backend-supabase`, `backend-monolith` and `backend-microservices`. No further capstones are planned right now. |
| Unit-test lessons for Angular, React, Flutter and Kotlin | **Deliberately not written** (AI assistants generate these easily). Testing is taught for the languages and backends. |

Every level 1 starts with "what is a computer, a program, a terminal" for non-technical learners and
uses analogies from other fields (cooking, accounting, biology, music, construction).

## Languages

### Python
- **101:** setup + venv, variables/types, control flow, functions, collections, files, errors, modules, classes basics, testing with pytest, a console app (todo / expense tracker).
- **201:** OOP + dataclasses, typing + mypy, iterators/generators, decorators, context managers, async/await, packaging (pyproject, uv), logging, **FastAPI + Uvicorn** (routing, Pydantic DTOs, response models, dependency injection, errors), SQLAlchemy + Alembic, stored procedures from Python, auth basics, Docker.
- **301:** clean/hexagonal architecture, SOLID in Python, concurrency (GIL, multiprocessing, free-threading), performance + profiling, background workers, caching, observability, security hardening, API versioning, plugin design, packaging/publishing, microservice and event-driven patterns.

### C#
- **101:** .NET SDK, types, control flow, methods, collections/LINQ intro, classes, null safety, exceptions, files, console app, unit tests (xUnit).
- **201:** OOP deep dive, generics, LINQ, async/await, DI, **ASP.NET Core** minimal APIs vs controllers vs **FastEndpoints (REPR)**, DTOs, response objects (Result pattern, ProblemDetails), FluentValidation, **EF Core** (migrations, relationships, querying), **stored procedures** (Dapper/EF raw), JWT auth, Swagger/Scalar, Docker.
- **301:** clean architecture + CQRS (MediatR alternatives), domain-driven design, performance (Span, benchmarks), caching, background services, outbox/sagas, observability (OpenTelemetry), resilience (Polly), Keycloak integration, modular monolith to microservices, AOT, analyzers/EditorConfig.

### C (desktop focus)
- **101:** toolchain, types, pointers, arrays/strings, functions, structs, memory (malloc/free), files, headers/Makefile/CMake, first console tools.
- **201:** data structures, error handling patterns, modules, undefined behavior, Valgrind/ASan, **desktop GUI** (SDL or GTK; Win32 on Windows), event loops, file formats, unit testing, static analysis.
- **301:** memory models, custom allocators, concurrency (threads, atomics), portability, performance, secure coding (CERT C), plugin ABIs, C interop (P/Invoke, Python ctypes), embedded-style constraints.

### C++ (desktop focus)
- **101:** toolchain + CMake, types, references/pointers, functions, `std::string`/`vector`/`map`, classes, RAII, files, console apps.
- **201:** modern C++ (17/20/23), smart pointers, templates, STL algorithms/ranges, move semantics, exceptions, **Qt or Dear ImGui desktop apps**, SQLite, unit tests (Catch2/GoogleTest), vcpkg/Conan, sanitizers.
- **301:** template metaprogramming + concepts, concurrency + memory model, coroutines, performance, ABI/interop, C++ Core Guidelines enforcement (clang-tidy), plugin architectures, packaging/installers, large-codebase design.

### Go
- **101:** install, packages, types, control flow, functions, slices/maps, structs/methods/interfaces, errors, testing, CLI app.
- **201:** goroutines/channels/context, `net/http`, routing (stdlib/chi), JSON DTOs, validation, Postgres with pgx/sqlc, migrations, auth (JWT/OIDC), config, logging (slog), Docker, **Flutter-friendly API design**.
- **301:** concurrency patterns, generics, profiling (pprof), clean architecture in Go, gRPC, observability, resilience, microservices, testing at scale, security, release engineering.

### Rust
- **101:** rustup/cargo, ownership + borrowing, types, enums/match, structs/traits, collections, error handling (`Result`), modules, tests, CLI app.
- **201:** lifetimes, generics + traits, iterators/closures, async (Tokio), **Axum** APIs, serde DTOs, SQLx + Postgres, auth, tracing, Docker, **Flutter-friendly API design**.
- **301:** unsafe + FFI, advanced traits/type-state, performance, concurrency (Send/Sync), macros, hexagonal architecture, gRPC, microservices, WASM, security (supply chain, `cargo audit`/`deny`).

### Web Foundations (HTML, CSS, TypeScript)
- **101:** HTML semantics + forms + accessibility, CSS box model/selectors/flex/grid/responsive, JavaScript essentials, TypeScript basics (types, interfaces, generics intro), DOM, fetch, a static site project.
- **201:** advanced CSS (custom properties, container queries, animations, architecture/BEM), TS advanced types, modules/bundlers (Vite), testing (Vitest), a11y audits, web performance, state patterns.
- **301:** TS type-level programming, design systems/tokens, monorepos, performance budgets, security (CSP, XSS), browser internals, build/CI, micro-frontends, API client generation from OpenAPI. One general level (16 lessons) that also holds the Angular and React depth (feature slices, zoneless and React Compiler, SSR and Server Components, accessibility, observability, micro-frontends, upgrades) in lessons with an Angular part and a React part.

## Frameworks

### Angular and React (parallel lessons, same app)
- **101:** tooling, components/JSX or templates, props/inputs, events, state, lists/forms, routing, calling an API, styling.
- **201:** Angular: standalone components, **Signals**, RxJS, DI, forms, HTTP interceptors, guards, lazy routes, PrimeNG. React: hooks, context, data fetching (TanStack Query), forms, router, state (Zustand/Redux Toolkit). Both (no unit-test lessons, by decision): auth with Keycloak (PKCE), generated API client, full-stack capstones C1/C2/C4/C5/C9.
- **301:** no framework-only level; the framework depth is in [Web 301](../tutorials/web/301-super-hero-to-legendary) (see above).

### Flutter
- **101:** Dart, widgets, layout, state basics, navigation, forms, HTTP, local storage.
- **201:** architecture (MVVM, repositories), state (Riverpod/Bloc), generated API client, OIDC PKCE login, secure storage, offline-first + sync, **designing the backend for Flutter** (links to Python/.NET/Go/Rust capstones).
- **301:** performance (Impeller, rebuild control), platform channels/FFI, modular packages, CI/CD + stores, accessibility/i18n, observability, security.

### Kotlin + Jetpack Compose
- **101:** Kotlin syntax, null safety, classes, collections/lambdas, Android Studio, Compose basics (layouts, state, lists, navigation).
- **201:** MVVM + clean architecture, coroutines/Flow, Hilt, Room, Retrofit/Ktor client, WorkManager, auth (OIDC), Supabase client (testing lessons not planned).
- **301:** not planned. There is no Kotlin capstone either; the mobile capstone is Flutter.

## Data, platform, design

### Databases (PostgreSQL first)
- **101:** relational model, SQL (SELECT/JOIN/GROUP), DDL, keys, normalization, CRUD, transactions intro.
- **201:** indexing + EXPLAIN, constraints, views, functions, **stored procedures**, triggers, migrations, schema design, window functions/CTEs, JSONB, backups.
- **301:** query tuning, partitioning, replication + high availability, locking/isolation, connection pooling, row-level security, pgvector, multi-tenant designs, SQL Server/SQLite differences.

### Supabase
- **101:** project setup, tables, auth, client libraries, storage. **201:** RLS design + performance, edge functions, realtime, migrations/CLI, environments. **301:** production hardening, scaling, backups, multi-tenant, observability, self-hosting.

### Docker
- **101:** images/containers, Dockerfile, volumes, networks, Compose. **201:** multi-stage builds, healthchecks, secrets, dev containers, Compose profiles, CI builds. **301:** image security/scanning, orchestration concepts (Swarm/Kubernetes intro), registries, observability, hardening.

### Software Design: patterns and architecture (one track, 19 / 22 / 19 lessons)
Patterns and system architecture were two tracks until 2026-12-07; they are now one track, `design`, with seven phases at 201 and six at 301.
- **101:** what architecture is, client/server, layers, data, Mermaid, C4 level 1 to 2, draw.io; SOLID with tiny examples, DRY/KISS/YAGNI, composition vs inheritance, UML class basics; ADRs, quality attributes and trade-offs.
- **201:** all **creational** (Factory Method, Abstract Factory, Builder, Prototype, Singleton), **structural** (Adapter, Bridge, Composite, Decorator, Facade, Flyweight, Proxy), **behavioral** (Chain of Responsibility, Command, Iterator, Mediator, Memento, Observer, State, Strategy, Template Method, Visitor), each with Python and C# examples; sequence/ER/deployment diagrams, REST vs events vs gRPC, caching, queues, authn/authz architecture, arc42.
- **301:** patterns in the wild (DI containers, repositories, unit of work, CQRS, specification, domain events and sagas), anti-patterns/code smells + refactoring, pattern selection trade-offs; scaling from zero to millions, CAP/consistency, resilience, observability and SLOs, security architecture, monolith vs microservices, cost and capacity, documentation as code.

## Cross-cutting

Design (patterns, SOLID and architecture) is described above; it is referenced from every 201 and 301 track.

## Taught inside capstones (no separate tracks)

Security, identity and API craft are chapters of the full-stack capstones (phases defined in the
`designing-capstones` skill). A topic finder (`docs/TOPIC-FINDER.md`, Wave 2) maps each topic to its chapter.

| Topic group | Taught in capstone phase | Content |
|-------------|--------------------------|---------|
| API craft | 1 Contract and skeleton | HTTP, REST, status codes, DTOs vs entities, response objects/`Result`, RFC 9457 problem details, validation, pagination/filtering, versioning, OpenAPI-first, idempotency, ETag/caching, rate limiting (hardening), contract tests (301) |
| Data security | 2 Data | parameterised queries, stored procedures, least-privilege DB user, transactions, RLS (Supabase capstone C9) |
| Identity | 3 Identity | authentication vs authorization, hashing basics, sessions vs tokens, OAuth2/OIDC, code + PKCE, JWT validation, **Keycloak** realms/clients/roles, protecting APIs and SPAs/mobile, **Authentik** (one overall lesson: `tutorials/authentik`), token exchange and service-to-service auth (301) |
| Client security | 4 Client | token storage, CORS, XSS/CSP basics, generated API client |
| Hardening | 6 Hardening | OWASP API Top 10, threat modeling, secrets management, Keycloak production configuration, security headers, audit logging, backups and restore |

## Coverage matrix (your named topics -> where they land)

| Topic | Lands in |
|-------|----------|
| Console applications | 101 of Python, C#, C, C++, Go, Rust |
| APIs, DTOs, response objects | capstone phase 1 (all capstones), Python/C# 201, Go/Rust 201 |
| FastAPI + Uvicorn | Python 201, capstones C1 to C3 |
| ASP.NET + FastEndpoints | C# 201, capstones C4 to C6 |
| Entity Framework, stored procs | C# 201, Databases 201, Python 201 (SQLAlchemy), capstone phase 2 |
| Frontend frameworks | Angular, React, Flutter, Kotlin + Compose, Web Foundations |
| Authentication, Keycloak | capstone phase 3 (all capstones), phase 6 for production |
| Authentik | the standalone Authentik 101 lesson and guide (`tutorials/authentik`) |
| Design patterns, SOLID | Design track, referenced from every 201/301 |
| Microservices, monoliths | Design 301 lesson 17 (written); capstones `backend-monolith` and `backend-microservices` (written, not run) |
| Full stack (frontend + backend + DB + Docker) | The platform, backend and client capstones (written); plus `backend-supabase`, `backend-monolith` and `backend-microservices` (written, not run) |
| C/C++ desktop | C and C++ 101 and 201 (written), 301 later; the desktop-c and desktop-cpp capstones |

# C#: Zero to Hero, Hero to Super Hero, Super Hero to Legendary

Three levels on one language and one platform, **.NET 11**: 101 teaches C# from zero, 201 builds a tested ASP.NET Core API with a database, 301 covers architecture, performance, resilience and production. Pick the level that fits you; the order is your choice. Every lesson shows all files, so you can type everything yourself; the source is optional.

<!-- requirements-link -->
**What to install:** every tool, SDK, package and Docker image this track needs is listed in [REQUIREMENTS.md](REQUIREMENTS.md).

## Start here: what to install
Lesson [101/01 Hello, C#](101-zero-to-hero/phase-1-foundations/01-hello-csharp.md) contains the complete install for Windows, macOS and Linux (download link, command, check command and expected output). Do it once; every later lesson reuses it.

| Level | Install | Check | Step by step |
|---|---|---|---|
| 101 | .NET SDK 11.0.100 or a later 11.0.1xx patch, Visual Studio Code | `dotnet --version` prints `11.0.100` or a later `11.0.1xx` | [101 lesson 01, Steps 2 to 4](101-zero-to-hero/phase-1-foundations/01-hello-csharp.md) |
| 201 | the 101 tools, plus Docker (needed from lesson 08, PostgreSQL runs in a container) | `docker --version` and `docker compose version` print a version | [Docker 101 lesson 01](../docker/101-zero-to-hero/phase-1-containers/01-what-is-a-container.md); each lesson's "Before you start" lists its packages |
| 301 | the 201 tools | the 201 checks | each lesson's "Before you start" lists its packages and Docker images |

<!-- verify-status:start -->
> **Verification (generated from the verify record):** 101: 12 of 12 labs pass; 201: 11 of 11 labs pass; 301: 10 of 10 labs pass. Last run 2026-12-02, Windows 11. A lab counts as verified when its code ran in a clean folder and printed what the lesson shows. Live state: [VERIFY-STATUS](../../docs/VERIFY-STATUS.md).
<!-- verify-status:end -->

## What you learn
- **101:** install the .NET SDK, types, input, decisions, loops, methods, collections, files, errors, classes, null safety and records, and a console expense tracker.
- **201:** interfaces and polymorphism, generics, LINQ, `async`/`await`, minimal APIs, controllers and FastEndpoints, DTOs, validation and ProblemDetails, dependency injection, EF Core with PostgreSQL, stored procedures, JWT bearer authentication, xUnit and a notes API.
- **301:** clean architecture and vertical slices, CQRS, domain-driven design, performance and caching, Polly resilience, outbox and sagas, OpenTelemetry, modular monolith to microservices, Native AOT and a readiness review.

## Prerequisites (recommendations, not gates)
| Level | It helps if you can already |
|---|---|
| 101 | Nothing. Any field, no coding experience |
| 201 | Write and run a small C# console program: classes, null safety, records, files, exceptions (everything in 101); Docker helps from lesson 08 |
| 301 | Know OOP, generics, LINQ, async/await, DI, ASP.NET Core with FastEndpoints, EF Core, JWT and Docker (everything in 201); the [backend-dotnet capstone](../../capstones/backend-dotnet/README.md) is a good companion |

## Levels and lessons

### 101 Zero to Hero (12 lessons, about 9 to 11 h)
| Phase | Lesson | Time |
|---|---|---|
| 1 | [01. Hello, C#](101-zero-to-hero/phase-1-foundations/01-hello-csharp.md) | 100-120 min |
| 1 | [02. Variables and types](101-zero-to-hero/phase-1-foundations/02-variables-and-types.md) | 35-40 min |
| 1 | [03. Input and math](101-zero-to-hero/phase-1-foundations/03-input-and-math.md) | 35-40 min |
| 1 | [04. Making decisions](101-zero-to-hero/phase-1-foundations/04-making-decisions.md) | 35-40 min |
| 2 | [05. Loops](101-zero-to-hero/phase-2-building-blocks/05-loops.md) | 35-40 min |
| 2 | [06. Methods](101-zero-to-hero/phase-2-building-blocks/06-methods.md) | 35-40 min |
| 2 | [07. Arrays, lists and dictionaries](101-zero-to-hero/phase-2-building-blocks/07-arrays-lists-and-dictionaries.md) | 40-50 min |
| 2 | [08. Files](101-zero-to-hero/phase-2-building-blocks/08-files.md) | 30-40 min |
| 3 | [09. Handling errors](101-zero-to-hero/phase-3-real-programs/09-handling-errors.md) | 35-45 min |
| 3 | [10. Classes and objects](101-zero-to-hero/phase-3-real-programs/10-classes-and-objects.md) | 45-55 min |
| 3 | [11. Null safety and records](101-zero-to-hero/phase-3-real-programs/11-null-safety-and-records.md) | 40-50 min |
| 3 | [12. Project: expense tracker](101-zero-to-hero/phase-3-real-programs/12-expense-tracker.md) | 90-120 min (two sittings) |

### 201 Hero to Super Hero (11 lessons, about 13 to 15 h)
| Phase | Lesson | Time |
|---|---|---|
| 1 | [01. Interfaces, inheritance and polymorphism](201-hero-to-super-hero/phase-1-core-skills/01-interfaces-inheritance-polymorphism.md) | 50-60 min |
| 1 | [02. Generics and collections in depth](201-hero-to-super-hero/phase-1-core-skills/02-generics-and-collections.md) | 50-60 min |
| 1 | [03. LINQ](201-hero-to-super-hero/phase-1-core-skills/03-linq.md) | 55-65 min |
| 1 | [04. async/await and Task](201-hero-to-super-hero/phase-1-core-skills/04-async-await-and-task.md) | 55-65 min |
| 2 | [05. First ASP.NET Core API: minimal APIs, controllers and FastEndpoints](201-hero-to-super-hero/phase-2-web-apis/05-first-aspnet-core-api.md) | 70-80 min |
| 2 | [06. DTOs, validation, the Result pattern and ProblemDetails](201-hero-to-super-hero/phase-2-web-apis/06-dtos-validation-result-problemdetails.md) | 70-80 min |
| 2 | [07. Dependency injection and configuration](201-hero-to-super-hero/phase-2-web-apis/07-dependency-injection-and-options.md) | 60-70 min |
| 3 | [08. EF Core and PostgreSQL](201-hero-to-super-hero/phase-3-data/08-ef-core-and-postgres.md) | 80-90 min (two sittings) |
| 3 | [09. Stored procedures and raw SQL](201-hero-to-super-hero/phase-3-data/09-stored-procedures-and-raw-sql.md) | 70-80 min |
| 4 | [10. JWT bearer authentication and authorization policies](201-hero-to-super-hero/phase-4-security-and-quality/10-jwt-authentication-and-authorization.md) | 70-80 min |
| 4 | [11. Testing with xUnit and the notes API mini project](201-hero-to-super-hero/phase-4-security-and-quality/11-testing-and-notes-api.md) | 130-160 min (three sittings) |

### 301 Super Hero to Legendary (10 lessons, about 13 to 16 h)
| Phase | Lesson | Time |
|---|---|---|
| 1 | [01. Clean architecture and vertical slices](301-super-hero-to-legendary/phase-1-architecture/01-clean-architecture-and-vertical-slices.md) | 70-90 min |
| 1 | [02. CQRS without ceremony](301-super-hero-to-legendary/phase-1-architecture/02-cqrs-without-ceremony.md) | 60-80 min |
| 1 | [03. Domain-driven design essentials](301-super-hero-to-legendary/phase-1-architecture/03-domain-driven-design-essentials.md) | 70-90 min |
| 2 | [04. Performance fundamentals](301-super-hero-to-legendary/phase-2-performance/04-performance-fundamentals.md) | 70-90 min |
| 2 | [05. Caching](301-super-hero-to-legendary/phase-2-performance/05-caching.md) | 80-100 min |
| 3 | [06. Resilience with Polly](301-super-hero-to-legendary/phase-3-resilience-and-messaging/06-resilience-with-polly.md) | 70-90 min |
| 3 | [07. Background services, the outbox pattern and sagas](301-super-hero-to-legendary/phase-3-resilience-and-messaging/07-background-services-outbox-and-sagas.md) | 80-100 min |
| 3 | [08. Observability with OpenTelemetry](301-super-hero-to-legendary/phase-3-resilience-and-messaging/08-observability-with-opentelemetry.md) | 80-100 min |
| 4 | [09. Modular monolith to microservices](301-super-hero-to-legendary/phase-4-production/09-modular-monolith-to-microservices.md) | 90-120 min |
| 4 | [10. Native AOT, analyzers, EditorConfig and a production readiness review](301-super-hero-to-legendary/phase-4-production/10-native-aot-analyzers-and-production-readiness.md) | 90-120 min |

The capstone that uses these skills in a full service is [capstones/backend-dotnet](../../capstones/backend-dotnet/README.md). Times are first-timer estimates from the lesson front matter; 301 times include your own measurements.

## Get the source (optional)
The ready-made source is in ONE ZIP, [`packs/csharp.zip`](../../packs/csharp.zip): unzip it once (Windows: right-click, **Extract All**; macOS: double-click; Linux: **Extract Here**) and open `csharp/<level-folder>/<phase-folder>/<lesson>/`. Or open https://github.com/Uee03/Code101, choose **Code > Download ZIP**, and use `source/csharp/<level-folder>/...`. Each lesson has `code/`, `exercise/starter/` and `exercise/solution/`. Type your own work in a fresh folder outside the download.

## Toolchain note
- **.NET SDK 11.0.100**, target framework `net11.0`, nullable checking and implicit usings on. 101 uses no packages.
- 201 pins exact NuGet versions, for example FastEndpoints 9.0.0, FluentValidation 12.2.0, EF Core and Npgsql 11.0.0, Dapper 2.1.100 and xUnit v3 4.0.3, and uses the image `postgres:17-alpine` (Docker). 301 adds BenchmarkDotNet 0.15.8, Polly 8.9.1 and OpenTelemetry 1.21.0, with Docker images for Redis, the Collector, Jaeger and Prometheus.
- These are teaching versions read on 2026-11-23, not a claim that they are the newest. Each lesson names its packages in "Before you start".

Terms are defined in the [glossary](GLOSSARY.md).

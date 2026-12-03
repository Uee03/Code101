# Tutorials: every track

Code101 has 17 tracks. Each track is a folder of lessons in up to three levels. You may start in any track and at any level, and you may read them in any order. Prerequisites are recommendations, not gates.

New here? Read [START-HERE](../docs/START-HERE.md) first. It helps you pick a track and a level. Then set up your machine with [SETUP](../docs/SETUP.md): install only what the track you chose needs. [REQUIREMENTS](../docs/REQUIREMENTS.md) lists the tools of every track and level.

## The three levels

| Level | Name | For | What you do |
|-------|------|-----|-------------|
| 101 | Zero to Hero | Complete beginners, or anyone new to this topic | Install the tools, learn the basics, finish a small project |
| 201 | Hero to Super Hero | People who can already write small programs | Learn the parts of real software: data, tests, web APIs, security basics, good structure |
| 301 | Super Hero to Legendary | Experienced developers | Architecture, performance, resilience, observability, security and release readiness, with trade-offs and failure modes |

Order is free. If you know a topic, skip to the level that fits you. [START-HERE](../docs/START-HERE.md) has a short self-check for 201 and 301. Every lesson lists its recommended earlier lessons at the top, so you can see what it builds on.

Lessons that were written but not yet run carry a "Draft" notice under the title. See [VERIFIED](../docs/VERIFIED.md) for the list of lessons that were run and checked. If a step fails, see [TROUBLESHOOTING](../docs/TROUBLESHOOTING.md) and the track's glossary (or the shared [GLOSSARY](../docs/GLOSSARY.md)).

## All tracks

The numbers in the level columns are lesson counts, counted from the lesson files.

| Track | What you learn | 101 | 201 | 301 | README |
|-------|----------------|:---:|:---:|:---:|--------|
| Python | The language, then FastAPI, SQLAlchemy, async, packaging, testing, and production Python | 12 | 11 | 9 | [Python](python/README.md) |
| C# | The language and .NET, then ASP.NET Core APIs, EF Core, JWT, testing, and clean architecture | 12 | 11 | 10 | [C#](csharp/README.md) |
| Go | The language, then goroutines, `net/http`, Postgres with pgx, JWT, and production Go | 12 | 10 | 9 | [Go](go/README.md) |
| Rust | The language and ownership, then Tokio, Axum, SQLx, Tower, and production Rust | 12 | 10 | 9 | [Rust](rust/README.md) |
| C | Console C17, then data structures, safety tools and a small SDL3 desktop program | 12 | 11 | planned | [C](c/README.md) |
| C++ | Console C++20 with CMake, then modern C++, vcpkg, tests, SQLite and a Dear ImGui desktop program | 12 | 11 | 9 | [C++](cpp/README.md) |
| Web (HTML, CSS, JavaScript, TypeScript) | Pages, layout, JavaScript, TypeScript, then modern CSS, typed API clients, security and performance | 12 | 12 | 9 | [Web](web/README.md) |
| Angular | Angular apps, signals, forms and routing, then OIDC sign-in, a typed API client, SSR and production review | 12 | 10 | 10 | [Angular](angular/README.md) |
| React | React apps with Vite and hooks, then TanStack Query, OIDC sign-in, and production React | 12 | 10 | 10 | [React](react/README.md) |
| Flutter | Dart and Flutter apps, then architecture, Riverpod, OIDC sign-in and an offline sync queue | 12 | 10 | planned | [Flutter](flutter/README.md) |
| Kotlin | Kotlin and Jetpack Compose, then MVVM, Hilt, Retrofit, OIDC sign-in, Room and WorkManager | 12 | 10 | planned | [Kotlin](kotlin/README.md) |
| Databases (PostgreSQL) | SQL, design, transactions and indexes, then modelling, window functions, JSONB, roles, RLS, tuning and replication | 12 | 11 | 10 | [Databases](databases/README.md) |
| Docker | Containers, images and Compose, then multi-stage builds, hardening, CI, supply chain and Kubernetes basics | 8 | 10 | 9 | [Docker](docker/README.md) |
| Design Patterns and SOLID | SOLID, then the classic patterns, then application patterns, smells and refactoring (Python or C#) | 9 | 12 | 10 | [Patterns](patterns/README.md) |
| System Architecture | Thinking in systems, diagrams (Mermaid, C4, draw.io), decisions, then scale, resilience and evolution | 10 | 10 | 9 | [Architecture](architecture/README.md) |
| Ollama (local AI) | Run a local model, call its API, embeddings, then structured output, RAG, tool calling and serving | 8 | 9 | 8 | [Ollama](ollama/README.md) |
| Supabase | Postgres, auth, row-level security, storage and realtime as a hosted or local backend, then migrations, RLS design and tests, Edge Functions | 8 | 10 | not planned | [Supabase](supabase/README.md) |
| Authentik | Identity with Authentik (an open-source identity provider), in one lesson | 1 | - | - | [Authentik](authentik/README.md) |

"Planned" means the level is not written yet. A dash means the track has no such level. Together the tracks hold 487 lessons (486 in the other tracks plus the Authentik lesson).

The Authentik track has one lesson: [Authentik zero to hero](authentik/101-zero-to-hero/phase-1-identity-with-authentik/01-authentik-zero-to-hero.md).

## Planned

These are not written yet. No dates are promised.

- **Supabase:** written for 101 and 201 only; a 301 is not planned because Databases 301 and Docker 301 cover scaling and operating Postgres.
- **C 301** later.
- **Flutter 301** and **Kotlin 301** later.

## Where the code is

Every lesson shows every file in full, so you never need to download anything to follow it. If you prefer a ready folder, source packs are zip files in the [`packs/`](../packs) folder at the root of the repository. Names follow the pattern `<track>-<level>-phase-<n>-<slug>.zip` for one phase and `<track>-<level>-all.zip` for a whole level. Capstone packs and the shared icons are also there. Each pack unzips into its own folder.

## What comes next

Capstones apply the tracks to one product, Tasks and Teams. Any backend works with any client: see [capstones](../capstones/README.md). Suggested orders are in the [learning paths](../docs/paths): [backend](../docs/paths/backend.md), [web](../docs/paths/web.md), [mobile](../docs/paths/mobile.md), [desktop](../docs/paths/desktop.md), [data and DevOps](../docs/paths/data-and-devops.md), [AI](../docs/paths/ai.md), [design](../docs/paths/design.md) and [identity](../docs/paths/identity.md). Track your own progress with [PROGRESS](../docs/PROGRESS.md), and see [CONTRIBUTING](../CONTRIBUTING.md) if you want to fix or add something.

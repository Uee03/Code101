# Cheat sheets

Quick look-up pages for the commands, syntax and terms the Code101 lessons use. They are for **looking things up**, not for learning: each sheet ends with a "Learn it" line that links the lessons that teach the topic step by step. Start with [Start here](../START-HERE.md) if you are new.

## How to use them

1. Open the sheet for the tool you are using and scan the tables for the command or word you need.
2. Copy the pattern, then change the names to yours. Short code blocks show the shape, not a finished program.
3. Check the **Common mistakes** box when something fails: the items come from the lessons' own error tables.
4. If the idea is new to you, follow the **Learn it** link instead of reading the sheet.
5. For the meaning of a word, use the [glossary index](../GLOSSARY.md), which points to each track's glossary.

Every sheet states the version it was written for (taken from the track's `_BRIEF-*.md`) and links to the official documentation. If your installed version differs, trust the official docs and your tool's real output, and report the difference. Lessons written after the "no smoke tests" decision were not run when written, so a sheet can lag behind a lesson fix.

## Index

| Sheet | What it covers | Track guide | First lesson |
|-------|----------------|-------------|--------------|
| [Git and GitHub](git-and-github.md) | init, add, commit, branch, merge, push, clone, `.gitignore`, `.env` | [Platform capstone](../../capstones/platform/README.md) | [Git and GitHub](../../capstones/platform/tutorials/phase-0-primers/01-git-and-github.md) |
| [HTTP and REST](http-and-rest.md) | Methods, status codes, headers, problem details (RFC 9457), ETag and `If-Match`, pagination | [Platform capstone](../../capstones/platform/README.md) | [HTTP and REST](../../capstones/platform/tutorials/phase-0-primers/02-http-and-rest.md) |
| [OAuth 2.0, OIDC and PKCE](oauth2-oidc-pkce.md) | Flows, tokens, claims, PKCE steps, Keycloak and Authentik terms | [Platform capstone](../../capstones/platform/README.md) | [OAuth2, OIDC and Keycloak](../../capstones/platform/tutorials/phase-0-primers/04-oauth2-oidc-and-keycloak.md) |
| [Python](python.md) | Run, venv, uv, syntax, async, FastAPI, tests | [Python track](../../tutorials/python/README.md) | [Hello, Python](../../tutorials/python/101-zero-to-hero/phase-1-foundations/01-hello-python.md) |
| [C# and .NET](csharp.md) | `dotnet` CLI, nullable, records, LINQ, minimal API, DI, EF Core | [C# track](../../tutorials/csharp/README.md) | [Hello, C#](../../tutorials/csharp/101-zero-to-hero/phase-1-foundations/01-hello-csharp.md) |
| [Go](go.md) | `go` CLI, errors, goroutines, `net/http`, JSON, tests | [Go README](../../tutorials/go/README.md) | [Hello, Go](../../tutorials/go/101-zero-to-hero/phase-1-foundations/01-hello-go.md) |
| [Rust](rust.md) | Cargo, ownership, `Result`, traits, Tokio, Axum, SQLx | [Rust README](../../tutorials/rust/README.md) | [Hello, Rust](../../tutorials/rust/101-zero-to-hero/phase-1-foundations/01-hello-rust.md) |
| [Web: HTML, CSS, TypeScript](web-html-css-typescript.md) | Semantic HTML, box model, flex, grid, DOM, `fetch`, TypeScript types, `tsc` | [Web track](../../tutorials/web/README.md) | [First HTML page](../../tutorials/web/101-zero-to-hero/phase-1-html-and-css/01-first-html-page.md) |
| [Angular](angular.md) | CLI, signals, control flow, services, HTTP, routing | [Angular README](../../tutorials/angular/README.md) | [Install Node and first app](../../tutorials/angular/101-zero-to-hero/phase-1-first-app/01-install-node-and-first-app.md) |
| [React](react.md) | Vite, components, hooks, router, TanStack Query | [React README](../../tutorials/react/README.md) | [Install Node and run a Vite app](../../tutorials/react/101-zero-to-hero/phase-1-first-app/01-install-node-and-run-a-vite-app.md) |
| [Flutter and Dart](flutter-dart.md) | `flutter` CLI, Dart basics, widgets, Riverpod, go_router | [Flutter track](../../tutorials/flutter/README.md) | [Install and first app](../../tutorials/flutter/101-zero-to-hero/phase-1-first-app/01-install-and-first-app.md) |
| [Kotlin and Compose](kotlin-compose.md) | Kotlin basics, Compose state, ViewModel, coroutines, Hilt, Room | [Kotlin track](../../tutorials/kotlin/README.md) | [Install and first program](../../tutorials/kotlin/101-zero-to-hero/phase-1-kotlin-basics/01-install-and-first-program.md) |
| [C](c.md) | gcc/MSVC flags, CMake, pointers, memory, sanitizers | [C README](../../tutorials/c/README.md) | [Hello, C](../../tutorials/c/101-zero-to-hero/phase-1-foundations/01-hello-c.md) |
| [C++](cpp.md) | CMake presets, vcpkg, RAII, smart pointers, concepts | [C++ README](../../tutorials/cpp/README.md) | [Hello, C++](../../tutorials/cpp/101-zero-to-hero/phase-1-foundations/01-hello-cpp.md) |
| [SQL and PostgreSQL](sql-postgres.md) | psql, queries, joins, indexes, EXPLAIN, transactions, stored functions | [Databases track](../../tutorials/databases/README.md) | [What a database is](../../tutorials/databases/101-zero-to-hero/phase-1-first-queries/01-what-a-database-is.md) |
| [Docker and Compose](docker-and-compose.md) | Commands, Dockerfile, Compose keys, cleanup | [Docker track](../../tutorials/docker/README.md) | [What is a container](../../tutorials/docker/101-zero-to-hero/phase-1-containers/01-what-is-a-container.md) |
| [Ollama](ollama.md) | CLI, REST endpoints, Modelfile, server settings | [Ollama track](../../tutorials/ollama/README.md) | [What a local LLM is](../../tutorials/ollama/101-zero-to-hero/phase-1-first-steps/01-what-a-local-llm-is.md) |
| [Mermaid and UML](mermaid-and-uml.md) | Flowchart, sequence, class, ER, state, C4 | [Architecture track](../../tutorials/architecture/README.md) | [Mermaid in depth](../../tutorials/architecture/101-zero-to-hero/phase-2-diagram-toolkit/05-mermaid-in-depth.md) |
| [Design patterns and SOLID](design-patterns.md) | SOLID, the 23 GoF patterns, application patterns | [Patterns track](../../tutorials/patterns/README.md) | [Why design matters](../../tutorials/patterns/101-zero-to-hero/phase-1-solid/01-why-design-matters.md) |
| [PowerShell and Bash](powershell-and-bash.md) | Equivalent commands: files, environment variables, PATH, ports | [Python track](../../tutorials/python/) (first terminal steps) | [Hello, Python](../../tutorials/python/101-zero-to-hero/phase-1-foundations/01-hello-python.md) |

Words, not commands? See the [glossary index](../GLOSSARY.md).

# Python: Zero to Hero, Hero to Super Hero, Super Hero to Legendary

Three levels on one language: 101 teaches Python from zero, 201 builds a tested web API with FastAPI and a database, 301 covers architecture, performance and production. Pick the level that fits you; the order is your choice. Every lesson shows all files, so you can type everything yourself; the source is optional.

> **Status: 101 was run, 201 and 301 were not.** The 12 lessons of 101 carry `verified: 2026-11-23 on Windows 11, Python 3.15.2` in their front matter. All 11 lessons of 201 and all 9 of 301 say `verified: not yet run`: they were written from the official documentation by reading the code and carry a draft notice. If your tool prints something different, trust your tool and report it. Details: [docs/VERIFIED.md](../../docs/VERIFIED.md).

## What you learn
- **101:** install Python, variables, input, decisions, loops, functions, lists and dictionaries, files, errors, modules, classes, and a console expense tracker.
- **201:** classes in depth, type hints and mypy, generators, decorators, `asyncio`, packaging with `pyproject.toml` and uv, logging and secrets, FastAPI, SQLAlchemy 2 with a stored procedure, JWT basics, pytest and a notes API.
- **301:** clean and hexagonal architecture, domain modeling, API design at scale, concurrency models, profiling, queues and the outbox, observability, security hardening, release and a readiness review.

## Prerequisites (recommendations, not gates)
| Level | It helps if you can already |
|---|---|
| 101 | Nothing. Any field, no coding experience |
| 201 | Use functions, modules, collections, exceptions, basic classes and a virtual environment (everything in 101); Docker helps for lesson 09 |
| 301 | Know async, typing, packaging with uv, FastAPI, SQLAlchemy, pytest and Docker basics (everything in 201); the [backend-python capstone](../../capstones/backend-python/README.md) is a good companion |

## Levels and lessons

### 101 Zero to Hero (12 lessons, about 9 h)
| Phase | Lesson | Time |
|---|---|---|
| 1 | [01. Hello, Python](101-zero-to-hero/phase-1-foundations/01-hello-python.md) | 60 min (two sittings) |
| 1 | [02. Variables and types](101-zero-to-hero/phase-1-foundations/02-variables-and-types.md) | 35 min |
| 1 | [03. Input and math](101-zero-to-hero/phase-1-foundations/03-input-and-math.md) | 35 min |
| 1 | [04. Making decisions](101-zero-to-hero/phase-1-foundations/04-making-decisions.md) | 40 min |
| 2 | [05. Loops](101-zero-to-hero/phase-2-building-blocks/05-loops.md) | 40 min |
| 2 | [06. Functions](101-zero-to-hero/phase-2-building-blocks/06-functions.md) | 30 min |
| 2 | [07. Lists and dictionaries](101-zero-to-hero/phase-2-building-blocks/07-lists-and-dictionaries.md) | 35 min |
| 2 | [08. Files](101-zero-to-hero/phase-2-building-blocks/08-files.md) | 60 min (two sittings) |
| 3 | [09. Handling errors](101-zero-to-hero/phase-3-real-programs/09-handling-errors.md) | 40 min |
| 3 | [10. Modules and packages](101-zero-to-hero/phase-3-real-programs/10-modules-and-packages.md) | 60 min (two sittings) |
| 3 | [11. Classes basics](101-zero-to-hero/phase-3-real-programs/11-classes-basics.md) | 35 min |
| 3 | [12. Project: expense tracker](101-zero-to-hero/phase-3-real-programs/12-expense-tracker.md) | 90 min (two sittings) |

### 201 Hero to Super Hero (11 lessons, about 15 h)
| Phase | Lesson | Time |
|---|---|---|
| 1 | [01. Classes in depth](201-hero-to-super-hero/phase-1-core-skills/01-classes-in-depth.md) | 60 min |
| 1 | [02. Type hints and mypy](201-hero-to-super-hero/phase-1-core-skills/02-type-hints-and-mypy.md) | 60 min |
| 1 | [03. Iterators and generators](201-hero-to-super-hero/phase-1-core-skills/03-iterators-and-generators.md) | 50 min |
| 1 | [04. Decorators and context managers](201-hero-to-super-hero/phase-1-core-skills/04-decorators-and-context-managers.md) | 60 min |
| 2 | [05. async/await and asyncio](201-hero-to-super-hero/phase-2-concurrency-and-packaging/05-async-and-asyncio.md) | 65 min |
| 2 | [06. Packaging with pyproject.toml, venv and uv](201-hero-to-super-hero/phase-2-concurrency-and-packaging/06-packaging-with-uv.md) | 75 min |
| 2 | [07. Logging, configuration and secrets](201-hero-to-super-hero/phase-2-concurrency-and-packaging/07-logging-configuration-and-secrets.md) | 70 min |
| 3 | [08. Your first FastAPI service](201-hero-to-super-hero/phase-3-apis-and-data/08-your-first-fastapi-service.md) | 90 min |
| 3 | [09. Data with SQLAlchemy 2 and a stored procedure](201-hero-to-super-hero/phase-3-apis-and-data/09-sqlalchemy-and-stored-procedures.md) | 105 min |
| 3 | [10. Authentication basics: hashing, bearer tokens and JWT validation](201-hero-to-super-hero/phase-3-apis-and-data/10-authentication-basics.md) | 100 min |
| 4 | [11. Testing with pytest and a small notes API](201-hero-to-super-hero/phase-4-quality/11-testing-and-notes-api.md) | 180 min (several sittings) |

### 301 Super Hero to Legendary (9 lessons, about 14 h)
| Phase | Lesson | Time |
|---|---|---|
| 1 | [01. Clean and hexagonal architecture in Python](301-super-hero-to-legendary/phase-1-architecture/01-clean-and-hexagonal-architecture.md) | 75 min |
| 1 | [02. Domain modeling and SOLID in practice](301-super-hero-to-legendary/phase-1-architecture/02-domain-modeling-and-solid.md) | 80 min |
| 1 | [03. API design at scale: versioning, pagination, idempotency, contract tests](301-super-hero-to-legendary/phase-1-architecture/03-api-design-at-scale.md) | 90 min |
| 2 | [04. Concurrency models: GIL, threads, processes, asyncio, free-threaded builds](301-super-hero-to-legendary/phase-2-performance-and-concurrency/04-concurrency-models.md) | 85 min |
| 2 | [05. Profiling and optimisation: measure first, cache second](301-super-hero-to-legendary/phase-2-performance-and-concurrency/05-profiling-and-optimisation.md) | 90 min |
| 2 | [06. Background work and queues: outbox, retries, idempotent workers](301-super-hero-to-legendary/phase-2-performance-and-concurrency/06-background-work-and-queues.md) | 90 min |
| 3 | [07. Observability: structured logs, metrics and OpenTelemetry traces](301-super-hero-to-legendary/phase-3-production/07-observability.md) | 100 min |
| 3 | [08. Security hardening: dependencies, secrets, validation, SSRF, OWASP API Top 10](301-super-hero-to-legendary/phase-3-production/08-security-hardening.md) | 95 min |
| 3 | [09. Packaging, release and a production readiness review](301-super-hero-to-legendary/phase-3-production/09-packaging-release-and-readiness.md) | 110 min |

The capstone that uses these skills in a full app is [capstones/backend-python](../../capstones/backend-python/README.md). Times are first-timer estimates from the lesson front matter; 301 times include your own measurements.

## Get the source (optional)
Ready-made ZIPs are in the repository folder [`packs/`](../../packs/): one per phase, named `python-<level>-phase-<n>-<slug>.zip` (for example `python-101-phase-1-foundations.zip`), and one per level, `python-101-all.zip`, `python-201-all.zip`, `python-301-all.zip`. Or open https://github.com/Uee03/Code101, choose **Code > Download ZIP**, and use `source/python/<level-folder>/...`. Each lesson has `code/`, `exercise/starter/` and `exercise/solution/`. Type your own work in a fresh folder outside the download.

## Toolchain note
- Python **3.12 or newer** (the author machine has 3.15.2). On Windows, lesson 101/01 installs Python with the [Python install manager](https://docs.python.org/3/using/windows.html). Lessons write `python`; on macOS and Linux type `python3`.
- 201 and 301 use exact-pinned packages named in each lesson's "Before you start" (FastAPI, SQLAlchemy 2 and pytest in 201; for example FastAPI 0.165.0, Pydantic 2.14.4 and OpenTelemetry 1.45.2 in 301). These are teaching versions, not a claim that they are the newest.
- 201 lesson 09 needs PostgreSQL and 301 lessons 05, 07 and 09 use Docker for optional or full steps; the [Docker 101 install lesson](../docker/101-zero-to-hero/phase-1-containers/01-what-is-a-container.md) covers Docker.

## Tracking files
| Level | Plan | State |
|---|---|---|
| 101 | [_BRIEF-101.md](_BRIEF-101.md) | [_STATE-101.md](_STATE-101.md) |
| 201 | [_BRIEF-201.md](_BRIEF-201.md) | [_STATE-201.md](_STATE-201.md) |
| 301 | [_BRIEF-301.md](_BRIEF-301.md) | [_STATE-301.md](_STATE-301.md) |

Terms are defined in the [glossary](GLOSSARY.md).

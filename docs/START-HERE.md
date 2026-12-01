# Start here

Code101 teaches programming in three levels: **101** (zero to hero), **201** (hero to super hero) and **301** (super hero to legendary).

**You have free choice.** Learn any track, in any order, at any level. Then apply it in a capstone with any backend and any client: for example ASP.NET and Flutter, or Go and React. See [capstones](../capstones/README.md) for the pairing table and recommended lessons. Nothing is a gate.

Prefer a suggested order? The path pages below list lessons in a sensible sequence with tick boxes.

Useful pages: [SETUP](SETUP.md) (what to install, and only what you need), [STACK](STACK.md) (one Docker stack with a database, Keycloak and Authentik, set up from one `.env` file), [VERIFY](VERIFY.md) (run the lab checks yourself), [VERIFIED](VERIFIED.md) (which lessons were run and checked), [TROUBLESHOOTING](TROUBLESHOOTING.md) (when a step fails), [GLOSSARY](GLOSSARY.md) (words explained), [PROGRESS](PROGRESS.md) (your own checklist), the [cheatsheets](cheatsheets/README.md) and [CONTRIBUTING](../CONTRIBUTING.md) (report a mistake or add a lesson).

## Learn by track

Browse the [tutorials index](../tutorials/README.md): Python, C#, C, C++, Go, Rust, Web (HTML, CSS, TypeScript), Angular, React, Flutter, Kotlin, Databases, Docker, Design Patterns, System Architecture, Ollama and Authentik. Each has 101 and 201 (Authentik has one 101 lesson); every track except Flutter, Kotlin, C and Authentik also has 301 (C, Flutter and Kotlin 301 come later). Each track folder holds one `_BRIEF-<level>.md` and `_STATE-<level>.md` per level.

## Suggested paths by goal

| I want to build or learn | Path | Choose |
|--------------------------|------|--------|
| A web API and database (the backend) | [Backend path](paths/backend.md) | Python, C#, Go or Rust (or Supabase, or the same API as a monolith or microservices in the capstones) |
| A website (the web client) | [Web path](paths/web.md) | Angular or React |
| A phone app (the mobile client) | [Mobile path](paths/mobile.md) | Flutter or Kotlin |
| A desktop app | [Desktop path](paths/desktop.md) | C or C++ |
| Databases and containers | [Data and DevOps path](paths/data-and-devops.md) | Databases, Docker, optionally Ollama |
| Local AI | [AI path](paths/ai.md) | Ollama, then the RAG practice project |
| Software design | [Design path](paths/design.md) | Design Patterns and System Architecture |
| Sign-in and identity | [Identity path](paths/identity.md) | Keycloak, Authentik, OIDC in a client |

If you have never coded before, start with the language 101 lessons in the path you pick. You do not need to know which language is "best": every choice reaches the same finished project.

## Where do I start? (by experience)

Nothing here is a gate. It is advice on where to enter.

| I am... | Start at |
|---------|----------|
| A complete beginner | [SETUP](SETUP.md), then one language 101 track: [Python 101 lesson 01](../tutorials/python/101-zero-to-hero/phase-1-foundations/01-hello-python.md) is the gentlest first stop. Do all 12 lessons in order. When you want to share code, add the [Git primer](../capstones/platform/tutorials/phase-0-primers/01-git-and-github.md) |
| Someone who knows one language and wants another | Skim that language's 101 track and read lessons 01, then the lessons whose titles name something you do not know (ownership in Rust, goroutines in Go). Then go on to its 201 |
| Someone who knows a language and wants to build the capstone | Read the capstone's `TDD.md` first, then follow its tutorials chapter by chapter. Start with the [platform TDD](../capstones/platform/TDD.md) and the [platform README](../capstones/platform/README.md), then pick a backend: [Python](../capstones/backend-python/TDD.md), [ASP.NET](../capstones/backend-dotnet/TDD.md), [Go](../capstones/backend-go/TDD.md) or [Rust](../capstones/backend-rust/TDD.md). Check yourself with the [rubric](../capstones/RUBRIC.md) |
| Someone who knows backend and wants a client | The [capstones README](../capstones/README.md), then a client TDD: [Angular](../capstones/web-angular/TDD.md), [React](../capstones/web-react/TDD.md), [Flutter](../capstones/mobile-flutter/TDD.md), [Kotlin](../capstones/mobile-kotlin/TDD.md), [C desktop](../capstones/desktop-c/TDD.md) or [C++ desktop](../capstones/desktop-cpp/TDD.md). The client lessons you need first are in the [web](paths/web.md), [mobile](paths/mobile.md) or [desktop](paths/desktop.md) path |
| Experienced and want 301 depth | Pick a 301 track that exists: [Python](../tutorials/python/README.md), [C#](../tutorials/csharp/README.md), [Go](../tutorials/go/README.md), [Rust](../tutorials/rust/README.md), [Web](../tutorials/web/README.md), [Angular](../tutorials/angular/README.md), [React](../tutorials/react/README.md), [Databases](../tutorials/databases/README.md), [Docker](../tutorials/docker/README.md), [Design Patterns](../tutorials/patterns/README.md), [System Architecture](../tutorials/architecture/README.md) or [Ollama](../tutorials/ollama/README.md). Use the self-check below |
| Someone who only wants to read about design | [System Architecture 101](../tutorials/architecture/101-zero-to-hero/phase-1-thinking-in-systems/01-what-architecture-is.md) needs no programming. [Design Patterns 101](../tutorials/patterns/101-zero-to-hero/phase-1-solid/01-why-design-matters.md) needs a little Python or C#. The [design path](paths/design.md) lists both |

## Am I ready for 201 or 301? (a placement aid)

These lists are in plain words. If most of them are easy, start at that level. If not, start one level lower. You will not break anything by trying.

**You can start 201 if you can do these without looking things up:**

- Write a program of about 50 to 100 lines in your language that reads input, uses a loop, a function and a list or map, and prints a result.
- Save data to a file and read it back, and say what happens when the file does not exist.
- Use your language's error handling to deal with a bad input, instead of letting the program crash.
- Write a small class or struct (or your language's version) and use it from another function.
- Open a terminal, move between folders, run your program, and read an error message to find the line that failed.

**You can start 301 if you can do these without looking things up:**

- Build a small service or app with a database, sign-in and automated tests, and explain each part of how it fits together.
- Read a log or stack trace from a failing run and find the cause, rather than guessing.
- Write a Dockerfile and a Compose file for your own project, and explain each line.
- Explain one design choice you made and the trade-off you accepted (for example caching against stale data, or a queue against simpler code).
- Review a teammate's change and name what could go wrong in production: timeouts, retries, secrets, or a slow query.

**How to confirm:** open the first lesson of the level you are considering. Read "What you will be able to do" and the **Recap** questions near the top (levels 201 and 301 have them). If you can answer the recap questions from memory, start there. If you cannot, read that track's previous level, or the lesson named in the lesson's "Prerequisites" line. The "Check yourself" questions at the end of any lesson work the same way.

## What you build

All paths end in a capstone for the same product, **Tasks and Teams**. Every client and every backend follows one shared contract (the `platform` capstone), so any client works with any backend.

- Platform contract and Keycloak: [capstones/platform](../capstones/platform/README.md). **Prefer Authentik?** Use [capstones/platform-authentik](../capstones/platform-authentik/README.md) and the [Authentik guide](../tutorials/authentik/GUIDE.md) instead: every backend and client works with either
- Backends: [Python](../capstones/backend-python/README.md), [ASP.NET](../capstones/backend-dotnet/README.md), [Go](../capstones/backend-go/README.md), [Rust](../capstones/backend-rust/README.md)
- Web clients: [Angular](../capstones/web-angular/README.md), [React](../capstones/web-react/README.md)
- Mobile clients: [Flutter](../capstones/mobile-flutter/README.md), [Kotlin](../capstones/mobile-kotlin/README.md)
- Desktop clients: [C](../capstones/desktop-c/README.md), [C++](../capstones/desktop-cpp/README.md)
- No-source practice projects: [practice capstones](../capstones/_practice/README.md)
- What "done" means for a capstone: [RUBRIC](../capstones/RUBRIC.md)

## Other tracks

Design Patterns, System Architecture, Ollama (local AI), Docker and Databases have their own folders under [tutorials](../tutorials/README.md), as do [C](../tutorials/c/README.md) and [C++](../tutorials/cpp/README.md) (101 and 201, desktop focus) and [Authentik](../tutorials/authentik/README.md) (a guide, one lesson and a capstone on identity). [Supabase](../tutorials/supabase/README.md) (101 and 201) is a hosted or local Postgres backend.

## How to read the draft notice

Lessons written after the "no smoke tests" decision start with a draft notice: the lesson and its code were written from the official docs but **not yet run**. Expect a few small errors, such as a changed version number or a typo in a command. If a step fails, read the error, check the tool's official docs, look in [TROUBLESHOOTING](TROUBLESHOOTING.md), and report it as an issue on the repository.

[VERIFIED](VERIFIED.md) lists what was actually run and checked: the verified 101 tracks and the five platform and backend capstones (platform, Python, ASP.NET, Go and Rust). Everything not listed there is a draft.

## Before you begin

Each path starts with primers (Git and GitHub, HTTP and REST, OpenAPI, OAuth2 and OIDC). Install the tools named in the first lesson of your language track; [SETUP](SETUP.md) lists them all with the official links, and says to install only what you need. Docker, Postgres and Keycloak run in containers; the lessons show every config file.

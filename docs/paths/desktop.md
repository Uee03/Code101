# Learning path: Desktop (C or C++)

Goal: build a native desktop client for Tasks and Teams that signs in with Keycloak and talks to a backend. **Choose C or C++** (not both) and follow the steps in order. Tick each box as you finish. No web lessons are needed on this path.

Time (first-timer estimate, from the front-matter times of the lessons; the capstone chapters are included): C about 48 to 51 hours, C++ about 47 hours. That is 44 lessons for either route, plus a backend (see Step 6). You can go much faster if you already know the language: start at 201.

Lessons carry a draft notice (written, not yet run); see [START-HERE](../START-HERE.md#how-to-read-the-draft-notice) and [VERIFIED](../VERIFIED.md). The two desktop capstones and their lessons are drafts: nothing in them has been compiled or run yet.

| Route | Primers | Language 101 | Language 201 | Docker 101 | Platform chapters | Desktop capstone | Total |
|-------|---------|--------------|--------------|------------|-------------------|------------------|-------|
| C | 4 lessons, 2 h 55 min | 12 lessons, about 10 h 40 min | 11 lessons, about 12 to 15 h 30 min | 8 lessons, about 5 h 45 min | 4 lessons, 5 h | 5 chapters, 11 h 30 min | about 48 to 51 h |
| C++ | 4 lessons, 2 h 55 min | 12 lessons, about 11 h 25 min | 11 lessons, about 13 h 25 min | 8 lessons, about 5 h 45 min | 4 lessons, 5 h | 5 chapters, 8 h 30 min | about 47 h |

## Step 1: Primers

- [ ] [01 Git and GitHub](../../capstones/platform/tutorials/phase-0-primers/01-git-and-github.md)
- [ ] [02 HTTP and REST](../../capstones/platform/tutorials/phase-0-primers/02-http-and-rest.md)
- [ ] [03 Reading an OpenAPI file](../../capstones/platform/tutorials/phase-0-primers/03-reading-an-openapi-file.md)
- [ ] [04 OAuth 2, OpenID Connect and Keycloak](../../capstones/platform/tutorials/phase-0-primers/04-oauth2-oidc-and-keycloak.md)

## Step 2a: C 101 (pick C or C++)

The desktop-c capstone lists C 101 lessons 01 and 05 to 12 as its recommended minimum; the other lessons are short.

- [ ] [01 Hello, C: install and first program](../../tutorials/c/101-zero-to-hero/phase-1-foundations/01-hello-c.md)
- [ ] [02 Types, printf and scanf](../../tutorials/c/101-zero-to-hero/phase-1-foundations/02-types-printf-scanf.md)
- [ ] [03 Making decisions](../../tutorials/c/101-zero-to-hero/phase-1-foundations/03-making-decisions.md)
- [ ] [04 Loops](../../tutorials/c/101-zero-to-hero/phase-1-foundations/04-loops.md)
- [ ] [05 Functions](../../tutorials/c/101-zero-to-hero/phase-2-building-blocks/05-functions.md)
- [ ] [06 Arrays and strings](../../tutorials/c/101-zero-to-hero/phase-2-building-blocks/06-arrays-and-strings.md)
- [ ] [07 Pointers](../../tutorials/c/101-zero-to-hero/phase-2-building-blocks/07-pointers.md)
- [ ] [08 Structs](../../tutorials/c/101-zero-to-hero/phase-2-building-blocks/08-structs.md)
- [ ] [09 Headers and multiple files](../../tutorials/c/101-zero-to-hero/phase-2-building-blocks/09-headers-and-multiple-files.md)
- [ ] [10 Memory and common bugs](../../tutorials/c/101-zero-to-hero/phase-3-real-programs/10-memory-and-bugs.md)
- [ ] [11 Files](../../tutorials/c/101-zero-to-hero/phase-3-real-programs/11-files.md)
- [ ] [12 Project: expense tracker](../../tutorials/c/101-zero-to-hero/phase-3-real-programs/12-expense-tracker.md)

## Step 3a: C 201

- [ ] [01 Dynamic arrays and linked lists](../../tutorials/c/201-hero-to-super-hero/phase-1-data-and-errors/01-dynamic-arrays-and-lists.md)
- [ ] [02 Hash tables](../../tutorials/c/201-hero-to-super-hero/phase-1-data-and-errors/02-hash-tables.md)
- [ ] [03 Error-handling patterns: return codes, errno and goto cleanup](../../tutorials/c/201-hero-to-super-hero/phase-1-data-and-errors/03-error-handling-patterns.md)
- [ ] [04 Modules and opaque types](../../tutorials/c/201-hero-to-super-hero/phase-2-safety-and-tools/04-modules-and-opaque-types.md)
- [ ] [05 Undefined behavior](../../tutorials/c/201-hero-to-super-hero/phase-2-safety-and-tools/05-undefined-behavior.md)
- [ ] [06 Sanitizers and Valgrind](../../tutorials/c/201-hero-to-super-hero/phase-2-safety-and-tools/06-sanitizers-and-valgrind.md)
- [ ] [07 Unit testing with a tiny harness](../../tutorials/c/201-hero-to-super-hero/phase-2-safety-and-tools/07-unit-testing-with-a-tiny-harness.md)
- [ ] [08 Static analysis and warnings](../../tutorials/c/201-hero-to-super-hero/phase-2-safety-and-tools/08-static-analysis-and-warnings.md)
- [ ] [09 File formats: binary and text, byte order, versions](../../tutorials/c/201-hero-to-super-hero/phase-3-desktop/09-file-formats.md)
- [ ] [10 A window and an event loop with SDL3](../../tutorials/c/201-hero-to-super-hero/phase-3-desktop/10-window-and-event-loop-sdl3.md)
- [ ] [11 Project: Dot Pad, a desktop drawing program](../../tutorials/c/201-hero-to-super-hero/phase-3-desktop/11-project-dot-pad.md)

## Step 2b: C++ 101 (pick C or C++)

- [ ] [01 Hello, C++](../../tutorials/cpp/101-zero-to-hero/phase-1-foundations/01-hello-cpp.md)
- [ ] [02 Types and output](../../tutorials/cpp/101-zero-to-hero/phase-1-foundations/02-types-and-output.md)
- [ ] [03 Input and decisions](../../tutorials/cpp/101-zero-to-hero/phase-1-foundations/03-input-and-decisions.md)
- [ ] [04 Loops](../../tutorials/cpp/101-zero-to-hero/phase-1-foundations/04-loops.md)
- [ ] [05 Functions and references](../../tutorials/cpp/101-zero-to-hero/phase-2-building-blocks/05-functions-and-references.md)
- [ ] [06 Strings and vectors](../../tutorials/cpp/101-zero-to-hero/phase-2-building-blocks/06-strings-and-vectors.md)
- [ ] [07 Maps and algorithms](../../tutorials/cpp/101-zero-to-hero/phase-2-building-blocks/07-maps-and-algorithms.md)
- [ ] [08 Pointers and references](../../tutorials/cpp/101-zero-to-hero/phase-2-building-blocks/08-pointers-and-references.md)
- [ ] [09 Classes and RAII](../../tutorials/cpp/101-zero-to-hero/phase-3-real-programs/09-classes-and-raii.md)
- [ ] [10 Smart pointers](../../tutorials/cpp/101-zero-to-hero/phase-3-real-programs/10-smart-pointers.md)
- [ ] [11 Files and errors](../../tutorials/cpp/101-zero-to-hero/phase-3-real-programs/11-files-and-errors.md)
- [ ] [12 Project: expense tracker](../../tutorials/cpp/101-zero-to-hero/phase-3-real-programs/12-expense-tracker.md)

## Step 3b: C++ 201

- [ ] [01 Optional, variant and structured bindings](../../tutorials/cpp/201-hero-to-super-hero/phase-1-modern-language/01-optional-variant-bindings.md)
- [ ] [02 Views: string_view and span](../../tutorials/cpp/201-hero-to-super-hero/phase-1-modern-language/02-views-string-view-span.md)
- [ ] [03 STL algorithms and ranges](../../tutorials/cpp/201-hero-to-super-hero/phase-1-modern-language/03-algorithms-and-ranges.md)
- [ ] [04 Templates and concepts](../../tutorials/cpp/201-hero-to-super-hero/phase-1-modern-language/04-templates-and-concepts.md)
- [ ] [05 Move semantics and smart pointers](../../tutorials/cpp/201-hero-to-super-hero/phase-1-modern-language/05-move-semantics-and-smart-pointers.md)
- [ ] [06 Errors: exceptions and std::expected](../../tutorials/cpp/201-hero-to-super-hero/phase-2-tools-and-quality/06-errors-exceptions-and-expected.md)
- [ ] [07 Dependencies and CMake presets with vcpkg](../../tutorials/cpp/201-hero-to-super-hero/phase-2-tools-and-quality/07-vcpkg-and-cmake-presets.md)
- [ ] [08 Unit tests and sanitizers](../../tutorials/cpp/201-hero-to-super-hero/phase-2-tools-and-quality/08-unit-tests-and-sanitizers.md)
- [ ] [09 SQLite from C++](../../tutorials/cpp/201-hero-to-super-hero/phase-3-desktop-and-data/09-sqlite-from-cpp.md)
- [ ] [10 A desktop window with Dear ImGui](../../tutorials/cpp/201-hero-to-super-hero/phase-3-desktop-and-data/10-desktop-window-imgui.md)
- [ ] [11 Project: Pocket Notes](../../tutorials/cpp/201-hero-to-super-hero/phase-3-desktop-and-data/11-project-pocket-notes.md)

## Step 4: Docker 101 (to run Postgres and Keycloak)

The platform and the backend run in containers. Skip this step if Docker already works for you.

- [ ] [01 What is a container + install Docker](../../tutorials/docker/101-zero-to-hero/phase-1-containers/01-what-is-a-container.md)
- [ ] [02 Images and containers](../../tutorials/docker/101-zero-to-hero/phase-1-containers/02-images-and-containers.md)
- [ ] [03 Your first Dockerfile](../../tutorials/docker/101-zero-to-hero/phase-1-containers/03-your-first-dockerfile.md)
- [ ] [04 Data that survives](../../tutorials/docker/101-zero-to-hero/phase-1-containers/04-data-that-survives.md)
- [ ] [05 Environment variables and secrets](../../tutorials/docker/101-zero-to-hero/phase-2-compose/05-environment-and-secrets.md)
- [ ] [06 Networks and Compose basics](../../tutorials/docker/101-zero-to-hero/phase-2-compose/06-networks-and-compose.md)
- [ ] [07 Healthchecks, logs and cleaning up](../../tutorials/docker/101-zero-to-hero/phase-2-compose/07-healthchecks-and-cleanup.md)
- [ ] [08 Project: a two-service app](../../tutorials/docker/101-zero-to-hero/phase-2-compose/08-two-service-project.md)

## Step 5: Platform capstone (contract, database, Keycloak)

- [ ] [01 The OpenAPI contract](../../capstones/platform/tutorials/phase-1-contract/01-openapi-contract.md)
- [ ] [02 The database and stored procedures](../../capstones/platform/tutorials/phase-2-data/02-database-and-procedures.md)
- [ ] [03 Identity with Keycloak](../../capstones/platform/tutorials/phase-3-identity/03-keycloak-identity.md)
- [ ] [04 The conformance script](../../capstones/platform/tutorials/phase-4-conformance/04-conformance-script.md)

## Step 6: A backend must be running

The desktop client talks to the API on port 8000 and signs in through Keycloak on port 8180, so a backend has to be running before you start chapter 02 of the desktop capstone. Either run a finished backend from `capstones/backend-python`, `backend-dotnet`, `backend-go` or `backend-rust`, or build one with the [backend path](backend.md). Any backend works: they all follow the same contract. A finished backend's README has a section on running it with Docker Compose.

## Step 7: The desktop capstone

Read the capstone's README and `TDD.md` first. Chapter 03 explains one extra Keycloak client that the platform realm does not include yet.

### C: desktop-c ([README](../../capstones/desktop-c/README.md), [TDD](../../capstones/desktop-c/TDD.md))

- [ ] [01 Setup and window](../../capstones/desktop-c/tutorials/phase-1-setup/01-setup-and-window.md)
- [ ] [02 HTTP and JSON client](../../capstones/desktop-c/tutorials/phase-2-http-json/02-http-and-json.md)
- [ ] [03 Auth: authorization code with PKCE in the system browser](../../capstones/desktop-c/tutorials/phase-3-auth/03-auth-pkce.md)
- [ ] [04 Screens and state](../../capstones/desktop-c/tutorials/phase-4-screens/04-screens-and-state.md)
- [ ] [05 Hardening and packaging](../../capstones/desktop-c/tutorials/phase-5-ship/05-hardening-and-packaging.md)

### C++: desktop-cpp ([README](../../capstones/desktop-cpp/README.md), [TDD](../../capstones/desktop-cpp/TDD.md))

- [ ] [01 Setup and window](../../capstones/desktop-cpp/tutorials/phase-1-setup/01-setup-and-window.md)
- [ ] [02 HTTP and JSON client](../../capstones/desktop-cpp/tutorials/phase-2-http/02-http-and-json-client.md)
- [ ] [03 Auth with PKCE](../../capstones/desktop-cpp/tutorials/phase-3-auth/03-auth-pkce.md)
- [ ] [04 Screens, threading and state](../../capstones/desktop-cpp/tutorials/phase-4-screens/04-screens-threading-state.md)
- [ ] [05 Hardening and packaging](../../capstones/desktop-cpp/tutorials/phase-5-ship/05-hardening-and-packaging.md)

You are done when you can sign in, list teams, projects and tasks, edit a task, and see the conflict screen when two edits collide. Check yourself against the capstone [rubric](../../capstones/RUBRIC.md).

## Optional next steps

- Practice projects with no source code: [P09, a C++ desktop application](../../capstones/_practice/P09-cpp-desktop-app/TDD.md) (6 weeks) and [P10, a C systems utility](../../capstones/_practice/P10-c-systems-utility/TDD.md) (4 weeks).
- C 301 is planned for later.

## Step (optional): C++ 301

After C++ 201 and the desktop-cpp capstone, the deep end: templates and concepts, concurrency and the memory model, coroutines, measuring performance, ABI and plugins, enforcement and hardening, packaging.

- [ ] [01 Compile-time programming: constexpr, consteval and fold expressions](../../tutorials/cpp/301-super-hero-to-legendary/phase-1-advanced-language/01-compile-time-programming.md)
- [ ] [02 Concepts, type traits and CRTP](../../tutorials/cpp/301-super-hero-to-legendary/phase-1-advanced-language/02-concepts-traits-and-crtp.md)
- [ ] [03 Coroutines: generators, tasks and awaitables](../../tutorials/cpp/301-super-hero-to-legendary/phase-1-advanced-language/03-coroutines.md)
- [ ] [04 Threads, stop tokens and synchronisation](../../tutorials/cpp/301-super-hero-to-legendary/phase-2-concurrency-and-performance/04-threads-and-synchronisation.md)
- [ ] [05 Atomics, the memory model and ThreadSanitizer](../../tutorials/cpp/301-super-hero-to-legendary/phase-2-concurrency-and-performance/05-atomics-and-the-memory-model.md)
- [ ] [06 Measure first: benchmarks, allocation and caches](../../tutorials/cpp/301-super-hero-to-legendary/phase-2-concurrency-and-performance/06-measure-first-performance.md)
- [ ] [07 The C ABI, shared libraries and plugins](../../tutorials/cpp/301-super-hero-to-legendary/phase-3-interop-and-production/07-c-abi-shared-libraries-and-plugins.md)
- [ ] [08 Enforcement, hardening and fuzzing](../../tutorials/cpp/301-super-hero-to-legendary/phase-3-interop-and-production/08-enforcement-hardening-and-fuzzing.md)
- [ ] [09 Packaging, supply chain and the production review](../../tutorials/cpp/301-super-hero-to-legendary/phase-3-interop-and-production/09-packaging-and-the-production-review.md)
- Design: [Software Design 101 lesson 08](../../tutorials/design/101-zero-to-hero/phase-3-solid/08-why-design-matters.md) (SOLID) needs Python or C#, so it is a good side trip only if you know one of them. Its diagram lessons (01 to 07) need no programming. The [design path](design.md) lists everything.
- More: [data and DevOps path](data-and-devops.md), [identity path](identity.md), [web path](web.md) and [mobile path](mobile.md).

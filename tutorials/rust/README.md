# Rust: Zero to Hero, Hero to Super Hero, Super Hero to Legendary

Three levels on one language: 101 teaches Rust from zero, 201 builds a tested web API with Axum, SQLx and Tower, 301 covers advanced traits, unsafe and FFI, macros, hexagonal architecture, gRPC, supply-chain security and release. Pick the level that fits you; the order is your choice.

<!-- requirements-link -->
**What to install:** every tool, SDK, package and Docker image this track needs is listed in [REQUIREMENTS.md](REQUIREMENTS.md).

<!-- verify-status:start -->
> **Verification (generated from the verify record):** 101: 12 of 12 labs pass; 201: 10 of 10 labs pass; 301: 9 of 9 labs pass. Last run 2026-12-06, Windows 11. A lab counts as verified when its code ran in a clean folder and printed what the lesson shows. Live state: [VERIFY-STATUS](../../docs/VERIFY-STATUS.md).
<!-- verify-status:end -->

Recommended background (not a gate): 101 needs nothing; 201 helps if you finished 101 (ownership, structs, enums, errors); 301 helps if you finished 201 and want to follow the [backend-rust capstone](../../capstones/backend-rust/README.md) too.

## What to install
Install once, on the day you start 101 lesson 01. That lesson contains every install step for Windows, macOS and Linux, with download links, commands, check commands and the output to expect.

| Tool | Needed for | Version the lessons use | Where the steps are | Check command |
|---|---|---|---|---|
| Rust toolchain from [rustup](https://www.rust-lang.org/tools/install) (`rustc`, `cargo`) | all levels | 1.100.0 stable, edition 2024 (a newer stable release also works; edition 2024 needs 1.85 or newer) | [101 lesson 01](101-zero-to-hero/phase-1-foundations/01-hello-rust.md), Step 3 | `cargo --version` prints `cargo 1.100.0 (...)` |
| Linker prerequisites: Windows Microsoft C++ build tools with a Windows SDK; macOS Xcode Command Line Tools; Linux `build-essential` | all levels | any current | lesson 01, Step 2 | the first `cargo run` in lesson 01 succeeds |
| [Visual Studio Code](https://code.visualstudio.com/Download) with the `rust-lang.rust-analyzer` extension | all levels | any current | lesson 01, Step 5 | `code --version` prints three lines |
| Docker | 201 lessons that use Postgres, and 301 lessons that say so | see [REQUIREMENTS.md](REQUIREMENTS.md) | [Docker 101 install lesson](../docker/101-zero-to-hero/phase-1-containers/01-what-is-a-container.md) | `docker --version` |

101 uses only Rust's standard library, so it downloads no crates. 201 and 301 pin exact crate versions inside each lesson (for example Tokio 1.48.0, Axum 0.8.6, SQLx 0.8.6, Tower 0.5.2, jsonwebtoken 10.1.0, tonic 0.14.9, criterion 0.8.2, wasm-bindgen 0.2.130); Cargo downloads them from the lesson's `Cargo.toml`, so you install nothing extra for them. These are teaching versions read on 2026-11-23, not a claim that they are the newest.

## 101 Zero to Hero (12 lessons, about 9 h)

Start with lesson 01; no programming or command-line experience required. Every lesson shows all files and an exercise you type yourself, so no download is needed. The optional finished source is in https://github.com/Uee03/Code101 under `source/rust/101-zero-to-hero` (**Code > Download ZIP**, or `git clone`); lesson 01 "Before you start" explains how to extract it. The project ZIP is [`packs/rust.zip`](../../packs/) (holding `rust/<level-folder>/<phase-folder>/<lesson>/`).

Allow 30-35 minutes for most lessons, 60-90 for lesson 01 (installation), 40-50 for 08, 50-60 for 09, and 100-120 for project 12 in two sittings. See [the glossary](GLOSSARY.md) for definitions.

| Phase | Lesson |
|---|---|
| 1 | [01. Hello, Rust](101-zero-to-hero/phase-1-foundations/01-hello-rust.md) |
| 1 | [02. Variables and types](101-zero-to-hero/phase-1-foundations/02-variables-and-types.md) |
| 1 | [03. Input and math](101-zero-to-hero/phase-1-foundations/03-input-and-math.md) |
| 1 | [04. Making decisions](101-zero-to-hero/phase-1-foundations/04-making-decisions.md) |
| 2 | [05. Loops](101-zero-to-hero/phase-2-building-blocks/05-loops.md) |
| 2 | [06. Functions](101-zero-to-hero/phase-2-building-blocks/06-functions.md) |
| 2 | [07. Vectors and HashMaps](101-zero-to-hero/phase-2-building-blocks/07-vectors-and-hashmaps.md) |
| 2 | [08. Files](101-zero-to-hero/phase-2-building-blocks/08-files.md) |
| 3 | [09. Handling errors](101-zero-to-hero/phase-3-real-programs/09-handling-errors.md) |
| 3 | [10. Ownership and borrowing basics](101-zero-to-hero/phase-3-real-programs/10-ownership-and-borrowing.md) |
| 3 | [11. Structs, enums and impl blocks](101-zero-to-hero/phase-3-real-programs/11-structs-enums-and-impl.md) |
| 3 | [12. Project: expense tracker](101-zero-to-hero/phase-3-real-programs/12-expense-tracker.md) |

## 201 Hero to Super Hero (10 lessons, about 9.5 to 12 h)

| Phase | Lesson | Time |
|---|---|---|
| 1 | [01. Lifetimes demystified](201-hero-to-super-hero/phase-1-core-skills/01-lifetimes-demystified.md) | 40-50 min |
| 1 | [02. Traits and generics](201-hero-to-super-hero/phase-1-core-skills/02-traits-and-generics.md) | 40-50 min |
| 1 | [03. Iterators and closures](201-hero-to-super-hero/phase-1-core-skills/03-iterators-and-closures.md) | 40-50 min |
| 1 | [04. Error handling in libraries and apps](201-hero-to-super-hero/phase-1-core-skills/04-errors-in-libraries-and-apps.md) | 45-55 min |
| 2 | [05. Async Rust and Tokio](201-hero-to-super-hero/phase-2-async-and-web/05-async-rust-and-tokio.md) | 50-65 min |
| 2 | [06. A web API with Axum](201-hero-to-super-hero/phase-2-async-and-web/06-a-web-api-with-axum.md) | 65-80 min |
| 3 | [07. Postgres with SQLx](201-hero-to-super-hero/phase-3-data-and-security/07-postgres-with-sqlx.md) | 65-85 min |
| 3 | [08. Authentication middleware with Tower](201-hero-to-super-hero/phase-3-data-and-security/08-authentication-middleware-with-tower.md) | 70-90 min |
| 4 | [09. Testing Rust code](201-hero-to-super-hero/phase-4-quality-and-ship/09-testing-rust-code.md) | 50-65 min |
| 4 | [10. Mini project: notes API](201-hero-to-super-hero/phase-4-quality-and-ship/10-mini-project-notes-api.md) | 100-130 min (two sittings) |

## 301 Super Hero to Legendary (9 lessons, about 10.5 to 13.5 h)

| Phase | Lesson | Time |
|---|---|---|
| 1 | [01. Advanced traits and the type-state pattern](301-super-hero-to-legendary/phase-1-advanced-language/01-advanced-traits-and-type-state.md) | 55-70 min |
| 1 | [02. Unsafe Rust and FFI](301-super-hero-to-legendary/phase-1-advanced-language/02-unsafe-rust-and-ffi.md) | 65-80 min |
| 1 | [03. Declarative and procedural macros](301-super-hero-to-legendary/phase-1-advanced-language/03-macros.md) | 70-90 min |
| 1 | [04. Send, Sync and fearless concurrency](301-super-hero-to-legendary/phase-1-advanced-language/04-send-sync-and-fearless-concurrency.md) | 65-85 min |
| 2 | [05. Hexagonal architecture in Rust](301-super-hero-to-legendary/phase-2-architecture-and-performance/05-hexagonal-architecture.md) | 70-90 min |
| 2 | [06. Performance and benchmarks](301-super-hero-to-legendary/phase-2-architecture-and-performance/06-performance-and-benchmarks.md) | 70-90 min |
| 2 | [07. gRPC with tonic](301-super-hero-to-legendary/phase-2-architecture-and-performance/07-grpc-with-tonic.md) | 75-95 min |
| 3 | [08. Supply chain and security](301-super-hero-to-legendary/phase-3-production/08-supply-chain-and-security.md) | 75-95 min |
| 3 | [09. WebAssembly, release engineering and the production review](301-super-hero-to-legendary/phase-3-production/09-webassembly-and-release-engineering.md) | 90-120 min |

The capstone that uses these skills in a full service is [capstones/backend-rust](../../capstones/backend-rust/README.md). Times are first-timer estimates from the lesson front matter; 301 times include your own measurements.

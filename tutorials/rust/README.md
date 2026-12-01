# Rust: Zero to Hero, Hero to Super Hero, Super Hero to Legendary

Three levels on one language: 101 teaches Rust from zero, 201 builds a tested web API with Axum, SQLx and Tower, 301 covers advanced traits, unsafe and FFI, macros, hexagonal architecture, gRPC, supply-chain security and release. Pick the level that fits you; the order is your choice.

> **Status: 101 was run, 201 and 301 were not.** The 12 lessons of 101 carry `verified: 2026-11-23 on Windows 11, rustc 1.100.0 stable MSVC, Cargo 1.100.0` in their front matter. All 10 lessons of 201 and all 9 of 301 say `verified: not yet run`: they were written from the official documentation by reading the code and carry a draft notice. If your tool prints something different, trust your tool and report it. Details: [docs/VERIFIED.md](../../docs/VERIFIED.md).

Recommended background (not a gate): 101 needs nothing; 201 helps if you finished 101 (ownership, structs, enums, errors); 301 helps if you finished 201 and want to follow the [backend-rust capstone](../../capstones/backend-rust/README.md) too.

## 101 Zero to Hero (12 lessons, about 9 h)

Start with lesson 01; no programming or command-line experience required. Every lesson shows all files and a no-download exercise route. Optional source: https://github.com/Uee03/Code101 under `source/rust/101-zero-to-hero` (choose **Code > Download ZIP**, or clone the repository). If using that ZIP, Windows: right-click **Extract All**; macOS: double-click; Linux: use the file manager's Extract action. Open `Code101-main/source/rust/101-zero-to-hero`. The phase archives are in the repository folder [`packs/`](../../packs/) (`rust-<level>-phase-<n>-<slug>.zip` per phase, `rust-101-all.zip`, `rust-201-all.zip` and `rust-301-all.zip` per level); they are conveniences, not a required download.

Allow 30-35 minutes for most lessons, 60-90 for installation, 40-50 for 08, 50-60 for 09, and 100-120 for project 12 in two sittings. See [the glossary](GLOSSARY.md) for definitions and [_STATE-101.md](_STATE-101.md) for verification details.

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

## Toolchain note
- Rust and Cargo **1.100.0** stable (author machine: Windows 11, MSVC), edition 2024; install with [rustup](https://www.rust-lang.org/tools/install). 101 uses the standard library only.
- 201 pins exact crate versions, for example Tokio 1.48.0, Axum 0.8.6, SQLx 0.8.6, Tower 0.5.2 and jsonwebtoken 10.1.0; its Postgres lessons use Docker. 301 adds tonic 0.14.9, criterion 0.8.2 and wasm-bindgen 0.2.130.
- These are teaching versions read on 2026-11-23, not a claim that they are the newest. Install Docker with the [Docker 101 install lesson](../docker/101-zero-to-hero/phase-1-containers/01-what-is-a-container.md).

## Tracking files
| Level | Plan | State |
|---|---|---|
| 101 | [_BRIEF-101.md](_BRIEF-101.md) | [_STATE-101.md](_STATE-101.md) |
| 201 | [_BRIEF-201.md](_BRIEF-201.md) | [_STATE-201.md](_STATE-201.md) |
| 301 | [_BRIEF-301.md](_BRIEF-301.md) | [_STATE-301.md](_STATE-301.md) |

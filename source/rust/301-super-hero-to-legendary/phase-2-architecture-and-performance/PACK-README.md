# Rust 301: Phase 2 Architecture and Performance

## Prerequisites and extraction
Finish phase 1 of this level and Rust 201 lessons 03, 05 and 06. Use Rust/Cargo 1.100.0, edition 2024 (install: `tutorials/rust/101-zero-to-hero/phase-1-foundations/01-hello-rust.md`, Steps 2 to 4). Windows: right-click `packs/rust.zip`, Extract All. macOS: double-click. Linux: use the file manager Extract action. This pack is the folder `rust/301-super-hero-to-legendary/phase-2-architecture-and-performance/` inside it (or the same folder in the repository). Every lesson folder has `code`, `exercise/starter`, `exercise/solution` and `verify.json`; each package stands alone.

Downloading is optional: each lesson at `tutorials/rust/301-super-hero-to-legendary/phase-2-architecture-and-performance/` shows every file in full, including the `.proto` file and `build.rs`. Read it in https://github.com/Uee03/Code101 (Code, Download ZIP, or git clone).

## Lessons and commands
| Lesson | Working folder in this phase | Command | Needs (install steps and checks are in the lesson's Before you start) |
|---|---|---|---|
| 05. Hexagonal architecture in Rust | `05-hexagonal-architecture/code` | `cargo run --quiet` (and `cargo run --quiet -- failing`) | Rust 1.100.0 only; no crates |
| 06. Performance and benchmarks | `06-performance-and-benchmarks/code` | `cargo run --release --quiet`, then `cargo bench` | crate `criterion` 0.8.2 (dev-dependency) |
| 07. gRPC with tonic | `07-grpc-with-tonic/code` | `cargo run --quiet` | crates `tonic` 0.14.9, `prost` 0.14.6, `tokio` 1.54.1 and the others in the lesson table; the first build is slow; `protoc` comes from `protoc-bin-vendored` 3.3.0, so you install nothing else |

`cargo test` in the same folder runs the unit tests. Lesson 07's program opens a TCP port on `127.0.0.1` only, on a free port chosen by the operating system, and closes it before it exits; a firewall prompt may appear and can be denied. `Cargo.lock` is intentionally absent: cargo creates it on the first build; keep it for an application. Exact `=` pins fix only direct dependencies.

## Exercise route
For each lesson, copy the `starter` folder from its `exercise` folder directly into `$HOME/code101/rust301` and rename the copy `tryNN` (the lesson's two-digit number). Do not create `tryNN` first and copy into it. Lesson 07's exercise folder is a complete crate (`Cargo.toml`, `build.rs`, `proto/`, `src/`).

## Stop and clean up
Every command here ends by itself; `cargo bench` takes a few minutes and writes reports into `target/criterion`. Delete the `try` and `lesson` folders and their `target` folders when you finish.

## Assets and generated files
No art is used (`assets: []`). Generated protobuf code is created by `build.rs` inside Cargo's build output folder and is not part of this pack. No lockfile, `.env` file or compiled binary is included.

# Rust cheat sheet

> **Written for:** Rust and Cargo 1.100.0, edition 2024 (stable, MSVC on Windows). Level 201 crates (exact pins): Tokio 1.48.0, Axum 0.8.6, SQLx 0.8.6, Tower 0.5.2, Serde 1.0.228, serde_json 1.0.145, thiserror 2.0.17, anyhow 1.0.100, jsonwebtoken 10.1.0, tracing 0.1.41. Official docs: [The Rust Book](https://doc.rust-lang.org/book/), [std](https://doc.rust-lang.org/std/), [Cargo Book](https://doc.rust-lang.org/cargo/), [Rust by Example](https://doc.rust-lang.org/rust-by-example/).

## Cargo

| I want to | Command |
|-----------|---------|
| New project, no Git folder | `cargo new --vcs none hello` |
| Run (quiet) / build / release build | `cargo run --quiet` / `cargo build` / `cargo build --release` |
| Test / lint / format | `cargo test` / `cargo clippy` / `cargo fmt` |
| Add a crate | `cargo add serde` (edits `Cargo.toml`) |
| See / refresh the dependency tree | `cargo tree`, `cargo update` |
| Reproducible build from the lockfile | `cargo build --locked` |
| Security checks (tools) | `cargo audit`, `cargo deny check` |

Run Cargo commands next to `Cargo.toml`.

## Ownership in five lines

```rust
let a = String::from("hi");
let b = a;                  // MOVE: a is no longer valid
let c = b.clone();          // explicit copy
fn len(s: &String) -> usize { s.len() }     // & = shared borrow, read only
fn add(s: &mut String) { s.push('!'); }     // &mut = one exclusive borrow at a time
```

Rule of thumb: one owner; any number of `&` **or** one `&mut`; a reference never outlives its owner (lifetimes: `fn pick<'a>(x: &'a str, y: &'a str) -> &'a str`).

## Everyday syntax

```rust
#[derive(Debug, Clone, PartialEq)]
struct Task { id: u32, title: String }

enum Status { Todo, Done { by: String } }

fn parse(text: &str) -> Result<u32, std::num::ParseIntError> {
    let n: u32 = text.trim().parse()?;       // ? returns the error early
    Ok(n)
}

match status { Status::Todo => ..., Status::Done { by } => ... }   // must cover every case
if let Some(t) = tasks.iter().find(|t| t.id == 3) { ... }
let titles: Vec<&str> = tasks.iter().map(|t| t.title.as_str()).collect();
```

| Need | Use |
|------|-----|
| Maybe a value | `Option<T>`: `Some`, `None`, `.unwrap_or(default)` |
| Can fail | `Result<T, E>`: `Ok`, `Err`, `?` |
| Library errors / app errors | `thiserror` / `anyhow` |
| Shared behaviour | `trait`, bounds `fn f<T: Display>(x: T)`, `dyn Trait` |
| Across threads | `Arc<Mutex<T>>`; `Rc` is single-thread only |
| Unsafe code | only in a small `unsafe { }` block with a safety comment |

## Async web (201)

```rust
#[tokio::main]
async fn main() {
    let app = axum::Router::new().route("/health", axum::routing::get(|| async { "ok" }));
    let listener = tokio::net::TcpListener::bind("127.0.0.1:8000").await.unwrap();
    axum::serve(listener, app).await.unwrap();
}
```

SQLx: `sqlx::query_as::<_, Row>("SELECT id, title FROM tasks WHERE id = $1").bind(id).fetch_optional(&pool).await?` (bind parameters, never `format!` into SQL). Keep database URLs and JWT keys in the environment.

## Common mistakes

> - **`cargo` finds no manifest**: you are not next to `Cargo.toml`.
> - **Use after move**: `let b = a;` moved `a`; borrow with `&a` or call `.clone()`.
> - **`` `Rc<...>` cannot be sent between threads safely ``**: use `Arc`, or keep the value on one thread.
> - **`no rules expected the token ...`** in a macro: compare your call with each pattern; check commas.
> - **Benchmark looks absurdly fast**: wrap inputs and outputs in `black_box`.

**Learn it:** [Hello, Rust](../../tutorials/rust/101-zero-to-hero/phase-1-foundations/01-hello-rust.md), [Handling errors](../../tutorials/rust/101-zero-to-hero/phase-3-real-programs/09-handling-errors.md), [Ownership and borrowing](../../tutorials/rust/101-zero-to-hero/phase-3-real-programs/10-ownership-and-borrowing.md), [Lifetimes](../../tutorials/rust/201-hero-to-super-hero/phase-1-core-skills/01-lifetimes-demystified.md), [Traits and generics](../../tutorials/rust/201-hero-to-super-hero/phase-1-core-skills/02-traits-and-generics.md), [Async Rust and Tokio](../../tutorials/rust/201-hero-to-super-hero/phase-2-async-and-web/05-async-rust-and-tokio.md), [Web API with Axum](../../tutorials/rust/201-hero-to-super-hero/phase-2-async-and-web/06-a-web-api-with-axum.md), [Postgres with SQLx](../../tutorials/rust/201-hero-to-super-hero/phase-3-data-and-security/07-postgres-with-sqlx.md). Terms: [Rust glossary](../../tutorials/rust/GLOSSARY.md).

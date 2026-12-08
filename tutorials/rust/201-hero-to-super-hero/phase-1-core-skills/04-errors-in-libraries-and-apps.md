---
track: rust
level: 201
phase: 1
phase_name: core-skills
lesson: "04"
title: "Error handling in libraries and apps"
time: "45-55 min"
prerequisites: ["rust-201-03"]
versions: { rust: "1.100.0 (target)", cargo: "1.100.0 (target)", edition: "2024" }
verified: 2026-12-06 on Windows 11, Rust 1.100.0 (run by the maintainer)
source: source/rust/201-hero-to-super-hero/phase-1-core-skills/04-errors-in-libraries-and-apps/
assets: []
---

# 04. Error handling in libraries and apps


## What you will be able to do
- Define a matchable library error with thiserror.
- Propagate a source error through the ? operator.
- Add application context with anyhow without discarding the cause.

## Recap
1. What does ? do to a Result?
   <details><summary>Answer</summary>It extracts Ok or returns an error converted into the surrounding function's error type.</details>

2. Why is an empty integer sum not a panic?
   <details><summary>Answer</summary>It has a defined identity of zero; absence is not automatically a bug.</details>

## Why it matters
Library callers need typed alternatives they can match. Application users need to know which operation failed. Preserving both the cause and the higher-level context supports those different audiences.

## What you will build
A quantity parser with distinct empty, number and zero errors, plus an order wrapper that adds context and prints the chain.

## Before you start
- Audience: finished [Rust 101](../../101-zero-to-hero/phase-3-real-programs/12-expense-tracker.md), with 1-2 years of practice. Finish lesson 03 first.
- Tools (installed once in [Rust 101 lesson 01](../../101-zero-to-hero/phase-1-foundations/01-hello-rust.md), Steps 2 to 5): Rust toolchain 1.100.0 stable (any newer stable works; edition 2024 needs 1.85 or newer) and Visual Studio Code with the `rust-lang.rust-analyzer` extension. Check in any terminal: `cargo --version` prints `cargo 1.100.0 (...)`. If the command is not found, redo Step 3 of that lesson; if the version is older than 1.85, run `rustup update stable`.
- New crates in this lesson (you run no install command; Cargo downloads them from crates.io the first time you build, so you need internet access then):

  | Crate | Exact version | Why it is here | Check after the first build, in the project root |
  |---|---|---|---|
  | `thiserror` | 2.0.17 | derives `Error` and `Display` for a library error enum | `cargo tree --depth 1` lists `thiserror v2.0.17` |
  | `anyhow` | 1.0.100 | one application error type with context | `cargo tree --depth 1` lists `anyhow v1.0.100` |
- Time: 45-55 min. The first build downloads and compiles both crates, which takes longer than later builds.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/rust/201-hero-to-super-hero/phase-1-core-skills/04-errors-in-libraries-and-apps/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- Extract a ZIP: Windows right-click **Extract All**; macOS double-click; Linux use your file manager's **Extract** action. Open the source path above. If copying instead of typing, copy code directly into `$HOME/code101/rust201`, rename the copy lesson04, and do not nest it inside an already-created destination.
- Save as UTF-8. On Windows enable **View, Show, File name extensions** so main.rs does not become main.rs.txt. Save every editor tab; a dot marks unsaved edits.
- No Cargo.lock is supplied: Cargo creates it on the first build, and you keep it in version control for an application.

## Steps
### Step 1. Create your project folders
Use the typed route below or the optional copy route, not both. Run these in any terminal (PowerShell on Windows, a shell on macOS/Linux); the paths start at `$HOME`, your user home folder, so the current folder does not matter.

**File: `terminal in any folder (Windows)`**
```powershell
New-Item -ItemType Directory -Force "$HOME/code101/rust201/lesson04/src"
Set-Location "$HOME/code101/rust201/lesson04"
```

**File: `terminal in any folder (macOS/Linux)`**
```bash
mkdir -p "$HOME/code101/rust201/lesson04/src"
cd "$HOME/code101/rust201/lesson04"
```

Expected result: the prompt ends in `lesson04` and the folder `src` exists inside it. PowerShell may print a directory table; that is normal. If `lesson04` already holds your work, use another folder name instead of overwriting it.

### Step 2. Create the complete manifest
In the project root create Cargo.toml in your editor.

**File: `Cargo.toml`**
```toml
[package]
name = "quantity_errors"
version = "0.1.0"
edition = "2024"

[dependencies]
anyhow = "=1.0.100"
thiserror = "=2.0.17"
```

`[package]` names the package; `0.1.0` is its learning-project version and edition 2024 selects the language rules. Cargo finds `src/lib.rs` as the library and `src/main.rs` as the binary. Under `[dependencies]`, `anyhow = "=1.0.100"` and `thiserror = "=2.0.17"` name two external crates; the leading `=` pins exactly that version instead of "1.0.100 or newer compatible". You change nothing here. Cargo downloads both crates on the first build.

**Predict before you run:** For 0, does parsing fail, or does a rule reject a successfully parsed number? Predict the two reason lines and their order.

The tests in Step 3 use `assert_eq!` for exact values, `assert!` for conditions and `matches!` to test which enum variant came back. `#[cfg(test)]` compiles the child module `tests` only for `cargo test`; `#[test]` marks one test function. Lesson 09 explains unit, documentation and integration tests.

### Step 3. Create `src/lib.rs`
Create this exact file under $HOME/code101/rust201/lesson04; save the entire content, not a fragment.

**File: `src/lib.rs`**
```rust
use std::num::ParseIntError;
use thiserror::Error;

#[derive(Debug, Error)]
pub enum QuantityError {
    #[error("quantity is empty")]
    Empty,
    #[error("quantity is not a whole number")]
    Number(#[from] ParseIntError),
    #[error("quantity must be positive")]
    Zero,
}

pub fn parse_quantity(input: &str) -> Result<u16, QuantityError> {
    let input = input.trim();
    if input.is_empty() {
        return Err(QuantityError::Empty);
    }
    let quantity: u16 = input.parse()?;
    if quantity == 0 {
        return Err(QuantityError::Zero);
    }
    Ok(quantity)
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn accepts_trimmed_positive_numbers() {
        assert_eq!(parse_quantity(" 12 ").unwrap(), 12);
    }

    #[test]
    fn distinguishes_failures() {
        assert!(matches!(parse_quantity(" "), Err(QuantityError::Empty)));
        assert!(matches!(parse_quantity("abc"), Err(QuantityError::Number(_))));
        assert!(matches!(parse_quantity("0"), Err(QuantityError::Zero)));
    }
}
```

thiserror::Error derives standard Error and display implementations. #[from] generates conversion from ParseIntError to QuantityError::Number and preserves the source. Callers can match the enum without parsing human wording.

input.parse()? is an early return on Err, converting the parsing error through From. Empty and zero are explicit domain decisions. u16 also bounds accepted numbers; negatives and overflow become Number. Tests distinguish categories, not parser wording.

The binary imports anyhow::Context to enable context as an extension method. The failed order is deliberately handled in main, so this demonstration returns success after reporting its chain. An unhandled Err propagated from main would signal failure instead.

### Step 4. Create `src/main.rs`
Create this exact file under $HOME/code101/rust201/lesson04; save the entire content, not a fragment.

**File: `src/main.rs`**
```rust
use anyhow::{Context, Result};
use quantity_errors::parse_quantity;

fn order(input: &str) -> Result<u16> {
    let quantity = parse_quantity(input).context("reading order quantity")?;
    Ok(quantity)
}

fn main() -> Result<()> {
    println!("quantity: {}", order("12")?);
    if let Err(error) = order("0") {
        for cause in error.chain() {
            println!("reason: {cause}");
        }
    }
    Ok(())
}
```

The binary imports the library using its package name. It owns startup, demonstration output and top-level errors at the application boundary.

## Run it
Save every file (Ctrl+S in each tab), then run this in the project root, the folder that holds `Cargo.toml`, on Windows, macOS and Linux. The first run downloads `thiserror` and `anyhow`; `--quiet` hides Cargo's own progress lines.

**File: `terminal in $HOME/code101/rust201/lesson04`**
```powershell
cargo run --quiet
```

Expected output (typical; Cargo download/build messages omitted):

**File: `terminal standard output`**
```text
quantity: 12
reason: reading order quantity
reason: quantity must be positive
```

### Run the tests
From this same project root, on all platforms:

**File: `terminal in $HOME/code101/rust201/lesson04`**
```powershell
cargo test
```

Expected result: Cargo runs the library tests, then the binary (no tests), then the doc-tests (none). The library block shows `running 2 tests`, both test names with `ok`, and `test result: ok. 2 passed; 0 failed`. Paths and timings differ per machine.

Then confirm the pinned crates (optional):

**File: `terminal in $HOME/code101/rust201/lesson04`**
```powershell
cargo tree --depth 1
```

Expected output: the line `quantity_errors v0.1.0 (...)` followed by two lines naming `anyhow v1.0.100` and `thiserror v2.0.17`.


## How it works
order("12") gets a u16 and prints it. order("0") parses zero, then the library returns Zero. context adds reading order quantity, and ? returns that contextual failure. main handles it and visits the chain from outer context to original cause.

**Why this, not that:** expose typed errors from reusable libraries when recovery decisions matter. At an application boundary, anyhow reduces boilerplate while keeping context and sources. It does not replace a useful public library error contract. A hand-written Error implementation is an alternative; thiserror saves repetition without appearing as your public error type.

**Misconception:** ? catches or logs errors. It does neither. It returns control to the caller on failure. Do not unwrap user input or replace failure with a default success that hides damaged input. Avoid credentials and full request bodies in error context.

**Structure:**

**File: `lesson architecture diagram`**
```mermaid
flowchart LR
    I[input] --> P[ParseIntError]
    P --> L[QuantityError]
    L --> A[anyhow context]
    A --> C[caller handles chain]
```

## Try it
### Rung 1. Guided practice
Require at least two items. Keep the existing Zero variant for this small exercise, update its display message and reject both 0 and 1. The added assertion for 1 must pass; Number and Empty remain distinct.

Work separately in `$HOME/code101/rust201/try04`. Optional download route: from `source/rust/201-hero-to-super-hero/phase-1-core-skills/04-errors-in-libraries-and-apps/exercise`, copy starter directly into `$HOME/code101/rust201`, then rename the copied folder try04. Do not first create try04 and put starter inside it. Use this route only if the destination does not exist.

Typed route without a download: create the exact directories below, then every starter file shown. Start in any terminal folder.

**File: `terminal in any folder (Windows)`**
```powershell
New-Item -ItemType Directory -Force "$HOME/code101/rust201/try04/src"
Set-Location "$HOME/code101/rust201/try04"
```

**File: `terminal in any folder (macOS/Linux)`**
```bash
mkdir -p "$HOME/code101/rust201/try04/src"
cd "$HOME/code101/rust201/try04"
```

Expected result: a separate exercise root, not a nested starter directory.

**File: `try04/Cargo.toml (starter)`**
```toml
[package]
name = "quantity_errors"
version = "0.1.0"
edition = "2024"

[dependencies]
anyhow = "=1.0.100"
thiserror = "=2.0.17"
```

**File: `try04/src/lib.rs (starter)`**
```rust
use std::num::ParseIntError;
use thiserror::Error;

#[derive(Debug, Error)]
pub enum QuantityError {
    #[error("quantity is empty")]
    Empty,
    #[error("quantity is not a whole number")]
    Number(#[from] ParseIntError),
    #[error("quantity must be at least two")]
    Zero,
}

pub fn parse_quantity(input: &str) -> Result<u16, QuantityError> {
    let input = input.trim();
    if input.is_empty() {
        return Err(QuantityError::Empty);
    }
    let quantity: u16 = input.parse()?;
    // TODO: reject both zero and one with QuantityError::Zero.
    if quantity == 0 {
        return Err(QuantityError::Zero);
    }
    Ok(quantity)
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn accepts_trimmed_positive_numbers() {
        assert_eq!(parse_quantity(" 12 ").unwrap(), 12);
    }

    #[test]
    fn distinguishes_failures() {
        assert!(matches!(parse_quantity(" "), Err(QuantityError::Empty)));
        assert!(matches!(parse_quantity("abc"), Err(QuantityError::Number(_))));
        assert!(matches!(parse_quantity("0"), Err(QuantityError::Zero)));
        assert!(matches!(parse_quantity("1"), Err(QuantityError::Zero)));
    }
}
```

**File: `try04/src/main.rs (starter)`**
```rust
use anyhow::{Context, Result};
use quantity_errors::parse_quantity;

fn order(input: &str) -> Result<u16> {
    let quantity = parse_quantity(input).context("reading order quantity")?;
    Ok(quantity)
}

fn main() -> Result<()> {
    println!("quantity: {}", order("12")?);
    if let Err(error) = order("0") {
        for cause in error.chain() {
            println!("reason: {cause}");
        }
    }
    Ok(())
}
```

Open `src/lib.rs` in the exercise root, replace the `// TODO` comment and the line `if quantity == 0 {` with `if quantity < 2 {`, save every file, then run these commands in the exercise root (all platforms):

**File: `terminal in $HOME/code101/rust201/try04`**
```powershell
cargo run --quiet
cargo test
```

Expected output (typical; Cargo download/build messages omitted):

**File: `terminal standard output`**
```text
quantity: 12
reason: reading order quantity
reason: quantity must be at least two
```

This is the completed guided target, not a claim the untouched starter satisfies it. The supplied assertions identify the policy to complete; do not delete them to get a green result.

### Rung 2. Change the behavior or coverage
Rename Zero to BelowMinimum wherever it is matched. Explain why this is a public API change even if the display message stays identical.

### Rung 3. Stretch (optional)
Add a maximum order size as a separate domain error. Decide whether callers should receive the limit as a field.

<details><summary>Solution: complete guided project</summary>

These files solve Rung 1 only. Compare after attempting the TODO. Supporting files are included so no download is required. Rung 2 and the optional design question remain your work.

**File: `exercise/solution/Cargo.toml`**
```toml
[package]
name = "quantity_errors"
version = "0.1.0"
edition = "2024"

[dependencies]
anyhow = "=1.0.100"
thiserror = "=2.0.17"
```

**File: `exercise/solution/src/lib.rs`**
```rust
use std::num::ParseIntError;
use thiserror::Error;

#[derive(Debug, Error)]
pub enum QuantityError {
    #[error("quantity is empty")]
    Empty,
    #[error("quantity is not a whole number")]
    Number(#[from] ParseIntError),
    #[error("quantity must be at least two")]
    Zero,
}

pub fn parse_quantity(input: &str) -> Result<u16, QuantityError> {
    let input = input.trim();
    if input.is_empty() {
        return Err(QuantityError::Empty);
    }
    let quantity: u16 = input.parse()?;
    if quantity < 2 {
        return Err(QuantityError::Zero);
    }
    Ok(quantity)
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn accepts_trimmed_positive_numbers() {
        assert_eq!(parse_quantity(" 12 ").unwrap(), 12);
    }

    #[test]
    fn distinguishes_failures() {
        assert!(matches!(parse_quantity(" "), Err(QuantityError::Empty)));
        assert!(matches!(parse_quantity("abc"), Err(QuantityError::Number(_))));
        assert!(matches!(parse_quantity("0"), Err(QuantityError::Zero)));
        assert!(matches!(parse_quantity("1"), Err(QuantityError::Zero)));
    }
}
```

**File: `exercise/solution/src/main.rs`**
```rust
use anyhow::{Context, Result};
use quantity_errors::parse_quantity;

fn order(input: &str) -> Result<u16> {
    let quantity = parse_quantity(input).context("reading order quantity")?;
    Ok(quantity)
}

fn main() -> Result<()> {
    println!("quantity: {}", order("12")?);
    if let Err(error) = order("0") {
        for cause in error.chain() {
            println!("reason: {cause}");
        }
    }
    Ok(())
}
```

</details>

## Check yourself
1. Why use an enum instead of only a String message?
   <details><summary>Answer</summary>Callers can match recovery categories without parsing wording.</details>

2. Which conversion makes parse()? legal?
   <details><summary>Answer</summary>From<ParseIntError> for QuantityError, generated by #[from].</details>

3. Does anyhow context replace the cause?
   <details><summary>Answer</summary>No. It adds an outer context entry and preserves the source chain.</details>

## Common mistakes
Read the compiler's own message and file/line first.

| Symptom | Cause | Fix |
|---|---|---|
| Wrong project runs or no manifest is found. | Terminal is outside this project. | Return to `$HOME/code101/rust201/lesson04`, next to Cargo.toml. |
| Your edit changes nothing. | The buffer was not saved. | Save all tabs, then run from the project root. |
| The ? expression is rejected in a function returning (). | There is no compatible error-return path. | Return Result or match the failure explicitly. |
| A caller matches display text. | Human wording is treated as a machine contract. | Match the typed variant. |
| The demo exits successfully despite printing a reason. | main handled that failure and returned Ok. | Return Err when the application action must signal failure. |

## Best practice
Preserve source errors and add context where an operation gains meaning. Source: [thiserror 2.0.17](https://docs.rs/thiserror/2.0.17/thiserror/); [anyhow 1.0.100](https://docs.rs/anyhow/1.0.100/anyhow/).

## Mixed phase review
1. Can a borrowed generic function return an owned typed error?
   <details><summary>Answer</summary>Yes. Borrowing its input and owning its error are independent choices.</details>

2. Does ? automatically choose an HTTP representation?
   <details><summary>Answer</summary>No. It needs a compatible return/conversion and the HTTP boundary still chooses representation.</details>

## Summary
- You practiced how to define a matchable library error with thiserror.
- You practiced how to propagate a source error through the ? operator.
- You practiced how to add application context with anyhow without discarding the cause.

## Next lesson
[05. Async Rust and Tokio](../phase-2-async-and-web/05-async-rust-and-tokio.md): apply ownership and error propagation across async work.

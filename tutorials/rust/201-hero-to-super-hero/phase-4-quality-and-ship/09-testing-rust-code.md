---
track: rust
level: 201
phase: 4
phase_name: quality-and-ship
lesson: "09"
title: "Testing Rust code"
time: "50-65 min"
prerequisites: ["rust-201-08"]
versions: { rust: "1.100.0 (target)", cargo: "1.100.0 (target)", edition: "2024" }
verified: 2026-12-06 on Windows 11, Rust 1.100.0 (run by the maintainer)
source: source/rust/201-hero-to-super-hero/phase-4-quality-and-ship/09-testing-rust-code/
assets: []
---

# 09. Testing Rust code


## What you will be able to do
- Place focused unit tests beside private implementation details.
- Write an executable documentation example for a public function.
- Test the public contract from a separate tests crate.

## Recap
1. Why do pure title-policy tests need no database?
   <details><summary>Answer</summary>They operate on strings and return values without external I/O.</details>

2. What should token tests assert instead of exact library error prose?
   <details><summary>Answer</summary>Acceptance/rejection or a stable typed category, not incidental wording.</details>

## Why it matters
Useful tests tell you which contract changed. Rust has different boundaries for private logic, public examples and external callers. Organizing by those boundaries gives clearer feedback than putting all assertions in main.

## What you will build
A title-normalization library, two internal unit tests, one documentation test and two integration tests, plus a small example binary.

## Before you start
- Audience: finished [Rust 101](../../101-zero-to-hero/phase-3-real-programs/12-expense-tracker.md), with 1-2 years of practice. Finish lesson 08 first.
- Tools (installed once in [Rust 101 lesson 01](../../101-zero-to-hero/phase-1-foundations/01-hello-rust.md), Steps 2 to 5): Rust toolchain 1.100.0 stable (any newer stable works; edition 2024 needs 1.85 or newer) and Visual Studio Code with the `rust-lang.rust-analyzer` extension. Check in any terminal: `cargo --version` prints `cargo 1.100.0 (...)`. If the command is not found, redo Step 3 of that lesson; if the version is older than 1.85, run `rustup update stable`.
- New in this lesson: no new tool and no crate. `[dependencies]` is empty, so Cargo downloads nothing. The test runner, `cargo test`, and the documentation-test runner `rustdoc` come with the toolchain.
- Time: 50-65 min.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/rust/201-hero-to-super-hero/phase-4-quality-and-ship/09-testing-rust-code/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- Extract a ZIP: Windows right-click **Extract All**; macOS double-click; Linux use your file manager's **Extract** action. Open the source path above. If copying instead of typing, copy code directly into `$HOME/code101/rust201`, rename the copy lesson09, and do not nest it inside an already-created destination.
- Save as UTF-8. On Windows enable **View, Show, File name extensions** so main.rs does not become main.rs.txt. Save every editor tab; a dot marks unsaved edits.
- No Cargo.lock is supplied: Cargo creates it on the first build, and you keep it in version control for an application.

## Steps
### Step 1. Create your project folders
Use the typed route below or the optional copy route, not both. Run these in any terminal (PowerShell on Windows, a shell on macOS/Linux); the paths start at `$HOME`, your user home folder, so the current folder does not matter.

**File: `terminal in any folder (Windows)`**
```powershell
New-Item -ItemType Directory -Force "$HOME/code101/rust201/lesson09/src"
New-Item -ItemType Directory -Force "$HOME/code101/rust201/lesson09/tests"
Set-Location "$HOME/code101/rust201/lesson09"
```

**File: `terminal in any folder (macOS/Linux)`**
```bash
mkdir -p "$HOME/code101/rust201/lesson09/src" "$HOME/code101/rust201/lesson09/tests"
cd "$HOME/code101/rust201/lesson09"
```

Expected result: the prompt ends in `lesson09` and the folders `src` and `tests` exist inside it. PowerShell may print a directory table; that is normal. If `lesson09` already holds your work, use another folder name instead of overwriting it.

### Step 2. Create the complete manifest
In the project root create Cargo.toml in your editor.

**File: `Cargo.toml`**
```toml
[package]
name = "tested_titles"
version = "0.1.0"
edition = "2024"

[dependencies]
```

`[package]` names the package; `0.1.0` is its learning-project version and edition 2024 selects the language rules. Cargo finds `src/lib.rs` as the library, `src/main.rs` as the binary and every file in `tests/` as a separate integration-test crate. `[dependencies]` is empty, so only the standard library is used.

**Predict before you run:** Should 80 copies of the letter é (`"\u{e9}"`, two bytes in UTF-8) pass a `chars().count()` rule? Can tests/title_contract.rs call the private too_long helper?

The tests in this lesson use `assert_eq!` for exact values and `assert!` for conditions. `#[cfg(test)]` compiles the child module `tests` only for `cargo test`; `#[test]` marks one test function. Steps 3 and 5 show the three places tests can live.

### Step 3. Create `src/lib.rs`
Create this exact file under $HOME/code101/rust201/lesson09; save the entire content, not a fragment.

**File: `src/lib.rs`**
```rust
#[derive(Debug, PartialEq, Eq)]
pub enum TitleError {
    Empty,
    TooLong,
}

fn too_long(title: &str) -> bool {
    title.chars().count() > 80
}

/// Trim a title and reject empty or oversized input.
///
/// ```
/// use tested_titles::{normalize_title, TitleError};
/// assert_eq!(normalize_title(" Rust "), Ok("Rust".to_string()));
/// assert_eq!(normalize_title(" "), Err(TitleError::Empty));
/// ```
pub fn normalize_title(input: &str) -> Result<String, TitleError> {
    let title = input.trim();
    if title.is_empty() {
        return Err(TitleError::Empty);
    }
    if too_long(title) {
        return Err(TitleError::TooLong);
    }
    Ok(title.to_owned())
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn private_length_policy_has_a_boundary() {
        assert!(!too_long(&"x".repeat(80)));
        assert!(too_long(&"x".repeat(81)));
    }

    #[test]
    fn rejects_empty_after_trimming() {
        assert_eq!(normalize_title("\t "), Err(TitleError::Empty));
    }
}
```

A **unit test** checks focused logic. The child tests module can reach private parent items through super. cfg(test) excludes it from ordinary builds, and test marks a function as a test.

A **documentation test** is a Rust fence in a /// comment. rustdoc compiles/runs it when requested by cargo test. The complete example imports the public API as readers do. Normal tests pass if they finish without panic; assert_eq compares both value and variant.

TitleError derives Debug for assertion reports and PartialEq/Eq for equality. normalize_title returns an owned String, independent of the input owner's later lifetime. The private helper counts scalar values, not bytes.

An **integration test** in tests/ is compiled as a separate crate and may use only public API paths. The example binary is a consumer, not a test-suite replacement. Its expect is for a built-in valid demonstration string, not user input.

### Step 4. Create `src/main.rs`
Create this exact file under $HOME/code101/rust201/lesson09; save the entire content, not a fragment.

**File: `src/main.rs`**
```rust
use tested_titles::normalize_title;

fn main() {
    let title = normalize_title(" Rust notes ").expect("valid built-in title");
    println!("title: {title}");
    println!("blank rejected: {}", normalize_title(" ").is_err());
}
```

The binary imports the library using its package name. It owns startup, demonstration output and top-level errors at the application boundary.

### Step 5. Create `tests/title_contract.rs`
Create this exact file under $HOME/code101/rust201/lesson09; save the entire content, not a fragment.

**File: `tests/title_contract.rs`**
```rust
use tested_titles::{normalize_title, TitleError};

#[test]
fn external_caller_gets_trimmed_owned_text() {
    assert_eq!(normalize_title(" Rust "), Ok("Rust".to_string()));
}

#[test]
fn external_caller_can_match_an_error() {
    assert_eq!(normalize_title(""), Err(TitleError::Empty));
}
```

Cargo discovers tests/ files as separate integration-test crates. They import the public library and each constructs isolated inputs/state.

## Run it
Save every file (Ctrl+S in each tab), then run this in the project root, the folder that holds `Cargo.toml`, on Windows, macOS and Linux.

**File: `terminal in $HOME/code101/rust201/lesson09`**
```powershell
cargo run --quiet
```

Expected output (typical; Cargo download/build messages omitted):

**File: `terminal standard output`**
```text
title: Rust notes
blank rejected: true
```

### Run all tests
From this same project root, on all platforms:

**File: `terminal in $HOME/code101/rust201/lesson09`**
```powershell
cargo test
```

Expected result: four blocks in this order. `Running unittests src/lib.rs` shows `running 2 tests` and `test result: ok. 2 passed; 0 failed`. `Running unittests src/main.rs` shows `running 0 tests`. `Running tests/title_contract.rs` shows `running 2 tests` and `test result: ok. 2 passed; 0 failed`. `Doc-tests tested_titles` shows `running 1 test` and `test result: ok. 1 passed; 0 failed`. Paths and timings differ per machine.

### Select test boundaries deliberately
All commands run in this project's root, on all platforms:

**File: `terminal in $HOME/code101/rust201/lesson09`**
```powershell
cargo test --lib
cargo test --test title_contract
cargo test --doc
```
Expected results: `cargo test --lib` runs the two unit tests, `cargo test --test title_contract` runs the two integration tests, and `cargo test --doc` runs the one documentation test; each ends with `test result: ok` and `0 failed`. The completed guided solution has three integration tests because it adds the Unicode boundary.

Never infer that a TODO-only test is useful because its empty body passes; inspect the assertion and the boundary it distinguishes.

## How it works
Unit tests cover the private 80/81 boundary and empty-after-trimming behavior. The documentation example asserts a valid trimmed result and a typed empty error. Integration tests import tested_titles exactly like another package.

**Why this, not that:** use unit tests for precise local rules and integration tests for the public boundary callers depend on. Integration does not necessarily mean database or network: this one integrates public library behavior only. Do not export a helper just so a test can call it; a child module already has the required visibility.

Tests are independent and may run concurrently. Avoid ordering dependencies, shared mutable files, fixed ports and exact durations. A test containing only a TODO comment can pass while proving nothing; the starter makes this risk visible.

**Structure:**

**File: `lesson architecture diagram`**
```mermaid
flowchart TD
    U[unit test child module] --> P[private helper]
    D[doc test public example] --> A[normalize_title API]
    I[tests external crate] --> A
    B[example binary] --> A
```

## Try it
### Rung 1. Guided practice
Fill the TODO integration test: accept 80 copies of `"\u{e9}"` (the letter é written as a Unicode escape; each copy is two bytes, so 80 copies are 160 bytes) and reject 81 with TitleError::TooLong. Use repeat to construct input and compare Result values, not bytes or display wording. The empty test body compiles but proves nothing before you add assertions.

Work separately in `$HOME/code101/rust201/try09`. Optional download route: from `source/rust/201-hero-to-super-hero/phase-4-quality-and-ship/09-testing-rust-code/exercise`, copy starter directly into `$HOME/code101/rust201`, then rename the copied folder try09. Do not first create try09 and put starter inside it. Use this route only if the destination does not exist.

Typed route without a download: create the exact directories below, then every starter file shown. Start in any terminal folder.

**File: `terminal in any folder (Windows)`**
```powershell
New-Item -ItemType Directory -Force "$HOME/code101/rust201/try09/src"
New-Item -ItemType Directory -Force "$HOME/code101/rust201/try09/tests"
Set-Location "$HOME/code101/rust201/try09"
```

**File: `terminal in any folder (macOS/Linux)`**
```bash
mkdir -p "$HOME/code101/rust201/try09/src" "$HOME/code101/rust201/try09/tests"
cd "$HOME/code101/rust201/try09"
```

Expected result: a separate exercise root, not a nested starter directory.

**File: `try09/Cargo.toml (starter)`**
```toml
[package]
name = "tested_titles"
version = "0.1.0"
edition = "2024"

[dependencies]
```

**File: `try09/src/lib.rs (starter)`**
```rust
#[derive(Debug, PartialEq, Eq)]
pub enum TitleError {
    Empty,
    TooLong,
}

fn too_long(title: &str) -> bool {
    title.chars().count() > 80
}

/// Trim a title and reject empty or oversized input.
///
/// ```
/// use tested_titles::{normalize_title, TitleError};
/// assert_eq!(normalize_title(" Rust "), Ok("Rust".to_string()));
/// assert_eq!(normalize_title(" "), Err(TitleError::Empty));
/// ```
pub fn normalize_title(input: &str) -> Result<String, TitleError> {
    let title = input.trim();
    if title.is_empty() {
        return Err(TitleError::Empty);
    }
    if too_long(title) {
        return Err(TitleError::TooLong);
    }
    Ok(title.to_owned())
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn private_length_policy_has_a_boundary() {
        assert!(!too_long(&"x".repeat(80)));
        assert!(too_long(&"x".repeat(81)));
    }

    #[test]
    fn rejects_empty_after_trimming() {
        assert_eq!(normalize_title("\t "), Err(TitleError::Empty));
    }
}
```

**File: `try09/src/main.rs (starter)`**
```rust
use tested_titles::normalize_title;

fn main() {
    let title = normalize_title(" Rust notes ").expect("valid built-in title");
    println!("title: {title}");
    println!("blank rejected: {}", normalize_title(" ").is_err());
}
```

**File: `try09/tests/title_contract.rs (starter)`**
```rust
use tested_titles::{normalize_title, TitleError};

#[test]
fn external_caller_gets_trimmed_owned_text() {
    assert_eq!(normalize_title(" Rust "), Ok("Rust".to_string()));
}

#[test]
fn external_caller_can_match_an_error() {
    assert_eq!(normalize_title(""), Err(TitleError::Empty));
}

#[test]
fn unicode_boundary_counts_characters_not_bytes() {
    // TODO: accept 80 copies of "\u{e9}" (two bytes each), and reject 81 copies with TooLong.
}
```

Open `tests/title_contract.rs` in the exercise root, replace the `// TODO` comment inside `unicode_boundary_counts_characters_not_bytes` with the three lines below, save every file, then run these commands in the exercise root (all platforms):

```rust
    let title = "\u{e9}".repeat(80);
    assert_eq!(normalize_title(&title), Ok(title));
    assert_eq!(normalize_title(&"\u{e9}".repeat(81)), Err(TitleError::TooLong));
```

**File: `terminal in $HOME/code101/rust201/try09`**
```powershell
cargo run --quiet
cargo test
```

Expected output (typical; Cargo download/build messages omitted):

**File: `terminal standard output`**
```text
title: Rust notes
blank rejected: true
```

This is the completed guided target. The TODO-only test may already pass in the starter; it establishes no Unicode behavior until assertions are added.

### Rung 2. Change the behavior or coverage
Add an integration test proving the returned String remains independent after the original input String is cleared. Keep borrowed input and owned output.

### Rung 3. Stretch (optional)
Add a public documentation example demonstrating ownership of the returned text. Explain why it belongs in docs instead of only an internal regression test.

<details><summary>Solution: complete guided project</summary>

These files solve Rung 1 only. Compare after attempting the TODO. Supporting files are included so no download is required. Rung 2 and the optional design question remain your work.

**File: `exercise/solution/Cargo.toml`**
```toml
[package]
name = "tested_titles"
version = "0.1.0"
edition = "2024"

[dependencies]
```

**File: `exercise/solution/src/lib.rs`**
```rust
#[derive(Debug, PartialEq, Eq)]
pub enum TitleError {
    Empty,
    TooLong,
}

fn too_long(title: &str) -> bool {
    title.chars().count() > 80
}

/// Trim a title and reject empty or oversized input.
///
/// ```
/// use tested_titles::{normalize_title, TitleError};
/// assert_eq!(normalize_title(" Rust "), Ok("Rust".to_string()));
/// assert_eq!(normalize_title(" "), Err(TitleError::Empty));
/// ```
pub fn normalize_title(input: &str) -> Result<String, TitleError> {
    let title = input.trim();
    if title.is_empty() {
        return Err(TitleError::Empty);
    }
    if too_long(title) {
        return Err(TitleError::TooLong);
    }
    Ok(title.to_owned())
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn private_length_policy_has_a_boundary() {
        assert!(!too_long(&"x".repeat(80)));
        assert!(too_long(&"x".repeat(81)));
    }

    #[test]
    fn rejects_empty_after_trimming() {
        assert_eq!(normalize_title("\t "), Err(TitleError::Empty));
    }
}
```

**File: `exercise/solution/src/main.rs`**
```rust
use tested_titles::normalize_title;

fn main() {
    let title = normalize_title(" Rust notes ").expect("valid built-in title");
    println!("title: {title}");
    println!("blank rejected: {}", normalize_title(" ").is_err());
}
```

**File: `exercise/solution/tests/title_contract.rs`**
```rust
use tested_titles::{normalize_title, TitleError};

#[test]
fn external_caller_gets_trimmed_owned_text() {
    assert_eq!(normalize_title(" Rust "), Ok("Rust".to_string()));
}

#[test]
fn external_caller_can_match_an_error() {
    assert_eq!(normalize_title(""), Err(TitleError::Empty));
}

#[test]
fn unicode_boundary_counts_characters_not_bytes() {
    let title = "\u{e9}".repeat(80);
    assert_eq!(normalize_title(&title), Ok(title));
    assert_eq!(normalize_title(&"\u{e9}".repeat(81)), Err(TitleError::TooLong));
}
```

</details>

## Check yourself
1. Can unit tests call private too_long?
   <details><summary>Answer</summary>Yes. The child module can access parent private items.</details>

2. What makes the /// Rust fence executable documentation?
   <details><summary>Answer</summary>rustdoc treats it as a documentation test under cargo test.</details>

3. Predict an import of too_long from tests/title_contract.rs.
   <details><summary>Answer</summary>It is inaccessible because that file is a separate crate and the helper is private.</details>

## Common mistakes
Read the compiler's own message and file/line first.

| Symptom | Cause | Fix |
|---|---|---|
| Wrong project runs or no manifest is found. | Terminal is outside this project. | Return to `$HOME/code101/rust201/lesson09`, next to Cargo.toml. |
| Your edit changes nothing. | The buffer was not saved. | Save all tabs, then run from the project root. |
| A starter test passes before behavior is checked. | Its body has only a TODO. | Add meaningful assertions with distinguishing inputs. |
| An integration test cannot import a helper. | Only the public contract is visible across crates. | Use the public function or a private unit module. |
| A test fails only with the whole suite. | It may rely on ordering or shared state. | Isolate state and assert contracts, not scheduling. |

## Best practice
Organize tests around the visibility and contract they exercise, keeping public examples executable. Source: [The Rust Book: test organization](https://doc.rust-lang.org/book/ch11-03-test-organization.html); [rustdoc: documentation tests](https://doc.rust-lang.org/rustdoc/write-documentation/documentation-tests.html).

## Going further
- [Rust backend capstone](../../../../capstones/backend-rust/README.md): data, identity and API hardening rather than a duplicate capstone inside this level.
## Summary
- You practiced how to place focused unit tests beside private implementation details.
- You practiced how to write an executable documentation example for a public function.
- You practiced how to test the public contract from a separate tests crate.

## Next lesson
[10. Mini project: notes API](10-mini-project-notes-api.md): combine contracts, state, tests and packaging.

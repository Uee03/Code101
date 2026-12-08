# Rust 101, Phase 1: Foundations

| Folder | Lesson | You build / exercise |
|---|---|---|
| `01-hello-rust` | Hello, Rust | first greeting / recipe card |
| `02-variables-and-types` | Variables and types | stock card / rice stock update |
| `03-input-and-math` | Input and math | tip calculator / bill splitter |
| `04-making-decisions` | Making decisions | ticket machine / grade checker |

## Get the optional source
Every file and starter is shown in the matching lesson, so no download is required. The repository is https://github.com/Uee03/Code101; choose **Code > Download ZIP**, or run `git clone https://github.com/Uee03/Code101.git`. Source for this phase is under `source/rust/101-zero-to-hero/phase-1-foundations/`; lessons are under `tutorials/rust/101-zero-to-hero/phase-1-foundations/`.

For the repository ZIP: Windows, right-click and choose **Extract All**; macOS, double-click; Linux, use the file manager's **Extract** action. Open `Code101-main`, then the source path above. If you use the project zip `packs/rust.zip`, extract it the same way: this pack is the folder `rust/101-zero-to-hero/phase-1-foundations/` inside it and contains this README. There is no required download into Downloads.

## Needs and timing
Rust 1.100.0 stable with Cargo (edition 2024; a newer stable release also works), VS Code, and the platform linker (Windows: Microsoft C++ build tools and a Windows SDK; macOS: Xcode Command Line Tools; Linux: `build-essential` or your distribution's gcc package). Lesson 01 gives the install steps, download links and check commands for each system. Standard library only, no external crates. Follow lessons 01-04 in order; no previous programming experience is needed.

Each lesson states its own time; most take 30-35 minutes and installation takes 60-90.

## Inside a lesson folder
- `code/`: the finished Cargo project with manifest, lockfile and src/main.rs; data files where needed.
- `exercise/starter/`: an intentionally unfinished but runnable exercise. Copy this folder, not only main.rs.
- `exercise/solution/`: the completed answer; try the task before opening it.
- `diagnostics/`: deliberately broken source and real Cargo output, plus captured runs in captures.json. Not a runnable project.
- `verify.json`: maintenance metadata, not needed to follow a lesson.

## Run the finished example
1. Open VS Code, choose **File > Open Folder** and pick the lesson's `code` folder (for example `01-hello-rust/code`). `Cargo.toml` must be listed directly in the Explorer panel.
2. Choose **Terminal > New Terminal**. It starts in that folder; the prompt ends in `code`.
3. Run:

**File: terminal in the selected lesson's code folder (all platforms)**
```powershell
cargo run --quiet
```

Supply the keyboard replies and compare the output with the matching lesson. Run in `code`, not `src`: relative data paths start in the terminal's current folder. Cargo creates `target` locally; it is not shipped and can be recreated.

## Do an exercise without overwriting the example
1. In VS Code right-click the lesson's `exercise/starter` folder and choose **Copy Path** (it copies the full path).
2. Run the command for your system, pasting that path in place of `<starter folder path>`. The destination `phase1-practice` must not exist yet; if it does, choose another name.

**File: terminal in any folder (Windows)**
```powershell
Copy-Item -Recurse -Path "<starter folder path>" -Destination "$HOME/code101/phase1-practice"
```

**File: terminal in any folder (macOS/Linux)**
```bash
cp -R "<starter folder path>" "$HOME/code101/phase1-practice"
```

3. Run `cd "$HOME/code101/phase1-practice"` and `code .`, finish the TODO comment following the lesson, save with Ctrl+S (Cmd+S) and run `cargo run --quiet`. Or use the lesson's typed starter route with no download. Compiler unused-mut warnings in unfinished starters are advice, not a failed build; lesson 02 explains them.

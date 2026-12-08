---
track: rust
level: 101
phase: 1
phase_name: foundations
lesson: "01"
title: "Hello, Rust"
time: 60-90 min
prerequisites: [none]
versions: { rustc: "1.100.0 stable MSVC", cargo: "1.100.0", edition: "2024" }
verified: "2026-11-23 on Windows 11, rustc 1.100.0 stable MSVC, Cargo 1.100.0"
source: source/rust/101-zero-to-hero/phase-1-foundations/01-hello-rust/
assets: []
---

# 01. Hello, Rust

## Why it matters
A recipe is useful because another person can follow it exactly. A program is a recipe for a computer; Rust checks the recipe before it runs. Today you will install the tools and make the computer greet you.

## What you will build
A greeting printed in a terminal (a window for typed commands and text replies), followed by a three-line recipe card in the exercise. This is the only lesson that installs Rust and the editor; allow 60-90 minutes, longer if Windows needs the C++ build tools (Step 2).

## Before you start
- No programming experience needed. You need internet access, a browser, permission to install software and free disk space (the Windows C++ build tools alone are several gigabytes).
- Time: 60-90 min.
- Prerequisite lessons: none. Every later lesson in this track sends you back here for installation problems.
- Work in `$HOME/code101` (created in Step 6). `$HOME` is terminal syntax for your user folder: `C:\Users\<you>` on Windows, `/Users/<you>` on macOS, `/home/<you>` on Linux. Forward slashes in these paths also work in PowerShell.
- Optional source: every file is shown in full in this lesson, so no download is needed. If you want the finished files anyway, open https://github.com/Uee03/Code101, choose **Code > Download ZIP** (or run `git clone https://github.com/Uee03/Code101.git`), extract the ZIP (Windows: right-click **Extract All**; macOS: double-click; Linux: your file manager's **Extract**) and open `Code101-main/source/rust/101-zero-to-hero/phase-1-foundations/01-hello-rust/`. Each lesson names its own source folder the same way.

### What to install
| Tool | Version the lessons use | Why you need it | Check command | Expected output | Official download |
|---|---|---|---|---|---|
| Rust toolchain via **rustup** (brings `rustc`, `cargo`) | 1.100.0 stable, edition 2024 (any newer stable also works; edition 2024 needs 1.85 or newer) | `rustc` compiles your code, `cargo` creates, builds and runs projects | `rustc --version` and `cargo --version` | `rustc 1.100.0 (...)` and `cargo 1.100.0 (...)` | https://www.rust-lang.org/tools/install |
| Windows only: Microsoft C++ build tools with a Windows SDK (MSVC) | any current Visual Studio 2022 or later build tools | Rust on Windows uses Microsoft's linker to produce `.exe` files | Step 2 check | a table row for the Visual Studio package | https://rust-lang.github.io/rustup/installation/windows-msvc.html |
| macOS only: Xcode Command Line Tools | any current | provide the linker `cc` | `xcode-select -p` | a path such as `/Library/Developer/CommandLineTools` | built into macOS (`xcode-select --install`) |
| Linux only: a C compiler and linker (Debian/Ubuntu package `build-essential`) | any current | Rust calls `cc` to link programs | `cc --version` | a version line (gcc or clang) | your distribution's package manager |
| Visual Studio Code | any current | the editor used in every lesson | `code --version` | three lines: a version number, a commit hash, an architecture | https://code.visualstudio.com/Download |
| VS Code extension `rust-lang.rust-analyzer` | current | underlines mistakes as you type and shows types | `code --list-extensions` | a list that includes `rust-lang.rust-analyzer` | VS Code Marketplace |

No Rust libraries (crates) are installed in the 101 lessons: **standard output** is the program's normal text output, **standard error** carries diagnostic messages, and Rust's **standard library** is the set of tools shipped with Rust.

## Steps
### Step 1. Open a terminal before installing anything
A **terminal** is a window for typing commands and seeing text replies. Its **shell** is the program that interprets those commands. The **prompt** is the text before your cursor; it normally shows the **current folder**, the starting location for commands. Type only the commands, never the prompt or the Markdown fences (the lines that start with three backticks).

1. **Windows:** press the Windows key, type **PowerShell**, then press Enter. A window with a prompt like `PS C:\Users\you>` opens. Use Windows PowerShell (or PowerShell 7), not Command Prompt and not a browser search box.
2. **macOS:** open **Applications > Utilities > Terminal**. A window with a prompt ending in `%` or `$` opens.
3. **Linux:** open **Terminal** from the applications menu (often Ctrl+Alt+T).

Every PowerShell command in this course works in Windows PowerShell 5.1 and PowerShell 7. A separate block is shown whenever macOS/Linux needs different commands.

### Step 2. Install the linker prerequisites for your system
Rust turns your code into a program with a **linker**, a tool that joins compiled pieces with system libraries. Rust does not ship a linker; your system must provide one. Do the block for your system only.

**Windows.** Rust needs the Microsoft C++ build tools (**MSVC**, Microsoft Visual C++) and a Windows SDK (**SDK**, a platform's software development kit). Choose the first option; it is one command with no menus to get wrong.

1. In your PowerShell window run this single line (the official command from the [rustup MSVC page](https://rust-lang.github.io/rustup/installation/windows-msvc.html)). It installs Visual Studio 2022 Community, which is free for individuals, academic and open-source use. If you need it for proprietary company work, ask your organisation which edition is licensed and replace `Community` with `BuildTools` if you already hold a Visual Studio licence.

**File: `PowerShell, any folder (Windows)`**
```powershell
winget install --id Microsoft.VisualStudio.2022.Community --source winget --force --override "--add Microsoft.VisualStudio.Component.VC.Tools.x86.x64 --add Microsoft.VisualStudio.Component.VC.Tools.ARM64 --add Microsoft.VisualStudio.Component.Windows11SDK.22621 --addProductLang En-us"
```

2. Windows asks for permission to make changes: click **Yes**. The download and installation take many minutes and show progress in the window. Wait until the prompt `PS C:\Users\you>` returns.
3. Check that it installed:

**File: `PowerShell, any folder (Windows)`**
```powershell
winget list --id Microsoft.VisualStudio.2022.Community
```

Expected: a table with one row whose **Id** is `Microsoft.VisualStudio.2022.Community`. (Typical failures: `winget` is not recognized, which means you must install **App Installer** from the Microsoft Store and reopen PowerShell; or "No package found", which means the package name changed, so use the manual route in the next list.)

**Manual route if winget does not work:** download the installer from https://visualstudio.microsoft.com/downloads/, run it, on the **Workloads** tab select **Desktop development with C++** (it includes the MSVC x64/x86 build tools and a Windows SDK), on the **Language packs** tab also tick **English**, then click **Install** and wait for it to finish. The rustup page recommends the English pack so compiler messages match the ones in these lessons.

A third route also exists: if you skip this step, rustup-init (Step 3) detects the missing tools and offers to install them itself; choose its option to install the Visual Studio prerequisites. This lesson uses the explicit command so that the result is known before Rust is installed.

**macOS.** Run this in Terminal. A dialog appears; click **Install**, accept the licence and wait for it to finish. If it says the software is already installed, nothing more is needed.

**File: `Terminal, any folder (macOS)`**
```bash
xcode-select --install
```

Check: `xcode-select -p` prints a folder path; typical output is `/Library/Developer/CommandLineTools`.

**Linux.** You need a C compiler (which also acts as the linker) and `curl` for Step 3. Run the line for your distribution; Debian and Ubuntu are shown first because this is the most common case.

**File: `Terminal, any folder (Debian/Ubuntu)`**
```bash
sudo apt update
sudo apt install build-essential curl
```

**File: `Terminal, any folder (Fedora)`**
```bash
sudo dnf install gcc curl
```

On other distributions install the package that provides `gcc` (or `clang`) and `curl` with your package manager. Check: `cc --version` prints a version line (for gcc the first line starts with `cc (` ).

### Step 3. Install Rust with rustup
**rustup** installs and manages the **toolchain**, the compiler and its supporting tools. The official page is https://www.rust-lang.org/tools/install. If `rustc --version` already prints a version, skip to Step 4.

**Windows (64-bit Intel/AMD).** This walkthrough uses native Windows, not WSL (Windows Subsystem for Linux). For ARM64 Windows pick the **ARM64** download on the official page instead of x64; for WSL follow the macOS/Linux instructions inside the WSL terminal.
1. Download [rustup-init.exe (x64)](https://static.rust-lang.org/rustup/dist/x86_64-pc-windows-msvc/rustup-init.exe) from the official page. The file lands in your **Downloads** folder.
2. Double-click `rustup-init.exe`. If Windows SmartScreen says "Windows protected your PC", click **More info**, confirm the publisher/source is rust-lang.org, then **Run anyway**.
3. A console window opens and prints a numbered menu. Type `1` and press Enter (the choice **1) Proceed with standard installation**; pressing Enter alone selects the same default). Keep the stable MSVC toolchain.
4. Wait while it downloads and installs. A successful run ends with the message `Rust is installed now. Great!` (typical wording) and `Press the Enter key to continue.` Press Enter; the window closes.
5. Close **every** open PowerShell window and open a **new** one. The installer adds `%USERPROFILE%\.cargo\bin` to **PATH**, the list of folders searched for commands; windows opened earlier do not see the change.

**macOS and Linux.** In your terminal, in any folder, run the official command below. It downloads and starts the installer; at its menu press Enter to choose the default **1) Proceed with standard installation**. It ends with `Rust is installed now. Great!` (typical wording). Then either close the terminal and open a new one, or run `. "$HOME/.cargo/env"` in the same terminal so it finds the new commands.

**File: `terminal in any folder (macOS/Linux)`**
```bash
curl --proto '=https' --tlsv1.2 -sSf https://sh.rustup.rs | sh
```

### Step 4. Check the tools
A **compiler** translates **source code** (the text you write) into an **executable** (a program your computer can run). `rustc` is the compiler. **Cargo** manages the project, asks rustc to build it and can run the result. In the **new** terminal from Step 3, any current folder is fine:

**File: `terminal in any folder`**
```powershell
rustc --version
cargo --version
```

The author captured the version lines below. Your numbers and dates may be newer; any stable release from 1.85 on works with **edition 2024**, a named set of language rules selected by the manifest.

**File: `terminal version output`**
```text
rustc 1.100.0 (0ef1bc386 2026-11-09)
cargo 1.100.0 (3acc79c0c 2026-11-05)
```

If PowerShell says `cargo : The term 'cargo' is not recognized as the name of a cmdlet, function, script file, or operable program`, close every terminal and open a new one (PATH was not reloaded). If it still fails, run `Test-Path "$HOME\.cargo\bin\cargo.exe"`; `False` means Step 3 did not finish, so run `rustup-init.exe` again. On macOS/Linux the equivalent message is `cargo: command not found`; run `. "$HOME/.cargo/env"` or open a new terminal, then check `ls "$HOME/.cargo/bin"`.

### Step 5. Install the editor Visual Studio Code
You need an editor for **plain text**: the files you write must contain only characters, with no fonts or formatting. This track uses Visual Studio Code (VS Code) because it is free, works on all three systems and, with the rust-analyzer extension, underlines mistakes before you run anything. Any other plain-text editor also works if you save files as UTF-8 text with the exact names shown (never `main.rs.txt`).

1. Install VS Code:
   - **Windows**, in PowerShell: `winget install --id Microsoft.VisualStudioCode`. Alternatively download the installer from https://code.visualstudio.com/Download and keep **Add to PATH** ticked.
   - **macOS**: download from https://code.visualstudio.com/Download, unzip it and drag **Visual Studio Code** into **Applications**; or, if you use Homebrew, run `brew install --cask visual-studio-code`.
   - **Linux**: download the `.deb` or `.rpm` package from https://code.visualstudio.com/Download and install it with your package manager, or run `sudo snap install code --classic` on a system that has snap.
2. **Close the terminal and open a new one.** On macOS also open VS Code once, press Cmd+Shift+P, type `Shell Command: Install 'code' command in PATH` and press Enter; this makes the `code` command available in new terminals.
3. Check, in any folder:

**File: `terminal in any folder`**
```powershell
code --version
```

Expected: three lines (a version number such as `1.9x.x`, a commit hash, an architecture such as `x64`). If `code` is not found, close and reopen the terminal; on macOS repeat the Shell Command step.

4. Install the Rust extension (id `rust-lang.rust-analyzer`), then list your extensions:

**File: `terminal in any folder`**
```powershell
code --install-extension rust-lang.rust-analyzer
code --list-extensions
```

Expected: the first command reports that the extension was successfully installed (typical wording: `Extension 'rust-lang.rust-analyzer' v... was successfully installed.`); the second prints a list that includes `rust-lang.rust-analyzer`. If you prefer menus: in VS Code click the **Extensions** icon on the left (Ctrl+Shift+X), search `rust-analyzer`, and click **Install** on the one published by `rust-lang`.

How you will work in every lesson (read once):
- **Open a project:** in the terminal, `cd` into its folder and run `code .` (the dot means "this folder"). VS Code opens with the **Explorer** panel on the left listing the project's files. If VS Code asks "Do you trust the authors of the files in this folder?", click **Yes, I trust the authors**. A message such as "rust-analyzer" loading at the bottom is normal; wait until it stops. Without the `code` command, use **File > Open Folder** instead.
- **Open a file:** click its name in the Explorer panel.
- **Replace a file's content** (the lessons say "replace src/main.rs with..."): click the file, press Ctrl+A (Cmd+A on macOS) to select all, paste or type the new text, then press Ctrl+S (Cmd+S).
- **Create a file** (for example a `.csv` data file): hover over the project name in the Explorer panel, click the **New File** icon, type the exact file name and press Enter, type the content, then save.
- **Save before every run.** A white dot on the file's tab means unsaved changes, which Cargo cannot see. Save with Ctrl+S (Cmd+S).
- **Terminal:** commands go in your terminal window, never inside a `.rs` file. (VS Code also has its own terminal: **Terminal > New Terminal**; it starts in the folder you opened.)

### Step 6. Create your project folder
Start in your home folder. Create `code101` if it is missing, then make a new Cargo project in `lesson01`. If that lesson folder already exists, keep your work: use it instead of rerunning cargo new. Do not run these commands inside another lesson.

**File: `terminal in your home folder (Windows)`**
```powershell
New-Item -ItemType Directory -Force "$HOME/code101"
cd "$HOME/code101"
cargo new --vcs none --name hello_rust lesson01
cd lesson01
code .
```

**File: `terminal in your home folder (macOS/Linux)`**
```bash
mkdir -p "$HOME/code101"
cd "$HOME/code101"
cargo new --vcs none --name hello_rust lesson01
cd lesson01
code .
```

What you see: on Windows the first command prints a small table naming the folder; `cargo new` prints a creation line (typical: ``Creating binary (application) `hello_rust` package``) and the prompt ends in `lesson01` after `cd`. `code .` opens VS Code showing `Cargo.toml` and a `src` folder. To recover from a wrong folder later, run `cd "$HOME/code101/lesson01"` in either shell.

`cargo new` creates a **package**, a project with a **manifest** (Cargo.toml, its configuration) and src/main.rs (the program). `--name` fixes the package name regardless of the folder name. `--vcs none` avoids creating a hidden version-control database or .gitignore file; there are exactly two initial files here. A version-control system records changes, but is not needed in this track.

### Step 7. Inspect the complete Cargo.toml
In VS Code click `Cargo.toml` in the Explorer panel (its path is `$HOME/code101/lesson01/Cargo.toml`). Compare it with the file below and leave it unchanged. **TOML** is the configuration format Cargo reads. This is the manifest Cargo generated, including the default edition.

**File: `lesson01/Cargo.toml`**
```toml
[package]
name = "hello_rust"
version = "0.1.0"
edition = "2024"

[dependencies]
```

- `[package]` begins the package settings.
- `name` gives Cargo's package name (and here the executable name); changing it would also update the generated lockfile on the next build.
- `version = "0.1.0"` is your own program's initial version, not the Rust compiler version.
- `edition = "2024"` selects the Rust language edition. Keep it unchanged for these examples.
- `[dependencies]` starts the list of external packages. It is empty because every tool used here comes with Rust's standard library. A **dependency** is another package your code uses.

### Step 8. Read the generated program
The project contains the manifest and one Rust source file. Do not create a second main.rs beside Cargo.toml: the source belongs in src/main.rs.

In VS Code click `src/main.rs` (open the `src` folder first). It already contains the full greeting below; no replacement is needed. Read it, then close the tab or leave it as it is.

**File: `lesson01/src/main.rs`**
```rust
fn main() {
    println!("Hello, world!");
}
```

## Run it
In `$HOME/code101/lesson01`, save all files (Ctrl+S) and run:

**File: `terminal in $HOME/code101/lesson01`**
```powershell
cargo run
```

Cargo first reports its build and run steps; the first run takes a few seconds. Typical lines: `Compiling hello_rust v0.1.0 (...)`, `Finished` with a profile and time, then `Running` with the path of the program. Paths and timings vary. The program itself prints the exact captured output below. Later lessons use `cargo run --quiet` to hide Cargo progress, not the program output.

This example does not ask for keyboard input.

Expected program output (captured from this source):

**File: `terminal standard output`**
```text
Hello, world!
```

### Generated files: what to keep
The first successful Cargo build creates Cargo.lock. This **lockfile** records exact resolved package versions. Keep it with this application; do not type or hand-edit it. There are no external packages here, but the file still records your package. Its complete content is:

**File: `lesson01/Cargo.lock`**
```toml
# This file is automatically @generated by Cargo.
# It is not intended for manual editing.
version = 4

[[package]]
name = "hello_rust"
version = "0.1.0"
```

Cargo also creates `target/` with platform-specific compiled build artifacts (the generated executable and supporting files). You do not edit or copy those binary files; Cargo recreates them. The downloadable pack includes Cargo.lock but needs no prebuilt target folder.

## How it works
1. `fn` introduces a **function**, a named set of instructions. `main` is the function Rust starts with. Empty `()` means it takes no inputs here. A `//` **comment** is a note for people; Rust ignores the rest of that line. The exercise starter uses one.
2. `{` and `}` enclose a **block**, a group of instructions. Four spaces of **indentation** make nesting readable; Rust uses braces, not spaces, to find the block.
3. `println!` is a **macro**, a tool that expands into Rust code. Here it prints the text between double quotes, then moves to a new line. The exclamation mark is part of its name.
4. A quoted piece of text is a **string literal**. The semicolon `;` ends this instruction.
5. `cargo run` builds and runs. It rebuilds when saved source changes. The `target` folder is replaceable build output, not a source file to type or ship.

## Try it
Print a recipe card with the recipe name Tea and two numbered instructions: Boil water. and Add tea. Match the three-line expected output below; do not display TODO.

### 1. Create a separate exercise project
No download is needed. From `$HOME/code101`, create a new project with the commands below (identical on Windows, macOS and Linux). If `lesson01-exercise` already exists, keep your edits and only change into that folder.

**File: `terminal in $HOME/code101 (all platforms)`**
```powershell
cd "$HOME/code101"
cargo new --vcs none --name hello_rust lesson01-exercise
cd lesson01-exercise
```

Cargo reports creation of the exercise project. Open it in VS Code: run `code .` in this terminal (or choose **File > Open Folder** and pick `lesson01-exercise`). Step 2 gives the file contents.

**Optional copy route instead:** in the downloaded/cloned repository, open `source/rust/101-zero-to-hero/phase-1-foundations/01-hello-rust/exercise`. Copy the `starter` folder into your existing `$HOME/code101` folder and rename the copied folder `lesson01-exercise`. Do not create the destination first or put starter *inside* it. Use this route only if that destination does not already exist. Then run `cd "$HOME/code101/lesson01-exercise"`.

### 2. Open the full starter files
`cargo new` already created a Cargo.toml identical to the manifest below, so leave it unchanged. Replace the content of `src/main.rs` with the starter file shown last in this step (click it in the Explorer panel, Ctrl+A, paste, Ctrl+S). Cargo.lock appears on the first run; it is shown for reference only, never type it. Work on the TODO comment before opening the solution.

**File: `lesson01-exercise/Cargo.toml (starter)`**
```toml
[package]
name = "hello_rust"
version = "0.1.0"
edition = "2024"

[dependencies]
```

**File: `lesson01-exercise/Cargo.lock (starter)`**
```toml
# This file is automatically @generated by Cargo.
# It is not intended for manual editing.
version = 4

[[package]]
name = "hello_rust"
version = "0.1.0"
```

**File: `lesson01-exercise/src/main.rs (starter)`**
```rust
fn main() {
    // TODO: print the recipe name, then the two steps.
    println!("Recipe: TODO");
}
```

### 3. Complete, save and run
Apply the task above and press Ctrl+S. In the exercise project folder, run:

**File: `terminal in $HOME/code101/lesson01-exercise`**
```powershell
cargo run --quiet
```

No keyboard reply is needed.

Expected output after your fix (captured from the solution):

**File: `terminal standard output for the completed exercise`**
```text
Recipe: Tea
1. Boil water.
2. Add tea.
```


<details><summary>Solution: complete project files</summary>

Each println! writes one line. The // comment in the starter is a note for people; Rust ignores everything after // on that line.

**File: `exercise/solution/Cargo.toml`**
```toml
[package]
name = "hello_rust"
version = "0.1.0"
edition = "2024"

[dependencies]
```

**File: `exercise/solution/Cargo.lock`**
```toml
# This file is automatically @generated by Cargo.
# It is not intended for manual editing.
version = 4

[[package]]
name = "hello_rust"
version = "0.1.0"
```

**File: `exercise/solution/src/main.rs`**
```rust
fn main() {
    println!("Recipe: Tea");
    println!("1. Boil water.");
    println!("2. Add tea.");
}
```

</details>

## Check yourself
1. What starts the program?
   <details><summary>Answer</summary>The main function.</details>
2. Why save before running?
   <details><summary>Answer</summary>Cargo reads the file on disk, not unsaved editor text.</details>
3. Is target a folder you must copy to share this program?
   <details><summary>Answer</summary>No. Cargo recreates it from the source and manifest.</details>

## Common mistakes
### Read a real Cargo diagnostic
This file is deliberately broken, separate from your working project. To reproduce it safely, start in `$HOME/code101` and create `lesson01-error` with the commands below (all platforms). Use a new disposable folder if that name already exists. Replace that project's src/main.rs with the shown file, save it, then run `cargo run --quiet` **inside `lesson01-error`**. Do not overwrite your working lesson.

**File: `terminal in $HOME/code101 (all platforms)`**
```powershell
cd "$HOME/code101"
cargo new --vcs none --name hello_rust lesson01-error
cd lesson01-error
```

**File: `lesson01-error/src/main.rs (repository copy: diagnostics/error.rs)`**
```rust
fn main() {
    let name = "Tea"
    println!("{name}");
}
```

**File: `terminal in $HOME/code101/lesson01-error`**
```powershell
cargo run --quiet
```

Actual captured Cargo output (line numbers follow this broken file, not the finished program; operating-system path separators may differ):

**File: `diagnostics/compiler-output.txt`**
```text
error: expected `;`, found `println`
 --> src\main.rs:2:21
  |
2 |     let name = "Tea"
  |                     ^ help: add `;` here
3 |     println!("{name}");
  |     ------- unexpected token

error: could not compile `hello_rust` (bin "hello_rust") due to 1 previous error
```

The `let name = "Tea"` line shown at line 2 has no semicolon. Here let gives a name to a value; lesson 02 calls that a variable. Add `;` after the closing quote. Read the first error and its file:line:column location before later messages. `src\main.rs` is the project file; a separate rustc run would instead name error.rs and end with "aborting" rather than Cargo's "could not compile".

| Symptom or error text | Cause | Fix |
|---|---|---|
| error: expected `;`, found `println` | The let declaration for name is missing its semicolon. | Add `;` after the closing quote on line 2. |
| cargo : The term 'cargo' is not recognized as the name of a cmdlet, function, script file, or operable program. | This terminal cannot find the installed Cargo command (macOS/Linux: `cargo: command not found`). | Close all terminals and open a new one; if it still fails, repeat Steps 3 and 4. |
| error: linker `link.exe` not found (Windows), or error: linker `cc` not found (macOS/Linux) | The linker prerequisites from Step 2 are missing. | Do Step 2 for your system, then run `cargo run` again. |
| error: could not find `Cargo.toml` in `<project>` or any parent directory | The terminal is outside any Cargo project. | Run `cd "$HOME/code101/lesson01"`, then cargo run again. |
| Old output still appears after an edit | The source was not saved, or another project is running. | Save src/main.rs with Ctrl+S; check the prompt ends in lesson01 (or its exercise folder). |

## Best practice
Keep source under src and let Cargo manage the build directory instead of compiling project files by hand. Source: [The Rust Book, Hello, Cargo!](https://doc.rust-lang.org/book/ch01-03-hello-cargo.html).

## Next lesson
**[02. Variables and types](02-variables-and-types.md)**: store and update facts with named values.

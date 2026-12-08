# C++ tutorials: 101 Zero to Hero, 201 Hero to Super Hero and 301 Super Hero to Legendary

Three levels, all for desktop-focused C++ with CMake and the standard library first:

<!-- requirements-link -->
**What to install:** every tool, SDK, package and Docker image this track needs is listed in [REQUIREMENTS.md](REQUIREMENTS.md).

<!-- verify-status:start -->
> **Verification (generated from the verify record):** 101: 12 of 12 labs pass; 201: 11 of 11 labs pass; 301: 9 of 9 labs pass. Last run 2026-12-06, Windows 11. A lab counts as verified when its code ran in a clean folder and printed what the lesson shows. Live state: [VERIFY-STATUS](../../docs/VERIFY-STATUS.md).
<!-- verify-status:end -->

| Level | For | Lessons | Status |
|---|---|---|---|
| [C++ 101: Zero to Hero](#c-101-zero-to-hero) | Complete beginners from any field | 12, console programs | run on Windows 11, 2026-12-06 |
| [C++ 201: Hero to Super Hero](#c-201-hero-to-super-hero) | Developers who finished 101 | 11, modern C++, tools, a desktop app with SQLite | run on Windows 11, 2026-12-06 |
| [C++ 301: Super Hero to Legendary](#c-301-super-hero-to-legendary) | Developers who finished 201 | 9, advanced language, concurrency and performance, interop and production | run on Windows 11, 2026-12-06 |

Shared [glossary](GLOSSARY.md). Capstone with the same stack: [desktop-cpp](../../capstones/desktop-cpp/README.md).

## C++ 101: Zero to Hero

For complete beginners from any field. You do not need to know C first. Start at 01 and work in order (you may pick another order; each lesson lists the lessons it builds on).
Language level C++20, build tool CMake 3.28 or newer, standard library only. Console programs only; desktop windows come at level 201 (below).

### What to install for 101

Lesson 01 Step 2 gives the full steps, the check commands and their expected output. Summary:

| Tool | Version | Why | Windows (PowerShell) | macOS (Terminal) | Linux (Debian/Ubuntu) | Check | Download |
|---|---|---|---|---|---|---|---|
| C++ compiler | MSVC from Visual Studio 2022 or 2026 Build Tools, or GCC 11+, or Clang 14+ | Turns your code into a program | `winget install --id Microsoft.VisualStudio.BuildTools -e --override "--passive --wait --add Microsoft.VisualStudio.Workload.VCTools --includeRecommended"` | `xcode-select --install` | `sudo apt install build-essential` | Windows: `vswhere` command of lesson 01 Step 3; macOS `clang++ --version`; Linux `g++ --version` | https://visualstudio.microsoft.com/downloads/ (Windows) |
| CMake | 3.28 or newer (Windows with Visual Studio 2026 Build Tools: 4.2 or newer) | Reads `CMakeLists.txt` and runs the compiler | `winget install --id Kitware.CMake -e` | `brew install cmake` | `sudo apt install cmake` | `cmake --version` | https://cmake.org/download/ |
| Visual Studio Code | current | Editor; extension `ms-vscode.cpptools` | `winget install --id Microsoft.VisualStudioCode -e` | `brew install --cask visual-studio-code` | `sudo snap install code --classic` | `code --version` | https://code.visualstudio.com/download |

Any plain-text editor works instead of VS Code. Alternative Windows compiler (GCC from MSYS2): lesson 01 Step 2.

### The 101 lessons

| Lesson | Read | Phase |
|---|---|---|
| 01 | [Hello, C++](101-zero-to-hero/phase-1-foundations/01-hello-cpp.md) | foundations |
| 02 | [Types and output](101-zero-to-hero/phase-1-foundations/02-types-and-output.md) | foundations |
| 03 | [Input and decisions](101-zero-to-hero/phase-1-foundations/03-input-and-decisions.md) | foundations |
| 04 | [Loops](101-zero-to-hero/phase-1-foundations/04-loops.md) | foundations |
| 05 | [Functions and references](101-zero-to-hero/phase-2-building-blocks/05-functions-and-references.md) | building-blocks |
| 06 | [Strings and vectors](101-zero-to-hero/phase-2-building-blocks/06-strings-and-vectors.md) | building-blocks |
| 07 | [Maps and algorithms](101-zero-to-hero/phase-2-building-blocks/07-maps-and-algorithms.md) | building-blocks |
| 08 | [Pointers and references](101-zero-to-hero/phase-2-building-blocks/08-pointers-and-references.md) | building-blocks |
| 09 | [Classes and RAII](101-zero-to-hero/phase-3-real-programs/09-classes-and-raii.md) | real-programs |
| 10 | [Smart pointers](101-zero-to-hero/phase-3-real-programs/10-smart-pointers.md) | real-programs |
| 11 | [Files and errors](101-zero-to-hero/phase-3-real-programs/11-files-and-errors.md) | real-programs |
| 12 | [Project: expense tracker](101-zero-to-hero/phase-3-real-programs/12-expense-tracker.md) | real-programs |

## How every lesson works

The source is optional: each lesson shows every file in full. Lesson 01 installs the tools; do it first.

### Get the optional source

Open https://github.com/Uee03/Code101 and choose **Code > Download ZIP**. Or, if you already use Git, run `git clone https://github.com/Uee03/Code101.git` in a folder where you keep projects. Git is not needed for this course.

Extract the downloaded repository ZIP: **Windows**, right-click > **Extract All** > **Extract**; **macOS**, double-click; **Linux**, right-click > **Extract Here**, or run `unzip Code101-main.zip` in Downloads (use the actual downloaded filename if different). Open the extracted `Code101-main/source/cpp/101-zero-to-hero` folder to find `phase-1-foundations`, `phase-2-building-blocks` and `phase-3-real-programs`. Each lesson's Before you start gives its full source path. Each lesson folder has `code/` (the finished project), `exercise/starter/` and `exercise/solution/`.

### Working folder

Type your own copy of each example in a fresh folder outside the source download. Lesson 01 Step 5 shows these steps; every later lesson repeats the two commands with its own folder name (`lesson02`, `lesson03`, ...).

From any folder, **Windows PowerShell**:

**File: terminal (not a saved file)**
```powershell
New-Item -ItemType Directory -Force -Path "$HOME/code101/cpp/lesson01" | Out-Null
Set-Location "$HOME/code101/cpp/lesson01"
```

**macOS/Linux**:

**File: terminal (not a saved file)**
```bash
mkdir -p "$HOME/code101/cpp/lesson01"
cd "$HOME/code101/cpp/lesson01"
```

These commands create and select the folder without printing a result. `$HOME` means your personal folder. `Set-Location` is PowerShell's `cd`; `New-Item` creates the directory, `-Force` accepts an existing one, `-Path` supplies its location and `| Out-Null` hides the creation summary. `mkdir -p` creates a folder and any missing parents on macOS/Linux. Stop if a command reports an error.

In VS Code choose **File > Open Folder**, select that single lesson folder, then **Terminal > New Terminal**. The Explorer is the file list on the left. Hover over the folder name for **New File** or **New Folder**. Create each file with its shown name. Save with **Ctrl+S** (Windows/Linux) or **Cmd+S** (macOS); a dot on a tab means unsaved. On Windows enable **File Explorer > View > Show > File name extensions** so you never end up with `main.cpp.txt`.

Check the folder with `Get-Location` (PowerShell) or `pwd` (macOS/Linux); the displayed path must end in your lesson folder. If you are elsewhere, use that lesson's recovery command.

### Build and run

Every lesson is its own small CMake project: a `CMakeLists.txt` file (the build recipe) plus one or more `.cpp` files. In the project folder run these two commands on every OS:

**File: terminal (not a saved file)**
```text
cmake -S . -B build
cmake --build build
```

The first command, **configure**, reads `CMakeLists.txt` and creates a `build` folder with the files your compiler needs. The second command, **build**, runs the compiler and creates the program. Our `CMakeLists.txt` files put the finished program in `build/out`, so you run it like this:

- **Windows PowerShell:** `.\build\out\NAME.exe` (the leading `.\` means "in this folder")
- **macOS and Linux:** `./build/out/NAME`

`NAME` is the program name that the lesson tells you. After you change a `.cpp` file, run only `cmake --build build` again, then run the program. Configure once per project folder.

If you chose the MSYS2 route in lesson 01, work in the normal PowerShell as above (lesson 01 Step 2 put `C:\msys64\ucrt64\bin` on your `Path`), add `-G Ninja` to the first command (`cmake -S . -B build -G Ninja`) and run `.\build\out\NAME.exe`. (If you prefer to work inside the **MSYS2 UCRT64** window, the same commands work there and the run command is `./build/out/NAME.exe`.)

**What you see.** Configure prints lines starting with `--` and ends with `-- Build files have been written to: <your folder>/build`. Build ends with a line that names the program and no line containing `error`. If configure stops with `CMake Error`, or the build prints `error`, the Common mistakes table of lesson 01 lists the usual causes (wrong folder, missing compiler, a generator switched after a first configure) and their fixes.

### Exercise folders

The lesson shows the full starter files, so no download is necessary. To type them yourself, create the named `tryNN` folder next to `lessonNN`, open it alone in VS Code and create the files shown, including `CMakeLists.txt`.

If you have the source, **copy the `starter` folder and rename it `try01`** for lesson 01 (use each later lesson's try name). In your file manager, select `exercise/starter`, copy it, go to `$HOME/code101/cpp`, paste it, then rename the pasted folder. Do not create `try01` and paste `starter` inside it: the try folder must directly contain `CMakeLists.txt`.

Open only the try folder in VS Code, make your changes, save, then run the build and run commands above in that folder. Try before opening the solution. Solution blocks show the changed region; replace that region and leave other lines alone. Never mix starter and solution files in one folder: two `main` functions cannot live in one program.

### About warnings

Our `CMakeLists.txt` files ask the compiler to warn about suspicious code. A **warning** is a message that does not stop the build but points at something probably wrong. Read warnings; fix them. Some starters produce a warning on purpose until you finish the TODO.

## C++ 201: Hero to Super Hero

For developers who finished C++ 101 or have 1 to 2 years of C++ practice. The level covers modern C++ (17/20, and 23 for `std::expected`), tools and quality (vcpkg, CMake presets, Catch2, sanitizers) and a desktop application with SQLite. It ends with a project, **Pocket Notes**.

Status: run on Windows 11 on 2026-12-06 (see the verification note at the top). Library versions come from the vcpkg baseline; trust your tools' real output where it differs in wording.

| Lesson | Read | Phase | Time |
|---|---|---|---|
| 01 | [Optional, variant and structured bindings](201-hero-to-super-hero/phase-1-modern-language/01-optional-variant-bindings.md) | modern-language | 50 min |
| 02 | [Views: string_view and span](201-hero-to-super-hero/phase-1-modern-language/02-views-string-view-span.md) | modern-language | 50 min |
| 03 | [STL algorithms and ranges](201-hero-to-super-hero/phase-1-modern-language/03-algorithms-and-ranges.md) | modern-language | 60 min |
| 04 | [Templates and concepts](201-hero-to-super-hero/phase-1-modern-language/04-templates-and-concepts.md) | modern-language | 60 min |
| 05 | [Move semantics and smart pointers](201-hero-to-super-hero/phase-1-modern-language/05-move-semantics-and-smart-pointers.md) | modern-language | 75 min |
| 06 | [Errors: exceptions and std::expected](201-hero-to-super-hero/phase-2-tools-and-quality/06-errors-exceptions-and-expected.md) | tools-and-quality | 60 min |
| 07 | [Dependencies and CMake presets with vcpkg](201-hero-to-super-hero/phase-2-tools-and-quality/07-vcpkg-and-cmake-presets.md) | tools-and-quality | 80 min |
| 08 | [Unit tests and sanitizers](201-hero-to-super-hero/phase-2-tools-and-quality/08-unit-tests-and-sanitizers.md) | tools-and-quality | 75 min |
| 09 | [SQLite from C++](201-hero-to-super-hero/phase-3-desktop-and-data/09-sqlite-from-cpp.md) | desktop-and-data | 90 min (two sittings) |
| 10 | [A desktop window with Dear ImGui](201-hero-to-super-hero/phase-3-desktop-and-data/10-desktop-window-imgui.md) | desktop-and-data | 85 min |
| 11 | [Project: Pocket Notes](201-hero-to-super-hero/phase-3-desktop-and-data/11-project-pocket-notes.md) | desktop-and-data | 120 min (two sittings) |

Honest total: about 13 hours for a first run, plus the waiting time of the first vcpkg builds (lessons 10 and 11 compile SDL3 and Dear ImGui: 10 to 30 minutes). Times include reading, typing and the exercise, not only the run.

### Prerequisites

- C++ 101 (all 12 lessons, or equivalent): classes, RAII, `std::vector`/`std::map`, `unique_ptr`, files, exceptions, CMake basics. Each lesson lists its own recommended earlier lessons; they are recommendations, not gates.
- Tools: a C++20 compiler (GCC 11+, Clang 14+ with libstdc++ 11+ or libc++ 16+, Visual Studio 2022 or 2026), CMake 3.28 or newer, Git. From lesson 07 on: **vcpkg** (installed in lesson 07) and on Linux/macOS Ninja; on Linux lesson 10 also needs the SDL3 development packages (listed there). From lesson 10: a desktop session (the programs open a window). Lesson 06 needs a compiler with C++23 `std::expected` including its monadic operations (GCC 13, libc++ 17 or Visual Studio 2022 17.6, or newer; it checks and says so, and lessons 07 to 11 do not need it); lesson 08's sanitizers need GCC or Clang (Linux, macOS, or Ubuntu in WSL 2 on Windows).

### Toolchain notes

- **Standard.** C++20 in every project except lesson 06 (C++23). Lessons 07 to 11 use `tl::expected`, which has the interface of `std::expected` and works with C++20, because the desktop capstone does too.
- **GUI choice.** SDL3 + Dear ImGui, the same stack as the [desktop-cpp capstone](../../capstones/desktop-cpp/README.md). Qt was the other option in the curriculum; lesson 10 explains why ImGui was chosen and when Qt is better. Dear ImGui has no screen-reader support; the lessons say so.
- **Libraries.** vcpkg manifest mode with the baseline `9eec002df1cd109f8f104cd966a763daf9751489` (release 2026.10.16), shared with the capstone. The library versions are chosen by the baseline; the lessons name the versions read from the baseline commit's port files (nlohmann-json 3.12.0, tl-expected 1.3.1, catch2 3.16.0, sqlite3 3.53.4, imgui 1.92.9, sdl3 3.4.18), and vcpkg prints the versions it really installs.
- **Presets.** `cmake --preset windows|linux|macos`, `cmake --build --preset <os>-debug`, `ctest --preset <os>`. Windows uses the Visual Studio generator, Linux and macOS use Ninja Multi-Config. The program lands in `build/<preset>/out`.

### Get the optional source for 201

Every lesson shows every file in full, so the download is optional. To get it: open https://github.com/Uee03/Code101 and choose **Code > Download ZIP** (or run `git clone https://github.com/Uee03/Code101.git`), extract it as described for 101, and open `Code101-main/source/cpp/201-hero-to-super-hero`. It has three phase folders (`phase-1-modern-language`, `phase-2-tools-and-quality`, `phase-3-desktop-and-data`), each with a `PACK-README.md` and one folder per lesson with `code/`, `exercise/starter/`, `exercise/solution/` and `verify.json`.

### Working folders and exercises (201)

- Create a folder per lesson under `$HOME/code101/cpp201/`: `lesson01`, `lesson02`, ... The first steps of each lesson give the commands for Windows PowerShell and for macOS/Linux, and say how to get back to the folder.
- Lessons 01 to 06 are small CMake projects built exactly like the 101 ones: `cmake -S . -B build`, `cmake --build build`, then `.\build\out\NAME.exe` (Windows) or `./build/out/NAME`. Exercises: copy the `starter` folder and rename the copy `try01`, `try02`, ... next to the lesson folders (the try folder must directly contain `CMakeLists.txt`).
- Lessons 07 to 11 are vcpkg projects built with presets. Their exercises are **overlays**: copy the finished `code` folder (without `build` and `vcpkg_installed`), rename it `try07`, ..., and copy the exercise files over it as the exercise `README.md` and the lesson say. Lessons 08 and 11 use a *test-first* exercise: the starter adds failing tests and you change the code until they pass.
- Never put two starters or a starter and a solution in one folder.

### How to read the 201 lessons

Work in the order of the table: each lesson builds on the earlier ones, and lesson 11 uses almost everything. Read the Common mistakes tables with care: wording marked "typical" has not been captured from a real run.

## C++ 301: Super Hero to Legendary

For developers who finished C++ 201 or have three or more years of C++ practice. The level covers the advanced language (compile-time programming, concepts, traits and CRTP, coroutines), concurrency and the memory model, performance work that starts with measurement, the C ABI with shared libraries and plugins, enforcement of the C++ Core Guidelines with hardening and fuzzing, and packaging, supply chain and a production review. Voice: trade-offs, failure modes, "when not to use this", "measurements to take" (the lessons never quote a speed), decision records and checklists.

Status: run on Windows 11 on 2026-12-06 (see the verification note at the top). ThreadSanitizer, clang-tidy gating, libFuzzer and the Linux hardening flags are described and marked "not run on this OS"; **MSVC has no ThreadSanitizer.**

| Lesson | Read | Phase | Time |
|---|---|---|---|
| 01 | [Compile-time programming: constexpr, consteval and fold expressions](301-super-hero-to-legendary/phase-1-advanced-language/01-compile-time-programming.md) | advanced-language | 75 min |
| 02 | [Concepts, type traits and CRTP](301-super-hero-to-legendary/phase-1-advanced-language/02-concepts-traits-and-crtp.md) | advanced-language | 80 min |
| 03 | [Coroutines: generators, tasks and awaitables](301-super-hero-to-legendary/phase-1-advanced-language/03-coroutines.md) | advanced-language | 95 min (two sittings) |
| 04 | [Threads, stop tokens and synchronisation](301-super-hero-to-legendary/phase-2-concurrency-and-performance/04-threads-and-synchronisation.md) | concurrency-and-performance | 90 min |
| 05 | [Atomics, the memory model and ThreadSanitizer](301-super-hero-to-legendary/phase-2-concurrency-and-performance/05-atomics-and-the-memory-model.md) | concurrency-and-performance | 100 min (two sittings) |
| 06 | [Measure first: benchmarks, allocation and caches](301-super-hero-to-legendary/phase-2-concurrency-and-performance/06-measure-first-performance.md) | concurrency-and-performance | 105 min (two sittings) |
| 07 | [The C ABI, shared libraries and plugins](301-super-hero-to-legendary/phase-3-interop-and-production/07-c-abi-shared-libraries-and-plugins.md) | interop-and-production | 110 min (two sittings) |
| 08 | [Enforcement, hardening and fuzzing](301-super-hero-to-legendary/phase-3-interop-and-production/08-enforcement-hardening-and-fuzzing.md) | interop-and-production | 110 min (two sittings) |
| 09 | [Packaging, supply chain and the production review](301-super-hero-to-legendary/phase-3-interop-and-production/09-packaging-and-the-production-review.md) | interop-and-production | 120 min (two sittings) |

Honest total: about 15 hours for a first run (885 minutes), plus the first vcpkg configure of lesson 06 (Catch2 only, a few minutes). Times include reading, typing and the exercise, not only the run.

### Prerequisites (recommendations, not gates)

- C++ 201 (all 11 lessons, or equivalent): templates and concepts, move semantics and smart pointers, `std::expected`, vcpkg and CMake presets, Catch2 and sanitizers. Each lesson lists the earlier lessons it builds on.
- Tools: a C++20 compiler (Visual Studio 2022 or newer, GCC 11+, Clang 14+; Clang 17+ for lesson 01's `consteval` and for `std::jthread` with libc++), CMake 3.28 or newer, Git; Python 3.8+ (64-bit) for lesson 07; lesson 06 needs vcpkg as in 201 lesson 07. For the Linux-only parts of lessons 05 and 08 (ThreadSanitizer, clang-tidy, libFuzzer): Clang or GCC on Linux, macOS or Ubuntu in WSL 2.
- Only the Windows toolchain (MSVC 19.52 with CMake 4.3.1 and the vcpkg baseline of the capstone) is known to build this course's projects; every Linux and macOS command is shown and marked "not run on this OS".

### Get the optional source for 301

Every lesson shows every file in full, so the download is optional. Open https://github.com/Uee03/Code101 and choose **Code > Download ZIP** (or run `git clone https://github.com/Uee03/Code101.git`), extract it as described for 101, and open `Code101-main/source/cpp/301-super-hero-to-legendary`. It has three phase folders (`phase-1-advanced-language`, `phase-2-concurrency-and-performance`, `phase-3-interop-and-production`), each with a `PACK-README.md` and one folder per lesson with `code/`, `exercise/starter/`, `exercise/solution/` and `verify.json`. The ready-made ZIP is [`packs/cpp.zip`](../../packs/cpp.zip) (one zip for the whole track: `cpp/<level-folder>/<phase-folder>/<lesson>/`; the 301 phases are `cpp/301-super-hero-to-legendary/phase-1-advanced-language`, `phase-2-concurrency-and-performance` and `phase-3-interop-and-production`).

### Working folders and exercises (301)

- Create a folder per lesson under `$HOME/code101/cpp301/`: `lesson01`, `lesson02`, ... The first step of each lesson gives the commands for Windows PowerShell and for macOS/Linux and says how to get back to the folder.
- Lessons 01 to 05 and 07 to 09 are plain CMake projects built like the 101 ones (`cmake -S . -B build`, `cmake --build build`, then `.\build\out\NAME.exe` or `./build/out/NAME`; lessons 07 to 09 say where Release matters). Exercises: copy the `starter` folder and rename the copy `try01`, `try02`, ... next to the lesson folders (the try folder must directly contain `CMakeLists.txt`); lessons 03 and 08 ask you to copy one shared header from the lesson folder into the try folder.
- Lesson 06 is a vcpkg project with CMake presets (`cmake --preset windows`, `cmake --build --preset windows-debug`, `ctest --preset windows-debug`). Its exercise is an **overlay** with a test-first starter, like 201 lessons 08 and 11.
- Never put two starters or a starter and a solution in one folder.

### How to read the 301 lessons

Work in the order of the table within a phase; the three phases are fairly independent, but lesson 05 builds on 04, 07 on the earlier ideas of 201 lesson 05, and lesson 09's production checklist refers to every lesson of the level. Sections "When not to use", "Failure modes to review" and "Measurements to take" are part of the content, not extras. Wording marked "typical" in the Common mistakes tables has not been captured from a real run.


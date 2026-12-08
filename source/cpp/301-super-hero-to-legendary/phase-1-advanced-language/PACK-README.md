# C++ 301, Phase 1: Advanced Language

**Verification.** Every lab of this phase was run on Windows 11 (MSVC 19.52, CMake 4.3.1) on 2026-12-06; the live record is `docs/VERIFY-STATUS.md` in the repository. Commands for Linux and macOS are given in the lessons and were not run on those systems. If a result differs on your machine, trust your tool's real output.

Source pack for lessons 01 to 03 of **C++ 301 (Super Hero to Legendary)**: compile-time programming (`constexpr`, `consteval`, fold expressions), concepts, type traits and CRTP, and coroutines.
The optional source is also available at https://github.com/Uee03/Code101 under `source/cpp/301-super-hero-to-legendary/phase-1-advanced-language/` (**Code > Download ZIP**, then extract the repository). Every file needed is shown in the lessons.

| Folder | Lesson | You build / exercise | Program name |
|---|---|---|---|
| `01-compile-time-programming` | Compile-time programming | CRC-32 table built by the compiler, `consteval` literal, fold expressions / popcount table | `compile_time`, `popcount` |
| `02-concepts-traits-and-crtp` | Concepts, type traits and CRTP | `Sensor` concept, `in_param_t` trait, CRTP counter / `Resettable` concept | `constraints`, `resettable` |
| `03-coroutines` | Coroutines | `Generator`, `Task`, `Scheduler` in `coro.hpp` / `multiples` generator | `coroutines`, `multiples` |

## Inside each lesson folder

| Folder or file | What it is |
|---|---|
| `code/` | Finished project: `CMakeLists.txt` and the source files. |
| `exercise/starter/` | Buildable starting point with TODO markers; copy the whole folder. |
| `exercise/solution/` | Complete answer, also independently buildable. Try first. |
| `verify.json` | Maintainer steps for a later check run (Windows commands). Learners can ignore this file. |

In lesson 03 the file `coro.hpp` is the same in `code`, `starter` and `solution` (the lesson says so).

## How to build and run any project here

1. You need a C++20 compiler (Visual Studio 2022 or newer, GCC 11+, Clang 17+ for lesson 01; Clang 14+ is enough for lessons 02 and 03) and CMake 3.28 or newer (C++ 101 lesson 01). Only the Windows toolchain (MSVC 19.52, CMake 4.3) is known to build this course's projects; the Linux and macOS commands in the lessons are marked "not run on this OS".
2. Extract the downloaded repository ZIP (Windows right-click > **Extract All**; macOS double-click; Linux **Extract Here** or `unzip`). Open one `code` folder in VS Code and a terminal in it; confirm the folder with `Get-Location` (PowerShell) or `pwd`.
3. Run the two commands in that folder (MSYS2 users add `-G Ninja` to the first):

```text
cmake -S . -B build
cmake --build build
```

4. Run the program. Windows PowerShell: `.\build\out\NAME.exe`; macOS/Linux: `./build/out/NAME` (`NAME` from the table above).

To do an exercise, copy the `starter` folder and rename it `try01`, `try02` or `try03` next to your lesson folders. The try folder must directly contain `CMakeLists.txt`.

## Needs

- Lessons 01 to 03 use only the standard library: no downloads, no accounts, no art.
- Lesson 01 needs `consteval` and `constinit`; lesson 02 concepts; lesson 03 coroutines (the `CMakeLists.txt` adds `-fcoroutines` for GCC).
- Complete C++ 201 first (lessons 04 and 05 especially); terms continue in lesson order. The glossary is `tutorials/cpp/GLOSSARY.md`.

Lesson text: `tutorials/cpp/301-super-hero-to-legendary/phase-1-advanced-language/` in the repository.

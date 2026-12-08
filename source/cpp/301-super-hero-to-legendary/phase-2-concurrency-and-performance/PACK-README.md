# C++ 301, Phase 2: Concurrency and Performance

**Verification.** Every lab of this phase was run on Windows 11 (MSVC 19.52, CMake 4.3.1) on 2026-12-06; the live record is `docs/VERIFY-STATUS.md` in the repository. Commands for Linux and macOS are given in the lessons and were not run on those systems. If a result differs on your machine, trust your tool's real output.

Source pack for lessons 04 to 06 of **C++ 301 (Super Hero to Legendary)**: threads, stop tokens and synchronisation; atomics, the memory model and ThreadSanitizer; measuring performance (benchmarks, allocation, caches).
The optional source is also available at https://github.com/Uee03/Code101 under `source/cpp/301-super-hero-to-legendary/phase-2-concurrency-and-performance/` (**Code > Download ZIP**, then extract the repository). Every file needed is shown in the lessons.

| Folder | Lesson | You build / exercise | Program name |
|---|---|---|---|
| `04-threads-and-synchronisation` | Threads, stop tokens and synchronisation | bounded blocking queue, worker threads, deadlock-free transfers / `parallel_sum` | `workers`, `parallel_sum` |
| `05-atomics-and-the-memory-model` | Atomics, the memory model and ThreadSanitizer | release/acquire, relaxed counter, spin lock, CAS loop, false sharing, a deliberate race / `update_min` | `atomics`, `racy` (optional), `minimum` |
| `06-measure-first-performance` | Measure first | Catch2 tests and benchmarks, `CountingResource`, `FlatMap` / blocked matrix sum (test first) | `perf_tests`, `perf_bench` |

## Inside each lesson folder

| Folder or file | What it is |
|---|---|
| `code/` | Finished project. |
| `exercise/starter/` | Buildable starting point with TODO markers (lessons 04 and 05: copy the whole folder; lesson 06: an overlay, see below). |
| `exercise/solution/` | Complete answer. Try first. |
| `verify.json` | Maintainer steps for a later check run (Windows commands). Learners can ignore this file. |

## How to build and run

**Lessons 04 and 05** are small CMake projects. In the project folder run `cmake -S . -B build` and `cmake --build build`, then `.\build\out\NAME.exe` (Windows) or `./build/out/NAME`. Exercise: copy the `starter` folder and rename it `try04` or `try05` next to your lesson folders (the try folder must directly contain `CMakeLists.txt`). Lesson 05 also has the options `-DSANITIZE_THREAD=ON` and `-DBUILD_RACY_DEMO=ON` (Linux or macOS with GCC or Clang only: **MSVC has no ThreadSanitizer**).

**Lesson 06** is a vcpkg project with CMake presets (the setup of C++ 201 lesson 07: a vcpkg checkout and the environment variable `VCPKG_ROOT`). In `code`: `cmake --preset windows`, `cmake --build --preset windows-debug`, `ctest --preset windows-debug`; Release for benchmarks: `cmake --build --preset windows-release`, then `.\build\windows\out\perf_bench.exe --benchmark-samples 20`. Use `linux` or `macos` instead of `windows` on those systems. The exercise is an **overlay**: copy the finished `code` folder (without `build` and `vcpkg_installed`) to `try06`, then copy the exercise `src` and `tests` over it (see the exercise `README.md`).

## Needs

- A C++20 compiler with `std::jthread` and `<stop_token>` (Visual Studio 2022 or newer, GCC 11+, Clang 17+ with a library that provides them; on macOS check your Apple Clang) and CMake 3.28 or newer.
- Lesson 06: vcpkg (baseline `9eec002df1cd109f8f104cd966a763daf9751489`, Catch2 only) and an internet connection for the first configure.
- Complete C++ 201 first; the glossary is `tutorials/cpp/GLOSSARY.md`.

## Limits

Benchmarks print numbers that depend on your machine; the lessons never quote a speed. ThreadSanitizer (also inside WSL on Windows), `perf`, Valgrind and Instruments commands are given for other systems and were not run.

Lesson text: `tutorials/cpp/301-super-hero-to-legendary/phase-2-concurrency-and-performance/` in the repository.

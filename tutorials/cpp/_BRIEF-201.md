# C++ track brief - 201 Hero to Super Hero

## Learners and outcome
Developers who finished [C++ 101](_BRIEF-101.md) (or have 1 to 2 years of C++ practice): they know variables, functions, `std::string`, `std::vector`, `std::map`, classes, RAII, `unique_ptr`, files and exceptions, and can build a CMake project. Eleven lessons in three phases; numbering restarts at 01. Voice: assume 101, explain the why, "Why this, not that" tables, Mermaid diagrams, measurable outcomes, recap answers, predict-before-run, three-rung exercises with starter and solution, check yourself, honest times. The level ends with a project: **Pocket Notes**, a desktop notes app (SDL3 + Dear ImGui window, SQLite store, Catch2 tests, sanitizer presets).

## Delivery and honesty policy
Authored under the repository rule "do not run, compile, build, install, test or check anything": no compiler, CMake, vcpkg, verifier, static check or pack builder was executed. Code and API names were written from the official documentation (cppreference, CMake, vcpkg, SQLite, Catch2, nlohmann-json, Dear ImGui and SDL headers as read for the capstone) and from the desktop-cpp capstone, which is itself unbuilt. Every lesson carries the verbatim draft notice under its H1 and front matter `verified: not yet run`; status is `written (not run)`. Expected program output is derived by reading the code; `ctest`, sanitizer and vcpkg output is labelled "typical". No output, compiler message or screenshot was invented.

## Sequence
| Phase | Lesson | Build / guided exercise | Time |
|---|---|---|---|
| phase-1-modern-language | [01. Optional, variant and structured bindings](201-hero-to-super-hero/phase-1-modern-language/01-optional-variant-bindings.md) | settings reader / `find_int` | 50 min |
| phase-1-modern-language | [02. Views: string_view and span](201-hero-to-super-hero/phase-1-modern-language/02-views-string-view-span.md) | views-only parser / `first_word`, `tail` | 50 min |
| phase-1-modern-language | [03. STL algorithms and ranges](201-hero-to-super-hero/phase-1-modern-language/03-algorithms-and-ranges.md) | leaderboard, projections, view pipeline / sort by name, `middle_names` | 60 min |
| phase-1-modern-language | [04. Templates and concepts](201-hero-to-super-hero/phase-1-modern-language/04-templates-and-concepts.md) | `average`, `show`, `describe`, `BoundedStack<T>` / constrained `largest` | 60 min |
| phase-1-modern-language | [05. Move semantics and smart pointers](201-hero-to-super-hero/phase-1-modern-language/05-move-semantics-and-smart-pointers.md) | copy/move trace, deleter, shared/weak / `Meter` move constructor | 75 min (break after Run it) |
| phase-2-tools-and-quality | [06. Errors: exceptions and std::expected](201-hero-to-super-hero/phase-2-tools-and-quality/06-errors-exceptions-and-expected.md) | `expected` parser, throwing `Volume` / `parse_port` | 60 min |
| phase-2-tools-and-quality | [07. Dependencies and CMake presets with vcpkg](201-hero-to-super-hero/phase-2-tools-and-quality/07-vcpkg-and-cmake-presets.md) | JSON config reader, library plus executable / `describe` | 80 min |
| phase-2-tools-and-quality | [08. Unit tests and sanitizers](201-hero-to-super-hero/phase-2-tools-and-quality/08-unit-tests-and-sanitizers.md) | Catch2 tests, ASan/UBSan presets, buggy demo / name rules (tests first) | 75 min |
| phase-3-desktop-and-data | [09. SQLite from C++](201-hero-to-super-hero/phase-3-desktop-and-data/09-sqlite-from-cpp.md) | RAII wrappers, `NoteStore`, transactions, bound parameters / `pinMatching` | 90 min (two sittings, break after Step 4) |
| phase-3-desktop-and-data | [10. A desktop window with Dear ImGui](201-hero-to-super-hero/phase-3-desktop-and-data/10-desktop-window-imgui.md) | to-do window, model/view split, accessibility notes / duplicate rule | 85 min |
| phase-3-desktop-and-data | [11. Project: Pocket Notes](201-hero-to-super-hero/phase-3-desktop-and-data/11-project-pocket-notes.md) | notes app, 14 tests, sanitizers / control-character rule (tests first) | 120 min, two sittings (break after Step 5) |

Total about 13 hours of first-time work.

## GUI choice: Dear ImGui with SDL3 (not Qt)
CURRICULUM.md allows "Qt or Dear ImGui". The [desktop-cpp capstone](../../capstones/desktop-cpp/README.md) is built on SDL3 + Dear ImGui, so level 201 uses the same stack: what is learned carries over, it builds from vcpkg in minutes, immediate mode keeps the data flow readable, and there is no code generator or licence decision. The honest limits are stated in lesson 10 and lesson 11: Dear ImGui has **no accessibility tree** (screen readers cannot read it), is not native-looking, and has basic text input; Qt (LGPL or commercial, QAccessible) or a native toolkit is recommended for public products. The model/view split (`TodoList`, `NoteStore` versus `TodoApp`, `NotesApp`) is taught precisely so that the view layer can be replaced.

## Versions and API decisions
- Language: C++20 everywhere (CMake `cxx_std_20` or `CMAKE_CXX_STANDARD 20`, extensions off), as in 101 and the capstone. **Exception: lesson 06 uses C++23** (`cxx_std_23`, `std::expected` with monadic operations: GCC 13, libc++ 17 / Clang 17, Visual Studio 2022 17.6 or newer) behind a `#if __cpp_lib_expected < 202211L #error` guard; lessons 07 to 11 use `tl::expected` (same interface, C++20) as the capstone does.
- CMake 3.28 or newer; presets format version 6. Compilers: GCC 11+, Clang 14+ (with libc++ 16+ for ranges), Visual Studio 2022.
- vcpkg builtin-baseline `9eec002df1cd109f8f104cd966a763daf9751489` (release 2026.10.16), copied from [capstones/desktop-cpp/VERSIONS.md](../../capstones/desktop-cpp/VERSIONS.md). Library versions are chosen by the baseline. Versions read from the baseline commit's `ports/<name>/vcpkg.json` files on 2026-12-01: nlohmann-json 3.12.0, tl-expected 1.3.1, catch2 3.16.0, sqlite3 3.53.4, imgui 1.92.9, sdl3 3.4.18 (VERSIONS.md quotes the newer master values). vcpkg prints the resolved versions.
- CMake targets used: `nlohmann_json::nlohmann_json`, `tl::expected`, `unofficial::sqlite3::sqlite3` (vcpkg port usage file), `Catch2::Catch2WithMain` with `catch_discover_tests`, `SDL3::SDL3`, `imgui::imgui` (imgui features `sdl3-binding`, `sdl3-renderer-binding`), as in the capstone.
- Triplets as in the capstone: `x64-windows-static-md`, `x64-linux`, `arm64-osx` (Intel Macs use `x64-osx`). Windows uses the Visual Studio generator; Linux and macOS use Ninja Multi-Config. Output goes to `build/<preset>/out` through `$<1:out>`.
- Sanitizers need GCC or Clang (`-fsanitize=address,undefined`); lesson 08 teaches them on Linux, macOS or Ubuntu in WSL and points to the MSVC AddressSanitizer documentation. LeakSanitizer is not available on Apple silicon (said in the lesson).
- SQLite is wrapped with `unique_ptr` and custom deleters; every SQL statement uses prepared statements with bound parameters (`sqlite3_bind_text64`, `sqlite3_bind_int64`); `SQLITE_OPEN_FULLMUTEX`; `PRAGMA foreign_keys = ON`; no `AUTOINCREMENT` (explained).

## Layout and build decisions
- Lessons 01 to 06: one CMake project per lesson and per exercise folder (`CMakeLists.txt` + `main.cpp`), 101 style; program names `values`, `views`, `players`, `generics`, `ownership`, `errors`.
- Lessons 07 to 11: vcpkg projects. **Exercise folders are overlays** (only the files that change, plus a `README.md`), as in the capstone; `verify.json` copies `exercise/solution` over `code` and rebuilds.
- Lessons 08 and 11 end with a **test-first exercise**: the starter overlay adds failing tests, the learner changes the code until they pass.
- Genuinely identical files are not repeated (lessons-learned rule 25) and are listed in `verify.json` under `skip_lesson_check`: lesson 08 (`.gitignore`, `src/main.cpp`, `src/config/Config.hpp`, `src/config/Config.cpp` from lesson 07), lessons 09 and 10 (`CMakePresets.json` from lesson 07), lesson 11 (`Result.hpp`, `Sqlite.hpp/.cpp`, `Validation.hpp`, `NoteStore.hpp/.cpp` from lesson 09 and `Platform.hpp` from lesson 10). The lessons say exactly which earlier step shows each file.
- `verify.json` commands use the Windows presets (`cmake --preset windows`, `build/windows/out/...`) like the capstone; on other systems change the preset name. GUI programs are never run by `verify.json` (they open a window).
- No art (`assets: []`), no secrets, no lockfiles (vcpkg manifest mode resolves from the baseline).

## Teaching rules applied
Security by default (bound SQL parameters, user text never a format string or ImGui label, bounded buffers and sizes, per-user database folder, generic messages for database errors, honest "not encrypted"); accessibility notes in lessons 10 and 11 (keyboard navigation, scaling, text instead of colour, no screen-reader support); ownership and RAII in every library wrapper; "Why this, not that" in every lesson; phase reviews in lessons 05, 08 and 11, plus a level review in lesson 11.

## Sources (Tier 1: official)
- C++ Core Guidelines: https://isocpp.github.io/CppCoreGuidelines/CppCoreGuidelines (rule ids cited in each Best practice)
- cppreference: https://en.cppreference.com/ (optional, variant, string_view, span, ranges, concepts, expected, from_chars, smart pointers)
- CMake presets: https://cmake.org/cmake/help/latest/manual/cmake-presets.7.html
- vcpkg documentation: https://learn.microsoft.com/en-us/vcpkg/ (manifest reference, versioning, CMake integration); ports read on https://github.com/microsoft/vcpkg/tree/master/ports
- Conan 2 tutorial (comparison only): https://docs.conan.io/2/tutorial.html
- Catch2: https://github.com/catchorg/Catch2/tree/devel/docs and its CMake integration page
- Clang AddressSanitizer and UndefinedBehaviorSanitizer: https://clang.llvm.org/docs/AddressSanitizer.html, https://clang.llvm.org/docs/UndefinedBehaviorSanitizer.html; MSVC ASan: https://learn.microsoft.com/en-us/cpp/sanitizers/asan
- SQLite C interface: https://www.sqlite.org/cintro.html, https://www.sqlite.org/c3ref/bind_blob.html, https://www.sqlite.org/lang_transaction.html, https://www.sqlite.org/security.html
- nlohmann/json: https://json.nlohmann.me/
- tl::expected: https://github.com/TartanLlama/expected
- Dear ImGui: https://github.com/ocornut/imgui (README, FAQ); SDL3: https://wiki.libsdl.org/SDL3/FrontPage; Qt for comparison: https://doc.qt.io/qt-6/gettingstarted.html

## Scope boundary
[capstones/desktop-cpp](../../capstones/desktop-cpp/README.md) owns the full desktop client: authenticated HTTP, OIDC/PKCE sign-in, worker threads and thread-safe state, hardening and CPack packaging. Level 201 touches those ideas (`Result`, RAII wrappers, layers, Catch2, sanitizers, presets) and links to the capstone chapters; it does not teach networking, authentication or threading. Concurrency, coroutines, template metaprogramming in depth, ABI/plugins, clang-tidy and performance work are 301.

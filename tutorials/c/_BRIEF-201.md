# C track brief - 201 Hero to Super Hero

## Learners and outcome
Developers who finished C 101 (about 1 to 2 years of experience, or the 101 expense tracker). They assume functions, pointers, structs, `malloc`/`free`, files, headers, a Makefile and CMake. Voice: explain the *why*, add "Why this, not that" boxes, Mermaid diagrams for structure, recap questions, predict-before-run, three-rung exercises (guided, change, stretch with no single answer), check-yourself questions, honest times. Eleven lessons in three phases; numbering restarts at 01. The level ends with a project, **Dot Pad**, a small SDL3 desktop program with an opaque model, a versioned binary file format, tests, a sanitizer preset and a static-analysis pass. It is the stepping stone to the capstone `capstones/desktop-c` (SDL3, Nuklear, libcurl, cJSON), which the lessons link to.

## Delivery and honesty policy
The repository owner's rule (2026-11-23, `docs/WRITING-BRIEF.md`, latest user rule) applies: **nothing was compiled, run, built, installed, tested or checked** while writing this level. No `gcc`/`cl`, no CMake, no vcpkg, no `verify_labs.py` (not even `--static`), no `build_packs.py`. Expected outputs were derived by reading the code; reports from sanitizers, Valgrind, analysers, CTest and any window appearance are labelled "typical" or "described, not a screenshot". Every lesson has `verified: not yet run`, the verbatim draft notice under its H1, and a `verify.json` for a later authorised run. Status of every lesson is `written (not run)`.

Edits were limited to `tutorials/c/` (this file, `_STATE-201.md`, `GLOSSARY.md`, `README.md`, the 201 lessons) and `source/c/201-hero-to-super-hero/`. Other tracks, `CONTEXT.md`, `docs/`, `.github/`, `scripts/`, `reviews/`, `capstones/` and the root README are untouched. No art (`assets: []`), no secrets, UTF-8 without BOM.

## Sequence
| Phase | Lesson | Build / guided exercise | Time |
|---|---|---|---|
| phase-1-data-and-errors | [01. Dynamic arrays and linked lists](201-hero-to-super-hero/phase-1-data-and-errors/01-dynamic-arrays-and-lists.md) | growable `IntVec`, `IntList` with `Node **link` / `remove_all` | 55-70 min |
| phase-1-data-and-errors | [02. Hash tables](201-hero-to-super-hero/phase-1-data-and-errors/02-hash-tables.md) | `StrMap` with chaining, growth and word count / open-addressing int set | 60-75 min |
| phase-1-data-and-errors | [03. Error-handling patterns](201-hero-to-super-hero/phase-1-data-and-errors/03-error-handling-patterns.md) | status enum, detail struct, `errno`, `goto cleanup` / `copy_file` | 60-75 min |
| phase-2-safety-and-tools | [04. Modules and opaque types](201-hero-to-super-hero/phase-2-safety-and-tools/04-modules-and-opaque-types.md) | RPN calculator on an opaque `Stack` / opaque `Counter` | 55-70 min |
| phase-2-safety-and-tools | [05. Undefined behavior](201-hero-to-super-hero/phase-2-safety-and-tools/05-undefined-behavior.md) | checked `add_int`/`mul_int`/`div_int`, function pointers, `memcpy` punning / `abs_int` | 50-65 min |
| phase-2-safety-and-tools | [06. Sanitizers and Valgrind](201-hero-to-super-hero/phase-2-safety-and-tools/06-sanitizers-and-valgrind.md) | the `bugs.c` zoo, ASan, UBSan, Valgrind / fix a leaking, overflowing program | 65-85 min |
| phase-2-safety-and-tools | [07. Unit testing with a tiny harness](201-hero-to-super-hero/phase-2-safety-and-tools/07-unit-testing-with-a-tiny-harness.md) | `minitest.h`, `strutil`, 20 checks, CTest / leap-year bug | 60-75 min |
| phase-2-safety-and-tools | [08. Static analysis and warnings](201-hero-to-super-hero/phase-2-safety-and-tools/08-static-analysis-and-warnings.md) | `lint_me.c`, `-Wall -Wextra`, `-fanalyzer`, clang-tidy, cppcheck, `/analyze` / fix under `-Werror` | 55-75 min |
| phase-3-desktop | [09. File formats](201-hero-to-super-hero/phase-3-desktop/09-file-formats.md) | binary v1/v2 and text score files, byte order, damaged-file tests / big-endian helpers | 70-90 min |
| phase-3-desktop | [10. A window and an event loop with SDL3](201-hero-to-super-hero/phase-3-desktop/10-window-and-event-loop-sdl3.md) | dot board, wait loop, dirty flag, accessibility notes / scripted event loop | 90-120 min, two sittings |
| phase-3-desktop | [11. Project: Dot Pad](201-hero-to-super-hero/phase-3-desktop/11-project-dot-pad.md) | opaque `DotPad`, binary save/load, 50 checks, `asan` preset / bounding box | 100-130 min, two sittings |

Order logic: 01 and 02 give the data structures; 03 gives the error vocabulary every later lesson uses; 04 hides a type behind a header; 05 to 08 are the safety tools (what can go wrong, tools that run the code, tests that run it, tools that read it); 09 gives the format; 10 gives the window; 11 combines everything. Lesson 07's harness and lesson 06's presets are reused in 11; lesson 09's helpers reappear in 11.

## Version and tool decisions
- **Language:** C17 (`-std=c17`, extensions off in CMake; MSVC `/std:c17`). `_Static_assert` (C11) and `%zu` are used; C23 features (`<stdckdint.h>`, `[[fallthrough]]`) are only mentioned.
- **Compilers:** gcc 11+, clang, MSVC 2019 16.8+. Windows: MSYS2 or MSVC for lessons 01 to 09 (as C 101); **MSVC route** for 10 and 11 because vcpkg builds SDL3 best with it (same decision as `capstones/desktop-c/VERSIONS.md`).
- **GUI:** SDL3 through vcpkg manifest mode (`sdl3`), CMake 3.21+ presets (`default`, plus `asan` in 11), `find_package(SDL3 CONFIG)` and `SDL3::SDL3`, the same pattern as the capstone. SDL3 names used were read in the SDL3 wiki: `SDL_Init` returns `bool`, `SDL_CreateWindowAndRenderer`, `SDL_WaitEvent`, `SDL_PollEvent`, `SDL_ConvertEventToRenderCoordinates`, `SDL_GetCurrentRenderOutputSize`, `SDL_RenderRect`, `SDL_RenderFillRect`, `SDL_RenderDebugText` (SDL 3.2.0 or newer), `SDLK_*`, `SDL_EVENT_*`. Win32 is mentioned only as a note and a row in a table; GTK and Qt are mentioned as accessible alternatives.
- **Tools:** Valgrind (Linux, WSL), ASan/UBSan/LeakSanitizer (gcc, clang), MSVC AddressSanitizer (VS 2019 16.9+, ASan only), `clang-tidy` (checks `clang-analyzer-*`, `bugprone-*`, `cert-err33-c`, `readability-braces-around-statements`), `cppcheck` (`--enable=warning,style,portability --std=c11`), `gcc -fanalyzer` (GCC 10+), MSVC `/analyze`. Tests: a hand-rolled header, no downloads; CTest via `enable_testing()`/`add_test`.
- **Security by default:** every allocation and every `fopen`/`fread` result checked; size computations checked against `SIZE_MAX` or bounded by a constant; file readers validate magic, version, count, length and trailing data; status enums instead of silent failure; no secrets, no network.
- **Accessibility:** lesson 10 (and 11 by reference): keyboard operation for every action, contrast ratios computed by hand with the WCAG formula and labelled as such, no colour-only meaning, no flashing, and the honest limit that pixel-drawn SDL windows are invisible to screen readers (as in the capstone, D-28).

## Tier 1 sources used
- C reference (`realloc`, `calloc`, `errno`, `assert`, `fread`, undefined behavior, struct): https://en.cppreference.com/w/c
- SEI CERT C Coding Standard (INT30-C, INT32-C, MEM35-C, ERR33-C and others): https://wiki.sei.cmu.edu/confluence/display/c/SEI+CERT+C+Coding+Standard
- GCC warning and instrumentation options: https://gcc.gnu.org/onlinedocs/gcc/Warning-Options.html and https://gcc.gnu.org/onlinedocs/gcc/Instrumentation-Options.html
- Clang AddressSanitizer: https://clang.llvm.org/docs/AddressSanitizer.html; clang-tidy: https://clang.llvm.org/extra/clang-tidy/ (checks `cert-err33-c`, `bugprone-sizeof-expression` read)
- Valgrind quick start: https://valgrind.org/docs/manual/quick-start.html
- Microsoft AddressSanitizer: https://learn.microsoft.com/en-us/cpp/sanitizers/asan
- Cppcheck manual: https://cppcheck.sourceforge.io/manual.html
- CMake `add_test`, CTest: https://cmake.org/cmake/help/latest/command/add_test.html and https://cmake.org/cmake/help/latest/manual/ctest.1.html
- SDL3 wiki (`SDL_WaitEvent`, `SDL_RenderDebugText`, `SDL_ConvertEventToRenderCoordinates`, categories events and render): https://wiki.libsdl.org/SDL3/
- WCAG 2.2 (1.4.3, 1.4.11, 2.1.1): https://www.w3.org/TR/WCAG22/
- vcpkg manifest mode: https://learn.microsoft.com/en-us/vcpkg/concepts/manifest-mode

## Scope boundary
`capstones/desktop-c` owns the real application: Nuklear widgets, HTTP and JSON, OAuth with PKCE, worker thread, leak report, hardening flags and packaging. Lessons 04, 09, 10 and 11 link to its chapters rather than duplicating them. This level does not teach threads, custom allocators, portability layers or secure-coding rule sets (C 301), nor GTK or Win32 programming (only mentioned).

## Pack conventions
Each lesson folder has `code/`, `exercise/starter/`, `exercise/solution/` and `verify.json`; each phase has a `PACK-README.md`. Exercises are standard-library-only single files, except lessons 04 (three files) and 07 and 11 (an extra `minitest.h` copy), so they compile with one command and need no SDL. Generated files (`build/`, `vcpkg_installed/`, binaries, `*.dpad`, test files) are never part of the pack. The packs would be built with `python scripts\build_packs.py c` (one project zip, `packs/c.zip`) in a later, authorised block.

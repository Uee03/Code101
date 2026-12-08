# C 201, Phase 2: Safety and tools

Source pack for lessons 04 to 08 of **C 201 (Hero to Super Hero)**. The lessons are in `tutorials/c/201-hero-to-super-hero/phase-2-safety-and-tools/` of https://github.com/Uee03/Code101 (**Code > Download ZIP**, or `git clone`). Every file is shown in full in its lesson, so the pack is optional.

## Prerequisites and extraction
C 101 finished and phase 1 of C 201 recommended. A C17 compiler as in C 101 lesson 01, Step 2 (gcc 11 or newer, clang, or Microsoft `cl`). Extra tools, each described with install and check commands in the lesson's **Before you start**: lesson 06 needs the sanitizers that come with gcc or clang (MSVC: AddressSanitizer only), GNU Make, and Valgrind 3.18 or newer (Linux or WSL 2 only); lesson 07 needs CMake 3.21 or newer (CTest is part of it); lesson 08 optionally needs `clang-tidy`, `cppcheck`, `gcc -fanalyzer` (gcc 10 or newer) and MSVC `/analyze`. Windows: right-click `packs/c.zip` (this pack is the folder `c/201-hero-to-super-hero/phase-2-safety-and-tools/` inside it, or the same folder in the repository), **Extract All**. macOS: double-click. Linux: `unzip`.

| Folder | Lesson | You build / exercise | Build command (in `code/`) |
|---|---|---|---|
| `04-modules-and-opaque-types` | Modules and opaque types | RPN calculator on an opaque `Stack` / opaque `Counter` | `gcc -std=c17 -Wall -Wextra -Wpedantic -o app main.c stack.c` |
| `05-undefined-behavior` | Undefined behavior | overflow-safe `add_int`, `mul_int`, `div_int` / `abs_int` | `gcc -std=c17 -Wall -Wextra -Wpedantic -o app main.c safe_int.c` |
| `06-sanitizers-and-valgrind` | Sanitizers and Valgrind | the `bugs.c` zoo, a Makefile, ASan/UBSan and Valgrind runs / fix `exercise.c` | `make` (Linux, WSL, macOS), then `./bugs_plain ok`, `./bugs_san heap-overflow` |
| `07-unit-testing-with-a-tiny-harness` | Unit testing | `minitest.h`, `strutil`, 20 checks, CTest / leap-year bug | `gcc -std=c17 -Wall -Wextra -Wpedantic -o test_strutil test_strutil.c strutil.c` or `cmake -S . -B build` |
| `08-static-analysis-and-warnings` | Static analysis and warnings | `lint_me.c` with latent bugs, a `.clang-tidy` file / fix warnings under `-Werror` | `gcc -std=c17 -Wall -Wextra -o lint_me lint_me.c` |

Microsoft compiler: `cl /nologo /std:c17 /W4 /D_CRT_SECURE_NO_WARNINGS /Fe:app.exe <the .c files>`; MSVC AddressSanitizer: add `/Zi /fsanitize=address` and use the Developer PowerShell for VS.

## Inside each lesson folder
| Folder or file | What it is |
|---|---|
| `code/` | the finished source of the lesson |
| `exercise/starter/` | starting point with TODO comments; copy the whole folder and rename it `tryNN` (lesson 04 and 07 starters have several files) |
| `exercise/solution/` | the answer; try first |
| `verify.json` | maintainer checks for a later authorised run; learners can ignore it |

## Warnings are expected
`06/code/bugs.c` and `08/code/lint_me.c` are **broken on purpose**. Build them as the lessons say; the compiler warnings are part of the lesson. Never copy code from them into real programs. The Makefile of lesson 06 needs a real Tab at the start of each command line.
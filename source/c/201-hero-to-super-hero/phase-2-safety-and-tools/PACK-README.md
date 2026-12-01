# C 201, Phase 2: Safety and tools

**Written (not run).** Nothing in this pack has been compiled or executed. The expected outputs in the lessons were derived by reading the code; sanitizer, Valgrind and analyser reports in the lessons are labelled "typical" because their exact text depends on your tool version.

Source pack for lessons 04 to 08 of **C 201 (Hero to Super Hero)**. The lessons are in `tutorials/c/201-hero-to-super-hero/phase-2-safety-and-tools/` of https://github.com/Uee03/Code101 (**Code > Download ZIP**, or `git clone`). Every file is shown in full in its lesson, so the pack is optional.

## Prerequisites and extraction
C 101 finished and phase 1 of C 201 recommended. A C17 compiler. Lessons 06 and 08 use extra tools, each optional except the compiler: Valgrind (Linux, WSL), AddressSanitizer and UBSan (gcc or clang; MSVC has AddressSanitizer only), `clang-tidy`, `cppcheck`, `gcc -fanalyzer`, MSVC `/analyze`. Lesson 07 also uses CMake 3.21 or newer. Windows: right-click the ZIP, **Extract All**. macOS: double-click. Linux: `unzip`.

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

## Verification and limits
Not compiled or run. Static check and pack building were not run either (author rule of this authoring block). No art, no downloads except the optional tools named above.

---
track: c
level: 201
phase: 2
phase_name: safety-and-tools
lesson: "07"
title: "Unit testing with a tiny harness"
time: "60-75 min"
prerequisites: ["c-201-04", "c-201-06"]
versions: { c_standard: "C17", gcc: "11 or newer (or clang, or MSVC 2019 16.8+)", cmake: "3.21 or newer" }
verified: 2026-12-06 on Windows 11, gcc 16.2.0, CMake 4.3.1
source: source/c/201-hero-to-super-hero/phase-2-safety-and-tools/07-unit-testing-with-a-tiny-harness/
assets: []
---

# 07. Unit testing with a tiny harness


## What you will be able to do
By the end of this lesson you will be able to:
- write a 50-line test harness (checks, test names, a summary and an exit code) with preprocessor macros, and explain each macro;
- test a module through its public functions, including the edge cases (empty, too long, out of range);
- read a failure message and fix the code or the test;
- run the tests with `ctest` and under the sanitizers of lesson 06.

## Recap
1. Why do sanitizers need tests? <details><summary>Answer</summary>They only check the code a run executes; a test run is what executes it.</details>
2. What is the benefit of an opaque type for testing? <details><summary>Answer</summary>Tests can only use the public functions, so they pin the contract and not the layout.</details>
3. What does `str_to_int`-style parsing need besides "the digits parsed"? <details><summary>Answer</summary>A check that the whole text was used (`*end == '\0'`) and a range check (lesson 03).</details>

## Why it matters
Every lesson so far ended with you reading the output and deciding "looks right". That does not scale: after the tenth change nobody re-reads everything. A **unit test** is a small program that calls one function with chosen inputs and compares the result with the answer you decided on in advance; a test suite is the set of them, and it runs in seconds. C gives you no test framework in the standard library, but you need very little: this lesson builds one in a single header so that you see exactly what a framework does. The project of lesson 11 ships with such tests, and the capstone [desktop client](../../../../capstones/desktop-c/README.md) lists "unit tests" under its limits; this is the way you would add them.

## What you will build
A tiny test header `minitest.h`, a module `strutil` with three string helpers (`str_starts_with`, `str_trim`, `str_to_int`) and a test file with twenty checks, built by a short CMake file so that `ctest` can run it.

```mermaid
flowchart LR
    T["test_strutil.c<br/>test_starts_with, test_trim, test_to_int"] -->|"calls the public functions"| S["strutil.c"]
    T -->|"CHECK macros"| M["minitest.h<br/>counts checks and failures"]
    M -->|"summary and exit code"| CT["ctest: pass or fail"]
```

## Before you start
- Knowledge: lessons 04 to 06 done.
- Tools: a C17 compiler from [C 101 lesson 01, Step 2](../../101-zero-to-hero/phase-1-foundations/01-hello-c.md#step-2-install-a-c-compiler-and-cmake) (gcc 11 or newer, clang, or Microsoft `cl`), and **CMake 3.21 or newer** (the lessons were checked with 4.3.1), which includes the test runner **CTest** (nothing else to install). If you do not have CMake yet, install it once:

| System | Install CMake | Check | Expected |
|---|---|---|---|
| Windows route A (MSYS2) | in the **MSYS2 UCRT64** window: `pacman -S --needed mingw-w64-ucrt-x86_64-cmake mingw-w64-ucrt-x86_64-make` | PowerShell: `cmake --version`, `ctest --version`, `mingw32-make --version` | `cmake version 3.21.0` or higher, `ctest version 3.21.0` or higher, `GNU Make ...` |
| Windows route B (Microsoft compiler) | PowerShell: `winget install --id Kitware.CMake -e` | Developer PowerShell for VS 2022 (a new window): `cmake --version`, `ctest --version` | `cmake version 3.21.0` or higher, `ctest version 3.21.0` or higher |
| macOS | `brew install cmake` | `cmake --version`, `ctest --version` | the same |
| Debian, Ubuntu | `sudo apt update` then `sudo apt install cmake` | `cmake --version`, `ctest --version` | the same; if it prints a version older than 3.21, install a newer CMake from https://cmake.org/download/ |
| Fedora | `sudo dnf install cmake` | `cmake --version`, `ctest --version` | the same |

- Time: 60 to 75 minutes for a first read, typing and the exercise.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/c/201-hero-to-super-hero/phase-2-safety-and-tools/07-unit-testing-with-a-tiny-harness/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- Working folder: `lesson07` under `$HOME/code101/c201`. Recovery: PowerShell `Set-Location "$HOME/code101/c201/lesson07"`; macOS/Linux `cd "$HOME/code101/c201/lesson07"`.

## Steps

### Step 1. Create the working folder
**File: terminal (Windows PowerShell)**
```powershell
New-Item -ItemType Directory -Force -Path "$HOME/code101/c201/lesson07" | Out-Null
Set-Location "$HOME/code101/c201/lesson07"
```

**File: terminal (macOS/Linux)**
```bash
mkdir -p "$HOME/code101/c201/lesson07"
cd "$HOME/code101/c201/lesson07"
```
Expected result: no output. Five files go into this folder.

### Step 2. The module under test
Create `strutil.h` and `strutil.c`. Three small functions, each with edge cases that are easy to get wrong: a prefix longer than the text, text made only of spaces, a number with trailing junk or one too big for an `int`.

**File: `strutil.h`**
```c
#ifndef STRUTIL_H
#define STRUTIL_H

#include <stdbool.h>
#include <stddef.h>

bool str_starts_with(const char *text, const char *prefix);
size_t str_trim(char *text);
bool str_to_int(const char *text, int *out);

#endif
```

**File: `strutil.c`**
```c
#include "strutil.h"

#include <ctype.h>
#include <errno.h>
#include <limits.h>
#include <stdlib.h>
#include <string.h>

bool str_starts_with(const char *text, const char *prefix) {
    return strncmp(text, prefix, strlen(prefix)) == 0;
}

size_t str_trim(char *text) {
    size_t length = strlen(text);
    size_t start = 0;
    while (start < length && isspace((unsigned char)text[start])) {
        start++;
    }
    while (length > start && isspace((unsigned char)text[length - 1])) {
        length--;
    }
    memmove(text, text + start, length - start);
    text[length - start] = '\0';
    return length - start;
}

bool str_to_int(const char *text, int *out) {
    if (text[0] == '\0' || isspace((unsigned char)text[0])) {
        return false;
    }
    char *end = NULL;
    errno = 0;
    long value = strtol(text, &end, 10);
    if (*end != '\0' || errno == ERANGE || value > INT_MAX || value < INT_MIN) {
        return false;
    }
    *out = (int)value;
    return true;
}
```
- `str_starts_with` compares only as many characters as the prefix has. An empty prefix always matches; a prefix longer than the text hits the text's `'\0'` and differs.
- `str_trim` works in place: it finds the first and last non-space character, moves that slice to the front with `memmove` (overlapping move) and writes a new terminator. `isspace` needs its argument cast to `unsigned char`, because a negative `char` value is undefined behavior for `isspace`.
- `str_to_int` rejects empty text, a leading space (`strtol` would skip it silently), trailing characters, `ERANGE` (too big for `long`) and values outside `int` (on systems where `long` is wider than `int`, such as Linux and macOS).

### Step 3. The harness
Create `minitest.h`. It is a header-only harness: the counters are `static` variables in the header, so it supports exactly **one** `.c` file per test program, which is all we need here.

**File: `minitest.h`**
```c
#ifndef MINITEST_H
#define MINITEST_H

#include <stdio.h>
#include <string.h>

static int mt_checks = 0;
static int mt_failures = 0;

#define CHECK(condition) \
    do { \
        mt_checks++; \
        if (!(condition)) { \
            mt_failures++; \
            printf("FAIL %s:%d: %s\n", __FILE__, __LINE__, #condition); \
        } \
    } while (0)

#define CHECK_INT_EQ(actual, expected) \
    do { \
        long long mt_actual = (long long)(actual); \
        long long mt_expected = (long long)(expected); \
        mt_checks++; \
        if (mt_actual != mt_expected) { \
            mt_failures++; \
            printf("FAIL %s:%d: %s is %lld, expected %lld\n", __FILE__, __LINE__, #actual, mt_actual, mt_expected); \
        } \
    } while (0)

#define CHECK_STR_EQ(actual, expected) \
    do { \
        const char *mt_actual = (actual); \
        const char *mt_expected = (expected); \
        mt_checks++; \
        if (strcmp(mt_actual, mt_expected) != 0) { \
            mt_failures++; \
            printf("FAIL %s:%d: %s is \"%s\", expected \"%s\"\n", __FILE__, __LINE__, #actual, mt_actual, mt_expected); \
        } \
    } while (0)

#define RUN_TEST(test) \
    do { \
        int mt_before = mt_failures; \
        test(); \
        printf("%s %s\n", mt_failures == mt_before ? "ok  " : "FAIL", #test); \
    } while (0)

static int mt_summary(void) {
    printf("%d checks, %d failures\n", mt_checks, mt_failures);
    return mt_failures == 0 ? 0 : 1;
}

#endif
```
How the macros work (this is the part that is new):
- A **macro** is text the preprocessor pastes in before compiling. A trailing `\` continues the macro on the next line.
- `do { ... } while (0)` makes a multi-statement macro behave like one statement, so `if (x) CHECK(y); else ...` still compiles. The loop runs once.
- `#condition` turns the macro *argument* into a string, so the failure message shows the source text of the check, such as `!str_to_int("", &value)`. `__FILE__` and `__LINE__` are the current file name and line. Because they are expanded where you *use* the macro, they point to the failing check, not to the harness.
- `CHECK_INT_EQ` copies `actual` into a variable first. A macro argument that is written once in the source but pasted twice would run twice (`str_trim(padded)` would trim twice), so every macro evaluates each argument **once**.
- `RUN_TEST` remembers the failure count before the test and compares it afterwards, so a test line says `ok` or `FAIL`. The status returned by `mt_summary` becomes the exit code of `main`: `0` means every check passed, which is what `ctest` and any build server look at.
- The harness does **not** stop at the first failure: all failing checks of a run are listed, which is usually more useful than an abort.

### Step 4. The tests
Create `test_strutil.c`. Notes on style: each test function checks one function; test names say what they cover; the data is local to the test so tests cannot affect each other; edge cases come after the normal case.

**Predict before you run:** how many `CHECK`-family lines are there in total? The summary line will print that number. Count them by test (4, 7 and 9).

**File: `test_strutil.c`**
```c
#include "minitest.h"
#include "strutil.h"

static void test_starts_with(void) {
    CHECK(str_starts_with("hello", "he"));
    CHECK(str_starts_with("hello", ""));
    CHECK(!str_starts_with("he", "hello"));
    CHECK(!str_starts_with("", "a"));
}

static void test_trim(void) {
    char padded[] = "  hi  ";
    char plain[] = "none";
    char blank[] = "   ";
    char empty[] = "";

    CHECK_INT_EQ(str_trim(padded), 2);
    CHECK_STR_EQ(padded, "hi");
    CHECK_INT_EQ(str_trim(plain), 4);
    CHECK_STR_EQ(plain, "none");
    CHECK_INT_EQ(str_trim(blank), 0);
    CHECK_STR_EQ(blank, "");
    CHECK_INT_EQ(str_trim(empty), 0);
}

static void test_to_int(void) {
    int value = 0;
    CHECK(str_to_int("42", &value));
    CHECK_INT_EQ(value, 42);
    CHECK(str_to_int("-17", &value));
    CHECK_INT_EQ(value, -17);
    CHECK(!str_to_int("", &value));
    CHECK(!str_to_int("12x", &value));
    CHECK(!str_to_int(" 12", &value));
    CHECK(!str_to_int("3000000000", &value));
    CHECK(!str_to_int("99999999999999999999", &value));
}

int main(void) {
    RUN_TEST(test_starts_with);
    RUN_TEST(test_trim);
    RUN_TEST(test_to_int);
    return mt_summary();
}
```
`padded`, `plain`, `blank` and `empty` are `char` arrays, not string literals, because `str_trim` writes into them (modifying a literal is undefined behavior, lesson 05).

### Step 5. A CMake file so that `ctest` can run it
Create `CMakeLists.txt`. `enable_testing()` switches on CTest, `add_executable` builds the test program from the test file plus the module under test, and `add_test` registers it: CTest runs the program and treats exit status 0 as a pass. The `if(MSVC)` block gives Microsoft's compiler its own warning flags.

**File: `CMakeLists.txt`**
```cmake
cmake_minimum_required(VERSION 3.21)
project(strutil_tests LANGUAGES C)

set(CMAKE_C_STANDARD 17)
set(CMAKE_C_STANDARD_REQUIRED ON)
set(CMAKE_C_EXTENSIONS OFF)

enable_testing()

add_executable(test_strutil test_strutil.c strutil.c)
if(MSVC)
  target_compile_options(test_strutil PRIVATE /W4 /utf-8)
  target_compile_definitions(test_strutil PRIVATE _CRT_SECURE_NO_WARNINGS)
else()
  target_compile_options(test_strutil PRIVATE -Wall -Wextra -Wpedantic)
endif()

add_test(NAME strutil COMMAND test_strutil)
```
Line by line: `cmake_minimum_required` pins the CMake version; `project(... LANGUAGES C)` names the project and says it is C only; the three `set` lines request C17 without compiler extensions; the rest is explained above.

## Run it
In `lesson07`. **Directly with the compiler**, gcc or clang:

**File: terminal**
```bash
gcc -std=c17 -Wall -Wextra -Wpedantic -o test_strutil test_strutil.c strutil.c
```
Microsoft compiler:

**File: terminal**
```powershell
cl /nologo /std:c17 /W4 /D_CRT_SECURE_NO_WARNINGS /Fe:test_strutil.exe test_strutil.c strutil.c
```
Run: macOS/Linux `./test_strutil`, Windows PowerShell `.\test_strutil`. Expected output (typical):
```text
ok   test_starts_with
ok   test_trim
ok   test_to_int
20 checks, 0 failures
```
**With CMake and CTest.** Run these in `lesson07`; the first command **configures** (writes the build files into a new folder `build`), the second **builds**, the third **runs the tests**.

**File: terminal (macOS, Linux)**
```bash
cmake -S . -B build
cmake --build build
ctest --test-dir build --output-on-failure
```
**File: terminal (Windows route A, PowerShell with the MSYS2 tools)**
```powershell
cmake -S . -B build -G "MinGW Makefiles"
cmake --build build
ctest --test-dir build --output-on-failure
```
**File: terminal (Windows route B, Developer PowerShell for VS 2022; the Visual Studio generator needs the configuration name on the last two commands)**
```powershell
cmake -S . -B build
cmake --build build --config Debug
ctest --test-dir build -C Debug --output-on-failure
```
Typical last lines of the third command (times differ):
```text
1/1 Test #1: strutil ...   Passed    0.01 sec

100% tests passed, 0 tests failed out of 1
```
**Under the sanitizers** (Linux, WSL, macOS; lesson 06; on macOS write `clang` instead of `gcc`):

**File: terminal**
```bash
gcc -std=c17 -g -O1 -fsanitize=address,undefined -fno-omit-frame-pointer -o test_strutil_san test_strutil.c strutil.c
./test_strutil_san
```
The output is the same four lines when the module has no memory bug; an overflow in `str_trim` would now stop with an ASan report that names the line.

## How it works
`main` runs three tests; each test calls `CHECK` macros that count and, on a mismatch, print one `FAIL` line with the file, the line and the text of the check. `mt_summary` prints the totals and returns the exit code. `ctest` knows nothing about your macros: it only reads the exit code, which is why the harness returns non-zero on failure.

**See a failure.** Edit `test_strutil.c` and change `CHECK_INT_EQ(str_trim(padded), 2);` to `CHECK_INT_EQ(str_trim(padded), 3);`, rebuild and run. Expected output shape (the line number is the line of that check in your file; the file name is shown as you gave it to the compiler):
```text
ok   test_starts_with
FAIL test_strutil.c:<line>: str_trim(padded) is 2, expected 3
FAIL test_trim
ok   test_to_int
20 checks, 1 failures
```
Read it top to bottom as the program ran: the `FAIL ...:<line>` text is printed *inside* `test_trim`, before `RUN_TEST` prints that test's own `FAIL test_trim` line. The exit status is 1, so `ctest` would report the test as failed. Change the 3 back to 2.

**Misconception to drop:** "a passing test proves the code is right". It proves the code is right *for those inputs*. The value of the suite is the edge cases you thought of, which is why the tests above spend most lines on `""`, `"   "`, `" 12"` and an out-of-range number.

> **Why this, not that**
>
> | Approach | Good | Bad |
> |---|---|---|
> | `assert()` from `<assert.h>` | no code to write | stops at the first failure, no summary, and **vanishes** when the build defines `NDEBUG` (the usual release flag), so release builds test nothing |
> | A tiny harness (this lesson) | you see everything; all failures listed; exit code for CI | no fixtures, no mocks, no test discovery; one test file per program |
> | A real framework (for example cmocka or Unity) | fixtures, mocks, richer output | a dependency to build and learn; worth it when the suite grows past a few files |
> | Printing and reading | zero setup | does not scale, does not fail the build |
>
> Start with the harness. Move to a framework when you catch yourself writing set-up and tear-down helpers or needing to replace a function with a fake.

## Try it
**Set up the exercise.** Create the folder `try07` next to `lesson07`, and in it the two files `exercise.c` (the starter below) and `minitest.h` (exactly the file of Step 3). The same files are in the repository under `source/c/201-hero-to-super-hero/phase-2-safety-and-tools/07-unit-testing-with-a-tiny-harness/exercise/starter/`. Windows PowerShell: `New-Item -ItemType Directory -Force -Path "$HOME/code101/c201/try07" | Out-Null; Set-Location "$HOME/code101/c201/try07"`. macOS/Linux: `mkdir -p "$HOME/code101/c201/try07"; cd "$HOME/code101/c201/try07"`. Open only `try07` in your editor.

**Rung 1, guided.** The starter has `is_leap_year` and a test with two checks. Add checks for 1900 (not a leap year) and 2000 (a leap year). Build and run: one of them will fail. Decide whether the test or the function is wrong (the rule is in the comment), and fix it. Expected final output: `ok   test_leap_year` and `4 checks, 0 failures`.

**File: `exercise.c` (starter)**
```c
#include <stdbool.h>

#include "minitest.h"

/* Gregorian rule: divisible by 4, except centuries, except every fourth century. */
static bool is_leap_year(int year) {
    return year % 4 == 0 && year % 100 != 0;
}

static void test_leap_year(void) {
    CHECK(is_leap_year(2024));
    CHECK(!is_leap_year(2023));
    /* TODO 1: add checks for 1900 (not a leap year) and 2000 (a leap year). */
}

int main(void) {
    RUN_TEST(test_leap_year);
    return mt_summary();
}
```
Build in `try07`: `gcc -std=c17 -Wall -Wextra -Wpedantic -o exercise exercise.c` (Microsoft: `cl /nologo /std:c17 /W4 /D_CRT_SECURE_NO_WARNINGS /Fe:exercise.exe exercise.c`); run `./exercise` (Windows PowerShell: `.\exercise`). Before you edit, it prints `ok   test_leap_year` and `2 checks, 0 failures`: a green suite that is missing the test that matters.

**Rung 2, change.** Add a `test_trim_keeps_inner_spaces` test to `test_strutil.c`: `"  a b  "` must become `"a b"` and return 3. Then add a check that `str_to_int("+5", &value)` succeeds with 5 (decide: should it? write the check you believe in, and change `str_to_int` if the test fails).

**Rung 3, stretch (no single answer).** `CHECK_STR_EQ` crashes if either argument is `NULL`, because `strcmp(NULL, ...)` is undefined. Decide what the harness should do (print `(null)` and count a failure, or document that arguments must not be `NULL`), and which choice makes a test suite more useful when code returns `NULL` by mistake.

<details><summary>Solution (rung 1)</summary>

The function was wrong: it missed the "every fourth century" exception. The fixed file (`exercise/solution/exercise.c`):

```c
#include <stdbool.h>

#include "minitest.h"

/* Gregorian rule: divisible by 4, except centuries, except every fourth century. */
static bool is_leap_year(int year) {
    return (year % 4 == 0 && year % 100 != 0) || year % 400 == 0;
}

static void test_leap_year(void) {
    CHECK(is_leap_year(2024));
    CHECK(!is_leap_year(2023));
    CHECK(!is_leap_year(1900));
    CHECK(is_leap_year(2000));
}

int main(void) {
    RUN_TEST(test_leap_year);
    return mt_summary();
}
```
With only the two new checks added to the original function, the output is a `FAIL` line for `is_leap_year(2000)`, then `FAIL test_leap_year` and `4 checks, 1 failures`. With the fixed function the expected output is:
```text
ok   test_leap_year
4 checks, 0 failures
```

</details>

## Check yourself
1. Why is the body of each macro wrapped in `do { ... } while (0)`? <details><summary>Answer</summary>So the multi-statement macro behaves as one statement and works after an `if` without braces.</details>
2. Why does `CHECK_INT_EQ` copy its arguments into variables? <details><summary>Answer</summary>A macro argument written once may be pasted several times; copying evaluates `actual` and `expected` exactly once.</details>
3. Predict the exit status of the test program when one check fails. <details><summary>Answer</summary>1 (from `mt_summary`), which `ctest` treats as a failure.</details>
4. Find the bug: `char *s = "  hi  "; str_trim(s);` in a test. <details><summary>Answer</summary>`str_trim` writes into a string literal, which is undefined behavior; use `char s[] = "  hi  ";`.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| Typical message: `undefined reference to 'str_trim'` | `strutil.c` is missing from the build command | `... test_strutil.c strutil.c` |
| Typical message: `fatal error: minitest.h: No such file or directory` | The header is not next to the test file | Put all five files in one folder |
| Typical gcc warning: `'mt_summary' defined but not used` | A test file includes the harness but never calls `mt_summary` | End `main` with `return mt_summary();` |
| `ctest` says `No tests were found!!!` | `enable_testing()` or `add_test` is missing, or `ctest` was run in the wrong folder | Check the `CMakeLists.txt`; run `ctest --test-dir build` |
| Typical message on Windows with the Visual Studio generator: `Test not available without configuration.` | `ctest` needs the configuration name | `ctest --test-dir build -C Debug` |
| Typical gcc message: `macro "CHECK" passed 2 arguments, but takes just 1` | A comma outside parentheses inside the check (for example in a `{1, 2}` initialiser) | Wrap the whole condition in an extra pair of parentheses, or move the value into a variable first |

## Best practice
Test the contract, not the code: public functions, edge cases and error returns, one behaviour per test, no shared state, and a non-zero exit code on failure. Source: CMake documentation for CTest and `add_test` https://cmake.org/cmake/help/latest/command/add_test.html and cppreference `assert` (and `NDEBUG`) https://en.cppreference.com/w/c/error/assert

## Going further
- The capstone's exercises are single-file programs in the same spirit; the client itself lists missing unit tests as a limit in its [README](../../../../capstones/desktop-c/README.md), so adding tests for its `util` module with this harness is a real extension.
- Next lesson: static analysis finds bugs without running anything, which complements tests.

## Summary
- You wrote a test harness from macros and explained `do { } while (0)`, `#x`, `__FILE__`/`__LINE__` and once-only evaluation.
- You tested a module through its public functions, including empty, blank, trailing-junk and out-of-range inputs.
- You read a failure line and used the exit code with CTest and with sanitizers.
- You compared the harness with `assert` and with a framework.

## Next lesson
08. Static analysis and warnings: compiler warnings, clang-tidy and cppcheck find bugs in code that never ran.

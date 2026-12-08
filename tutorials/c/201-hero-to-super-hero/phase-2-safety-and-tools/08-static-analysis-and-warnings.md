---
track: c
level: 201
phase: 2
phase_name: safety-and-tools
lesson: "08"
title: "Static analysis and warnings"
time: "55-75 min"
prerequisites: ["c-201-05", "c-201-06", "c-201-07"]
versions: { c_standard: "C17", gcc: "11 or newer (-fanalyzer needs 10+)", clang-tidy: "any recent LLVM", cppcheck: "any recent 2.x" }
verified: 2026-12-06 on Windows 11, gcc 16.2.0, CMake 4.3.1
source: source/c/201-hero-to-super-hero/phase-2-safety-and-tools/08-static-analysis-and-warnings/
assets: []
---

# 08. Static analysis and warnings


## What you will be able to do
By the end of this lesson you will be able to:
- turn on the compiler warnings that find real bugs and read them;
- run a static analyser (`clang-tidy`, `cppcheck`, `gcc -fanalyzer` or MSVC `/analyze`) and tell a true finding from noise;
- fix a warning by changing the code, not by hiding it, and suppress a finding only with a written reason;
- decide which checks belong in your build and in your continuous-integration job.

## Recap
1. Which tool finds a heap overflow only on a path that runs? <details><summary>Answer</summary>AddressSanitizer (or Valgrind): dynamic tools check what executes.</details>
2. Why does a passing test not prove the code is right? <details><summary>Answer</summary>It proves the code works for the inputs the test chose.</details>
3. What is wrong with `memset(p, 0, sizeof(p))` when `p` is a `char *` parameter? <details><summary>Answer</summary>`sizeof(p)` is the size of the pointer (usually 8), not of the buffer it points to.</details>

## Why it matters
Sanitizers and tests only see the code paths you run. A **static analyser** reads the source without running it and reasons about *all* paths: "if `malloc` fails here, this line dereferences `NULL`". It finds the rare path that no test reached, and it does so before the code is merged. It also produces false alarms, so the skill is judgement: read, decide, fix or explain. The compiler itself is the first and cheapest analyser, which is why every build in this course uses `-Wall -Wextra`; the capstone [desktop client](../../../../capstones/desktop-c/tutorials/phase-5-ship/05-hardening-and-packaging.md) adds more flags for hardening.

## What you will build
`lint_me.c`, a small program that **compiles, runs and prints something** but is full of latent bugs, and a `.clang-tidy` configuration. You will collect the findings of up to four tools, sort them into "real bug" and "noise", and then fix a smaller file under `-Werror`.

```mermaid
flowchart LR
    SRC["lint_me.c"] --> W["compiler warnings<br/>-Wall -Wextra"]
    SRC --> A["gcc -fanalyzer<br/>paths through the code"]
    SRC --> T["clang-tidy<br/>checks from .clang-tidy"]
    SRC --> C["cppcheck<br/>style and resource checks"]
    SRC --> M["MSVC /analyze<br/>on Windows"]
    W --> J["you: real bug, noise, or style choice?"]
    A --> J
    T --> J
    C --> J
    M --> J
```

## Before you start
- Knowledge: lessons 05 to 07 done.
- Tools. The compiler is all you *need*; each analyser below is optional, install the ones that suit your system. Versions are not pinned for the analysers: every finding text in this lesson is labelled "typical" because wording changes between releases.
  - **C compiler** (required): from [C 101 lesson 01, Step 2](../../101-zero-to-hero/phase-1-foundations/01-hello-c.md#step-2-install-a-c-compiler-and-cmake): gcc 11 or newer, clang, or Microsoft `cl` (Visual Studio 2019 16.8 or newer). Check: `gcc --version` (macOS `clang --version`; route B in Developer PowerShell for VS 2022 `cl`).
  - **`gcc -fanalyzer`** (Step 4): built into gcc 10 or newer, nothing to install; check that `gcc --version` says 11 or newer. Apple's clang has no such flag; on macOS run `brew install gcc` and use the command `gcc-<N>` it installs (`ls "$(brew --prefix)/bin" | grep '^gcc-'` shows `<N>`), or skip Step 4.
  - **clang-tidy** (Step 5): Windows `winget install --id LLVM.LLVM -e`; macOS `brew install llvm`, then the command is `"$(brew --prefix llvm)/bin/clang-tidy"` (Homebrew does not put it on the PATH); Debian/Ubuntu `sudo apt install clang-tidy`; Fedora `sudo dnf install clang-tools-extra`. Open a **new** terminal, then check: `clang-tidy --version` prints several lines, one containing `LLVM version`. Windows: if PowerShell says `clang-tidy` is not recognized, the installer did not add LLVM to your PATH; run the two lines below once, open a new PowerShell and check again. Download page: https://releases.llvm.org/
    ```powershell
    $userPath = [Environment]::GetEnvironmentVariable("Path", "User")
    [Environment]::SetEnvironmentVariable("Path", "$userPath;C:\Program Files\LLVM\bin", "User")
    ```
  - **cppcheck** (Step 6): version 2.x. Windows `winget install --id Cppcheck.Cppcheck -e`; macOS `brew install cppcheck`; Debian/Ubuntu `sudo apt install cppcheck`; Fedora `sudo dnf install cppcheck`. Open a **new** terminal, then check: `cppcheck --version` prints `Cppcheck 2.` and a number. Windows: if it is not recognized, call it by its usual full path, `& "C:\Program Files\Cppcheck\cppcheck.exe" --version`, and use that path in Step 6. Download page: https://cppcheck.sourceforge.io/
  - **MSVC `/analyze`** (Step 7): part of `cl`, nothing to install.
- Time: 55 to 75 minutes for a first read, typing and the exercise (installing tools adds time).
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/c/201-hero-to-super-hero/phase-2-safety-and-tools/08-static-analysis-and-warnings/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- Working folder: `lesson08` under `$HOME/code101/c201`. Recovery: PowerShell `Set-Location "$HOME/code101/c201/lesson08"`; macOS/Linux `cd "$HOME/code101/c201/lesson08"`.

## Steps

### Step 1. Create the working folder
**File: terminal (Windows PowerShell)**
```powershell
New-Item -ItemType Directory -Force -Path "$HOME/code101/c201/lesson08" | Out-Null
Set-Location "$HOME/code101/c201/lesson08"
```

**File: terminal (macOS/Linux)**
```bash
mkdir -p "$HOME/code101/c201/lesson08"
cd "$HOME/code101/c201/lesson08"
```
Expected result: no output.

### Step 2. The program with latent bugs
Create `lint_me.c`. Do **not** fix anything yet. Read it first and write down every line you think is a problem; there are at least seven. Each function contains at least one defect; only two of them (the fall-through and the wipe) change what the program prints today.

**File: `lint_me.c`**
```c
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

enum Level { LOW, MEDIUM, HIGH };

static int add_all(const int *values, int count) {
    int total = 0;
    for (size_t i = 0; i < count; i++) {
        total += values[i];
    }
    return total;
}

static const char *level_name(enum Level level) {
    const char *name = "unknown";
    switch (level) {
    case LOW:
        name = "low";
    case MEDIUM:
        name = "medium";
        break;
    case HIGH:
        name = "high";
        break;
    }
    return name;
}

static void greet(const char *who) {
    char buffer[8];
    strcpy(buffer, who);
    printf("hello, %s\n", buffer);
}

static int *make_numbers(size_t count) {
    int *numbers = malloc(count * sizeof *numbers);
    for (size_t i = 0; i < count; i++) {
        numbers[i] = (int)i;
    }
    return numbers;
}

static int read_first_number(const char *path) {
    FILE *file = fopen(path, "r");
    if (file == NULL) {
        return -1;
    }
    int value = 0;
    fscanf(file, "%d", &value);
    if (value < 0) {
        return -1;
    }
    fclose(file);
    return value;
}

static void wipe(char *buffer) {
    memset(buffer, 0, sizeof(buffer));
}

int main(void) {
    int unused_counter = 0;
    int values[] = {1, 2, 3, 4};
    printf("sum: %d\n", add_all(values, 4));
    printf("LOW is called: %s\n", level_name(LOW));
    greet("Ada");

    int *numbers = make_numbers(3);
    printf("numbers[2] = %d\n", numbers[2]);
    free(numbers);

    printf("first number: %d\n", read_first_number("no_such_file.txt"));

    char secret[] = "correct-horse-battery";
    wipe(secret);
    printf("byte 9 after wipe: %c\n", secret[9]);
    return 0;
}
```
The defects, for you to check against your own list (do not skip your list; finding them yourself is the exercise):

| Function | Defect |
|---|---|
| `add_all` | compares a `size_t` with an `int` (a negative `count` would become a huge number) |
| `level_name` | `case LOW` has no `break`: it **falls through** and `LOW` gets the name `"medium"` |
| `greet` | `strcpy` into an 8-byte buffer with no length check |
| `make_numbers` | the `malloc` result is never checked, and `count * sizeof` is not checked for overflow |
| `read_first_number` | the `fscanf` result is ignored, and the `value < 0` path returns without `fclose` (a leak of the file handle) |
| `wipe` | `sizeof(buffer)` is the size of the *pointer*, so it clears only 8 bytes of a 22-byte array |
| `main` | `unused_counter` is never used |

### Step 3. Build it, run it, then listen to the compiler
**File: terminal (gcc or clang, Linux, macOS, Windows with MSYS2)**
```bash
gcc -std=c17 -Wall -Wextra -o lint_me lint_me.c
```
**File: terminal (Microsoft compiler)**
```powershell
cl /nologo /std:c17 /W4 /D_CRT_SECURE_NO_WARNINGS /Fe:lint_me.exe lint_me.c
```
The build succeeds *and prints warnings*. Typical gcc lines (exact wording, line numbers and the set of warnings differ by version):
```text
lint_me.c:<line>:<col>: warning: comparison of integer expressions of different signedness: 'size_t' and 'int' [-Wsign-compare]
lint_me.c:<line>:<col>: warning: this statement may fall through [-Wimplicit-fallthrough=]
lint_me.c:<line>:<col>: warning: argument to 'sizeof' in 'memset' call is the same expression as the destination; did you mean to dereference it? [-Wsizeof-pointer-memaccess]
lint_me.c:<line>:<col>: warning: unused variable 'unused_counter' [-Wunused-variable]
```
Run it: macOS/Linux `./lint_me`, Windows PowerShell `.\lint_me`.

**Predict before you run:** which line of the output shows a wrong answer, and which function causes it?

Expected output (typical):
```text
sum: 10
LOW is called: medium
hello, Ada
numbers[2] = 2
first number: -1
byte 9 after wipe: o
```
`LOW is called: medium` is the fall-through bug made visible; `byte 9 after wipe: o` shows that the wipe left part of the "secret" intact (only the first 8 bytes are cleared on a 64-bit system; byte 9 is `o`). The other defects are silent today and will bite on a different input.

What the warnings mean and the fix for each:

| Warning | What it means | Fix |
|---|---|---|
| `-Wsign-compare` | A signed and an unsigned number are compared; the signed one is converted to unsigned | Use one type: `size_t count` |
| `-Wimplicit-fallthrough` | A `case` runs on into the next one | Add `break;`; if the fall-through is wanted, comment it (`/* fall through */`) so the warning stays quiet |
| `-Wsizeof-pointer-memaccess` | `sizeof` of a pointer where a buffer size was meant | Pass the size as a parameter (`wipe(char *buffer, size_t size)`) |
| `-Wunused-variable` | A variable is never read | Delete it |

### Step 4. The compiler's own path analyser (gcc 10 and newer)
`-fanalyzer` is GCC's static analyser for C: it follows paths through a function and reports memory and file handling bugs. It does not write a program; compile to an object file (`-c`), in `lesson08`:

**File: terminal (gcc, Linux, MSYS2; macOS with Homebrew: `gcc-<N>` instead of `gcc`)**
```bash
gcc -std=c17 -Wall -Wextra -fanalyzer -c lint_me.c
```
Typical findings (names follow the pattern `-Wanalyzer-...`; wording and which ones fire depend on the version):
```text
warning: dereference of possibly-NULL 'numbers' [CWE-690] [-Wanalyzer-possible-null-dereference]
warning: leak of FILE 'file' [CWE-775] [-Wanalyzer-file-leak]
```
These two are the `make_numbers` and `read_first_number` defects. The analyser shows the path it followed ("when 'malloc' fails", "when 'value < 0' is true"). Do not rely on `-fanalyzer` alone: it is slower, its C support is the more mature one, and it misses cases.

### Step 5. clang-tidy
`clang-tidy` is the LLVM static analyser and linter; install it as described in **Before you start**. Create the configuration file `.clang-tidy` in `lesson08`: a file whose name starts with a dot is hidden by default on macOS and Linux (`ls -a` shows it) and on Windows you must type the whole name when you save it, with no `.txt` added (in VS Code use **File > New Text File**, then **Save As** and type `.clang-tidy`).

`Checks` is a list: `-*` first removes everything, then each entry adds a group. `clang-analyzer-*` is the path analyser (memory, files, null pointers). `bugprone-*` are checks for likely bugs. `cert-err33-c` warns when you ignore the return value of a standard function such as `fscanf`. `readability-braces-around-statements` wants braces on every `if`. The last line **removes** one noisy check (`bugprone-easily-swappable-parameters` complains about any function with two adjacent `int` parameters). `WarningsAsErrors: ''` means findings do not fail the run yet.

**File: `.clang-tidy`**
```yaml
Checks: >
  -*,
  clang-analyzer-*,
  bugprone-*,
  cert-err33-c,
  readability-braces-around-statements,
  -bugprone-easily-swappable-parameters
WarningsAsErrors: ''
```
Run it in `lesson08` (macOS Homebrew: use `"$(brew --prefix llvm)/bin/clang-tidy"` instead of `clang-tidy`). Everything after `--` is passed to the compiler, so clang-tidy parses the file as C17:

**File: terminal**
```bash
clang-tidy lint_me.c -- -std=c17
```
Typical findings (names are the check names in square brackets; the text varies by version):
```text
lint_me.c:..: warning: Call to function 'strcpy' is insecure as it does not provide bounding of the memory buffer ... [clang-analyzer-security.insecureAPI.strcpy]
lint_me.c:..: warning: Array access (from variable 'numbers') results in a null pointer dereference [clang-analyzer-core.NullDereference]
lint_me.c:..: warning: the value returned by this function should not be disregarded; neglecting it may lead to errors [cert-err33-c]
lint_me.c:..: warning: Opened stream never closed. Potential resource leak [clang-analyzer-unix.Stream]
lint_me.c:..: warning: suspicious usage of 'sizeof(A*)'; pointer to aggregate [bugprone-sizeof-expression]
```
Each one maps to a row of the Step 2 table. When the same defect is reported by several tools, that is confidence, not noise.

### Step 6. cppcheck
`cppcheck` is a separate analyser that needs no compiler flags; install it as described in **Before you start**. `--enable` selects extra groups of checks, `--std=c11` selects the language level, and `--error-exitcode=1` makes the exit status 1 when anything is reported, so a script can fail. Run it in `lesson08`:

**File: terminal**
```bash
cppcheck --enable=warning,style,portability --std=c11 --error-exitcode=1 lint_me.c
```
Typical findings:
```text
lint_me.c:..:..: error: Resource leak: file [resourceLeak]
lint_me.c:..:..: style: Unused variable: unused_counter [unusedVariable]
```
Cppcheck is quiet by design: it reports little, and what it reports is usually real. It misses things clang-tidy catches, and the other way round.

### Step 7. Microsoft's analyser
On Windows with the Microsoft compiler, `/analyze` runs the built-in code analysis in the same command that compiles (it is slower than a normal build):

**File: terminal (Developer PowerShell for VS)**
```powershell
cl /nologo /std:c17 /W4 /analyze /D_CRT_SECURE_NO_WARNINGS /Fe:lint_me.exe lint_me.c
```
Typical findings have codes starting with `C6` (for example C6387 for a pointer that "could be '0'", or C6001 for use of an uninitialised value). Look the code up in Microsoft's documentation for the cause.

> **Why this, not that**
>
> | Tool | Finds | Cost | Weakness |
> |---|---|---|---|
> | Compiler warnings (`-Wall -Wextra`) | simple mistakes: types, unused, fall-through, format strings | free, runs on every build | shallow |
> | `gcc -fanalyzer` | memory and file bugs across paths | slower compile | C only, some false positives and misses |
> | `clang-tidy` | a large set of checks, project configuration | needs LLVM and the right compile flags | noisy until configured |
> | `cppcheck` | resource leaks, undefined behavior in simple code | separate install | smaller scope than clang-tidy |
> | MSVC `/analyze` | Microsoft-style code analysis | slower build | Windows only |
> | Sanitizers and tests (lessons 06, 07) | what actually runs | need tests | blind to code that does not run |
>
> Use several: each misses something another finds. Treat the compiler warnings as errors in your CI job (`-Werror`) but **not** in the build users compile: a newer compiler adds warnings and would break an old, working release. Silence a finding only for a reason you write next to it (`// NOLINT(bugprone-sizeof-expression) reason: ...` for clang-tidy, `// cppcheck-suppress resourceLeak` with `--inline-suppr` for cppcheck), never to make the output green.

## Run it
Steps 3 to 7 are the runs. If you installed only the compiler, you still did the most useful one. For a CMake project (lesson 11, the capstone) two CMake variables help: `-DCMAKE_C_CLANG_TIDY=clang-tidy` on the configure command line makes CMake run clang-tidy on every file it compiles, and `-DCMAKE_EXPORT_COMPILE_COMMANDS=ON` writes `compile_commands.json`, a file that lists the exact compiler flags of every source file, which clang-tidy and cppcheck can read instead of your `-- -std=c17` arguments (Makefile and Ninja generators only).

## How it works
Static analysis works on a model of the program: the compiler's tree for the warnings, and for the path analysers a graph of "if this branch is taken, then this value is possibly `NULL`". A finding is a path through that graph where something bad can happen. Because the analyser cannot know your inputs, it must guess: it reports paths that cannot really happen (a false positive) and, to stay fast, ignores paths it cannot follow (a false negative).

**Misconception to drop:** "zero warnings means no bugs", and its twin "warnings are noise". A clean run means *these checks found nothing*; the unused variable is harmless, but the fall-through in `level_name` was a real wrong answer that the output made visible and that `-Wextra` had announced.

## Try it
**Set up the exercise.** Create the folder `try08` next to `lesson08`, and in it the file `exercise.c` with the starter code below (the same file is in the repository at `source/c/201-hero-to-super-hero/phase-2-safety-and-tools/08-static-analysis-and-warnings/exercise/starter/exercise.c`). Windows PowerShell: `New-Item -ItemType Directory -Force -Path "$HOME/code101/c201/try08" | Out-Null; Set-Location "$HOME/code101/c201/try08"`. macOS/Linux: `mkdir -p "$HOME/code101/c201/try08"; cd "$HOME/code101/c201/try08"`. Open only `try08` in your editor.

**Rung 1, guided.** The starter compiles and prints `values above 2: 3`, but with warnings. Build it in `try08` with `gcc -std=c17 -Wall -Wextra -Wpedantic -Werror -o exercise exercise.c`: the build now **fails**. Fix every reported problem by changing the code (not by deleting the flags): choose one type for the count, and remove the parameter nobody uses. The call in `main` must change too. Run `./exercise` (Windows PowerShell `.\exercise`). Expected output once it builds: `values above 2: 3`.

**File: `exercise.c` (starter)**
```c
#include <stdio.h>
#include <stdlib.h>

static int count_above(const int *values, int count, int limit, int unused_hint) {
    int found = 0;
    for (size_t i = 0; i < count; i++) {
        if (values[i] > limit) {
            found++;
        }
    }
    return found;
}

int main(void) {
    const int values[] = {1, 2, 3, 4, 5};
    printf("values above 2: %d\n", count_above(values, 5, 2, 0));
    return EXIT_SUCCESS;
}
```
MSVC (Developer PowerShell for VS 2022): `cl /nologo /std:c17 /W4 /WX /Fe:exercise.exe exercise.c` (`/WX` treats warnings as errors).

**Rung 2, change.** Fix `lint_me.c` itself: apply the fixes of the Step 3 table plus a `NULL` check in `make_numbers` and an `fclose` on the `value < 0` path. Build with `-Wall -Wextra -Wpedantic` (MSVC: `/W4`) and check that the warning list is empty and that `LOW is called: low` is printed. Then run `clang-tidy` or `cppcheck` again and note what is left.

**Rung 3, stretch (no single answer).** Write a policy for a team of five: which analysers run on every pull request, which on a nightly schedule, who may suppress a finding and where the reason must be written down. Say what you would do about a finding that is a false positive in a file you do not own.

<details><summary>Solution (rung 1)</summary>

The two warnings were a comparison between `size_t` and `int` and an unused parameter. Making the count a `size_t` removes the first; removing the parameter removes the second. The fixed file (`exercise/solution/exercise.c`):

```c
#include <stdio.h>
#include <stdlib.h>

static size_t count_above(const int *values, size_t count, int limit) {
    size_t found = 0;
    for (size_t i = 0; i < count; i++) {
        if (values[i] > limit) {
            found++;
        }
    }
    return found;
}

int main(void) {
    const int values[] = {1, 2, 3, 4, 5};
    size_t count = sizeof values / sizeof values[0];
    printf("values above 2: %zu\n", count_above(values, count, 2));
    return EXIT_SUCCESS;
}
```
Expected output (typical):
```text
values above 2: 3
```
The result type is now `size_t` too (a count is never negative), so the format changes from `%d` to `%zu`. Computing `count` with `sizeof values / sizeof values[0]` means the number 5 is written once and the compiler keeps it right.

</details>

## Check yourself
1. Why does the compiler warn about `case LOW:` in `level_name`, and what is the correct fix when the fall-through is intended? <details><summary>Answer</summary>A missing `break` is a common bug, so `-Wimplicit-fallthrough` flags it; if it is intended, mark it with a comment such as `/* fall through */` (or the attribute your compiler supports).</details>
2. Predict: what does `byte 9 after wipe` show, and what does it say about `wipe`? <details><summary>Answer</summary>It prints `o`: only `sizeof(char *)` bytes (8 on 64-bit systems) were cleared, so the rest of the "secret" is still there.</details>
3. A tool reports a possible `NULL` dereference after `malloc`, but your computer has plenty of memory. Is it a false positive? <details><summary>Answer</summary>No. `malloc` is allowed to fail, and the program has no handling for it; check the result.</details>
4. Why is `-Werror` in CI but not in the release build users compile? <details><summary>Answer</summary>A newer compiler may add warnings and would stop an old, working source tree from building.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| Typical message: `clang-tidy: command not found` | clang-tidy is not installed, or its folder is not on the PATH (Homebrew and the Windows installer do not always add it) | Install it; open a new terminal; or call it by its full path |
| Typical message: `Error while trying to load a compilation database` or `unknown type name` for system headers | clang-tidy does not know your compile flags | Pass them after `--`: `clang-tidy file.c -- -std=c17`, or use `compile_commands.json` |
| Hundreds of findings from system headers | clang-tidy is checking included files too | Restrict with `--header-filter=` to your own folder, or fix the include paths |
| `-fanalyzer` is not recognised | gcc older than 10, or Apple's clang (which has no such flag) | Update gcc; on macOS use clang-tidy or `scan-build` |
| The build only warns, nothing fails | Warnings are not errors by default | Add `-Werror` (gcc, clang) or `/WX` (MSVC) in your CI build |
| The finding disappears after adding a cast `(void)x` or `NOLINT` | You hid it instead of fixing it | Fix the code, or write the reason next to the suppression |

## Best practice
Compile with `-Wall -Wextra` (or `/W4`) always, fix every warning at the cause, run at least one path-sensitive analyser in CI, and suppress a finding only with a written reason. Source: GCC warning options https://gcc.gnu.org/onlinedocs/gcc/Warning-Options.html, clang-tidy documentation https://clang.llvm.org/extra/clang-tidy/ and the Cppcheck manual https://cppcheck.sourceforge.io/manual.html

## Going further
- See which warnings and hardening flags the capstone turns on, and why `/sdl` and `/guard:cf` exist for MSVC: [desktop-c chapter 05](../../../../capstones/desktop-c/tutorials/phase-5-ship/05-hardening-and-packaging.md).
- The SEI CERT C rule that `cert-err33-c` enforces is ERR33-C, "Detect and handle standard library errors": https://wiki.sei.cmu.edu/confluence/display/c/ERR33-C.+Detect+and+handle+standard+library+errors

## Summary
- You turned on `-Wall -Wextra` and read the warnings that pointed at real bugs.
- You ran (or know how to run) `gcc -fanalyzer`, `clang-tidy`, `cppcheck` and MSVC `/analyze`, and matched their findings to the defects.
- You fixed warnings at their cause under `-Werror` instead of hiding them.
- You can say which analysers belong in a build and which in CI.

## Next lesson
09. File formats: binary and text, byte order, a version number and a reader that does not trust the file.

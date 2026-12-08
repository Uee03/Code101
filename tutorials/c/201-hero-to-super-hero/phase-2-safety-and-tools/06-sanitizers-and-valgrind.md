---
track: c
level: 201
phase: 2
phase_name: safety-and-tools
lesson: "06"
title: "Sanitizers and Valgrind"
time: "65-85 min"
prerequisites: ["c-201-05", "c-101-10"]
versions: { c_standard: "C17", gcc: "11 or newer (Linux, WSL)", clang: "any recent (Linux, macOS)", valgrind: "3.18 or newer (Linux, WSL)", msvc: "Visual Studio 2019 16.9 or newer for /fsanitize=address" }
verified: 2026-12-06 on Windows 11, gcc 16.2.0, CMake 4.3.1
source: source/c/201-hero-to-super-hero/phase-2-safety-and-tools/06-sanitizers-and-valgrind/
assets: []
---

# 06. Sanitizers and Valgrind


## What you will be able to do
By the end of this lesson you will be able to:
- build a program with AddressSanitizer (ASan) and UndefinedBehaviorSanitizer (UBSan) and run it;
- read an ASan report: the kind of error, the line that did it, and where the memory was allocated or freed;
- run a program under Valgrind and find a leak and an uninitialised read;
- choose which tool to use for which bug.

## Recap
1. Why is `if (a + b < a)` not a valid check for signed `int`? <details><summary>Answer</summary>The addition has already overflowed (undefined behavior) when the test runs.</details>
2. What does `free(NULL)` do? <details><summary>Answer</summary>Nothing; it is allowed.</details>
3. What should be true of every block returned by `malloc` when the program ends? <details><summary>Answer</summary>It has been freed exactly once.</details>

## Why it matters
Lesson 05 listed the mistakes. This lesson shows the tools that find them *while the program runs*. A **sanitizer** is code the compiler inserts into your program (flag `-fsanitize=...`); it checks every memory access or every integer operation and stops with a report when one is wrong. **Valgrind** does a similar job without recompiling, by running your program on a simulated processor. Both turn "it crashed somewhere, sometimes" into "line 31 wrote 4 bytes past the block allocated at line 28". The capstone [desktop client](../../../../capstones/desktop-c/tutorials/phase-5-ship/05-hardening-and-packaging.md) has a CMake preset `asan` for exactly this and ends every run with a leak report.

## What you will build
One program, `bugs.c`, with eight small cases selected by a command-line argument: one that is correct and seven that each contain a classic bug. You will run each of them plain, then under the sanitizers, then (leak and uninitialised read) under Valgrind. Nothing here is to be copied into real code: it is a bug zoo.

```mermaid
flowchart LR
    SRC["bugs.c"] -->|"gcc -g -O0"| PLAIN["bugs_plain"]
    SRC -->|"gcc -g -O1 -fsanitize=address,undefined"| SAN["bugs_san: checks every access"]
    PLAIN -->|"valgrind --leak-check=full"| VG["Valgrind: simulated CPU, checks memory"]
    SAN -->|"report on stderr"| R1["ASan / UBSan message"]
    VG -->|"report on stderr"| R2["Memcheck message"]
```

## Before you start
- Knowledge: lesson 05 done (undefined behavior); C 101 lesson 10 (memory).
- Tools: the C compiler comes from [C 101 lesson 01, Step 2](../../101-zero-to-hero/phase-1-foundations/01-hello-c.md#step-2-install-a-c-compiler-and-cmake). This lesson adds the sanitizers (they are part of the compiler, switched on with `-fsanitize=...`), GNU Make and Valgrind. **Choose one route** from the table; every route lists what to install, the check command and what it prints. The gcc of MSYS2 (C 101, Windows route A) cannot build the sanitizer programs of this lesson: on Windows use WSL 2 or MSVC.

| Route | Tools and versions | Install | Check and expected output |
|---|---|---|---|
| **Linux: Debian or Ubuntu** (also the Ubuntu inside WSL) | gcc 11 or newer with AddressSanitizer (ASan), UndefinedBehaviorSanitizer (UBSan) and LeakSanitizer; GNU Make (any version); Valgrind 3.18 or newer | `sudo apt update` then `sudo apt install build-essential valgrind` | `gcc --version` prints `gcc (...) 11` or newer; `make --version` prints `GNU Make ...`; `valgrind --version` prints `valgrind-3.18.1` or newer |
| **Linux: Fedora** | the same | `sudo dnf install gcc make valgrind libasan libubsan` | the same three commands |
| **Linux: other** | the same | the packages that provide gcc, make, Valgrind and the ASan and UBSan runtime libraries (names differ by distribution; look for `libasan` and `libubsan`) | the same three commands |
| **Windows with WSL 2 (recommended)** | Windows 10 version 2004 or newer, or Windows 11; Ubuntu inside WSL 2; then everything of the Debian/Ubuntu row inside Ubuntu | PowerShell **as administrator**: `wsl --install`; restart if it asks; open **Ubuntu** from the Start menu and choose a user name and password when it asks; then, in the Ubuntu window, run the two `apt` commands of the Debian/Ubuntu row | PowerShell: `wsl -l -v` lists `Ubuntu` with VERSION `2`; in the Ubuntu window the three checks of the Debian/Ubuntu row |
| **Windows without WSL** | MSVC AddressSanitizer only (Visual Studio 2019 16.9 or newer; Build Tools from C 101 lesson 01, route B); no UBSan, no Valgrind, no leak report | AddressSanitizer comes with the "Desktop development with C++" workload by default (Microsoft documentation). If Step 4 stops with `LNK1356: cannot find library 'clang_rt.asan_dynamic-...'`, open **Visual Studio Installer**, choose **Modify** on your installation, tick **C++ AddressSanitizer**, click **Modify** | in **Developer PowerShell for VS 2022**, `cl` prints `Microsoft (R) C/C++ Optimizing Compiler Version 19...`; Step 4 is the real check |
| **macOS** | Apple clang with ASan and UBSan; make; no Valgrind (not supported on current macOS) | `xcode-select --install` (installs the Command Line Tools: clang and make) | `clang --version` prints `Apple clang version ...`; `make --version` prints `GNU Make 3.81` (typical) |

Download pages if the commands are unavailable: Valgrind https://valgrind.org/downloads/ , WSL https://learn.microsoft.com/en-us/windows/wsl/install .

**Editing files in WSL.** Your files live inside Ubuntu, so edit them from there: install VS Code on Windows (C 101 lesson 01), open its Extensions view (Ctrl+Shift+X), search `WSL` and install **WSL** (id `ms-vscode-remote.remote-wsl`). Then, in the Ubuntu window, run `cd "$HOME/code101/c201/lesson06"` (after Step 1) and `code .`: VS Code opens connected to Ubuntu (its lower left corner shows `WSL: Ubuntu`). Use **Terminal > New Terminal** inside it for the commands of this lesson. Keep the folder in Ubuntu's home folder, not under `/mnt/c`.

- Time: 65 to 85 minutes for a first read, typing and the exercise.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/c/201-hero-to-super-hero/phase-2-safety-and-tools/06-sanitizers-and-valgrind/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- Working folder: `lesson06` under `$HOME/code101/c201`. Recovery: `cd "$HOME/code101/c201/lesson06"` (Linux, WSL, macOS) or PowerShell `Set-Location "$HOME/code101/c201/lesson06"`.

## Steps

### Step 1. Create the working folder
**File: terminal (Linux, WSL Ubuntu, macOS)**
```bash
mkdir -p "$HOME/code101/c201/lesson06"
cd "$HOME/code101/c201/lesson06"
```

**File: terminal (Windows PowerShell, MSVC route)**
```powershell
New-Item -ItemType Directory -Force -Path "$HOME/code101/c201/lesson06" | Out-Null
Set-Location "$HOME/code101/c201/lesson06"
```
Expected result: no output.

### Step 2. The bug zoo
Create `bugs.c`. `main` picks one case by name and returns its result; with no or an unknown name it prints a usage line and exits with status 2. Read each `run_...` function and try to spot its bug yourself; the list under the code names them.

**File: `bugs.c`**
```c
#include <limits.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

static int run_ok(void) {
    int *numbers = malloc(4 * sizeof *numbers);
    if (numbers == NULL) {
        return 1;
    }
    for (int i = 0; i < 4; i++) {
        numbers[i] = i * i;
    }
    printf("ok: last square is %d\n", numbers[3]);
    free(numbers);
    return 0;
}

static int run_leak(void) {
    char *text = malloc(32);
    if (text == NULL) {
        return 1;
    }
    snprintf(text, 32, "leaked");
    printf("leak: %s\n", text);
    return 0;
}

static int run_heap_overflow(void) {
    int *numbers = malloc(4 * sizeof *numbers);
    if (numbers == NULL) {
        return 1;
    }
    for (int i = 0; i <= 4; i++) {
        numbers[i] = i;
    }
    printf("heap-overflow: wrote %d\n", numbers[4]);
    free(numbers);
    return 0;
}

static int run_use_after_free(void) {
    int *value = malloc(sizeof *value);
    if (value == NULL) {
        return 1;
    }
    *value = 42;
    free(value);
    printf("use-after-free: %d\n", *value);
    return 0;
}

static int run_double_free(void) {
    char *text = malloc(16);
    if (text == NULL) {
        return 1;
    }
    free(text);
    free(text);
    printf("double-free: done\n");
    return 0;
}

static int run_uninitialized(void) {
    int amount;
    if (amount > 100) {
        printf("uninitialized: big\n");
    } else {
        printf("uninitialized: small\n");
    }
    return 0;
}

static int run_stack_overflow(void) {
    int values[4] = {0, 0, 0, 0};
    for (int i = 0; i <= 4; i++) {
        values[i] = i;
    }
    printf("stack-overflow: first is %d\n", values[0]);
    return 0;
}

static int run_signed_overflow(int argc) {
    int big = INT_MAX;
    big += argc;
    printf("signed-overflow: %d\n", big);
    return 0;
}

int main(int argc, char **argv) {
    if (argc != 2) {
        fprintf(stderr, "usage: bugs <ok|leak|heap-overflow|use-after-free|double-free|uninitialized|stack-overflow|signed-overflow>\n");
        return 2;
    }
    const char *name = argv[1];
    if (strcmp(name, "ok") == 0) {
        return run_ok();
    }
    if (strcmp(name, "leak") == 0) {
        return run_leak();
    }
    if (strcmp(name, "heap-overflow") == 0) {
        return run_heap_overflow();
    }
    if (strcmp(name, "use-after-free") == 0) {
        return run_use_after_free();
    }
    if (strcmp(name, "double-free") == 0) {
        return run_double_free();
    }
    if (strcmp(name, "uninitialized") == 0) {
        return run_uninitialized();
    }
    if (strcmp(name, "stack-overflow") == 0) {
        return run_stack_overflow();
    }
    if (strcmp(name, "signed-overflow") == 0) {
        return run_signed_overflow(argc);
    }
    fprintf(stderr, "unknown case: %s\n", name);
    return 2;
}
```
Which function does what:
- `run_leak`: `text` is never freed. Not undefined behavior, but a leak.
- `run_heap_overflow`: the loop uses `<=`, so it writes `numbers[4]`, one `int` past the end of a 4-int block.
- `run_use_after_free`: reads `*value` after `free(value)`.
- `run_double_free`: frees the same block twice.
- `run_uninitialized`: `amount` is read before anything is stored in it.
- `run_stack_overflow`: the same `<=` mistake as the heap case, but on an array inside the function.
- `run_signed_overflow`: `argc` is 2 when you run `./bugs_san signed-overflow` (the program name and the case name), so this adds 2 to `INT_MAX`. Using `argc` stops the compiler from computing the answer while compiling.

### Step 3. Build rules in a Makefile
Create `Makefile` (Linux, WSL, macOS; Windows MSVC users skip to Step 4). The file name has no extension and a capital M. **Each command line starts with one Tab character, not spaces.** In VS Code the status bar at the lower right must say `Tab Size`, not `Spaces`; if it says `Spaces`, click it and choose **Indent Using Tabs**. Two programs are built from the same source: `bugs_plain` has no checks; `bugs_san` has ASan and UBSan. `-g` adds line numbers for the reports, `-fno-omit-frame-pointer` makes the stack traces more reliable, `-O1` keeps some optimisation because sanitizers are normally used with it, and `-O0` keeps the plain build simple for Valgrind.

**File: `Makefile`**
```make
CC = gcc
CFLAGS = -std=c17 -Wall -Wextra -g

all: bugs_plain bugs_san

bugs_plain: bugs.c
	$(CC) $(CFLAGS) -O0 -o bugs_plain bugs.c

bugs_san: bugs.c
	$(CC) $(CFLAGS) -O1 -fsanitize=address,undefined -fno-omit-frame-pointer -o bugs_san bugs.c

clean:
	rm -f bugs_plain bugs_san
```
On macOS use `make CC=clang`.

### Step 4. Build and look at the warnings
**File: terminal (Linux, WSL, macOS)**
```bash
make
```
macOS: type `make CC=clang` instead (the Makefile's `CC = gcc` line is overridden by the command line).
**File: terminal (Windows, MSVC route, Developer PowerShell for VS 2022)**
```powershell
cl /nologo /std:c17 /W4 /Zi /D_CRT_SECURE_NO_WARNINGS /Fe:bugs_plain.exe bugs.c
cl /nologo /std:c17 /W4 /Zi /fsanitize=address /D_CRT_SECURE_NO_WARNINGS /Fe:bugs_san.exe bugs.c
```
Expected result: both programs are built; `make` prints the two compiler command lines, and `ls` shows `bugs_plain` and `bugs_san` (Windows: `dir` shows `bugs_plain.exe` and `bugs_san.exe`). The compiler may already **warn** about some cases: typical gcc messages are `warning: 'amount' is used uninitialized` and, for the overflow loops, `warning: array subscript 4 is above array bounds` or `[-Warray-bounds]`. A warning is the cheapest tool of all, so read them. The exact wording and which cases are flagged depend on your compiler and its version.

**Predict before you run:** of the seven broken cases, how many will visibly fail when run *without* sanitizers? Write a number, then try.

### Step 5. Run the plain build
**File: terminal (Linux, WSL, macOS)**
```bash
./bugs_plain ok
./bugs_plain leak
./bugs_plain heap-overflow
./bugs_plain use-after-free
./bugs_plain uninitialized
./bugs_plain signed-overflow
./bugs_plain double-free
```
Expected output of the first two (typical):
```text
ok: last square is 9
leak: leaked
```
The others usually print a normal-looking line or the C library aborts for `double-free` (often with a message about "double free" and exit code 134 on Linux). **That is the problem:** a bug that "works" is invisible. What you saw does not prove the code is right; it only proves this run did not crash.

**File: terminal (Windows, MSVC route)**
```powershell
.\bugs_plain.exe ok
.\bugs_plain.exe leak
.\bugs_plain.exe heap-overflow
```
The output is the same as above. (MSVC may also have warned about `amount` at build time; that is the compiler doing the cheapest check of all.)

### Step 6. Run the sanitized build
**File: terminal (Linux, WSL, macOS)**
```bash
./bugs_san ok
./bugs_san heap-overflow
```
`ok` prints the same line as before and ends silently. For `heap-overflow` ASan stops the program and prints a report on the error stream. Typical report (addresses, process number and line numbers differ):
```text
==12345==ERROR: AddressSanitizer: heap-buffer-overflow on address 0x602000000020 at pc 0x... bp 0x... sp 0x...
WRITE of size 4 at 0x602000000020 thread T0
    #0 0x... in run_heap_overflow bugs.c:35
    #1 0x... in main bugs.c:...
0x602000000020 is located 0 bytes after 16-byte region [0x602000000010,0x602000000020)
allocated by thread T0 here:
    #0 0x... in malloc
    #1 0x... in run_heap_overflow bugs.c:30
SUMMARY: AddressSanitizer: heap-buffer-overflow bugs.c:35 in run_heap_overflow
```
**How to read it, top to bottom:**
1. The first line names the **kind** of error (`heap-buffer-overflow`).
2. `WRITE of size 4` and the first stack frame (`#0`) is the **line that did it**. Frames `#1`, `#2` are its callers.
3. "0 bytes after 16-byte region" says what the address is *relative to*: the block of 16 bytes (4 ints) that you allocated; the write landed just after its end.
4. The second stack trace is **where the block was allocated**. For a use after free you also get "freed by thread T0 here", the third trace you need to understand who freed it.

Now run the others one at a time and compare with the table:

**File: terminal (Linux, WSL, macOS)**
```bash
./bugs_san use-after-free
./bugs_san double-free
./bugs_san stack-overflow
./bugs_san signed-overflow
./bugs_san leak
./bugs_san uninitialized
```
| Case | Typical first line of the report | Tool |
|---|---|---|
| `use-after-free` | `ERROR: AddressSanitizer: heap-use-after-free on address ...` | ASan |
| `double-free` | `ERROR: AddressSanitizer: attempting double-free on ...` | ASan |
| `stack-overflow` | `ERROR: AddressSanitizer: stack-buffer-overflow on address ...` | ASan |
| `signed-overflow` | `bugs.c:85:9: runtime error: signed integer overflow: 2147483647 + 2 cannot be represented in type 'int'` (the program then continues and prints a number) | UBSan |
| `leak` | after the program's own output: `ERROR: LeakSanitizer: detected memory leaks`, then `Direct leak of 32 byte(s) in 1 object(s) allocated from:` | LeakSanitizer (part of ASan on Linux) |
| `uninitialized` | **nothing**: ASan and UBSan do not detect reads of uninitialised memory | (use Valgrind, or MemorySanitizer in clang) |

UBSan reports and **continues** by default; ASan reports and **stops** at the first error. Because `-fsanitize=undefined` also checks array indexes that the compiler can see, gcc may print one extra UBSan line (typical: `runtime error: index 4 out of bounds for type 'int [4]'`) just before the ASan report for `stack-overflow`; the ASan report is the one that stops the program. On macOS with Apple's clang the leak report may not appear (typical). Use Apple's `leaks` tool on the plain build instead: `leaks --atExit -- ./bugs_plain leak` lists the leaked block (typical output, not exact), or run the same program in WSL or Linux.

**File: terminal (Windows, MSVC route)**
```powershell
.\bugs_san.exe heap-overflow
.\bugs_san.exe use-after-free
.\bugs_san.exe double-free
.\bugs_san.exe stack-overflow
```
MSVC's AddressSanitizer prints the same kind of report (`ERROR: AddressSanitizer: heap-buffer-overflow ...`) for these four. Run `bugs_san.exe` from the Developer PowerShell for VS 2022 so that the ASan runtime DLL is found. It has no UBSan (so `signed-overflow` runs silently) and no leak report on Windows, and like the Linux build it cannot see `uninitialized`.

### Step 7. Valgrind
Valgrind runs the **plain** program (it needs no special flags; `-g` gives line numbers) on a simulated CPU and checks every memory access. Do not run an ASan build under Valgrind: both tools want to own memory.

**File: terminal (Linux, WSL)**
```bash
valgrind --leak-check=full --error-exitcode=1 ./bugs_plain leak
valgrind ./bugs_plain uninitialized
```
Typical report for the leak (counts and addresses differ; Valgrind also prints a "heap summary" before it):
```text
==12345== 32 bytes in 1 blocks are definitely lost in loss record 1 of 1
==12345==    at 0x...: malloc (vg_replace_malloc.c:...)
==12345==    by 0x...: run_leak (bugs.c:20)
==12345==    by 0x...: main (bugs.c:...)
==12345== LEAK SUMMARY:
==12345==    definitely lost: 32 bytes in 1 blocks
```
and for `uninitialized`:
```text
==12345== Conditional jump or move depends on uninitialised value(s)
==12345==    at 0x...: run_uninitialized (bugs.c:66)
```
Read "definitely lost" first: it means no pointer to the block exists any more. `--error-exitcode=1` makes Valgrind return 1 when it reports errors, which a script or CI job can test.

> **Why this, not that**
>
> | | ASan + UBSan (compiler) | Valgrind (Memcheck) |
> |---|---|---|
> | Needs a rebuild | yes | no (but build with `-g`) |
> | Stack and global overflows | yes | no (it checks heap blocks) |
> | Heap overflow, use after free, double free | yes | yes |
> | Uninitialised reads | no (MSan in clang) | yes |
> | Leaks | yes on Linux (LeakSanitizer) | yes, with a detailed classification |
> | Signed overflow, bad shifts, misaligned access | UBSan | no |
> | Slowdown | the ASan documentation quotes about 2x | the Valgrind manual quotes about 20x to 30x |
> | Platforms | Linux, macOS, Windows (MSVC: ASan only) | Linux, some others; not current macOS or Windows |
>
> **Rule of thumb:** develop and run your tests with ASan and UBSan always on; use Valgrind when you cannot rebuild, or for uninitialised reads and as a second opinion. None of these tools proves the absence of bugs: they find only what the run you gave them *executes*, so they need tests (lesson 07) that reach the code. Never ship a sanitizer build to users: it is slower and can *add* attack surface.

## Run it
This lesson's runs are in Steps 5 to 7. If you want a single check that everything built before you start the exercise, run `./bugs_san ok` (macOS, Linux, WSL) or `.\bugs_san.exe ok` (Windows MSVC).

Expected output (typical):
```text
ok: last square is 9
```

## How it works
A sanitizer build does three things. The compiler adds a check before each memory access (ASan) or each risky arithmetic operation (UBSan). The ASan runtime replaces `malloc` and `free` with versions that surround every block with poisoned "red zones" and keep freed blocks in quarantine, so a write one `int` past the block lands in a red zone, and a read of a freed block hits a quarantined one. And at exit, LeakSanitizer lists the blocks that nobody freed. The price is memory and speed, which is why it is a development tool.

**Misconception to drop:** "no report means no bug". `uninitialized` produced no sanitizer report at all, and bugs in code that the run never executed are invisible. Tools find bugs in the paths you test.

## Try it
**Set up the exercise.** Create the folder `try06` next to `lesson06`, and in it the file `exercise.c` with the starter code below (the same file is in the repository at `source/c/201-hero-to-super-hero/phase-2-safety-and-tools/06-sanitizers-and-valgrind/exercise/starter/exercise.c`). Linux, WSL, macOS: `mkdir -p "$HOME/code101/c201/try06"; cd "$HOME/code101/c201/try06"`. Windows PowerShell (MSVC route): `New-Item -ItemType Directory -Force -Path "$HOME/code101/c201/try06" | Out-Null; Set-Location "$HOME/code101/c201/try06"`. Open only `try06` in your editor.

**Rung 1, guided.** `exercise.c` computes the sum of the first five squares, but it has two bugs (the same two families you just saw). Build it with `-g -O1 -fsanitize=address,undefined -fno-omit-frame-pointer`, run it, and read the report. Fix the first bug, run again, and read the next report. Expected final output: `sum of squares: 30`, and no sanitizer output. (On the MSVC route only the first bug is reported, because MSVC has no leak report on Windows: find the second one by reading, as you did before the tools existed.)

**File: `exercise.c` (starter)**
```c
#include <stdio.h>
#include <stdlib.h>

static int *build_squares(size_t count) {
    int *squares = malloc(count * sizeof *squares);
    if (squares == NULL) {
        return NULL;
    }
    for (size_t i = 0; i <= count; i++) {
        squares[i] = (int)(i * i);
    }
    return squares;
}

int main(void) {
    const size_t count = 5;
    int *squares = build_squares(count);
    if (squares == NULL) {
        fprintf(stderr, "out of memory\n");
        return EXIT_FAILURE;
    }

    long sum = 0;
    for (size_t i = 0; i < count; i++) {
        sum += squares[i];
    }
    printf("sum of squares: %ld\n", sum);
    return EXIT_SUCCESS;
}
```
Build in `try06` (Linux, WSL, macOS): `gcc -std=c17 -Wall -Wextra -g -O1 -fsanitize=address,undefined -fno-omit-frame-pointer -o exercise exercise.c` (macOS: write `clang` instead of `gcc`), run `./exercise`. MSVC (Developer PowerShell for VS 2022): `cl /nologo /std:c17 /W4 /Zi /fsanitize=address /Fe:exercise.exe exercise.c`, run `.\exercise.exe`.

**Rung 2, change.** Add a ninth case `bad-free` to `bugs.c` that calls `free` on a pointer into the middle of a block (`free(numbers + 1)`). Predict the first line of the ASan report, then check it (typical: `attempting free on address which was not malloc()-ed`).

**Rung 3, stretch (no single answer).** You maintain a project with a test suite that takes 2 minutes. Write down in which build jobs you would turn on ASan, UBSan and Valgrind, how often, and what you would do with a failure that only shows under Valgrind. Say what you would *not* automate.

<details><summary>Solution (rung 1)</summary>

The first report is a `heap-buffer-overflow` WRITE at the line `squares[i] = (int)(i * i);`, in the frame `build_squares`: the loop condition `i <= count` writes element 5 of a 5-element array. Change `<=` to `<`. The second run then ends with a LeakSanitizer report (Linux, WSL): `squares` is never freed. Add `free(squares);` before `return EXIT_SUCCESS;`. The fixed file (`exercise/solution/exercise.c`):

```c
#include <stdio.h>
#include <stdlib.h>

static int *build_squares(size_t count) {
    int *squares = malloc(count * sizeof *squares);
    if (squares == NULL) {
        return NULL;
    }
    for (size_t i = 0; i < count; i++) {
        squares[i] = (int)(i * i);
    }
    return squares;
}

int main(void) {
    const size_t count = 5;
    int *squares = build_squares(count);
    if (squares == NULL) {
        fprintf(stderr, "out of memory\n");
        return EXIT_FAILURE;
    }

    long sum = 0;
    for (size_t i = 0; i < count; i++) {
        sum += squares[i];
    }
    printf("sum of squares: %ld\n", sum);
    free(squares);
    return EXIT_SUCCESS;
}
```
Expected output (typical):
```text
sum of squares: 30
```
(0 + 1 + 4 + 9 + 16.)

</details>

## Check yourself
1. Which tool would catch `uninitialized`, and why do ASan and UBSan not? <details><summary>Answer</summary>Valgrind Memcheck (or clang's MemorySanitizer). ASan checks where memory is, UBSan checks specific operations; neither tracks whether a value was ever written.</details>
2. In an ASan report, which stack trace tells you *who freed* the block in a use-after-free? <details><summary>Answer</summary>The one labelled "freed by thread T0 here"; the one labelled "previously allocated by" is the allocation.</details>
3. Why is `-O0 -g` used for the Valgrind build and `-O1` for the sanitizer build? <details><summary>Answer</summary>`-O0` keeps the code and line numbers simplest to map; sanitizers are routinely used with `-O1` to stay fast enough while keeping line information.</details>
4. Predict the exit status of `./bugs_plain` with no argument. <details><summary>Answer</summary>2, after the usage line on the error stream.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| Typical message: `Makefile:7: *** missing separator.  Stop.` | The command line starts with spaces, not a Tab | Replace the leading spaces with one Tab |
| Typical message: `cannot find -lasan` or `libasan` not found | The sanitizer runtime package is not installed (some Linux distributions ship it separately) | Install `libasan` and `libubsan` (name varies by distribution) |
| No leak report on macOS | Apple's clang does not support LeakSanitizer | Use the `leaks` tool, or run the same program in WSL/Linux |
| `valgrind: command not found` | Valgrind is not installed | `sudo apt install valgrind` (Ubuntu, WSL) |
| Typical message: `LeakSanitizer has encountered a fatal error` or `LeakSanitizer does not work under ptrace` | WSL 1, a container without the ptrace permission, or a debugger is attached | Use WSL 2 (`wsl --set-version Ubuntu 2`), or run with `ASAN_OPTIONS=detect_leaks=0` and let Valgrind find leaks |
| Valgrind prints thousands of errors from the C library | You ran the ASan build under Valgrind | Run `bugs_plain` under Valgrind |
| ASan stops on the first error and later bugs never show | By design ASan aborts on the first error | Fix, rebuild, run again; use `-fsanitize-recover=address` only if you must see several |
| MSVC message about missing ASan runtime or `clang_rt.asan...dll` | The AddressSanitizer component is not installed, or you run outside the Developer PowerShell | Add the component in the Visual Studio Installer and use the Developer PowerShell for VS |

## Best practice
Run your tests under ASan and UBSan on every change, keep a Valgrind run as a second opinion, and read warnings first because they cost nothing. Source: Clang AddressSanitizer documentation https://clang.llvm.org/docs/AddressSanitizer.html, GCC instrumentation options https://gcc.gnu.org/onlinedocs/gcc/Instrumentation-Options.html and the Valgrind quick start https://valgrind.org/docs/manual/quick-start.html

## Going further
- The `asan` preset of the capstone and why MSVC needs `/RTC` turned off: [desktop-c chapter 05](../../../../capstones/desktop-c/tutorials/phase-5-ship/05-hardening-and-packaging.md).
- Lesson 07 builds a test harness, so the sanitizers have something to execute.

## Summary
- You built one source file with ASan and UBSan and one without, and compared plain runs with sanitized runs.
- You read an ASan report from the error kind down to the allocation site.
- You used Valgrind to find a leak and an uninitialised read.
- You chose a tool per bug class and noted that tools find only the paths a run executes.

## Next lesson
07. Unit testing with a tiny harness: a 50-line header, a module to test, and `ctest`, so the sanitizers run on every change.

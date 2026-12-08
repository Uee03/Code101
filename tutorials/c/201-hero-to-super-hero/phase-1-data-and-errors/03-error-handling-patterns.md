---
track: c
level: 201
phase: 1
phase_name: data-and-errors
lesson: "03"
title: "Error-handling patterns: return codes, errno and goto cleanup"
time: "60-75 min"
prerequisites: ["c-201-01", "c-101-11"]
versions: { c_standard: "C17", gcc: "11 or newer (or clang, or MSVC 2019 16.8+)" }
verified: 2026-12-06 on Windows 11, gcc 16.2.0, CMake 4.3.1
source: source/c/201-hero-to-super-hero/phase-1-data-and-errors/03-error-handling-patterns/
assets: []
---

# 03. Error-handling patterns: return codes, errno and goto cleanup


## What you will be able to do
By the end of this lesson you will be able to:
- return an error code from an `enum` that says *why* a call failed, and keep OS details in a separate struct;
- read `errno` correctly: set it to 0 before, read it right after a failure, and not otherwise;
- write a function with several resources that releases all of them on every path with one `goto cleanup`;
- decide when `goto cleanup` is better than nested `if`s or early returns.

## Recap
1. What does `ivec_push` return when `realloc` fails, and what state is the array left in? <details><summary>Answer</summary>`0`, and the array is unchanged and still valid, because the `realloc` result went into a temporary first.</details>
2. Why do the table functions check `bucket_count == 0`? <details><summary>Answer</summary>A caller may ignore a failed `strmap_init`; the guard avoids a division by zero.</details>
3. What is the only safe thing to do with a pointer after `free`? <details><summary>Answer</summary>Nothing, except assigning a new value to it.</details>

## Why it matters
In C there are no exceptions. A function that opens a file, allocates memory and parses text has at least five places where it can fail, and every one of them must release what the earlier steps acquired. If each failure path has its own copy of the cleanup, one copy will be wrong sooner or later: that is how file handles and memory leak in real code. A single exit point fixes this. The capstone [desktop client](../../../../capstones/desktop-c/README.md) uses exactly this style in its start-up and shutdown code.

## What you will build
A function `num_read_file` that reads whole numbers, one per line, from a file; it reports one of five errors with the line number and the operating-system error, and always frees its file and memory. A small `main` writes two sample files, reads them and reads a file that does not exist.

```mermaid
flowchart TD
    A["fopen"] -->|fails| X["status = OPEN"]
    A -->|ok| B["read a line, parse with strtol"]
    B -->|bad text| Y["status = FORMAT"]
    B -->|too big| Z["status = RANGE"]
    B -->|ok| C["realloc the array"]
    C -->|fails| W["status = NOMEM"]
    C -->|ok| B
    X --> CL["cleanup: fclose, free on failure, hand over on success"]
    Y --> CL
    Z --> CL
    W --> CL
    B -->|end of file| CL
```

## Before you start
- Knowledge: lessons 01 and 02 done; C 101 lesson 11 (files).
- Tools (nothing new to install): a C17 compiler from [C 101 lesson 01, Step 2](../../101-zero-to-hero/phase-1-foundations/01-hello-c.md#step-2-install-a-c-compiler-and-cmake): gcc 11 or newer, or clang (any recent), or Microsoft `cl` (Visual Studio 2019 16.8 or newer). Check: `gcc --version` (macOS: `clang --version`; Windows route B, in Developer PowerShell for VS 2022: `cl`). Expected first line: `gcc (...) 14.2.0` or any version 11 or newer (MSYS2 starts it with `gcc.exe`), `Apple clang version ...`, or `Microsoft (R) C/C++ Optimizing Compiler Version 19...`.
- Time: 60 to 75 minutes for a first read, typing and the exercise.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/c/201-hero-to-super-hero/phase-1-data-and-errors/03-error-handling-patterns/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- Working folder: `lesson03` under `$HOME/code101/c201`. Recovery: PowerShell `Set-Location "$HOME/code101/c201/lesson03"`; macOS/Linux `cd "$HOME/code101/c201/lesson03"`. The program creates two small text files in the folder where you run it.

## Steps

### Step 1. Create the working folder
**File: terminal (Windows PowerShell)**
```powershell
New-Item -ItemType Directory -Force -Path "$HOME/code101/c201/lesson03" | Out-Null
Set-Location "$HOME/code101/c201/lesson03"
```

**File: terminal (macOS/Linux)**
```bash
mkdir -p "$HOME/code101/c201/lesson03"
cd "$HOME/code101/c201/lesson03"
```
Expected result: no output. The three files below go into this folder.

### Step 2. Design the errors before the code
Three patterns work together:
1. **A status enum** as the return value: the caller can `switch` on it and a message is one function away. `0` (`NUM_OK`) is success so that `if (status != NUM_OK)` reads naturally.
2. **Details in an out struct**, `NumDetail`: the operating-system error number (`errno`) and the line number. The status says *what kind* of failure; the details say *where* and *what the OS said*.
3. **One exit** (`cleanup:`) for resources.

Create `numfile.h`.

**File: `numfile.h`**
```c
#ifndef NUMFILE_H
#define NUMFILE_H

#include <stddef.h>

typedef enum {
    NUM_OK = 0,
    NUM_ERR_OPEN,
    NUM_ERR_IO,
    NUM_ERR_FORMAT,
    NUM_ERR_RANGE,
    NUM_ERR_NOMEM
} NumStatus;

typedef struct {
    int os_errno;
    size_t line;
} NumDetail;

const char *num_status_text(NumStatus status);

/* Reads one whole number per line. On NUM_OK the caller owns *out_values and must free it. */
NumStatus num_read_file(const char *path, long **out_values, size_t *out_count, NumDetail *detail);

#endif
```
The comment on the last function is the **ownership contract**: it says who frees what. Write it down whenever a function hands out memory.

### Step 3. The implementation
Create `numfile.c`. Read `num_read_file` from the top: all variables are declared and initialised first (so the cleanup code can always look at them), then the work, then `cleanup:`.

**File: `numfile.c`**
```c
#include "numfile.h"

#include <errno.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

#define LINE_SIZE 64

const char *num_status_text(NumStatus status) {
    switch (status) {
    case NUM_OK:
        return "ok";
    case NUM_ERR_OPEN:
        return "cannot open file";
    case NUM_ERR_IO:
        return "read error";
    case NUM_ERR_FORMAT:
        return "bad number";
    case NUM_ERR_RANGE:
        return "number out of range";
    case NUM_ERR_NOMEM:
        return "out of memory";
    }
    return "unknown status";
}

NumStatus num_read_file(const char *path, long **out_values, size_t *out_count, NumDetail *detail) {
    NumStatus status = NUM_OK;
    FILE *in = NULL;
    long *values = NULL;
    size_t count = 0;
    size_t capacity = 0;
    char line[LINE_SIZE];

    *out_values = NULL;
    *out_count = 0;
    detail->os_errno = 0;
    detail->line = 0;

    in = fopen(path, "r");
    if (in == NULL) {
        detail->os_errno = errno;
        status = NUM_ERR_OPEN;
        goto cleanup;
    }

    while (fgets(line, sizeof line, in) != NULL) {
        detail->line++;

        size_t length = strlen(line);
        if (length == sizeof line - 1 && line[length - 1] != '\n') {
            status = NUM_ERR_FORMAT;
            goto cleanup;
        }

        char *end = NULL;
        errno = 0;
        long value = strtol(line, &end, 10);
        if (end == line || (*end != '\n' && *end != '\0')) {
            status = NUM_ERR_FORMAT;
            goto cleanup;
        }
        if (errno == ERANGE) {
            detail->os_errno = errno;
            status = NUM_ERR_RANGE;
            goto cleanup;
        }

        if (count == capacity) {
            size_t new_capacity = capacity == 0 ? 4 : capacity * 2;
            long *bigger = realloc(values, new_capacity * sizeof *values);
            if (bigger == NULL) {
                status = NUM_ERR_NOMEM;
                goto cleanup;
            }
            values = bigger;
            capacity = new_capacity;
        }
        values[count] = value;
        count++;
    }
    if (ferror(in)) {
        detail->os_errno = errno;
        status = NUM_ERR_IO;
    }

cleanup:
    if (in != NULL) {
        fclose(in);
    }
    if (status == NUM_OK) {
        *out_values = values;
        *out_count = count;
    } else {
        free(values);
    }
    return status;
}
```
How it works, step by step:
- **`errno`** is a variable (really a thread-local macro) that library functions set to an error number when they fail. Three rules: it is only meaningful *right after a call that reported failure* (a successful call may leave any value in it); nothing sets it back to 0 for you, so set `errno = 0` yourself before a call such as `strtol`, whose only failure signal is `errno`; and copy it at once (`detail->os_errno = errno`) because the next library call, even `fclose` in the cleanup, may change it. `fopen` returning `NULL` is the failure signal, so reading `errno` right after is correct.
- **`strtol`** converts text to `long`. `end` is set to the first character it did not use. `end == line` means no digits at all; anything other than `'\n'` or `'\0'` after the number means trailing junk such as `12x`. Both are `NUM_ERR_FORMAT`. If the number is too large, `strtol` returns `LONG_MAX` or `LONG_MIN` and sets `errno` to `ERANGE`. (On Windows `long` is 32 bits, so the limit there is about 2.1 billion.)
- **Line too long.** `fgets` stops after `LINE_SIZE - 1` characters. If it filled the buffer without reaching a newline, the rest of the line would be read as the *next* number and silently corrupt the result, so that case is an error.
- **The `goto` rule.** Every failure sets `status` and jumps to `cleanup:`; there is no `return` before it. `goto` jumps only *forward* and only to the end of the same function. That is the one use of `goto` that experienced C programmers accept.
- **Cleanup.** The file is closed on every path. On failure the partly built array is freed; on success ownership moves to the caller through `out_values`. `*out_values` is `NULL` until the very end, so a caller that ignores the status never sees a half-built array.

### Step 4. The program
Create `main.c`. `write_text` shows the same care for writing: `fclose` can fail (a full disk is reported there), so its result is part of the answer. `add_checked` checks signed addition for overflow *before* adding, because signed overflow is undefined behaviour (lesson 05). `report` prints errors to the normal output and the OS text to the error output.

**Predict before you run:** what will be printed for each of the three files, and on which stream does the operating-system message go?

**File: `main.c`**
```c
#include <limits.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

#include "numfile.h"

static int write_text(const char *path, const char *text) {
    FILE *out = fopen(path, "w");
    if (out == NULL) {
        return 0;
    }
    int ok = fputs(text, out) >= 0;
    if (fclose(out) != 0) {
        ok = 0;
    }
    return ok;
}

static int add_checked(long *sum, long value) {
    if ((value > 0 && *sum > LONG_MAX - value) || (value < 0 && *sum < LONG_MIN - value)) {
        return 0;
    }
    *sum += value;
    return 1;
}

static void report(const char *path) {
    long *values = NULL;
    size_t count = 0;
    NumDetail detail;
    NumStatus status = num_read_file(path, &values, &count, &detail);

    if (status != NUM_OK) {
        printf("%s: %s", path, num_status_text(status));
        if (detail.line > 0) {
            printf(" (line %zu)", detail.line);
        }
        printf("\n");
        if (detail.os_errno != 0) {
            fprintf(stderr, "  os error %d: %s\n", detail.os_errno, strerror(detail.os_errno));
        }
        return;
    }

    long sum = 0;
    int overflow = 0;
    for (size_t i = 0; i < count && !overflow; i++) {
        overflow = !add_checked(&sum, values[i]);
    }
    if (overflow) {
        printf("%s: sum overflows\n", path);
    } else {
        printf("%s: %zu number(s), sum %ld\n", path, count, sum);
    }
    free(values);
}

int main(void) {
    if (!write_text("numbers_good.txt", "10\n20\n-5\n") || !write_text("numbers_bad.txt", "10\nabc\n30\n")) {
        fprintf(stderr, "could not write the sample files\n");
        return EXIT_FAILURE;
    }
    report("numbers_good.txt");
    report("numbers_bad.txt");
    report("numbers_missing.txt");
    return EXIT_SUCCESS;
}
```

## Run it
In `lesson03`. gcc or clang:

**File: terminal**
```bash
gcc -std=c17 -Wall -Wextra -Wpedantic -o app main.c numfile.c
```
Microsoft compiler:

**File: terminal**
```powershell
cl /nologo /std:c17 /W4 /D_CRT_SECURE_NO_WARNINGS /Fe:app.exe main.c numfile.c
```
Run: macOS/Linux `./app`, Windows PowerShell `.\app`.

Expected output on the standard output (typical):
```text
numbers_good.txt: 3 number(s), sum 25
numbers_bad.txt: bad number (line 2)
numbers_missing.txt: cannot open file
```
The terminal also shows one line from the error stream, after the third line or mixed in with the others depending on buffering. Typical text (the wording comes from your C library, the number 2 is the usual value of `ENOENT`):
```text
  os error 2: No such file or directory
```

## How it works
The three files exercise three paths of the same function: success (`cleanup` hands the array over), a format error (line 2 is `abc`, so `strtol` finds no digits; `cleanup` frees the array that already holds 10), and an open error (nothing to free, `in` is `NULL`, so `fclose` is skipped). Only the open error carries a non-zero `os_errno`, which is why only that case prints to the error stream.

**Misconception to drop:** "`errno` tells me whether the last call failed". It does not: it tells you *which* error happened only after a call has already told you it failed (by returning `NULL`, `-1`, `EOF` or a short count). A stale non-zero `errno` from earlier is common and harmless.

> **Why this, not that: three ways to handle several resources**
>
> | Style | Looks like | Good | Bad |
> |---|---|---|---|
> | `goto cleanup` (this lesson) | one exit, flat code | one place for cleanup, nothing to forget, flat indentation | `goto` is frowned on by beginners; jumps over initialisations must be avoided (declare first) |
> | Nested `if`s | `if (a) { if (b) { ... } }` | no `goto` | the real work ends up indented four levels; every new resource adds a level |
> | Early `return` with copied cleanup | `if (!b) { fclose(a); return 1; }` | easy to read for two resources | every new resource must be added to every earlier return; one forgotten line is a leak |
>
> **Return codes vs `errno` vs out-struct.** A bare `0/1` is fine for a function with one way to fail (lesson 01). An enum tells the caller what to do. `errno` is for what the *C library* tells you; your own functions should not set it. The struct keeps both, so a caller can show "line 2: bad number" and still read the OS text.

## Try it
**Set up the exercise.** Create the folder `try03` next to `lesson03`, and in it the file `exercise.c` with the starter code below (the same file is in the repository at `source/c/201-hero-to-super-hero/phase-1-data-and-errors/03-error-handling-patterns/exercise/starter/exercise.c`). Windows PowerShell: `New-Item -ItemType Directory -Force -Path "$HOME/code101/c201/try03" | Out-Null; Set-Location "$HOME/code101/c201/try03"`. macOS/Linux: `mkdir -p "$HOME/code101/c201/try03"; cd "$HOME/code101/c201/try03"`. Open only `try03` in your editor. The program writes `sample.txt` and `sample_copy.txt` into this folder.

**Rung 1, guided.** The starter has `copy_file` with the first step done and three TODOs: open the target, copy in a `fread`/`fwrite` loop, and close both files in `cleanup`. Declare `size_t n = 0;` next to `buffer` at the top before the loop (declare, do not initialise inside the loop, so no `goto` jumps over it). Expected output once it works: `copy sample.txt: ok`, `copy missing.txt: cannot open source`, `first line of the copy: hello copy`.

**File: `exercise.c` (starter)**
```c
#include <stdio.h>
#include <stdlib.h>

typedef enum {
    COPY_OK = 0,
    COPY_ERR_SOURCE,
    COPY_ERR_TARGET,
    COPY_ERR_IO
} CopyStatus;

static const char *copy_text(CopyStatus status) {
    switch (status) {
    case COPY_OK:
        return "ok";
    case COPY_ERR_SOURCE:
        return "cannot open source";
    case COPY_ERR_TARGET:
        return "cannot open target";
    case COPY_ERR_IO:
        return "read or write error";
    }
    return "unknown status";
}

static CopyStatus copy_file(const char *source, const char *target) {
    CopyStatus status = COPY_OK;
    FILE *in = NULL;
    FILE *out = NULL;
    char buffer[256];

    in = fopen(source, "rb");
    if (in == NULL) {
        status = COPY_ERR_SOURCE;
        goto cleanup;
    }

    /* TODO 1: open target for writing ("wb"). On failure set COPY_ERR_TARGET and goto cleanup. */

    /* TODO 2: loop: n = fread(buffer, 1, sizeof buffer, in); stop when n is 0.
       If fwrite(buffer, 1, n, out) writes fewer than n bytes, set COPY_ERR_IO and goto cleanup.
       After the loop, if ferror(in) is true, set COPY_ERR_IO. */
    (void)buffer;
    (void)out;

cleanup:
    /* TODO 3: close in and out when they are open. If fclose(out) fails and status is still
       COPY_OK, set COPY_ERR_IO. */
    return status;
}

static int write_sample(const char *path) {
    FILE *out = fopen(path, "w");
    if (out == NULL) {
        return 0;
    }
    int ok = fputs("hello copy\n", out) >= 0;
    if (fclose(out) != 0) {
        ok = 0;
    }
    return ok;
}

int main(void) {
    if (!write_sample("sample.txt")) {
        fprintf(stderr, "could not write sample.txt\n");
        return EXIT_FAILURE;
    }

    printf("copy sample.txt: %s\n", copy_text(copy_file("sample.txt", "sample_copy.txt")));
    printf("copy missing.txt: %s\n", copy_text(copy_file("missing.txt", "missing_copy.txt")));

    FILE *check = fopen("sample_copy.txt", "r");
    if (check != NULL) {
        char line[64];
        if (fgets(line, sizeof line, check) != NULL) {
            printf("first line of the copy: %s", line);
        } else {
            printf("the copy is empty\n");
        }
        fclose(check);
    } else {
        printf("no copy was made\n");
    }
    return EXIT_SUCCESS;
}
```
Build in `try03`: `gcc -std=c17 -Wall -Wextra -Wpedantic -o exercise exercise.c` (Microsoft: `cl /nologo /std:c17 /W4 /D_CRT_SECURE_NO_WARNINGS /Fe:exercise.exe exercise.c`); run `./exercise` (Windows PowerShell: `.\exercise`). Before you edit it prints `copy sample.txt: ok` (nothing was copied, and the status was never changed), `copy missing.txt: cannot open source` and `no copy was made`. Notice that the first line is a lie: a status that nothing sets is as dangerous as no status.

**Rung 2, change.** In `numfile.c` add a limit: refuse files with more than 1000 numbers with a new status `NUM_ERR_TOO_MANY` and a text for it (do not forget the `switch` in `num_status_text`: the compiler warns about a missing `case` when you add an enum value, which is a reason to keep the `switch` without a `default`). Test it by writing a file with 1001 lines in a loop in `main.c`.

**Rung 3, stretch (no single answer).** `num_read_file` takes four pointer arguments. Design an alternative API where the function returns a struct by value, or where it allocates a result object that carries the status and the details. Write down what each choice costs (extra allocation, a struct returned by value, who frees what).

<details><summary>Solution (rung 1)</summary>

Only `copy_file` changes; everything else in the file is the starter (the file `exercise/solution/exercise.c` has it all):

```c
static CopyStatus copy_file(const char *source, const char *target) {
    CopyStatus status = COPY_OK;
    FILE *in = NULL;
    FILE *out = NULL;
    char buffer[256];
    size_t n = 0;

    in = fopen(source, "rb");
    if (in == NULL) {
        status = COPY_ERR_SOURCE;
        goto cleanup;
    }

    out = fopen(target, "wb");
    if (out == NULL) {
        status = COPY_ERR_TARGET;
        goto cleanup;
    }

    while ((n = fread(buffer, 1, sizeof buffer, in)) > 0) {
        if (fwrite(buffer, 1, n, out) != n) {
            status = COPY_ERR_IO;
            goto cleanup;
        }
    }
    if (ferror(in)) {
        status = COPY_ERR_IO;
    }

cleanup:
    if (in != NULL) {
        fclose(in);
    }
    if (out != NULL && fclose(out) != 0 && status == COPY_OK) {
        status = COPY_ERR_IO;
    }
    return status;
}
```
Expected output (typical):
```text
copy sample.txt: ok
copy missing.txt: cannot open source
first line of the copy: hello copy
```
The target is opened in the second step, so a missing source never creates an empty target. `fclose(out)` is part of the success condition: buffered data may be written (and fail) only when the file is closed. Both files are closed on every path through the single `cleanup:` label.

</details>

## Check yourself
1. Why does `num_read_file` set `*out_values = NULL` at the start and assign it only in `cleanup` on success? <details><summary>Answer</summary>So that a failure never leaves the caller holding a pointer to freed or half-built memory, even if the caller ignores the status.</details>
2. When is it correct to read `errno`? <details><summary>Answer</summary>Immediately after a library call has reported failure (or, for `strtol`, after setting it to 0 before the call and checking it after), and before another library call can change it.</details>
3. What is wrong with `values = realloc(values, n)` followed by `goto cleanup` on failure? <details><summary>Answer</summary>On failure `values` becomes `NULL` and the old block is leaked; `bigger` keeps the old pointer for `free`.</details>
4. Find the bug: `if (fgets(...) == NULL) { return NUM_ERR_IO; }` placed in the loop of `num_read_file` before `cleanup`. <details><summary>Answer</summary>The early `return` skips `fclose(in)` and `free(values)`; set the status and `goto cleanup` instead. (Also `fgets` returns `NULL` at normal end of file, which is not an error.)</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| Typical message: `undefined reference to 'num_read_file'` | `numfile.c` is missing from the build command | Build with `main.c numfile.c` |
| After you edit `numbers_good.txt` by hand every line reports `bad number` | The file was saved with Windows line ends (`\r\n`) and read on macOS/Linux, or it starts with a UTF-8 byte-order mark: after the number `*end` is `\r` or a stray byte, not `\n` | Save the file with plain `\n`, or allow `\r` in the `end` check |
| The `os error 2` line appears in the middle of the output or at the very end | Standard output and standard error are two separate streams; the terminal interleaves them in the order they were flushed | Nothing to fix; redirect one of them (`./app 2> errors.txt`) to see them apart |
| Memory leak report at exit (lesson 06) | A `return` was added before `cleanup:` | Replace it with `status = ...; goto cleanup;` |
| `bad number (line N)` where line N looks empty | A blank line (for example an extra newline at the end of the file) is not a number: `strtol` finds no digits | Remove blank lines, or decide that blank lines are allowed and skip them before calling `strtol` |

## Best practice
Release every resource in one place and let every failure path reach it; copy `errno` immediately; check the result of `fclose` when writing. Source: SEI CERT C Coding Standard, ERR33-C (detect and handle standard library errors) and FIO42-C (close files when they are no longer needed) https://wiki.sei.cmu.edu/confluence/display/c/SEI+CERT+C+Coding+Standard and cppreference `errno` https://en.cppreference.com/w/c/error/errno

## Going further
- The capstone [desktop client](../../../../capstones/desktop-c/tutorials/phase-1-setup/01-setup-and-window.md) uses the same single-exit shape in `main` (`goto cleanup`, reverse-order release).
- Lesson 04 puts the status enum behind an opaque handle; lesson 09 uses these statuses for file-format errors.

## Summary
- You returned a status enum plus a detail struct instead of a bare 0 or 1.
- You read `errno` right after a failure, and set it to 0 before `strtol`.
- You wrote a function with a file and a growing array that frees both on every path through one `cleanup:` label.
- You compared `goto cleanup` with nested `if`s and with copied cleanup before each `return`.

## Next lesson
04. Modules and opaque types: hide a struct behind a header so that callers can only use it through its functions.

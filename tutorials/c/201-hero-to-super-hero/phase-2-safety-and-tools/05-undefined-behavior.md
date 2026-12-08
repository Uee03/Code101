---
track: c
level: 201
phase: 2
phase_name: safety-and-tools
lesson: "05"
title: "Undefined behavior"
time: "50-65 min"
prerequisites: ["c-201-03", "c-101-06", "c-101-10"]
versions: { c_standard: "C17", gcc: "11 or newer (or clang, or MSVC 2019 16.8+)" }
verified: 2026-12-06 on Windows 11, gcc 16.2.0, CMake 4.3.1
source: source/c/201-hero-to-super-hero/phase-2-safety-and-tools/05-undefined-behavior/
assets: []
---

# 05. Undefined behavior


## What you will be able to do
By the end of this lesson you will be able to:
- explain the difference between undefined, unspecified and implementation-defined behavior;
- recognise the ten most common causes of undefined behavior (UB) in C code;
- write overflow-safe arithmetic that checks *before* the operation;
- read the bits of a `float` without breaking the aliasing rules.

## Recap
1. What does `strtol` set `errno` to when the number is too large? <details><summary>Answer</summary>`ERANGE`.</details>
2. Why does `add_checked` in lesson 03 compare against `LONG_MAX - value` instead of testing the sum afterwards? <details><summary>Answer</summary>The overflow must be detected before the addition happens, because the addition itself would be undefined behavior.</details>
3. What does `ivec_grow` do to stop `cap * 2` from wrapping? <details><summary>Answer</summary>It checks `cap > SIZE_MAX / 2` before multiplying.</details>

## Why it matters
When a C program does something the standard calls *undefined*, the standard stops making promises: the program may crash, print garbage, seem to work, or work today and break after a compiler update. Worse, the compiler is allowed to *assume that undefined behavior never happens* and to delete code that only matters if it does. Security bugs in real C programs are very often undefined behavior (a write past the end of a buffer, a use after free, an integer overflow that is later used as a size). This lesson names the causes and teaches the habit that avoids the commonest: check first, then act. The next lesson shows the tools that catch what you miss.

## What you will build
A small library `safe_int` with `add_int`, `mul_int` and `div_int` that return an error instead of overflowing, plus a `main.c` that tries eight operations, shows that unsigned arithmetic is the one kind that is allowed to wrap, and reads the bits of the number `1.0f` the correct way.

## Before you start
- Knowledge: lessons 03 and 04 done; C 101 lessons 06 and 10 (arrays, memory).
- Tools (nothing new to install): a C17 compiler from [C 101 lesson 01, Step 2](../../101-zero-to-hero/phase-1-foundations/01-hello-c.md#step-2-install-a-c-compiler-and-cmake): gcc 11 or newer, or clang (any recent), or Microsoft `cl` (Visual Studio 2019 16.8 or newer; `_Static_assert` needs `/std:c17`). Check: `gcc --version` (macOS: `clang --version`; Windows route B, in Developer PowerShell for VS 2022: `cl`). Expected first line: `gcc (...) 14.2.0` or any version 11 or newer (MSYS2 starts it with `gcc.exe`), `Apple clang version ...`, or `Microsoft (R) C/C++ Optimizing Compiler Version 19...`.
- Time: 50 to 65 minutes for a first read, typing and the exercise.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/c/201-hero-to-super-hero/phase-2-safety-and-tools/05-undefined-behavior/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- Working folder: `lesson05` under `$HOME/code101/c201`. Recovery: PowerShell `Set-Location "$HOME/code101/c201/lesson05"`; macOS/Linux `cd "$HOME/code101/c201/lesson05"`.

## Steps

### Step 1. Three words that are easy to confuse
The C standard uses three different "the result depends" categories:

| Category | Meaning | Example | Is a correct program allowed to depend on it? |
|---|---|---|---|
| **Implementation-defined** | The compiler must choose and *document* it | the number of bits in an `int`; whether `char` is signed | Yes, if you check it (`_Static_assert`, `<limits.h>`) |
| **Unspecified** | One of several valid results, no documentation needed | the order in which function arguments are evaluated | No: do not depend on the order |
| **Undefined** | No requirement at all | signed overflow, reading past an array | Never |

### Step 2. The common causes, with the safe habit beside each
You will not type these; read them and keep the list. Each row is *undefined behavior* in C17.

| Cause | Example | Habit that avoids it |
|---|---|---|
| Signed integer overflow | `int x = INT_MAX; x + 1` | Check before (`add_int` below), or use a wider type |
| Division by zero, or `INT_MIN / -1` | `a / b` with `b == 0` | Check `b` first (`div_int`) |
| Shift by a negative number or by the width or more | `1 << 32` for a 32-bit `int` | Use unsigned values and check the count `< 32` |
| Out-of-bounds access | `a[5]` for `int a[5]` | Check the index; keep the length next to the pointer |
| Null pointer dereference | `*p` when `p == NULL` | Check the result of every `malloc`/`fopen` |
| Reading an uninitialised variable | `int x; if (x > 0)` | Initialise at the declaration |
| Use after free / double free | `free(p); *p = 1;` | Give each block one owner; set to `NULL` after freeing a long-lived pointer |
| Modifying a string literal | `char *s = "abc"; s[0] = 'x';` | Use `char s[] = "abc";` or `const char *` |
| Reading an object through the wrong type (strict aliasing) | `*(unsigned *)&some_float` | Copy the bytes with `memcpy` |
| Unsequenced modification | `i = i++ + 1;` or `f(i++, i++)` | One side effect per statement |

Also undefined: using the value of a function that reached its end without `return`, comparing pointers into different objects, and data races between threads (threads are outside this level).

### Step 3. Why the compiler is allowed to surprise you
Look at this function. You do not need to type it; it is here to read.

**File: reading only, not a lesson file**
```c
int next_is_bigger(int x) {
    return x + 1 > x;
}
```
Mathematically it is always true. For `int`, `x + 1` overflows when `x` is `INT_MAX`, which is undefined, so the compiler may assume it never happens and compile the function to `return 1;`. Optimising compilers commonly do exactly that. A programmer who wrote it as an "overflow check" gets a check that never fires. The same idea removes a null check that comes *after* a dereference, because dereferencing already told the compiler the pointer is not null. Undefined behavior is not "the machine does something odd"; it is "the compiler may rewrite your program".

### Step 4. Create the working folder
**File: terminal (Windows PowerShell)**
```powershell
New-Item -ItemType Directory -Force -Path "$HOME/code101/c201/lesson05" | Out-Null
Set-Location "$HOME/code101/c201/lesson05"
```

**File: terminal (macOS/Linux)**
```bash
mkdir -p "$HOME/code101/c201/lesson05"
cd "$HOME/code101/c201/lesson05"
```
Expected result: no output. The three files below go into this folder.

### Step 5. The header
Create `safe_int.h`. The functions return a status, never a result, so there is no value you could forget to check: the answer arrives through `out` only when the status is `SAFE_OK`.

**File: `safe_int.h`**
```c
#ifndef SAFE_INT_H
#define SAFE_INT_H

typedef enum {
    SAFE_OK = 0,
    SAFE_OVERFLOW,
    SAFE_DIV_ZERO
} SafeStatus;

SafeStatus add_int(int a, int b, int *out);
SafeStatus mul_int(int a, int b, int *out);
SafeStatus div_int(int a, int b, int *out);
const char *safe_status_text(SafeStatus status);

#endif
```

### Step 6. The implementation
Create `safe_int.c`.

**File: `safe_int.c`**
```c
#include "safe_int.h"

#include <limits.h>

_Static_assert(sizeof(long long) >= 2 * sizeof(int), "mul_int needs a type that holds the product of two ints");

SafeStatus add_int(int a, int b, int *out) {
    if ((b > 0 && a > INT_MAX - b) || (b < 0 && a < INT_MIN - b)) {
        return SAFE_OVERFLOW;
    }
    *out = a + b;
    return SAFE_OK;
}

SafeStatus mul_int(int a, int b, int *out) {
    long long wide = (long long)a * b;
    if (wide > INT_MAX || wide < INT_MIN) {
        return SAFE_OVERFLOW;
    }
    *out = (int)wide;
    return SAFE_OK;
}

SafeStatus div_int(int a, int b, int *out) {
    if (b == 0) {
        return SAFE_DIV_ZERO;
    }
    if (a == INT_MIN && b == -1) {
        return SAFE_OVERFLOW;
    }
    *out = a / b;
    return SAFE_OK;
}

const char *safe_status_text(SafeStatus status) {
    switch (status) {
    case SAFE_OK:
        return "ok";
    case SAFE_OVERFLOW:
        return "overflow";
    case SAFE_DIV_ZERO:
        return "division by zero";
    }
    return "unknown status";
}
```
- `add_int`: for a positive `b`, the sum overflows exactly when `a > INT_MAX - b`; the subtraction `INT_MAX - b` itself cannot overflow because `b` is positive. The negative case mirrors it with `INT_MIN`. No addition happens until the answer is known to fit.
- `mul_int`: multiply in `long long`, which holds the product of any two `int` values (the `_Static_assert` makes that assumption a compile-time check; C11 added it). Then compare with the limits and convert back.
- `div_int`: there are two bad cases. `b == 0` is the obvious one. `INT_MIN / -1` is the surprising one: the true answer, `-INT_MIN`, is one more than `INT_MAX` in two's complement, so it overflows. On some CPUs it even crashes the program.

### Step 7. The program
Create `main.c`. `try_op` receives the operation as a **function pointer**: `typedef SafeStatus (*SafeOp)(int, int, int *);` names "a pointer to a function that takes two `int` and an `int *` and returns a `SafeStatus`". Passing `add_int` (without parentheses) passes the function itself, so one `try_op` serves all three operations. After the table, the program does the two things that are *allowed*: unsigned wrap-around, and `memcpy` to read the bytes of a `float`.

**Predict before you run:** which of the eight operations are rejected, and which message does each get? What does `UINT_MAX + 1` print? (A 32-bit `int` is used on all desktop systems this course targets.)

**File: `main.c`**
```c
#include <inttypes.h>
#include <limits.h>
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

#include "safe_int.h"

_Static_assert(sizeof(float) == sizeof(uint32_t), "the float bits are read through a 32-bit integer");

typedef SafeStatus (*SafeOp)(int, int, int *);

static void try_op(const char *symbol, SafeOp op, int a, int b) {
    int answer = 0;
    SafeStatus status = op(a, b, &answer);
    if (status == SAFE_OK) {
        printf("%d %s %d = %d\n", a, symbol, b, answer);
    } else {
        printf("%d %s %d = rejected (%s)\n", a, symbol, b, safe_status_text(status));
    }
}

int main(void) {
    try_op("+", add_int, 1, 2);
    try_op("+", add_int, INT_MAX, 1);
    try_op("+", add_int, INT_MIN, -1);
    try_op("*", mul_int, 46340, 46340);
    try_op("*", mul_int, 65536, 32768);
    try_op("/", div_int, 7, 2);
    try_op("/", div_int, 7, 0);
    try_op("/", div_int, INT_MIN, -1);

    unsigned int wrapped = UINT_MAX;
    wrapped = wrapped + 1u;
    printf("UINT_MAX + 1 = %u (unsigned arithmetic wraps; this is defined)\n", wrapped);

    float one = 1.0f;
    uint32_t bits = 0;
    memcpy(&bits, &one, sizeof bits);
    printf("1.0f has the bits 0x%08" PRIx32 "\n", bits);
    return EXIT_SUCCESS;
}
```
`PRIx32` (from `<inttypes.h>`) is the correct printf format for a `uint32_t` in hexadecimal; `%08` pads with zeros to 8 digits. The bit pattern `0x3f800000` is the IEEE 754 single-precision encoding of 1.0, which every desktop CPU you will meet uses.

## Run it
In `lesson05`. gcc or clang:

**File: terminal**
```bash
gcc -std=c17 -Wall -Wextra -Wpedantic -o app main.c safe_int.c
```
Microsoft compiler:

**File: terminal**
```powershell
cl /nologo /std:c17 /W4 /D_CRT_SECURE_NO_WARNINGS /Fe:app.exe main.c safe_int.c
```
Run: macOS/Linux `./app`, Windows PowerShell `.\app`.

Expected output (typical):
```text
1 + 2 = 3
2147483647 + 1 = rejected (overflow)
-2147483648 + -1 = rejected (overflow)
46340 * 46340 = 2147395600
65536 * 32768 = rejected (overflow)
7 / 2 = 3
7 / 0 = rejected (division by zero)
-2147483648 / -1 = rejected (overflow)
UINT_MAX + 1 = 0 (unsigned arithmetic wraps; this is defined)
1.0f has the bits 0x3f800000
```

## How it works
`46340 * 46340` is the largest square that fits (it is 2,147,395,600; the next square, 46341 squared, is above `INT_MAX`), so it is accepted. `65536 * 32768` is exactly 2^31, one more than `INT_MAX`, so it is rejected. Every rejected case was caught *before* the operation that would have been undefined.

Unsigned arithmetic is different on purpose: the standard defines it as arithmetic modulo 2^N, so `UINT_MAX + 1u` is 0. That is why `hash_string` in lesson 02 can multiply freely. It is also why unsigned overflow is a *silent* bug: nothing warns you, so allocation sizes need the explicit checks you saw in `ivec_grow`.

Finally `memcpy` into a `uint32_t`: casting the pointer, `*(uint32_t *)&one`, would read a `float` object through an `unsigned` type, which breaks the strict-aliasing rule, and an optimiser may then reorder or drop the read. `memcpy` copies bytes and is always allowed; compilers turn a small fixed-size `memcpy` into a single register move, so it costs nothing.

**Misconception to drop:** "if it compiles without warnings and the output looks right, it is correct". Undefined behavior often produces exactly the answer you expected on your machine, with your compiler, at your optimisation level, and fails elsewhere. Testing cannot prove its absence; this is why the next lesson adds tools that *look for* it.

> **Why this, not that**
>
> | Way to avoid signed overflow | Good | Bad |
> |---|---|---|
> | Check before, with `INT_MAX - b` (this lesson) | portable C17, no tricks | easy to get the sign cases wrong: test the edges |
> | Widen to `long long` (as in `mul_int`) | simple for `int` operands | does not work for `long long` itself; needs the `_Static_assert` |
> | `__builtin_add_overflow(a, b, &r)` (gcc, clang) | one call, correct, fast | not standard C; MSVC has other names |
> | `ckd_add` from `<stdckdint.h>` | standard in C23 | needs a C23 compiler; this course is C17 |
> | Check after (`if (a + b < a)`) | looks natural | **wrong for signed**: the addition has already been undefined |
> | Compile with `-fwrapv` | makes signed overflow wrap, so the code is defined for gcc and clang | not portable, hides bugs, and still wrong for sizes |

## Try it
**Set up the exercise.** Create the folder `try05` next to `lesson05`, and in it the file `exercise.c` with the starter code below (the same file is in the repository at `source/c/201-hero-to-super-hero/phase-2-safety-and-tools/05-undefined-behavior/exercise/starter/exercise.c`). Windows PowerShell: `New-Item -ItemType Directory -Force -Path "$HOME/code101/c201/try05" | Out-Null; Set-Location "$HOME/code101/c201/try05"`. macOS/Linux: `mkdir -p "$HOME/code101/c201/try05"; cd "$HOME/code101/c201/try05"`. Open only `try05` in your editor.

**Rung 1, guided.** The starter defines `neg_int` and `abs_int` as stubs that always return `SAFE_OVERFLOW`. Implement `neg_int` (the one value that cannot be negated is `INT_MIN`) and `abs_int` (build it on `neg_int`). Expected output: `abs(5) = 5`, `abs(-5) = 5`, `abs(0) = 0`, `abs(-2147483648) = rejected`.

**File: `exercise.c` (starter)**
```c
#include <limits.h>
#include <stdio.h>
#include <stdlib.h>

typedef enum {
    SAFE_OK = 0,
    SAFE_OVERFLOW
} SafeStatus;

/* Negates value. -INT_MIN does not fit in an int, so that case must be rejected. */
static SafeStatus neg_int(int value, int *out) {
    /* TODO 1: reject INT_MIN; otherwise store -value in *out. */
    (void)value;
    (void)out;
    return SAFE_OVERFLOW;
}

/* Absolute value, built on neg_int. */
static SafeStatus abs_int(int value, int *out) {
    /* TODO 2: for a negative value return neg_int(value, out); otherwise store value. */
    (void)value;
    (void)out;
    return SAFE_OVERFLOW;
}

static void show(int value) {
    int answer = 0;
    if (abs_int(value, &answer) == SAFE_OK) {
        printf("abs(%d) = %d\n", value, answer);
    } else {
        printf("abs(%d) = rejected\n", value);
    }
}

int main(void) {
    show(5);
    show(-5);
    show(0);
    show(INT_MIN);
    return EXIT_SUCCESS;
}
```
Build in `try05`: `gcc -std=c17 -Wall -Wextra -Wpedantic -o exercise exercise.c` (Microsoft: `cl /nologo /std:c17 /W4 /D_CRT_SECURE_NO_WARNINGS /Fe:exercise.exe exercise.c`); run `./exercise` (Windows PowerShell: `.\exercise`). Before you edit, all four lines say `rejected`.

**Rung 2, change.** Add `sub_int` to `safe_int.c` and its prototype to the header, and add three `try_op` lines to `main.c`: `INT_MIN - 1`, `0 - INT_MIN` and `5 - 3`. Predict which are rejected before you run. (Careful: `a - b` overflows when `b < 0 && a > INT_MAX + b`, or `b > 0 && a < INT_MIN + b`.)

**Rung 3, stretch (no single answer).** Write `add_size(size_t a, size_t b, size_t *out)` for allocation sizes. Unsigned overflow is defined, so the *test* is easy (`a > SIZE_MAX - b`), but where in a real program would you call it, and which earlier lesson already had to do it by hand?

<details><summary>Solution (rung 1)</summary>

The two function bodies (file `exercise/solution/exercise.c`; everything else is the starter):

```c
static SafeStatus neg_int(int value, int *out) {
    if (value == INT_MIN) {
        return SAFE_OVERFLOW;
    }
    *out = -value;
    return SAFE_OK;
}

static SafeStatus abs_int(int value, int *out) {
    if (value < 0) {
        return neg_int(value, out);
    }
    *out = value;
    return SAFE_OK;
}
```
Expected output (typical):
```text
abs(5) = 5
abs(-5) = 5
abs(0) = 0
abs(-2147483648) = rejected
```
This is the bug behind the C library's `abs(INT_MIN)`: the result is undefined because `-INT_MIN` does not fit.

</details>

## Check yourself
1. Is `if (a + b < a)` a valid overflow check for signed `int`? <details><summary>Answer</summary>No. The addition already overflowed when the test runs, which is undefined behavior; the compiler may even delete the test.</details>
2. Why is `UINT_MAX + 1u` fine while `INT_MAX + 1` is not? <details><summary>Answer</summary>Unsigned arithmetic is defined to wrap modulo 2^N; signed overflow is undefined.</details>
3. Predict: what does `try_op("/", div_int, INT_MIN, -1)` print and why is it not `2147483648`? <details><summary>Answer</summary>`-2147483648 / -1 = rejected (overflow)`: the true result does not fit in an `int`.</details>
4. Why use `memcpy` rather than a pointer cast to read the bits of a `float`? <details><summary>Answer</summary>The cast violates the strict-aliasing rule (undefined); `memcpy` is always defined and compiles to the same single instruction.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| Typical message: `undefined reference to 'add_int'` | `safe_int.c` is missing from the build command | `gcc ... -o app main.c safe_int.c` |
| Typical gcc warning: `integer overflow in expression of type 'int' results in '-2147483648' [-Woverflow]` | You wrote a constant like `INT_MAX + 1` in the source | Use `add_int`, or a wider type |
| An overflow check works with `-O0` but "does nothing" with `-O2` | The check was written *after* the signed operation, so the compiler assumed it could not fire | Check before the operation |
| Compile error at a `_Static_assert` line | The compiler is too old or runs in an older C mode (C11 added `_Static_assert`) | gcc 11+ or clang with `-std=c17`; MSVC 2019 16.8+ with `/std:c17` |
| Output differs on a 16-bit or 64-bit-`int` system | The expected numbers assume a 32-bit `int` | Use `INT_MAX` in code and read the limits from `<limits.h>` |

## Best practice
Detect the problem before the operation, never after, and write the rule as a function with tests at the edges (`INT_MAX`, `INT_MIN`, `0`, `-1`). Source: SEI CERT C Coding Standard, INT32-C (ensure that operations on signed integers do not result in overflow) https://wiki.sei.cmu.edu/confluence/display/c/INT32-C.+Ensure+that+operations+on+signed+integers+do+not+result+in+overflow and cppreference on undefined behavior https://en.cppreference.com/w/c/language/behavior

## Going further
- The capstone [desktop client](../../../../capstones/desktop-c/tutorials/phase-1-setup/01-setup-and-window.md) has a `util.c` with counted allocation and bounds-checked text helpers; read how it treats sizes and compare it with `ivec_grow`.
- Lesson 06 runs a program that *does* contain undefined behavior under AddressSanitizer and UndefinedBehaviorSanitizer so you can see what the tools say.

## Summary
- You separated undefined, unspecified and implementation-defined behavior.
- You listed the common causes of UB and a safe habit for each.
- You wrote `add_int`, `mul_int` and `div_int` that reject overflow before it happens, and passed them to one function through a function pointer.
- You used `memcpy` to read a `float`'s bits and saw that unsigned arithmetic wraps by definition.

## Next lesson
06. Sanitizers and Valgrind: compile with AddressSanitizer and UBSan, run under Valgrind, and read the reports for a leak, an overflow, a use after free and more.

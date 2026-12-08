---
track: c
level: 201
phase: 2
phase_name: safety-and-tools
lesson: "04"
title: "Modules and opaque types"
time: "55-70 min"
prerequisites: ["c-201-03", "c-101-09"]
versions: { c_standard: "C17", gcc: "11 or newer (or clang, or MSVC 2019 16.8+)" }
verified: 2026-12-06 on Windows 11, gcc 16.2.0, CMake 4.3.1
source: source/c/201-hero-to-super-hero/phase-2-safety-and-tools/04-modules-and-opaque-types/
assets: []
---

# 04. Modules and opaque types


## What you will be able to do
By the end of this lesson you will be able to:
- split code into a module whose header is its contract and whose source file holds everything private;
- hide a struct behind a forward declaration (an opaque type) and explain what the compiler then forbids;
- design `create`/`destroy` pairs with a clear owner, and an error enum instead of a bare 0 or 1;
- decide when an opaque type is worth its price.

## Recap
1. What belongs in a header and what in a `.c` file (C 101 lesson 09)? <details><summary>Answer</summary>The header holds declarations other files need (types, function prototypes); the `.c` file holds the function bodies and anything private.</details>
2. How does `num_read_file` tell the caller who frees `*out_values`? <details><summary>Answer</summary>By a comment on the prototype: on success the caller owns it.</details>
3. Why is the `switch` in `num_status_text` written without a `default`? <details><summary>Answer</summary>So the compiler warns when a new enum value has no `case`.</details>

## Why it matters
A module is a promise: "use these functions and I will keep these rules". If callers can reach into your struct, every one of them becomes part of your implementation, and you cannot change a field without checking the whole program. C has no `private` keyword, but it has a way that the *compiler* enforces: declare the struct in the header without its fields. Libraries you will use (SDL's `SDL_Window`, `FILE` in the C library) do exactly this. The capstone [desktop client](../../../../capstones/desktop-c/README.md) is split into eleven small modules (`util`, `config`, `http`, `model`, `api`, `store`, `ui`, ...), each with a header that says what it offers.

## What you will build
An RPN (reverse Polish) calculator. `stack.h` and `stack.c` form a bounded stack of `double` whose struct is opaque; `main.c` uses only the functions. RPN writes `3 4 +` for 3 + 4: numbers go on the stack, an operator takes the top two and pushes the answer.

```mermaid
flowchart LR
    MAIN["main.c<br/>evaluate()"] -->|"includes"| H["stack.h<br/>the contract:<br/>typedef struct Stack Stack;<br/>functions, status enum"]
    C["stack.c<br/>struct Stack {...}<br/>malloc, free, checks"] -->|"includes and implements"| H
    MAIN -. "cannot see fields" .-> C
```

## Before you start
- Knowledge: lessons 01 to 03 done; C 101 lesson 09 (headers and several files).
- Tools (nothing new to install): a C17 compiler from [C 101 lesson 01, Step 2](../../101-zero-to-hero/phase-1-foundations/01-hello-c.md#step-2-install-a-c-compiler-and-cmake): gcc 11 or newer, or clang (any recent), or Microsoft `cl` (Visual Studio 2019 16.8 or newer). Check: `gcc --version` (macOS: `clang --version`; Windows route B, in Developer PowerShell for VS 2022: `cl`). Expected first line: `gcc (...) 14.2.0` or any version 11 or newer (MSYS2 starts it with `gcc.exe`), `Apple clang version ...`, or `Microsoft (R) C/C++ Optimizing Compiler Version 19...`. This lesson uses `isfinite` from `<math.h>`; if the Linux linker reports `undefined reference` to a math function, add `-lm` at the end of the gcc line.
- Time: 55 to 70 minutes for a first read, typing and the exercise.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/c/201-hero-to-super-hero/phase-2-safety-and-tools/04-modules-and-opaque-types/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- Working folder: `lesson04` under `$HOME/code101/c201`. Recovery: PowerShell `Set-Location "$HOME/code101/c201/lesson04"`; macOS/Linux `cd "$HOME/code101/c201/lesson04"`.

## Steps

### Step 1. Create the working folder
**File: terminal (Windows PowerShell)**
```powershell
New-Item -ItemType Directory -Force -Path "$HOME/code101/c201/lesson04" | Out-Null
Set-Location "$HOME/code101/c201/lesson04"
```

**File: terminal (macOS/Linux)**
```bash
mkdir -p "$HOME/code101/c201/lesson04"
cd "$HOME/code101/c201/lesson04"
```
Expected result: no output. The three files below go into this folder.

### Step 2. The header: the contract
Create `stack.h`. The line `typedef struct Stack Stack;` declares that a struct called `Stack` exists but does not say what is inside: an **incomplete type**. Outside `stack.c` the compiler knows only that a `Stack *` is a pointer to *something*. It will refuse `stack->size`, `sizeof(Stack)` and a variable `Stack s;`. That is what makes the type **opaque**.

**File: `stack.h`**
```c
#ifndef STACK_H
#define STACK_H

#include <stddef.h>

typedef struct Stack Stack;

typedef enum {
    STACK_OK = 0,
    STACK_ERR_EMPTY,
    STACK_ERR_FULL
} StackStatus;

Stack *stack_create(size_t max_size);
void stack_destroy(Stack *stack);
StackStatus stack_push(Stack *stack, double value);
StackStatus stack_pop(Stack *stack, double *out);
size_t stack_size(const Stack *stack);
const char *stack_status_text(StackStatus status);

#endif
```
Habits shown here: every public name starts with `stack_` (C has one global namespace, so the prefix is your namespace); the header includes only `<stddef.h>` for `size_t`; `const Stack *` on `stack_size` promises that the function only reads; the enum values start with the module name too.

### Step 3. The source file: everything private
Create `stack.c`. The struct is defined here and only here. `stack_create` returns `NULL` on failure and frees the first block if the second `malloc` fails: an object made of two blocks must never leak the first.

**File: `stack.c`**
```c
#include "stack.h"

#include <stdint.h>
#include <stdlib.h>

struct Stack {
    double *items;
    size_t size;
    size_t max_size;
};

Stack *stack_create(size_t max_size) {
    if (max_size == 0 || max_size > SIZE_MAX / sizeof(double)) {
        return NULL;
    }
    Stack *stack = malloc(sizeof *stack);
    if (stack == NULL) {
        return NULL;
    }
    stack->items = malloc(max_size * sizeof *stack->items);
    if (stack->items == NULL) {
        free(stack);
        return NULL;
    }
    stack->size = 0;
    stack->max_size = max_size;
    return stack;
}

void stack_destroy(Stack *stack) {
    if (stack == NULL) {
        return;
    }
    free(stack->items);
    free(stack);
}

StackStatus stack_push(Stack *stack, double value) {
    if (stack->size == stack->max_size) {
        return STACK_ERR_FULL;
    }
    stack->items[stack->size] = value;
    stack->size++;
    return STACK_OK;
}

StackStatus stack_pop(Stack *stack, double *out) {
    if (stack->size == 0) {
        return STACK_ERR_EMPTY;
    }
    stack->size--;
    *out = stack->items[stack->size];
    return STACK_OK;
}

size_t stack_size(const Stack *stack) {
    return stack->size;
}

const char *stack_status_text(StackStatus status) {
    switch (status) {
    case STACK_OK:
        return "ok";
    case STACK_ERR_EMPTY:
        return "stack is empty";
    case STACK_ERR_FULL:
        return "stack is full";
    }
    return "unknown status";
}
```
- The stack is **bounded** on purpose: `max_size` is chosen by the caller, so an input like `1 1 1 1 ...` cannot use unlimited memory. A full stack is an error the caller can handle (`STACK_ERR_FULL`), not a crash.
- `stack_destroy(NULL)` does nothing, like `free(NULL)`, so cleanup code does not need an `if`.
- The two `malloc` calls could be one (put the items in the same block), which is a good exercise in the capstone's style; two keep the code easy to read.

### Step 4. The program
Create `main.c`. `evaluate` is the only function that uses the stack. It returns `NULL` for success or a message string for failure (the strings are literals, so nobody frees them). Look for the pattern of lesson 03 again: one `error` variable, `break` out of the loop on the first problem, **one** `stack_destroy` after the loop.

**Predict before you run:** for each of the six demo lines, is the result a number or an error, and what is the error text? (`2 3` leaves two numbers on the stack; `4 x +` has a token that is neither an operator nor a number.)

**File: `main.c`**
```c
#include <math.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

#include "stack.h"

#define EXPRESSION_SIZE 128
#define STACK_LIMIT 16

/* Evaluates a space-separated expression such as "3 4 +". Returns NULL on success
   and stores the answer in *result; otherwise returns a message that describes the problem. */
static const char *evaluate(const char *expression, double *result) {
    if (strlen(expression) >= EXPRESSION_SIZE) {
        return "expression too long";
    }
    char buffer[EXPRESSION_SIZE];
    snprintf(buffer, sizeof buffer, "%s", expression);

    Stack *stack = stack_create(STACK_LIMIT);
    if (stack == NULL) {
        return "out of memory";
    }

    const char *error = NULL;
    for (char *token = strtok(buffer, " "); token != NULL && error == NULL; token = strtok(NULL, " ")) {
        if (strlen(token) == 1 && strchr("+-*/", token[0]) != NULL) {
            double right = 0.0;
            double left = 0.0;
            if (stack_pop(stack, &right) != STACK_OK || stack_pop(stack, &left) != STACK_OK) {
                error = "not enough numbers";
                break;
            }
            if (token[0] == '/' && right == 0.0) {
                error = "division by zero";
                break;
            }
            double answer = 0.0;
            switch (token[0]) {
            case '+':
                answer = left + right;
                break;
            case '-':
                answer = left - right;
                break;
            case '*':
                answer = left * right;
                break;
            default:
                answer = left / right;
                break;
            }
            StackStatus status = stack_push(stack, answer);
            if (status != STACK_OK) {
                error = stack_status_text(status);
            }
        } else {
            char *end = NULL;
            double value = strtod(token, &end);
            if (*end != '\0' || !isfinite(value)) {
                error = "bad token";
                break;
            }
            StackStatus status = stack_push(stack, value);
            if (status != STACK_OK) {
                error = stack_status_text(status);
            }
        }
    }

    if (error == NULL) {
        if (stack_size(stack) != 1) {
            error = "expression must leave exactly one number";
        } else if (stack_pop(stack, result) != STACK_OK) {
            error = "internal error";
        }
    }
    stack_destroy(stack);
    return error;
}

int main(int argc, char **argv) {
    static const char *const demos[] = {
        "3 4 +",
        "5 1 2 + 4 * + 3 -",
        "2 0 /",
        "1 +",
        "2 3",
        "4 x +",
    };

    if (argc > 1) {
        double result = 0.0;
        const char *error = evaluate(argv[1], &result);
        if (error != NULL) {
            fprintf(stderr, "error: %s\n", error);
            return EXIT_FAILURE;
        }
        printf("%g\n", result);
        return EXIT_SUCCESS;
    }

    for (size_t i = 0; i < sizeof demos / sizeof demos[0]; i++) {
        double result = 0.0;
        const char *error = evaluate(demos[i], &result);
        if (error == NULL) {
            printf("%s = %g\n", demos[i], result);
        } else {
            printf("%s -> error: %s\n", demos[i], error);
        }
    }
    return EXIT_SUCCESS;
}
```
Notes: the input is copied into `buffer` because `strtok` writes into the string it splits and `expression` may be a literal; the length is checked first, so `snprintf` never truncates silently. `strtod` converts text to `double`; `*end != '\0'` rejects trailing junk, and `isfinite` rejects `nan` and `inf`, which `strtod` would otherwise accept. A one-character token that is not an operator (like `x`) goes down the number branch and fails there.

## Run it
In `lesson04`. gcc or clang:

**File: terminal**
```bash
gcc -std=c17 -Wall -Wextra -Wpedantic -o app main.c stack.c
```
Microsoft compiler:

**File: terminal**
```powershell
cl /nologo /std:c17 /W4 /D_CRT_SECURE_NO_WARNINGS /Fe:app.exe main.c stack.c
```
Run: macOS/Linux `./app`, Windows PowerShell `.\app`. Also try your own expression: macOS/Linux `./app "2 3 4 * +"` (prints `14`); Windows PowerShell `.\app "2 3 4 * +"`.

Expected output of the plain run (typical):
```text
3 4 + = 7
5 1 2 + 4 * + 3 - = 14
2 0 / -> error: division by zero
1 + -> error: not enough numbers
2 3 -> error: expression must leave exactly one number
4 x + -> error: bad token
```

## How it works
Trace `5 1 2 + 4 * + 3 -`: the stack grows `5`, `5 1`, `5 1 2`; `+` pops 2 and 1 and pushes 3 (`5 3`); `4` gives `5 3 4`; `*` gives `5 12`; `+` gives `17`; `3` gives `17 3`; `-` gives `14`.

Now **break the wall on purpose** (do this once, then undo it): in `main.c` add the line `printf("%zu\n", stack->size);` inside `evaluate`, after the `stack_create` check, save, and build again with the command from "Run it". The compiler stops. Typical message from gcc: `error: invalid use of incomplete typedef 'Stack'`; from `cl`: error C2037 about an undefined struct. That error *is* the feature: nobody outside `stack.c` can depend on the fields, so you may change them tomorrow (grow the array, add a field) without touching any caller.

**Misconception to drop:** "opaque means secret". The pointer is visible and can be passed around freely; only the layout is hidden. And "hiding" does not stop a determined programmer from casting memory, it stops *accidents* and accidental dependencies, which is the real cost in big programs.

> **Why this, not that**
>
> | | Opaque type (this lesson) | Visible struct (lesson 01) | Caller provides storage |
> |---|---|---|---|
> | Callers can read fields | no | yes | yes, if the struct is public |
> | Change the layout later | yes, only `stack.c` changes | every user must be rebuilt and checked | same as visible |
> | Cost | one extra `malloc`, no stack variables, calls cannot be inlined across files | none | caller needs `sizeof` and an `init` function |
> | Typical use | handles to resources: windows, files, connections, big objects | small plain data: points, records | performance-critical or embedded code with no heap |
>
> Use an opaque type when the object owns resources or its layout will change. Keep a plain visible struct for small data you copy around (`Dot`, `Score`). A header that only *looks* private (a comment "do not touch") is not a contract.

## Try it
**Set up the exercise.** Create the folder `try04` next to `lesson04`, and in it the three files `counter.h`, `counter.c` and `main.c` with the starter code below (the same files are in the repository under `source/c/201-hero-to-super-hero/phase-2-safety-and-tools/04-modules-and-opaque-types/exercise/starter/`). Windows PowerShell: `New-Item -ItemType Directory -Force -Path "$HOME/code101/c201/try04" | Out-Null; Set-Location "$HOME/code101/c201/try04"`. macOS/Linux: `mkdir -p "$HOME/code101/c201/try04"; cd "$HOME/code101/c201/try04"`. Open only `try04` in your editor.

**Rung 1, guided.** `counter.h` already hides `struct Counter`. In `counter.c` the struct is missing and every function is a stub. Define the struct (a `long total` and a `size_t calls`), then implement the six functions. `counter_add` must not overflow: when the sum would be above `LONG_MAX` or below `LONG_MIN`, stop at that limit instead. Expected output once it works: `total: 12`, `calls: 3`, `saturated: yes`.

**File: `counter.h` (starter, and also the solution)**
```c
#ifndef COUNTER_H
#define COUNTER_H

#include <stddef.h>

typedef struct Counter Counter;

Counter *counter_create(void);
void counter_destroy(Counter *counter);
void counter_add(Counter *counter, long amount);
long counter_total(const Counter *counter);
size_t counter_calls(const Counter *counter);

#endif
```

**File: `counter.c` (starter)**
```c
#include "counter.h"

#include <limits.h>
#include <stdlib.h>

/* TODO 1: define struct Counter here with a long total and a size_t calls. */

Counter *counter_create(void) {
    /* TODO 2: allocate a zeroed Counter (calloc) and return it. */
    return NULL;
}

void counter_destroy(Counter *counter) {
    /* TODO 3: free it. Accept NULL. */
    (void)counter;
}

void counter_add(Counter *counter, long amount) {
    /* TODO 4: add amount to the total, but never overflow: if the sum would pass LONG_MAX
       or go below LONG_MIN, stop at that limit instead. Count every call. */
    (void)counter;
    (void)amount;
}

long counter_total(const Counter *counter) {
    /* TODO 5: return the total. */
    (void)counter;
    return 0;
}

size_t counter_calls(const Counter *counter) {
    /* TODO 6: return how many times counter_add was called. */
    (void)counter;
    return 0;
}
```

**File: `main.c` (starter, and also the solution)**
```c
#include <limits.h>
#include <stdio.h>
#include <stdlib.h>

#include "counter.h"

int main(void) {
    Counter *counter = counter_create();
    if (counter == NULL) {
        fprintf(stderr, "could not create counter\n");
        return EXIT_FAILURE;
    }

    counter_add(counter, 5);
    counter_add(counter, 10);
    counter_add(counter, -3);
    printf("total: %ld\n", counter_total(counter));
    printf("calls: %zu\n", counter_calls(counter));

    counter_add(counter, LONG_MAX);
    printf("saturated: %s\n", counter_total(counter) == LONG_MAX ? "yes" : "no");

    counter_destroy(counter);
    return EXIT_SUCCESS;
}
```
Build in `try04`: `gcc -std=c17 -Wall -Wextra -Wpedantic -o exercise main.c counter.c` (Microsoft: `cl /nologo /std:c17 /W4 /D_CRT_SECURE_NO_WARNINGS /Fe:exercise.exe main.c counter.c`); run `./exercise` (Windows PowerShell: `.\exercise`). Before you edit it prints `could not create counter` on the error stream and stops.

**Rung 2, change.** Add `void counter_reset(Counter *counter)` to the header and the source, call it from `main.c`, and print `calls: 0` afterwards. Notice that `main.c` is the only caller you had to touch.

**Rung 3, stretch (no single answer).** A caller might want to supply its own allocator (an arena, a counting allocator, or `NULL` meaning "the default"). Sketch the new signature of `counter_create` and say which functions must remember the allocator and why `counter_destroy` becomes harder. (This level does not teach allocator design; reason about the signatures only.)

<details><summary>Solution (rung 1)</summary>

`counter.h` and `main.c` stay as shown. The solution `counter.c` is (file `exercise/solution/counter.c`):

```c
#include "counter.h"

#include <limits.h>
#include <stdlib.h>

struct Counter {
    long total;
    size_t calls;
};

Counter *counter_create(void) {
    return calloc(1, sizeof(Counter));
}

void counter_destroy(Counter *counter) {
    free(counter);
}

void counter_add(Counter *counter, long amount) {
    if (amount > 0 && counter->total > LONG_MAX - amount) {
        counter->total = LONG_MAX;
    } else if (amount < 0 && counter->total < LONG_MIN - amount) {
        counter->total = LONG_MIN;
    } else {
        counter->total += amount;
    }
    counter->calls++;
}

long counter_total(const Counter *counter) {
    return counter->total;
}

size_t counter_calls(const Counter *counter) {
    return counter->calls;
}
```
Expected output (typical):
```text
total: 12
calls: 3
saturated: yes
```
The test `counter->total > LONG_MAX - amount` moves the addition to the other side of the comparison, so nothing ever overflows. `calloc(1, sizeof(Counter))` returns zeroed memory, so both fields start at 0, and `sizeof(Counter)` is allowed here because the struct is complete in this file.

</details>

## Check yourself
1. What exactly does the compiler refuse after `typedef struct Stack Stack;` alone? <details><summary>Answer</summary>Anything that needs the layout: field access, `sizeof(Stack)`, declaring a `Stack` variable, copying a `Stack` by value.</details>
2. Why does `stack_create` call `free(stack)` when the second `malloc` fails? <details><summary>Answer</summary>The first block would otherwise leak: the caller only receives `NULL` and has nothing to free.</details>
3. Predict: what does `./app "1 2"` print, and on which stream? <details><summary>Answer</summary>`error: expression must leave exactly one number` on the error stream, with exit status 1.</details>
4. Name one cost of an opaque type. <details><summary>Answer</summary>Every object is heap-allocated through the module, so there are no plain stack variables and no inlining across files; a handle must be created and destroyed.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| Typical gcc message: `invalid use of incomplete typedef 'Stack'` | A file other than `stack.c` uses a field or `sizeof(Stack)` | Add a function to `stack.h` instead; that is the design |
| Typical message: `undefined reference to 'stack_create'` | `stack.c` is missing from the build command | `gcc ... main.c stack.c` |
| Typical gcc message: `error: unknown type name 'Stack'` | `stack.h` is not included, or the include guard macro name was mistyped | Include it; the guard (`STACK_H`) must be the same in `#ifndef` and `#define` |
| Crash after `stack_destroy` | The pointer was used again (a dangling pointer) | Set it to `NULL` after destroy if it is long-lived, or end its scope |
| `expression must leave exactly one number` for `3 +4` | Tokens are separated by spaces, so `+4` is the number 4, not an operator followed by 4 | Write `3 4 +` |

## Best practice
Make the header the whole contract: opaque handle, one `create`/`destroy` pair per resource, `const` for read-only access, a status enum for errors, and a comment for who owns what. Source: cppreference, struct declaration and incomplete types https://en.cppreference.com/w/c/language/struct and the SEI CERT C Coding Standard https://wiki.sei.cmu.edu/confluence/display/c/SEI+CERT+C+Coding+Standard

## Going further
- Read the header `util.h` and its source in [desktop-c chapter 01](../../../../capstones/desktop-c/tutorials/phase-1-setup/01-setup-and-window.md) and ask of each function: is this part of the contract, or should it be `static`?
- Lesson 07 tests a module through its public functions only; lesson 11 gives the project an opaque `DotPad`.

## Summary
- You split a program into a header (contract) and a source file (private details).
- You hid a struct with a forward declaration and saw the compiler enforce the wall.
- You paired `create` and `destroy`, returned an enum for errors and freed both blocks on the failure path.
- You compared opaque, visible and caller-provided storage.

## Next lesson
05. Undefined behavior: what the C standard leaves open, the ten common causes, and how to write code that cannot hit the arithmetic ones.

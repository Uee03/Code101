---
track: c
level: 201
phase: 3
phase_name: desktop
lesson: "11"
title: "Project: Dot Pad, a desktop drawing program"
time: "100-130 min (two sittings, break after Step 7)"
prerequisites: ["c-201-03", "c-201-04", "c-201-07", "c-201-09", "c-201-10"]
versions: { c_standard: "C17", cmake: "3.21 or newer", git: "2.x", vcpkg: "manifest mode", sdl3: "vcpkg port (3.2 or newer)" }
verified: 2026-12-07 on Windows 11, gcc 16.2.0, CMake 4.3.1
source: source/c/201-hero-to-super-hero/phase-3-desktop/11-project-dot-pad/
assets: []
---

# 11. Project: Dot Pad, a desktop drawing program


## What you will be able to do
By the end of this lesson you will be able to:
- assemble one program from an opaque model module, a versioned binary file format, a test suite and an SDL3 event loop;
- keep file loading all-or-nothing, so a damaged file can never half-replace the user's drawing;
- run the tests with `ctest`, build with the AddressSanitizer preset, and run a static analyser on the model;
- check the finished program against a short quality list (limits, errors, accessibility, tests, tools).

## Recap
A mixed review of phase 1 to 3. Answer before you read on.
1. Why do `str_to_int` and `add_int` write their result through a pointer instead of returning it? <details><summary>Answer</summary>The return value says whether the answer is valid, so a legitimate value such as 0 or -1 never has to double as an error.</details>
2. A file says it holds 4,000,000,000 records. Which check protects the program, and in which order relative to the allocation? <details><summary>Answer</summary>`declared > DOTPAD_MAX_DOTS`, checked before the allocation (lesson 09).</details>
3. Why does the event loop call `SDL_WaitEvent` instead of looping on `SDL_PollEvent` alone? <details><summary>Answer</summary>It sleeps while nothing happens, so an idle program uses almost no processor (lesson 10).</details>
4. Which tool finds an uninitialised read: AddressSanitizer or Valgrind? <details><summary>Answer</summary>Valgrind (lesson 06).</details>

## Why it matters
Each earlier lesson taught one technique on a toy. A real program needs them *together*, and the interesting problems appear at the joins: the file reader must not corrupt the model, the model must not know about the window, the tests must run without a window, and the build must offer a sanitizer without changing the source. This lesson is where you practise that. It is also the size of program for which the capstone [desktop client](../../../../capstones/desktop-c/README.md) takes over: the same shape (a model module, a thin event loop, tests, a sanitizer preset) with HTTP, JSON and sign-in added.

## What you will build
**Dot Pad**: the dot board of lesson 10 with a proper model (`DotPad`, an opaque type with a growing array), **S** to save and **L** to load a versioned binary file `dotpad.dpad`, error messages shown in words in the window, a test suite of 50 checks that runs without SDL, and CMake presets `default` and `asan`.

**Diagram 1: Dot Pad structure.** Open [diagrams/201-11-dotpad-structure.drawio](../../diagrams/201-11-dotpad-structure.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it:
- Top box, **CMake targets**: `dotpad` (the SDL3 program) and `test_dotpad` (the tests) are programs; both **link** the static library `dotpad_core`; only `dotpad` links `SDL3::SDL3`, which vcpkg builds. `CTest` **runs** `test_dotpad`.
- Middle box, **Source files**: `src/dotpad.h` is the contract (opaque `DotPad`, status enum). `src/dotpad.c` **implements** it; `src/app.c` and `tests/test_dotpad.c` only **include** it, so both see public functions only. `tests/minitest.h` is the test harness.
- Each target **compiles** the `.c` file below it: `dotpad_core` compiles `src/dotpad.c` (no SDL), `dotpad` compiles `src/app.c`, `test_dotpad` compiles `tests/test_dotpad.c`.
- Bottom: `src/dotpad.c` **reads and writes** the file `dotpad.dpad`; nothing else touches it.
- Colours: green target, blue `.c` file, yellow header, grey dashed outside the sources. Dashed arrow: links against.

## Before you start
- Knowledge: lessons 03, 04, 07, 09 and 10 done (this lesson reuses their ideas).
- Tools: the same as lesson 10, installed once in [lesson 10, Step 1](10-window-and-event-loop-sdl3.md#step-1-install-the-helper-packages-and-vcpkg-once) and in its Before you start table: a C compiler (Windows: Microsoft C++ from Build Tools for Visual Studio 2019 16.8 or newer, in **Developer PowerShell for VS 2022**; macOS: Apple clang; Linux: gcc 11 or newer), **CMake 3.21 or newer** (checked with 4.3.1) with its test runner **CTest**, **Git** 2.x, **vcpkg** with `VCPKG_ROOT` set, and the vcpkg port **SDL3** 3.2.0 or newer (installed by the build). Check them now:

  **File: terminal (Windows, Developer PowerShell for VS 2022)**
  ```powershell
  cl
  cmake --version
  ctest --version
  git --version
  & "$env:VCPKG_ROOT\vcpkg.exe" version
  ```
  **File: terminal (Linux, macOS)**
  ```bash
  cc --version
  cmake --version
  ctest --version
  git --version
  "$VCPKG_ROOT/vcpkg" version
  ```
  Expected: `cl` prints `Microsoft (R) C/C++ Optimizing Compiler Version 19...` (Linux and macOS: `cc --version` prints gcc or Apple clang); `cmake --version` prints `cmake version 3.21.0` or higher; `ctest --version` prints `ctest version 3.21.0` or higher; `git --version` prints `git version 2.`; the vcpkg line starts `vcpkg package management program version`. Anything missing: install it as in lesson 10 and check again.
- Optional tools, used in Steps 11 and 12: the AddressSanitizer for the `asan` preset (gcc or clang on Linux and macOS, as in lesson 06; Windows MSVC: the **C++ AddressSanitizer** component, see lesson 06's table), and `clang-tidy` and `cppcheck` as installed in lesson 08. Without them the steps that name them are skipped; everything else works.
- Time: 100 to 130 minutes in two sittings. **Break point: after Step 7**, when the model and its tests are typed and pass without any window or library.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/c/201-hero-to-super-hero/phase-3-desktop/11-project-dot-pad/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- Working folder: `dotpad` under `$HOME/code101/c201`, with `src` and `tests` inside. Recovery: PowerShell `Set-Location "$HOME/code101/c201/dotpad"`; macOS/Linux `cd "$HOME/code101/c201/dotpad"`.

## Steps

### Step 1. Create the working folder
**File: terminal (Windows PowerShell)**
```powershell
New-Item -ItemType Directory -Force -Path "$HOME/code101/c201/dotpad/src", "$HOME/code101/c201/dotpad/tests" | Out-Null
Set-Location "$HOME/code101/c201/dotpad"
```

**File: terminal (macOS/Linux)**
```bash
mkdir -p "$HOME/code101/c201/dotpad/src" "$HOME/code101/c201/dotpad/tests"
cd "$HOME/code101/c201/dotpad"
```
Expected result: no output. Open only `dotpad` in your editor. If `VCPKG_ROOT` is not set in this terminal, set it now (you need it from Step 10 on): Windows PowerShell `$env:VCPKG_ROOT = "$HOME\vcpkg"`; Linux/macOS `export VCPKG_ROOT="$HOME/vcpkg"`.

### Step 2. The requirements and the file format
Write the contract before the code. Every line below becomes a check or a test.

| Requirement | How it is met |
|---|---|
| Up to 10,000 dots, never more | `DOTPAD_MAX_DOTS`; `dotpad_add` returns `DOTPAD_ERR_FULL` |
| A dot must be inside the pad | `dotpad_add` returns `DOTPAD_ERR_OUTSIDE`; coordinates are also at most `DOTPAD_MAX_COORD` (100,000) |
| The cursor never leaves the pad | `clamp_cursor` after every move and resize |
| Saving writes a versioned binary file | format below, field by field, little-endian |
| Loading never trusts the file | magic, version, count limit, exact length, no trailing data, coordinate range |
| A failed load changes nothing | build a fresh array, swap it in only at the end |
| Every error is a status the user can read | `DotPadStatus` and `dotpad_status_text`, shown in the window |
| Usable without a mouse, readable at high contrast | keys for every action, `c` toggles contrast (lesson 10) |
| Testable without a window | the model does not include SDL; tests link only `dotpad_core` |

File format, version 1 (the same style as lesson 09):

| Offset | Size | Field | Notes |
|---|---|---|---|
| 0 | 4 | magic | the bytes `D P A D` |
| 4 | 2 | version | 1 |
| 6 | 4 | count | at most 10,000 |
| 10 | 8 each | dots | x as 4 bytes, y as 4 bytes, both unsigned, at most 100,000 |

### Step 3. The public interface: `src/dotpad.h`
`DotPad` is opaque (lesson 04); `Dot` is a small plain struct that callers copy around, so it stays visible. The comment on `dotpad_load` states the all-or-nothing rule as part of the contract.

**File: `src/dotpad.h`**
```c
#ifndef DOTPAD_H
#define DOTPAD_H

#include <stdbool.h>
#include <stddef.h>

#define DOTPAD_MAX_DOTS 10000
#define DOTPAD_MAX_COORD 100000
#define DOTPAD_STEP 20

typedef struct DotPad DotPad;

typedef struct {
    int x;
    int y;
} Dot;

typedef enum {
    DOTPAD_OK = 0,
    DOTPAD_ERR_NOMEM,
    DOTPAD_ERR_FULL,
    DOTPAD_ERR_OUTSIDE,
    DOTPAD_ERR_EMPTY,
    DOTPAD_ERR_OPEN,
    DOTPAD_ERR_IO,
    DOTPAD_ERR_MAGIC,
    DOTPAD_ERR_VERSION,
    DOTPAD_ERR_TOO_MANY,
    DOTPAD_ERR_TRUNCATED,
    DOTPAD_ERR_TRAILING,
    DOTPAD_ERR_RANGE
} DotPadStatus;

DotPad *dotpad_create(int width, int height);
void dotpad_destroy(DotPad *pad);
void dotpad_resize(DotPad *pad, int width, int height);

void dotpad_move_cursor(DotPad *pad, int steps_x, int steps_y);
void dotpad_cursor(const DotPad *pad, int *x, int *y);

size_t dotpad_count(const DotPad *pad);
bool dotpad_get(const DotPad *pad, size_t index, Dot *out);
DotPadStatus dotpad_add(DotPad *pad, int x, int y);
DotPadStatus dotpad_add_at_cursor(DotPad *pad);
DotPadStatus dotpad_remove_last(DotPad *pad);

DotPadStatus dotpad_save(const DotPad *pad, const char *path);
/* Replaces the dots only when the whole file is valid; on any error the pad is unchanged. */
DotPadStatus dotpad_load(DotPad *pad, const char *path);

const char *dotpad_status_text(DotPadStatus status);

#endif
```

### Step 4. The implementation: `src/dotpad.c`
Create `src/dotpad.c`. Look for the earlier lessons while you type: the growing array of lesson 01 (`reserve`), the status enums and `goto` exit of lesson 03, the opaque struct of lesson 04, the checked arithmetic of lesson 05, and the byte helpers and the validating reader of lesson 09. The table in "How it works" lists them.

**File: `src/dotpad.c`**
```c
#include "dotpad.h"

#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

enum {
    FORMAT_VERSION = 1,
    HEADER_SIZE = 10,
    RECORD_SIZE = 8
};

static const unsigned char MAGIC[4] = {'D', 'P', 'A', 'D'};

struct DotPad {
    Dot *dots;
    size_t count;
    size_t capacity;
    int width;
    int height;
    int cursor_x;
    int cursor_y;
};

static void put_u16(unsigned char *p, uint16_t value) {
    p[0] = (unsigned char)(value & 0xFFu);
    p[1] = (unsigned char)(value >> 8);
}

static void put_u32(unsigned char *p, uint32_t value) {
    p[0] = (unsigned char)(value & 0xFFu);
    p[1] = (unsigned char)((value >> 8) & 0xFFu);
    p[2] = (unsigned char)((value >> 16) & 0xFFu);
    p[3] = (unsigned char)((value >> 24) & 0xFFu);
}

static uint16_t get_u16(const unsigned char *p) {
    return (uint16_t)((unsigned)p[0] | ((unsigned)p[1] << 8));
}

static uint32_t get_u32(const unsigned char *p) {
    return (uint32_t)p[0] | ((uint32_t)p[1] << 8) | ((uint32_t)p[2] << 16) | ((uint32_t)p[3] << 24);
}

static int clamp(int value, int low, int high) {
    if (value < low) {
        return low;
    }
    if (value > high) {
        return high;
    }
    return value;
}

static void clamp_cursor(DotPad *pad) {
    pad->cursor_x = clamp(pad->cursor_x, 0, pad->width - 1);
    pad->cursor_y = clamp(pad->cursor_y, 0, pad->height - 1);
}

DotPad *dotpad_create(int width, int height) {
    DotPad *pad = malloc(sizeof *pad);
    if (pad == NULL) {
        return NULL;
    }
    pad->dots = NULL;
    pad->count = 0;
    pad->capacity = 0;
    pad->width = width < 1 ? 1 : width;
    pad->height = height < 1 ? 1 : height;
    pad->cursor_x = pad->width / 2;
    pad->cursor_y = pad->height / 2;
    return pad;
}

void dotpad_destroy(DotPad *pad) {
    if (pad == NULL) {
        return;
    }
    free(pad->dots);
    free(pad);
}

void dotpad_resize(DotPad *pad, int width, int height) {
    pad->width = width < 1 ? 1 : width;
    pad->height = height < 1 ? 1 : height;
    clamp_cursor(pad);
}

void dotpad_move_cursor(DotPad *pad, int steps_x, int steps_y) {
    steps_x = clamp(steps_x, -1000, 1000);
    steps_y = clamp(steps_y, -1000, 1000);
    pad->cursor_x += steps_x * DOTPAD_STEP;
    pad->cursor_y += steps_y * DOTPAD_STEP;
    clamp_cursor(pad);
}

void dotpad_cursor(const DotPad *pad, int *x, int *y) {
    *x = pad->cursor_x;
    *y = pad->cursor_y;
}

size_t dotpad_count(const DotPad *pad) {
    return pad->count;
}

bool dotpad_get(const DotPad *pad, size_t index, Dot *out) {
    if (index >= pad->count) {
        return false;
    }
    *out = pad->dots[index];
    return true;
}

/* The limit DOTPAD_MAX_DOTS keeps every size below small multiples of 10000, so nothing here can overflow. */
static bool reserve(DotPad *pad, size_t needed) {
    if (needed <= pad->capacity) {
        return true;
    }
    if (needed > DOTPAD_MAX_DOTS) {
        return false;
    }
    size_t new_capacity = pad->capacity == 0 ? 16 : pad->capacity * 2;
    if (new_capacity < needed) {
        new_capacity = needed;
    }
    if (new_capacity > DOTPAD_MAX_DOTS) {
        new_capacity = DOTPAD_MAX_DOTS;
    }
    Dot *bigger = realloc(pad->dots, new_capacity * sizeof *bigger);
    if (bigger == NULL) {
        return false;
    }
    pad->dots = bigger;
    pad->capacity = new_capacity;
    return true;
}

DotPadStatus dotpad_add(DotPad *pad, int x, int y) {
    if (x < 0 || y < 0 || x >= pad->width || y >= pad->height || x > DOTPAD_MAX_COORD || y > DOTPAD_MAX_COORD) {
        return DOTPAD_ERR_OUTSIDE;
    }
    if (pad->count >= DOTPAD_MAX_DOTS) {
        return DOTPAD_ERR_FULL;
    }
    if (!reserve(pad, pad->count + 1)) {
        return DOTPAD_ERR_NOMEM;
    }
    pad->dots[pad->count].x = x;
    pad->dots[pad->count].y = y;
    pad->count++;
    return DOTPAD_OK;
}

DotPadStatus dotpad_add_at_cursor(DotPad *pad) {
    return dotpad_add(pad, pad->cursor_x, pad->cursor_y);
}

DotPadStatus dotpad_remove_last(DotPad *pad) {
    if (pad->count == 0) {
        return DOTPAD_ERR_EMPTY;
    }
    pad->count--;
    return DOTPAD_OK;
}

DotPadStatus dotpad_save(const DotPad *pad, const char *path) {
    FILE *out = fopen(path, "wb");
    if (out == NULL) {
        return DOTPAD_ERR_OPEN;
    }

    DotPadStatus status = DOTPAD_OK;
    unsigned char header[HEADER_SIZE];
    memcpy(header, MAGIC, sizeof MAGIC);
    put_u16(header + 4, FORMAT_VERSION);
    put_u32(header + 6, (uint32_t)pad->count);
    if (fwrite(header, 1, sizeof header, out) != sizeof header) {
        status = DOTPAD_ERR_IO;
    }
    for (size_t i = 0; i < pad->count && status == DOTPAD_OK; i++) {
        unsigned char record[RECORD_SIZE];
        put_u32(record, (uint32_t)pad->dots[i].x);
        put_u32(record + 4, (uint32_t)pad->dots[i].y);
        if (fwrite(record, 1, sizeof record, out) != sizeof record) {
            status = DOTPAD_ERR_IO;
        }
    }
    if (fclose(out) != 0 && status == DOTPAD_OK) {
        status = DOTPAD_ERR_IO;
    }
    return status;
}

DotPadStatus dotpad_load(DotPad *pad, const char *path) {
    FILE *in = fopen(path, "rb");
    if (in == NULL) {
        return DOTPAD_ERR_OPEN;
    }

    DotPadStatus status = DOTPAD_OK;
    Dot *fresh = NULL;
    size_t count = 0;
    uint32_t declared = 0;
    unsigned char header[HEADER_SIZE];

    if (fread(header, 1, sizeof header, in) != sizeof header) {
        status = DOTPAD_ERR_TRUNCATED;
        goto done;
    }
    if (memcmp(header, MAGIC, sizeof MAGIC) != 0) {
        status = DOTPAD_ERR_MAGIC;
        goto done;
    }
    if (get_u16(header + 4) != FORMAT_VERSION) {
        status = DOTPAD_ERR_VERSION;
        goto done;
    }
    declared = get_u32(header + 6);
    if (declared > DOTPAD_MAX_DOTS) {
        status = DOTPAD_ERR_TOO_MANY;
        goto done;
    }
    count = declared;
    fresh = malloc((count == 0 ? 1 : count) * sizeof *fresh);
    if (fresh == NULL) {
        status = DOTPAD_ERR_NOMEM;
        goto done;
    }

    for (size_t i = 0; i < count; i++) {
        unsigned char record[RECORD_SIZE];
        if (fread(record, 1, sizeof record, in) != sizeof record) {
            status = DOTPAD_ERR_TRUNCATED;
            goto done;
        }
        uint32_t x = get_u32(record);
        uint32_t y = get_u32(record + 4);
        if (x > DOTPAD_MAX_COORD || y > DOTPAD_MAX_COORD) {
            status = DOTPAD_ERR_RANGE;
            goto done;
        }
        fresh[i].x = (int)x;
        fresh[i].y = (int)y;
    }
    if (fgetc(in) != EOF) {
        status = DOTPAD_ERR_TRAILING;
    }

done:
    fclose(in);
    if (status != DOTPAD_OK) {
        free(fresh);
        return status;
    }
    free(pad->dots);
    pad->dots = fresh;
    pad->count = count;
    pad->capacity = count == 0 ? 1 : count;
    return DOTPAD_OK;
}

const char *dotpad_status_text(DotPadStatus status) {
    switch (status) {
    case DOTPAD_OK:
        return "ok";
    case DOTPAD_ERR_NOMEM:
        return "out of memory";
    case DOTPAD_ERR_FULL:
        return "the pad is full";
    case DOTPAD_ERR_OUTSIDE:
        return "outside the pad";
    case DOTPAD_ERR_EMPTY:
        return "nothing to remove";
    case DOTPAD_ERR_OPEN:
        return "cannot open the file";
    case DOTPAD_ERR_IO:
        return "read or write error";
    case DOTPAD_ERR_MAGIC:
        return "not a dot pad file";
    case DOTPAD_ERR_VERSION:
        return "unsupported file version";
    case DOTPAD_ERR_TOO_MANY:
        return "too many dots in the file";
    case DOTPAD_ERR_TRUNCATED:
        return "the file is truncated";
    case DOTPAD_ERR_TRAILING:
        return "unexpected data after the last dot";
    case DOTPAD_ERR_RANGE:
        return "a dot is outside the allowed range";
    }
    return "unknown status";
}
```
Points to notice:
- **All-or-nothing load.** `fresh` is a private array. Only after every check has passed does the code free the old array and install `fresh` (after `done:`). Every `goto done` before that leaves `pad` untouched. This is the same single-exit shape as lesson 03.
- **Validation before use.** The count is checked before the `malloc`; each coordinate is checked before it becomes an `int` (`(int)x` is safe because `x <= 100000`).
- **Bounded growth.** `reserve` doubles up to the limit (lesson 01) and never asks for more than `DOTPAD_MAX_DOTS` dots, so the size computation cannot overflow (lesson 05).
- **Saving writes in place.** If the program crashes in the middle of `dotpad_save`, the old file is already truncated. See the Why-this-not-that table for the safer pattern.

### Step 5. The test harness: `tests/minitest.h`
This is lesson 07's header without `CHECK_STR_EQ`, which this project does not need.

**File: `tests/minitest.h`**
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

### Step 6. The tests: `tests/test_dotpad.c`
Six tests, each named after a behaviour. The last one writes six damaged files with `write_bytes` and checks both the status and that the pad was **not** changed. The byte arrays follow the format table: `'D','P','A','D'`, then the version (2 bytes), the count (4 bytes), then the records. In `out_of_range` the first coordinate is the bytes `0xa1, 0x86, 1, 0`, which is 0x000186A1 = 100,001, one more than the limit.

**File: `tests/test_dotpad.c`**
```c
#include <stdio.h>

#include "dotpad.h"
#include "minitest.h"

#define ROUNDTRIP_FILE "test_roundtrip.dpad"
#define DAMAGED_FILE "test_damaged.dpad"

static int write_bytes(const char *path, const unsigned char *bytes, size_t length) {
    FILE *file = fopen(path, "wb");
    if (file == NULL) {
        return 0;
    }
    int ok = fwrite(bytes, 1, length, file) == length;
    if (fclose(file) != 0) {
        ok = 0;
    }
    return ok;
}

static DotPadStatus load_damaged(DotPad *pad, const unsigned char *bytes, size_t length) {
    if (!write_bytes(DAMAGED_FILE, bytes, length)) {
        return DOTPAD_ERR_IO;
    }
    return dotpad_load(pad, DAMAGED_FILE);
}

static void test_add_and_get(void) {
    DotPad *pad = dotpad_create(200, 100);
    CHECK(pad != NULL);
    if (pad == NULL) {
        return;
    }
    Dot dot = {0, 0};
    CHECK_INT_EQ(dotpad_count(pad), 0);
    CHECK_INT_EQ(dotpad_add(pad, 10, 20), DOTPAD_OK);
    CHECK_INT_EQ(dotpad_count(pad), 1);
    CHECK(dotpad_get(pad, 0, &dot));
    CHECK_INT_EQ(dot.x, 10);
    CHECK_INT_EQ(dot.y, 20);
    CHECK(!dotpad_get(pad, 1, &dot));
    CHECK_INT_EQ(dotpad_add(pad, 200, 5), DOTPAD_ERR_OUTSIDE);
    CHECK_INT_EQ(dotpad_add(pad, -1, 5), DOTPAD_ERR_OUTSIDE);
    CHECK_INT_EQ(dotpad_count(pad), 1);
    dotpad_destroy(pad);
}

static void test_remove_last(void) {
    DotPad *pad = dotpad_create(100, 100);
    CHECK(pad != NULL);
    if (pad == NULL) {
        return;
    }
    CHECK_INT_EQ(dotpad_add(pad, 1, 1), DOTPAD_OK);
    CHECK_INT_EQ(dotpad_add(pad, 2, 2), DOTPAD_OK);
    CHECK_INT_EQ(dotpad_remove_last(pad), DOTPAD_OK);
    CHECK_INT_EQ(dotpad_count(pad), 1);
    CHECK_INT_EQ(dotpad_remove_last(pad), DOTPAD_OK);
    CHECK_INT_EQ(dotpad_remove_last(pad), DOTPAD_ERR_EMPTY);
    CHECK_INT_EQ(dotpad_count(pad), 0);
    dotpad_destroy(pad);
}

static void test_cursor_stays_inside(void) {
    DotPad *pad = dotpad_create(100, 60);
    CHECK(pad != NULL);
    if (pad == NULL) {
        return;
    }
    int x = 0;
    int y = 0;
    dotpad_cursor(pad, &x, &y);
    CHECK_INT_EQ(x, 50);
    CHECK_INT_EQ(y, 30);
    dotpad_move_cursor(pad, 1, 0);
    dotpad_cursor(pad, &x, &y);
    CHECK_INT_EQ(x, 70);
    dotpad_move_cursor(pad, -100, 100);
    dotpad_cursor(pad, &x, &y);
    CHECK_INT_EQ(x, 0);
    CHECK_INT_EQ(y, 59);
    dotpad_resize(pad, 40, 40);
    dotpad_cursor(pad, &x, &y);
    CHECK_INT_EQ(y, 39);
    dotpad_destroy(pad);
}

static void test_pad_refuses_more_than_the_limit(void) {
    DotPad *pad = dotpad_create(200, 200);
    CHECK(pad != NULL);
    if (pad == NULL) {
        return;
    }
    int all_added = 1;
    for (int i = 0; i < DOTPAD_MAX_DOTS; i++) {
        if (dotpad_add(pad, i % 200, i / 200) != DOTPAD_OK) {
            all_added = 0;
        }
    }
    CHECK(all_added);
    CHECK_INT_EQ(dotpad_count(pad), DOTPAD_MAX_DOTS);
    CHECK_INT_EQ(dotpad_add(pad, 1, 1), DOTPAD_ERR_FULL);
    dotpad_destroy(pad);
}

static void test_save_and_load_round_trip(void) {
    DotPad *source = dotpad_create(200, 100);
    DotPad *target = dotpad_create(200, 100);
    CHECK(source != NULL && target != NULL);
    if (source == NULL || target == NULL) {
        dotpad_destroy(source);
        dotpad_destroy(target);
        return;
    }
    CHECK_INT_EQ(dotpad_add(source, 5, 6), DOTPAD_OK);
    CHECK_INT_EQ(dotpad_add(source, 7, 8), DOTPAD_OK);
    CHECK_INT_EQ(dotpad_add(source, 100, 50), DOTPAD_OK);
    CHECK_INT_EQ(dotpad_save(source, ROUNDTRIP_FILE), DOTPAD_OK);

    CHECK_INT_EQ(dotpad_add(target, 1, 1), DOTPAD_OK);
    CHECK_INT_EQ(dotpad_load(target, ROUNDTRIP_FILE), DOTPAD_OK);
    CHECK_INT_EQ(dotpad_count(target), 3);
    Dot dot = {0, 0};
    CHECK(dotpad_get(target, 2, &dot));
    CHECK_INT_EQ(dot.x, 100);
    CHECK_INT_EQ(dot.y, 50);

    remove(ROUNDTRIP_FILE);
    dotpad_destroy(source);
    dotpad_destroy(target);
}

static void test_load_rejects_damaged_files(void) {
    static const unsigned char bad_magic[] = {'X', 'X', 'X', 'X', 1, 0, 0, 0, 0, 0};
    static const unsigned char bad_version[] = {'D', 'P', 'A', 'D', 9, 0, 0, 0, 0, 0};
    static const unsigned char truncated[] = {'D', 'P', 'A', 'D', 1, 0, 2, 0, 0, 0, 1, 0, 0, 0, 2, 0, 0, 0};
    static const unsigned char huge_count[] = {'D', 'P', 'A', 'D', 1, 0, 0xff, 0xff, 0xff, 0xff};
    static const unsigned char out_of_range[] = {'D', 'P', 'A', 'D', 1, 0, 1, 0, 0, 0, 0xa1, 0x86, 1, 0, 0, 0, 0, 0};
    static const unsigned char trailing[] = {'D', 'P', 'A', 'D', 1, 0, 0, 0, 0, 0, 9};

    DotPad *pad = dotpad_create(200, 100);
    CHECK(pad != NULL);
    if (pad == NULL) {
        return;
    }
    CHECK_INT_EQ(dotpad_add(pad, 1, 1), DOTPAD_OK);

    CHECK_INT_EQ(load_damaged(pad, bad_magic, sizeof bad_magic), DOTPAD_ERR_MAGIC);
    CHECK_INT_EQ(load_damaged(pad, bad_version, sizeof bad_version), DOTPAD_ERR_VERSION);
    CHECK_INT_EQ(load_damaged(pad, truncated, sizeof truncated), DOTPAD_ERR_TRUNCATED);
    CHECK_INT_EQ(load_damaged(pad, huge_count, sizeof huge_count), DOTPAD_ERR_TOO_MANY);
    CHECK_INT_EQ(load_damaged(pad, out_of_range, sizeof out_of_range), DOTPAD_ERR_RANGE);
    CHECK_INT_EQ(load_damaged(pad, trailing, sizeof trailing), DOTPAD_ERR_TRAILING);
    CHECK_INT_EQ(dotpad_count(pad), 1);

    remove(DAMAGED_FILE);
    dotpad_destroy(pad);
}

int main(void) {
    RUN_TEST(test_add_and_get);
    RUN_TEST(test_remove_last);
    RUN_TEST(test_cursor_stays_inside);
    RUN_TEST(test_pad_refuses_more_than_the_limit);
    RUN_TEST(test_save_and_load_round_trip);
    RUN_TEST(test_load_rejects_damaged_files);
    return mt_summary();
}
```
The test file includes `dotpad.h` only: it sees the same opaque interface as the application, never the struct.

### Step 7. Run the tests without SDL or CMake
This command needs only a compiler, so you can check the model before any library is built. In `dotpad`:

**File: terminal (gcc or clang, Linux, macOS, Windows with MSYS2)**
```bash
gcc -std=c17 -Wall -Wextra -Wpedantic -Isrc -o test_dotpad tests/test_dotpad.c src/dotpad.c
```
**File: terminal (Microsoft compiler)**
```powershell
cl /nologo /std:c17 /W4 /D_CRT_SECURE_NO_WARNINGS /Isrc /Fe:test_dotpad.exe tests\test_dotpad.c src\dotpad.c
```
Run: macOS/Linux `./test_dotpad`, Windows PowerShell `.\test_dotpad`. **Predict first:** how many checks are there? (Per test: 11, 8, 7, 4, 11 and 9.)

Expected output (typical):
```text
ok   test_add_and_get
ok   test_remove_last
ok   test_cursor_stays_inside
ok   test_pad_refuses_more_than_the_limit
ok   test_save_and_load_round_trip
ok   test_load_rejects_damaged_files
50 checks, 0 failures
```
**This is the break point.** The model and its tests are complete; the program that uses them comes next.

### Step 8. The application: `src/app.c`
`app.c` is lesson 10's `main.c` with the model replaced by `DotPad`, two new keys (`s` saves, `l` loads), and a message line that shows in words what happened, including every error. It keeps one `App` struct, so `handle_key` and `handle_event` take one argument instead of four. `main` uses the single-exit shape of lesson 03: every failure `goto`s `cleanup`, and cleanup releases things in reverse order.

**File: `src/app.c`**
```c
#include <SDL3/SDL.h>

#include <stdio.h>
#include <stdlib.h>

#include "dotpad.h"

#define WINDOW_WIDTH 800
#define WINDOW_HEIGHT 600
#define SAVE_PATH "dotpad.dpad"

typedef struct {
    Uint8 background[3];
    Uint8 dot[3];
    Uint8 cursor[3];
    Uint8 text[3];
} Palette;

static const Palette NORMAL_PALETTE = {{20, 24, 32}, {80, 200, 120}, {255, 255, 255}, {230, 230, 230}};
static const Palette CONTRAST_PALETTE = {{0, 0, 0}, {255, 255, 0}, {255, 255, 255}, {255, 255, 255}};

typedef struct {
    DotPad *pad;
    bool high_contrast;
    bool running;
    char message[96];
} App;

static void set_color(SDL_Renderer *renderer, const Uint8 rgb[3]) {
    SDL_SetRenderDrawColor(renderer, rgb[0], rgb[1], rgb[2], 255);
}

static void report(App *app, DotPadStatus status, const char *success) {
    snprintf(app->message, sizeof app->message, "%s", status == DOTPAD_OK ? success : dotpad_status_text(status));
}

static void save_pad(App *app) {
    DotPadStatus status = dotpad_save(app->pad, SAVE_PATH);
    char text[96];
    snprintf(text, sizeof text, "saved %zu dots to %s", dotpad_count(app->pad), SAVE_PATH);
    report(app, status, text);
}

static void load_pad(App *app) {
    DotPadStatus status = dotpad_load(app->pad, SAVE_PATH);
    char text[96];
    snprintf(text, sizeof text, "loaded %zu dots from %s", dotpad_count(app->pad), SAVE_PATH);
    report(app, status, text);
}

static void draw(SDL_Renderer *renderer, const App *app) {
    const Palette *palette = app->high_contrast ? &CONTRAST_PALETTE : &NORMAL_PALETTE;
    set_color(renderer, palette->background);
    SDL_RenderClear(renderer);

    set_color(renderer, palette->dot);
    for (size_t i = 0; i < dotpad_count(app->pad); i++) {
        Dot dot = {0, 0};
        if (dotpad_get(app->pad, i, &dot)) {
            SDL_FRect rect = {(float)dot.x - 6.0f, (float)dot.y - 6.0f, 12.0f, 12.0f};
            SDL_RenderFillRect(renderer, &rect);
        }
    }

    int cursor_x = 0;
    int cursor_y = 0;
    dotpad_cursor(app->pad, &cursor_x, &cursor_y);
    set_color(renderer, palette->cursor);
    SDL_FRect cursor = {(float)cursor_x - 10.0f, (float)cursor_y - 10.0f, 20.0f, 20.0f};
    SDL_RenderRect(renderer, &cursor);

    char status[96];
    snprintf(status, sizeof status, "dots %zu  cursor %d,%d  contrast %s", dotpad_count(app->pad), cursor_x,
             cursor_y, app->high_contrast ? "high" : "normal");
    set_color(renderer, palette->text);
    SDL_SetRenderScale(renderer, 2.0f, 2.0f);
    SDL_RenderDebugText(renderer, 4.0f, 4.0f, status);
    SDL_RenderDebugText(renderer, 4.0f, 16.0f, "arrows move, space adds, backspace undoes");
    SDL_RenderDebugText(renderer, 4.0f, 28.0f, "s saves, l loads, c contrast, esc quits");
    SDL_RenderDebugText(renderer, 4.0f, 40.0f, app->message);
    SDL_SetRenderScale(renderer, 1.0f, 1.0f);

    SDL_RenderPresent(renderer);
}

static bool handle_key(SDL_Keycode key, App *app) {
    switch (key) {
    case SDLK_ESCAPE:
        app->running = false;
        return false;
    case SDLK_LEFT:
        dotpad_move_cursor(app->pad, -1, 0);
        return true;
    case SDLK_RIGHT:
        dotpad_move_cursor(app->pad, 1, 0);
        return true;
    case SDLK_UP:
        dotpad_move_cursor(app->pad, 0, -1);
        return true;
    case SDLK_DOWN:
        dotpad_move_cursor(app->pad, 0, 1);
        return true;
    case SDLK_SPACE:
    case SDLK_RETURN:
        report(app, dotpad_add_at_cursor(app->pad), "dot added");
        return true;
    case SDLK_BACKSPACE:
        report(app, dotpad_remove_last(app->pad), "dot removed");
        return true;
    case SDLK_S:
        save_pad(app);
        return true;
    case SDLK_L:
        load_pad(app);
        return true;
    case SDLK_C:
        app->high_contrast = !app->high_contrast;
        return true;
    default:
        return false;
    }
}

/* Returns true when the picture must be drawn again. */
static bool handle_event(SDL_Renderer *renderer, SDL_Event *event, App *app) {
    switch (event->type) {
    case SDL_EVENT_QUIT:
        app->running = false;
        return false;
    case SDL_EVENT_KEY_DOWN:
        return handle_key(event->key.key, app);
    case SDL_EVENT_MOUSE_BUTTON_DOWN:
        if (event->button.button != SDL_BUTTON_LEFT) {
            return false;
        }
        SDL_ConvertEventToRenderCoordinates(renderer, event);
        report(app, dotpad_add(app->pad, (int)event->button.x, (int)event->button.y), "dot added");
        return true;
    case SDL_EVENT_WINDOW_EXPOSED:
    case SDL_EVENT_WINDOW_PIXEL_SIZE_CHANGED:
        return true;
    default:
        return false;
    }
}

int main(int argc, char **argv) {
    (void)argc;
    (void)argv;

    int exit_code = EXIT_FAILURE;
    SDL_Window *window = NULL;
    SDL_Renderer *renderer = NULL;
    App app = {NULL, false, true, "ready"};
    bool dirty = true;

    if (!SDL_Init(SDL_INIT_VIDEO)) {
        fprintf(stderr, "SDL_Init failed: %s\n", SDL_GetError());
        return EXIT_FAILURE;
    }
    if (!SDL_CreateWindowAndRenderer("Dot Pad", WINDOW_WIDTH, WINDOW_HEIGHT, SDL_WINDOW_RESIZABLE, &window,
                                     &renderer)) {
        fprintf(stderr, "Window creation failed: %s\n", SDL_GetError());
        goto cleanup;
    }
    app.pad = dotpad_create(WINDOW_WIDTH, WINDOW_HEIGHT);
    if (app.pad == NULL) {
        fprintf(stderr, "out of memory\n");
        goto cleanup;
    }

    while (app.running) {
        if (dirty) {
            int width = 0;
            int height = 0;
            SDL_GetCurrentRenderOutputSize(renderer, &width, &height);
            dotpad_resize(app.pad, width, height);
            draw(renderer, &app);
            dirty = false;
        }

        SDL_Event event;
        if (!SDL_WaitEvent(&event)) {
            fprintf(stderr, "SDL_WaitEvent failed: %s\n", SDL_GetError());
            break;
        }
        do {
            if (handle_event(renderer, &event, &app)) {
                dirty = true;
            }
        } while (app.running && SDL_PollEvent(&event));
    }
    exit_code = EXIT_SUCCESS;

cleanup:
    dotpad_destroy(app.pad);
    if (renderer != NULL) {
        SDL_DestroyRenderer(renderer);
    }
    if (window != NULL) {
        SDL_DestroyWindow(window);
    }
    SDL_Quit();
    return exit_code;
}
```
Changes compared with lesson 10, so you can skim: `Palette` and `draw` are the same idea; `report` turns a status into the text of the message line; `save_pad` and `load_pad` call the model and never touch the file themselves; `handle_key` has two more cases; `main` uses `goto cleanup`.

### Step 9. The build files
Create `vcpkg.json`, `CMakePresets.json` and `CMakeLists.txt`, plus `.gitignore`, all in `dotpad` (not in `src`). `vcpkg.json` and the `default` preset are the ones from lesson 10 (only the names differ; the keys are explained there, in Steps 3 and 4); the new parts are the `asan` preset and the test and sanitizer logic in `CMakeLists.txt`.

**File: `vcpkg.json`**
```json
{
  "$schema": "https://raw.githubusercontent.com/microsoft/vcpkg-tool/main/docs/vcpkg.schema.json",
  "name": "dotpad",
  "version-string": "0.1.0",
  "description": "Dot Pad: a small SDL3 drawing program with a versioned binary file format",
  "dependencies": [
    "sdl3"
  ]
}
```
Pin the library versions once, as in lesson 10, Step 3 (in `dotpad`; it adds a `"builtin-baseline"` line to `vcpkg.json`): Windows `& "$env:VCPKG_ROOT\vcpkg.exe" x-update-baseline --add-initial-baseline`; Linux/macOS `"$VCPKG_ROOT/vcpkg" x-update-baseline --add-initial-baseline`.

**File: `CMakePresets.json`**
```json
{
  "version": 3,
  "cmakeMinimumRequired": { "major": 3, "minor": 21, "patch": 0 },
  "configurePresets": [
    {
      "name": "default",
      "displayName": "Debug build with vcpkg",
      "binaryDir": "${sourceDir}/build/default",
      "toolchainFile": "$env{VCPKG_ROOT}/scripts/buildsystems/vcpkg.cmake",
      "cacheVariables": { "CMAKE_BUILD_TYPE": "Debug" }
    },
    {
      "name": "asan",
      "displayName": "Debug build with AddressSanitizer",
      "inherits": "default",
      "binaryDir": "${sourceDir}/build/asan",
      "cacheVariables": { "DOTPAD_SANITIZE": "ON" }
    }
  ],
  "buildPresets": [
    { "name": "default", "configurePreset": "default", "configuration": "Debug" },
    { "name": "asan", "configurePreset": "asan", "configuration": "Debug" }
  ]
}
```
The `asan` preset `inherits` everything from `default` and changes only the build folder and one variable, `DOTPAD_SANITIZE`.

**File: `CMakeLists.txt`**
```cmake
cmake_minimum_required(VERSION 3.21)
project(dotpad LANGUAGES C)

set(CMAKE_C_STANDARD 17)
set(CMAKE_C_STANDARD_REQUIRED ON)
set(CMAKE_C_EXTENSIONS OFF)

option(DOTPAD_SANITIZE "Build with AddressSanitizer (and UBSan outside MSVC); use the asan preset" OFF)

enable_testing()

# MSVC's AddressSanitizer does not work with the runtime checks that Debug builds switch on
if(MSVC AND DOTPAD_SANITIZE)
  string(REGEX REPLACE "/RTC[1csu]+" "" CMAKE_C_FLAGS_DEBUG "${CMAKE_C_FLAGS_DEBUG}")
endif()

function(dotpad_flags target)
  if(MSVC)
    target_compile_options(${target} PRIVATE /W4 /utf-8)
    target_compile_definitions(${target} PRIVATE _CRT_SECURE_NO_WARNINGS)
    if(DOTPAD_SANITIZE)
      target_compile_options(${target} PRIVATE /fsanitize=address)
      target_link_options(${target} PRIVATE /INCREMENTAL:NO)
    endif()
  else()
    target_compile_options(${target} PRIVATE -Wall -Wextra -Wpedantic)
    if(DOTPAD_SANITIZE)
      target_compile_options(${target} PRIVATE -fsanitize=address,undefined -fno-omit-frame-pointer -g)
      target_link_options(${target} PRIVATE -fsanitize=address,undefined)
    endif()
  endif()
endfunction()

add_library(dotpad_core STATIC src/dotpad.c)
target_include_directories(dotpad_core PUBLIC src)
dotpad_flags(dotpad_core)

add_executable(test_dotpad tests/test_dotpad.c)
target_link_libraries(test_dotpad PRIVATE dotpad_core)
dotpad_flags(test_dotpad)
add_test(NAME dotpad COMMAND test_dotpad)

find_package(SDL3 CONFIG)
if(SDL3_FOUND)
  add_executable(dotpad src/app.c)
  target_link_libraries(dotpad PRIVATE dotpad_core SDL3::SDL3)
  dotpad_flags(dotpad)
else()
  message(WARNING "SDL3 was not found: only the library and the tests are built")
endif()
```
What is new: `option(...)` makes a switch that a preset can turn on. `function(dotpad_flags target)` applies warnings (and, when asked, the sanitizer flags) to a target, so all three targets get the same flags: `dotpad_core` (the model as a static library), `test_dotpad` (the tests) and `dotpad` (the program). The sanitizer flags must be given to the **compiler and the linker** (`target_compile_options` and `target_link_options`). The `string(REGEX REPLACE ...)` line removes MSVC's `/RTC` run-time checks, which cannot be combined with `/fsanitize=address`. `find_package(SDL3 CONFIG)` without `REQUIRED` lets the tests build even when SDL3 is missing. `enable_testing()` and `add_test` register the test with CTest (lesson 07).

**File: `.gitignore`**
```text
build/
vcpkg_installed/
*.dpad
```

### Step 10. Configure, build and run the program
Where: `dotpad`, in the terminal of Step 1 (Windows: Developer PowerShell for VS 2022), with `VCPKG_ROOT` set.

**File: terminal (any system)**
```bash
cmake --preset default
cmake --build --preset default
```
The first run builds SDL3 (several minutes; do not interrupt it). Expected result (typical): the first command ends with `-- Build files have been written to:` and a path ending in `build/default`, without the `SDL3 was not found` warning; the second ends without an error and builds three targets, `dotpad_core`, `test_dotpad` and `dotpad`. Then run the program. Windows PowerShell: `.\build\default\Debug\dotpad.exe`; Linux and macOS: `./build/default/dotpad`. Run it from the `dotpad` folder, because `dotpad.dpad` is saved in the folder the program starts in. (If CMake chose a single-configuration generator such as Ninja or Makefiles, the Windows path has no `Debug` folder.) Close it with Esc before the next step.

### Step 11. Tests with CTest, and the sanitizer build
**File: terminal (any system)**
```bash
ctest --test-dir build/default -C Debug --output-on-failure
```
Typical last lines (times differ): `1/1 Test #1: dotpad ... Passed` and `100% tests passed, 0 tests failed out of 1`. Now the sanitizer preset (Linux, macOS or WSL with gcc or clang, or Windows with MSVC and its AddressSanitizer component; if your system has none of these, skip this part):

**File: terminal (any system)**
```bash
cmake --preset asan
cmake --build --preset asan
ctest --test-dir build/asan -C Debug --output-on-failure
```
The tests are now run with AddressSanitizer (and UBSan outside MSVC). The second preset installs SDL3 again into its own `build/asan` folder; vcpkg's binary cache normally makes that quick. On Windows run these three commands in the Developer PowerShell for VS 2022, so that the sanitizer's DLL is found. Expected result: the same pass; any memory error in the model would stop a test with a report that names the line (lesson 06). You can also start `build/asan/dotpad` (Windows: `build\asan\Debug\dotpad.exe`) and use the program normally.

### Step 12. A static-analysis pass
Where: `dotpad`. This step needs `clang-tidy` and/or `cppcheck` from lesson 08 (Before you start there); skip a tool you did not install. First put the `.clang-tidy` file of lesson 08 into `dotpad`, unchanged: Windows PowerShell `Copy-Item "$HOME/code101/c201/lesson08/.clang-tidy" .`; macOS/Linux `cp "$HOME/code101/c201/lesson08/.clang-tidy" .`. (Without that file, create `.clang-tidy` in `dotpad` with the content shown in lesson 08, Step 5.) Then run one or both:

**File: terminal (any system)**
```bash
clang-tidy src/dotpad.c -- -std=c17 -Isrc
cppcheck --enable=warning,style,portability --std=c11 --error-exitcode=1 -Isrc src tests
```
Typical result: few or no findings (the code checks every result and frees on every path). Read each one: for example `cert-err33-c` may point at the unchecked `remove(...)` calls in the tests, which are cleanup of temporary files; decide whether to check them or to suppress that line with a reason (lesson 08).

## Run it
Run the program from the `dotpad` folder. Expected result (typical; described; not a screenshot): the window of lesson 10 with a fourth line of text, `ready`. Try this sequence:
1. Press Space, Right, Space, Down, Space: three dots (two side by side and one below the second). The status line reads `dots 3`.
2. Press `s`: the fourth line reads `saved 3 dots to dotpad.dpad`, and a file `dotpad.dpad` of 34 bytes (10 + 3 x 8) appears in the folder.
3. Press Backspace twice: `dots 1`. Press `l`: the fourth line reads `loaded 3 dots from dotpad.dpad` and the three dots are back.
4. Close the program with Esc. Damage the file: Windows PowerShell `Set-Content -Path dotpad.dpad -Value "not a dot pad file"`; macOS/Linux `echo "not a dot pad file" > dotpad.dpad`. Start the program again and press `l`: the fourth line reads `not a dot pad file`, and the picture (empty) is unchanged. Then close the program, delete the file (`Remove-Item dotpad.dpad` or `rm dotpad.dpad`), start the program and press `l`: the line reads `cannot open the file`.
5. Press `c` for high contrast, Esc to quit.

## How it works
Where each earlier lesson appears in this program:

| Lesson | Where it is used |
|---|---|
| 01 Dynamic arrays | `reserve` doubles the `dots` array up to a limit and keeps the old block when `realloc` fails |
| 02 Hash tables | not needed here: dots are only appended, listed and removed from the end (using a table would be the wrong tool) |
| 03 Error handling | `DotPadStatus` everywhere; `goto done` in `dotpad_load` and `goto cleanup` in `main`; messages shown to the user |
| 04 Opaque types | `DotPad` hides its layout; the app and the tests use only the functions |
| 05 Undefined behavior | clamped step counts, coordinate limits, `(uint32_t)` casts before shifts, no signed overflow |
| 06 Sanitizers | the `asan` preset and the `DOTPAD_SANITIZE` option |
| 07 Tests | `tests/test_dotpad.c`, `ctest` |
| 08 Static analysis | warnings on every target; the clang-tidy and cppcheck commands |
| 09 File formats | the header, little-endian fields, version, count limit, exact length |
| 10 Event loop | `app.c`: wait, handle, dirty flag, redraw |

The design decision that matters most is the **all-or-nothing load**: the loader works on a private array and swaps it in last, so the user can press `l` on a corrupted file and still keep what is on the screen.

**Accessibility, as in lesson 10:** every action has a key; errors and successes are shown in words (not colour); high contrast is a toggle; nothing flashes. Still true: SDL draws pixels, so a screen reader sees nothing inside the window, and the text is small (8-pixel font at scale 2). Say so in your own project's documentation.

**Misconception to drop:** "the project is finished when it runs". The checklist in Check yourself is what "finished" means here: limits, errors, tests, tools, accessibility.

> **Why this, not that**
>
> | Decision | This project | Alternative and when |
> |---|---|---|
> | Save in place | `fopen(path, "wb")` on the real file: simple | write to `dotpad.dpad.tmp`, `fclose`, then rename over the old file, so a crash leaves the old file whole. Needs care on Windows, where `rename` does not replace an existing file with the C function: use `MoveFileEx` or `remove` first. Choose it for data that matters. |
> | Coordinates | pixels of the window at save time | normalised 0 to 65535 so a file looks the same in any window size; a format change, so a version 2 |
> | Array | a growing array of dots | a list if you remove from the middle often (you do not) |
> | Load | all-or-nothing | merge or skip bad dots: friendlier for hand-edited files, much more code and more states to test |
> | Tests | 50 checks, no window | add a test that runs the built program with a scripted event queue (lesson 10's exercise shows the idea) |
> | UI text | `SDL_RenderDebugText` | a font library when you need Unicode, sizes or wrapping |

## Try it
**Set up the exercise.** Create the folder `try11` next to `dotpad`, and in it the two files `exercise.c` (the starter below) and `minitest.h` (exactly the file of Step 5). The same files are in the repository under `source/c/201-hero-to-super-hero/phase-3-desktop/11-project-dot-pad/exercise/starter/`. Windows PowerShell: `New-Item -ItemType Directory -Force -Path "$HOME/code101/c201/try11" | Out-Null; Set-Location "$HOME/code101/c201/try11"`. macOS/Linux: `mkdir -p "$HOME/code101/c201/try11"; cd "$HOME/code101/c201/try11"`. Open only `try11` in your editor.

**Rung 1, guided.** Implement `dots_bounds`, the smallest rectangle that contains every dot: start from the first dot, widen the rectangle for each other dot, return `false` for an empty array. The test is written for you. Expected final output: `ok   test_bounds` and `6 checks, 0 failures`.

**File: `exercise.c` (starter)**
```c
#include <stdbool.h>
#include <stddef.h>

#include "minitest.h"

typedef struct {
    int x;
    int y;
} Dot;

typedef struct {
    int min_x;
    int min_y;
    int max_x;
    int max_y;
} Bounds;

/* Smallest rectangle that contains every dot. Returns false (and leaves *out alone) for no dots. */
static bool dots_bounds(const Dot *dots, size_t count, Bounds *out) {
    /* TODO: start from the first dot, widen the rectangle for every other dot, then store it in *out. */
    (void)dots;
    (void)count;
    (void)out;
    return false;
}

static void test_bounds(void) {
    const Dot dots[] = {{10, 40}, {30, 5}, {20, 25}};
    Bounds bounds = {0, 0, 0, 0};
    CHECK(dots_bounds(dots, 3, &bounds));
    CHECK_INT_EQ(bounds.min_x, 10);
    CHECK_INT_EQ(bounds.min_y, 5);
    CHECK_INT_EQ(bounds.max_x, 30);
    CHECK_INT_EQ(bounds.max_y, 40);
    CHECK(!dots_bounds(dots, 0, &bounds));
}

int main(void) {
    RUN_TEST(test_bounds);
    return mt_summary();
}
```
Build in `try11`: `gcc -std=c17 -Wall -Wextra -Wpedantic -o exercise exercise.c` (Microsoft: `cl /nologo /std:c17 /W4 /D_CRT_SECURE_NO_WARNINGS /Fe:exercise.exe exercise.c`); run `./exercise` (Windows PowerShell: `.\exercise`). Before you edit, the test reports failures: the harness works, the function does not.

**Rung 2, change (in the project).** Add a "clear everything" feature: `DotPadStatus dotpad_clear(DotPad *pad)` in the model (set the count to 0; never fails, so it could return `void`: decide and write down why), a test `test_clear` first (it must fail before you write the function), then the key `x` in `handle_key` that calls it and reports `cleared`. Run the tests (the summary line must show 50 plus the number of checks in your `test_clear`), then the program.

**Rung 3, stretch (no single answer).** Design **version 2** of the file format: each dot gets a colour (one byte, an index into a small palette). List what must change in the header, in `dotpad_save` and in `dotpad_load` so that the program still reads version 1 files (default colour 0), refuses version 3, and still has no way to be tricked by a bad colour index. Decide the number of tests you need *before* you write the code.

<details><summary>Solution (rung 1)</summary>

The function body (file `exercise/solution/exercise.c`; the rest of the file is the starter):

```c
static bool dots_bounds(const Dot *dots, size_t count, Bounds *out) {
    if (count == 0) {
        return false;
    }
    Bounds bounds = {dots[0].x, dots[0].y, dots[0].x, dots[0].y};
    for (size_t i = 1; i < count; i++) {
        if (dots[i].x < bounds.min_x) {
            bounds.min_x = dots[i].x;
        }
        if (dots[i].x > bounds.max_x) {
            bounds.max_x = dots[i].x;
        }
        if (dots[i].y < bounds.min_y) {
            bounds.min_y = dots[i].y;
        }
        if (dots[i].y > bounds.max_y) {
            bounds.max_y = dots[i].y;
        }
    }
    *out = bounds;
    return true;
}
```
Expected output (typical):
```text
ok   test_bounds
6 checks, 0 failures
```
The result is built in a local `bounds` and copied to `*out` only at the end, so a caller never sees a half-computed answer.

</details>

## Check yourself
Use this as the finish checklist for your own version of the project: answer each question about your code.
1. **Limits.** What is the largest array the program can ever allocate, and where is that number checked? <details><summary>Answer</summary>`DOTPAD_MAX_DOTS` times `sizeof(Dot)` (80,000 bytes), enforced in `reserve` and in the loader before `malloc`.</details>
2. **Errors.** Name two failures the user sees in words. <details><summary>Answer</summary>For example `not a dot pad file` and `the pad is full` (shown in the fourth text line).</details>
3. **Atomicity.** Predict the pad after `l` on a truncated file. <details><summary>Answer</summary>Unchanged, with the message `the file is truncated`.</details>
4. **Tests.** Which test would fail if `dotpad_load` replaced the dots before checking the trailing byte? <details><summary>Answer</summary>`test_load_rejects_damaged_files`: the final `CHECK_INT_EQ(dotpad_count(pad), 1)` would see 0 dots.</details>
5. **Tools.** Which command runs the tests under AddressSanitizer? <details><summary>Answer</summary>`cmake --preset asan`, `cmake --build --preset asan`, then `ctest --test-dir build/asan -C Debug --output-on-failure`.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| Typical message: `fatal error: dotpad.h: No such file or directory` | The include folder is missing from the command | Add `-Isrc` (gcc) or `/Isrc` (`cl`), and run in `dotpad` |
| Typical message: `undefined reference to 'dotpad_create'` | `src/dotpad.c` is missing from the compile command | Add it after the test file |
| A line such as `FAIL ...: load_damaged(pad, bad_magic, sizeof bad_magic) is 6, expected 7` (6 is `DOTPAD_ERR_IO`) | The folder is read-only, so the test file for the damaged data could not be written | Run in a writable folder |
| `Could not find a package configuration file provided by "SDL3"` | `VCPKG_ROOT` is not set in this terminal | Set it (lesson 10, Step 1), delete `build`, configure again |
| CMake warning `SDL3 was not found: only the library and the tests are built` | The toolchain file was not used, so the program target is skipped | Use the preset (`cmake --preset default`) with `VCPKG_ROOT` set |
| `ctest` says `Test not available without configuration.` | Visual Studio generators need the configuration | Add `-C Debug` |
| Typical MSVC message about `/RTC1` and `/fsanitize=address` being incompatible | The `string(REGEX REPLACE ...)` line is missing or came after the targets | Keep it before the targets are created |
| Pressing `l` shows `cannot open the file` | No `dotpad.dpad` in the folder the program was started from | Press `s` first, or start the program from the folder that holds the file |
| Clicking does not add a dot at the pointer on a high-DPI display | The conversion call was removed | Keep `SDL_ConvertEventToRenderCoordinates` |

## Best practice
Keep the model free of the user-interface library, make every operation return a status that the interface can show, load into a private copy and swap on success, and run the tests under a sanitizer before you call a feature done. Source: SEI CERT C Coding Standard https://wiki.sei.cmu.edu/confluence/display/c/SEI+CERT+C+Coding+Standard and CMake documentation for CTest https://cmake.org/cmake/help/latest/manual/ctest.1.html

## Going further
- The capstone [desktop client](../../../../capstones/desktop-c/README.md) takes the same shape further: [chapter 04, screens and state](../../../../capstones/desktop-c/tutorials/phase-4-screens/04-screens-and-state.md) for a bigger model and widgets, and [chapter 05, hardening and packaging](../../../../capstones/desktop-c/tutorials/phase-5-ship/05-hardening-and-packaging.md) for release flags, the leak report and a package.

## Summary
- You assembled a model module, a versioned file format, tests, a build with a sanitizer preset and an SDL3 event loop into one program.
- You made loading all-or-nothing and showed every error to the user in words.
- You ran (or know how to run) the tests with CTest and AddressSanitizer, and a static-analysis pass over the model.
- You checked the finished program against a short list: limits, errors, atomicity, tests and tools.

## Next lesson
This is the last lesson of C 201. Next: the desktop capstone (chapters 01 to 05) puts these skills to work against a real backend.

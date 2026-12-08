---
track: c
level: 201
phase: 3
phase_name: desktop
lesson: "09"
title: "File formats: binary and text, byte order, versions"
time: "70-90 min"
prerequisites: ["c-201-03", "c-201-05", "c-101-11"]
versions: { c_standard: "C17", gcc: "11 or newer (or clang, or MSVC 2019 16.8+)" }
verified: 2026-12-06 on Windows 11, gcc 16.2.0, CMake 4.3.1
source: source/c/201-hero-to-super-hero/phase-3-desktop/09-file-formats/
assets: []
---

# 09. File formats: binary and text, byte order, versions


## What you will be able to do
By the end of this lesson you will be able to:
- design a small binary file format with a magic number, a version, a record count and fixed-size records;
- write and read integers byte by byte so that the file does not depend on the CPU's byte order or on struct padding;
- read a file you do not trust: reject a wrong magic, an unknown version, an absurd count, truncation and trailing data;
- add a field in a new version and keep reading the old one.

## Recap
1. Why does `num_read_file` set `*out_values` only at the very end? <details><summary>Answer</summary>So that a failure never hands the caller a half-built result.</details>
2. What does unsigned overflow do, and why is that handy for hashes and byte shifts? <details><summary>Answer</summary>It wraps modulo 2^N by definition; no undefined behavior.</details>
3. Why is the result of `fclose` checked when writing? <details><summary>Answer</summary>Buffered data is flushed there, and a full disk shows up as an error at that moment.</details>

## Why it matters
An application that saves anything needs a file format. A format is a contract between *two programs that never meet*: the one that wrote the file last month and the one that reads it today, possibly on another computer, possibly after you changed the code. If you write a C `struct` to disk with `fwrite`, the file depends on the compiler's padding, the size of `int` and the CPU's byte order; the next compiler update can make old files unreadable. And a reader that believes the file is a gift to attackers: a count field of 4 billion has crashed many programs. The project of lesson 11 saves its drawing in a format like this one, and the capstone [desktop client](../../../../capstones/desktop-c/README.md) reads untrusted JSON and keeps its tokens in memory only (see its README for why).

## What you will build
A "score file" module that stores records of a name, a number of points and a level in two formats, a binary one (version 1 without the level, version 2 with it) and a text one. The program saves three scores, prints the size and some raw bytes of the binary file, reads every file back, and feeds the binary reader four damaged files to show that it refuses each one for the right reason.

Binary layout (all integers little-endian, that is, least significant byte first):

| Offset | Size | Field | Notes |
|---|---|---|---|
| 0 | 4 | magic | the bytes `S C R B` |
| 4 | 2 | version | 1 or 2 |
| 6 | 4 | count | number of records, at most 1000 |
| 10 | 16 | name | text padded with zero bytes |
| 26 | 4 | points | unsigned |
| 30 | 2 | level | **version 2 only** |

A version 1 record is 20 bytes, a version 2 record is 22 bytes; the header is 10 bytes.

```mermaid
flowchart LR
    H["header 10 bytes<br/>magic, version, count"] --> R1["record 1<br/>name 16, points 4, level 2"] --> R2["record 2"] --> RN["... record count"] --> E["end of file<br/>nothing may follow"]
```

## Before you start
- Knowledge: lessons 03 and 05 done (status enums, `goto cleanup`, defined versus undefined arithmetic); C 101 lesson 11 (files).
- Tools (nothing new to install): a C17 compiler from [C 101 lesson 01, Step 2](../../101-zero-to-hero/phase-1-foundations/01-hello-c.md#step-2-install-a-c-compiler-and-cmake): gcc 11 or newer, or clang (any recent), or Microsoft `cl` (Visual Studio 2019 16.8 or newer). Check: `gcc --version` (macOS: `clang --version`; Windows route B, in Developer PowerShell for VS 2022: `cl`). Expected first line: `gcc (...) 14.2.0` or any version 11 or newer (MSYS2 starts it with `gcc.exe`), `Apple clang version ...`, or `Microsoft (R) C/C++ Optimizing Compiler Version 19...`.
- Time: 70 to 90 minutes for a first read, typing and the exercise.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/c/201-hero-to-super-hero/phase-3-desktop/09-file-formats/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- Working folder: `lesson09` under `$HOME/code101/c201`. Recovery: PowerShell `Set-Location "$HOME/code101/c201/lesson09"`; macOS/Linux `cd "$HOME/code101/c201/lesson09"`. The program writes several small files into the folder where you run it.

## Steps

### Step 1. Create the working folder
**File: terminal (Windows PowerShell)**
```powershell
New-Item -ItemType Directory -Force -Path "$HOME/code101/c201/lesson09" | Out-Null
Set-Location "$HOME/code101/c201/lesson09"
```

**File: terminal (macOS/Linux)**
```bash
mkdir -p "$HOME/code101/c201/lesson09"
cd "$HOME/code101/c201/lesson09"
```
Expected result: no output. The three files below go into this folder.

### Step 2. The header
Create `scorefile.h`. `Score` is the in-memory record. Its field types have fixed widths (`uint32_t`, `uint16_t` from `<stdint.h>`) so that the format does not depend on how big an `int` is. The enum lists every way reading or writing can fail, because a file reader has many ways to say "no".

**File: `scorefile.h`**
```c
#ifndef SCOREFILE_H
#define SCOREFILE_H

#include <stddef.h>
#include <stdint.h>

#define SCORE_NAME_SIZE 16
#define SCORE_MAX_RECORDS 1000

typedef struct {
    char name[SCORE_NAME_SIZE];
    uint32_t points;
    uint16_t level;
} Score;

typedef enum {
    SCORE_OK = 0,
    SCORE_ERR_OPEN,
    SCORE_ERR_IO,
    SCORE_ERR_NOMEM,
    SCORE_ERR_MAGIC,
    SCORE_ERR_VERSION,
    SCORE_ERR_TOO_MANY,
    SCORE_ERR_TRUNCATED,
    SCORE_ERR_TRAILING,
    SCORE_ERR_TEXT,
    SCORE_ERR_NAME
} ScoreStatus;

const char *score_status_text(ScoreStatus status);

/* version is 1 (name and points) or 2 (adds level) */
ScoreStatus score_save_binary(const char *path, const Score *items, size_t count, unsigned version);
ScoreStatus score_save_text(const char *path, const Score *items, size_t count);

/* On SCORE_OK the caller owns *out_items and must free it. */
ScoreStatus score_load_binary(const char *path, Score **out_items, size_t *out_count);
ScoreStatus score_load_text(const char *path, Score **out_items, size_t *out_count);

#endif
```

### Step 3. The implementation
Create `scorefile.c`. Read it in four blocks: the byte helpers at the top, the status texts, the binary pair (`score_save_binary`, `score_load_binary`), then the text pair. The new ideas are explained after the listing.

**File: `scorefile.c`**
```c
#include "scorefile.h"

#include <inttypes.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

enum {
    HEADER_SIZE = 10,
    RECORD_SIZE_V1 = 20,
    RECORD_SIZE_V2 = 22
};

static const unsigned char MAGIC[4] = {'S', 'C', 'R', 'B'};

_Static_assert(SCORE_NAME_SIZE == 16, "score_load_text reads names with the literal width %15s");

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

const char *score_status_text(ScoreStatus status) {
    switch (status) {
    case SCORE_OK:
        return "ok";
    case SCORE_ERR_OPEN:
        return "cannot open file";
    case SCORE_ERR_IO:
        return "read or write error";
    case SCORE_ERR_NOMEM:
        return "out of memory";
    case SCORE_ERR_MAGIC:
        return "not a score file (bad magic)";
    case SCORE_ERR_VERSION:
        return "unsupported version";
    case SCORE_ERR_TOO_MANY:
        return "too many records";
    case SCORE_ERR_TRUNCATED:
        return "file is truncated";
    case SCORE_ERR_TRAILING:
        return "unexpected data after the last record";
    case SCORE_ERR_TEXT:
        return "bad text line";
    case SCORE_ERR_NAME:
        return "name is empty, too long or contains a space";
    }
    return "unknown status";
}

ScoreStatus score_save_binary(const char *path, const Score *items, size_t count, unsigned version) {
    if (version != 1 && version != 2) {
        return SCORE_ERR_VERSION;
    }
    if (count > SCORE_MAX_RECORDS) {
        return SCORE_ERR_TOO_MANY;
    }
    FILE *out = fopen(path, "wb");
    if (out == NULL) {
        return SCORE_ERR_OPEN;
    }

    ScoreStatus status = SCORE_OK;
    size_t record_size = version == 1 ? RECORD_SIZE_V1 : RECORD_SIZE_V2;
    unsigned char header[HEADER_SIZE];
    memcpy(header, MAGIC, sizeof MAGIC);
    put_u16(header + 4, (uint16_t)version);
    put_u32(header + 6, (uint32_t)count);
    if (fwrite(header, 1, sizeof header, out) != sizeof header) {
        status = SCORE_ERR_IO;
    }

    for (size_t i = 0; i < count && status == SCORE_OK; i++) {
        unsigned char record[RECORD_SIZE_V2] = {0};
        size_t length = 0;
        while (length < SCORE_NAME_SIZE - 1 && items[i].name[length] != '\0') {
            length++;
        }
        memcpy(record, items[i].name, length);
        put_u32(record + SCORE_NAME_SIZE, items[i].points);
        put_u16(record + SCORE_NAME_SIZE + 4, items[i].level);
        if (fwrite(record, 1, record_size, out) != record_size) {
            status = SCORE_ERR_IO;
        }
    }
    if (fclose(out) != 0 && status == SCORE_OK) {
        status = SCORE_ERR_IO;
    }
    return status;
}

ScoreStatus score_load_binary(const char *path, Score **out_items, size_t *out_count) {
    *out_items = NULL;
    *out_count = 0;

    FILE *in = fopen(path, "rb");
    if (in == NULL) {
        return SCORE_ERR_OPEN;
    }

    ScoreStatus status = SCORE_OK;
    Score *items = NULL;
    size_t count = 0;
    size_t record_size = 0;
    unsigned version = 0;
    uint32_t declared = 0;
    unsigned char header[HEADER_SIZE];

    if (fread(header, 1, sizeof header, in) != sizeof header) {
        status = SCORE_ERR_TRUNCATED;
        goto done;
    }
    if (memcmp(header, MAGIC, sizeof MAGIC) != 0) {
        status = SCORE_ERR_MAGIC;
        goto done;
    }
    version = get_u16(header + 4);
    if (version != 1 && version != 2) {
        status = SCORE_ERR_VERSION;
        goto done;
    }
    declared = get_u32(header + 6);
    if (declared > SCORE_MAX_RECORDS) {
        status = SCORE_ERR_TOO_MANY;
        goto done;
    }
    count = declared;
    record_size = version == 1 ? RECORD_SIZE_V1 : RECORD_SIZE_V2;
    items = calloc(count == 0 ? 1 : count, sizeof *items);
    if (items == NULL) {
        status = SCORE_ERR_NOMEM;
        goto done;
    }

    for (size_t i = 0; i < count; i++) {
        unsigned char record[RECORD_SIZE_V2];
        if (fread(record, 1, record_size, in) != record_size) {
            status = SCORE_ERR_TRUNCATED;
            goto done;
        }
        memcpy(items[i].name, record, SCORE_NAME_SIZE);
        items[i].name[SCORE_NAME_SIZE - 1] = '\0';
        items[i].points = get_u32(record + SCORE_NAME_SIZE);
        items[i].level = version == 1 ? 1 : get_u16(record + SCORE_NAME_SIZE + 4);
    }
    if (fgetc(in) != EOF) {
        status = SCORE_ERR_TRAILING;
    }

done:
    fclose(in);
    if (status == SCORE_OK) {
        *out_items = items;
        *out_count = count;
    } else {
        free(items);
    }
    return status;
}

static int name_is_plain(const char *name) {
    size_t length = 0;
    while (length < SCORE_NAME_SIZE && name[length] != '\0') {
        if ((unsigned char)name[length] <= ' ') {
            return 0;
        }
        length++;
    }
    return length > 0 && length < SCORE_NAME_SIZE;
}

ScoreStatus score_save_text(const char *path, const Score *items, size_t count) {
    if (count > SCORE_MAX_RECORDS) {
        return SCORE_ERR_TOO_MANY;
    }
    for (size_t i = 0; i < count; i++) {
        if (!name_is_plain(items[i].name)) {
            return SCORE_ERR_NAME;
        }
    }
    FILE *out = fopen(path, "w");
    if (out == NULL) {
        return SCORE_ERR_OPEN;
    }
    int ok = fprintf(out, "SCORES 2\n") > 0;
    for (size_t i = 0; i < count && ok; i++) {
        ok = fprintf(out, "%s %" PRIu32 " %u\n", items[i].name, items[i].points, (unsigned)items[i].level) > 0;
    }
    if (fclose(out) != 0) {
        ok = 0;
    }
    return ok ? SCORE_OK : SCORE_ERR_IO;
}

ScoreStatus score_load_text(const char *path, Score **out_items, size_t *out_count) {
    *out_items = NULL;
    *out_count = 0;

    FILE *in = fopen(path, "r");
    if (in == NULL) {
        return SCORE_ERR_OPEN;
    }

    ScoreStatus status = SCORE_OK;
    Score *items = NULL;
    size_t count = 0;
    unsigned version = 0;
    char line[128];

    items = calloc(SCORE_MAX_RECORDS, sizeof *items);
    if (items == NULL) {
        status = SCORE_ERR_NOMEM;
        goto done;
    }
    if (fgets(line, sizeof line, in) == NULL || sscanf(line, "SCORES %u", &version) != 1) {
        status = SCORE_ERR_TEXT;
        goto done;
    }
    if (version != 1 && version != 2) {
        status = SCORE_ERR_VERSION;
        goto done;
    }

    while (fgets(line, sizeof line, in) != NULL) {
        if (count == SCORE_MAX_RECORDS) {
            status = SCORE_ERR_TOO_MANY;
            goto done;
        }
        char name[SCORE_NAME_SIZE] = {0};
        unsigned long long points = 0;
        unsigned level = 1;
        int expected = version == 1 ? 2 : 3;
        int fields = version == 1 ? sscanf(line, "%15s %llu", name, &points)
                                  : sscanf(line, "%15s %llu %u", name, &points, &level);
        /* sscanf accepts a minus sign for unsigned numbers and wraps them, so reject it first */
        if (fields != expected || strchr(line, '-') != NULL || points > UINT32_MAX || level > UINT16_MAX) {
            status = SCORE_ERR_TEXT;
            goto done;
        }
        memcpy(items[count].name, name, sizeof name);
        items[count].points = (uint32_t)points;
        items[count].level = (uint16_t)level;
        count++;
    }

done:
    fclose(in);
    if (status == SCORE_OK) {
        *out_items = items;
        *out_count = count;
    } else {
        free(items);
    }
    return status;
}
```
What is new here:
- **Byte order (endianness).** A 32-bit number occupies four bytes; *which byte comes first in memory* depends on the CPU: **little-endian** CPUs (x86, x86-64 and, in practice, ARM on Windows, macOS and Linux) store the least significant byte first, **big-endian** machines the other way round. If you `fwrite` the integer itself, a file written on one kind of machine is read wrongly on the other. The helpers `put_u32` and `get_u32` avoid the question: they build the bytes with shifts, so the file is always little-endian whatever the CPU. (`value >> 8` moves the second byte down; `& 0xFF` keeps one byte.) The cast `(uint32_t)p[3] << 24` is deliberate: `p[3]` alone would be promoted to `int`, and shifting a byte `0xFF` left by 24 overflows a signed `int`, which is undefined behavior (lesson 05).
- **No `fwrite` of a struct.** `Score` in memory has padding (see the output below: 24 bytes) but a version 2 record in the file is exactly 22. We copy field by field into a byte array, which also zero-fills the unused bytes of the name so no old memory content leaks into the file.
- **Magic and version.** The first four bytes tell a reader "this is one of mine" before it believes anything else. The version says how to read the rest. A reader that sees a *higher* version than it knows must refuse (`SCORE_ERR_VERSION`); it cannot guess.
- **Never trust a count.** `declared > SCORE_MAX_RECORDS` is checked before the allocation, so a corrupt or hostile file cannot make the program ask for gigabytes. Reads use `fread` with the exact size and check the result: a short read is `SCORE_ERR_TRUNCATED`. After the last record `fgetc` must return `EOF`; extra data means the file is not what the header claimed (`SCORE_ERR_TRAILING`).
- **Binary mode.** `"wb"` and `"rb"` matter on Windows: in text mode the C library turns `\n` into `\r\n` when writing and treats the byte `0x1A` as the end of the file when reading, either of which corrupts binary data. On Linux and macOS the two modes behave the same, but write `"b"` anyway so the code is correct everywhere.
- **Compatibility rule.** `score_save_binary` can write version 1 or 2; `score_load_binary` reads both, and gives records from version 1 the default level 1. Rule of thumb: *new software reads old files; old software refuses new files politely*. You add fields at the end of a record and bump the version; you never change the meaning of an existing field.
- **Text format.** The first line `SCORES 2` carries the version, then one record per line. `name_is_plain` refuses names the format cannot hold (empty, a space, a control character, too long). `%15s` limits the name to 15 characters (one less than the array), `%llu` reads the points into a wide type that is range-checked against `UINT32_MAX` before the narrowing cast. `sscanf` also accepts `-5` for an unsigned number and wraps it, so lines containing `-` are rejected up front.
- **Bounded memory.** The text loader allocates `SCORE_MAX_RECORDS` records once (about 24 KB) instead of growing; a format with a hard limit is simpler that way.

### Step 4. The program
Create `main.c`. The helper `dump_bytes` reads some bytes at an offset and prints them in hexadecimal so you can *see* the format. `load_and_print` takes the loader as a function pointer, so the same code prints a binary or a text file. The four arrays at the end are small damaged files, written byte by byte.

**Predict before you run:** (1) How many bytes are the version 2 and the version 1 files? (2) What are the first ten bytes of the version 2 file (the letters are ASCII codes: `S` is 0x53, `C` is 0x43, `R` is 0x52, `B` is 0x42)? (3) 1200 is 0x04B0: in which order are those bytes in the file?

**File: `main.c`**
```c
#include <inttypes.h>
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

#include "scorefile.h"

typedef ScoreStatus (*ScoreLoader)(const char *, Score **, size_t *);

static const char *host_byte_order(void) {
    const uint32_t probe = 1;
    unsigned char first = 0;
    memcpy(&first, &probe, 1);
    return first == 1 ? "little" : "big";
}

static long file_size(const char *path) {
    FILE *file = fopen(path, "rb");
    if (file == NULL) {
        return -1;
    }
    long size = -1;
    if (fseek(file, 0, SEEK_END) == 0) {
        size = ftell(file);
    }
    fclose(file);
    return size;
}

static void dump_bytes(const char *path, long offset, size_t length) {
    unsigned char buffer[16];
    if (length > sizeof buffer) {
        return;
    }
    FILE *file = fopen(path, "rb");
    if (file == NULL) {
        return;
    }
    if (fseek(file, offset, SEEK_SET) == 0 && fread(buffer, 1, length, file) == length) {
        for (size_t i = 0; i < length; i++) {
            printf("%s%02x", i == 0 ? "" : " ", (unsigned)buffer[i]);
        }
        printf("\n");
    }
    fclose(file);
}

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

static void load_and_print(const char *path, ScoreLoader load) {
    Score *items = NULL;
    size_t count = 0;
    ScoreStatus status = load(path, &items, &count);
    if (status != SCORE_OK) {
        printf("%s: %s\n", path, score_status_text(status));
        return;
    }
    printf("%s:\n", path);
    for (size_t i = 0; i < count; i++) {
        printf("  %s %" PRIu32 " level %u\n", items[i].name, items[i].points, (unsigned)items[i].level);
    }
    free(items);
}

int main(void) {
    const Score scores[] = {
        {"Ada", 1200, 3},
        {"Grace", 950, 2},
        {"Linus", 400, 1},
    };
    const size_t count = sizeof scores / sizeof scores[0];

    printf("host byte order: %s\n", host_byte_order());
    printf("in-memory Score: %zu bytes\n", sizeof(Score));

    if (score_save_text("scores.txt", scores, count) != SCORE_OK ||
        score_save_binary("scores_v2.bin", scores, count, 2) != SCORE_OK ||
        score_save_binary("scores_v1.bin", scores, count, 1) != SCORE_OK) {
        fprintf(stderr, "could not write the score files\n");
        return EXIT_FAILURE;
    }
    printf("scores_v2.bin: %ld bytes\n", file_size("scores_v2.bin"));
    printf("scores_v1.bin: %ld bytes\n", file_size("scores_v1.bin"));
    printf("header of scores_v2.bin: ");
    dump_bytes("scores_v2.bin", 0, 10);
    printf("points of Ada in scores_v2.bin: ");
    dump_bytes("scores_v2.bin", 26, 4);

    load_and_print("scores_v2.bin", score_load_binary);
    load_and_print("scores_v1.bin", score_load_binary);
    load_and_print("scores.txt", score_load_text);

    static const unsigned char bad_magic[] = {'X', 'X', 'X', 'X', 2, 0, 0, 0, 0, 0};
    static const unsigned char bad_version[] = {'S', 'C', 'R', 'B', 9, 0, 0, 0, 0, 0};
    static const unsigned char truncated[] = {'S', 'C', 'R', 'B', 2, 0, 3, 0, 0, 0, 1, 2, 3, 4, 5};
    static const unsigned char huge_count[] = {'S', 'C', 'R', 'B', 2, 0, 0xff, 0xff, 0xff, 0xff};
    if (!write_bytes("bad_magic.bin", bad_magic, sizeof bad_magic) ||
        !write_bytes("bad_version.bin", bad_version, sizeof bad_version) ||
        !write_bytes("truncated.bin", truncated, sizeof truncated) ||
        !write_bytes("huge_count.bin", huge_count, sizeof huge_count)) {
        fprintf(stderr, "could not write the damaged files\n");
        return EXIT_FAILURE;
    }
    load_and_print("bad_magic.bin", score_load_binary);
    load_and_print("bad_version.bin", score_load_binary);
    load_and_print("truncated.bin", score_load_binary);
    load_and_print("huge_count.bin", score_load_binary);
    return EXIT_SUCCESS;
}
```
`host_byte_order` copies the first byte of the integer 1 into a `char`: it is 1 on a little-endian machine. `fseek` to the end plus `ftell` is the usual way to ask a file its size; the C standard does not strictly guarantee it for binary streams, but it works on every desktop system.

## Run it
In `lesson09`. gcc or clang:

**File: terminal**
```bash
gcc -std=c17 -Wall -Wextra -Wpedantic -o app main.c scorefile.c
```
Microsoft compiler:

**File: terminal**
```powershell
cl /nologo /std:c17 /W4 /D_CRT_SECURE_NO_WARNINGS /Fe:app.exe main.c scorefile.c
```
Run: macOS/Linux `./app`, Windows PowerShell `.\app`.

Expected output (typical; `little` assumes a desktop CPU):
```text
host byte order: little
in-memory Score: 24 bytes
scores_v2.bin: 76 bytes
scores_v1.bin: 70 bytes
header of scores_v2.bin: 53 43 52 42 02 00 03 00 00 00
points of Ada in scores_v2.bin: b0 04 00 00
scores_v2.bin:
  Ada 1200 level 3
  Grace 950 level 2
  Linus 400 level 1
scores_v1.bin:
  Ada 1200 level 1
  Grace 950 level 1
  Linus 400 level 1
scores.txt:
  Ada 1200 level 3
  Grace 950 level 2
  Linus 400 level 1
bad_magic.bin: not a score file (bad magic)
bad_version.bin: unsupported version
truncated.bin: file is truncated
huge_count.bin: too many records
```
Open `scores.txt` in your editor: it is readable text. Try to open `scores_v2.bin` as text: you will see the letters `SCRB` and the names, with strange characters between them.

## How it works
The sizes follow from the layout table: 10 + 3 x 22 = 76 and 10 + 3 x 20 = 70. The header bytes read `53 43 52 42` (the ASCII codes of `SCRB`), `02 00` (version 2 in little-endian: low byte first), `03 00 00 00` (count 3). The points of Ada are 1200 = 0x04B0, stored low byte first as `b0 04 00 00`: that is the byte order you can see. The in-memory `Score` is 24 bytes because the compiler pads it to a multiple of 4; the file record is 22. This is exactly why `fwrite(&score, ...)` would make the file depend on the compiler.

Each damaged file triggers a different early return: the first four bytes are wrong (`bad_magic`), the version 9 is unknown (`bad_version`), the header promises 3 records but only 5 bytes follow (`truncated`), and 0xFFFFFFFF records is far above the limit, so the loader refuses *before* allocating anything (`huge_count`). The order of the checks matters: magic first, then version, then count.

**Misconception to drop:** "binary files are smaller and faster, so use binary". Text is easier to debug, diff in version control and repair by hand; binary is compact and quick to parse. Choose binary when size or speed matters or the data is not text; choose text (or JSON) for settings and for anything a person may edit.

> **Why this, not that**
>
> | Choice | This lesson | Alternative and when |
> |---|---|---|
> | Write fields one by one vs `fwrite(struct)` | one by one: portable, no padding, no leaked memory | `fwrite` of a struct only for a throw-away cache on the same machine and compiler |
> | Byte order | little-endian: it is what almost every desktop CPU uses, so reading is a plain copy on them | big-endian ("network byte order") for network protocols and some old formats; pick one and write it in the specification |
> | Fixed-size records | easy to seek to record *n* | length-prefixed or tagged fields (type, length, value) when records vary or you expect many new fields |
> | Version number | one number in the header | feature flags, or a self-describing format such as JSON or Protocol Buffers when many programs exchange the data |
> | Fixed limit on the count | simple, safe | a streaming reader that checks the file size, if files may be large |
> | Write directly to the target | simple (this lesson) | write to a temporary file and rename it over the old one, so a crash cannot leave half a file (`rename` over an existing file differs between Windows and POSIX) |

## Try it
**Set up the exercise.** Create the folder `try09` next to `lesson09`, and in it the file `exercise.c` with the starter code below (the same file is in the repository at `source/c/201-hero-to-super-hero/phase-3-desktop/09-file-formats/exercise/starter/exercise.c`). Windows PowerShell: `New-Item -ItemType Directory -Force -Path "$HOME/code101/c201/try09" | Out-Null; Set-Location "$HOME/code101/c201/try09"`. macOS/Linux: `mkdir -p "$HOME/code101/c201/try09"; cd "$HOME/code101/c201/try09"`. Open only `try09` in your editor.

**Rung 1, guided.** Fill in `put_u32_be` and `get_u32_be`, the **big-endian** versions of the helpers (most significant byte first, as in network protocols). Expected output: `bytes: 12 34 56 78`, `back: 0x12345678`, `high byte only: 4278190080`. Cast to `uint32_t` before you shift: the third line is the test for it.

**File: `exercise.c` (starter)**
```c
#include <inttypes.h>
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>

/* Writes value into four bytes, most significant byte first ("big-endian", network order). */
static void put_u32_be(unsigned char *p, uint32_t value) {
    /* TODO 1: p[0] is the top byte (value >> 24), p[3] is the lowest byte. */
    (void)p;
    (void)value;
}

/* Reads four bytes written by put_u32_be. */
static uint32_t get_u32_be(const unsigned char *p) {
    /* TODO 2: cast each byte to uint32_t BEFORE you shift it. */
    (void)p;
    return 0;
}

int main(void) {
    unsigned char bytes[4] = {0, 0, 0, 0};
    put_u32_be(bytes, 0x12345678u);
    printf("bytes: %02x %02x %02x %02x\n", (unsigned)bytes[0], (unsigned)bytes[1], (unsigned)bytes[2],
           (unsigned)bytes[3]);
    printf("back: 0x%08" PRIx32 "\n", get_u32_be(bytes));

    const unsigned char top_only[4] = {0xff, 0, 0, 0};
    printf("high byte only: %" PRIu32 "\n", get_u32_be(top_only));
    return EXIT_SUCCESS;
}
```
Build in `try09`: `gcc -std=c17 -Wall -Wextra -Wpedantic -o exercise exercise.c` (Microsoft: `cl /nologo /std:c17 /W4 /D_CRT_SECURE_NO_WARNINGS /Fe:exercise.exe exercise.c`); run `./exercise` (Windows PowerShell: `.\exercise`). Before you edit, it prints zeros.

**Rung 2, change.** Add a **version 3** of the binary format to the lesson code: a record gets one more byte, `flags` (store 0). Steps: (1) in the folder that holds `lesson09`, copy the finished lesson to `lesson09_old` (PowerShell `Copy-Item -Recurse "$HOME/code101/c201/lesson09" "$HOME/code101/c201/lesson09_old"`; macOS/Linux `cp -r "$HOME/code101/c201/lesson09" "$HOME/code101/c201/lesson09_old"`); this copy is the "old reader". (2) In `lesson09`, change only the size constants, `score_save_binary`, `score_load_binary` and the check `version != 1 && version != 2`, and add the line `score_save_binary("scores_v3.bin", scores, count, 3);` in `main.c` after the version 1 save; build and run it once. (3) In `lesson09_old`, add the line `load_and_print("../lesson09/scores_v3.bin", score_load_binary);` before `return EXIT_SUCCESS;` at the end of `main.c`, build, run, and read the last output line. Predict that line before you run it. (Hint: `bad_version.bin` is the model.)

**Rung 3, stretch (no single answer).** The binary loader gives up at the first bad record. Decide whether a game that loses its high-score file because of one corrupt record should (a) refuse the whole file, (b) skip bad records, or (c) restore from a backup. Write down the cost of each in code and in what the user may lose.

<details><summary>Solution (rung 1)</summary>

The two function bodies (file `exercise/solution/exercise.c`; everything else is the starter):

```c
static void put_u32_be(unsigned char *p, uint32_t value) {
    p[0] = (unsigned char)((value >> 24) & 0xFFu);
    p[1] = (unsigned char)((value >> 16) & 0xFFu);
    p[2] = (unsigned char)((value >> 8) & 0xFFu);
    p[3] = (unsigned char)(value & 0xFFu);
}

static uint32_t get_u32_be(const unsigned char *p) {
    return ((uint32_t)p[0] << 24) | ((uint32_t)p[1] << 16) | ((uint32_t)p[2] << 8) | (uint32_t)p[3];
}
```
Expected output (typical):
```text
bytes: 12 34 56 78
back: 0x12345678
high byte only: 4278190080
```
`4278190080` is 0xFF000000. If you wrote `p[0] << 24` without the cast, `p[0]` becomes a signed `int`, and `0xFF << 24` does not fit in it: undefined behavior. The cast makes the shift unsigned.

</details>

## Check yourself
1. Why does the loader check `declared > SCORE_MAX_RECORDS` before it calls `calloc`? <details><summary>Answer</summary>A hostile or corrupt file could claim billions of records; the check bounds the allocation by a limit you chose.</details>
2. What is the first byte of a little-endian 32-bit file field holding 1200 (0x04B0)? <details><summary>Answer</summary>`b0`, the least significant byte.</details>
3. A version 2 reader opens a version 3 file. What should it do, and what does this loader do? <details><summary>Answer</summary>Refuse it with a clear error; this loader returns `SCORE_ERR_VERSION`.</details>
4. Find the bug: `fwrite(&score, sizeof score, 1, out)`. <details><summary>Answer</summary>It writes padding bytes, the host byte order and the host's field sizes, so the file layout changes with compiler, CPU and struct edits; it may also write uninitialised padding.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| Typical message: `undefined reference to 'score_save_binary'` | `scorefile.c` is missing from the build command | `gcc ... -o app main.c scorefile.c` |
| `scores_v2.bin: -1 bytes` | The file could not be created, or the program runs in a read-only folder | Run in `lesson09` (check with `pwd`), and check the folder is writable |
| A binary file read on Windows stops early or gets bigger | It was opened in text mode (`"r"`, `"w"`) | Use `"rb"` and `"wb"` |
| `truncated.bin: file is truncated` for a good file | The `count` field says more records than the file holds, or a record size constant is wrong | Compare `RECORD_SIZE_V1`/`V2` with the layout table and the size printed by the program |
| `scores.txt: bad text line` | A name with a space, a minus sign, a blank line, or a missing level in a version 2 file | Edit the line to `Name 123 1` or fix the writer |
| `host byte order: big` | A big-endian machine (rare on desktops) | Nothing to fix: the file helpers do not depend on it |

## Best practice
Specify the format (byte order, sizes, version rules) in writing, serialise field by field, validate every size and count from the file before using it, and make readers accept old versions and refuse unknown ones. Source: SEI CERT C Coding Standard, FIO and INT rules for handling external data https://wiki.sei.cmu.edu/confluence/display/c/SEI+CERT+C+Coding+Standard and cppreference `fread` https://en.cppreference.com/w/c/io/fread

## Going further
- The project in lesson 11 saves its picture in a version-1 binary format built the same way.
- The capstone keeps all tokens in memory and never writes them to disk; [chapter 05](../../../../capstones/desktop-c/tutorials/phase-5-ship/05-hardening-and-packaging.md) discusses what a production credential store would add.

## Summary
- You designed a binary format with a magic number, a version, a count and fixed-size records, and wrote it as a table.
- You wrote integers byte by byte so the file does not depend on byte order or padding, and read it back the same way.
- You made the reader refuse a wrong magic, an unknown version, an absurd count, truncation and trailing data.
- You supported two versions in one reader and wrote the same data as text.

## Next lesson
10. A window and an event loop with SDL3: your first desktop program, driven by keyboard and mouse events.

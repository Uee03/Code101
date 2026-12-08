---
track: c
level: 201
phase: 1
phase_name: data-and-errors
lesson: "02"
title: "Hash tables"
time: "60-75 min"
prerequisites: ["c-201-01"]
versions: { c_standard: "C17", gcc: "11 or newer (or clang, or MSVC 2019 16.8+)" }
verified: 2026-12-06 on Windows 11, gcc 16.2.0, CMake 4.3.1
source: source/c/201-hero-to-super-hero/phase-1-data-and-errors/02-hash-tables/
assets: []
---

# 02. Hash tables


## What you will be able to do
By the end of this lesson you will be able to:
- explain how a hash function and a bucket array turn a string key into a fast lookup;
- build a string-to-int table with chaining that copies its keys, grows itself and frees everything;
- predict the bucket count after a series of inserts from the load-factor rule;
- name the trade-off between chaining and open addressing.

## Recap
1. Why must `ilist_free` read `next` before it frees a node? <details><summary>Answer</summary>Reading it after `free` is a use after free.</details>
2. What does a `Node **link` let you do that a `Node *` does not? <details><summary>Answer</summary>Overwrite the pointer that points at the current node, so the first node needs no special case.</details>
3. Why is the `realloc` result stored in a temporary first? <details><summary>Answer</summary>A failed `realloc` returns `NULL` and must not overwrite the only pointer to the old block.</details>

## Why it matters
"How many times did I see this word?", "which user owns this id?", "have I loaded this file already?": all are lookups by key. Walking an array for each lookup gets slower with every item you add; a hash table keeps the lookup time roughly the same. Real C code uses tables for symbol names, caches and configuration. The capstone [desktop client](../../../../capstones/desktop-c/README.md) leaves them to libraries (cJSON stores objects as linked lists), so this lesson is where you learn what such a library does inside.

## What you will build
A `StrMap` that maps a string to an `int`, and a program that counts the words of a sentence with it.

```mermaid
flowchart LR
    K["key: fox"] --> H["hash_string: 32-bit number"]
    H --> M["number % bucket_count = bucket index"]
    M --> B["bucket array"]
    B --> C0["bucket 0: empty"]
    B --> C1["bucket 1: chain of entries"]
    C1 --> E1["dog 1"] --> E2["fox 1"]
```

## Before you start
- Knowledge: lesson 01 done (growing arrays and linked nodes).
- Tools (nothing new to install): a C17 compiler from [C 101 lesson 01, Step 2](../../101-zero-to-hero/phase-1-foundations/01-hello-c.md#step-2-install-a-c-compiler-and-cmake): gcc 11 or newer, or clang (any recent), or Microsoft `cl` (Visual Studio 2019 16.8 or newer). Check: `gcc --version` (macOS: `clang --version`; Windows route B, in Developer PowerShell for VS 2022: `cl`). Expected first line: `gcc (...) 14.2.0` or any version 11 or newer (MSYS2 starts it with `gcc.exe`), `Apple clang version ...`, or `Microsoft (R) C/C++ Optimizing Compiler Version 19...`.
- Time: 60 to 75 minutes for a first read, typing and the exercise.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/c/201-hero-to-super-hero/phase-1-data-and-errors/02-hash-tables/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- Working folder: `lesson02` under `$HOME/code101/c201`. Recovery: PowerShell `Set-Location "$HOME/code101/c201/lesson02"`; macOS/Linux `cd "$HOME/code101/c201/lesson02"`.

## Steps

### Step 1. Create the working folder
**File: terminal (Windows PowerShell)**
```powershell
New-Item -ItemType Directory -Force -Path "$HOME/code101/c201/lesson02" | Out-Null
Set-Location "$HOME/code101/c201/lesson02"
```

**File: terminal (macOS/Linux)**
```bash
mkdir -p "$HOME/code101/c201/lesson02"
cd "$HOME/code101/c201/lesson02"
```
Expected result: no output. The three files below go into this folder.

### Step 2. The header
Create `strmap.h`. An *entry* holds a key, a value and the next entry in the same bucket. A *bucket* is one slot of the array; entries whose index is the same hang off it as a chain. That is **separate chaining**. `buckets` is a pointer to an array of entry pointers, hence the two stars.

**File: `strmap.h`**
```c
#ifndef STRMAP_H
#define STRMAP_H

#include <stddef.h>

typedef struct StrMapEntry {
    char *key;
    int value;
    struct StrMapEntry *next;
} StrMapEntry;

typedef struct {
    StrMapEntry **buckets;
    size_t bucket_count;
    size_t size;
} StrMap;

int strmap_init(StrMap *map);
void strmap_free(StrMap *map);
int strmap_put(StrMap *map, const char *key, int value);
int strmap_get(const StrMap *map, const char *key, int *out);
int strmap_remove(StrMap *map, const char *key);

#endif
```

### Step 3. The implementation
Create `strmap.c`. Read the helper functions first (`hash_string`, `copy_string`, `find_entry`, `resize`, `grow_if_needed`), then the five public functions.

**File: `strmap.c`**
```c
#include "strmap.h"

#include <stdint.h>
#include <stdlib.h>
#include <string.h>

#define INITIAL_BUCKETS 8

static uint32_t hash_string(const char *text) {
    uint32_t hash = 2166136261u;
    for (; *text != '\0'; text++) {
        hash ^= (unsigned char)*text;
        hash *= 16777619u;
    }
    return hash;
}

static char *copy_string(const char *text) {
    size_t size = strlen(text) + 1;
    char *copy = malloc(size);
    if (copy != NULL) {
        memcpy(copy, text, size);
    }
    return copy;
}

int strmap_init(StrMap *map) {
    map->buckets = calloc(INITIAL_BUCKETS, sizeof *map->buckets);
    map->bucket_count = map->buckets == NULL ? 0 : INITIAL_BUCKETS;
    map->size = 0;
    return map->buckets != NULL;
}

void strmap_free(StrMap *map) {
    for (size_t i = 0; i < map->bucket_count; i++) {
        StrMapEntry *entry = map->buckets[i];
        while (entry != NULL) {
            StrMapEntry *next = entry->next;
            free(entry->key);
            free(entry);
            entry = next;
        }
    }
    free(map->buckets);
    map->buckets = NULL;
    map->bucket_count = 0;
    map->size = 0;
}

static StrMapEntry *find_entry(const StrMap *map, const char *key) {
    if (map->bucket_count == 0) {
        return NULL;
    }
    size_t index = hash_string(key) % map->bucket_count;
    for (StrMapEntry *entry = map->buckets[index]; entry != NULL; entry = entry->next) {
        if (strcmp(entry->key, key) == 0) {
            return entry;
        }
    }
    return NULL;
}

static int resize(StrMap *map, size_t new_count) {
    if (new_count > SIZE_MAX / sizeof(StrMapEntry *)) {
        return 0;
    }
    StrMapEntry **fresh = calloc(new_count, sizeof *fresh);
    if (fresh == NULL) {
        return 0;
    }
    for (size_t i = 0; i < map->bucket_count; i++) {
        StrMapEntry *entry = map->buckets[i];
        while (entry != NULL) {
            StrMapEntry *next = entry->next;
            size_t index = hash_string(entry->key) % new_count;
            entry->next = fresh[index];
            fresh[index] = entry;
            entry = next;
        }
    }
    free(map->buckets);
    map->buckets = fresh;
    map->bucket_count = new_count;
    return 1;
}

/* Grows at a load of three quarters. If growing fails the table still works, only slower. */
static void grow_if_needed(StrMap *map) {
    if (map->bucket_count > SIZE_MAX / 2) {
        return;
    }
    if (map->size >= map->bucket_count - map->bucket_count / 4) {
        (void)resize(map, map->bucket_count * 2);
    }
}

int strmap_put(StrMap *map, const char *key, int value) {
    StrMapEntry *found = find_entry(map, key);
    if (found != NULL) {
        found->value = value;
        return 1;
    }
    if (map->bucket_count == 0) {
        return 0;
    }
    grow_if_needed(map);
    StrMapEntry *entry = malloc(sizeof *entry);
    if (entry == NULL) {
        return 0;
    }
    entry->key = copy_string(key);
    if (entry->key == NULL) {
        free(entry);
        return 0;
    }
    size_t index = hash_string(key) % map->bucket_count;
    entry->value = value;
    entry->next = map->buckets[index];
    map->buckets[index] = entry;
    map->size++;
    return 1;
}

int strmap_get(const StrMap *map, const char *key, int *out) {
    const StrMapEntry *entry = find_entry(map, key);
    if (entry == NULL) {
        return 0;
    }
    *out = entry->value;
    return 1;
}

int strmap_remove(StrMap *map, const char *key) {
    if (map->bucket_count == 0) {
        return 0;
    }
    StrMapEntry **link = &map->buckets[hash_string(key) % map->bucket_count];
    while (*link != NULL) {
        if (strcmp((*link)->key, key) == 0) {
            StrMapEntry *dead = *link;
            *link = dead->next;
            free(dead->key);
            free(dead);
            map->size--;
            return 1;
        }
        link = &(*link)->next;
    }
    return 0;
}
```
What to notice:
- **The hash function.** `hash_string` is FNV-1a: start from a fixed number, then for every byte XOR it in and multiply by a prime. `uint32_t` arithmetic wraps around on overflow, and for *unsigned* types that is defined behaviour, so this is safe. (For `int` the same overflow would be undefined behaviour: lesson 05.) The cast `(unsigned char)*text` stops a negative `char` from sign-extending into the high bits.
- **From hash to bucket.** `hash % bucket_count` maps the 32-bit number to `0 .. bucket_count-1`. Two different keys may land in the same bucket: a **collision**. Chaining handles it by keeping both in the chain; `find_entry` walks the chain and compares keys with `strcmp`.
- **The table owns its keys.** `copy_string` makes a private copy. If the table stored the caller's `char *` instead, `strtok` or a reused buffer in the caller would silently change keys inside the table.
- **Growing.** `grow_if_needed` doubles the bucket count when `size` reaches three quarters of it (`bucket_count - bucket_count / 4` is 6 when there are 8 buckets). `resize` does not copy entries: it relinks each existing entry into the new array, so the only allocation that can fail is the new bucket array. If that fails, `strmap_put` carries on with the old, more crowded array. The table gets slower, not wrong.
- **Failure on every path.** `strmap_init` can fail (returns 0, leaves `bucket_count` at 0), and every other function checks for `bucket_count == 0` so that a caller who ignored the failure does not divide by zero. `strmap_put` frees the half-built entry if the key copy fails.

### Step 4. The program
Create `main.c`. It splits a sentence into words with `strtok` (which writes `'\0'` into the array it splits, so the sentence is a modifiable `char` array, not a string literal), counts each word, then looks three words up.

**Predict before you run:** how many distinct words are in the sentence, how many times does `the` appear, and how many buckets will the table have at the end? Use the rule: grow before inserting a new key when `size` is already 6 (8 buckets) or 12 (16 buckets).

**File: `main.c`**
```c
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

#include "strmap.h"

int main(void) {
    char text[] = "the quick brown fox jumps over the lazy dog the end";
    StrMap map;
    if (!strmap_init(&map)) {
        fprintf(stderr, "out of memory\n");
        return EXIT_FAILURE;
    }

    for (char *word = strtok(text, " "); word != NULL; word = strtok(NULL, " ")) {
        int count = 0;
        if (!strmap_get(&map, word, &count)) {
            count = 0;
        }
        if (!strmap_put(&map, word, count + 1)) {
            fprintf(stderr, "out of memory\n");
            strmap_free(&map);
            return EXIT_FAILURE;
        }
    }

    printf("distinct words: %zu\n", map.size);
    printf("buckets: %zu\n", map.bucket_count);

    const char *queries[] = {"the", "fox", "cat"};
    for (size_t i = 0; i < sizeof queries / sizeof queries[0]; i++) {
        int count = 0;
        if (strmap_get(&map, queries[i], &count)) {
            printf("%s: %d\n", queries[i], count);
        } else {
            printf("%s: not found\n", queries[i]);
        }
    }

    if (!strmap_remove(&map, "the")) {
        fprintf(stderr, "remove failed\n");
    }
    printf("after remove, distinct words: %zu\n", map.size);

    strmap_free(&map);
    return EXIT_SUCCESS;
}
```
`strtok` keeps hidden state between calls, so it is not safe when two parts of a program (or two threads) tokenize at once; here it is the shortest correct tool.

## Run it
In `lesson02`. gcc or clang:

**File: terminal**
```bash
gcc -std=c17 -Wall -Wextra -Wpedantic -o app main.c strmap.c
```
Microsoft compiler:

**File: terminal**
```powershell
cl /nologo /std:c17 /W4 /D_CRT_SECURE_NO_WARNINGS /Fe:app.exe main.c strmap.c
```
Run: macOS/Linux `./app`, Windows PowerShell `.\app`.

Expected output (typical):
```text
distinct words: 9
buckets: 16
the: 3
fox: 1
cat: not found
after remove, distinct words: 8
```

## How it works
Nine different words are inserted in this order: the, quick, brown, fox, jumps, over, lazy, dog, end (the repeats only update a value). The table starts with 8 buckets, growth triggers when `size` is 6 before a new key, which happens when `lazy` arrives (the seventh distinct word). So the table doubles once, to 16, and 9 entries in 16 buckets is below the three-quarters limit of 12. The output does not depend on *which* bucket a word lands in, only on the rule. If you printed the bucket index of each word you would see the effect of the hash function, and that depends on the real hash values, so this lesson does not claim any.

**Misconception to drop:** "a hash table lookup is always one step". It is one step on average while chains are short. The load-factor rule keeps the average chain under one entry; a bad hash function that sends many keys to one bucket turns the table into a linked list. And the order of iteration over a hash table is not insertion order and may change after a resize, so never rely on it.

> **Why this, not that**
>
> | | Separate chaining (this lesson) | Open addressing (exercise) |
> |---|---|---|
> | Where colliding items go | a chain hanging off the bucket | the next free slot in the same array |
> | Memory | one node per item, scattered | one array, items packed (cache friendly) |
> | Deleting | unlink one node | needs a "deleted" marker, or the search chain breaks |
> | Behaviour when nearly full | chains get longer, still works | slows sharply; must grow earlier |
> | Typical choice in C libraries | simple, forgiving | fast, used when deletes are rare |
>
> Both need a good hash function, a load-factor rule and a decision about who owns the keys.
>
> **Why FNV-1a and not something stronger?** It is eight lines and spreads typical text well. It is **not** safe against an attacker who picks keys that all collide (hash flooding). For input from the network use a keyed hash such as SipHash from a library, and never invent your own.

## Try it
**Set up the exercise.** Create the folder `try02` next to `lesson02`, and in it the file `exercise.c` with the starter code below (the same file is in the repository at `source/c/201-hero-to-super-hero/phase-1-data-and-errors/02-hash-tables/exercise/starter/exercise.c`). Windows PowerShell: `New-Item -ItemType Directory -Force -Path "$HOME/code101/c201/try02" | Out-Null; Set-Location "$HOME/code101/c201/try02"`. macOS/Linux: `mkdir -p "$HOME/code101/c201/try02"; cd "$HOME/code101/c201/try02"`. Open only `try02` in your editor.

**Rung 1, guided.** Fill in `set_add` and `set_contains` for a small open-addressing set of non-negative integers with 8 slots, using **linear probing**: start at `value % SET_SLOTS`, then try the next slot, wrapping around, for at most `SET_SLOTS` steps. `set_add` stores the value in the first unused slot, and returns 1 without storing if it meets the same value first; it returns 0 for a negative value or a full table. `set_contains` stops at the first unused slot. Expected output: `could not add 100`, `count: 8`, `contains 21: yes`, `contains 14: no`.

**File: `exercise.c` (starter)**
```c
#include <stdio.h>
#include <stdlib.h>

#define SET_SLOTS 8

typedef struct {
    int values[SET_SLOTS];
    unsigned char used[SET_SLOTS];
    size_t count;
} IntSet;

static void set_init(IntSet *set) {
    for (size_t i = 0; i < SET_SLOTS; i++) {
        set->values[i] = 0;
        set->used[i] = 0;
    }
    set->count = 0;
}

/* Adds a value of 0 or more. Returns 1 if it is now in the set, 0 if the value is
   negative or the set is full. Adding a value that is already there is not an error. */
static int set_add(IntSet *set, int value) {
    /* TODO: start at value % SET_SLOTS and probe forward, wrapping around, for at most SET_SLOTS steps.
       Store the value in the first unused slot; return 1 if you meet the same value first. */
    (void)set;
    (void)value;
    return 0;
}

/* Returns 1 if the value is in the set. An unused slot ends the search. */
static int set_contains(const IntSet *set, int value) {
    /* TODO: probe exactly like set_add, but never store anything. */
    (void)set;
    (void)value;
    return 0;
}

int main(void) {
    IntSet set;
    set_init(&set);

    const int input[] = {5, 13, 21, 6, 5, 1, 2, 3, 4, 100};
    for (size_t i = 0; i < sizeof input / sizeof input[0]; i++) {
        if (!set_add(&set, input[i])) {
            printf("could not add %d\n", input[i]);
        }
    }
    printf("count: %zu\n", set.count);
    printf("contains 21: %s\n", set_contains(&set, 21) ? "yes" : "no");
    printf("contains 14: %s\n", set_contains(&set, 14) ? "yes" : "no");
    return EXIT_SUCCESS;
}
```
Build in `try02`: `gcc -std=c17 -Wall -Wextra -Wpedantic -o exercise exercise.c` (Microsoft: `cl /nologo /std:c17 /W4 /D_CRT_SECURE_NO_WARNINGS /Fe:exercise.exe exercise.c`); run `./exercise` (Windows PowerShell: `.\exercise`). Before you edit, the program prints `could not add` ten times and `count: 0`.

**Rung 2, change.** In the finished `StrMap` program, add `int strmap_increment(StrMap *map, const char *key, int delta)` that finds the entry (or creates it with 0) and adds `delta`, so that `main.c` no longer needs a `get` followed by a `put` (two hash computations). Keep the same expected output.

**Rung 3, stretch (no single answer).** The table never shrinks. Decide on a rule (for example "halve when the load falls below one eighth") and write down what it costs: an extra `calloc` that can fail, a risk of grow-shrink flapping around the threshold, and the moment you would rather leave memory alone.

<details><summary>Solution (rung 1)</summary>

Only the two function bodies change; the rest of the file is the starter (the solution file is `exercise/solution/exercise.c`):

```c
static int set_add(IntSet *set, int value) {
    if (value < 0) {
        return 0;
    }
    size_t start = (size_t)value % SET_SLOTS;
    for (size_t step = 0; step < SET_SLOTS; step++) {
        size_t slot = (start + step) % SET_SLOTS;
        if (!set->used[slot]) {
            set->values[slot] = value;
            set->used[slot] = 1;
            set->count++;
            return 1;
        }
        if (set->values[slot] == value) {
            return 1;
        }
    }
    return 0;
}

static int set_contains(const IntSet *set, int value) {
    if (value < 0) {
        return 0;
    }
    size_t start = (size_t)value % SET_SLOTS;
    for (size_t step = 0; step < SET_SLOTS; step++) {
        size_t slot = (start + step) % SET_SLOTS;
        if (!set->used[slot]) {
            return 0;
        }
        if (set->values[slot] == value) {
            return 1;
        }
    }
    return 0;
}
```
Expected output (typical):
```text
could not add 100
count: 8
contains 21: yes
contains 14: no
```
Trace: 5, 13 and 21 all start at slot 5, so they land in slots 5, 6 and 7; 6 starts at slot 6, finds 6 and 7 taken, and lands in slot 0. The second `5` is found and ignored. 1, 2, 3, 4 fill the rest, so the table is full and `100` (start slot 4) fails after eight probes. `14` (start slot 6) is not found because the loop gives up after `SET_SLOTS` steps even though no slot is unused: that step limit is what makes the search terminate on a full table.

</details>

## Check yourself
1. Why does the table copy every key? <details><summary>Answer</summary>So that later changes to the caller's buffer (for example by `strtok`) cannot change keys inside the table, and the table can free its own memory.</details>
2. Why is `hash *= 16777619u` safe in `hash_string`? <details><summary>Answer</summary>`hash` is `uint32_t`, an unsigned type, whose overflow is defined to wrap around. The same thing with `int` would be undefined behaviour.</details>
3. A table has 16 buckets and holds 12 entries. What happens on the next new key? <details><summary>Answer</summary>`size` (12) is at least `16 - 16/4` (12), so the table doubles to 32 buckets before the entry is inserted.</details>
4. Why does `strmap_get` take `const StrMap *` but return the value through `int *out`? <details><summary>Answer</summary>Looking something up must not change the table (const), and the return value is already used for "found or not", so the value comes out through a pointer.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| Typical message: `undefined reference to 'strmap_put'` | `strmap.c` is missing from the build command | `gcc ... -o app main.c strmap.c` |
| Division by zero crash in `find_entry` | A table whose `strmap_init` failed (or that was freed) was used and the `bucket_count == 0` guard was removed | Keep the guard; check the result of `strmap_init` |
| Keys change or vanish after `strtok` | The table stored the caller's pointer instead of a copy | Keep `copy_string` |
| Lookups find nothing after a resize | Entries were rehashed with the *old* bucket count | Use `new_count` in `resize` |
| Every word is counted as 0 (`the: 0`) | `put` was called with `count` instead of `count + 1` | Check the call in `main.c` |

## Best practice
Make the data structure own its keys, bound its growth, and say in a comment what happens when growing fails. For anything an outsider can feed with keys, use a keyed hash, not FNV. Source: SEI CERT C Coding Standard https://wiki.sei.cmu.edu/confluence/display/c/SEI+CERT+C+Coding+Standard and cppreference `calloc` https://en.cppreference.com/w/c/memory/calloc

## Going further
- Count the words of a text file instead of a fixed sentence: read it line by line with `fgets` (C 101 lesson 11), split each line with `strtok(line, " \n")`, and feed the words to the same `strmap_get`/`strmap_put` code. Check your total against `wc -w file.txt` (macOS/Linux) or `(Get-Content file.txt | Measure-Object -Word).Words` (Windows PowerShell).
- The desktop capstone parses JSON with cJSON, whose objects are linked lists: a good place to ask "would a table help here?" ([chapter 02](../../../../capstones/desktop-c/tutorials/phase-2-http-json/02-http-and-json.md)).

## Summary
- You explained how a hash, a modulo and a bucket array give a lookup by key.
- You built a table with chaining that owns its keys, grows at a load of three quarters and frees everything.
- You predicted the final bucket count (16) from the growth rule.
- You compared chaining with open addressing by writing a small open-addressing set.

## Next lesson
03. Error-handling patterns: return codes, `errno` and `goto cleanup`, so that a function with several resources frees all of them on every path.

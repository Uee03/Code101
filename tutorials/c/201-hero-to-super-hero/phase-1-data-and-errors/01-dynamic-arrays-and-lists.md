---
track: c
level: 201
phase: 1
phase_name: data-and-errors
lesson: "01"
title: "Dynamic arrays and linked lists"
time: "55-70 min"
prerequisites: ["c-101-07", "c-101-08", "c-101-10"]
versions: { c_standard: "C17", gcc: "11 or newer (or clang, or MSVC 2019 16.8+)" }
verified: 2026-12-06 on Windows 11, gcc 16.2.0, CMake 4.3.1
source: source/c/201-hero-to-super-hero/phase-1-data-and-errors/01-dynamic-arrays-and-lists/
assets: []
---

# 01. Dynamic arrays and linked lists


## What you will be able to do
By the end of this lesson you will be able to:
- build a growable array (`IntVec`) whose growth cannot overflow and whose failed `realloc` loses nothing;
- build a singly linked list (`IntList`) and remove a node with a pointer to the link instead of a special case for the head;
- choose between the two for a given job and say why;
- predict the length and capacity of an array after a series of pushes.

## Recap
1. What does `realloc(NULL, n)` do? <details><summary>Answer</summary>It behaves like `malloc(n)`; that is why a list that starts empty can use the same code path.</details>
2. Which operator reaches a field through a pointer? <details><summary>Answer</summary>`->`; `p->x` means `(*p).x`.</details>
3. What must happen to every block that `malloc` returned? <details><summary>Answer</summary>Exactly one `free`, by whoever owns the block.</details>

## Why it matters
Almost every program keeps "a number of things that I do not know in advance". C has no built-in list, so you build one, and the choice you make decides speed, memory use and how many ways the code can fail. In the capstone [desktop client](../../../../capstones/desktop-c/README.md) the lists and text buffers that grow while the program runs rest on the same idea (counted allocation, checked sizes). The lessons that follow (hash table, error handling, sanitizers) reuse the habits you form here: check every size, keep one owner per block, free in one place.

## What you will build
Two small modules, `ivec` (a growable array of `int`) and `ilist` (a singly linked list of `int`), and a `main.c` that fills both with the same numbers, removes one, reverses the list and prints what happened.

```mermaid
flowchart LR
    subgraph ARRAY["IntVec: one block, neighbours in memory"]
        direction LR
        A0["10"] --- A1["20"] --- A2["30"] --- A3["40"] --- A4["free room"]
    end
    subgraph LIST["IntList: separate nodes joined by pointers"]
        direction LR
        H["head"] --> N1["60 | next"] --> N2["50 | next"] --> N3["40 | NULL"]
    end
```

## Before you start
- Knowledge: C 101 finished through lesson 10 (pointers, structs, headers, `malloc`/`realloc`/`free`).
- Tools (nothing new to install): a C17 compiler from [C 101 lesson 01, Step 2](../../101-zero-to-hero/phase-1-foundations/01-hello-c.md#step-2-install-a-c-compiler-and-cmake): gcc 11 or newer, or clang (any recent), or Microsoft `cl` (Visual Studio 2019 16.8 or newer). Check, in the terminal you use for the lessons (Windows route A: Windows PowerShell; route B: Developer PowerShell for VS 2022): `gcc --version` (macOS: `clang --version`; route B: `cl`). Expected first line: `gcc (...) 14.2.0` or any version 11 or newer (MSYS2 starts it with `gcc.exe`), `Apple clang version ...`, or `Microsoft (R) C/C++ Optimizing Compiler Version 19...`. If the command is not found, repeat that step before you continue.
- Time: 55 to 70 minutes for a first read, typing and the exercise.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/c/201-hero-to-super-hero/phase-1-data-and-errors/01-dynamic-arrays-and-lists/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- Working folder: `lesson01` under `$HOME/code101/c201`. Recovery: PowerShell `Set-Location "$HOME/code101/c201/lesson01"`; macOS/Linux `cd "$HOME/code101/c201/lesson01"`.

## Steps

### Step 1. Create the working folder
**File: terminal (Windows PowerShell)**
```powershell
New-Item -ItemType Directory -Force -Path "$HOME/code101/c201/lesson01" | Out-Null
Set-Location "$HOME/code101/c201/lesson01"
```

**File: terminal (macOS/Linux)**
```bash
mkdir -p "$HOME/code101/c201/lesson01"
cd "$HOME/code101/c201/lesson01"
```
Expected result: no output. Open only this folder in your editor. All five files below go directly into it.

### Step 2. The array header
Create `ivec.h`. The struct is visible on purpose in this lesson (lesson 04 shows how to hide it). `data` points at the block, `len` is how many ints are in use, `cap` is how many fit. Functions that can fail return `1` for success and `0` for failure, as in C 101; lesson 03 replaces that with error codes that say *why*.

**File: `ivec.h`**
```c
#ifndef IVEC_H
#define IVEC_H

#include <stddef.h>

typedef struct {
    int *data;
    size_t len;
    size_t cap;
} IntVec;

void ivec_init(IntVec *vec);
void ivec_free(IntVec *vec);
int ivec_push(IntVec *vec, int value);
int ivec_get(const IntVec *vec, size_t index, int *out);
int ivec_remove(IntVec *vec, size_t index);

#endif
```

### Step 3. The array implementation
Create `ivec.c`. Read it in this order: `ivec_grow` is the only function that allocates; `ivec_push` calls it only when the array is full; `ivec_get` and `ivec_remove` check the index before they touch memory.

**File: `ivec.c`**
```c
#include "ivec.h"

#include <stdint.h>
#include <stdlib.h>
#include <string.h>

void ivec_init(IntVec *vec) {
    vec->data = NULL;
    vec->len = 0;
    vec->cap = 0;
}

void ivec_free(IntVec *vec) {
    free(vec->data);
    ivec_init(vec);
}

static int ivec_grow(IntVec *vec) {
    if (vec->cap > SIZE_MAX / 2) {
        return 0;
    }
    size_t new_cap = vec->cap == 0 ? 4 : vec->cap * 2;
    if (new_cap > SIZE_MAX / sizeof *vec->data) {
        return 0;
    }
    int *bigger = realloc(vec->data, new_cap * sizeof *bigger);
    if (bigger == NULL) {
        return 0;
    }
    vec->data = bigger;
    vec->cap = new_cap;
    return 1;
}

int ivec_push(IntVec *vec, int value) {
    if (vec->len == vec->cap && !ivec_grow(vec)) {
        return 0;
    }
    vec->data[vec->len] = value;
    vec->len++;
    return 1;
}

int ivec_get(const IntVec *vec, size_t index, int *out) {
    if (index >= vec->len) {
        return 0;
    }
    *out = vec->data[index];
    return 1;
}

int ivec_remove(IntVec *vec, size_t index) {
    if (index >= vec->len) {
        return 0;
    }
    memmove(&vec->data[index], &vec->data[index + 1], (vec->len - index - 1) * sizeof *vec->data);
    vec->len--;
    return 1;
}
```
What each part does:
- `ivec_free` frees the block and calls `ivec_init`, so a second `ivec_free` frees `NULL`, which is allowed and does nothing. That makes cleanup code forgiving.
- `SIZE_MAX` (from `<stdint.h>`) is the largest `size_t`. The two `if` lines in `ivec_grow` stop `cap * 2` and `new_cap * sizeof(int)` from wrapping around to a small number, which would allocate a block that is too small and then write past its end. Unsigned overflow is defined in C (it wraps), so the compiler will not warn you: the check is your job.
- `bigger` receives the `realloc` result. If you wrote `vec->data = realloc(vec->data, ...)` and `realloc` failed, `vec->data` would become `NULL` and the old block would be lost forever (a leak). With `bigger` the old block stays valid when growing fails.
- The cap doubles (4, 8, 16, ...). Doubling means a push copies the whole array only now and then, so the average cost of a push stays small ("amortised constant time"). Growing by 1 each time would copy everything on every push.
- `memmove` copies bytes even when the source and the destination overlap; `memcpy` does not allow that. `(vec->len - index - 1)` is how many ints sit after the removed one; the index check above guarantees it cannot go below zero.

### Step 4. The list header
Create `ilist.h`. A node holds one value and a pointer to the next node. The list itself holds the pointer to the first node (`head`) and a length counter. `struct IntNode` needs its tag name inside the struct because `IntNode` does not exist yet at that point.

**File: `ilist.h`**
```c
#ifndef ILIST_H
#define ILIST_H

#include <stddef.h>

typedef struct IntNode {
    int value;
    struct IntNode *next;
} IntNode;

typedef struct {
    IntNode *head;
    size_t len;
} IntList;

void ilist_init(IntList *list);
void ilist_free(IntList *list);
int ilist_push_front(IntList *list, int value);
int ilist_remove_first(IntList *list, int value);
int ilist_contains(const IntList *list, int value);
void ilist_reverse(IntList *list);

#endif
```

### Step 5. The list implementation
Create `ilist.c`. Two ideas matter here. First, every node is its own `malloc`, so the list owns `len` separate blocks and `ilist_free` must visit them all and read `next` *before* freeing a node. Second, `ilist_remove_first` keeps `link`, a pointer to the pointer that points at the current node (it starts as `&list->head`). To unlink a node you overwrite `*link`, so the first node and a middle node are handled by the same line.

**File: `ilist.c`**
```c
#include "ilist.h"

#include <stdlib.h>

void ilist_init(IntList *list) {
    list->head = NULL;
    list->len = 0;
}

void ilist_free(IntList *list) {
    IntNode *node = list->head;
    while (node != NULL) {
        IntNode *next = node->next;
        free(node);
        node = next;
    }
    ilist_init(list);
}

int ilist_push_front(IntList *list, int value) {
    IntNode *node = malloc(sizeof *node);
    if (node == NULL) {
        return 0;
    }
    node->value = value;
    node->next = list->head;
    list->head = node;
    list->len++;
    return 1;
}

int ilist_remove_first(IntList *list, int value) {
    IntNode **link = &list->head;
    while (*link != NULL) {
        if ((*link)->value == value) {
            IntNode *dead = *link;
            *link = dead->next;
            free(dead);
            list->len--;
            return 1;
        }
        link = &(*link)->next;
    }
    return 0;
}

int ilist_contains(const IntList *list, int value) {
    for (const IntNode *node = list->head; node != NULL; node = node->next) {
        if (node->value == value) {
            return 1;
        }
    }
    return 0;
}

void ilist_reverse(IntList *list) {
    IntNode *previous = NULL;
    IntNode *current = list->head;
    while (current != NULL) {
        IntNode *next = current->next;
        current->next = previous;
        previous = current;
        current = next;
    }
    list->head = previous;
}
```
- `ilist_push_front` puts the new node before the old head: it never walks the list, so it is cheap however long the list is. It also means the list prints in the opposite order to the pushes.
- `ilist_reverse` re-points every `next` backwards while remembering the node it is about to lose (`next`). No allocation, so it cannot fail.

### Step 6. The program
Create `main.c`. It pushes 10, 20, ..., 60 into both containers, prints them, removes the value 20 from each (position 1 in the array, by value in the list), reverses the list and asks the array for an index that does not exist.

**Predict before you run:** write down the `len` and `cap` of the array after six pushes, and the order of the numbers in the list. Hint: the array starts with room for 4 and doubles; the list pushes at the front.

**File: `main.c`**
```c
#include <stdio.h>
#include <stdlib.h>

#include "ilist.h"
#include "ivec.h"

static void print_vec(const IntVec *vec) {
    printf("vec  (len %zu, cap %zu):", vec->len, vec->cap);
    for (size_t i = 0; i < vec->len; i++) {
        printf(" %d", vec->data[i]);
    }
    printf("\n");
}

static void print_list(const IntList *list) {
    printf("list (len %zu):", list->len);
    for (const IntNode *node = list->head; node != NULL; node = node->next) {
        printf(" %d", node->value);
    }
    printf("\n");
}

int main(void) {
    IntVec vec;
    IntList list;
    ivec_init(&vec);
    ilist_init(&list);

    int ok = 1;
    for (int i = 1; i <= 6 && ok; i++) {
        ok = ivec_push(&vec, i * 10) && ilist_push_front(&list, i * 10);
    }
    if (!ok) {
        fprintf(stderr, "out of memory\n");
        ivec_free(&vec);
        ilist_free(&list);
        return EXIT_FAILURE;
    }
    print_vec(&vec);
    print_list(&list);

    if (!ivec_remove(&vec, 1) || !ilist_remove_first(&list, 20)) {
        fprintf(stderr, "remove failed\n");
    }
    print_vec(&vec);
    print_list(&list);

    ilist_reverse(&list);
    print_list(&list);

    int value = 0;
    if (!ivec_get(&vec, 99, &value)) {
        printf("vec index 99: out of range\n");
    }
    printf("list contains 40: %s\n", ilist_contains(&list, 40) ? "yes" : "no");

    ivec_free(&vec);
    ilist_free(&list);
    return EXIT_SUCCESS;
}
```
`%zu` prints a `size_t`. The `&&` in the loop stops at the first failure and `ok` carries it out of the loop.

## Run it
Build in `lesson01`. gcc or clang (Linux, macOS, Windows with MSYS2):

**File: terminal**
```bash
gcc -std=c17 -Wall -Wextra -Wpedantic -o app main.c ivec.c ilist.c
```
Microsoft compiler (Developer PowerShell for VS):

**File: terminal**
```powershell
cl /nologo /std:c17 /W4 /D_CRT_SECURE_NO_WARNINGS /Fe:app.exe main.c ivec.c ilist.c
```
No output means the build worked (`cl` also prints the names of the files it compiles). Run: macOS/Linux `./app`, Windows PowerShell `.\app`.

Expected output (typical):
```text
vec  (len 6, cap 8): 10 20 30 40 50 60
list (len 6): 60 50 40 30 20 10
vec  (len 5, cap 8): 10 30 40 50 60
list (len 5): 60 50 40 30 10
list (len 5): 10 30 40 50 60
vec index 99: out of range
list contains 40: yes
```

## How it works
Follow the six pushes. The array starts with `cap` 0, so the first push grows it to 4. The fifth push finds `len == cap`, so `ivec_grow` doubles to 8 and `realloc` may move the block. The sixth push fits. Removing index 1 shifts the four numbers after it one place left (`memmove`) and leaves the capacity alone: capacity never shrinks here.

The list never has spare room. Each push allocates exactly one node, and `len` counts nodes. After `ilist_reverse` the list reads in the same order as the array.

**Misconception to drop:** "a linked list is faster than an array". For most programs on today's CPUs the opposite is true. An array's neighbours sit together, so the processor's cache loads many of them with one memory read; list nodes are scattered, so almost every step is a separate cache miss. A list wins only when you insert or remove in the middle very often *and* already hold a pointer to the place, or when elements must never move in memory.

> **Why this, not that**
>
> | | Growable array (`IntVec`) | Singly linked list (`IntList`) |
> |---|---|---|
> | Read item *i* | one step | walk *i* nodes |
> | Add at the end | cheap on average, occasional copy | needs a tail pointer (not in this lesson) |
> | Add at the front | copies everything | one allocation, no copy |
> | Remove in the middle | shifts the tail | unlink, if you hold the link |
> | Memory per item | the item only | the item plus a pointer plus allocator overhead |
> | Pointers to items stay valid after a push? | **No**, `realloc` may move the block | Yes |
> | Failure points | one `realloc` per growth | one `malloc` per item |
>
> Default to the array. Keep the list for the cases in the last paragraph above. Keeping `index` numbers instead of pointers into an array avoids the "pointer invalidated by growth" bug.

## Try it
**Set up the exercise.** Create the folder `try01` next to `lesson01`, and in it the file `exercise.c` with the starter code below (the same file is in the repository at `source/c/201-hero-to-super-hero/phase-1-data-and-errors/01-dynamic-arrays-and-lists/exercise/starter/exercise.c`). Windows PowerShell: `New-Item -ItemType Directory -Force -Path "$HOME/code101/c201/try01" | Out-Null; Set-Location "$HOME/code101/c201/try01"`. macOS/Linux: `mkdir -p "$HOME/code101/c201/try01"; cd "$HOME/code101/c201/try01"`. Open only `try01` in your editor and save the file with Ctrl+S (Cmd+S on macOS).

**Rung 1, guided.** The starter has a working list but `remove_all` is a stub that returns 0. Implement it so that it removes **every** node equal to `target` and returns how many it removed. Use the `Node **link` technique from Step 5, and do not advance `link` after you unlink a node (the next node now sits in the same link). Expected output: the list `2 3 2 2 1` becomes `3 1`, and the program prints `removed 3`.

**File: `exercise.c` (starter)**
```c
#include <stdio.h>
#include <stdlib.h>

typedef struct Node {
    int value;
    struct Node *next;
} Node;

static int push_front(Node **head, int value) {
    Node *node = malloc(sizeof *node);
    if (node == NULL) {
        return 0;
    }
    node->value = value;
    node->next = *head;
    *head = node;
    return 1;
}

/* Removes every node whose value equals target and returns how many were removed. */
static size_t remove_all(Node **head, int target) {
    /* TODO: walk the list with a Node **link so the head needs no special case,
       free each matching node and count it. */
    (void)head;
    (void)target;
    return 0;
}

static void print_list(const Node *head) {
    printf("list:");
    for (const Node *node = head; node != NULL; node = node->next) {
        printf(" %d", node->value);
    }
    printf("\n");
}

static void free_list(Node *head) {
    while (head != NULL) {
        Node *next = head->next;
        free(head);
        head = next;
    }
}

int main(void) {
    Node *head = NULL;
    const int input[] = {1, 2, 2, 3, 2};
    for (size_t i = 0; i < sizeof input / sizeof input[0]; i++) {
        if (!push_front(&head, input[i])) {
            fprintf(stderr, "out of memory\n");
            free_list(head);
            return EXIT_FAILURE;
        }
    }
    print_list(head);
    size_t removed = remove_all(&head, 2);
    printf("removed %zu\n", removed);
    print_list(head);
    free_list(head);
    return EXIT_SUCCESS;
}
```
Build in `try01`: `gcc -std=c17 -Wall -Wextra -Wpedantic -o exercise exercise.c` (Microsoft: `cl /nologo /std:c17 /W4 /D_CRT_SECURE_NO_WARNINGS /Fe:exercise.exe exercise.c`); run `./exercise` (Windows PowerShell: `.\exercise`). Before the TODO is done it prints `list: 2 3 2 2 1`, `removed 0` and `list: 2 3 2 2 1`.

**Rung 2, change.** In the finished program add `int ivec_insert(IntVec *vec, size_t index, int value)` that inserts at `index` (allowed range: 0 up to and including `len`), growing first when full and using `memmove` to open a gap. Call it in `main.c` right after the `ivec_remove` call (the array is then `10 30 40 50 60`) to insert 25 at index 2 and print the array again. Expected output of that extra `print_vec`: `vec  (len 6, cap 8): 10 30 25 40 50 60`. Predict `len` and `cap` before you run.

**Rung 3, stretch (no single answer).** Pushing at the *end* of `IntList` walks the whole list. Design a change that makes it cheap. What new field does `IntList` need, and which functions must keep it correct (think about `ilist_remove_first` removing the last node)? Write down which functions you had to touch; that count is the real cost of the feature.

<details><summary>Solution (rung 1)</summary>

The rest of `exercise.c` stays exactly as in the starter; only `remove_all` changes (the solution file is `exercise/solution/exercise.c`):

```c
/* Removes every node whose value equals target and returns how many were removed. */
static size_t remove_all(Node **head, int target) {
    size_t removed = 0;
    Node **link = head;
    while (*link != NULL) {
        if ((*link)->value == target) {
            Node *dead = *link;
            *link = dead->next;
            free(dead);
            removed++;
        } else {
            link = &(*link)->next;
        }
    }
    return removed;
}
```
Expected output (typical):
```text
list: 2 3 2 2 1
removed 3
list: 3 1
```
The `else` is the point: after an unlink, `*link` already names the next node, so `link` must not move; it moves only when the current node stays.

</details>

## Check yourself
1. Why does `ivec_grow` store the `realloc` result in `bigger` first? <details><summary>Answer</summary>If `realloc` fails it returns `NULL` and the old block is still valid; assigning straight to `vec->data` would lose the only pointer to it.</details>
2. After 9 pushes into an empty `IntVec`, what are `len` and `cap`? <details><summary>Answer</summary>`len` 9 and `cap` 16 (4, then 8, then 16 when the ninth push finds the array full).</details>
3. In `ilist_free`, what goes wrong if you write `free(node); node = node->next;`? <details><summary>Answer</summary>`node->next` is read after the node was freed (use after free). Read `next` first.</details>
4. When would you pick a linked list over an array? <details><summary>Answer</summary>When items are inserted or removed in the middle very often and you already hold the place, or when pointers to items must stay valid while the collection changes.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| Typical message: `undefined reference to 'ivec_push'` (gcc) or `unresolved external symbol` (`cl`) | A `.c` file is missing from the build command | List all three: `main.c ivec.c ilist.c` |
| Typical message: `fatal error: ivec.h: No such file or directory` | The file is not in the folder you build from, or its name has a typo | Check with `ls` / `dir`; the three header and source pairs sit next to `main.c` |
| Output shows garbage numbers or the program crashes after many pushes | A pointer into `vec.data` was kept across a push, and `realloc` moved the block | Keep an index, not a pointer, across pushes |
| `vec.cap` stays 0 and `ivec_push` returns 0 | `ivec_init` was not called, so `data` and `cap` are garbage | Always call `ivec_init` (or zero-initialise the struct) first |
| Wrong list order | `ilist_push_front` builds the list backwards by design | Reverse it, or add a tail pointer (rung 3) |

## Best practice
Assign the result of `realloc` to a temporary, and compute `count * sizeof(item)` only after checking it cannot overflow. Source: SEI CERT C Coding Standard, INT30-C and MEM35-C https://wiki.sei.cmu.edu/confluence/display/c/SEI+CERT+C+Coding+Standard and cppreference `realloc` https://en.cppreference.com/w/c/memory/realloc

## Going further
- The same growable-array idea, with a counted allocator, is `util.c` in [desktop-c chapter 01](../../../../capstones/desktop-c/tutorials/phase-1-setup/01-setup-and-window.md).
- Next, lesson 02 uses linked nodes again, as the chains of a hash table.

## Summary
- You built a growable array that doubles safely, never loses its block when `realloc` fails, and checks every index.
- You built a singly linked list and removed a node with a `Node **link`, with no special case for the head.
- You compared the two and named the cases where each wins, including the pointer-invalidation trap of arrays.
- You predicted `len` and `cap` from the doubling rule.

## Next lesson
02. Hash tables: look a string up by key instead of by position, using arrays of linked chains.

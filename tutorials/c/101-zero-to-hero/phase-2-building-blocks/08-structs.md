---
track: c
level: 101
phase: 2
phase_name: building-blocks
lesson: 08
title: "Structs"
time: 45 min
prerequisites: [101.2.06, 101.2.07]
versions: { c_standard: "C17", gcc: "any recent version (11 or newer)" }
verified: 2026-12-06 on Windows 11, gcc 16.2.0, CMake 4.3.1
source: source/c/101-zero-to-hero/phase-2-building-blocks/08-structs/
assets: []
---

# 08. Structs


## What you will be able to do
By the end of this lesson you will be able to:
- define a `struct` type with `typedef` and create variables of it;
- read and change fields with `.` and `->`;
- pass a struct to a function by pointer;
- explain that assigning one struct to another makes a copy.

## Recap
1. What does `*p` mean? <details><summary>Answer</summary>The value stored at the address held in `p`.</details>
2. Why do arrays need a size or a terminator? <details><summary>Answer</summary>C does not remember how long an array is; the program must know the count or the end marker (`'\0'` for strings).</details>

## Why it matters
A library card holds a name, a number and an expiry date together; you would never keep them on three unrelated slips. A **struct** bundles related values (its **fields**) into one record you can pass around as a unit.

## What you will build
A small shelf: an `Item` record with a name, a quantity and a price, a function to print it, a function to restock it, an array of three items with a total value, and a copy of a record.

## Before you start
- Finish lessons 06 and 07 (arrays and pointers).
- Time: 45 minutes.
- Tools: the C compiler from [lesson 01, Step 2](../phase-1-foundations/01-hello-c.md#step-2-install-a-c-compiler-and-cmake). Check: `gcc --version` prints a version line (Microsoft route: `cl` in Developer PowerShell for VS prints a banner). Type all commands in Windows PowerShell (Windows route A), Developer PowerShell for VS (route B), or Terminal (macOS/Linux).
- Working folder: `lesson08` in `$HOME/code101/c`, created in Step 1.
- Source pack (optional): `source/c/101-zero-to-hero/phase-2-building-blocks/08-structs/`; see [Get the optional source](../../README.md#get-the-optional-source). Every file is shown in full in this lesson.

## Steps

### Step 1. Create the working folder
Windows PowerShell (Developer PowerShell on route B):

**File: terminal (not a saved file)**
```powershell
New-Item -ItemType Directory -Force -Path "$HOME/code101/c/lesson08" | Out-Null
Set-Location "$HOME/code101/c/lesson08"
```

macOS/Linux:

**File: terminal (not a saved file)**
```bash
mkdir -p "$HOME/code101/c/lesson08"
cd "$HOME/code101/c/lesson08"
```

Nothing is printed. Check with `Get-Location` (PowerShell) or `pwd` (macOS/Linux): the path ends in `lesson08`. Open only `lesson08` in your editor (**File > Open Folder**). To come back to this folder later, run the same `Set-Location` or `cd` line.

### Step 2. Ideas before the code
- `typedef struct { ... } Item;` defines a new type called `Item` with fields inside the braces. `typedef` means "give this type a name".
- `Item pen = {"Pen", 10, 1.50};` creates a variable and fills the fields in order.
- With a variable, you reach a field with a dot: `pen.quantity`. With a **pointer to** a struct you use an arrow: `item->quantity`, which is shorthand for `(*item).quantity`.
- Passing `const Item *item` avoids copying the record and `const` promises not to change it; passing `Item *item` lets the function change the original (as in lesson 07).
- `snprintf(buffer, size, "%s", text)` is `printf` that writes into an array, never more than `size` characters. We use it to put text in a name field safely. An array field cannot be assigned with `=`.

### Step 3. Write the program
Create `main.c` and paste the complete file:

**File: `main.c`**
```c
#include <stdio.h>

typedef struct {
    char name[20];
    int quantity;
    double price;
} Item;

void print_item(const Item *item);
void restock(Item *item, int amount);

int main(void) {
    Item pen = {"Pen", 10, 1.50};
    print_item(&pen);
    restock(&pen, 5);
    print_item(&pen);

    Item shelf[3] = {
        {"Notebook", 4, 3.25},
        {"Ruler", 6, 0.80},
        {"Eraser", 12, 0.50}
    };
    double value = 0.0;
    for (int i = 0; i < 3; i++) {
        print_item(&shelf[i]);
        value += shelf[i].quantity * shelf[i].price;
    }
    printf("Shelf value: %.2f\n", value);

    Item copy = pen;
    snprintf(copy.name, sizeof copy.name, "%s", "Spare");
    copy.quantity = 0;
    print_item(&copy);
    print_item(&pen);
    return 0;
}

void print_item(const Item *item) {
    printf("%s: %d at %.2f each = %.2f\n", item->name, item->quantity, item->price,
           item->quantity * item->price);
}

void restock(Item *item, int amount) {
    item->quantity += amount;
}
```

Save it. **Predict first:** after `Item copy = pen;` and changes to `copy`, will `pen` still show 15?

## Run it
Build in `lesson08`. gcc or clang (Windows route A in PowerShell, macOS, Linux):

**File: terminal (not a saved file)**
```text
gcc -std=c17 -Wall -Wextra -o app main.c
```

Microsoft route B (Developer PowerShell for VS):

**File: terminal (not a saved file)**
```text
cl /nologo /std:c17 /W4 /D_CRT_SECURE_NO_WARNINGS /Fe:app.exe main.c
```

Run with `./app` (macOS/Linux) or `.\app` (Windows PowerShell).

Expected output (typical):

```text
Pen: 10 at 1.50 each = 15.00
Pen: 15 at 1.50 each = 22.50
Notebook: 4 at 3.25 each = 13.00
Ruler: 6 at 0.80 each = 4.80
Eraser: 12 at 0.50 each = 6.00
Shelf value: 23.80
Spare: 0 at 1.50 each = 0.00
Pen: 15 at 1.50 each = 22.50
```

## How it works
1. `Item pen = {"Pen", 10, 1.50};` fills `name`, `quantity` and `price` in the order they were declared.
2. `print_item(&pen)` passes the address; inside, `item->name` is the field of the original record. `restock(&pen, 5)` changes the original, so the second print shows 15.
3. `shelf[i].quantity` combines an array index and a field: `shelf[i]` is one `Item`, `.quantity` is its field. The braces in the initialiser mirror that: three inner `{...}` for three items.
4. `Item copy = pen;` copies **all** fields, including the whole `name` array, into a new record. Changing `copy` does not touch `pen`: that is why the last line still shows 15. Misconception: a struct is not shared when assigned; only a pointer is shared.
5. The sum `4*3.25 + 6*0.80 + 12*0.50` is 23.80.

## Try it
**Guided.** A `Book` record in `try08`, a new folder next to `lesson08` (see [exercise folders](../../README.md#exercise-folders)); create it with the commands of Step 1 using `try08`. Complete `discount` so that it lowers the book's price by a percent. Build and run with the two commands of **Run it** (no typing needed). The compiler may warn about unused parameters until you use them.

**File: `main.c` (starter)**
```c
#include <stdio.h>

typedef struct {
    char title[30];
    int pages;
    double price;
} Book;

void print_book(const Book *book);
void discount(Book *book, double percent);

int main(void) {
    Book book = {"C Basics", 200, 40.00};
    print_book(&book);
    discount(&book, 25);
    print_book(&book);
    return 0;
}

void print_book(const Book *book) {
    printf("%s, %d pages, %.2f\n", book->title, book->pages, book->price);
}

void discount(Book *book, double percent) {
    /* TODO: lower the price of the book by the given percent. */
}
```

Expected output after you finish:

```text
C Basics, 200 pages, 40.00
C Basics, 200 pages, 30.00
```

**Change.** Add a function `is_long` that returns 1 when a book has more than 300 pages. **Stretch (optional):** make an array of three books and print the most expensive one.

<details><summary>Solution</summary>

Replace the body of `discount`; everything else is unchanged.

**File: `main.c` (solution)**
```c
#include <stdio.h>

typedef struct {
    char title[30];
    int pages;
    double price;
} Book;

void print_book(const Book *book);
void discount(Book *book, double percent);

int main(void) {
    Book book = {"C Basics", 200, 40.00};
    print_book(&book);
    discount(&book, 25);
    print_book(&book);
    return 0;
}

void print_book(const Book *book) {
    printf("%s, %d pages, %.2f\n", book->title, book->pages, book->price);
}

void discount(Book *book, double percent) {
    book->price = book->price * (100 - percent) / 100;
}
```

</details>

## Check yourself
1. When do you write `.` and when `->`?
   <details><summary>Answer</summary>`.` with a struct variable; `->` with a pointer to a struct.</details>
2. After `Item copy = pen; copy.quantity = 0;` what is `pen.quantity`?
   <details><summary>Answer</summary>Unchanged: the assignment made a separate copy.</details>
3. Why does `restock` take `Item *` while `print_item` takes `const Item *`?
   <details><summary>Answer</summary>`restock` changes the record; `print_item` only reads it.</details>
4. Why can you not write `copy.name = "Spare";`?
   <details><summary>Answer</summary>An array cannot be assigned with `=`; copy the characters with `snprintf` (or similar).</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| `error: invalid type argument of '->'` (typical message) | Used `->` on a struct variable, not a pointer | Use `.` for variables, or pass the address. |
| `error: request for member 'quantity' in something not a structure or union` (typical message) | Used `.` on a pointer | Use `->`. |
| `error: assignment to expression with array type` (typical message) | Tried `item.name = "..."` | Use `snprintf` into the array. |
| The record does not change after a function call | The function got a copy (`Item item`) instead of a pointer | Take `Item *item` and pass `&record`. |
| A long name is cut off | The name is longer than the array minus one | Make the array bigger or accept the cut: `snprintf` never overflows. |

## Best practice
Prefer `snprintf` to `strcpy` or `sprintf` when writing text into a fixed array, because it respects the size. Source: cppreference, snprintf https://en.cppreference.com/w/c/io/fprintf

## Going further
- Struct declarations: https://en.cppreference.com/w/c/language/struct

## Summary
- You defined a struct type and used its fields with `.` and `->`.
- You passed a struct by pointer to read or to change it.
- You made an array of structs and a copy of one.

## Next lesson
**[09. Headers and multiple files](09-headers-and-multiple-files.md):** split a program into several files and build them together.

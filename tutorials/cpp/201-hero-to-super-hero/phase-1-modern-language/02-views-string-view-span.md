---
track: cpp
level: 201
phase: 1
phase_name: modern-language
lesson: "02"
title: "Views: string_view and span"
time: 50 min
prerequisites: [cpp-101, cpp-201-01]
versions: { cmake: "3.28 or newer", cxx: "C++20" }
verified: 2026-12-06 on Windows 11, MSVC 19.52, CMake 4.3.1
source: source/cpp/201-hero-to-super-hero/phase-1-modern-language/02-views-string-view-span/
assets: []
---

# 02. Views: string_view and span


## What you will be able to do
By the end of this lesson you will be able to:
- take text and arrays as parameters without copying them, with `std::string_view` and `std::span`;
- cut text into pieces (`substr`, `remove_prefix`) that are views, not copies;
- explain when a view becomes dangling and name two safe habits;
- predict the output of a small parser written with views.

## Recap
1. In lesson 01, what does `value_or(3)` do?
   <details><summary>Answer</summary>Returns the value inside the optional, or 3 when it is empty.</details>
2. In 101 lesson 05, why did you pass big objects as <code>const std::string&amp;</code>?
   <details><summary>Answer</summary>To avoid copying them while promising not to change them.</details>
3. In 101 lesson 08, what is a non-owning pointer?
   <details><summary>Answer</summary>A pointer that only looks at an object somebody else owns and keeps alive.</details>

## Why it matters
A library lends you a book; a photocopy costs paper and time, a bookmark costs nothing but only works while the book stays on the shelf. `const std::string&` already avoids copies, but it only accepts a real `std::string`: a string literal first creates a temporary `std::string` (a possible allocation), and a piece of a string must be copied out with `substr`. `std::string_view` (C++17) is the bookmark: a pointer and a length (typically 16 bytes on a 64-bit system), that accepts a `std::string`, a literal or a slice without allocating. `std::span` (C++20) is the same idea for arrays and vectors. Parsers, loggers and JSON code use them everywhere, and so does the [desktop capstone](../../../../capstones/desktop-cpp/README.md). The price: you must know who owns the memory.

## What you will build
A parser for a settings line such as ` name = notes ; port=8080;;broken; theme = dark `. It splits on `;` and `=`, trims spaces, and prints each pair, using only views: no substring is copied. A second part sums numbers from a vector, an array, a C array and a slice with one function.

## Before you start
- Recommended: lesson 01 and C++ 101 lessons 05 to 08.
- Time: 50 minutes.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/cpp/201-hero-to-super-hero/phase-1-modern-language/02-views-string-view-span/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- Tools: the C++20 compiler, CMake 3.28 or newer and VS Code from [lesson 01](01-optional-variant-bindings.md#before-you-start) (install and check commands are in its table; nothing new to install).
- Folder `lesson02`, program name `views`; the steps are the ones of lesson 01 with these names.

## Steps

### Step 1. Create the folder
**File: terminal (not a saved file), Windows PowerShell**
```powershell
New-Item -ItemType Directory -Force -Path "$HOME/code101/cpp201/lesson02" | Out-Null
Set-Location "$HOME/code101/cpp201/lesson02"
```

**File: terminal (not a saved file), macOS/Linux**
```bash
mkdir -p "$HOME/code101/cpp201/lesson02"
cd "$HOME/code101/cpp201/lesson02"
```
Open only this folder in VS Code (**File > Open Folder**, choose `lesson02`, then **Terminal > New Terminal**).

### Step 2. Write the build recipe
Create `CMakeLists.txt` in `lesson02` and save it. It is the file of lesson 01 Step 2; only the program name changes to `views`.

**File: `CMakeLists.txt`**
```cmake
cmake_minimum_required(VERSION 3.28)
project(views LANGUAGES CXX)

# Put the finished program in build/out on every system.
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")

add_executable(views main.cpp)
target_compile_features(views PRIVATE cxx_std_20)
set_target_properties(views PROPERTIES CXX_EXTENSIONS OFF)

if(MSVC)
  target_compile_options(views PRIVATE /W4 /permissive-)
else()
  target_compile_options(views PRIVATE -Wall -Wextra -Wpedantic)
endif()
```

### Step 3. Write the program
Create `main.cpp` in `lesson02`, type it whole and save it.

**File: `main.cpp`**
```cpp
#include <array>
#include <iostream>
#include <numeric>
#include <optional>
#include <span>
#include <string>
#include <string_view>
#include <vector>

struct Pair {
    std::string_view key;
    std::string_view value;
};

std::string_view trim(std::string_view text) {
    while (!text.empty() && text.front() == ' ') {
        text.remove_prefix(1);
    }
    while (!text.empty() && text.back() == ' ') {
        text.remove_suffix(1);
    }
    return text;
}

std::optional<Pair> split_pair(std::string_view field) {
    const auto equals = field.find('=');
    if (equals == std::string_view::npos) {
        return std::nullopt;
    }
    return Pair{trim(field.substr(0, equals)), trim(field.substr(equals + 1))};
}

int sum(std::span<const int> values) {
    return std::accumulate(values.begin(), values.end(), 0);
}

int main() {
    const std::string line = " name = notes ; port=8080;;broken; theme = dark ";
    std::string_view rest = line;
    while (!rest.empty()) {
        const auto cut = rest.find(';');
        const std::string_view field = trim(rest.substr(0, cut));
        rest = (cut == std::string_view::npos) ? std::string_view{} : rest.substr(cut + 1);
        if (field.empty()) {
            continue;
        }
        if (const auto pair = split_pair(field)) {
            std::cout << '[' << pair->key << "] -> [" << pair->value << "]\n";
        } else {
            std::cout << "skipped: " << field << '\n';
        }
    }

    std::string kept;
    if (const auto pair = split_pair("mode = fast")) {
        kept = std::string{pair->value};
    }
    std::cout << "kept: " << kept << '\n';

    const std::vector<int> numbers{1, 2, 3, 4};
    const std::array<int, 3> fixed{10, 20, 30};
    const int plain[]{5, 5};
    std::cout << "sum vector " << sum(numbers) << '\n';
    std::cout << "sum array " << sum(fixed) << '\n';
    std::cout << "sum c array " << sum(plain) << '\n';
    std::cout << "sum first two " << sum(std::span{numbers}.first(2)) << '\n';
}
```

**Predict before you run:** the line has an empty field (`;;`) and a field without `=`. Which of the five fields in the input produce a `[key] -> [value]` line, and what does the program print for the others? Then look at the last four lines: why is `sum first two` smaller than `sum vector`?

## Run it
In `lesson02`:

**File: terminal (not a saved file)**
```text
cmake -S . -B build
cmake --build build
```
What you see: configure ends with `-- Build files have been written to: ` and your folder; the build ends without a line containing `error`. With the MSYS2 compiler add `-G Ninja` to the first command.

Run: Windows PowerShell `.\build\out\views.exe`; macOS/Linux `./build/out/views`.

Expected output (typical):

**File: terminal output (program output only, not a saved file)**
```text
[name] -> [notes]
[port] -> [8080]
skipped: broken
[theme] -> [dark]
kept: fast
sum vector 10
sum array 60
sum c array 10
sum first two 3
```

## How it works
1. **What a `std::string_view` is.** A pointer to the first character plus a length. Copying a view copies those two numbers, never the text. `line` is a real `std::string` that owns the characters; `rest` and every `field` are views into it.
2. **Cutting without copying.** `remove_prefix(1)` moves the start forward, `remove_suffix(1)` shortens the end, and `substr(pos, count)` returns another view. `trim` therefore changes only its own local view (the parameter is a copy of the two numbers) and returns it. `find` returns `npos` when nothing matches, the same convention as `std::string`; passing `npos` as `count` to `substr` means "to the end", which is why the last field works.
3. **The loop.** Each round finds the next `;`, makes the field the trimmed text before it, and moves `rest` past it. The assignment to `rest` comes *before* the `continue` for an empty field, otherwise the loop would find the same `;` again forever. A ternary with two `std::string_view` values picks "nothing left" or "the rest after the semicolon".
4. **`split_pair` returns `std::optional<Pair>`** (lesson 01), and `Pair` holds two views. The views point into `line` (or into a string literal), so the pair is valid as long as that text is.
5. **Turning a view into an owner.** `std::string{pair->value}` copies the characters into a new `std::string`. It is `explicit` on purpose: a copy should be visible in the code. `kept` stays valid after the original text is gone.
6. **`std::span<const int>`** is the same idea for a sequence of numbers: pointer plus count. One function accepts a `std::vector`, a `std::array`, a plain C array and a slice, and the `const` promises not to change the numbers. `std::span{numbers}.first(2)` is a view of the first two elements; no numbers are copied.

**The danger: dangling views.** A view does not keep anything alive. Never write these (they are explanations, not part of the program):

```text
std::string_view bad = std::string{"temporary"};   // the temporary is destroyed at the semicolon; bad points at freed memory
std::string_view broken = make_name();             // same problem when make_name() returns std::string by value
std::vector<int> v{1, 2, 3}; std::span<int> s{v}; v.push_back(4);   // push_back may move the storage; s now dangles
```
The compiler usually accepts these. Two habits keep you safe: (1) use views for **parameters** and short-lived locals, not for data members or return values of functions that build text; (2) when something must outlive the source, copy it into a `std::string` or `std::vector`. Another trap: a view is **not** guaranteed to end with a `\0`, so never pass `view.data()` to a C function that expects a C string (lesson 09 passes the length explicitly for that reason). Finally, `std::map<std::string, T>::find` does not accept a `std::string_view` unless the map uses a transparent comparator such as `std::less<>`; the simple fix is `find(std::string{view})`.

**Why this, not that**

| Need | Instead of | Use | Why |
|---|---|---|---|
| Read-only text parameter | `const std::string&` | `std::string_view` | Accepts literals, strings and slices without a temporary string |
| Text that you store | `std::string_view` member | `std::string` member | A stored view dangles when the source goes away |
| Numbers as a parameter | `const std::vector<int>&` or `(int*, size_t)` | `std::span<const int>` | One type for all contiguous containers; pointer and size cannot get out of step |
| A function that must change the text | `std::string_view` | `std::string&` or return a new `std::string` | A view never owns or grows text |

```mermaid
flowchart LR
    OWN["std::string line (owns the characters)"]
    V1["rest (view)"]
    V2["field (view)"]
    V3["pair.key and pair.value (views)"]
    COPY["std::string kept (own copy)"]
    OWN -. "points into" .-> V1
    V1 --> V2 --> V3
    V3 -->|"std::string{...} copies"| COPY
```

## Try it

**Rung 1, guided.** Copy `exercise/starter` and rename the copy `try02` next to `lesson02` (the try folder must directly contain `CMakeLists.txt`, which is the one from Step 2). Without the source, create `try02` and type the two files. The starter has two functions with TODOs. `first_word` must return the first word of the text as a view (skipping leading spaces). `tail` must return a view of the last `count` numbers (all of them when there are fewer).

**File: `try02/main.cpp (starter)`**
```cpp
#include <algorithm>
#include <iostream>
#include <span>
#include <string_view>
#include <vector>

// TODO: return the first word of text. Skip leading spaces, then stop at the next space.
// Return an empty view when there is no word. Do not copy the text.
std::string_view first_word(std::string_view text) {
    return text;
}

// TODO: return a view of the last `count` values (all of them when there are fewer).
// std::span has a member function for this; do not copy the numbers.
std::span<const int> tail(std::span<const int> values, std::size_t count) {
    (void)count;
    return values;
}

int main() {
    std::cout << '[' << first_word("  hello world") << "]\n";
    std::cout << '[' << first_word("single") << "]\n";
    std::cout << '[' << first_word("   ") << "]\n";
    const std::vector<int> numbers{1, 2, 3, 4, 5};
    std::cout << "tail 2:";
    for (const int value : tail(numbers, 2)) {
        std::cout << ' ' << value;
    }
    std::cout << '\n';
    std::cout << "tail 9:";
    for (const int value : tail(numbers, 9)) {
        std::cout << ' ' << value;
    }
    std::cout << '\n';
}
```
Expected output after you finish both TODOs:

**File: terminal output (program output only, not a saved file)**
```text
[hello]
[single]
[]
tail 2: 4 5
tail 9: 1 2 3 4 5
```
Before your change the first three lines show the whole text (`[  hello world]`, `[single]`, `[   ]`) and both tail lines show all five numbers. Hints: `std::string_view` has `find_first_not_of`, `find`, `remove_prefix` and `substr`; `std::span` has `first`, `last` and `subspan`. Think about what `tail(numbers, 9)` must do when `count` is larger than the size.

**Rung 2, change.** Make `trim` also remove tab characters (`'\t'`). Add a test line with a tab in it (write `"\t"` inside the string) and check the output.

**Rung 3, stretch (optional).** Write `std::vector<std::string_view> split(std::string_view text, char separator)`. Decide what the function must say in its comment about the lifetime of the returned views, and what happens with two separators in a row.

<details><summary>Solution (Rung 1)</summary>

Replace the two starter functions with:

**File: `try02/main.cpp (solution, the two functions)`**
```cpp
std::string_view first_word(std::string_view text) {
    const auto start = text.find_first_not_of(' ');
    if (start == std::string_view::npos) {
        return {};
    }
    text.remove_prefix(start);
    return text.substr(0, text.find(' '));
}

std::span<const int> tail(std::span<const int> values, std::size_t count) {
    return values.last(std::min(count, values.size()));
}
```
`first_word` returns a view into the caller's text; no copy happens. `span::last(n)` requires `n <= size()`, so `std::min` keeps it safe. The finished project is in `exercise/solution`.

</details>

## Check yourself
1. Why does `std::string_view bad = std::string{"abc"};` compile but misbehave later?
   <details><summary>Answer</summary>The temporary string is destroyed at the end of the statement; the view still points at its freed characters (a dangling view).</details>
2. What is copied when you pass a `std::string_view` to a function?
   <details><summary>Answer</summary>Only a pointer and a length, not the characters.</details>
3. Predict: `trim("  ")` returns what, and does it allocate?
   <details><summary>Answer</summary>An empty view; no allocation, since only the view's start and length change.</details>
4. When would you choose `std::string` over `std::string_view` for a data member?
   <details><summary>Answer</summary>Whenever the object must keep the text after the original owner may be gone; a view member would dangle.</details>

## Common mistakes
The messages are typical; exact wording depends on your compiler. The first rows appear only when you change the program, for example in the exercise or when you try the dangerous lines above.

| Symptom or error text | Cause | Fix |
|---|---|---|
| Garbage text or a crash after a function returns | A view (or `span`) of a local or temporary string was returned or stored | Return `std::string`, or make sure the owner outlives the view |
| `no matching function ... std::span<const int>` for a `std::list` | `span` needs contiguous storage (vector, array, C array) | Use a vector, or pass the list by `const&` |
| `error: no match for ... std::string + std::string_view` (typical) | `+` is not defined between `string` and `string_view` | Wrap in `std::string{view}` or append with `+=` |
| `std::out_of_range` from `substr` | `pos` is larger than `size()` | Check `find` results against `npos` before cutting |
| The loop never ends | `rest` was not advanced before a `continue` | Assign `rest` first, as in the program |

## Best practice
Use `std::string_view` and `std::span` for read-only parameters, and never store a view that can outlive its owner. Source: C++ Core Guidelines, SL.str.2 "Use std::string_view or gsl::string_span to refer to character sequences" https://isocpp.github.io/CppCoreGuidelines/CppCoreGuidelines#slstr2-use-stdstring_view-or-gslstring_span-to-refer-to-character-sequences and cppreference `std::span` https://en.cppreference.com/w/cpp/container/span

## Going further
- `std::string_view` reference: https://en.cppreference.com/w/cpp/string/basic_string_view
- The capstone's string helpers and PKCE code take `std::string_view` parameters: [desktop-cpp chapter 03](../../../../capstones/desktop-cpp/tutorials/phase-3-auth/03-auth-pkce.md).

## Summary
- You passed text and arrays to functions as views, without copying.
- You cut and trimmed text with `substr`, `remove_prefix` and `remove_suffix`.
- You explained why a view can dangle and chose to copy into a `std::string` when text must live on.
- You predicted the output of a views-based parser.

## Next lesson
[03. STL algorithms and ranges](03-algorithms-and-ranges.md): sort, search and filter with range algorithms, projections and lazy views.

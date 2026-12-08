---
track: cpp
level: 201
phase: 1
phase_name: modern-language
lesson: "03"
title: "STL algorithms and ranges"
time: 60 min
prerequisites: [cpp-101, cpp-201-01, cpp-201-02]
versions: { cmake: "3.28 or newer", cxx: "C++20" }
verified: 2026-12-06 on Windows 11, MSVC 19.52, CMake 4.3.1
source: source/cpp/201-hero-to-super-hero/phase-1-modern-language/03-algorithms-and-ranges/
assets: []
---

# 03. STL algorithms and ranges


## What you will be able to do
By the end of this lesson you will be able to:
- call the C++20 range algorithms (`std::ranges::sort`, `max_element`, `count_if`, `any_of`) on a whole container;
- sort or search by one member of a struct with a projection;
- build a lazy pipeline with `std::views::filter` and `std::views::transform`;
- remove items from a vector in one safe call with `std::erase_if`.

## Recap
1. In 101 lesson 07 you called `std::sort(v.begin(), v.end())`. What are `begin()` and `end()`?
   <details><summary>Answer</summary>Iterators: a marker at the first item and a marker just past the last.</details>
2. In lesson 02, why must a view never outlive its owner?
   <details><summary>Answer</summary>A view stores no data of its own; if the owner is destroyed the view dangles.</details>
3. In lesson 01, which type says "a value or nothing"?
   <details><summary>Answer</summary><code>std::optional&lt;T&gt;</code>.</details>

## Why it matters
A cook who needs the ripest tomato does not write a nested loop with a temporary variable each time; they say "pick the ripest". The standard library has about a hundred such verbs (sort, find, count, copy, transform) that are clearer and usually faster than hand-written loops, and every C++ reader knows them. C++20 ranges fix the two annoyances of the old versions: you pass the container (not two iterators), and you can sort or search by one member (a *projection*) without writing a comparison function. Views then let you chain steps (`filter` then `transform`) that do their work only when you iterate.

## What you will build
A leaderboard. It finds the best player, counts the weak ones, sorts by score, lists the strong players with a view pipeline, and removes the weak ones.

## Before you start
- Recommended: lessons 01 and 02 and C++ 101 lessons 06 and 07.
- Tools: as in [lesson 01](01-optional-variant-bindings.md#before-you-start), with one extra requirement: a standard library that has the C++20 ranges library (GCC 11+ with libstdc++, Clang 16+ with libc++ 16+, Visual Studio 2022 or 2026). Check: `g++ --version` (Linux, major 11 or higher), `clang++ --version` (macOS; if the build says `<ranges>` or `std::ranges::sort` is missing, run `brew install gcc` and configure with `cmake -S . -B build -DCMAKE_CXX_COMPILER="$(ls "$(brew --prefix)"/bin/g++-* | head -n 1)"`, or use Linux or Windows), Windows as in lesson 01.
- Time: 60 minutes.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/cpp/201-hero-to-super-hero/phase-1-modern-language/03-algorithms-and-ranges/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- Folder `lesson03`, program name `players`; the steps are the ones of lesson 01 with these names.

## Steps

### Step 1. Create the folder
**File: terminal (not a saved file), Windows PowerShell**
```powershell
New-Item -ItemType Directory -Force -Path "$HOME/code101/cpp201/lesson03" | Out-Null
Set-Location "$HOME/code101/cpp201/lesson03"
```

**File: terminal (not a saved file), macOS/Linux**
```bash
mkdir -p "$HOME/code101/cpp201/lesson03"
cd "$HOME/code101/cpp201/lesson03"
```
Open only this folder in VS Code (**File > Open Folder**, choose `lesson03`, then **Terminal > New Terminal**).

### Step 2. Write the build recipe
Create `CMakeLists.txt` in `lesson03`, paste the text and save it. It is the file of lesson 01 Step 2 with the program name `players`.

**File: `CMakeLists.txt`**
```cmake
cmake_minimum_required(VERSION 3.28)
project(players LANGUAGES CXX)

# Put the finished program in build/out on every system.
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")

add_executable(players main.cpp)
target_compile_features(players PRIVATE cxx_std_20)
set_target_properties(players PROPERTIES CXX_EXTENSIONS OFF)

if(MSVC)
  target_compile_options(players PRIVATE /W4 /permissive-)
else()
  target_compile_options(players PRIVATE -Wall -Wextra -Wpedantic)
endif()
```

### Step 3. Write the program
Create `main.cpp` in `lesson03`, type it whole and save it.

**File: `main.cpp`**
```cpp
#include <algorithm>
#include <functional>
#include <iostream>
#include <ranges>
#include <string>
#include <vector>

struct Player {
    std::string name;
    int score;
};

int main() {
    std::vector<Player> players{
        {"Ada", 82}, {"Grace", 95}, {"Linus", 47}, {"Bjarne", 63}, {"Ken", 58}};

    const auto best = std::ranges::max_element(players, {}, &Player::score);
    std::cout << "best: " << best->name << ' ' << best->score << '\n';

    const auto below_fifty = [](const Player& player) { return player.score < 50; };
    std::cout << "below 50: " << std::ranges::count_if(players, below_fifty) << '\n';

    const bool perfect = std::ranges::any_of(players, [](const Player& player) { return player.score == 100; });
    std::cout << "perfect score: " << (perfect ? "yes" : "no") << '\n';

    std::ranges::sort(players, std::ranges::greater{}, &Player::score);
    int place = 1;
    for (const Player& player : players) {
        std::cout << place << ". " << player.name << ' ' << player.score << '\n';
        ++place;
    }

    auto strong = players
        | std::views::filter([](const Player& player) { return player.score >= 60; })
        | std::views::transform(&Player::name);
    std::cout << "strong:";
    for (const std::string& name : strong) {
        std::cout << ' ' << name;
    }
    std::cout << '\n';

    const auto removed = std::erase_if(players, below_fifty);
    std::cout << "removed " << removed << ", left " << players.size() << '\n';
}
```

**Predict before you run:** after the sort, in which order will the five players print? Which players does `strong` list, and in what order? How many players are left at the end?

## Run it
In `lesson03`:

**File: terminal (not a saved file)**
```text
cmake -S . -B build
cmake --build build
```
What you see: configure ends with `-- Build files have been written to: ` and your folder; the build ends without a line containing `error`. With the MSYS2 compiler add `-G Ninja` to the first command.

Run: Windows PowerShell `.\build\out\players.exe`; macOS/Linux `./build/out/players`.

Expected output (typical):

**File: terminal output (program output only, not a saved file)**
```text
best: Grace 95
below 50: 1
perfect score: no
1. Grace 95
2. Ada 82
3. Bjarne 63
4. Ken 58
5. Linus 47
strong: Grace Ada Bjarne
removed 1, left 4
```

## How it works
1. **Range algorithms.** `std::ranges::count_if(players, below_fifty)` takes the container itself. The old form `std::count_if(players.begin(), players.end(), ...)` repeats the container name twice and lets you mix iterators from two different containers by mistake. The `std::ranges` versions are also *constrained* by concepts, so passing something that cannot work (a `std::list` to `sort`) fails with a message about the unmet requirement instead of pages of template errors.
2. **Projection.** The third argument `&Player::score` is a pointer to a member. The algorithm applies it to each element *before* comparing. `max_element(players, {}, &Player::score)` means "the biggest by score"; `{}` stands for the default comparison (`std::ranges::less`). `sort(players, std::ranges::greater{}, &Player::score)` sorts largest score first. Without projections you would write a lambda that compares two players each time.
3. **Lambdas** are small unnamed functions: `[](const Player& player) { return player.score < 50; }`. `below_fifty` is named once and used twice (counting and erasing), so both always agree on what "weak" means.
4. **Return values.** `max_element` returns an iterator (so `best->name`), `count_if` returns the count, `any_of` returns a `bool`. Misconception: an iterator from `max_element` is not a copy of the element; it points into the vector and stays valid until the vector reallocates or elements are inserted or erased. After a `sort` it still points at the same *position*, which now holds a different player.
5. **Views are lazy.** `filter` and `transform` do nothing when the pipeline is built. Each element is tested and converted only when the `for` loop asks for it, and no new vector is created. `players | filter(...) | transform(&Player::name)` reads left to right like a shell pipe. `transform(&Player::name)` yields each player's name, so the loop variable is a `const std::string&`.
6. **A view is not a container.** It refers to `players`. If you add or remove players while a view is in use, or let `players` die, the view is invalid (the same rule as lesson 02). Algorithms protect you in one case: `std::ranges::max_element(make_players(), ...)` on a *temporary* vector returns `std::ranges::dangling` instead of an iterator, so `*result` does not compile. Views are less strict: current compilers (GCC 12+, Clang 15+, Visual Studio 2022) wrap a temporary container passed to `views::filter` in an owning view, which is safe, but a view built over a *part* of a temporary (for example `make_game().players | std::views::filter(...)` in a range-for) still dangles, because only the last temporary lives long enough.
7. **Erasing.** Algorithms rearrange elements but cannot change a container's size. The old way was the erase-remove pair; C++20 gives `std::erase_if(container, predicate)`, which removes the matching elements and returns how many were removed. Misconception: `std::remove_if` does *not* remove anything by itself.

**Why this, not that**

| Task | Hand-written loop | Standard algorithm | Why the algorithm |
|---|---|---|---|
| Biggest by a member | loop with `best` variable and `if` | `ranges::max_element(r, {}, &T::m)` | Says what, not how; no variable to forget to update |
| Remove matching items | loop with `erase` (invalidates iterators) | `std::erase_if` | One correct, linear-time call |
| Filter then convert | two loops and a temporary vector | `views::filter` then `views::transform` | No temporary storage; stops early if the loop stops |
| A step that has side effects on each item | `std::for_each` | a plain range-for loop | A loop is clearer when you only run statements |

```mermaid
flowchart LR
    V["vector of Player (sorted by score)"] --> F["views::filter score >= 60"]
    F --> T["views::transform &Player::name"]
    T --> L["for loop prints each name"]
    V -. "views only point into the vector" .-> F
```

## Try it

**Rung 1, guided.** Copy `exercise/starter` and rename the copy `try03` next to `lesson03` (the try folder must directly contain `CMakeLists.txt`, the one from Step 2). The starter has two TODOs: sort the players by name (A to Z) with one projection, and finish `middle_names`, which returns the names of players with a score from 50 to 80 inclusive, in their current order.

**File: `try03/main.cpp (starter)`**
```cpp
#include <algorithm>
#include <iostream>
#include <ranges>
#include <string>
#include <vector>

struct Player {
    std::string name;
    int score;
};

// TODO: return the names of the players whose score is from 50 to 80 (both included),
// in the order they appear. Use std::views::filter and a loop.
std::vector<std::string> middle_names(const std::vector<Player>& players) {
    (void)players;
    return {};
}

int main() {
    std::vector<Player> players{{"Ada", 82}, {"Grace", 95}, {"Linus", 47}, {"Bjarne", 63}, {"Ken", 58}};

    // TODO: sort players by name, A to Z, with std::ranges::sort and a projection.

    std::cout << "by name:";
    for (const Player& player : players) {
        std::cout << ' ' << player.name;
    }
    std::cout << '\n';

    std::cout << "middle:";
    for (const std::string& name : middle_names(players)) {
        std::cout << ' ' << name;
    }
    std::cout << '\n';
}
```
Expected output after you finish both TODOs:

**File: terminal output (program output only, not a saved file)**
```text
by name: Ada Bjarne Grace Ken Linus
middle: Bjarne Ken
```
Before your change it prints `by name: Ada Grace Linus Bjarne Ken` and `middle:` (nothing after the colon).

**Rung 2, change.** Print the players sorted by score descending, but only the top three, with `std::views::take(3)`. Predict the three names before you run.

**Rung 3, stretch (optional).** Count how many players are strong without a loop, using a view and `std::ranges::distance`. Compare with `count_if`: which reads better, and why?

<details><summary>Solution (Rung 1)</summary>

The sort is one line in `main`; `middle_names` is a filtered loop:

**File: `try03/main.cpp (solution)`**
```cpp
#include <algorithm>
#include <iostream>
#include <ranges>
#include <string>
#include <vector>

struct Player {
    std::string name;
    int score;
};

std::vector<std::string> middle_names(const std::vector<Player>& players) {
    std::vector<std::string> names;
    const auto in_middle = [](const Player& player) { return player.score >= 50 && player.score <= 80; };
    for (const Player& player : players | std::views::filter(in_middle)) {
        names.push_back(player.name);
    }
    return names;
}

int main() {
    std::vector<Player> players{{"Ada", 82}, {"Grace", 95}, {"Linus", 47}, {"Bjarne", 63}, {"Ken", 58}};

    std::ranges::sort(players, {}, &Player::name);

    std::cout << "by name:";
    for (const Player& player : players) {
        std::cout << ' ' << player.name;
    }
    std::cout << '\n';

    std::cout << "middle:";
    for (const std::string& name : middle_names(players)) {
        std::cout << ' ' << name;
    }
    std::cout << '\n';
}
```
After sorting, the order is Ada, Bjarne, Grace, Ken, Linus; Ada (82) is above 80 and Linus (47) is below 50, so the middle names are Bjarne and Ken. The finished project is in `exercise/solution`.

</details>

## Check yourself
1. What does the `&Player::score` argument do in `ranges::sort(players, std::ranges::greater{}, &Player::score)`?
   <details><summary>Answer</summary>It is a projection: each player is replaced by its score before comparing, so players are ordered by score, largest first.</details>
2. Does building a `filter | transform` pipeline copy the players?
   <details><summary>Answer</summary>No. Views are lazy and refer to the original vector; work happens during iteration.</details>
3. Predict: what does `std::erase_if(players, below_fifty)` return for the program's data?
   <details><summary>Answer</summary>1 (only Linus scored below 50).</details>
4. Why is `std::remove_if` alone not enough to delete elements?
   <details><summary>Answer</summary>It only moves the kept elements to the front; the container still has the same size until you erase the tail (`std::erase_if` does both).</details>

## Common mistakes
The messages are typical; exact wording depends on your compiler.

| Symptom or error text | Cause | Fix |
|---|---|---|
| `no member named 'ranges' in namespace 'std'` / `'ranges' is not a member of 'std'` | `#include <ranges>` or `<algorithm>` missing, or the build is not C++20 | Add the includes; check `cxx_std_20` in `CMakeLists.txt` and re-run `cmake -S . -B build` |
| Long error ending in "constraints not satisfied" when sorting a `std::list` | `ranges::sort` needs random access | Use `list.sort()` or copy to a vector |
| `*result` does not compile after calling a `std::ranges` algorithm on a function result; the error mentions `std::ranges::dangling` | The algorithm was given a temporary container, so it refuses to return an iterator into it | Store the container in a variable first |
| The vector still has the same size after `std::ranges::remove_if` (only if you try it) | Algorithms cannot change a container's size | Use `std::erase_if` |
| Strange values or a crash while iterating a view (only if you change the vector inside the loop) | The vector was changed (push_back, erase) during the loop | Change the vector before or after the loop, never during |

## Best practice
Prefer a named standard algorithm to a hand-written loop when one expresses your intent, and prefer the `std::ranges` forms in new code. Source: C++ Core Guidelines, ES.1 "Prefer the standard library to other libraries and to 'handcrafted code'" https://isocpp.github.io/CppCoreGuidelines/CppCoreGuidelines#es1-prefer-the-standard-library-to-other-libraries-and-to-handcrafted-code and cppreference "Ranges library" https://en.cppreference.com/w/cpp/ranges

## Going further
- Constrained algorithms: https://en.cppreference.com/w/cpp/algorithm/ranges
- `std::ranges::to` (C++23) turns a view into a container in one step; it is newer than most compilers' defaults, so this course uses a loop. Check your standard library before using it.
- Where this appears in a real app: lesson 11 filters the notes list with a range pipeline, and the [desktop-cpp capstone](../../../../capstones/desktop-cpp/README.md) shows the surrounding architecture.

## Summary
- You used range algorithms with a whole container and with projections.
- You built a lazy `filter | transform` pipeline and explained why it copies nothing.
- You removed elements with `std::erase_if` and explained why `remove_if` alone is not enough.
- You predicted the output of a program that sorts, counts and filters.

## Next lesson
[04. Templates and concepts](04-templates-and-concepts.md): write your own generic functions and classes, and say what types they accept.

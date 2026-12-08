---
track: cpp
level: 201
phase: 1
phase_name: modern-language
lesson: "05"
title: "Move semantics and smart pointers"
time: 75 min
prerequisites: [cpp-101, cpp-201-04]
versions: { cmake: "3.28 or newer", cxx: "C++20" }
verified: 2026-12-06 on Windows 11, MSVC 19.52, CMake 4.3.1
source: source/cpp/201-hero-to-super-hero/phase-1-modern-language/05-move-semantics-and-smart-pointers/
assets: []
---

# 05. Move semantics and smart pointers


## What you will be able to do
By the end of this lesson you will be able to:
- explain the difference between copying and moving an object and write a move constructor;
- say what state a moved-from object is in and what you may do with it;
- give a `std::unique_ptr` a custom deleter for a resource that is not plain memory;
- share ownership with `std::shared_ptr` and observe without owning with `std::weak_ptr`.

## Recap
1. In 101 lesson 10, what happens to a `std::unique_ptr` when it goes out of scope?
   <details><summary>Answer</summary>It deletes the object it owns (RAII).</details>
2. In lesson 04, why does `BoundedStack::push` take its argument by value and then call `std::move`?
   <details><summary>Answer</summary>The caller's copy or temporary arrives as a parameter, and moving it into the vector avoids a second copy.</details>
3. In 101 lesson 09, what is RAII?
   <details><summary>Answer</summary>Take a resource in the constructor and give it back in the destructor, so cleanup is automatic.</details>

## Why it matters
Moving house is faster than building an identical house and demolishing the old one. A C++ object that owns a big resource (a string's characters, a vector's array, a file, a socket) can be *copied* (build a second one) or *moved* (hand the resource to the new owner and leave the old one empty). Moves make returning big objects from functions and growing vectors cheap, and they are what allows types such as `std::unique_ptr` (which cannot be copied) to exist at all. Smart pointers then say, in the type, who owns what: one owner (`unique_ptr`), several owners (`shared_ptr`), or none (`weak_ptr`, a non-owning observer of a shared object).

## What you will build
One program in three parts: a `Buffer` class that prints when it is made, copied or moved; a `unique_ptr` with a custom deleter that "closes" a handle; and a shared document watched by a `weak_ptr` viewer.

## Before you start
- Recommended: lessons 01 to 04 and C++ 101 lessons 09 and 10.
- Tools: the C++20 compiler, CMake 3.28 or newer and VS Code from [lesson 01](01-optional-variant-bindings.md#before-you-start); nothing new to install.
- Time: 75 minutes. This is the longest lesson of the phase: you may stop after **Run it**, take a break, and read **How it works** and the exercise later.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/cpp/201-hero-to-super-hero/phase-1-modern-language/05-move-semantics-and-smart-pointers/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- Folder `lesson05`, program name `ownership`; the steps are the ones of lesson 01 with these names.

## Steps

### Step 1. Create the folder
**File: terminal (not a saved file), Windows PowerShell**
```powershell
New-Item -ItemType Directory -Force -Path "$HOME/code101/cpp201/lesson05" | Out-Null
Set-Location "$HOME/code101/cpp201/lesson05"
```

**File: terminal (not a saved file), macOS/Linux**
```bash
mkdir -p "$HOME/code101/cpp201/lesson05"
cd "$HOME/code101/cpp201/lesson05"
```
Open only this folder in VS Code (**File > Open Folder**, choose `lesson05`, then **Terminal > New Terminal**).

### Step 2. Write the build recipe
Create `CMakeLists.txt` in `lesson05`, paste the text and save it. It is the file of lesson 01 Step 2 with the program name `ownership`.

**File: `CMakeLists.txt`**
```cmake
cmake_minimum_required(VERSION 3.28)
project(ownership LANGUAGES CXX)

# Put the finished program in build/out on every system.
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")

add_executable(ownership main.cpp)
target_compile_features(ownership PRIVATE cxx_std_20)
set_target_properties(ownership PROPERTIES CXX_EXTENSIONS OFF)

if(MSVC)
  target_compile_options(ownership PRIVATE /W4 /permissive-)
else()
  target_compile_options(ownership PRIVATE -Wall -Wextra -Wpedantic)
endif()
```

### Step 3. Write the program
Create `main.cpp` in `lesson05`, type it whole and save it.

**File: `main.cpp`**
```cpp
#include <algorithm>
#include <cstddef>
#include <iostream>
#include <memory>
#include <string>
#include <utility>

class Buffer {
public:
    Buffer(std::string name, std::size_t size)
        : name_{std::move(name)}, data_{std::make_unique<char[]>(size)}, size_{size} {
        std::cout << "  make " << name_ << '\n';
    }

    Buffer(const Buffer& other)
        : name_{other.name_ + " copy"}, data_{std::make_unique<char[]>(other.size_)}, size_{other.size_} {
        std::copy_n(other.data_.get(), size_, data_.get());
        std::cout << "  copy " << other.name_ << '\n';
    }

    Buffer(Buffer&& other) noexcept
        : name_{std::move(other.name_)}, data_{std::move(other.data_)}, size_{std::exchange(other.size_, 0)} {
        std::cout << "  move " << name_ << '\n';
    }

    // Both assignments are deleted to keep the example short. A real class defines or deletes all five.
    Buffer& operator=(const Buffer&) = delete;
    Buffer& operator=(Buffer&&) = delete;

    [[nodiscard]] std::size_t size() const { return size_; }

private:
    std::string name_;
    std::unique_ptr<char[]> data_;
    std::size_t size_;
};

struct Handle {
    int id;
};

struct HandleCloser {
    void operator()(Handle* handle) const {
        std::cout << "  closed handle " << handle->id << '\n';
        delete handle;
    }
};

using HandlePtr = std::unique_ptr<Handle, HandleCloser>;

HandlePtr open_handle(int id) {
    std::cout << "  opened handle " << id << '\n';
    return HandlePtr{new Handle{id}};
}

struct Document {
    std::string title;
};

class Viewer {
public:
    explicit Viewer(std::weak_ptr<Document> document) : document_{std::move(document)} {}

    void show() const {
        if (const auto document = document_.lock()) {
            std::cout << "  viewing " << document->title << '\n';
        } else {
            std::cout << "  document is gone\n";
        }
    }

private:
    std::weak_ptr<Document> document_;
};

int main() {
    std::cout << "-- copy and move\n";
    Buffer first{"first", 16};
    const Buffer copied{first};
    const Buffer moved{std::move(first)};
    std::cout << "  sizes: first " << first.size() << ", copied " << copied.size() << ", moved " << moved.size() << '\n';

    std::cout << "-- unique_ptr\n";
    {
        HandlePtr one = open_handle(1);
        HandlePtr two = std::move(one);
        std::cout << "  one is " << (one ? "set" : "empty") << ", two is " << (two ? "set" : "empty") << '\n';
    }
    std::cout << "  after the block\n";

    std::cout << "-- shared_ptr and weak_ptr\n";
    auto document = std::make_shared<Document>(Document{"notes"});
    const Viewer viewer{document};
    std::cout << "  owners: " << document.use_count() << '\n';
    viewer.show();
    auto second_owner = document;
    std::cout << "  owners: " << document.use_count() << '\n';
    document.reset();
    viewer.show();
    second_owner.reset();
    viewer.show();
}
```

**Predict before you run:** (1) which of the three lines `make`, `copy`, `move` appears for `copied` and which for `moved`? (2) What is `first.size()` after the move? (3) When exactly does `closed handle 1` print: when `one` is moved from, or at the end of the block? (4) Does the viewer still see the document after `document.reset()`?

## Run it
In `lesson05`:

**File: terminal (not a saved file)**
```text
cmake -S . -B build
cmake --build build
```
What you see: configure ends with `-- Build files have been written to: ` and your folder; the build ends without a line containing `error`. With the MSYS2 compiler add `-G Ninja` to the first command.

Run: Windows PowerShell `.\build\out\ownership.exe`; macOS/Linux `./build/out/ownership`.

Expected output (typical):

**File: terminal output (program output only, not a saved file)**
```text
-- copy and move
  make first
  copy first
  move first
  sizes: first 0, copied 16, moved 16
-- unique_ptr
  opened handle 1
  one is empty, two is set
  closed handle 1
  after the block
-- shared_ptr and weak_ptr
  owners: 1
  viewing notes
  owners: 2
  viewing notes
  document is gone
```

## How it works
1. **Lvalues and rvalues, in one sentence.** An *lvalue* has a name and lives on (`first`); an *rvalue* is a temporary about to disappear (the result of `std::string{...}`, a function's return value). A move constructor takes an rvalue reference (`Buffer&&`), which binds to temporaries, so it may steal their resources.
2. **`std::move` does not move anything.** It is only a cast that says "treat this lvalue as an rvalue". The actual move happens when a constructor taking `Buffer&&` is chosen. That is why `Buffer moved{std::move(first)}` picks the move constructor, and `Buffer copied{first}` (no cast) picks the copy constructor.
3. **The move constructor** steals: `std::move(other.name_)` moves the string, `std::move(other.data_)` hands over the array, and `std::exchange(other.size_, 0)` returns the old size and sets the source to 0. The source is left *valid but empty*. Misconception: a moved-from object is not destroyed and not garbage: you may assign to it or destroy it, but you must not assume its value (here `size()` reports 0). Reading a moved-from `std::string`'s value is allowed but gives an unspecified result.
4. **`noexcept` on a move constructor matters.** When a `std::vector` grows, it moves elements to the new storage only if the move constructor cannot throw (`noexcept`) or if the type cannot be copied at all; otherwise it copies, to keep its promise that a failure leaves the old data intact. A move that is not `noexcept` silently turns into a copy there.
5. **The rule of five and the rule of zero.** If a class needs a custom destructor, copy constructor, copy assignment, move constructor or move assignment, it usually needs all five (decide each: write it, default it or delete it). `Buffer` writes the copy and move constructors, deletes both assignments, and leaves the destructor to the compiler because every member releases itself. The copy constructor is only needed because a `unique_ptr` cannot be copied, so a deep copy must be written by hand. Better: avoid the problem. If every member already manages itself (`std::string`, `std::vector`, `std::unique_ptr`), declare none of the five and the compiler writes correct ones (**rule of zero**). `Buffer` could be rule-of-zero if it kept a `std::vector<char>` instead of a raw array and a size.
6. **`std::unique_ptr` with a deleter.** `unique_ptr<Handle, HandleCloser>` calls `HandleCloser::operator()` instead of plain `delete`. The type of the deleter is part of the type of the pointer, so there is no run-time cost. This is how you wrap anything that has a "release" function: a C library's `close`, `fclose`, `SDL_DestroyWindow` (the [capstone](../../../../capstones/desktop-cpp/tutorials/phase-1-setup/01-setup-and-window.md) does exactly this for SDL windows). The single `new` in the program sits in `open_handle` and is handed to its owner on the same line; a real C API would return the pointer for you. `two = std::move(one)` transfers ownership; `one` becomes null, and the handle is closed exactly once, when `two` leaves its block.
7. **`std::shared_ptr` and `std::weak_ptr`.** A `shared_ptr` keeps a counter next to the object (`use_count()`); the object is destroyed when the last owner goes. `make_shared` allocates the object and the counter together. A `weak_ptr` watches without owning: `lock()` returns a `shared_ptr` if the object is still alive, or an empty one. After `document.reset()` the second owner still holds the notes, so the viewer sees them; after `second_owner.reset()` the count reaches zero, the document is destroyed, and `lock()` returns empty.
8. **Cycles.** If A owns B through a `shared_ptr` and B owns A through a `shared_ptr`, neither count ever reaches zero and both leak. Make one direction a `weak_ptr`.

**Why this, not that**

| Situation | Instead of | Use | Why |
|---|---|---|---|
| One owner | `shared_ptr`, raw `new`/`delete` | `unique_ptr` (or a plain member) | No counter, no sharing, cannot be copied by accident |
| Several owners of one object | copies, raw pointers | `shared_ptr` | Last owner out destroys it; use sparingly |
| Looking at a shared object | a raw pointer or a second `shared_ptr` | `weak_ptr` | Notices when the object is gone; breaks cycles |
| A non-memory resource | a class with a hand-written destructor | `unique_ptr` + custom deleter | Reuses tested move and ownership logic |
| A function only uses an object | `const std::unique_ptr<T>&` / `shared_ptr` parameter | `T&` or `T*` | The callee does not need to know who owns it |

```mermaid
flowchart LR
    subgraph unique["unique_ptr: one owner"]
        A["one (empty after move)"] -.->|"std::move"| B["two owns Handle 1"]
    end
    subgraph shared["shared_ptr: counted owners"]
        D["document"] --> O["Document 'notes' (count 2 then 1 then 0)"]
        S["second_owner"] --> O
        W["viewer weak_ptr"] -. "lock() if alive" .-> O
    end
```

## Try it

**Rung 1, guided.** Copy `exercise/starter` and rename the copy `try05` next to `lesson05` (the try folder must directly contain `CMakeLists.txt`, the one from Step 2). The starter has a `Meter` class that owns a `std::unique_ptr<int>` and cannot be copied. Its move constructor is empty, so the new meter has nothing. Fill it in.

**File: `try05/main.cpp (starter)`**
```cpp
#include <iostream>
#include <memory>
#include <utility>

class Meter {
public:
    explicit Meter(int start) : value_{std::make_unique<int>(start)} {}

    Meter(const Meter&) = delete;
    Meter& operator=(const Meter&) = delete;

    // TODO: take over other's value_ so that other becomes empty (std::move on the unique_ptr).
    Meter(Meter&& other) noexcept {
        (void)other;
    }

    [[nodiscard]] bool empty() const { return value_ == nullptr; }
    [[nodiscard]] int read() const { return value_ ? *value_ : -1; }

private:
    std::unique_ptr<int> value_;
};

int main() {
    Meter first{5};
    const Meter second{std::move(first)};
    std::cout << "first empty: " << std::boolalpha << first.empty() << '\n';
    std::cout << "second reads: " << second.read() << '\n';
}
```
Expected output after you finish:

**File: terminal output (program output only, not a saved file)**
```text
first empty: true
second reads: 5
```
Before your change it prints `first empty: false` and `second reads: -1`.

**Rung 2, change.** Add `Meter& operator=(Meter&& other) noexcept` that moves the value across (and handles `this == &other` by doing nothing). Test it with a second meter and a move assignment. Predict `empty()` for both objects first.

**Rung 3, stretch (optional).** Make a `Parent` and a `Child` that each hold a `shared_ptr` to the other, count how many destructor messages print, then change one link to `weak_ptr` and compare. Write one sentence on which side should own.

<details><summary>Solution (Rung 1)</summary>

**File: `try05/main.cpp (solution, the move constructor)`**
```cpp
    Meter(Meter&& other) noexcept : value_{std::move(other.value_)} {}
```
The member initialiser list moves the `unique_ptr`; the source's pointer becomes null, so `first.empty()` is `true`. The rest of the file is unchanged. The finished project is in `exercise/solution`.

</details>

## Check yourself
1. What does `std::move(x)` do by itself?
   <details><summary>Answer</summary>Nothing at run time: it casts <code>x</code> to an rvalue so that a move constructor or move assignment can be chosen.</details>
2. Predict: after `HandlePtr two = std::move(one);`, what does `one` hold and who closes the handle?
   <details><summary>Answer</summary><code>one</code> is null; <code>two</code> closes the handle when it is destroyed.</details>
3. Why should a move constructor be `noexcept`?
   <details><summary>Answer</summary>A <code>std::vector</code> only moves elements while growing if the move cannot throw; otherwise it copies them.</details>
4. When does a `weak_ptr::lock()` return an empty pointer?
   <details><summary>Answer</summary>When the last <code>shared_ptr</code> owner has already gone and the object was destroyed.</details>

## Phase review (lessons 01 to 05)
1. Which type would you return from a function that may or may not find a number, and which for "an int, a bool or a string"? <details><summary>Answer</summary><code>std::optional&lt;int&gt;</code>, and <code>std::variant&lt;int, bool, std::string&gt;</code>.</details>
2. A function reads text and numbers it does not keep. Which parameter types fit best? <details><summary>Answer</summary><code>std::string_view</code> and <code>std::span&lt;const int&gt;</code>.</details>
3. How would you sort a vector of structs by one member, and how would you list the names of those above a limit without making a temporary vector? <details><summary>Answer</summary><code>std::ranges::sort(v, {}, &amp;T::member)</code>, and <code>v | std::views::filter(...) | std::views::transform(...)</code>.</details>
4. Which keyword makes a template reject a wrong type at the call? <details><summary>Answer</summary>A <code>concept</code> used in the template parameter list or a <code>requires</code> clause.</details>
5. You wrap an SDL window pointer so it is destroyed automatically. What do you use? <details><summary>Answer</summary>A <code>std::unique_ptr</code> with a custom deleter.</details>

## Common mistakes
The messages are typical; exact wording depends on your compiler.

| Symptom or error text | Cause | Fix |
|---|---|---|
| `use of deleted function 'Buffer::Buffer(const Buffer&)'` | A class with a `unique_ptr` member is copied | Move it (`std::move`) or pass a reference |
| Output shows `copy` where you expected `move` | The source was not cast with `std::move`, or the move constructor is missing or not `noexcept` in a vector | Add `std::move`, define a `noexcept` move constructor |
| Wrong value after `std::move(x)` then reading `x` | A moved-from object has an unspecified value | Reassign it before use, or do not read it |
| A `shared_ptr` object never destroyed | A cycle of `shared_ptr`s | Make one link a `weak_ptr` |
| `double free` or crash at exit (only if you build two owners from one raw pointer) | Two owning raw pointers or two `shared_ptr`s built from the same raw pointer | Create one owner with `make_unique` or `make_shared` and copy the owner, never the raw pointer |

## Best practice
Express ownership in types: a plain object or `unique_ptr` for one owner, `shared_ptr` only for real shared ownership, and rule of zero whenever possible. Source: C++ Core Guidelines, R.20 "Use unique_ptr or shared_ptr to represent ownership" https://isocpp.github.io/CppCoreGuidelines/CppCoreGuidelines#r20-use-unique_ptr-or-shared_ptr-to-represent-ownership and C.20 "If you can avoid defining default operations, do" https://isocpp.github.io/CppCoreGuidelines/CppCoreGuidelines#c20-if-you-can-avoid-defining-default-operations-do

## Going further
- Move semantics on cppreference: https://en.cppreference.com/w/cpp/language/move_constructor
- Smart pointers: https://en.cppreference.com/w/cpp/memory
- Lesson 09 wraps the SQLite C API with `unique_ptr` and custom deleters; the capstone does the same for SDL: [desktop-cpp chapter 01](../../../../capstones/desktop-cpp/tutorials/phase-1-setup/01-setup-and-window.md).

## Summary
- You explained copy versus move, wrote a `noexcept` move constructor and described a moved-from object.
- You gave `std::unique_ptr` a custom deleter and transferred ownership with `std::move`.
- You shared a document with `std::shared_ptr`, watched it with `std::weak_ptr` and saw `lock()` fail once the owners were gone.
- You reviewed phase 1 (optional, variant, views, ranges, templates, ownership).

## Next lesson
[06. Errors: exceptions and std::expected](../phase-2-tools-and-quality/06-errors-exceptions-and-expected.md): choose between exceptions and returned errors, and use C++23 `std::expected`.

---
track: cpp
level: 201
phase: 1
phase_name: modern-language
lesson: "04"
title: "Templates and concepts"
time: 60 min
prerequisites: [cpp-101, cpp-201-01, cpp-201-03]
versions: { cmake: "3.28 or newer", cxx: "C++20" }
verified: 2026-12-06 on Windows 11, MSVC 19.52, CMake 4.3.1
source: source/cpp/201-hero-to-super-hero/phase-1-modern-language/04-templates-and-concepts/
assets: []
---

# 04. Templates and concepts


## What you will be able to do
By the end of this lesson you will be able to:
- write a function template and a class template that work for many types;
- state what a template accepts with a `concept` and a `requires` clause;
- choose code per type at compile time with `if constexpr`;
- explain where template code lives and why a wrong type is rejected at compile time.

## Recap
1. In lesson 03, what is a projection?
   <details><summary>Answer</summary>A function (here a member pointer such as <code>&amp;Player::score</code>) applied to each element before the algorithm compares or tests it.</details>
2. In lesson 01, what does <code>std::optional&lt;T&gt;</code> return when it is empty and you call <code>value_or(x)</code>?
   <details><summary>Answer</summary><code>x</code>.</details>
3. In 101 lesson 06, <code>std::vector&lt;int&gt;</code> and <code>std::vector&lt;std::string&gt;</code> are two types from one definition. What is that definition called?
   <details><summary>Answer</summary>A class template.</details>

## Why it matters
A cookie cutter makes the same shape in any dough. A template is a cutter for code: you write the logic once, and the compiler stamps out a version for each type you use (`int`, `double`, `std::string`). The standard library is made of templates (`std::vector`, `std::optional`, every algorithm). Before C++20 a wrong type produced hundreds of lines of error messages from deep inside the template. **Concepts** (C++20) let the template state its requirements up front ("any number", "anything that can be printed"), so a mistake is reported at the call, in plain words. In application code you write templates less often than you use them, but small generic helpers and containers repay the effort.

## What you will build
A tiny toolbox: `average` for any range of numbers, `show` for anything printable, `describe` that formats integers, floats and text differently, and `BoundedStack<T>`, a stack that refuses to grow past a limit.

## Before you start
- Recommended: lessons 01 to 03.
- Tools: as in [lesson 01](01-optional-variant-bindings.md#before-you-start); concepts and `<ranges>` need GCC 11+ (check `g++ --version`), Clang 14+ with libstdc++ 11+ or libc++ 16+ (macOS: `clang++ --version`, see lesson 03 for the GCC fallback), or Visual Studio 2022 or 2026.
- Time: 60 minutes.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/cpp/201-hero-to-super-hero/phase-1-modern-language/04-templates-and-concepts/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- Folder `lesson04`, program name `generics`; the steps are the ones of lesson 01 with these names.

## Steps

### Step 1. Create the folder
**File: terminal (not a saved file), Windows PowerShell**
```powershell
New-Item -ItemType Directory -Force -Path "$HOME/code101/cpp201/lesson04" | Out-Null
Set-Location "$HOME/code101/cpp201/lesson04"
```

**File: terminal (not a saved file), macOS/Linux**
```bash
mkdir -p "$HOME/code101/cpp201/lesson04"
cd "$HOME/code101/cpp201/lesson04"
```
Open only this folder in VS Code (**File > Open Folder**, choose `lesson04`, then **Terminal > New Terminal**).

### Step 2. Write the build recipe
Create `CMakeLists.txt` in `lesson04`, paste the text and save it. It is the file of lesson 01 Step 2 with the program name `generics`.

**File: `CMakeLists.txt`**
```cmake
cmake_minimum_required(VERSION 3.28)
project(generics LANGUAGES CXX)

# Put the finished program in build/out on every system.
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")

add_executable(generics main.cpp)
target_compile_features(generics PRIVATE cxx_std_20)
set_target_properties(generics PROPERTIES CXX_EXTENSIONS OFF)

if(MSVC)
  target_compile_options(generics PRIVATE /W4 /permissive-)
else()
  target_compile_options(generics PRIVATE -Wall -Wextra -Wpedantic)
endif()
```

### Step 3. Write the program
Create `main.cpp` in `lesson04`, type it whole and save it.

**File: `main.cpp`**
```cpp
#include <concepts>
#include <cstddef>
#include <iostream>
#include <optional>
#include <ranges>
#include <string>
#include <type_traits>
#include <utility>
#include <vector>

template <class T>
concept Number = std::integral<T> || std::floating_point<T>;

template <class T>
concept Printable = requires(std::ostream& out, const T& value) {
    out << value;
};

template <std::ranges::input_range R>
    requires Number<std::ranges::range_value_t<R>>
double average(const R& values) {
    double total = 0.0;
    std::size_t count = 0;
    for (const auto& value : values) {
        total += static_cast<double>(value);
        ++count;
    }
    return count == 0 ? 0.0 : total / static_cast<double>(count);
}

template <Printable T>
void show(const std::string& label, const T& value) {
    std::cout << label << ": " << value << '\n';
}

template <class T>
std::string describe(const T& value) {
    if constexpr (std::is_integral_v<T>) {
        return "integer " + std::to_string(value);
    } else if constexpr (std::is_floating_point_v<T>) {
        return "float " + std::to_string(value);
    } else {
        return "text " + std::string{value};
    }
}

template <class T>
class BoundedStack {
public:
    explicit BoundedStack(std::size_t limit) : limit_{limit} {}

    bool push(T value) {
        if (items_.size() >= limit_) {
            return false;
        }
        items_.push_back(std::move(value));
        return true;
    }

    std::optional<T> pop() {
        if (items_.empty()) {
            return std::nullopt;
        }
        T top = std::move(items_.back());
        items_.pop_back();
        return top;
    }

    [[nodiscard]] std::size_t size() const { return items_.size(); }

private:
    std::size_t limit_;
    std::vector<T> items_;
};

int main() {
    const std::vector<int> whole{1, 2, 3, 4};
    const std::vector<double> halves{1.5, 2.5};
    std::cout << "average of ints: " << average(whole) << '\n';
    std::cout << "average of doubles: " << average(halves) << '\n';

    show("answer", 42);
    show("name", std::string{"Ada"});

    std::cout << describe(7) << '\n';
    std::cout << describe(2.5) << '\n';
    std::cout << describe(std::string{"hi"}) << '\n';

    BoundedStack<int> numbers{2};
    std::cout << std::boolalpha;
    std::cout << "push 1: " << numbers.push(1) << '\n';
    std::cout << "push 2: " << numbers.push(2) << '\n';
    std::cout << "push 3: " << numbers.push(3) << '\n';
    std::cout << "size: " << numbers.size() << '\n';
    while (const auto top = numbers.pop()) {
        std::cout << "popped " << *top << '\n';
    }

    BoundedStack<std::string> words{1};
    words.push("hello");
    std::cout << "words: " << words.pop().value_or("empty") << '\n';
    std::cout << "words: " << words.pop().value_or("empty") << '\n';
}
```

**Predict before you run:** `average` of `1, 2, 3, 4` is 2.5. What does `std::cout` print for the average of `1.5` and `2.5`: `2` or `2.0`? In which order do the two `popped` lines come, and why?

## Run it
In `lesson04`:

**File: terminal (not a saved file)**
```text
cmake -S . -B build
cmake --build build
```
What you see: configure ends with `-- Build files have been written to: ` and your folder; the build ends without a line containing `error`. With the MSYS2 compiler add `-G Ninja` to the first command.

Run: Windows PowerShell `.\build\out\generics.exe`; macOS/Linux `./build/out/generics`.

Expected output (typical):

**File: terminal output (program output only, not a saved file)**
```text
average of ints: 2.5
average of doubles: 2
answer: 42
name: Ada
integer 7
float 2.500000
text hi
push 1: true
push 2: true
push 3: false
size: 2
popped 2
popped 1
words: hello
words: empty
```
`std::cout` prints a `double` with up to six significant digits and no trailing zeros, so `2.0` appears as `2`. A stack gives back the last item pushed first, so `2` is popped before `1`. `std::to_string` always prints six decimals, hence `2.500000`.

## How it works
1. **A template is not code yet.** `template <class T> class BoundedStack` is a recipe. When `main` writes `BoundedStack<int>` the compiler generates a real class with `T` replaced by `int`; `BoundedStack<std::string>` generates a second, separate class. This is *instantiation*; it happens at compile time and costs nothing at run time. Misconception: templates are not "generic at run time" like `Object` in other languages; each type gets its own compiled code.
2. **Deduction.** For `average(whole)` the compiler works out `R = std::vector<int>` from the argument; you never write `average<std::vector<int>>(whole)`. For classes you write the type yourself (`BoundedStack<int>`).
3. **Concepts.** `concept Number = std::integral<T> || std::floating_point<T>;` names a requirement. `<concepts>` provides many (`std::integral`, `std::totally_ordered`, ...). `Printable` is a *requires expression*: it is true when the code `out << value` would compile for that `T`.
4. **Three ways to attach a concept.** `template <Printable T>` (as in `show`); a trailing or separate `requires` clause (as in `average`, which also uses `std::ranges::input_range` for "anything you can loop over" and `range_value_t<R>` for "the type of its elements"); or the abbreviated form `void f(Number auto x)`. All three mean the same. If you pass a type that fails the concept, the compiler says that the constraint is not satisfied at the *call*, naming the concept.
5. **`if constexpr`** decides at compile time which branch is compiled. In `describe<int>` only the first `return` exists; the others are thrown away, so `std::string{value}` is never compiled for an `int`. A normal `if` would try to compile all three branches for every type and fail.
6. **Class template members.** `push(T value)` takes the item by value and moves it into the vector; `pop` returns `std::optional<T>` so an empty stack is an ordinary answer, not an error (lesson 01). The `while (const auto top = numbers.pop())` loop stops at the first empty answer.
7. **Why templates go in headers.** The compiler needs the full definition at every place that uses it, so templates go in **headers**, not in a `.cpp` file. (Lesson 09's `Result` alias and `propagate` function are templates and live in a header for that reason.)

**Why this, not that**

| Need | Instead of | Use | Why |
|---|---|---|---|
| Same logic, many types | copy and paste, or `void*` | a template | One definition, full type checking, no run-time cost |
| Same logic, closed set of types | a template | plain overloads | Overloads give clearer errors when only two types matter |
| Different behaviour per type | many overloads or SFINAE tricks | `if constexpr` | One function, readable branches |
| Say what a template accepts | comments, or pages of errors | a concept | The requirement is checked and named at the call |
| Behaviour chosen at run time | a template | a virtual function or `std::variant` | A template decides at compile time only |

```mermaid
flowchart TD
    T["template class BoundedStack of T (a recipe)"]
    T -->|"BoundedStack of int"| I["generated class A"]
    T -->|"BoundedStack of std::string"| S["generated class B"]
    C["concept Printable"] -. "checked at the call" .-> SH["show of T"]
    SH -->|"int, string: accepted"| OK["compiles"]
    SH -->|"vector: rejected"| ERR["error names the concept"]
```

## Try it

**Rung 1, guided.** Copy `exercise/starter` and rename the copy `try04` next to `lesson04` (the try folder must directly contain `CMakeLists.txt`, the one from Step 2). The starter has a function template `largest` that currently always returns "nothing". Add a `requires` clause so that only ranges whose elements can be compared with `<` are accepted (`std::totally_ordered`), and make it return the largest element.

**File: `try04/main.cpp (starter)`**
```cpp
#include <concepts>
#include <iostream>
#include <optional>
#include <ranges>
#include <string>
#include <vector>

// TODO 1: add a requires clause so that R's elements can be compared with < (use std::totally_ordered).
// TODO 2: return the largest element, or std::nullopt for an empty range.
template <std::ranges::input_range R>
std::optional<std::ranges::range_value_t<R>> largest(const R& values) {
    (void)values;
    return std::nullopt;
}

template <class T>
void print(const std::string& label, const std::optional<T>& value) {
    if (value) {
        std::cout << label << ": " << *value << '\n';
    } else {
        std::cout << label << ": none\n";
    }
}

int main() {
    const std::vector<int> numbers{3, 9, 4};
    const std::vector<std::string> words{"pear", "apple"};
    const std::vector<int> nothing;
    print("numbers", largest(numbers));
    print("words", largest(words));
    print("nothing", largest(nothing));
}
```
Expected output after you finish:

**File: terminal output (program output only, not a saved file)**
```text
numbers: 9
words: pear
nothing: none
```
Before the change all three lines say `none`. Strings compare alphabetically, so `pear` is larger than `apple`.

**Rung 2, change.** Call `largest` on a `std::vector<std::vector<int>>` (vectors compare with `<` too; print only the `size()` of the answer, because `print` cannot show a vector) and on a `std::vector<const char*>` holding string literals (pointers compare by address, not alphabetically, so the "largest" is not what you want: `std::totally_ordered` checks that `<` exists, not that it means what you hope). Then try a type without `<`, such as `struct Point { int x; int y; };`, and read the error: it should name `std::totally_ordered`.

**Rung 3, stretch (optional).** Turn `BoundedStack` into a template with a second parameter, `template <class T, std::size_t Limit>`, so the limit is part of the type. Decide which design you prefer (limit at run time or compile time) and write down one situation for each.

<details><summary>Solution (Rung 1)</summary>

**File: `try04/main.cpp (solution, the largest function)`**
```cpp
template <std::ranges::input_range R>
    requires std::totally_ordered<std::ranges::range_value_t<R>>
std::optional<std::ranges::range_value_t<R>> largest(const R& values) {
    std::optional<std::ranges::range_value_t<R>> best;
    for (const auto& value : values) {
        if (!best || *best < value) {
            best = value;
        }
    }
    return best;
}
```
`best` starts empty; the first element fills it, and later elements replace it when they are larger. The rest of `main.cpp` is unchanged. The finished project is in `exercise/solution`.

</details>

## Check yourself
1. When does the compiler generate `BoundedStack<int>`?
   <details><summary>Answer</summary>When code first uses it, at compile time; each distinct <code>T</code> gets its own generated class.</details>
2. Why does `describe(7)` compile even though `std::string{value}` cannot be built from an `int`?
   <details><summary>Answer</summary>The branch is inside <code>if constexpr</code>; for <code>T = int</code> that branch is discarded and never compiled.</details>
3. Predict: what happens if you call `show("v", std::vector<int>{1, 2})`?
   <details><summary>Answer</summary>It does not compile: <code>std::vector&lt;int&gt;</code> does not satisfy <code>Printable</code> (there is no <code>operator&lt;&lt;</code> for it), and the error names the concept.</details>
4. Why do template definitions normally go into headers?
   <details><summary>Answer</summary>The compiler needs the whole definition wherever it instantiates the template; a definition hidden in a .cpp file leads to unresolved-symbol link errors.</details>

## Common mistakes
The messages are typical; exact wording depends on your compiler.

| Symptom or error text | Cause | Fix |
|---|---|---|
| `error: constraints not satisfied` / `the required expression ... is invalid` | The argument type does not meet the concept | Read which requirement failed; pass another type or add the missing operator |
| Linker error `undefined reference to 'largest<...>'` (or `LNK2019`), only if you move a template into a `.cpp` file | Template definition is in a `.cpp` file | Move the definition into the header |
| `describe(7)` fails with an error inside `std::string{value}` (typical: "no matching constructor") | You wrote a plain `if` instead of `if constexpr`, so every branch is compiled for every type | Use `if constexpr` |
| `error: 'concept' ... was not declared` or `std::integral` not found | `#include <concepts>` missing, or not compiling as C++20 | Add the include; check `cxx_std_20` |
| Long error about `no match for 'operator<'` | A template used `<` on a type without it and has no concept | Add `requires std::totally_ordered<T>` |
| `missing 'typename' prior to dependent type name` | A nested type of a template parameter was used without `typename` | Write `typename R::value_type` (or use `std::ranges::range_value_t<R>`) |

## Best practice
Constrain every template with a concept so the requirement is part of the interface and errors appear at the call, and keep template code small and in headers. Source: C++ Core Guidelines, T.10 "Specify concepts for all template arguments" https://isocpp.github.io/CppCoreGuidelines/CppCoreGuidelines#t10-specify-concepts-for-all-template-arguments and cppreference "Constraints and concepts" https://en.cppreference.com/w/cpp/language/constraints

## Going further
- Standard concepts: https://en.cppreference.com/w/cpp/concepts
- Level 301 goes deeper (variadic templates, metaprogramming, writing your own range adaptors).

## Summary
- You wrote a function template and a class template and saw that each type gets its own generated code.
- You stated requirements with concepts and `requires` clauses and read what a rejected type looks like.
- You chose code per type at compile time with `if constexpr`.
- You explained why template definitions live in headers.

## Next lesson
[05. Move semantics and smart pointers](05-move-semantics-and-smart-pointers.md): how objects hand over their resources instead of copying them, and how `unique_ptr`, `shared_ptr` and `weak_ptr` express ownership.

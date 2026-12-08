---
track: cpp
level: 201
phase: 2
phase_name: tools-and-quality
lesson: "06"
title: "Errors: exceptions and std::expected"
time: 60 min
prerequisites: [cpp-101, cpp-201-01]
versions: { cmake: "3.28 or newer", cxx: "C++23 (this lesson only)" }
verified: 2026-12-06 on Windows 11, MSVC 19.52, CMake 4.3.1
source: source/cpp/201-hero-to-super-hero/phase-2-tools-and-quality/06-errors-exceptions-and-expected/
assets: []
---

# 06. Errors: exceptions and std::expected


## What you will be able to do
By the end of this lesson you will be able to:
- decide whether a failure should be an exception or a returned error;
- return `std::expected<T, E>` and combine results with `transform`, `and_then` and `or_else`;
- throw from a constructor that cannot create a valid object, and catch by `const` reference;
- name the three exception-safety guarantees and say what `noexcept` promises.

## Recap
1. In 101 lesson 11, what does `throw` do and where does the program continue?
   <details><summary>Answer</summary>It stops the current function and unwinds the stack (running destructors) until a matching <code>catch</code> is found.</details>
2. In lesson 01, why is `std::optional` not enough for "this text is not a number"?
   <details><summary>Answer</summary>It says that there is no value but not why.</details>
3. In lesson 05, why is cleanup in destructors important for exceptions?
   <details><summary>Answer</summary>Destructors run during unwinding, so RAII objects release their resources even when an exception passes through.</details>

## Why it matters
A restaurant has two ways to report a problem: the cook shouts across the kitchen (an exception, which interrupts everyone until someone handles it) or hands the waiter a note with the plate (a returned error, which the waiter must read). Shouting is right for a fire; a note is right for "no more salmon". C++ gives you both. Exceptions suit failures that the immediate caller cannot sensibly handle (cannot create a valid object, out of memory). Returned errors suit failures that are normal and expected (the user typed text that is not a number) and where you want the compiler to remind the caller. C++23 added `std::expected<T, E>` for the second style. The [desktop capstone](../../../../capstones/desktop-cpp/README.md) uses `tl::expected`, a library with the same interface, because it must also build as C++20.

## What you will build
A percent parser that never throws and returns a reason when it fails, a chain of steps that combines results, and a `Volume` class whose constructor throws when given a bad value.

## Before you start
- Recommended: lessons 01 to 05.
- Tools: CMake 3.28 or newer and VS Code as in [lesson 01](../phase-1-modern-language/01-optional-variant-bindings.md#before-you-start), plus **a compiler and standard library with C++23 `std::expected` including its monadic operations (`transform`, `and_then`, `or_else`)**. This is the only lesson of the level that needs C++23; lessons 07 to 11 use `tl::expected`, which works with C++20 and has the same member functions. Minimum versions (cppreference compiler-support table and the library release notes): GCC 13, Clang with libc++ 17, or Visual Studio 2022 17.6 (MSVC 19.36) or newer. The compiler of 101 lesson 01 (Visual Studio 2026 Build Tools) qualifies. Check:

| System | Check command | You can continue when |
|---|---|---|
| Windows (PowerShell) | `& "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationVersion` | The first two numbers are `17.6` or higher (Visual Studio 2022 prints `17.x.x.x`, Visual Studio 2026 prints `18.x.x.x`). If lower: Start menu, **Visual Studio Installer**, **Update** |
| Linux | `g++ --version` | The first line ends in major version `13` or higher (Ubuntu 24.04 ships 13). Otherwise install a newer GCC from your distribution |
| macOS | `clang++ --version` | Apple's libc++ trails the LLVM numbers, so the `#error` guard in Step 3 is the real test. If it stops the build, run `brew install gcc` and configure with `cmake -S . -B build -DCMAKE_CXX_COMPILER="$(ls "$(brew --prefix)"/bin/g++-* | head -n 1)"` (a fresh `build` folder: delete the old one first) |

  If you cannot get a suitable compiler, read this lesson and continue with lesson 07.
- Time: 60 minutes.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/cpp/201-hero-to-super-hero/phase-2-tools-and-quality/06-errors-exceptions-and-expected/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- Folder `lesson06`, program name `errors`; the steps are the ones of lesson 01 with these names.

## Steps

### Step 1. Create the folder
**File: terminal (not a saved file), Windows PowerShell**
```powershell
New-Item -ItemType Directory -Force -Path "$HOME/code101/cpp201/lesson06" | Out-Null
Set-Location "$HOME/code101/cpp201/lesson06"
```

**File: terminal (not a saved file), macOS/Linux**
```bash
mkdir -p "$HOME/code101/cpp201/lesson06"
cd "$HOME/code101/cpp201/lesson06"
```
Open only this folder in VS Code (**File > Open Folder**, choose `lesson06`, then **Terminal > New Terminal**).

### Step 2. Write the build recipe
Create `CMakeLists.txt` in `lesson06`, paste the text and save it. This differs from earlier lessons in one line: the program asks for the C++23 standard.

**File: `CMakeLists.txt`**
```cmake
cmake_minimum_required(VERSION 3.28)
project(errors LANGUAGES CXX)

# Put the finished program in build/out on every system.
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")

add_executable(errors main.cpp)
# std::expected is C++23, so this lesson asks for the newer standard.
target_compile_features(errors PRIVATE cxx_std_23)
set_target_properties(errors PROPERTIES CXX_EXTENSIONS OFF)

if(MSVC)
  target_compile_options(errors PRIVATE /W4 /permissive-)
else()
  target_compile_options(errors PRIVATE -Wall -Wextra -Wpedantic)
endif()
```
If CMake's configure step says the compiler does not know `cxx_std_23`, the compiler is too old for this lesson.

### Step 3. Write the program
Create `main.cpp` in `lesson06`, type it whole and save it.

**File: `main.cpp`**
```cpp
#include <version>

#if !defined(__cpp_lib_expected) || __cpp_lib_expected < 202211L
#error "This lesson needs std::expected with monadic operations (C++23): GCC 13, Clang with libc++ 17 or Visual Studio 2022 17.6, or newer."
#endif

#include <charconv>
#include <expected>
#include <iostream>
#include <stdexcept>
#include <string_view>
#include <system_error>

enum class ParseError { Empty, NotANumber, OutOfRange };

std::string_view message(ParseError error) {
    switch (error) {
        case ParseError::Empty:
            return "empty input";
        case ParseError::NotANumber:
            return "not a number";
        case ParseError::OutOfRange:
            return "out of range";
    }
    return "unknown error";
}

std::expected<int, ParseError> parse_percent(std::string_view text) {
    if (text.empty()) {
        return std::unexpected{ParseError::Empty};
    }
    int value{};
    const char* last = text.data() + text.size();
    const auto [end, error] = std::from_chars(text.data(), last, value);
    if (error == std::errc::result_out_of_range) {
        return std::unexpected{ParseError::OutOfRange};
    }
    if (error != std::errc{} || end != last) {
        return std::unexpected{ParseError::NotANumber};
    }
    if (value < 0 || value > 100) {
        return std::unexpected{ParseError::OutOfRange};
    }
    return value;
}

std::expected<int, ParseError> cap_at_90(int percent) {
    if (percent > 90) {
        return std::unexpected{ParseError::OutOfRange};
    }
    return percent;
}

class Volume {
public:
    explicit Volume(int percent) : percent_{percent} {
        if (percent < 0 || percent > 100) {
            throw std::out_of_range{"volume must be 0 to 100"};
        }
    }

    [[nodiscard]] int percent() const noexcept { return percent_; }

private:
    int percent_;
};

int main() {
    for (const std::string_view text : {"40", "", "abc", "250", "99999999999", "100"}) {
        const auto result = parse_percent(text);
        if (result) {
            std::cout << '"' << text << "\" -> " << *result << '\n';
        } else {
            std::cout << '"' << text << "\" -> error: " << message(result.error()) << '\n';
        }
    }

    const auto doubled = parse_percent("40").transform([](int percent) { return percent * 2; });
    std::cout << "transform: " << doubled.value_or(-1) << '\n';

    const auto fallback = parse_percent("loud").or_else([](ParseError) -> std::expected<int, ParseError> { return 50; });
    std::cout << "or_else: " << *fallback << '\n';

    const auto capped = parse_percent("95").and_then(cap_at_90);
    std::cout << "and_then: " << (capped ? "ok" : message(capped.error())) << '\n';

    try {
        const Volume loud{150};
        std::cout << "volume " << loud.percent() << '\n';
    } catch (const std::out_of_range& error) {
        std::cout << "caught: " << error.what() << '\n';
    }
    const Volume quiet{20};
    std::cout << "volume " << quiet.percent() << '\n';
}
```

**Predict before you run:** `"99999999999"` is a number but does not fit in an `int`. Which error do you expect? What will `and_then(cap_at_90)` do with `95`, which is a valid percent but above 90?

## Run it
In `lesson06`:

**File: terminal (not a saved file)**
```text
cmake -S . -B build
cmake --build build
```
What you see: configure ends with `-- Build files have been written to: ` and your folder; the build ends without a line containing `error` (if it stops at `#error "This lesson needs std::expected ..."`, see Before you start). With the MSYS2 compiler add `-G Ninja` to the first command.

Run: Windows PowerShell `.\build\out\errors.exe`; macOS/Linux `./build/out/errors`.

Expected output (typical):

**File: terminal output (program output only, not a saved file)**
```text
"40" -> 40
"" -> error: empty input
"abc" -> error: not a number
"250" -> error: out of range
"99999999999" -> error: out of range
"100" -> 100
transform: 80
or_else: 50
and_then: out of range
caught: volume must be 0 to 100
volume 20
```

## How it works
1. **The guard at the top.** `<version>` defines feature-test macros. `__cpp_lib_expected` is the value your standard library reports for `std::expected`; `202211L` means the C++23 version with the monadic functions. If it is missing, `#error` stops the build with a readable message instead of a cascade of errors.
2. **`std::expected<int, ParseError>`** holds either an `int` (success) or a `ParseError` (failure), never both. It converts to `bool` (`if (result)`), `*result` or `result.value()` reads the value, and `result.error()` reads the error. `return value;` makes a success; `return std::unexpected{ParseError::Empty};` makes a failure. The error type is an `enum class`, so the caller can `switch` on it, translate it, or log it, and an error needs no allocation.
3. **`std::from_chars`** reports out-of-range numbers with the error code `result_out_of_range`; the program maps that and "range 0 to 100" to the same `OutOfRange`, and "not a whole number" to `NotANumber`.
4. **`transform`** applies a function to the *success* value and keeps a failure as it is (`40` becomes `80`). **`and_then`** applies a function that itself returns an `expected` (`cap_at_90` can fail), so steps chain without nested `if`s; the first failure short-circuits the rest. **`or_else`** runs only on failure and may turn it into a success (the fallback `50`). `value_or(-1)` reads the value or a default.
5. **Throwing from a constructor.** If `Volume`'s constructor cannot make a valid object, there is no object to return an error from. Throwing is the only way to say "construction failed", and it prevents half-built objects: the destructor of `Volume` never runs for an object whose constructor threw. The throw is caught by `const` reference (`catch (const std::out_of_range& error)`) so nothing is copied or sliced; `what()` returns the message. `std::out_of_range` is one of the standard types in `<stdexcept>` that all derive from `std::exception`.
6. **`noexcept`.** `percent()` is marked `noexcept`: a promise that it never throws. If a `noexcept` function does throw, the program calls `std::terminate`. Mark small getters, moves and destructors (destructors already are by default) and nothing else by habit.

**The three exception-safety guarantees** (what a function promises if it throws):
- *Basic*: nothing leaks and every object is still valid, but values may have changed.
- *Strong*: if the call fails, nothing changed (commit or roll back). The usual way is copy, change the copy, then swap or move it in; lesson 09's transaction does the same for a database.
- *No-throw* (`noexcept`): the call never fails. Required of destructors, `swap` and move operations that containers rely on.

RAII (lesson 05) is what makes the basic guarantee cheap: every resource has an owner object, so unwinding releases everything.

**Why this, not that**

| Failure | Instead of | Use | Why |
|---|---|---|---|
| Normal and expected (bad user input, file missing) | an exception | `std::expected` or `std::optional` | Visible in the signature; no hidden jump; cheap |
| Cannot build a valid object | a "valid" flag or `init()` method | a throwing constructor | No half-built objects |
| Programming error (a bug, such as an index that must never be out of range) | an exception that is caught and ignored | a check that stops (`assert`, `std::terminate`) or `[[nodiscard]]` + tests | A bug is not a runtime condition to handle |
| Crossing a C API (SQLite, SDL) | exceptions through C code | an error code converted at the boundary (lesson 09) | C code cannot unwind C++ exceptions safely |
| Projects built without exceptions (some games, embedded) | `throw` | `std::expected` everywhere | `-fno-exceptions` is a real build option |

Cost model, stated without numbers: a `try` block costs almost nothing when nothing is thrown; a `throw` is slow compared with a returned value, so never use exceptions for ordinary control flow. Measure before choosing for speed.

```mermaid
flowchart TD
    Q["Something can go wrong"] --> A{"Is it a normal, expected outcome?"}
    A -->|"yes: bad input, missing file"| E["return std::expected or optional"]
    A -->|"no"| B{"Can the caller continue sensibly?"}
    B -->|"no: no valid object, out of memory"| T["throw an exception"]
    B -->|"it is a bug"| X["assert or terminate, then fix the code"]
```

## Try it

**Rung 1, guided.** Copy `exercise/starter` and rename the copy `try06` next to `lesson06` (the try folder must directly contain `CMakeLists.txt`, the one from Step 2). The starter has a `parse_port` function that always fails with `NotANumber`. Make it accept whole numbers from 1 to 65535 and return `OutOfRange` for numbers that are too small, too large or do not fit an `int`.

**File: `try06/main.cpp (starter)`**
```cpp
#include <version>

#if !defined(__cpp_lib_expected) || __cpp_lib_expected < 202211L
#error "This exercise needs std::expected with monadic operations (C++23): GCC 13, Clang with libc++ 17 or Visual Studio 2022 17.6, or newer."
#endif

#include <charconv>
#include <expected>
#include <iostream>
#include <string_view>
#include <system_error>

enum class PortError { NotANumber, OutOfRange };

std::string_view message(PortError error) {
    return error == PortError::NotANumber ? "not a number" : "out of range";
}

// TODO: parse text as a whole number from 1 to 65535.
// Return PortError::NotANumber when text is not a whole number (empty text counts),
// and PortError::OutOfRange when the number, or its size, does not fit the range.
std::expected<int, PortError> parse_port(std::string_view text) {
    (void)text;
    return std::unexpected{PortError::NotANumber};
}

int main() {
    for (const std::string_view text : {"8080", "0", "http", "70000"}) {
        const auto port = parse_port(text);
        if (port) {
            std::cout << text << " -> " << *port << '\n';
        } else {
            std::cout << text << " -> " << message(port.error()) << '\n';
        }
    }
}
```
Expected output after you finish:

**File: terminal output (program output only, not a saved file)**
```text
8080 -> 8080
0 -> out of range
http -> not a number
70000 -> out of range
```
Before your change every line ends with `not a number`.

**Rung 2, change.** Add a function `std::expected<int, PortError> parse_user_port(std::string_view)` that rejects ports below 1024 (privileged on many systems) using `and_then` on `parse_port`. Decide whether this needs a third error value.

**Rung 3, stretch (optional).** Make the error type a struct with a code and a human message (`struct Error { Code code; std::string message; }`). Discuss in two sentences what you gain and what the extra allocation costs. The capstone's `Problem` type is an example.

<details><summary>Solution (Rung 1)</summary>

**File: `try06/main.cpp (solution, the parse_port function)`**
```cpp
std::expected<int, PortError> parse_port(std::string_view text) {
    int value{};
    const char* last = text.data() + text.size();
    const auto [end, error] = std::from_chars(text.data(), last, value);
    if (error == std::errc::result_out_of_range) {
        return std::unexpected{PortError::OutOfRange};
    }
    if (error != std::errc{} || end != last) {
        return std::unexpected{PortError::NotANumber};
    }
    if (value < 1 || value > 65535) {
        return std::unexpected{PortError::OutOfRange};
    }
    return value;
}
```
The order matters: first "too big for an `int`", then "not a whole number", then the range of valid ports. The finished project is in `exercise/solution`.

</details>

## Check yourself
1. Name one failure for which you would return an error and one for which you would throw.
   <details><summary>Answer</summary>Return: user typed text that is not a number. Throw: a constructor that cannot establish its invariant (or out of memory).</details>
2. What does `and_then` do when the first result already holds an error?
   <details><summary>Answer</summary>It does not call the function and passes the error on unchanged.</details>
3. Predict: does the destructor of `Volume` run for `Volume loud{150}`?
   <details><summary>Answer</summary>No. The constructor threw, so the object never finished construction (members already built are destroyed).</details>
4. Why `catch (const std::out_of_range& error)` and not `catch (std::out_of_range error)`?
   <details><summary>Answer</summary>Catching by value copies the exception and can slice a derived type; <code>const&amp;</code> avoids both.</details>

## Common mistakes
The messages are typical; exact wording depends on your compiler.

| Symptom or error text | Cause | Fix |
|---|---|---|
| `#error "This lesson needs std::expected ..."` | The standard library has no (full) `std::expected` (see the minimum versions in Before you start) | Update the compiler/standard library, or continue with `tl::expected` in lessons 07 to 11 |
| `CMake Error ... target_compile_features ... cxx_std_23` (typical) | CMake or the compiler does not know C++23 | Update the compiler (and CMake to 3.28 or newer) |
| Crash `std::terminate` / "terminate called after throwing" (only if you remove the `try`/`catch`) | An exception was not caught, or thrown out of a `noexcept` function | Catch in `main`, or remove `noexcept` |
| `*result` on a failed result gives garbage (only if you write it without a check) | `operator*` is unchecked | Test `if (result)` first, or use `value()` which throws `std::bad_expected_access` |

## Best practice
Use exceptions for failures the caller cannot handle locally and returned errors for expected failures, and make functions that must not fail `noexcept`. Source: C++ Core Guidelines, E.2 "Throw an exception to signal that a function can't perform its assigned task" https://isocpp.github.io/CppCoreGuidelines/CppCoreGuidelines#e2-throw-an-exception-to-signal-that-a-function-cant-perform-its-assigned-task and cppreference `std::expected` https://en.cppreference.com/w/cpp/utility/expected

## Going further
- The capstone's `Result<T>` alias and `Problem` type: [desktop-cpp chapter 02](../../../../capstones/desktop-cpp/tutorials/phase-2-http/02-http-and-json-client.md).
- `tl::expected` repository and documentation: https://github.com/TartanLlama/expected
- Exceptions in the C++ Core Guidelines (section E): https://isocpp.github.io/CppCoreGuidelines/CppCoreGuidelines#e-error-handling

## Summary
- You chose between an exception and a returned error for different failures.
- You returned `std::expected<int, ParseError>` and combined results with `transform`, `and_then` and `or_else`.
- You threw from a constructor and caught by `const` reference.
- You named the three exception-safety guarantees and what `noexcept` promises.

## Next lesson
[07. Dependencies and CMake presets with vcpkg](07-vcpkg-and-cmake-presets.md): pull in libraries (JSON, `tl::expected`) with a manifest and build the same way on every system.

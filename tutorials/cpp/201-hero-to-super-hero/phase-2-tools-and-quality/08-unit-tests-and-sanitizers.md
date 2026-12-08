---
track: cpp
level: 201
phase: 2
phase_name: tools-and-quality
lesson: "08"
title: "Unit tests and sanitizers"
time: 75 min
prerequisites: [cpp-101, cpp-201-07]
versions: { cmake: "3.28 or newer", cxx: "C++20", vcpkg-baseline: "9eec002df1cd109f8f104cd966a763daf9751489 (release 2026.10.16)", catch2: "3.16.0 (at the baseline)", sanitizers: "AddressSanitizer and UndefinedBehaviorSanitizer in GCC 11+ or Clang 14+ (Linux, macOS, or Ubuntu in WSL 2)" }
verified: 2026-12-06 on Windows 11, MSVC 19.52, CMake 4.3.1
source: source/cpp/201-hero-to-super-hero/phase-2-tools-and-quality/08-unit-tests-and-sanitizers/
assets: []
---

# 08. Unit tests and sanitizers


## What you will be able to do
By the end of this lesson you will be able to:
- write Catch2 test cases with `REQUIRE`, `CHECK`, `SECTION` and `GENERATE`, and run them through CMake presets and `ctest`;
- write a failing test first, then change the code until it passes;
- build the same code with AddressSanitizer and UndefinedBehaviorSanitizer and read the first lines of a report;
- explain what a test can prove and what only a sanitizer will find.

## Recap
1. In lesson 07, why is the logic in a library `config_core` and not in the executable?
   <details><summary>Answer</summary>Another program (the tests) can link the same library without running <code>main</code>.</details>
2. In lesson 07, what does a CMake preset replace?
   <details><summary>Answer</summary>A long list of command-line options for configure and build, kept in a file under version control.</details>
3. In lesson 06, why does <code>parseConfig</code> return an error instead of throwing?
   <details><summary>Answer</summary>Bad input is an expected outcome; the caller decides what to do.</details>

## Why it matters
A pilot runs a checklist before every flight, and a car gets a safety inspection every year: a small repeatable check is cheaper than a crash. **Unit tests** are your checklist: each one calls a small piece of code with known input and compares the answer with the expected one, in seconds, every time you change something. But a test only checks what you thought of. C++ lets you read past the end of an array or use freed memory without any error message; the program may even "work". **Sanitizers** are compiler options that add run-time checks for exactly those bugs, so the same tests and programs reveal them. You use both: tests for behaviour, sanitizers for memory and undefined behaviour.

## What you will build
You extend lesson 07's project: five Catch2 test cases for `parseConfig`, test presets, a CMake option that turns the sanitizers on, and a small demo program with three deliberate bugs that shows what the sanitizers print.

## Before you start
- Recommended: lessons 06 and 07 (you continue in the same project). vcpkg, Git, CMake and (Linux, macOS) Ninja are installed and checked (lesson 07, Step 1).
- Time: 75 minutes. The first configure installs Catch2 (a few minutes).
- New tools in this lesson:

| Tool | Version | Why you need it | Install | Check | Expected output |
|---|---|---|---|---|---|
| Catch2 | 3.16.0 (chosen by the vcpkg baseline) | The unit test framework | Nothing to install: the `tests` feature in `vcpkg.json` (Step 1) makes vcpkg build it during the first configure | The configure output lists `catch2:<triplet>@3.16.0` (typical) | The line appears once; later configures reuse it |
| `ctest` | comes with CMake | Runs the tests registered by CMake | Installed with CMake | `ctest --version` | `ctest version 3.28.x` or higher |
| AddressSanitizer and UndefinedBehaviorSanitizer | built into GCC 11+ and Clang 14+ (no separate install on Ubuntu with `build-essential` and on macOS with the Xcode command line tools) | Add run-time checks for memory errors and undefined behaviour | Linux: `sudo apt install build-essential` (Fedora: `sudo dnf install gcc-c++ libasan libubsan`); macOS: `xcode-select --install`; **Windows: use WSL, see "Windows with WSL" in Part B** | See the check below the table | No output and `0` |
| WSL 2 with Ubuntu (Windows only) | WSL 2, Ubuntu LTS | Gives Windows a GCC for the sanitizers (WSL 1 cannot run AddressSanitizer) | In an **administrator** PowerShell: `wsl --install -d Ubuntu`, restart if asked, create the Linux user name and password when Ubuntu starts | `wsl --list --verbose` | A row `Ubuntu` with `VERSION` `2` |

  Sanitizer check (Linux, macOS or inside WSL; run it in your home folder, it compiles one empty program):

  **File: terminal (not a saved file)**
  ```bash
  cd ~
  printf 'int main() { return 0; }\n' > sanitizer_check.cpp
  c++ -fsanitize=address,undefined sanitizer_check.cpp -o sanitizer_check
  ./sanitizer_check
  echo $?
  rm sanitizer_check sanitizer_check.cpp
  ```
  What you see: no compiler message, then `0`. If the compiler or linker complains about a missing `libasan` or `libubsan`, install the compiler packages of your distribution as in the table. Official download and install pages: https://learn.microsoft.com/en-us/windows/wsl/install (WSL), https://clang.llvm.org/docs/AddressSanitizer.html (sanitizers).
- **Sanitizers need GCC or Clang** (Linux, macOS, or Ubuntu inside WSL 2 on Windows). Visual Studio's compiler has its own AddressSanitizer (option `/fsanitize=address`, installed with the optional component "C++ AddressSanitizer"), but it needs different options and it has no UndefinedBehaviorSanitizer; this lesson uses WSL on Windows (Part B) and links the MSVC documentation under Going further.
- Work in your `lesson07` folder (the one that has `src/`, `CMakeLists.txt`, ...). If you want to keep lesson 07 as it was, copy the folder first and leave out `build` and `vcpkg_installed`, then rename it `lesson08`.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/cpp/201-hero-to-super-hero/phase-2-tools-and-quality/08-unit-tests-and-sanitizers/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- Unchanged from lesson 07, so not repeated here: `.gitignore`, `src/main.cpp`, `src/config/Config.hpp`, `src/config/Config.cpp`.

## Steps

### Step 1. Add Catch2 as an optional feature in `vcpkg.json`
Replace the file with this one. A vcpkg *feature* is an optional group of dependencies: the app does not need Catch2, so the test framework is only installed when the `tests` feature is on (and it is on by default).

**File: `vcpkg.json`**
```json
{
  "$schema": "https://raw.githubusercontent.com/microsoft/vcpkg-tool/main/docs/vcpkg.schema.json",
  "name": "config-reader",
  "version": "0.1.0",
  "builtin-baseline": "9eec002df1cd109f8f104cd966a763daf9751489",
  "dependencies": [
    "nlohmann-json",
    "tl-expected"
  ],
  "default-features": ["tests"],
  "features": {
    "tests": {
      "description": "Catch2, for the unit tests in tests/",
      "dependencies": ["catch2"]
    }
  }
}
```

### Step 2. Update `CMakeLists.txt`
Replace the file. New: three `option`s, the sanitizer flags, `add_subdirectory(tests)` and the demo target.

**File: `CMakeLists.txt`**
```cmake
cmake_minimum_required(VERSION 3.28)
project(config_reader VERSION 0.1.0 LANGUAGES CXX)

set(CMAKE_CXX_STANDARD 20)
set(CMAKE_CXX_STANDARD_REQUIRED ON)
set(CMAKE_CXX_EXTENSIONS OFF)
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")

option(CONFIG_BUILD_TESTS "Build the Catch2 unit tests (needs the vcpkg feature 'tests')" ON)
option(CONFIG_BUILD_DEMOS "Build the deliberately buggy sanitizer demo" OFF)
option(CONFIG_SANITIZE "Build with AddressSanitizer and UndefinedBehaviorSanitizer (GCC or Clang)" OFF)

if(CONFIG_SANITIZE)
  if(MSVC)
    message(FATAL_ERROR "CONFIG_SANITIZE is for GCC and Clang. On Windows use WSL (see the lesson).")
  endif()
  add_compile_options(-fsanitize=address,undefined -fno-omit-frame-pointer)
  add_link_options(-fsanitize=address,undefined)
endif()

find_package(nlohmann_json CONFIG REQUIRED)
find_package(tl-expected CONFIG REQUIRED)

add_library(warnings INTERFACE)
target_compile_options(warnings INTERFACE
    "$<$<CXX_COMPILER_ID:MSVC>:/W4;/permissive-;/utf-8>"
    "$<$<NOT:$<CXX_COMPILER_ID:MSVC>>:-Wall;-Wextra;-Wpedantic>")

add_library(config_core STATIC src/config/Config.cpp)
target_include_directories(config_core PUBLIC src)
target_link_libraries(config_core PUBLIC warnings nlohmann_json::nlohmann_json tl::expected)

add_executable(config_reader src/main.cpp)
target_link_libraries(config_reader PRIVATE config_core)

if(CONFIG_BUILD_TESTS)
  enable_testing()
  add_subdirectory(tests)
endif()

if(CONFIG_BUILD_DEMOS)
  add_executable(sanitizer_demo demo/sanitizer_demo.cpp)
  target_link_libraries(sanitizer_demo PRIVATE warnings)
endif()
```
`option(NAME "help text" default)` creates a switch that a preset or `-DNAME=ON` can flip. The sanitizer block must come **before** any target is created, because `add_compile_options` and `add_link_options` only affect targets made after them. `-fsanitize=address,undefined` turns on both checkers; `-fno-omit-frame-pointer` keeps stack traces readable. The compile and the link step both need the flag. `enable_testing()` switches on CTest, CMake's test runner; `add_subdirectory(tests)` reads `tests/CMakeLists.txt`.

### Step 3. Update `CMakePresets.json`
Replace the file. Compared with lesson 07: the `linux-asan` and `macos-asan` configure presets, their build presets, and test presets for every preset.

**File: `CMakePresets.json`**
```json
{
  "version": 6,
  "cmakeMinimumRequired": { "major": 3, "minor": 28, "patch": 0 },
  "configurePresets": [
    {
      "name": "base",
      "hidden": true,
      "binaryDir": "${sourceDir}/build/${presetName}",
      "toolchainFile": "$env{VCPKG_ROOT}/scripts/buildsystems/vcpkg.cmake"
    },
    {
      "name": "windows",
      "displayName": "Windows, Visual Studio generator, static libraries, with tests",
      "inherits": "base",
      "condition": { "type": "equals", "lhs": "${hostSystemName}", "rhs": "Windows" },
      "cacheVariables": { "VCPKG_TARGET_TRIPLET": "x64-windows-static-md" }
    },
    {
      "name": "linux",
      "displayName": "Linux, Ninja Multi-Config, with tests",
      "inherits": "base",
      "generator": "Ninja Multi-Config",
      "condition": { "type": "equals", "lhs": "${hostSystemName}", "rhs": "Linux" },
      "cacheVariables": { "VCPKG_TARGET_TRIPLET": "x64-linux" }
    },
    {
      "name": "macos",
      "displayName": "macOS on Apple silicon, Ninja Multi-Config, with tests",
      "inherits": "base",
      "generator": "Ninja Multi-Config",
      "condition": { "type": "equals", "lhs": "${hostSystemName}", "rhs": "Darwin" },
      "cacheVariables": { "VCPKG_TARGET_TRIPLET": "arm64-osx" }
    },
    {
      "name": "linux-asan",
      "displayName": "Linux with AddressSanitizer, UndefinedBehaviorSanitizer and the demo",
      "inherits": "linux",
      "cacheVariables": { "CONFIG_SANITIZE": "ON", "CONFIG_BUILD_DEMOS": "ON" }
    },
    {
      "name": "macos-asan",
      "displayName": "macOS with AddressSanitizer, UndefinedBehaviorSanitizer and the demo",
      "inherits": "macos",
      "cacheVariables": { "CONFIG_SANITIZE": "ON", "CONFIG_BUILD_DEMOS": "ON" }
    }
  ],
  "buildPresets": [
    { "name": "windows-debug", "configurePreset": "windows", "configuration": "Debug" },
    { "name": "windows-release", "configurePreset": "windows", "configuration": "Release" },
    { "name": "linux-debug", "configurePreset": "linux", "configuration": "Debug" },
    { "name": "linux-release", "configurePreset": "linux", "configuration": "Release" },
    { "name": "macos-debug", "configurePreset": "macos", "configuration": "Debug" },
    { "name": "macos-release", "configurePreset": "macos", "configuration": "Release" },
    { "name": "linux-asan", "configurePreset": "linux-asan", "configuration": "Debug" },
    { "name": "macos-asan", "configurePreset": "macos-asan", "configuration": "Debug" }
  ],
  "testPresets": [
    { "name": "windows", "configurePreset": "windows", "configuration": "Debug", "output": { "outputOnFailure": true } },
    { "name": "linux", "configurePreset": "linux", "configuration": "Debug", "output": { "outputOnFailure": true } },
    { "name": "macos", "configurePreset": "macos", "configuration": "Debug", "output": { "outputOnFailure": true } },
    { "name": "linux-asan", "configurePreset": "linux-asan", "configuration": "Debug", "output": { "outputOnFailure": true } },
    { "name": "macos-asan", "configurePreset": "macos-asan", "configuration": "Debug", "output": { "outputOnFailure": true } }
  ]
}
```
A preset that `inherits` another keeps its settings and adds its own: `linux-asan` is the `linux` preset plus two cache variables, and (because `binaryDir` uses `${presetName}`) it builds in its own folder `build/linux-asan`, so sanitizer and normal builds never mix. `outputOnFailure` makes `ctest` print a test's output only when it fails.

### Step 4. Add the tests
Create the folder `tests` in the project folder and two files in it. **Windows PowerShell:** `New-Item -ItemType Directory -Force -Path tests | Out-Null`; **macOS/Linux:** `mkdir -p tests`. (All steps of this lesson run in the project folder, `lesson07` or its copy `lesson08`; in VS Code open that folder with **File > Open Folder**.)

**File: `tests/CMakeLists.txt`**
```cmake
find_package(Catch2 3 CONFIG REQUIRED)
include(Catch)

# Every tests/test_*.cpp file is picked up. After adding a file, configure again.
file(GLOB TEST_SOURCES CONFIGURE_DEPENDS ${CMAKE_CURRENT_SOURCE_DIR}/test_*.cpp)

add_executable(config_tests ${TEST_SOURCES})
target_link_libraries(config_tests PRIVATE config_core Catch2::Catch2WithMain)
catch_discover_tests(config_tests)
```
`Catch2::Catch2WithMain` supplies the `main` function, so test files contain only test cases. `catch_discover_tests` runs the test program once after building, asks it for its list of test cases and registers each one with CTest, so `ctest` shows them by name.

**File: `tests/test_config.cpp`**
```cpp
#include "config/Config.hpp"

#include <catch2/catch_test_macros.hpp>
#include <catch2/generators/catch_generators.hpp>

#include <string>

TEST_CASE("a complete config is parsed", "[config]") {
    const auto result = cfg::parseConfig(R"({"name": "notes", "port": 9000, "debug": true})");
    REQUIRE(result.has_value());
    CHECK(result->name == "notes");
    CHECK(result->port == 9000);
    CHECK(result->debug);
}

TEST_CASE("optional fields keep their defaults", "[config]") {
    const auto result = cfg::parseConfig(R"({"name": "demo"})");
    REQUIRE(result.has_value());
    CHECK(result->port == 8080);
    CHECK_FALSE(result->debug);
}

TEST_CASE("bad input is rejected with the right kind", "[config]") {
    SECTION("text that is not JSON") {
        const auto result = cfg::parseConfig("not json");
        REQUIRE_FALSE(result.has_value());
        CHECK(result.error().kind == cfg::ErrorKind::Syntax);
    }
    SECTION("JSON that is not an object") {
        const auto result = cfg::parseConfig("[1, 2, 3]");
        REQUIRE_FALSE(result.has_value());
        CHECK(result.error().kind == cfg::ErrorKind::Syntax);
    }
    SECTION("the name is missing") {
        const auto result = cfg::parseConfig(R"({"port": 80})");
        REQUIRE_FALSE(result.has_value());
        CHECK(result.error().kind == cfg::ErrorKind::MissingField);
        CHECK(result.error().detail == "name");
    }
    SECTION("the port is text") {
        const auto result = cfg::parseConfig(R"({"name": "x", "port": "80"})");
        REQUIRE_FALSE(result.has_value());
        CHECK(result.error().kind == cfg::ErrorKind::WrongType);
    }
}

TEST_CASE("ports outside 1 to 65535 are rejected", "[config]") {
    const auto port = GENERATE(0, -1, 65536, 100000);
    const auto text = R"({"name": "x", "port": )" + std::to_string(port) + "}";
    const auto result = cfg::parseConfig(text);
    REQUIRE_FALSE(result.has_value());
    CHECK(result.error().kind == cfg::ErrorKind::OutOfRange);
}

TEST_CASE("ports at the edges are accepted", "[config]") {
    const auto port = GENERATE(1, 65535);
    const auto text = R"({"name": "x", "port": )" + std::to_string(port) + "}";
    const auto result = cfg::parseConfig(text);
    REQUIRE(result.has_value());
    CHECK(result->port == port);
}
```

### Step 5. Add the sanitizer demo
Create the folder `demo` (**Windows PowerShell:** `New-Item -ItemType Directory -Force -Path demo | Out-Null`; **macOS/Linux:** `mkdir -p demo`) and the file in it. It is deliberately buggy; never copy these patterns.

**File: `demo/sanitizer_demo.cpp`**
```cpp
// A program with deliberate bugs. It exists only to show what the sanitizers report.
#include <climits>
#include <cstddef>
#include <iostream>
#include <string_view>
#include <vector>

int main(int argc, char** argv) {
    const std::string_view mode = argc > 1 ? argv[1] : "";
    if (mode == "overflow") {
        std::vector<int> values(3);
        values[static_cast<std::size_t>(argc) + 2] = 1;
        std::cout << "wrote past the end of a vector\n";
    } else if (mode == "ub") {
        int big = INT_MAX;
        big += argc;
        std::cout << big << '\n';
    } else if (mode == "leak") {
        int* lost = new int{42};
        std::cout << "allocated " << *lost << " and never freed it\n";
    } else {
        std::cout << "usage: sanitizer_demo overflow|ub|leak\n";
        return 2;
    }
}
```
The three branches: writing at index `argc + 2` (4 when you pass one argument) of a vector with 3 elements; adding to `INT_MAX` (signed overflow is undefined behaviour in C++); and a `new` without `delete`. Each is silent in a normal build.

**Predict before you run:** the tests have five test cases (some use several sections or values). How many entries will `ctest` list, one per test case or one per section and value? What do you expect for each demo mode in a normal build, and in a sanitizer build?

## Run it

### Part A. The tests (every operating system)
In the project folder. **Windows PowerShell**:

**File: terminal (not a saved file)**
```text
cmake --preset windows
cmake --build --preset windows-debug
ctest --preset windows
```
On **Linux** replace `windows` with `linux` (`cmake --preset linux`, `cmake --build --preset linux-debug`, `ctest --preset linux`); on **macOS** use `macos`. The configure installs Catch2 first (the output lists `catch2`), the build ends without a line containing `error`. Typical (not exact) tail of the `ctest` output:

**File: terminal output (typical, not exact)**
```text
100% tests passed, 0 tests failed out of 5
```
The line is derived from the code: `catch_discover_tests` registers one CTest entry per `TEST_CASE`, and `SECTION`s and `GENERATE` values run inside their test case. Per-test lines (`Test #1: ...`) and the timing line also appear. The program from lesson 07 still works; running it (Windows PowerShell `.\build\windows\out\config_reader.exe`, Linux `./build/linux/out/config_reader`, macOS `./build/macos/out/config_reader`) prints the same five lines as before:

**File: terminal output (program output only, not a saved file)**
```text
ok: notes port=9000 debug
ok: demo port=8080
error: missing field: name
error: out of range: port must be 1 to 65535
error: syntax: the text is not a JSON object
```

To run one test case with details, call the test program directly: Windows PowerShell `.\build\windows\out\config_tests.exe "bad input is rejected with the right kind"`, Linux/macOS `./build/linux/out/config_tests "bad input is rejected with the right kind"` (macOS: `build/macos/out`); `--list-tests` instead of the name lists all test cases.

### Part B. The sanitizers (Linux, macOS, or WSL on Windows)
**Linux**:

**File: terminal (not a saved file)**
```text
cmake --preset linux-asan
cmake --build --preset linux-asan
ctest --preset linux-asan
./build/linux-asan/out/sanitizer_demo overflow
./build/linux-asan/out/sanitizer_demo ub
./build/linux-asan/out/sanitizer_demo leak
```
On **macOS** use `macos-asan` and `./build/macos-asan/out/...`. Everything runs in the sanitizer build; the tests should still pass (the code is correct). Each demo mode prints a sanitizer report. The reports are long and contain addresses and process numbers that change on every run; the typical **first lines** are:

**File: terminal output (typical, not exact)**
```text
==12345==ERROR: AddressSanitizer: heap-buffer-overflow on address 0x... at pc 0x... bp 0x... sp 0x...
WRITE of size 4 at 0x... thread T0
```
for `overflow` (the next lines are a stack trace, with `main` and the source file and line of the bad write);

**File: terminal output (typical, not exact)**
```text
demo/sanitizer_demo.cpp:LINE:COLUMN: runtime error: signed integer overflow: 2147483647 + 2 cannot be represented in type 'int'
```
for `ub` (UndefinedBehaviorSanitizer prints this line and the program continues, so the demo then prints the wrapped-around number, typically `-2147483647`; `LINE` and `COLUMN` are numbers that match your file);

**File: terminal output (typical, not exact)**
```text
==12345==ERROR: LeakSanitizer: detected memory leaks
```
for `leak` (printed when the program ends; LeakSanitizer is part of AddressSanitizer on Linux and on Intel Macs, but not on Apple silicon, where this mode prints no report).

**Windows with WSL.** Finish Part A on Windows first. Then, once, set up Ubuntu and run the Linux commands above inside it:

1. Install WSL as in the table (administrator PowerShell, `wsl --install -d Ubuntu`) and check it with `wsl --list --verbose` (a row `Ubuntu`, `VERSION` `2`). Open **Ubuntu** from the Start menu; the prompt looks like `you@computer:~$`.
2. Install the tools in Ubuntu:

   **File: terminal (Ubuntu, not a saved file)**
   ```bash
   sudo apt update
   sudo apt install build-essential cmake ninja-build git curl zip unzip tar pkg-config
   cmake --version
   ```
   What you see: package lists and no line starting with `E:`; then `cmake version 3.28.3` or higher (Ubuntu 24.04). If the number is lower, install a newer CMake from https://cmake.org/download/ (Linux x86_64 `.sh` installer) and check again.
3. Install vcpkg in Ubuntu: run item 3 (Linux) and item 4 of [lesson 07, Step 1](07-vcpkg-and-cmake-presets.md#step-1-check-your-tools-then-install-vcpkg-once), then run `source ~/.bashrc` so the current Ubuntu window knows `VCPKG_ROOT`. WSL does not use the Windows copy of vcpkg.
4. Copy your project into the Linux home folder (building on `/mnt/c` is much slower). Run in Ubuntu:

   **File: terminal (Ubuntu, not a saved file)**
   ```bash
   WINHOME="$(wslpath "$(powershell.exe -NoProfile -Command 'Write-Output $HOME' | tr -d '\r')")"
   mkdir -p ~/lesson08
   cp -r "$WINHOME/code101/cpp201/lesson07/." ~/lesson08/
   rm -rf ~/lesson08/build ~/lesson08/vcpkg_installed
   cd ~/lesson08
   ls
   ```
   What you see: `CMakeLists.txt  CMakePresets.json  demo  src  tests  vcpkg.json`. (If you worked in a copy named `lesson08` in Step 1, replace `lesson07` by `lesson08` in the `cp` line.) `rm` removes the Windows build output, which does not work on Linux.
5. Run the **Linux** commands of this part in `~/lesson08`.

## How it works
1. **Anatomy of a test.** A `TEST_CASE("name", "[tag]")` is a function that Catch2 registers automatically. `REQUIRE(x)` checks `x` and **stops** the test case if it is false (use it when the rest makes no sense without it, such as reading `result->name` after a failed parse); `CHECK(x)` records the failure and **continues**, so one run shows every broken expectation. `CHECK_FALSE` and `REQUIRE_FALSE` expect false. Catch2 prints both sides of a failed comparison (`result->port == 9000` shows the real port), which is why you write `CHECK(a == b)` directly and do not wrap it in extra parentheses.
2. **Sections.** Each `SECTION` runs in its own fresh pass through the test case: the code before the sections runs again for every section, so sections cannot disturb each other. The four bad inputs are four sections in one test case instead of four copies of the same set-up.
3. **Generators.** `GENERATE(0, -1, 65536, 100000)` makes the test case run once per value. Failure messages say which value broke it. Use them for "same rule, many inputs".
4. **Arrange, act, assert.** Every test sets up input, calls the code once, and checks the result. Name tests as sentences ("ports at the edges are accepted"); a failing name should tell you what broke.
5. **Test the edges.** The valuable cases are the boundaries: `0` and `1`, `65535` and `65536`, empty, wrong type, missing. A test of only the happy path proves little.
6. **What a sanitizer does.** AddressSanitizer replaces `malloc`/`new` with a version that puts "poisoned" zones around every allocation and checks every memory access against a shadow map; touching a poisoned byte stops the program with a report. UndefinedBehaviorSanitizer inserts checks for things like signed overflow, bad shifts, null dereferences and misaligned access. LeakSanitizer reports allocations still reachable at exit. The costs are roughly "two or more times slower and more memory", so sanitizer builds are for development and continuous integration, never for shipping.
7. **Not the same as a test.** A sanitizer can only report bugs on code paths that actually run. Run your tests under the sanitizers (that is what `ctest --preset linux-asan` does): tests supply the coverage, sanitizers supply the detection. ThreadSanitizer (`-fsanitize=thread`) finds data races but cannot be combined with AddressSanitizer in one build; it comes with concurrency at level 301.

**Why this, not that**

| Choice | Pick it when | Trade-off |
|---|---|---|
| Catch2 v3 (this lesson) | You want a readable test macro style, sections, generators and one `ctest` entry per test case | A separate library to build; compile times grow with many assertions |
| GoogleTest (`TEST`, `TEST_F`, gMock) | You need fixtures with many tests sharing set-up, or mocking | More boilerplate; very common in large companies |
| doctest | You want the fastest compile times and a tiny framework | Fewer features |
| `assert` or `main` that prints "ok" | A throw-away check | No names, no reports, no `ctest` integration; asserts disappear in release builds |
| Sanitizers in the normal build | Never | Slow and large; keep them in a separate preset |
| Valgrind (Linux) | You cannot recompile with sanitizers | Slower; finds fewer kinds of bugs |

```mermaid
flowchart LR
    SRC["src/config (config_core)"] --> APP["config_reader"]
    SRC --> T["config_tests (Catch2)"]
    T --> CT["ctest: one entry per TEST_CASE"]
    SRC -. "linux-asan preset adds -fsanitize" .-> SAN["same code + checks"]
    SAN --> CT2["ctest --preset linux-asan"]
    SAN --> D["sanitizer_demo: reports the bugs"]
```

## Try it

**Rung 1, guided (test first).** The exercise is an overlay. Make your working copy `try08` of the finished project (without the build output). Use the project folder you worked in (`lesson07`, or `lesson08` if you copied it in Step 1). **Windows PowerShell:**

**File: terminal (not a saved file)**
```powershell
Set-Location "$HOME/code101/cpp201"
Copy-Item -Recurse lesson07 try08
Remove-Item -Recurse -Force try08/build, try08/vcpkg_installed -ErrorAction SilentlyContinue
Set-Location try08
```
**macOS/Linux:**

**File: terminal (not a saved file)**
```bash
cd "$HOME/code101/cpp201"
cp -r lesson07 try08
rm -rf try08/build try08/vcpkg_installed
cd try08
```
Add the file below as `try08/tests/test_name_rules.cpp`, configure again (the glob finds the new file), build, and run the tests. **Two of the three new tests fail**: that is the starting point ("red"). Then change `src/config/Config.cpp` so that a name must be 1 to 64 bytes long, reporting `OutOfRange`, until everything passes ("green").

**File: `try08/tests/test_name_rules.cpp (starter)`**
```cpp
#include "config/Config.hpp"

#include <catch2/catch_test_macros.hpp>

#include <string>

TEST_CASE("an empty name is rejected", "[name]") {
    const auto result = cfg::parseConfig(R"({"name": ""})");
    REQUIRE_FALSE(result.has_value());
    CHECK(result.error().kind == cfg::ErrorKind::OutOfRange);
}

TEST_CASE("a name longer than 64 bytes is rejected", "[name]") {
    const auto text = R"({"name": ")" + std::string(65, 'a') + R"("})";
    const auto result = cfg::parseConfig(text);
    REQUIRE_FALSE(result.has_value());
    CHECK(result.error().kind == cfg::ErrorKind::OutOfRange);
}

TEST_CASE("a name of exactly 64 bytes is accepted", "[name]") {
    const auto text = R"({"name": ")" + std::string(64, 'a') + R"("})";
    const auto result = cfg::parseConfig(text);
    REQUIRE(result.has_value());
}
```
Expected `ctest` result before your change (typical): a summary such as `75% tests passed, 2 tests failed out of 8`, with the output of the two failing tests (`REQUIRE_FALSE( result.has_value() )` with `result.has_value()` expanded to `true`). After your change: `100% tests passed, 0 tests failed out of 8`.

**Rung 2, change.** Add a test case that the name may contain a non-ASCII letter. In a raw string literal write the JSON escape `\u00e9` (`R"({"name": "caf\u00e9 notes"})"`); the JSON parser turns it into the two UTF-8 bytes of the letter é, so this name has 10 characters but 11 bytes. Decide whether the 64-byte rule should count bytes or characters, and write that decision in a comment in `Config.cpp`.

**Rung 3, stretch (optional).** Run the whole test program under the sanitizers (Part B) after adding a deliberate bug of your own to `Config.cpp` (for example reading `text[text.size()]`). See which report appears first, then remove the bug.

<details><summary>Solution (Rung 1)</summary>

The test file is exactly the starter above. The change is in `src/config/Config.cpp`, directly after the name is read:

**File: `try08/src/config/Config.cpp (solution, the name rule)`**
```cpp
    config.name = name->get<std::string>();
    if (config.name.empty() || config.name.size() > 64) {
        return fail(ErrorKind::OutOfRange, "name must be 1 to 64 bytes");
    }
```
The rest of `Config.cpp` stays as in lesson 07. The finished overlay is in `exercise/solution` (the same test file and the complete `Config.cpp`).

</details>

## Check yourself
1. What is the difference between `REQUIRE` and `CHECK`?
   <details><summary>Answer</summary><code>REQUIRE</code> stops the test case at the first failure; <code>CHECK</code> records it and continues.</details>
2. Why does the `linux-asan` preset get its own build folder?
   <details><summary>Answer</summary>Its binary directory uses the preset name, so sanitizer objects never mix with normal ones (they need different compile and link flags).</details>
3. Predict: in the `ub` demo, what does the program print besides the sanitizer line?
   <details><summary>Answer</summary>The wrapped-around number (a large negative value), because UndefinedBehaviorSanitizer reports and continues by default.</details>
4. A test passes but the sanitizer build reports a leak in the same test. Which one is right?
   <details><summary>Answer</summary>Both: the test only checks values; the leak is a resource bug the test never looked at. Fix the leak.</details>

## Phase review (lessons 06 to 08)
1. When do you throw and when do you return `expected`? <details><summary>Answer</summary>Throw when a constructor or function cannot fulfil its job and the caller cannot continue; return an error for expected, ordinary failures.</details>
2. What does `builtin-baseline` pin? <details><summary>Answer</summary>The versions of all vcpkg packages, as one catalogue commit.</details>
3. Which two tools together find "a bug your tests never hit the code for"? <details><summary>Answer</summary>Better tests (coverage of that path) and sanitizers running on them; neither alone is enough.</details>

## Common mistakes
The messages are typical; exact wording depends on your tools.

| Symptom or error text | Cause | Fix |
|---|---|---|
| `Could not find a package configuration file provided by "Catch2"` | The `tests` feature was not installed (for example `default-features` removed) or the configure ran before Step 1 | Check `vcpkg.json`, run `cmake --preset <name>` again |
| `No tests were found!!!` from `ctest` | The tests were not built, or the wrong configuration | Build first (`cmake --build --preset ...`); `ctest --preset ...` uses the Debug configuration |
| A new `test_*.cpp` is not compiled | CMake did not re-run | Run the configure preset again (or rebuild; `CONFIGURE_DEPENDS` re-checks the glob) |
| `CMake Error: CONFIG_SANITIZE is for GCC and Clang` | You used a sanitizer preset with the Visual Studio compiler | Use WSL (Part B) |
| `undefined reference to __asan_...` or `__ubsan_...` | Sanitizer flag at compile time but not at link time (or the reverse) | Keep both `add_compile_options` and `add_link_options` |
| No leak report from the `leak` demo on macOS | LeakSanitizer is not available on Apple silicon | Expected; use Linux (or WSL) to see leak reports |
| `AddressSanitizer:DEADLYSIGNAL` or "Shadow memory range interleaves with an existing memory mapping" at program start (typical, on some new Linux kernels with older compilers) | The kernel's address randomisation is too wide for an older sanitizer runtime | Update GCC or Clang, or run `sudo sysctl vm.mmap_rnd_bits=28` |
| A `ctest -R` filter finds nothing | Test names contain spaces and the filter is a regular expression | Quote the filter, for example `-R "ports at the edges"` |

## Best practice
Test behaviour at its boundaries with small, named, independent tests, and run those same tests under the sanitizers in development and CI. Source: C++ Core Guidelines, P.6 "What cannot be checked at compile time should be checkable at run time" https://isocpp.github.io/CppCoreGuidelines/CppCoreGuidelines#p6-what-cannot-be-checked-at-compile-time-should-be-checkable-at-run-time and the Clang documentation for AddressSanitizer https://clang.llvm.org/docs/AddressSanitizer.html and UndefinedBehaviorSanitizer https://clang.llvm.org/docs/UndefinedBehaviorSanitizer.html

## Going further
- Catch2 tutorial and reference: https://github.com/catchorg/Catch2/tree/devel/docs
- CMake integration of Catch2 (`catch_discover_tests`): https://github.com/catchorg/Catch2/blob/devel/docs/cmake-integration.md
- MSVC AddressSanitizer: https://learn.microsoft.com/en-us/cpp/sanitizers/asan
- The capstone's tests (PKCE vectors from RFC 7636, request building, pager): [desktop-cpp chapter 05](../../../../capstones/desktop-cpp/tutorials/phase-5-ship/05-hardening-and-packaging.md).

## Summary
- You wrote Catch2 test cases with `REQUIRE`, `CHECK`, `SECTION` and `GENERATE` and ran them with `ctest` through presets.
- You wrote failing tests first and changed the code until they passed.
- You built the same code with AddressSanitizer and UndefinedBehaviorSanitizer and read the first lines of each report.
- You explained why tests and sanitizers complement each other.

## Next lesson
[09. SQLite from C++](../phase-3-desktop-and-data/09-sqlite-from-cpp.md): store data in an embedded database, safely, with RAII wrappers and prepared statements.

---
track: cpp
level: 301
phase: 2
phase_name: concurrency-and-performance
lesson: "06"
title: "Measure first: benchmarks, allocation and caches"
time: 105 min (two sittings, break after Step 8)
prerequisites: [cpp-201-07, cpp-201-08, cpp-301-05]
versions: { cmake: "3.28 or newer", cxx: "C++20", vcpkg-baseline: "9eec002df1cd109f8f104cd966a763daf9751489", catch2: "3.16.0 at that baseline" }
verified: 2026-12-06 on Windows 11, MSVC 19.52, CMake 4.3.1 (run by the maintainer)
source: source/cpp/301-super-hero-to-legendary/phase-2-concurrency-and-performance/06-measure-first-performance/
assets: []
---

# 06. Measure first: benchmarks, allocation and caches


## What you will be able to do
By the end of this lesson you will be able to:
- state a performance question as a hypothesis, and measure it with a release build, repeated samples and a result that cannot be optimised away;
- write Catch2 benchmarks for three data-structure and layout questions, and read their output without quoting a single number you did not measure;
- count allocations with a `std::pmr::memory_resource` and cut them with a monotonic arena;
- list the profiling tool for each operating system and say when a micro-benchmark misleads.

## Recap
1. From C++ 201 lesson 08: what is a `CTest` entry and how does `catch_discover_tests` create one?
   <details><summary>Answer</summary>One entry per Catch2 <code>TEST_CASE</code>; CMake asks the test program for its test names and registers each as a CTest test.</details>
2. From lesson 05: why can two threads writing two different variables still be slow?
   <details><summary>Answer</summary>False sharing: the variables share a cache line, which then moves between cores.</details>
3. From C++ 201 lesson 07: which file fixes the versions of every vcpkg package, and which field in it?
   <details><summary>Answer</summary><code>vcpkg.json</code>, field <code>builtin-baseline</code> (a commit of the vcpkg catalogue).</details>

## Why it matters
A pit crew does not guess which bolt is slowest; they time the stop. In software the mistake is the opposite: people tune what they believe is slow and never look. Modern processors make guessing worse: the same code can be ten times slower because of how its data sits in memory, and an optimiser can delete a "benchmark" whose result nobody uses. The discipline of this lesson is: ask a question, predict the answer, measure under controlled conditions, change one thing, and keep the evidence. This lesson never prints a speed because speeds are facts about *your* machine.

## What you will build
A small project `perf_lab` (vcpkg, CMake presets, Catch2) with three headers (`CountingResource`, `FlatMap`, matrix sums), a test program with three test cases, and a benchmark program `perf_bench` that asks three questions: how do `std::map`, `std::unordered_map` and a sorted-vector map compare for lookups, how much does the order of memory accesses matter for a matrix sum, and what does an arena allocator change for building strings. The tests print `100% tests passed, 0 tests failed out of 3`; the benchmarks print tables whose numbers are yours.

## Before you start
- **Folder:** `$HOME/code101/cpp301/lesson06` (Step 1 creates it, with the subfolders `src`, `tests` and `bench`).
- **Lessons first (recommended):** C++ 201 lessons 07 and 08 (vcpkg, presets, Catch2) and lesson 05. This lesson reuses their setup unchanged.
- **Time:** 105 minutes plus the first vcpkg configure (Catch2 only; a few minutes). Two sittings; break after Step 8.
- **Tools.** The compiler and CMake are the ones of [lesson 01](../phase-1-advanced-language/01-compile-time-programming.md#before-you-start). Git, vcpkg and (Linux, macOS) Ninja are installed once in [C++ 201 lesson 07, Step 1](../../201-hero-to-super-hero/phase-2-tools-and-quality/07-vcpkg-and-cmake-presets.md) (full install per operating system). **New in this lesson: Catch2's benchmark macros** (from the same Catch2 package as C++ 201 lesson 08; nothing more to install). Check everything:

| Tool | Version this lesson uses | Why | Install if missing | Check (any folder) | Expected result |
|---|---|---|---|---|---|
| C++20 compiler | Course machine: MSVC 19.52. Minimum: Visual Studio 2022, GCC 11, Clang 14 | Builds tests and benchmarks | See lesson 01 | Windows: **Developer PowerShell for VS**, then `cl`; Linux: `g++ --version`; macOS: `clang++ --version` | Windows: `Microsoft (R) C/C++ Optimizing Compiler Version 19.xx` (typical); Linux: GCC major version 11 or higher |
| CMake (with `ctest`, `cpack`) | Course machine: 4.3.1. Minimum: 3.28 (presets version 6) | Configures, builds, runs the tests | See lesson 01 | `cmake --version` and `ctest --version` | Both print a version `3.28.x` or higher |
| Git | any recent release | vcpkg is a Git clone | Windows: `winget install --id Git.Git -e`; macOS: `brew install git`; Linux: `sudo apt install git` | `git --version` | `git version 2.x.y` |
| vcpkg | a full clone that contains the baseline commit `9eec002df1cd109f8f104cd966a763daf9751489` (release 2026.10.16), with the environment variable `VCPKG_ROOT` pointing at it | Downloads and builds Catch2 | C++ 201 lesson 07, Step 1 (`git clone https://github.com/microsoft/vcpkg.git "$HOME/vcpkg"`, then the bootstrap script, then set `VCPKG_ROOT`) | Windows PowerShell: `echo $env:VCPKG_ROOT`, `& "$env:VCPKG_ROOT\vcpkg.exe" version` and `git -C "$env:VCPKG_ROOT" cat-file -t 9eec002df1cd109f8f104cd966a763daf9751489`; macOS/Linux: `echo "$VCPKG_ROOT"`, `"$VCPKG_ROOT/vcpkg" version` and the same `git -C` command | The folder of your clone, a line starting `vcpkg package management program version`, and the word `commit` |
| Ninja (Linux and macOS only) | any recent release | The generator behind the `linux` and `macos` presets (`Ninja Multi-Config`) | macOS: `brew install ninja`; Linux: `sudo apt install ninja-build` | `ninja --version` | A version such as `1.11.1` |
| Catch2 (through vcpkg) | 3.16.0 at that baseline | Test framework and the `BENCHMARK` macro | Nothing to install: `"catch2"` in `vcpkg.json` (Step 2) makes vcpkg build it during the first configure | The configure output lists `catch2:<triplet>@3.16.0` (typical) | The line appears once; later configures reuse it |

  Profilers (Visual Studio profiler, `wpr`, `perf`, Instruments) are optional and not used in the Steps; install and check commands: the table in [lesson 04](04-threads-and-synchronisation.md#measurements-to-take) and the table under "How it works" below (Valgrind). Linux and macOS commands are shown and marked "not run on this OS".
- **Source pack (optional):** every file is shown in full in this lesson. The finished code, the exercise starter and the solution are in the course repository https://github.com/Uee03/Code101 under `source/cpp/301-super-hero-to-legendary/phase-2-concurrency-and-performance/06-measure-first-performance/` (on that page choose **Code, Download ZIP**, or run `git clone https://github.com/Uee03/Code101.git`).

## Steps

### Step 1. Create the folders
**File: terminal (not a saved file), Windows PowerShell**
```powershell
New-Item -ItemType Directory -Force -Path "$HOME/code101/cpp301/lesson06/src", "$HOME/code101/cpp301/lesson06/tests", "$HOME/code101/cpp301/lesson06/bench" | Out-Null
Set-Location "$HOME/code101/cpp301/lesson06"
```

**File: terminal (not a saved file), macOS/Linux**
```bash
mkdir -p "$HOME/code101/cpp301/lesson06/src" "$HOME/code101/cpp301/lesson06/tests" "$HOME/code101/cpp301/lesson06/bench"
cd "$HOME/code101/cpp301/lesson06"
```
Open only the `lesson06` folder in VS Code (**File > Open Folder...**). What you see: no output; `Get-Location` (PowerShell) or `pwd` prints a path ending in `cpp301/lesson06`. If a command cannot find `CMakePresets.json`, you are in the wrong folder.

### Step 2. The vcpkg manifest
Create a file `vcpkg.json` directly in `lesson06` (not in a subfolder), paste the content below and save it.
**File: `vcpkg.json`**
```json
{
  "$schema": "https://raw.githubusercontent.com/microsoft/vcpkg-tool/main/docs/vcpkg.schema.json",
  "name": "perf-lab",
  "version": "0.1.0",
  "builtin-baseline": "9eec002df1cd109f8f104cd966a763daf9751489",
  "dependencies": [
    "catch2"
  ]
}
```
The same baseline as the capstone and C++ 201 lesson 07, so the version of Catch2 is whatever that catalogue commit says (3.16.0 when read). No lock file exists or is needed.

### Step 3. The presets
Create a file `CMakePresets.json` directly in `lesson06`, paste the content below and save it.**File: `CMakePresets.json`**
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
      "displayName": "Windows, Visual Studio generator, static libraries",
      "inherits": "base",
      "condition": { "type": "equals", "lhs": "${hostSystemName}", "rhs": "Windows" },
      "cacheVariables": { "VCPKG_TARGET_TRIPLET": "x64-windows-static-md" }
    },
    {
      "name": "linux",
      "displayName": "Linux, Ninja Multi-Config",
      "inherits": "base",
      "generator": "Ninja Multi-Config",
      "condition": { "type": "equals", "lhs": "${hostSystemName}", "rhs": "Linux" },
      "cacheVariables": { "VCPKG_TARGET_TRIPLET": "x64-linux" }
    },
    {
      "name": "macos",
      "displayName": "macOS on Apple silicon, Ninja Multi-Config",
      "inherits": "base",
      "generator": "Ninja Multi-Config",
      "condition": { "type": "equals", "lhs": "${hostSystemName}", "rhs": "Darwin" },
      "cacheVariables": { "VCPKG_TARGET_TRIPLET": "arm64-osx" }
    }
  ],
  "buildPresets": [
    { "name": "windows-debug", "configurePreset": "windows", "configuration": "Debug" },
    { "name": "windows-release", "configurePreset": "windows", "configuration": "Release" },
    { "name": "linux-debug", "configurePreset": "linux", "configuration": "Debug" },
    { "name": "linux-release", "configurePreset": "linux", "configuration": "Release" },
    { "name": "macos-debug", "configurePreset": "macos", "configuration": "Debug" },
    { "name": "macos-release", "configurePreset": "macos", "configuration": "Release" }
  ],
  "testPresets": [
    { "name": "windows-debug", "configurePreset": "windows", "configuration": "Debug", "output": { "outputOnFailure": true } },
    { "name": "windows-release", "configurePreset": "windows", "configuration": "Release", "output": { "outputOnFailure": true } },
    { "name": "linux-debug", "configurePreset": "linux", "configuration": "Debug", "output": { "outputOnFailure": true } },
    { "name": "linux-release", "configurePreset": "linux", "configuration": "Release", "output": { "outputOnFailure": true } },
    { "name": "macos-debug", "configurePreset": "macos", "configuration": "Debug", "output": { "outputOnFailure": true } },
    { "name": "macos-release", "configurePreset": "macos", "configuration": "Release", "output": { "outputOnFailure": true } }
  ]
}
```
This is the preset file of the desktop-cpp capstone without the packaging presets; each `-debug` and `-release` name selects the build configuration of the same configure preset. The explanation of every key is in C++ 201 lesson 07 (genuinely identical). The only new idea is the pair of configurations: **measure only a Release build**, run tests in both.

### Step 4. The build recipe
Create two files directly in `lesson06`: `CMakeLists.txt` and `.gitignore` (a file whose name starts with a dot; in VS Code **New File**, type the name, save), and paste the contents below.**File: `CMakeLists.txt`**
```cmake
cmake_minimum_required(VERSION 3.28)
project(perf_lab LANGUAGES CXX)

set(CMAKE_CXX_STANDARD 20)
set(CMAKE_CXX_STANDARD_REQUIRED ON)
set(CMAKE_CXX_EXTENSIONS OFF)
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")

find_package(Catch2 3 CONFIG REQUIRED)
include(Catch)
enable_testing()

# The three headers in src/ are the code under test; this target carries their include folder and the warning options.
add_library(perf_headers INTERFACE)
target_include_directories(perf_headers INTERFACE src)
target_compile_options(perf_headers INTERFACE
    "$<$<CXX_COMPILER_ID:MSVC>:/W4;/permissive-;/utf-8>"
    "$<$<NOT:$<CXX_COMPILER_ID:MSVC>>:-Wall;-Wextra;-Wpedantic>")

# Every tests/test_*.cpp file is picked up; add a file and run cmake again.
file(GLOB TEST_SOURCES CONFIGURE_DEPENDS ${CMAKE_CURRENT_SOURCE_DIR}/tests/test_*.cpp)

add_executable(perf_tests ${TEST_SOURCES})
target_link_libraries(perf_tests PRIVATE perf_headers Catch2::Catch2WithMain)
catch_discover_tests(perf_tests)

# The benchmark program is not registered with CTest: benchmarks are slow and their output is not pass or fail.
add_executable(perf_bench bench/bench.cpp)
target_link_libraries(perf_bench PRIVATE perf_headers Catch2::Catch2WithMain)
```
Line by line, the new parts: `include(Catch)` loads the module that provides `catch_discover_tests`; `file(GLOB ... CONFIGURE_DEPENDS ...)` collects `tests/test_*.cpp` (and re-checks at build time, so a new test file is noticed); the two generator expressions are quoted so that CMake does not split them at the semicolons (the capstone uses the same form). The benchmark program is a second executable with no CTest registration, on purpose.

**File: `.gitignore`**
```text
build/
vcpkg_installed/
CMakeUserPresets.json
.vs/
.idea/
.cache/
```
Build output, the vcpkg install folder, personal presets and editor folders never go into version control.

### Step 5. The memory resource that counts
Create the file `src/counting_resource.hpp` (inside the `src` folder of Step 1), paste the content below and save it.**File: `src/counting_resource.hpp`**
```cpp
#pragma once

#include <cstddef>
#include <memory_resource>

// A memory resource that counts the requests that reach it and passes them on to an upstream resource.
class CountingResource final : public std::pmr::memory_resource {
public:
    explicit CountingResource(std::pmr::memory_resource* upstream = std::pmr::get_default_resource()) noexcept
        : upstream_{upstream} {}

    std::size_t allocation_count() const noexcept { return allocations_; }
    std::size_t byte_count() const noexcept { return bytes_; }

private:
    void* do_allocate(std::size_t size, std::size_t alignment) override {
        ++allocations_;
        bytes_ += size;
        return upstream_->allocate(size, alignment);
    }

    void do_deallocate(void* pointer, std::size_t size, std::size_t alignment) override {
        upstream_->deallocate(pointer, size, alignment);
    }

    bool do_is_equal(const std::pmr::memory_resource& other) const noexcept override { return this == &other; }

    std::pmr::memory_resource* upstream_;
    std::size_t allocations_ = 0;
    std::size_t bytes_ = 0;
};
```
A `std::pmr::memory_resource` is an abstract class with three virtual functions: allocate, deallocate and "are you the same resource as that one". This one forwards everything to an upstream resource (by default the program's default resource, normally `new` and `delete`) and counts. It is not thread-safe: its counters are plain integers.

### Step 6. The sorted-vector map and the matrix sums
Create the two files `src/flat_map.hpp` and `src/traversal.hpp` and paste the contents below.**File: `src/flat_map.hpp`**
```cpp
#pragma once

#include <algorithm>
#include <cstddef>
#include <utility>
#include <vector>

// A read-mostly map kept as one sorted vector. Build it once; keys must be unique.
template <class Key, class Value>
class FlatMap {
public:
    using Entry = std::pair<Key, Value>;

    explicit FlatMap(std::vector<Entry> entries) : entries_{std::move(entries)} {
        std::sort(entries_.begin(), entries_.end(),
                  [](const Entry& left, const Entry& right) { return left.first < right.first; });
    }

    const Value* find(const Key& key) const {
        const auto position = std::lower_bound(
            entries_.begin(), entries_.end(), key,
            [](const Entry& entry, const Key& wanted) { return entry.first < wanted; });
        return position != entries_.end() && position->first == key ? &position->second : nullptr;
    }

    std::size_t size() const noexcept { return entries_.size(); }

private:
    std::vector<Entry> entries_;
};
```

**File: `src/traversal.hpp`**
```cpp
#pragma once

#include <cstddef>
#include <vector>

// Sum of an n x n matrix that is stored row after row in one vector.
inline long long sum_by_rows(const std::vector<int>& matrix, std::size_t n) {
    long long total = 0;
    for (std::size_t row = 0; row < n; ++row) {
        for (std::size_t column = 0; column < n; ++column) {
            total += matrix[row * n + column];
        }
    }
    return total;
}

// The same sum, visiting the matrix column after column.
inline long long sum_by_columns(const std::vector<int>& matrix, std::size_t n) {
    long long total = 0;
    for (std::size_t column = 0; column < n; ++column) {
        for (std::size_t row = 0; row < n; ++row) {
            total += matrix[row * n + column];
        }
    }
    return total;
}
```
`FlatMap` keeps its entries in one contiguous block and finds a key with a binary search (`std::lower_bound`); `find` returns a pointer to the value or `nullptr`. The matrix functions compute the same number by visiting the same elements in a different order.

### Step 7. The tests
Create the file `tests/test_perf.cpp` and paste the content below.

**Predict before you run:** the last test builds a `pmr::vector` of three long strings once on a counting resource and once inside a 4096-byte monotonic arena whose upstream is another counting resource. What should the arena's upstream count be, and why does the other test say "at least 4" and not "exactly 4"?

**File: `tests/test_perf.cpp`**
```cpp
#include <catch2/catch_test_macros.hpp>

#include <array>
#include <cstddef>
#include <memory_resource>
#include <string>
#include <utility>
#include <vector>

#include "counting_resource.hpp"
#include "flat_map.hpp"
#include "traversal.hpp"

TEST_CASE("FlatMap finds present keys and misses absent ones") {
    std::vector<FlatMap<int, std::string>::Entry> entries{{30, "thirty"}, {10, "ten"}, {20, "twenty"}};
    const FlatMap<int, std::string> map{std::move(entries)};

    REQUIRE(map.size() == 3u);
    const std::string* ten = map.find(10);
    REQUIRE(ten != nullptr);
    CHECK(*ten == "ten");
    CHECK(map.find(30) != nullptr);
    CHECK(map.find(15) == nullptr);
    CHECK(map.find(99) == nullptr);
}

TEST_CASE("row-wise and column-wise sums agree") {
    constexpr std::size_t n = 64;
    std::vector<int> matrix(n * n);
    for (std::size_t i = 0; i < matrix.size(); ++i) {
        matrix[i] = static_cast<int>(i % 7);
    }
    CHECK(sum_by_rows(matrix, n) == 12285);
    CHECK(sum_by_columns(matrix, n) == 12285);
}

TEST_CASE("a monotonic arena keeps small allocations away from its upstream resource") {
    const char* const text = "a string that is long enough to need heap storage";

    CountingResource plain;
    {
        std::pmr::vector<std::pmr::string> names(&plain);
        names.reserve(3);
        for (int i = 0; i < 3; ++i) {
            names.emplace_back(text);
        }
    }
    // One block for the vector and one per long string; some standard libraries allocate more in debug builds.
    CHECK(plain.allocation_count() >= 4u);

    CountingResource upstream;
    {
        std::array<std::byte, 4096> buffer;
        std::pmr::monotonic_buffer_resource arena{buffer.data(), buffer.size(), &upstream};
        std::pmr::vector<std::pmr::string> names(&arena);
        names.reserve(3);
        for (int i = 0; i < 3; ++i) {
            names.emplace_back(text);
        }
    }
    CHECK(upstream.allocation_count() == 0u);
}
```
`12285` is derived by hand: the values `i % 7` for `i` from 0 to 4095 are 585 complete cycles of 0 to 6 (sum 21 each, 585 * 21 = 12285) followed by `4095 % 7 = 0`. The text has 49 characters, longer than the small-string buffer of every common standard library, so each string needs a heap block; `polymorphic_allocator` hands the vector's resource to the strings it constructs (*uses-allocator construction*).

### Step 8. The benchmarks
Create the file `bench/bench.cpp` and paste the content below. Catch2's `BENCHMARK` runs its body many times and reports statistics. A value that is `return`ed is kept alive so the optimiser cannot delete the work.

**File: `bench/bench.cpp`**
```cpp
#include <catch2/benchmark/catch_benchmark.hpp>
#include <catch2/catch_test_macros.hpp>

#include <algorithm>
#include <array>
#include <cstddef>
#include <map>
#include <memory_resource>
#include <random>
#include <string>
#include <unordered_map>
#include <utility>
#include <vector>

#include "flat_map.hpp"
#include "traversal.hpp"

TEST_CASE("lookup of 100000 keys in random order", "[bench]") {
    constexpr int count = 100000;
    std::map<int, int> tree;
    std::unordered_map<int, int> hash;
    std::vector<std::pair<int, int>> pairs;
    std::vector<int> probes;
    for (int i = 0; i < count; ++i) {
        const int key = i * 7 + 3;
        tree.emplace(key, i);
        hash.emplace(key, i);
        pairs.emplace_back(key, i);
        probes.push_back(key);
    }
    const FlatMap<int, int> flat{std::move(pairs)};
    std::mt19937 generator{42};
    std::shuffle(probes.begin(), probes.end(), generator);
    REQUIRE(flat.size() == static_cast<std::size_t>(count));

    BENCHMARK("std::map") {
        long long hits = 0;
        for (const int key : probes) {
            hits += static_cast<long long>(tree.count(key));
        }
        return hits;
    };
    BENCHMARK("std::unordered_map") {
        long long hits = 0;
        for (const int key : probes) {
            hits += static_cast<long long>(hash.count(key));
        }
        return hits;
    };
    BENCHMARK("FlatMap (sorted vector)") {
        long long hits = 0;
        for (const int key : probes) {
            if (flat.find(key) != nullptr) {
                ++hits;
            }
        }
        return hits;
    };
}

TEST_CASE("sum of a 1024 x 1024 matrix", "[bench]") {
    constexpr std::size_t n = 1024;
    const std::vector<int> matrix(n * n, 1);
    REQUIRE(sum_by_rows(matrix, n) == sum_by_columns(matrix, n));

    BENCHMARK("by rows (neighbouring memory)") {
        return sum_by_rows(matrix, n);
    };
    BENCHMARK("by columns (4096 bytes between reads)") {
        return sum_by_columns(matrix, n);
    };
}

TEST_CASE("building 100 strings", "[bench]") {
    const char* const text = "a string that is long enough to need heap storage";

    BENCHMARK("std::vector of std::string") {
        std::vector<std::string> names;
        names.reserve(100);
        for (int i = 0; i < 100; ++i) {
            names.emplace_back(text);
        }
        return names.size();
    };
    BENCHMARK("pmr vector with a monotonic arena") {
        std::array<std::byte, 16384> buffer;
        std::pmr::monotonic_buffer_resource arena{buffer.data(), buffer.size(), std::pmr::null_memory_resource()};
        std::pmr::vector<std::pmr::string> names(&arena);
        names.reserve(100);
        for (int i = 0; i < 100; ++i) {
            names.emplace_back(text);
        }
        return names.size();
    };
}
```
Design decisions, each a lesson in itself: the probe keys are **shuffled** (sequential probes would flatter every structure through the cache and the branch predictor); the inputs are built *outside* the `BENCHMARK` bodies; the arena's upstream is `null_memory_resource()`, which throws `std::bad_alloc` if the 16 KB buffer ever overflows, so a silent fall-back to the heap cannot spoil the comparison; a deterministic seed (`42`) makes runs comparable.

Break here if you like.

## Run it
Run these commands in the `lesson06` folder (Step 1), in a terminal opened **after** `VCPKG_ROOT` was set. The first command lets vcpkg download and build Catch2: it can take a few minutes and needs an internet connection.

**File: terminal (not a saved file), Windows PowerShell, in `$HOME/code101/cpp301/lesson06`**
```powershell
cmake --preset windows
cmake --build --preset windows-debug
ctest --preset windows-debug
```
**Linux/macOS** (not run on this OS): the same with `linux` or `macos` instead of `windows`.

What you see (typical, not exact): during `cmake --preset windows` vcpkg lines such as `Running vcpkg install` and `catch2:x64-windows-static-md@3.16.0`, then `-- Configuring done` and `-- Generating done`; the build ends without a line containing `error`; `ctest` lists three tests and ends with the line below. Expected tail of the `ctest` output, derived from the code (the line format is typical, not captured):
```text
100% tests passed, 0 tests failed out of 3
```
`catch_discover_tests` registers one CTest entry per `TEST_CASE` of `perf_tests`; the benchmark cases are in the other executable and do not appear. Now build and test the **Release** configuration, and only then run the benchmarks:

**File: terminal (not a saved file), Windows PowerShell, in `$HOME/code101/cpp301/lesson06`**
```powershell
cmake --build --preset windows-release
ctest --preset windows-release
.\build\windows\out\perf_bench.exe --benchmark-samples 20
```
**Linux/macOS** (not run on this OS): `cmake --build --preset linux-release` (or `macos-release`), `ctest --preset linux-release`, then `./build/linux/out/perf_bench --benchmark-samples 20` (`build/macos/out/perf_bench` on macOS). Both configurations write to the same `build/<preset>/out` folder (the `$<1:out>` trick), so the last build wins: **always build Release last before running the benchmarks.** `--benchmark-samples 20` asks for 20 samples per benchmark (the default is 100; options are in the Catch2 command-line reference). The run takes from a few seconds to a few minutes, depending on your machine; wait for the prompt to return. Expected output shape (the numbers are yours; this lesson shows none):

```text
benchmark name                       samples       iterations    est run time
                                     mean          low mean      high mean
                                     std dev       low std dev   high std dev
-------------------------------------------------------------------------------
std::map                                  20          <number>    <number> ms
                                     <number> us   <number> us   <number> us
                                     <number> us   <number> us   <number> us
```
The same block follows for each benchmark, in the order of the source. (The shape comes from the Catch2 documentation; spacing and units depend on the version and the speed.)

Compare each pair of lines only with the same build, the same machine and the same input. The **mean** is the average time of one run of the body; the **std dev** says how stable it is. If the confidence intervals of two benchmarks overlap, you have not measured a difference.

## How it works
**The measurement protocol** used here, in order:
1. **Question and hypothesis, written down first.** "Is a sorted vector faster than `std::map` for 100000 random lookups?" Hypothesis: contiguous memory means fewer cache misses, so yes. A hypothesis can be wrong; that is the point.
2. **Release build.** CMake's `Release` configuration turns the optimiser on (`/O2` for MSVC, `-O3` for GCC and Clang). Debug numbers describe the debugger, not the program. In Debug on MSVC, standard containers also check iterators, which changes costs.
3. **Representative inputs.** Size, order and values like the real workload; shuffled probes here; never a loop that the optimiser can fold into a constant.
4. **Prevent dead-code elimination.** Return the result from the benchmark body so it is used.
5. **Repeat.** One run proves nothing: processor frequency, other programs and caches vary. Take many samples and read mean and deviation, or better the median and the spread.
6. **Change one thing at a time.** Data layout *or* algorithm *or* allocator, not all three.
7. **Record the environment**: CPU model, compiler and version, flags, operating system, power mode. Without it a number cannot be compared next month.
8. **Check correctness first.** The tests and the `REQUIRE` lines come before the timing: a faster wrong answer is no gain.

**The memory hierarchy in three lines.** A processor reads memory in 64-byte (sometimes 128-byte) *cache lines*. A read that finds its line in the cache is fast; one that must go to main memory is slow, by an amount that depends on the machine. Code that uses neighbouring addresses one after another (`sum_by_rows`) lets the hardware prefetch lines; code that jumps 4096 bytes between reads (`sum_by_columns` on a 1024-column `int` matrix) touches a new line on every read. The optimiser may rewrite one loop order into the other (*loop interchange*); if both benchmarks come out equal, that is a finding: look at the generated code before you conclude anything.

**Hypotheses worth testing here (not results).** For lookups: sorted contiguous storage often beats a node-based tree, because every `std::map` step follows a pointer to a separate allocation; a hash table often wins lookups but costs memory and loses order; inserts and erases favour the tree. For strings: a monotonic arena hands out memory by moving a pointer and frees everything at once, so many small allocations should be cheaper; the heap path has to find and later release each block. Your numbers confirm or refute each of these.

**Allocation, counted.** `CountingResource` makes the cost visible without a profiler. With the default resource the vector's block and every long string's block reach it (at least four requests for three strings; *at least*, because a debug build of some standard libraries adds bookkeeping blocks that use the same allocator). With a monotonic arena over a 4096-byte stack buffer, all the requests are served from the buffer and the upstream sees none. `std::pmr` containers keep the allocator in the object (`polymorphic_allocator`), so the container type does not change when you change the memory strategy; the price is one pointer per container and a virtual call per allocation. Rules: the arena must outlive every container that uses it (declare it first, as the test does), and a monotonic arena never frees single blocks, so it suits "build, use, discard" lifetimes.

**Small strings and flat containers.** Standard libraries store short strings inside the `std::string` object (*small-string optimisation*); the length that fits differs by library (the test text of 49 characters exceeds every common one). Flat containers (`FlatMap` here; `std::flat_map` in C++23, available in recent libraries only: check cppreference) trade fast iteration and lookup for slow insertion. `reserve` avoids repeated reallocation of a vector.

```mermaid
flowchart TD
    Q["Question and hypothesis"] --> M["Release build, representative input"]
    M --> C["Correctness checks pass?"]
    C -->|"no"| F["fix first"]
    C -->|"yes"| B["benchmark, many samples"]
    B --> R["read mean and spread, record environment"]
    R --> D{"hypothesis confirmed?"}
    D -->|"yes"| K["keep the change and the evidence"]
    D -->|"no"| P["profile to find where the time really goes"]
```

**Profiling tools by operating system** (a profiler shows where a real run spends time; a benchmark compares two ideas). None is used in the Steps. Visual Studio Performance Profiler, `wpr` with WPA, `perf` and Instruments are installed and checked in the table of [lesson 04](04-threads-and-synchronisation.md#measurements-to-take); the two additional tools of this lesson are:

| Tool | Version | Install | Check | What for |
|---|---|---|---|---|
| Valgrind (Linux; not supported on Apple silicon macOS) | the version of your distribution's package; record it with the result | Ubuntu: `sudo apt install valgrind` | `valgrind --version` prints `valgrind-3.x.y` | `valgrind --tool=callgrind ./build/linux/out/perf_bench ...` (exact call counts, slow) and `valgrind --tool=massif ...` (heap use over time); build with `-g` |
| `sample` (macOS) | ships with macOS | nothing to install | `man sample` opens the manual page | `sample <process id> 10` samples a running program for 10 seconds |

Build every profiled program in Release **with symbols** (`/Zi` and the linker option `/DEBUG` for MSVC, `-g` for GCC and Clang), otherwise the report shows addresses instead of function names. Not run by the author on any system.

### Decision record (ADR-06): no optimisation without a benchmark and a hypothesis in the pull request
- **Context:** the team keeps proposing "faster" containers and allocators.
- **Decision:** a performance change is merged only with (a) the question it answers, (b) the benchmark source in the repository, (c) the measured result with the environment, and (d) a correctness test. Hot paths found by a profiler first, micro-benchmarks second.
- **Consequences:** slower to start, no folklore; benchmark code lives next to the tests; results are re-run when the compiler or the hardware changes.

### When not to optimise
- When no requirement is missed: the program is fast enough for its users.
- When the profile shows the time elsewhere (I/O, a network call, a database).
- When the micro-benchmark does not look like the real workload: the data set fits in cache in the benchmark but not in production, or the benchmark runs hot in a loop while production runs cold.
- When the faster design costs more clarity than it earns (an arena that nobody understands).

### Failure modes to review
- **Optimised away:** a result that is not used, a loop with a constant bound, an input the compiler can see.
- **Debug build or sanitizer build measured.**
- **Warm versus cold:** the first run pays for page faults and cache misses; production may always be cold.
- **Noisy neighbours:** other programs, thermal throttling, laptop power plans, virtual machines.
- **Wrong statistic:** one fast run, or the minimum, reported as "the speed".
- **Data size mismatch:** an array that fits the L2 cache in the benchmark and not in production.
- **Allocator pitfalls:** an arena that overflows silently into the heap, `pmr` containers whose arena has been destroyed, copying a `pmr::string` to a container with another resource (it keeps the allocator rules of the target).
- **Benchmark drift:** nobody re-runs it after a compiler upgrade.

### Measurements to take
- The three benchmark pairs of this lesson, at your real sizes: store the tables with the environment record.
- Instructions, cycles and cache misses with `perf stat` (Linux) for the matrix sums, to explain the timing difference with counters rather than with a story.
- Allocation count and peak memory of your real workload with a counting resource, a profiler (Visual Studio Memory Usage, `massif`, Instruments Allocations) or the capstone's logging.
- Tail latency (the slowest 1% of runs), not only the mean, for anything interactive.

## Try it
The exercise is an **overlay** like those of C++ 201 lessons 07 to 11: you copy the finished project, then put two files over it. It is also *test first*: the starter adds a failing test.

### Rung 1. Guided practice
Steps (Windows PowerShell shown; the macOS/Linux equivalents follow):
1. Copy the finished project without its build output into a new folder `try06`:

   **File: terminal (not a saved file), Windows PowerShell**
   ```powershell
   Set-Location "$HOME/code101/cpp301"
   New-Item -ItemType Directory -Force -Path try06 | Out-Null
   robocopy lesson06 try06 /E /XD build vcpkg_installed .vs /NFL /NDL /NJH /NJS
   Set-Location try06
   ```
   (`robocopy` prints nothing here because of the quiet options; exit codes 0 to 7 mean success.)

   **File: terminal (not a saved file), macOS/Linux**
   ```bash
   cd "$HOME/code101/cpp301"
   mkdir -p try06
   rsync -a --exclude build --exclude vcpkg_installed lesson06/ try06/
   cd try06
   ```
2. Replace `try06/src/traversal.hpp` with the starter file below and create the new file `try06/tests/test_blocked.cpp` (type both from this page; the same files are in the course repository under `exercise/starter/`).
3. Configure, build and test (in `try06`): `cmake --preset windows`, `cmake --build --preset windows-debug`, `ctest --preset windows-debug` (macOS/Linux: `linux` or `macos` instead of `windows`). Run `cmake --preset windows` again after adding a test file if the new test is not listed.
4. The new test fails (starter) until you replace the stub in `sum_blocked` by four nested loops that visit the matrix tile by tile. Save, then run the build and `ctest` commands again.

**File: `try06/src/traversal.hpp` (starter, replaces the file; new part at the end)**
```cpp
#pragma once

#include <cstddef>
#include <vector>

// Sum of an n x n matrix that is stored row after row in one vector.
inline long long sum_by_rows(const std::vector<int>& matrix, std::size_t n) {
    long long total = 0;
    for (std::size_t row = 0; row < n; ++row) {
        for (std::size_t column = 0; column < n; ++column) {
            total += matrix[row * n + column];
        }
    }
    return total;
}

// The same sum, visiting the matrix column after column.
inline long long sum_by_columns(const std::vector<int>& matrix, std::size_t n) {
    long long total = 0;
    for (std::size_t column = 0; column < n; ++column) {
        for (std::size_t row = 0; row < n; ++row) {
            total += matrix[row * n + column];
        }
    }
    return total;
}

// Goal: the same sum, visiting the matrix in square tiles of block x block elements, one tile after
// another. A block of 0 must behave like a block of 1. Tiles at the right and bottom edge may be smaller.
inline long long sum_blocked(const std::vector<int>& matrix, std::size_t n, std::size_t block) {
    // TODO: replace this stub with four nested loops (tile row, tile column, row, column).
    (void)matrix;
    (void)n;
    (void)block;
    return 0;
}
```

**File: `try06/tests/test_blocked.cpp` (new)**
```cpp
#include <catch2/catch_test_macros.hpp>

#include <cstddef>
#include <vector>

#include "traversal.hpp"

TEST_CASE("blocked traversal gives the same sum as the row traversal") {
    for (const std::size_t n : {1u, 5u, 50u, 64u}) {
        std::vector<int> matrix(n * n);
        for (std::size_t i = 0; i < matrix.size(); ++i) {
            matrix[i] = static_cast<int>(i % 11);
        }
        CHECK(sum_blocked(matrix, n, 16) == sum_by_rows(matrix, n));
        CHECK(sum_blocked(matrix, n, 0) == sum_by_rows(matrix, n));
    }
}
```
The starter run reports one failing test out of four (typical summary: `75% tests passed, 1 tests failed out of 4`; not captured). The target is `100% tests passed, 0 tests failed out of 4`.

### Rung 2. Change the behaviour
Add a benchmark for `sum_blocked` with a block size of 32 to the second test case of `try06/bench/bench.cpp` (add `sum_blocked` to the benchmark the same way as `sum_by_columns`; the file includes `traversal.hpp` already), state your hypothesis first (faster than columns? faster than rows?), rebuild Release (`cmake --build --preset windows-release`), run `.\build\windows\out\perf_bench.exe --benchmark-samples 20` and write the verdict with the environment record. Then change the block size to 8 and 128 and plot the three results. What does the shape tell you about your cache?

### Rung 3. Stretch (optional)
Write the one-page performance note you would attach to a pull request that replaces a `std::map<int, Record>` by a `FlatMap` in a service: the question, the benchmark with realistic key counts and an insertion rate, the correctness test, the memory effect, and the result that would make you reject your own change.

<details><summary>Solution for Rung 1</summary>

Visit the matrix in tiles: the two outer loops step through tiles, the two inner loops stay inside one tile. A tile at the edge is cut off by `std::min`, and a block of 0 is turned into 1 so that the outer loops always advance.

**File: `exercise/solution/src/traversal.hpp`**
```cpp
#pragma once

#include <algorithm>
#include <cstddef>
#include <vector>

// Sum of an n x n matrix that is stored row after row in one vector.
inline long long sum_by_rows(const std::vector<int>& matrix, std::size_t n) {
    long long total = 0;
    for (std::size_t row = 0; row < n; ++row) {
        for (std::size_t column = 0; column < n; ++column) {
            total += matrix[row * n + column];
        }
    }
    return total;
}

// The same sum, visiting the matrix column after column.
inline long long sum_by_columns(const std::vector<int>& matrix, std::size_t n) {
    long long total = 0;
    for (std::size_t column = 0; column < n; ++column) {
        for (std::size_t row = 0; row < n; ++row) {
            total += matrix[row * n + column];
        }
    }
    return total;
}

// Goal: the same sum, visiting the matrix in square tiles of block x block elements, one tile after
// another. A block of 0 must behave like a block of 1. Tiles at the right and bottom edge may be smaller.
inline long long sum_blocked(const std::vector<int>& matrix, std::size_t n, std::size_t block) {
    block = std::max<std::size_t>(block, 1);
    long long total = 0;
    for (std::size_t tile_row = 0; tile_row < n; tile_row += block) {
        for (std::size_t tile_column = 0; tile_column < n; tile_column += block) {
            const std::size_t row_end = std::min(tile_row + block, n);
            const std::size_t column_end = std::min(tile_column + block, n);
            for (std::size_t row = tile_row; row < row_end; ++row) {
                for (std::size_t column = tile_column; column < column_end; ++column) {
                    total += matrix[row * n + column];
                }
            }
        }
    }
    return total;
}
```
`tests/test_blocked.cpp` in the solution folder is the same file as the starter's. Result: 4 of 4 tests pass.
</details>

## Check yourself
1. Why must a benchmark body return its result?
   <details><summary>Answer</summary>So that the optimiser cannot prove the value unused and delete the work being measured.</details>
2. Predict: with the monotonic arena over a 4096-byte buffer, how many requests reach the upstream counter in the test, and why?
   <details><summary>Answer</summary>None. The vector block and the three string blocks (a few hundred bytes together) are served from the buffer.</details>
3. Why is the benchmark of `by columns` possibly no slower than `by rows` on some compilers?
   <details><summary>Answer</summary>The optimiser can interchange the loops (or vectorise differently); the generated code decides, so inspect it before concluding.</details>
4. Name the profiling tool you would start with on Windows, Linux and macOS.
   <details><summary>Answer</summary>Visual Studio Performance Profiler (or Windows Performance Recorder), <code>perf record</code> with <code>perf report</code>, and Instruments (Time Profiler).</details>
5. What belongs in the record next to every benchmark number?
   <details><summary>Answer</summary>CPU, operating system, compiler and version, build flags and configuration, input sizes and the date; ideally also power mode and the sample count.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| Typical message: "Could not find a package configuration file provided by "Catch2"" | vcpkg is not active: `VCPKG_ROOT` is not set, or the terminal was opened before it was set | Set `VCPKG_ROOT`, open a new terminal, run `cmake --preset windows` again (C++ 201 lesson 07) |
| Typical message: "Unknown CMake command "catch_discover_tests"" | `include(Catch)` is missing or comes before `find_package(Catch2 ...)` | Keep `find_package(Catch2 3 CONFIG REQUIRED)` and then `include(Catch)` |
| Benchmark results look absurdly small and identical | The result is unused and the work was removed, or you built Debug | Return the result; build Release |
| Results change a lot between runs | Other programs, power saving, too few samples | Close other programs, plug in, raise `--benchmark-samples`, compare medians |
| `ctest` says "No tests were found" | The test preset's configuration was not built | Build the same configuration first: `cmake --build --preset windows-debug` then `ctest --preset windows-debug` |
| `1 tests failed out of 4` in the exercise | You ran the unfinished starter | Complete `sum_blocked` |
| `cmake` cannot find `CMakePresets.json` | The terminal is in the wrong folder | `Set-Location "$HOME/code101/cpp301/lesson06"` (or `cd`) |

## Best practice
Measure first, in a release build, with a hypothesis and a correctness check; do not optimise by intuition. Source: [C++ Core Guidelines, Per.1, Per.2, Per.3 and Per.6](https://isocpp.github.io/CppCoreGuidelines/CppCoreGuidelines#per1-dont-optimize-without-reason) (do not optimise without reason; do not optimise prematurely; do not optimise something that is not performance critical; do not make claims about performance without measurements); reference: [Catch2 benchmarking](https://github.com/catchorg/Catch2/blob/devel/docs/benchmarks.md) and [cppreference: `std::pmr`](https://en.cppreference.com/w/cpp/memory/memory_resource).

## Going further
- Google Benchmark is the other widely used harness (`benchmark::State`, `DoNotOptimize`); it is a separate vcpkg package and not used here. Read its [user guide](https://github.com/google/benchmark/blob/main/docs/user_guide.md) before you choose.
- [cppreference: `std::flat_map` (C++23)](https://en.cppreference.com/w/cpp/container/flat_map) and [`std::pmr::monotonic_buffer_resource`](https://en.cppreference.com/w/cpp/memory/monotonic_buffer_resource).
- The capstone keeps UI work off the render path with a worker queue; measure it with the method above: [desktop-cpp phase 4](../../../../capstones/desktop-cpp/tutorials/phase-4-screens/04-screens-threading-state.md).
- The same discipline for Rust with Criterion and a counting allocator: [Rust 301 lesson 06](../../../rust/301-super-hero-to-legendary/phase-2-architecture-and-performance/06-performance-and-benchmarks.md).

## Summary
- You wrote a hypothesis and a measurement protocol before touching the code.
- You built Catch2 benchmarks for a lookup, a memory-order and an allocation question and read their output.
- You counted allocations with a `pmr` resource and used an arena to remove them.
- You listed the profiling tools of each operating system and the ways a benchmark misleads.

## Next lesson
[07. The C ABI, shared libraries and plugins](../phase-3-interop-and-production/07-c-abi-shared-libraries-and-plugins.md): put a stable C interface in front of C++ code, load it at run time, and call it from Python.

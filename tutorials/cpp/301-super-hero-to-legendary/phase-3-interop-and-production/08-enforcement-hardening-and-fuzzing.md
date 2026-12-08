---
track: cpp
level: 301
phase: 3
phase_name: interop-and-production
lesson: "08"
title: "Enforcement, hardening and fuzzing"
time: 110 min (two sittings, break after Run it)
prerequisites: [cpp-201-06, cpp-201-08, cpp-301-07]
versions: { cmake: "3.28 or newer", cxx: "C++20", clang-tidy: "18 or newer recommended (check names were read from the current LLVM list)", msvc-analysis: "Visual Studio 2022 or newer" }
verified: 2026-12-06 on Windows 11, MSVC 19.52, CMake 4.3.1 (run by the maintainer)
source: source/cpp/301-super-hero-to-legendary/phase-3-interop-and-production/08-enforcement-hardening-and-fuzzing/
assets: []
---

# 08. Enforcement, hardening and fuzzing


## What you will be able to do
By the end of this lesson you will be able to:
- turn C++ Core Guidelines rules into machine checks: a `.clang-tidy` file, per-target gating in CMake, and the MSVC analyser;
- explain each hardening flag you enable (stack protector, fortify, PIE, RELRO, control-flow guard) and what it does not protect against;
- write a libFuzzer target with an oracle for a parser, and say what a fuzzer finds that unit tests do not;
- design a CI policy: gate new code, baseline old code, pin tool versions.

## Recap
1. From C++ 201 lesson 08: what does AddressSanitizer detect, and what does it not?
   <details><summary>Answer</summary>Out-of-bounds access, use after free and double free (and leaks on supported systems). It cannot find bugs in code that never runs, nor logic errors.</details>
2. From lesson 07: why does the C boundary validate every argument?
   <details><summary>Answer</summary>The caller is outside the library's control and may pass anything; a crash in the library is the library's bug.</details>
3. From C 201 lesson 05: what is undefined behaviour?
   <details><summary>Answer</summary>Code the language gives no meaning to (buffer overflow, signed overflow, use after free); the compiler may do anything, so it must be avoided, not tested.</details>

## Why it matters
A building has an inspector, a fire door and a sprinkler. The inspector reads the plans before anyone is hurt, the door slows a fire that has started, and the sprinkler puts it out. Software has the same three layers. **Static analysis** (clang-tidy, the MSVC analyser) reads the code and finds known-bad patterns early. **Hardening** (compiler and linker flags) makes the bugs that remain harder to exploit. **Fuzzing** attacks the running code with millions of generated inputs and finds what nobody thought of. None of them replaces review and tests, and none is free: this lesson shows how to adopt them one at a time without drowning the team in warnings.

## What you will build
A small project `guarded` with a deliberately weak C-style function `legacy_parse` and a modern replacement `parse_record`; a `.clang-tidy` file; CMake options for clang-tidy gating, hardening flags and two libFuzzer targets; and a program that prints six lines. You run the tools in the order of the pyramid: build, analyse, harden, fuzz. The tool runs themselves are marked with the system they need; only the plain build and the program are expected to run on Windows.

## Before you start
- **Folder:** `$HOME/code101/cpp301/lesson08` (Step 1 creates it, with the subfolders `src` and `fuzz`).
- **Lessons first (recommended):** C++ 201 lessons 06 and 08, C 201 lesson [06. Sanitizers and Valgrind](../../../c/201-hero-to-super-hero/phase-2-safety-and-tools/06-sanitizers-and-valgrind.md), and lesson 07 of this level.
- **Time:** 110 minutes, in two sittings. Break after "Run it".
- **Tools.** The compiler and CMake are the ones of [lesson 01](../phase-1-advanced-language/01-compile-time-programming.md#before-you-start). **New in this lesson: clang-tidy, Clang with libFuzzer, Ninja and the MSVC code analyser**; the hardening flags are options of the compilers you already have. On Windows, clang-tidy and libFuzzer run inside Ubuntu in WSL 2, the same way as ThreadSanitizer in [lesson 05](../phase-2-concurrency-and-performance/05-atomics-and-the-memory-model.md#before-you-start). The plain build, the program and the MSVC analyser run on Windows directly.

| Tool | Version | Why you need it | Install | Check | Expected result |
|---|---|---|---|---|---|
| C++20 compiler | Course machine: MSVC 19.52. Minimum: Visual Studio 2022, GCC 11, Clang 14 | Plain build and the program (every system) | See lesson 01 | Windows: **Developer PowerShell for VS**, then `cl`; Linux: `g++ --version`; macOS: `clang++ --version` | Windows: `Microsoft (R) C/C++ Optimizing Compiler Version 19.xx` (typical); Linux: GCC major version 11 or higher |
| CMake | Course machine: 4.3.1. Minimum: 3.28 | Builds every target | See lesson 01 | `cmake --version` | `cmake version 3.28.x` or higher |
| Ninja (Linux, macOS, WSL) | any recent release | The generator that lets CMake run clang-tidy during the build (Visual Studio generators ignore it) | Linux and WSL Ubuntu: `sudo apt install ninja-build`; macOS: `brew install ninja` | `ninja --version` | A version such as `1.11.1` |
| clang-tidy (LLVM) | **18 or newer** (the check names of `.clang-tidy` exist in the LLVM 18 list; any later release works; pin one version in CI) | Static analysis | Linux and WSL Ubuntu: `sudo apt install clang-tidy`; macOS: `brew install llvm` (the programs are in `$(brew --prefix llvm)/bin`; add that folder to `PATH` with `export PATH="$(brew --prefix llvm)/bin:$PATH"`, and put the line in `~/.zshrc`) | `clang-tidy --version` | A line containing `LLVM version 18` or higher |
| Clang with the libFuzzer runtime (Linux, WSL, macOS) | the same LLVM major version as clang-tidy | Builds the fuzz targets | Linux and WSL Ubuntu: `sudo apt install clang`; macOS: `brew install llvm` (Apple's own Clang has no libFuzzer) | The fuzzer check program below | No compiler message, then a line starting `Done 1 runs` |
| MSVC code analysis (`/analyze`) | part of MSVC, Visual Studio 2022 or newer; no separate install | Static analysis on Windows | See lesson 01 | In **Developer PowerShell for VS**: `cl /? \| Select-String analyze` | A line that lists the option `/analyze` |
| `dumpbin` (Windows), `readelf` (Linux, WSL) | `dumpbin` comes with the C++ workload; `readelf` with binutils (`sudo apt install build-essential`) | Shows whether the hardening flags are in the binary | See lesson 01 | `dumpbin /?` in Developer PowerShell for VS; `readelf --version` | `Microsoft (R) COFF/PE Dumper ...`; `GNU readelf (...) 2.x` |
| WSL 2 with Ubuntu (Windows only) | WSL 2, Ubuntu LTS | A Linux for clang-tidy and libFuzzer | See the WSL row and the "Windows with WSL" steps in [lesson 05](../phase-2-concurrency-and-performance/05-atomics-and-the-memory-model.md#threadsanitizer-on-linux-macos-or-wsl-not-run-on-this-os) | `wsl --list --verbose` | A row `Ubuntu` with `VERSION` `2` |

  Fuzzer check (Linux, WSL or macOS with the LLVM `clang++` first in `PATH`; it compiles one empty fuzz target in your home folder):

  **File: terminal (not a saved file), Linux or macOS or Ubuntu in WSL**
  ```bash
  cd ~
  printf '#include <cstddef>\n#include <cstdint>\nextern "C" int LLVMFuzzerTestOneInput(const std::uint8_t*, std::size_t) { return 0; }\n' > fuzz_check.cpp
  clang++ -fsanitize=fuzzer fuzz_check.cpp -o fuzz_check
  ./fuzz_check -runs=1
  rm -f fuzz_check fuzz_check.cpp
  ```
  What you see: no compiler message, some `INFO:` lines, and a last line starting `Done 1 runs` (typical). If the linker cannot find the fuzzer library (typical: a message naming `libclang_rt.fuzzer`), install the runtime package of your Clang version: on Ubuntu `sudo apt install libclang-rt-<N>-dev`, where `<N>` is the major version printed by `clang++ --version`. Official pages: https://clang.llvm.org/extra/clang-tidy/ and https://llvm.org/docs/LibFuzzer.html.

  Everything marked "not run on this OS" below was not run by the author. On Windows with the MSVC analyser: the recipe of the desktop-cpp capstone was run there; the other tools were not run on any system.
- **Source pack (optional):** every file is shown in full in this lesson. The finished code, the exercise starter and the solution are in the course repository https://github.com/Uee03/Code101 under `source/cpp/301-super-hero-to-legendary/phase-3-interop-and-production/08-enforcement-hardening-and-fuzzing/` (on that page choose **Code, Download ZIP**, or run `git clone https://github.com/Uee03/Code101.git`).

## Steps

### Step 1. Create the folders
**File: terminal (not a saved file), Windows PowerShell**
```powershell
New-Item -ItemType Directory -Force -Path "$HOME/code101/cpp301/lesson08/src", "$HOME/code101/cpp301/lesson08/fuzz" | Out-Null
Set-Location "$HOME/code101/cpp301/lesson08"
```

**File: terminal (not a saved file), macOS/Linux**
```bash
mkdir -p "$HOME/code101/cpp301/lesson08/src" "$HOME/code101/cpp301/lesson08/fuzz"
cd "$HOME/code101/cpp301/lesson08"
```
Open only the `lesson08` folder in VS Code (**File > Open Folder...**). What you see: no output; `Get-Location` (PowerShell) or `pwd` prints a path ending in `cpp301/lesson08`.

### Step 2. The code under inspection
Two parsers for lines like `width=80`. Create the three files `src/legacy.hpp`, `src/legacy.cpp` and `src/record.hpp` (in the `src` folder of Step 1), pasting the contents below. Read the old one first and try to find its bugs before you read the list below.

**File: `src/legacy.hpp`**
```cpp
#pragma once

// Deliberately weak code, kept for the lesson. The caller must pass a zero-terminated line and a name
// buffer of at least 16 bytes. Nothing checks either, and a long name overflows a stack buffer.
int legacy_parse(const char* line, char* name_out);
```

**File: `src/legacy.cpp`**
```cpp
#include "legacy.hpp"

#include <cstdlib>

int legacy_parse(const char* line, char* name_out) {
    char name[16];
    int i = 0;
    while (line[i] != '=' && line[i] != '\0') {
        name[i] = line[i];
        i++;
    }
    name[i] = '\0';
    if (line[i] == '\0') {
        return -1;
    }
    for (int j = 0; j <= i; j++) {
        name_out[j] = name[j];
    }
    return std::atoi(line + i + 1);
}
```
The findings, from worst to mildest: **(1)** `name[i] = line[i]` writes past the 16-byte array when the name has 16 or more characters (a stack buffer overflow, CERT STR50-CPP and Core Guideline ES.27/Bounds.1); **(2)** `name_out` is a bare pointer with no size, so the copy loop may overflow the caller's buffer too (I.13: do not pass an array as a single pointer); **(3)** `std::atoi` cannot report an error: `abc` and `0` look the same (CERT ERR34-C); **(4)** no null checks; **(5)** C arrays and pointer arithmetic (`line + i + 1`); **(6)** `-1` is both an error code and a legal value (`x=-1`); **(7)** magic number 16. Compare the new version, which is also the one the fuzzer will test.

**File: `src/record.hpp`**
```cpp
#pragma once

#include <charconv>
#include <cstddef>
#include <optional>
#include <string>
#include <string_view>
#include <system_error>

struct Record {
    std::string name;
    int value;
};

inline constexpr std::size_t max_name_length = 15;

// Parses "name=value": a name of 1 to 15 letters, digits or underscores, then a whole number.
// Anything else is rejected. The function never reads outside the text it is given.
inline std::optional<Record> parse_record(std::string_view line) {
    const std::size_t equals = line.find('=');
    if (equals == std::string_view::npos) {
        return std::nullopt;
    }
    const std::string_view name = line.substr(0, equals);
    const std::string_view number = line.substr(equals + 1);
    if (name.empty() || name.size() > max_name_length) {
        return std::nullopt;
    }
    for (const char ch : name) {
        const bool allowed = (ch >= 'a' && ch <= 'z') || (ch >= 'A' && ch <= 'Z') || (ch >= '0' && ch <= '9') || ch == '_';
        if (!allowed) {
            return std::nullopt;
        }
    }
    int value = 0;
    const char* const end = number.data() + number.size();
    const auto result = std::from_chars(number.data(), end, value);
    if (result.ec != std::errc{} || result.ptr != end) {
        return std::nullopt;
    }
    return Record{std::string{name}, value};
}
```
Each legacy finding has an answer here: a `string_view` carries its length (no overflow, no terminator needed); the result is an `std::optional` (an error is not a number); `std::from_chars` reports failure and how far it read, and the check `result.ptr != end` rejects trailing garbage such as `12x`; the name length is a named constant.

### Step 3. The program
Create the file `src/main.cpp` and paste the content below.

**File: `src/main.cpp`**
```cpp
#include <array>
#include <cstddef>
#include <iostream>
#include <string_view>

#include "legacy.hpp"
#include "record.hpp"

namespace {
constexpr std::size_t legacy_name_capacity = 16;
}  // namespace

int main() {
    using namespace std::string_view_literals;

    const std::array lines{"width=80"sv, "height=-5"sv, "oops"sv, "name=abc"sv, "this_name_is_far_too_long=1"sv};
    for (const std::string_view line : lines) {
        const auto record = parse_record(line);
        if (record) {
            std::cout << line << " -> " << record->name << " = " << record->value << '\n';
        } else {
            std::cout << line << " -> rejected\n";
        }
    }

    // legacy_parse is only called with a short, known-good line: a long name would overflow its buffer.
    std::array<char, legacy_name_capacity> name{};
    const int value = legacy_parse("width=80", name.data());
    std::cout << "legacy: " << name.data() << " = " << value << '\n';
    return 0;
}
```
`"width=80"sv` is a `std::string_view` literal (the `sv` suffix needs `std::string_view_literals`). The program never gives `legacy_parse` the long line; that would be the overflow.

**Predict before you run:** which of the five lines are rejected by `parse_record`, and why is `name=abc` among them although its name is valid?

### Step 4. The tool configuration: `.clang-tidy`
Create the file `.clang-tidy` directly in `lesson08` (a file whose name starts with a dot and has no extension; in VS Code **New File**, type the name, save), paste the content below and save it.

**File: `.clang-tidy`**
```yaml
# Checks that enforce the C++ Core Guidelines and find bugs. The first entry switches everything off.
# bugprone-easily-swappable-parameters is too noisy for the C-style legacy function, so it is off.
Checks: >
  -*,
  bugprone-*,
  -bugprone-easily-swappable-parameters,
  cert-err34-c,
  clang-analyzer-*,
  cppcoreguidelines-avoid-c-arrays,
  cppcoreguidelines-init-variables,
  cppcoreguidelines-owning-memory,
  cppcoreguidelines-pro-bounds-constant-array-index,
  cppcoreguidelines-pro-bounds-pointer-arithmetic,
  cppcoreguidelines-pro-type-cstyle-cast,
  modernize-use-nullptr,
  performance-*,
  readability-magic-numbers
# Findings in headers of this project are reported too (the pattern accepts / and \ in paths).
HeaderFilterRegex: '.*[/\\]src[/\\].*'
# The CI job or the CMake target decides which findings fail the build (--warnings-as-errors).
WarningsAsErrors: ''
```
How to read it, line by line:
- `Checks:` is a comma-separated list. `-*` first removes every check; then globs add groups (`bugprone-*`, `performance-*`, `clang-analyzer-*`) and single checks. A name with a leading `-` removes it. The folded scalar (`>`) lets the list span lines; clang-tidy ignores the spaces. clang-tidy finds this file by looking in the folder of each source file and then in its parents, so a file at the project root applies everywhere below it.
- The Core Guidelines checks used: `cppcoreguidelines-avoid-c-arrays` (ES.27, "use `std::array` or `stack_array` for arrays on the stack"), `cppcoreguidelines-init-variables` (ES.20, "always initialize an object"), `cppcoreguidelines-owning-memory` (R.3, a raw pointer is non-owning), `cppcoreguidelines-pro-bounds-pointer-arithmetic` and `-constant-array-index` (Bounds.1 and Bounds.2, "don't use pointer arithmetic, use span"), `cppcoreguidelines-pro-type-cstyle-cast` (ES.48, avoid casts). `cert-err34-c` is the CERT rule about `atoi`. `readability-magic-numbers` is ES.45. `bugprone-*` and `performance-*` are not Core Guidelines checks but find real bugs (use after move, unchecked optional access, needless copies).
- `HeaderFilterRegex` says which *headers* are reported (by default only the `.cpp` file itself is). The pattern accepts both path separators so that it works on Windows and Linux.
- `WarningsAsErrors: ''` is empty on purpose: the file says *what to look for*, the build says *what to enforce* (next step). The check list was read from the current LLVM list of checks (all names above exist there); the exact set depends on your clang-tidy version.

### Step 5. The build recipe with the three tool layers
Create the file `CMakeLists.txt` directly in `lesson08`, paste the content below and save it.

**File: `CMakeLists.txt`**
```cmake
cmake_minimum_required(VERSION 3.28)
project(guarded LANGUAGES CXX)

# Put the finished programs in build/out on every system.
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")
set(CMAKE_CXX_EXTENSIONS OFF)
set(CMAKE_EXPORT_COMPILE_COMMANDS ON)

option(ENABLE_CLANG_TIDY "Run clang-tidy while building (Ninja or Makefile generators only)" OFF)
option(ENABLE_HARDENING "Add hardening flags to every configuration except Debug" ON)
option(BUILD_FUZZERS "Build the libFuzzer targets (needs Clang)" OFF)

# Options shared by every target of this project.
add_library(project_options INTERFACE)
target_compile_features(project_options INTERFACE cxx_std_20)
if(MSVC)
  target_compile_options(project_options INTERFACE /W4 /permissive- /utf-8)
else()
  target_compile_options(project_options INTERFACE -Wall -Wextra -Wpedantic)
endif()

# Hardening: compiler and linker options that make memory bugs harder to exploit.
if(ENABLE_HARDENING)
  if(MSVC)
    target_compile_options(project_options INTERFACE "$<$<NOT:$<CONFIG:Debug>>:/GS;/guard:cf>")
    target_link_options(project_options INTERFACE "$<$<NOT:$<CONFIG:Debug>>:/guard:cf>")
  else()
    target_compile_options(project_options INTERFACE
        "$<$<NOT:$<CONFIG:Debug>>:-U_FORTIFY_SOURCE;-D_FORTIFY_SOURCE=2;-fstack-protector-strong;-fPIE>")
    target_compile_definitions(project_options INTERFACE "$<$<NOT:$<CONFIG:Debug>>:_GLIBCXX_ASSERTIONS>")
    target_link_options(project_options INTERFACE "$<$<NOT:$<CONFIG:Debug>>:-pie>")
    if(CMAKE_SYSTEM_NAME STREQUAL "Linux")
      target_link_options(project_options INTERFACE "$<$<NOT:$<CONFIG:Debug>>:-Wl,-z,relro,-z,now>")
    endif()
  endif()
endif()

# The old code and the new code.
add_library(guarded_core STATIC src/legacy.cpp)
target_include_directories(guarded_core PUBLIC src)
target_link_libraries(guarded_core PUBLIC project_options)

add_executable(guarded src/main.cpp)
target_link_libraries(guarded PRIVATE guarded_core)

# clang-tidy: the legacy library only reports; the new program must be clean, so its findings fail the build.
if(ENABLE_CLANG_TIDY)
  if(CMAKE_GENERATOR MATCHES "Visual Studio")
    message(WARNING "The Visual Studio generators do not run clang-tidy during the build. Use Ninja.")
  endif()
  find_program(CLANG_TIDY_EXE NAMES clang-tidy REQUIRED)
  set_target_properties(guarded_core PROPERTIES CXX_CLANG_TIDY "${CLANG_TIDY_EXE}")
  set_target_properties(guarded PROPERTIES CXX_CLANG_TIDY "${CLANG_TIDY_EXE};--warnings-as-errors=*")
endif()

# libFuzzer: Clang only. Build with -DENABLE_HARDENING=OFF, because the sanitizers do not mix with fortify.
if(BUILD_FUZZERS)
  if(NOT CMAKE_CXX_COMPILER_ID MATCHES "Clang")
    message(FATAL_ERROR "BUILD_FUZZERS needs Clang (libFuzzer). Not available with MSVC or GCC.")
  endif()
  foreach(fuzzer IN ITEMS fuzz_record fuzz_legacy)
    add_executable(${fuzzer} fuzz/${fuzzer}.cpp)
    target_link_libraries(${fuzzer} PRIVATE guarded_core)
    target_compile_options(${fuzzer} PRIVATE -fsanitize=fuzzer,address,undefined -g -O1)
    target_link_options(${fuzzer} PRIVATE -fsanitize=fuzzer,address,undefined)
  endforeach()
endif()
```
What each part does:
- `CMAKE_EXPORT_COMPILE_COMMANDS ON` writes `compile_commands.json` (the list of compiler commands) for the Ninja and Makefile generators; clang-tidy, editors and other tools read it.
- Three `option` switches: tools are opt-in locally and switched on in CI.
- **Hardening flags**, applied to every configuration except Debug (they need optimisation to work and slow debugging):

| Flag | Where | What it does | What it does not do |
|---|---|---|---|
| `/GS` | MSVC | stack buffer security check ("cookie") before the return address (the default; stated for clarity) | fix the overflow; it turns a silent overwrite into a controlled crash |
| `/guard:cf` (compile and link) | MSVC | Control Flow Guard: checks indirect call targets | stop attacks that stay within valid targets |
| `-fstack-protector-strong` | GCC, Clang | stack canaries in functions with arrays or address-taken locals | protect heap or data-only corruption |
| `-D_FORTIFY_SOURCE=2` | glibc with GCC or Clang, optimisation required | checks sizes in calls such as `memcpy` and `strcpy` when the compiler knows the buffer size | catch a hand-written copy loop (as in `legacy_parse`) |
| `-D_GLIBCXX_ASSERTIONS` | libstdc++ | cheap run-time checks in `std::vector::operator[]`, `std::array`, `std::string_view` and others | anything outside the standard containers |
| `-fPIE` and `-pie` | GCC, Clang | position-independent executable, so address space layout randomisation works | hide information leaks |
| `-Wl,-z,relro,-z,now` | Linux linker | read-only relocation tables, no lazy binding | |

 The `-U_FORTIFY_SOURCE` before `-D...` avoids a redefinition warning on systems whose compiler already defines it. Newer glibc and compilers support level 3. Fortify only works with optimisation: always give single-configuration generators a build type. The OpenSSF "Compiler Options Hardening Guide for C and C++" (linked below) is the maintained list; MSVC also has `/sdl`, `/Qspectre`, `/CETCOMPAT` and `/DYNAMICBASE`, which this project leaves out because they were not run here.
- **`CXX_CLANG_TIDY`** is the CMake property that runs clang-tidy on every source of a target during the build, for the **Makefile and Ninja generators** (the Visual Studio generators ignore it; the file says so). Two targets, two policies: the legacy library only *reports*; the new `guarded` executable passes `--warnings-as-errors=*` so any finding in *its* sources and in the project headers it includes **fails the build**. This is how a team gates new code while a baseline of old findings is paid down.
- **libFuzzer** targets are built with `-fsanitize=fuzzer,address,undefined`: the fuzzer driver, AddressSanitizer and UBSan together, and `-O1 -g` for readable reports.

### Step 6. The two fuzz targets
A **fuzz target** is a function that takes bytes and exercises the code; the fuzzing engine calls it millions of times with mutated inputs, guided by which code paths each input reaches (*coverage-guided fuzzing*). Create the two files `fuzz/fuzz_record.cpp` and `fuzz/fuzz_legacy.cpp` (in the `fuzz` folder of Step 1), pasting the contents below. They are compiled only with `-DBUILD_FUZZERS=ON` (Linux, Clang).

**File: `fuzz/fuzz_record.cpp`**
```cpp
#include <cstddef>
#include <cstdint>
#include <cstdlib>
#include <string_view>

#include "record.hpp"

// libFuzzer calls this function again and again with generated bytes. Parsing must never crash,
// and a successful parse must keep the promise of the format: a name of at most 15 characters.
extern "C" int LLVMFuzzerTestOneInput(const std::uint8_t* data, std::size_t size) {
    const std::string_view line{reinterpret_cast<const char*>(data), size};
    const auto record = parse_record(line);
    if (record && record->name.size() > max_name_length) {
        std::abort();
    }
    return 0;
}
```

**File: `fuzz/fuzz_legacy.cpp`**
```cpp
#include <array>
#include <cstddef>
#include <cstdint>
#include <string>

#include "legacy.hpp"

// Run this one to watch a fuzzer find the stack buffer overflow of legacy_parse within seconds.
extern "C" int LLVMFuzzerTestOneInput(const std::uint8_t* data, std::size_t size) {
    const std::string line{reinterpret_cast<const char*>(data), size};
    std::array<char, 16> name{};
    legacy_parse(line.c_str(), name.data());
    return 0;
}
```
The name `LLVMFuzzerTestOneInput` and the `extern "C"` are the interface libFuzzer expects (as in lesson 07, a C-linkage entry point found by name). Rules for good fuzz targets: accept *any* input and never `exit`; be fast and deterministic; keep global state out; check **properties** (an oracle) as well as "no crash": `fuzz_record` aborts if a parse succeeds with an over-long name, which sanitisers could never notice. A string copy (`std::string line`) is made in `fuzz_legacy` so that the text is zero-terminated, which `legacy_parse` requires.

## Run it
Break here if you like. First the plain build, which works on every system. Run these commands in the lesson folder (Step 1).

**File: terminal (not a saved file), Windows PowerShell, in `$HOME/code101/cpp301/lesson08`**
```powershell
cmake -S . -B build
cmake --build build --config Release
.\build\out\guarded.exe
```
**macOS/Linux** (not run on this OS):
```bash
cmake -S . -B build -DCMAKE_BUILD_TYPE=Release
cmake --build build
./build/out/guarded
```
What you see: the build prints a line such as `guarded.vcxproj -> ...\build\out\guarded.exe` (typical). Expected output of the program (typical):
```text
width=80 -> width = 80
height=-5 -> height = -5
oops -> rejected
name=abc -> rejected
this_name_is_far_too_long=1 -> rejected
legacy: width = 80
```
`oops` has no `=`; `name=abc` has a valid name but `abc` is not a number, so `from_chars` fails; the last name has 25 characters (the limit is 15).

### Static analysis: clang-tidy (not run on this OS)
**Windows with WSL:** do the "Windows with WSL" steps of [lesson 05](../phase-2-concurrency-and-performance/05-atomics-and-the-memory-model.md#threadsanitizer-on-linux-macos-or-wsl-not-run-on-this-os) with this lesson's folder (`Set-Location "$HOME/code101/cpp301/lesson08"`, then `wsl`, then `pwd`), and install the tools of this lesson at the Ubuntu prompt: `sudo apt update && sudo apt install -y build-essential cmake ninja-build clang clang-tidy`. Run the next commands at that Ubuntu prompt; type `exit` afterwards. (The Visual Studio generator cannot run clang-tidy during a build, and clang-tidy rejects the MSVC options of a Visual Studio compile database: see "Common mistakes".)

**File: terminal (not a saved file), Linux or macOS or Ubuntu in WSL, in the lesson folder**
```bash
cmake -S . -B build-tidy -G Ninja -DCMAKE_BUILD_TYPE=Release -DENABLE_CLANG_TIDY=ON
cmake --build build-tidy
```
Expected, from the clang-tidy documentation (not captured): `legacy.cpp` produces *warnings* from the groups above (for example the C array `name`, pointer arithmetic on `line`, the magic number 16, `atoi` with the check name `cert-err34-c`, possibly a `clang-analyzer` path note about the write to `name[i]`), and the build **continues** and ends with a built `guarded`. `main.cpp` and `record.hpp` must produce none: if one appears, the build stops because of `--warnings-as-errors=*`. Each finding is shown as `file:line:column: warning: message [check-name]`; the name in brackets is what you put in `.clang-tidy` or in a suppression. Run clang-tidy once by hand with `clang-tidy -p build-tidy src/legacy.cpp` to see the list without a build (`-p build-tidy` names the folder that holds `compile_commands.json`, which the configure step wrote).

### Static analysis: the MSVC analyser (Windows)
The analyser ran in the desktop-cpp capstone with exactly this command pattern. Open **Developer PowerShell for VS** (Start menu) and run:
```powershell
Set-Location "$HOME/code101/cpp301/lesson08"
$env:CXXFLAGS = "/analyze /analyze:external-"
cmake -S . -B build-analyze
cmake --build build-analyze --config Debug
Remove-Item Env:CXXFLAGS
```
`/analyze` turns the code analyser on, `/analyze:external-` keeps it out of headers from external include folders; `CXXFLAGS` is read by CMake when a build folder is configured for the first time. Expected (typical, not captured): warnings with codes such as `C6385` or `C6386` ("buffer overrun") for `legacy_parse`, and none for the new code. The Microsoft documentation describes the **C++ Core Check** rules (they implement parts of the Core Guidelines). For builds outside MSBuild it lists these steps (**not run by the author**): set the environment variable `esp.extensions` to `cppcorecheck.dll` (in PowerShell: `${env:esp.extensions} = "cppcorecheck.dll"`) and add `/analyze:plugin EspXEngine.dll` to the compiler options. In Visual Studio itself, the project property pages have a Code Analysis page with the "C++ Core Check" rule set.

### Hardening: look at what the flags do
Run `.\build\out\guarded.exe` as above: the hardened Release build behaves exactly like a plain one when the code is correct. The flags only act when something is wrong. On Windows, in **Developer PowerShell for VS** in the lesson folder, `dumpbin /headers build\out\guarded.exe` lists the DLL characteristics; `Control Flow Guard` and `Dynamic base` should appear (typical wording). On Linux or in WSL, in the lesson folder, build once with the Linux commands into its own folder and inspect the result (a `build` folder made by Windows cannot be reused by Linux): `cmake -S . -B build-linux -DCMAKE_BUILD_TYPE=Release`, `cmake --build build-linux`, then `readelf -h build-linux/out/guarded` shows the type `DYN` for a PIE executable and `readelf -l build-linux/out/guarded` shows `GNU_RELRO` (not run on this OS).

### Fuzzing with libFuzzer (Linux, WSL, macOS with LLVM; not run on Windows)
libFuzzer ships with Clang on Linux (and with LLVM from Homebrew on macOS; Apple's own Clang lacks the runtime). Recent Visual Studio versions have an MSVC variant: see the `/fsanitize=fuzzer` documentation linked below; the author did not run it. On Windows use Ubuntu in WSL as for clang-tidy above (the packages are the same).

**File: terminal (not a saved file), Linux or Ubuntu in WSL, in the lesson folder** (not run on this OS; on macOS replace `-DCMAKE_CXX_COMPILER=clang++` by `-DCMAKE_CXX_COMPILER="$(brew --prefix llvm)/bin/clang++"`):
```bash
cmake -S . -B build-fuzz -G Ninja -DCMAKE_CXX_COMPILER=clang++ -DCMAKE_BUILD_TYPE=RelWithDebInfo -DBUILD_FUZZERS=ON -DENABLE_HARDENING=OFF
cmake --build build-fuzz
mkdir -p corpus
printf 'width=80' > corpus/seed1
./build-fuzz/out/fuzz_legacy corpus -max_total_time=30
./build-fuzz/out/fuzz_record corpus -max_total_time=30
```
The first run is expected to end with an AddressSanitizer report that begins `ERROR: AddressSanitizer: stack-buffer-overflow` and names `legacy_parse`, and libFuzzer saves the input that triggered it in a file named `crash-<hash>` in the current folder; run `./build-fuzz/out/fuzz_legacy crash-<hash>` to replay it (typical, from the libFuzzer documentation, not captured). The second should run for 30 seconds without a crash and end with a `Done ... runs in 30 second(s)` line (press **Ctrl+C** to stop a run early). During a run, lines starting with `#` show `cov:` (code blocks reached), `ft:` (features), `corp:` (corpus size) and `exec/s` (speed): coverage that stops growing means the fuzzer needs better seeds or a dictionary. A **seed corpus** (valid example inputs) helps it start well. Clean up afterwards: `rm -rf corpus crash-* build-fuzz build-tidy build-linux`.

## How it works
**Static analysis finds a class, not every bug.** Tools such as clang-tidy parse the code and match patterns: "pointer arithmetic", "unchecked optional", "use after move". They run in seconds, need no input, and cover paths no test reaches. They produce false positives (a warning that is not a bug) and false negatives. Treat a finding as a question: fix, or suppress with a *reason* (`// NOLINT(check-name): why`).

**The Core Guidelines are mostly enforceable.** Many rules have a tool: clang-tidy's `cppcoreguidelines-*` group and Microsoft's C++ Core Check cover a large part; some rules are review-only (naming, design). The Guidelines name this: "Pro" profiles (type, bounds and lifetime safety) are the machine-checkable subset. The Guideline Support Library (GSL, `gsl::not_null`, `gsl::owner`) adds annotations that the checkers understand; `std::span` and `std::string_view` replace pointer and length pairs.

**Gating strategy.** Adding every check to an old code base produces thousands of findings that everyone ignores. The working approach: (1) turn on a *small* set that you can explain; (2) make **new and changed code** clean (this lesson's per-target `--warnings-as-errors`; in a large repository, "only changed lines" through the CI system or `clang-tidy-diff`); (3) record the old findings as a baseline and reduce it on a schedule; (4) **pin the clang-tidy version**, because a new version adds checks and the build breaks with no change of code; (5) write down every suppression with a reason.

**Hardening is a second line.** Each flag in the table raises the cost of exploiting a bug that already exists. None removes the bug, and `_FORTIFY_SOURCE` does not see a hand-written loop like `legacy_parse`'s: the fuzzer and the analyser do. Flags also cost: a little time and size, and some conflict with sanitiser builds (so the fuzz build turns them off).

**Why fuzzing finds what tests do not.** A unit test checks the cases its author imagined. A coverage-guided fuzzer keeps every input that reaches new code and mutates it, so it explores paths such as "a name of exactly 16 characters followed by `=`" without being told. Combined with ASan and UBSan it turns silent memory errors into crashes with a stack trace. Fuzzing is best for **parsers and decoders of untrusted input** (file formats, network messages, configuration) and any function with a "bytes in, structure out" shape; it is poor for code that needs complex state or has no clear oracle. The SEI CERT C++ standard and the Core Guidelines list what to avoid; fuzzing and static analysis check that you did.

```mermaid
flowchart LR
    S["source"] --> T["clang-tidy / MSVC analyse: finds patterns"]
    S --> B["build with hardening flags"]
    B --> U["unit tests + sanitizers"]
    B --> F["fuzzing with ASan and UBSan"]
    T --> G["CI gate: new code clean"]
    U --> G
    F --> G
```

### Decision record (ADR-08): gate new code, baseline the old, fuzz every parser of untrusted input
- **Context:** the code base mixes new C++20 code with old C-style code; some modules parse files and messages from outside.
- **Decision:** clang-tidy with a curated list in `.clang-tidy`, `--warnings-as-errors` on new targets only, the old targets report into a baseline; hardening flags on for every non-Debug build; a libFuzzer target with an oracle for each parser, run for a few minutes in CI and for hours nightly with a stored corpus; a pinned LLVM version.
- **Consequences:** CI needs a Clang job; a fuzz corpus must be stored and reviewed; first-time findings take time to triage; the policy document lists who may suppress what.

A CI sketch of the first step, as **text only (not part of the pack, not run)**; pin actions by full commit hash and the compiler by version in a real repository:
```yaml
name: lint
on: [pull_request]
jobs:
  tidy:
    runs-on: ubuntu-24.04
    steps:
      - uses: actions/checkout@v4
      - run: sudo apt-get install -y ninja-build clang-tidy
      - run: cmake -S . -B build -G Ninja -DCMAKE_BUILD_TYPE=Release -DENABLE_CLANG_TIDY=ON
      - run: cmake --build build
```

### When not to use these tools
- Do not enable "all checks": the noise teaches the team to ignore the tool.
- Do not use clang-tidy as the gate for code nobody is allowed to touch; baseline it.
- Do not rely on hardening flags instead of fixing bugs; they are a seatbelt.
- Do not fuzz code with no meaningful oracle or with I/O and global state unless you wrap it first.
- Do not run the sanitiser, fuzzer and fortify together in one build.

### Failure modes to review
- Different clang-tidy versions disagree; findings appear after a compiler upgrade.
- `NOLINT` without a reason, or a blanket `// NOLINTBEGIN` over a file.
- A `HeaderFilterRegex` that is too broad (third-party headers) or too narrow (your headers are never checked).
- CI runs tools on the Debug build only, or on the file list of the last commit only, so the code in other files is never checked.
- Hardening flags set for one target only, or lost when a new target is created without `project_options`.
- A fuzz target that leaks, calls `exit`, depends on time or random numbers, or uses huge memory: the fuzzer then reports false crashes or stalls.
- The corpus is not kept (every run starts from nothing); the fuzzer runs for 10 seconds and the team concludes "no bugs".
- Findings fixed by silencing the compiler or by a cast, not by fixing the code.

### Measurements to take
- **Findings per check over time**: a number that must fall; export the clang-tidy output and count by check name.
- **Tool time in CI**: wall-clock minutes for the tidy job and the fuzz job; if tidy takes too long, check only changed files on pull requests and everything nightly.
- **Fuzzing quality**: executions per second, covered blocks (`cov:`), corpus size, time since the last new coverage; and whether it re-finds a *known* bug (use `fuzz_legacy` as a canary).
- **Hardening cost**: run the lesson 06 benchmarks on a build with and without the flags; record the difference with the environment.
- **Crash triage**: time from crash file to fix.

## Try it
All three rungs use a second folder, `try08`, next to `lesson08`. Create it, copy `record.hpp` from `lesson08/src` into it (the file is the same), and save the `CMakeLists.txt` and `main.cpp` of Rung 1 in it (type them from this page; the same files are in the course repository under `exercise/starter/`).

**File: terminal (not a saved file), Windows PowerShell**
```powershell
New-Item -ItemType Directory -Force -Path "$HOME/code101/cpp301/try08" | Out-Null
Copy-Item "$HOME/code101/cpp301/lesson08/src/record.hpp" "$HOME/code101/cpp301/try08/record.hpp"
Set-Location "$HOME/code101/cpp301/try08"
```

**File: terminal (not a saved file), macOS/Linux**
```bash
mkdir -p "$HOME/code101/cpp301/try08"
cp "$HOME/code101/cpp301/lesson08/src/record.hpp" "$HOME/code101/cpp301/try08/record.hpp"
cd "$HOME/code101/cpp301/try08"
```
The folder must directly contain `CMakeLists.txt`, `main.cpp` and `record.hpp`.

### Rung 1. Guided practice
A good fuzz oracle is a *round trip*: formatting a value and parsing it back must give the same value. Write `format_record`.

**File: `try08/CMakeLists.txt`**
```cmake
cmake_minimum_required(VERSION 3.28)
project(roundtrip LANGUAGES CXX)

# Put the finished program in build/out on every system.
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")

add_executable(roundtrip main.cpp record.hpp)
target_compile_features(roundtrip PRIVATE cxx_std_20)
set_target_properties(roundtrip PROPERTIES CXX_EXTENSIONS OFF)

if(MSVC)
  target_compile_options(roundtrip PRIVATE /W4 /permissive-)
else()
  target_compile_options(roundtrip PRIVATE -Wall -Wextra -Wpedantic)
endif()
```

**File: `try08/main.cpp` (starter)**
```cpp
#include <cstddef>
#include <iostream>
#include <string>
#include <vector>

#include "record.hpp"

// Goal: a parser and its formatter must round-trip: parsing what you formatted gives the same record.
// A fuzzer can check the same property on random input.
std::string format_record(const Record& record) {
    // TODO: return the name, then '=', then the value as text (std::to_string).
    (void)record;
    return {};
}

bool round_trips(const Record& record) {
    const auto parsed = parse_record(format_record(record));
    return parsed && parsed->name == record.name && parsed->value == record.value;
}

int main() {
    const std::vector<Record> records{{"width", 80}, {"height", -5}, {"a", 0}, {"abcdefghijklmno", 2147483647}};
    std::size_t ok = 0;
    for (const Record& record : records) {
        if (round_trips(record)) {
            ++ok;
        }
    }
    std::cout << "round trip ok for " << ok << " of " << records.size() << " records\n";
    return 0;
}
```
The untouched starter prints `round trip ok for 0 of 4 records`. Target output:
```text
round trip ok for 4 of 4 records
```
Build and run in `try08` (first with the untouched starter, then after you finish `format_record` and save):

**File: terminal (not a saved file), Windows PowerShell, in `$HOME/code101/cpp301/try08`**
```powershell
cmake -S . -B build
cmake --build build
.\build\out\roundtrip.exe
```
**macOS/Linux** (not run on this OS): the same two `cmake` lines, then `./build/out/roundtrip`.

### Rung 2. Change the behaviour
Add the round-trip property to `lesson08/fuzz/fuzz_record.cpp`: when `parse_record` succeeds, format the record again with `format_record` (copy the function from your `try08/main.cpp` into the fuzz file) and parse that text; abort if the second record differs from the first. Build and run the fuzzer as in "Fuzzing with libFuzzer" above. Then find an input that the parser accepts but whose formatted form is a different *text* (for example `a=-0`, which formats as `a=0`) and explain why the property compares records, not texts.

### Rung 3. Stretch (optional)
Write a one-page CI policy for a repository with 200 000 lines of old code: which clang-tidy checks are on first, what blocks a pull request, how the baseline is stored and shrunk, how long the fuzz job runs on pull requests and nightly, who may suppress a finding and where the reason is written.

<details><summary>Solution for Rung 1</summary>

The formatter joins the name, `=` and the value as text. `std::to_string(int)` produces what `std::from_chars` reads back, including the minus sign. `std::string + char + std::string` builds the result.

**File: `exercise/solution/main.cpp`**
```cpp
#include <cstddef>
#include <iostream>
#include <string>
#include <vector>

#include "record.hpp"

// Goal: a parser and its formatter must round-trip: parsing what you formatted gives the same record.
// A fuzzer can check the same property on random input.
std::string format_record(const Record& record) {
    return record.name + '=' + std::to_string(record.value);
}

bool round_trips(const Record& record) {
    const auto parsed = parse_record(format_record(record));
    return parsed && parsed->name == record.name && parsed->value == record.value;
}

int main() {
    const std::vector<Record> records{{"width", 80}, {"height", -5}, {"a", 0}, {"abcdefghijklmno", 2147483647}};
    std::size_t ok = 0;
    for (const Record& record : records) {
        if (round_trips(record)) {
            ++ok;
        }
    }
    std::cout << "round trip ok for " << ok << " of " << records.size() << " records\n";
    return 0;
}
```
`CMakeLists.txt` and `record.hpp` are identical to the starter's. The fourth record uses the 15-character name and the largest `int` on common platforms, the two edges of the format.
</details>

## Check yourself
1. Which two bugs of `legacy_parse` would `_FORTIFY_SOURCE` fail to catch, and what finds them?
   <details><summary>Answer</summary>The hand-written copy loops (the overflow of <code>name</code> and of <code>name_out</code>): fortify checks calls such as <code>memcpy</code>, not loops. AddressSanitizer with a fuzzer, and the static analyser, find them.</details>
2. Predict: does `--warnings-as-errors=*` on the `guarded` target stop the build because of `legacy.cpp`?
   <details><summary>Answer</summary>No. The property is set on the <code>guarded</code> target, whose only source is <code>main.cpp</code> (plus the headers it includes). <code>legacy.cpp</code> belongs to <code>guarded_core</code>, whose tidy run only reports.</details>
3. Why does `fuzz_record` call `std::abort()` when a name is longer than 15 characters?
   <details><summary>Answer</summary>That is an oracle: a violated promise of the format that no sanitiser can see. The fuzzer treats an abort like a crash and saves the input.</details>
4. Why are hardening flags not applied to Debug?
   <details><summary>Answer</summary>Fortify needs optimisation, control-flow guard conflicts with incremental linking, and debugging is easier without them.</details>
5. Name two reasons to pin the clang-tidy version.
   <details><summary>Answer</summary>New versions add checks and change behaviour, so the same code gets new findings and CI breaks; reproducible results need a fixed version.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| CMake warning "The Visual Studio generators do not run clang-tidy during the build" | `-DENABLE_CLANG_TIDY=ON` with a Visual Studio generator | Use `-G Ninja`, or run clang-tidy by hand with `-p` |
| Typical message from CMake: "Could not find CLANG_TIDY_EXE using the following names: clang-tidy" | clang-tidy is not installed or not in `PATH` | Install it from the Tools table; on macOS add `$(brew --prefix llvm)/bin` to `PATH`; open a new terminal; `clang-tidy --version` must print a version |
| Typical message: "Error while processing ... error: unknown argument: '/permissive-'" (clang-tidy on an MSVC command line) | clang-tidy was given an MSVC compile database | Use the compile database of a Clang build, or run clang-tidy on the Ninja build with Clang |
| Typical message: "_FORTIFY_SOURCE requires compiling with optimization (-O)" | Fortify flags in a build without optimisation (empty build type) | Give a build type (`-DCMAKE_BUILD_TYPE=Release`) |
| Typical message from the linker: "undefined reference to `LLVMFuzzerTestOneInput`" or "multiple definition of `main`" | The fuzz target was linked without or with a second `main` | Build it with `-fsanitize=fuzzer` (which supplies `main`), and do not link `src/main.cpp` |
| Typical message from CMake: "BUILD_FUZZERS needs Clang (libFuzzer)..." | The compiler is MSVC or GCC | Use `-DCMAKE_CXX_COMPILER=clang++` on Linux |
| The fuzzer finds nothing on `fuzz_legacy` | A build without ASan, or no input with a long name was tried yet | Build with the options above; run longer; add a longer seed |
| Output `round trip ok for 0 of 4 records` | You ran the unfinished starter | Complete `format_record` |
| `cmake` cannot find `CMakeLists.txt` | The terminal is in the wrong folder | `Set-Location "$HOME/code101/cpp301/lesson08"` (or `cd`) |

## Best practice
Make the guidelines checkable: start with a short list of checks you can explain, gate new code, baseline old code, pin the tool versions, and fuzz every parser of untrusted input. Source: [C++ Core Guidelines, introduction](https://isocpp.github.io/CppCoreGuidelines/CppCoreGuidelines#in-introduction) and its [Enforcement section](https://isocpp.github.io/CppCoreGuidelines/CppCoreGuidelines#inforce-enforcement) and [clang-tidy documentation](https://clang.llvm.org/extra/clang-tidy/); hardening: [OpenSSF Compiler Options Hardening Guide for C and C++](https://best.openssf.org/Compiler-Hardening-Guides/Compiler-Options-Hardening-Guide-for-C-and-C++.html); fuzzing: [LLVM libFuzzer](https://llvm.org/docs/LibFuzzer.html); Microsoft: [Use the C++ Core Guidelines checkers](https://learn.microsoft.com/en-us/cpp/code-quality/using-the-cpp-core-guidelines-checkers) and [`/fsanitize`](https://learn.microsoft.com/en-us/cpp/build/reference/fsanitize); [SEI CERT C++ Coding Standard](https://wiki.sei.cmu.edu/confluence/display/cplusplus).

## Going further
- The sanitizer lessons: [C++ 201 lesson 08](../../201-hero-to-super-hero/phase-2-tools-and-quality/08-unit-tests-and-sanitizers.md) and [C 201 lesson 06](../../../c/201-hero-to-super-hero/phase-2-safety-and-tools/06-sanitizers-and-valgrind.md); the capstone ran the MSVC AddressSanitizer and `/analyze` on the whole desktop client: [desktop-cpp phase 5](../../../../capstones/desktop-cpp/tutorials/phase-5-ship/05-hardening-and-packaging.md).
- The [clang-tidy check list](https://clang.llvm.org/extra/clang-tidy/checks/list.html) and the `cppcoreguidelines-*` aliases; `run-clang-tidy` and `clang-tidy-diff.py` for parallel and changed-lines runs.
- Fuzzing structured input with libFuzzer's `-dict=` option and a seed corpus; OSS-Fuzz for open-source projects.

## Summary
- You wrote a `.clang-tidy` file from Core Guidelines checks and gated one target while only reporting on another.
- You explained each hardening flag and what it does not stop.
- You wrote two libFuzzer targets, one with an oracle, and described how they would find the legacy overflow.
- You designed a CI policy: gate new code, baseline old code, pin versions.

## Next lesson
[09. Packaging and the production review](09-packaging-and-the-production-review.md): install and export a library with CMake, package it, version it, and finish the level with a checklist review of a whole code base.

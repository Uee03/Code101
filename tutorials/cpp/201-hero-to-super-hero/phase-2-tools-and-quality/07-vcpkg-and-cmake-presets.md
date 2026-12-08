---
track: cpp
level: 201
phase: 2
phase_name: tools-and-quality
lesson: "07"
title: "Dependencies and CMake presets with vcpkg"
time: 80 min
prerequisites: [cpp-101, cpp-201-06]
versions: { cmake: "3.28 or newer", cxx: "C++20", git: "any recent release", ninja: "any recent release (Linux and macOS only)", vcpkg: "a clone containing commit 9eec002df1cd109f8f104cd966a763daf9751489", vcpkg-baseline: "9eec002df1cd109f8f104cd966a763daf9751489 (release 2026.10.16)", nlohmann-json: "3.12.0 (at the baseline)", tl-expected: "1.3.1 (at the baseline)" }
verified: 2026-12-06 on Windows 11, MSVC 19.52, CMake 4.3.1
source: source/cpp/201-hero-to-super-hero/phase-2-tools-and-quality/07-vcpkg-and-cmake-presets/
assets: []
---

# 07. Dependencies and CMake presets with vcpkg


## What you will be able to do
By the end of this lesson you will be able to:
- install vcpkg once and describe a project's libraries in a `vcpkg.json` manifest with a pinned baseline;
- write `CMakePresets.json` so that "configure, build" is one short command on Windows, Linux and macOS;
- split a program into a library target and an executable target and link a third-party library to it;
- explain when you would pick vcpkg, Conan, `FetchContent` or system packages.

## Recap
1. In lesson 06, what does `tl::expected` give you in C++20?
   <details><summary>Answer</summary>The interface of C++23 <code>std::expected</code> as a library, so error-returning code does not need the newer standard.</details>
2. In 101 lesson 12, which CMake command lists the `.cpp` files of a program?
   <details><summary>Answer</summary><code>add_executable(name file.cpp ...)</code>.</details>
3. In lesson 04, why do template definitions go in headers?
   <details><summary>Answer</summary>The compiler needs the definition wherever it instantiates the template. (Header-only libraries such as nlohmann-json rely on this.)</details>

## Why it matters
A kitchen that cooks from a recipe card can be reproduced in any kitchen; a kitchen that says "use whatever flour you have" cannot. C++ has no official package manager, so for years a "dependency" meant a ZIP file somebody copied into the project, or whatever the operating system had installed. **vcpkg** (Microsoft, open source) builds libraries from source, from a list in your project, on every operating system. A **manifest** (`vcpkg.json`) is that list, and a **baseline** pins the whole catalogue to one commit so that the build is the same next year. **CMake presets** (`CMakePresets.json`) then store the long configure options so that `cmake --preset windows` replaces a paragraph of flags. The [desktop capstone](../../../../capstones/desktop-cpp/tutorials/phase-1-setup/01-setup-and-window.md) uses exactly this setup; lessons 08 to 11 reuse it.

## What you will build
A small "config reader": it parses configuration text as JSON with `nlohmann-json`, returns `tl::expected<Config, Error>` and prints five results. The program is split in a library (`config_core`) and an executable (`config_reader`), which lesson 08 reuses for tests.

## Before you start
- Recommended: lessons 01 to 06 and C++ 101 lesson 01.
- Tools. New in this lesson: **Git**, **vcpkg** and, on Linux and macOS, **Ninja**. The compiler and CMake are the ones from [C++ 101 lesson 01](../../101-zero-to-hero/phase-1-foundations/01-hello-cpp.md#step-2-install-a-compiler-and-cmake). Step 1 installs what is missing and checks it.

| Tool | Version | Why you need it | Check (new terminal) | Expected output |
|---|---|---|---|---|
| C++20 compiler | Visual Studio 2022 or 2026 Build Tools with the workload "Desktop development with C++" and the **English** language pack (vcpkg needs it); macOS Xcode command line tools; Linux GCC 11+ or Clang 14+ | Builds the libraries and your code | Windows: the `vswhere` command of 101 lesson 01 Step 3; macOS `clang++ --version`; Linux `g++ --version` | As in 101 lesson 01 Step 3 |
| CMake | 3.28 or newer | Runs the configure and build steps and reads the presets | `cmake --version` | `cmake version 3.28.x` or higher |
| Git | any recent release | vcpkg is installed by cloning its repository, and it needs the history | `git --version` | `git version 2.x.x` |
| Ninja (Linux and macOS only) | any recent release | The build program behind the `Ninja Multi-Config` presets; Windows uses Visual Studio instead | `ninja --version` | A version number such as `1.11.1` |
| vcpkg | a clone that contains the baseline commit `9eec002df1cd109f8f104cd966a763daf9751489` (release 2026.10.16) | Downloads and builds `nlohmann-json` 3.12.0 and `tl-expected` 1.3.1 (and later SQLite, SDL3, Dear ImGui, Catch2) from source | `vcpkg version` (Step 1) | A first line starting `vcpkg package management program version` |

  Install commands for what is missing (run in a normal terminal, then close it and open a new one): **Windows PowerShell:** `winget install --id Kitware.CMake -e` and `winget install --id Git.Git -e`; **macOS:** `xcode-select --install`, then `brew install cmake ninja git` ([Homebrew](https://brew.sh)); **Ubuntu or Debian:** `sudo apt install build-essential cmake ninja-build pkg-config curl zip unzip tar git` (Ubuntu 22.04 ships CMake 3.22; take a newer one from https://cmake.org/download/ or `sudo snap install cmake --classic`). Download pages: https://cmake.org/download/, https://git-scm.com/downloads, https://github.com/microsoft/vcpkg. The English language pack: Start menu, **Visual Studio Installer**, **Modify**, tab **Language packs**, tick **English**, **Modify**.
- Time: 80 minutes. The first configure downloads and builds the two libraries (small ones, a few minutes); later builds are fast.
- Versions: the baseline in this lesson is the vcpkg release `2026.10.16` (commit `9eec002df1cd109f8f104cd966a763daf9751489`), the same one as the [desktop capstone](../../../../capstones/desktop-cpp/VERSIONS.md). The library versions are the ones the baseline selects; vcpkg prints them when it installs. Read from the baseline commit's port files: nlohmann-json 3.12.0 and tl-expected 1.3.1.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/cpp/201-hero-to-super-hero/phase-2-tools-and-quality/07-vcpkg-and-cmake-presets/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).

## Steps

### Step 1. Check your tools, then install vcpkg once
1. Open a terminal (**Windows:** PowerShell; **macOS/Linux:** Terminal) and check what you already have (macOS and Linux: also `ninja --version`):

   **File: terminal (not a saved file)**
   ```text
   cmake --version
   git --version
   ```
   What you see: `cmake version 3.28.x` or higher and `git version 2.x.x`. If a command is not found, install the tool with the commands under the table above, close the terminal, open a new one and check again.
2. vcpkg lives in one folder in your home directory and is shared by all your projects. Look for an existing one. **Windows PowerShell:** `echo $env:VCPKG_ROOT`; **macOS/Linux:** `echo "$VCPKG_ROOT"`. If it prints a folder and you did the [desktop capstone](../../../../capstones/desktop-cpp/README.md) or installed vcpkg yourself with `git clone`, run the baseline check in item 4 against that folder and skip item 3 when it prints `commit`. If it prints nothing, or the folder came bundled with Visual Studio (it has no Git history), do item 3.
3. Install vcpkg in `$HOME/vcpkg`. This downloads a few hundred megabytes and takes a few minutes. Setting `VCPKG_ROOT` for your user replaces any other value.

   **Windows PowerShell**

   **File: terminal (not a saved file)**
   ```powershell
   git clone https://github.com/microsoft/vcpkg.git "$HOME\vcpkg"
   & "$HOME\vcpkg\bootstrap-vcpkg.bat" -disableMetrics
   [Environment]::SetEnvironmentVariable('VCPKG_ROOT', "$HOME\vcpkg", 'User')
   ```

   **Linux (bash)**

   **File: terminal (not a saved file)**
   ```bash
   git clone https://github.com/microsoft/vcpkg.git "$HOME/vcpkg"
   "$HOME/vcpkg/bootstrap-vcpkg.sh" -disableMetrics
   echo 'export VCPKG_ROOT="$HOME/vcpkg"' >> ~/.bashrc
   ```

   **macOS (zsh, the default shell)**

   **File: terminal (not a saved file)**
   ```bash
   git clone https://github.com/microsoft/vcpkg.git "$HOME/vcpkg"
   "$HOME/vcpkg/bootstrap-vcpkg.sh" -disableMetrics
   echo 'export VCPKG_ROOT="$HOME/vcpkg"' >> ~/.zshrc
   ```
   Line by line: `git clone` downloads vcpkg itself (use a full clone, not a shallow one: the baseline below is a commit id that must exist in your copy). The bootstrap script builds the small `vcpkg` program (it ends with a line saying the executable was created; typical text) and `-disableMetrics` turns off usage statistics. The last line sets the environment variable `VCPKG_ROOT`, which the presets read (on Windows it is stored for your user; on Linux and macOS it is added to the file your shell reads at start: `~/.bashrc` for bash, `~/.zshrc` for zsh). **Close the terminal and open a new one.**
4. Check vcpkg in the new terminal. **Windows PowerShell:**

   **File: terminal (not a saved file)**
   ```powershell
   echo $env:VCPKG_ROOT
   & "$env:VCPKG_ROOT\vcpkg.exe" version
   git -C "$env:VCPKG_ROOT" cat-file -t 9eec002df1cd109f8f104cd966a763daf9751489
   ```
   **macOS and Linux:**

   **File: terminal (not a saved file)**
   ```bash
   echo "$VCPKG_ROOT"
   "$VCPKG_ROOT/vcpkg" version
   git -C "$VCPKG_ROOT" cat-file -t 9eec002df1cd109f8f104cd966a763daf9751489
   ```
   What you see: the folder of your vcpkg clone; a first line starting `vcpkg package management program version`; and the word `commit`. If the last command prints `fatal: Not a valid object name` or `Not a git repository`, your clone is too old or has no history: run `git -C "$HOME/vcpkg" pull` (clone from item 3 if there is no clone).

### Step 2. Create the project folder
**File: terminal (not a saved file), Windows PowerShell**
```powershell
New-Item -ItemType Directory -Force -Path "$HOME/code101/cpp201/lesson07/src/config" | Out-Null
Set-Location "$HOME/code101/cpp201/lesson07"
```

**File: terminal (not a saved file), macOS/Linux**
```bash
mkdir -p "$HOME/code101/cpp201/lesson07/src/config"
cd "$HOME/code101/cpp201/lesson07"
```
Open only `lesson07` in VS Code (**File > Open Folder**, choose `lesson07`, then **Terminal > New Terminal**). From here on, create each file below in that folder (in the Explorer, hover over the folder name and choose **New File**), paste its text and save it.

### Step 3. List the dependencies in `vcpkg.json`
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
  ]
}
```
`name` must be lower case. `builtin-baseline` is a commit of the vcpkg repository; it fixes the version of **every** package, so you do not write version numbers yourself. To update later, replace it with a newer release's commit id and rebuild. `dependencies` lists the packages by their vcpkg names: `nlohmann-json` is a header-only JSON library, `tl-expected` is `tl::expected`. To force one library to an older version while the rest follow the baseline, add an `overrides` entry (see the vcpkg manifest reference); we do not need it here.

### Step 4. Write `CMakeLists.txt`
**File: `CMakeLists.txt`**
```cmake
cmake_minimum_required(VERSION 3.28)
project(config_reader VERSION 0.1.0 LANGUAGES CXX)

set(CMAKE_CXX_STANDARD 20)
set(CMAKE_CXX_STANDARD_REQUIRED ON)
set(CMAKE_CXX_EXTENSIONS OFF)
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")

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
```
Line by line: the first four `set` lines ask for C++20 as a requirement with no compiler extensions; `CMAKE_RUNTIME_OUTPUT_DIRECTORY` puts programs in `build/<preset>/out` (the `$<1:out>` trick keeps Visual Studio from adding a `Debug` folder, as in 101). `find_package(... CONFIG REQUIRED)` asks vcpkg's toolchain for each library; the `CONFIG` form uses the library's own CMake package file, and `REQUIRED` stops the configure if it is missing. `warnings` is an *interface library*: it holds only compile options (`/W4 /permissive- /utf-8` for MSVC, `-Wall -Wextra -Wpedantic` elsewhere), which any target that links it receives. The options sit inside quotes and are separated by semicolons because CMake splits an unquoted argument at every space, which would cut the generator expression `$<...>` in pieces. `config_core` is a *static library* made from one `.cpp`; `PUBLIC` include directory `src` and `PUBLIC` links mean that whoever links `config_core` also gets the `src` folder, the warnings and the two libraries. `config_reader` is the executable; it needs only `config_core`. Targets and `target_link_libraries` are the modern CMake way: dependencies travel with the target, not through global variables.

### Step 5. Write `CMakePresets.json`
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
  ]
}
```
`version: 6` is the presets file format (CMake 3.25 and newer read it). `base` is hidden and shared: the build folder `build/<preset name>` and the vcpkg *toolchain file*, which teaches CMake to run vcpkg during configure. The three OS presets each check `hostSystemName` in a `condition`, so only the preset for your machine is offered. `VCPKG_TARGET_TRIPLET` chooses how vcpkg builds libraries: `x64-windows-static-md` links libraries statically and the C++ runtime dynamically (no extra DLLs next to the program); `x64-linux` and `arm64-osx` are static by default. On Intel macOS use `x64-osx`, and on an ARM64 Linux machine `arm64-linux`. Windows uses the default Visual Studio generator; Linux and macOS use Ninja Multi-Config, where one build folder holds Debug and Release, selected by the build presets. Personal changes belong in `CMakeUserPresets.json`, which is ignored by Git (next step).

### Step 6. Write `.gitignore`
**File: `.gitignore`**
```text
build/
vcpkg_installed/
CMakeUserPresets.json
*.log
.vs/
.idea/
.cache/
```
`build/` holds the build and, in manifest mode, the built libraries. `vcpkg_installed/` would appear next to `vcpkg.json` only if you ran `vcpkg install` by hand. Both are generated and never committed.

### Step 7. Write the library
**File: `src/config/Config.hpp`**
```cpp
#pragma once

#include <tl/expected.hpp>

#include <string>
#include <string_view>

namespace cfg {

enum class ErrorKind { Syntax, MissingField, WrongType, OutOfRange };

struct Error {
    ErrorKind kind;
    std::string detail;
};

// tl::expected has the interface of C++23 std::expected and works with C++20.
template <class T>
using Result = tl::expected<T, Error>;

struct Config {
    std::string name;
    int port{8080};
    bool debug{false};
};

[[nodiscard]] Result<Config> parseConfig(std::string_view text);

[[nodiscard]] std::string_view toString(ErrorKind kind) noexcept;

}  // namespace cfg
```
`[[nodiscard]]` makes the compiler warn when a caller ignores the result, which for an error-returning function is almost always a bug. `Result<T>` is an *alias template*: `Result<Config>` means `tl::expected<Config, Error>`. When your compiler has `std::expected`, only this alias changes.

**File: `src/config/Config.cpp`**
```cpp
#include "config/Config.hpp"

#include <nlohmann/json.hpp>

#include <utility>

namespace cfg {
namespace {

tl::unexpected<Error> fail(ErrorKind kind, std::string detail) {
    return tl::make_unexpected(Error{kind, std::move(detail)});
}

}  // namespace

std::string_view toString(ErrorKind kind) noexcept {
    switch (kind) {
        case ErrorKind::Syntax:
            return "syntax";
        case ErrorKind::MissingField:
            return "missing field";
        case ErrorKind::WrongType:
            return "wrong type";
        case ErrorKind::OutOfRange:
            return "out of range";
    }
    return "unknown";
}

Result<Config> parseConfig(std::string_view text) {
    const auto json = nlohmann::json::parse(text.data(), text.data() + text.size(), nullptr, false);
    if (json.is_discarded() || !json.is_object()) {
        return fail(ErrorKind::Syntax, "the text is not a JSON object");
    }

    Config config;

    const auto name = json.find("name");
    if (name == json.end()) {
        return fail(ErrorKind::MissingField, "name");
    }
    if (!name->is_string()) {
        return fail(ErrorKind::WrongType, "name must be a string");
    }
    config.name = name->get<std::string>();

    if (const auto port = json.find("port"); port != json.end()) {
        if (!port->is_number_integer()) {
            return fail(ErrorKind::WrongType, "port must be a whole number");
        }
        const auto value = port->get<long long>();
        if (value < 1 || value > 65535) {
            return fail(ErrorKind::OutOfRange, "port must be 1 to 65535");
        }
        config.port = static_cast<int>(value);
    }

    if (const auto debug = json.find("debug"); debug != json.end()) {
        if (!debug->is_boolean()) {
            return fail(ErrorKind::WrongType, "debug must be true or false");
        }
        config.debug = debug->get<bool>();
    }
    return config;
}

}  // namespace cfg
```
`nlohmann::json::parse(first, last, callback, allow_exceptions)` with `allow_exceptions` set to `false` returns a special "discarded" value for bad text instead of throwing, which fits the "expected failure, returned error" rule of lesson 06. Each field is checked for presence and type before it is read with `get<T>()`, so no input can make the program throw. The anonymous namespace holds `fail`, a helper private to this file.

### Step 8. Write the program
**File: `src/main.cpp`**
```cpp
#include "config/Config.hpp"

#include <iostream>
#include <string_view>

int main() {
    constexpr std::string_view inputs[] = {
        R"({"name": "notes", "port": 9000, "debug": true})",
        R"({"name": "demo"})",
        R"({"port": 80})",
        R"({"name": "x", "port": 70000})",
        "not json",
    };
    for (const std::string_view text : inputs) {
        const auto result = cfg::parseConfig(text);
        if (result) {
            std::cout << "ok: " << result->name << " port=" << result->port << (result->debug ? " debug" : "") << '\n';
        } else {
            std::cout << "error: " << cfg::toString(result.error().kind) << ": " << result.error().detail << '\n';
        }
    }
}
```
`R"(...)"` is a *raw string literal*: backslashes and quotes need no escaping, which keeps JSON readable. The text comes from the program itself so the lesson needs no file paths; a real program reads a file and checks its size first.

**Predict before you run:** which of the five inputs succeed? For the failures, which `ErrorKind` do you expect?

## Run it
Use the commands for your system, in `lesson07`. The first configure prints a lot of vcpkg output and takes a few minutes; do not interrupt it. The `Release` and `Debug` words in the build presets are the build configurations; `Debug` is used throughout the course.

**Windows PowerShell**

**File: terminal (not a saved file)**
```text
cmake --preset windows
cmake --build --preset windows-debug
.\build\windows\out\config_reader.exe
```

**Linux**

**File: terminal (not a saved file)**
```text
cmake --preset linux
cmake --build --preset linux-debug
./build/linux/out/config_reader
```

**macOS**

**File: terminal (not a saved file)**
```text
cmake --preset macos
cmake --build --preset macos-debug
./build/macos/out/config_reader
```
What you see during `cmake --preset ...` (typical, not exact): vcpkg lines such as "Running vcpkg install", a list of packages to build (`nlohmann-json`, `tl-expected` and two small helper ports; the versions appear as `nlohmann-json:<triplet>@3.12.0` and `tl-expected:<triplet>@1.3.1`), then CMake's `-- Configuring done` and `-- Generating done`. The build command ends without a line containing `error`. Expected program output:

**File: terminal output (program output only, not a saved file)**
```text
ok: notes port=9000 debug
ok: demo port=8080
error: missing field: name
error: out of range: port must be 1 to 65535
error: syntax: the text is not a JSON object
```

## How it works
1. **Manifest mode.** When CMake runs with the vcpkg toolchain file and finds a `vcpkg.json` next to `CMakeLists.txt`, it runs `vcpkg install` for you during configure and puts the results in a `vcpkg_installed` folder inside the build folder (for example `build/windows/vcpkg_installed`). Nothing is installed system-wide, so two projects can use different versions of the same library.
2. **Baseline and reproducibility.** `builtin-baseline` pins the catalogue. vcpkg also checks the SHA-512 hash of every source archive it downloads against the port file, which protects against a swapped download. It does not protect against a malicious change *you* accept when moving the baseline: read the changes of the libraries you rely on when you update, and update on purpose, not by accident.
3. **Triplets.** A triplet names the CPU, the operating system and how libraries are linked. Changing it rebuilds every dependency, so decide once per project.
4. **Presets.** `cmake --preset windows` is the same as a long `cmake -S . -B build/windows -DCMAKE_TOOLCHAIN_FILE=... -DVCPKG_TARGET_TRIPLET=...`. Presets make that command a repository file, so a colleague, a CI machine and you build identically, and your editor (VS Code's CMake Tools, Visual Studio, CLion) can read the same file.
5. **Library plus executable.** Everything that is not `main` lives in `config_core`. Lesson 08 links the same library into a test program, and lesson 11 into a desktop app. Separating "logic" from "entry point" is the single most useful habit for testable C++.
6. **Result of the parse.** Missing `port` keeps the default `8080` of the struct; `70000` is syntactically valid JSON but outside the allowed range, so it is `OutOfRange`, and `not json` cannot be parsed at all, so it is `Syntax`.

**Why this, not that**

| Option | Strength | Weakness | Pick it when |
|---|---|---|---|
| vcpkg manifest | Builds from source on every OS, one pinned baseline, CMake toolchain integration | Slow first build; the catalogue's versions move together | Cross-platform apps (this course) |
| Conan 2 | Binary packages, custom profiles, strong version solver | A second tool and recipe system to learn (`conanfile.txt`, `conan install`) | Big organisations with an internal package server, or CI that reuses binaries |
| CMake `FetchContent` | No extra tool; fetches a Git tag at configure time | Rebuilds the dependency inside your build every time; no binary reuse; the network at configure time | One or two small libraries |
| System packages (`apt`, `brew`) | Fast, small | Different versions on each machine; not on Windows | Linux-only tools you deploy with your distribution |

```mermaid
flowchart LR
    M["vcpkg.json (dependencies + baseline)"] --> V["vcpkg install (run by CMake)"]
    P["CMakePresets.json (toolchain, triplet)"] --> C["cmake --preset windows"]
    C --> V
    V --> I["vcpkg_installed (libraries)"]
    I --> F["find_package(... CONFIG REQUIRED)"]
    F --> T["targets: nlohmann_json::nlohmann_json, tl::expected"]
    T --> L["config_core (library)"] --> E["config_reader (executable)"]
```

## Try it

**Rung 1, guided.** This exercise is an *overlay*: it changes one file. Make your working copy `try07` of the finished project (without the build output). **Windows PowerShell:**

**File: terminal (not a saved file)**
```powershell
Set-Location "$HOME/code101/cpp201"
Copy-Item -Recurse lesson07 try07
Remove-Item -Recurse -Force try07/build, try07/vcpkg_installed -ErrorAction SilentlyContinue
Set-Location try07
```
**macOS/Linux:**

**File: terminal (not a saved file)**
```bash
cd "$HOME/code101/cpp201"
cp -r lesson07 try07
rm -rf try07/build try07/vcpkg_installed
cd try07
```
(With the source pack you may copy `code` instead of `lesson07` and then copy `exercise/starter/src/main.cpp` over `try07/src/main.cpp`.) Without the pack, replace the content of `try07/src/main.cpp` with the starter below and save it. In the starter, `describe` must return the text `<name>@<port>`, with ` [debug]` appended when `debug` is on.

**File: `try07/src/main.cpp (starter)`**
```cpp
#include "config/Config.hpp"

#include <iostream>
#include <string>
#include <string_view>

namespace {

// TODO: return "<name>@<port>" and, when debug is on, add " [debug]" at the end.
// Examples: "notes@9000 [debug]" and "demo@8080".
std::string describe(const cfg::Config& config) {
    (void)config;
    return {};
}

}  // namespace

int main() {
    constexpr std::string_view inputs[] = {
        R"({"name": "notes", "port": 9000, "debug": true})",
        R"({"name": "demo"})",
        R"({"port": 80})",
        "not json",
    };
    for (const std::string_view text : inputs) {
        const auto result = cfg::parseConfig(text);
        if (result) {
            std::cout << "ok: " << describe(*result) << '\n';
        } else {
            std::cout << "error: " << cfg::toString(result.error().kind) << ": " << result.error().detail << '\n';
        }
    }
}
```
Build in `try07` with your preset (`cmake --preset windows`, `cmake --build --preset windows-debug`, then run `.\build\windows\out\config_reader.exe`; Linux and macOS as in Run it). Expected output after you finish:

**File: terminal output (program output only, not a saved file)**
```text
ok: notes@9000 [debug]
ok: demo@8080
error: missing field: name
error: syntax: the text is not a JSON object
```
Before your change the two `ok:` lines are empty after the colon.

**Rung 2, change (tooling).** Add the logging library `spdlog` (vcpkg port name `spdlog`). Three edits in your copy: add `"spdlog"` to `dependencies` in `vcpkg.json`; in `CMakeLists.txt` add `find_package(spdlog CONFIG REQUIRED)` after the other two `find_package` lines and add `spdlog::spdlog` to the `target_link_libraries(config_core PUBLIC ...)` list; in `src/main.cpp` add `#include <spdlog/spdlog.h>` and print each error with `spdlog::warn("{}: {}", cfg::toString(result.error().kind), result.error().detail);` instead of `std::cout`. Run the configure preset again (vcpkg builds `spdlog` and its helper `fmt`) and build. Expected: the three error lines now come from spdlog and carry a time stamp and `[warning]` (the exact layout is spdlog's default); the two `ok:` lines are unchanged.

**Rung 3, stretch (optional).** Add a second preset, `windows-ninja` or `linux-clang`, in `CMakeUserPresets.json` that selects another compiler. Write down which files you changed and which you did not need to touch.

<details><summary>Solution (Rung 1)</summary>

**File: `try07/src/main.cpp (solution, the describe function)`**
```cpp
std::string describe(const cfg::Config& config) {
    std::string text = config.name + "@" + std::to_string(config.port);
    if (config.debug) {
        text += " [debug]";
    }
    return text;
}
```
The rest of the file is unchanged; the finished overlay is in `exercise/solution/src/main.cpp`.

</details>

## Check yourself
1. What does `builtin-baseline` do, and why is it better than writing a version for each package?
   <details><summary>Answer</summary>It pins the whole vcpkg catalogue to one commit, so all libraries are versions that were built and tested together, and the build is reproducible.</details>
2. What is the difference between `PUBLIC` and `PRIVATE` in `target_link_libraries`?
   <details><summary>Answer</summary><code>PUBLIC</code> dependencies also apply to anything that links the target; <code>PRIVATE</code> ones are used only to build the target itself.</details>
3. Predict: what happens if `VCPKG_ROOT` is not set when you run `cmake --preset windows`?
   <details><summary>Answer</summary>CMake cannot find the toolchain file and stops at configure (typically with a message that the toolchain file does not exist).</details>
4. Why does `parseConfig` return `std::unexpected` instead of throwing for `70000`?
   <details><summary>Answer</summary>Bad configuration text is an expected failure at the program's edge (lesson 06): the caller can show the reason and continue.</details>

## Common mistakes
The messages are typical; exact wording depends on your tools.

| Symptom or error text | Cause | Fix |
|---|---|---|
| CMake: `Could not find toolchain file: /scripts/buildsystems/vcpkg.cmake` (path starts with nothing) | `VCPKG_ROOT` is not set in this terminal | Set it (Step 1) and open a new terminal |
| `Could not use disabled preset "linux"` or `No such configure preset` (typical) | The preset's `condition` is for another operating system | Use the preset for your system |
| vcpkg: `... builtin-baseline ... was not found` / "could not find the baseline commit" | Your vcpkg clone is shallow or very old | `git -C "$HOME/vcpkg" pull` and use a full clone |
| `Could not find a package configuration file provided by "tl-expected"` | The package name in `vcpkg.json` and `find_package` differ, or the configure was run without the preset | Names are `tl-expected` for both; run `cmake --preset <name>` |
| Linux: `CMake Error: Could not find CMAKE_MAKE_PROGRAM` / Ninja not found | Ninja is not installed | Install `ninja-build` (or `brew install ninja`) |
| Windows: `No CMAKE_CXX_COMPILER could be found` | The Visual Studio C++ workload is missing | Re-run the Visual Studio installer and add "Desktop development with C++" |
| Nothing happens for minutes | The first configure builds the dependencies | Wait; later runs reuse the result |

## Best practice
Pin your dependencies (manifest plus baseline), keep build options in presets under version control, and put project logic in libraries that executables and tests link. Source: vcpkg documentation, "Versioning" https://learn.microsoft.com/en-us/vcpkg/users/versioning and CMake documentation, cmake-presets(7) https://cmake.org/cmake/help/latest/manual/cmake-presets.7.html

## Going further
- vcpkg manifest reference: https://learn.microsoft.com/en-us/vcpkg/reference/vcpkg-json
- vcpkg with CMake presets: https://learn.microsoft.com/en-us/vcpkg/users/buildsystems/cmake-integration
- Conan 2 tutorial for comparison: https://docs.conan.io/2/tutorial.html
- The capstone's full `vcpkg.json`, presets and `CMakeLists.txt`: [desktop-cpp chapter 01](../../../../capstones/desktop-cpp/tutorials/phase-1-setup/01-setup-and-window.md).

## Summary
- You installed vcpkg and described the project's libraries in a manifest with a pinned baseline.
- You wrote presets so that configure and build are one command per operating system.
- You split the program into a library and an executable and linked `nlohmann_json` and `tl::expected` through targets.
- You compared vcpkg, Conan, `FetchContent` and system packages.

## Next lesson
[08. Unit tests and sanitizers](08-unit-tests-and-sanitizers.md): test the config library with Catch2 and run it under AddressSanitizer and UndefinedBehaviorSanitizer.

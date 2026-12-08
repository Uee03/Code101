---
track: cpp
level: 301
phase: 3
phase_name: interop-and-production
lesson: "09"
title: "Packaging, supply chain and the production review"
time: 120 min (two sittings, break after Run it)
prerequisites: [cpp-201-07, cpp-301-07, cpp-301-08]
versions: { cmake: "3.28 or newer", cxx: "C++20", cpack: "ZIP generator (ships with CMake)" }
verified: 2026-12-06 on Windows 11, MSVC 19.52, CMake 4.3.1 (run by the maintainer)
source: source/cpp/301-super-hero-to-legendary/phase-3-interop-and-production/09-packaging-and-the-production-review/
assets: []
---

# 09. Packaging, supply chain and the production review


## What you will be able to do
By the end of this lesson you will be able to:
- install and export a CMake library so that another project finds it with `find_package`, with a version check;
- build a ZIP package with CPack and choose the right kind of installer for a platform;
- state what makes a build reproducible and which supply-chain controls (pinning, checksums, SBOM, signing) a release needs;
- review a code base against a production checklist built from the whole level, and name the design rules that keep a large code base buildable (layers, include hygiene, build time, ownership conventions, API and ABI evolution).

## Recap
1. From C++ 201 lesson 07: what does the vcpkg `builtin-baseline` pin?
   <details><summary>Answer</summary>A commit of the vcpkg catalogue, which fixes the version of every package the manifest can pick.</details>
2. From lesson 07: why can a static library with a `std::map` member in its header not be replaced by a newer shared library without rebuilding the callers?
   <details><summary>Answer</summary>The class layout is part of the ABI; callers compiled it into their code. Changing a member changes sizes and offsets.</details>
3. From lesson 08: what is the gating strategy for static analysis in an old code base?
   <details><summary>Answer</summary>Make new and changed code clean, record old findings as a baseline and reduce it on a schedule, pin the tool version.</details>

## Why it matters
A product on a shop shelf has a box, a label with a version, instructions, a seal and a lot number, and someone can trace it back to the factory. A library or program leaves your computer the same way: the *package* is the box, the *version* is the label, `find_package` is the instructions, a *checksum or signature* is the seal, and a *reproducible build* is the lot number that lets another person rebuild it and get the same bits. This lesson ends the level by teaching these steps, then by turning everything of lessons 01 to 08 into a checklist you can use on a real code base. The last exercise is a review.

## What you will build
A small library `ledger` (account balances in cents) with install and export rules, a version header generated from the single `project(... VERSION ...)` line, `LedgerConfig.cmake` and `LedgerConfigVersion.cmake`, a ZIP package made by CPack, and a separate project `consumer` that finds the installed library and prints four lines. The exercise is a code review of a deliberately flawed program.

## Before you start
- **Folder:** `$HOME/code101/cpp301/lesson09` (Step 1 creates it, with the subfolders `include/ledger`, `src`, `cmake` and `consumer`).
- **Lessons first (recommended):** C++ 201 lesson 07 (CMake and vcpkg basics) and lessons 07 and 08 of this level.
- **Time:** 120 minutes, in two sittings. Break after "Run it".
- **Tools.** The compiler and CMake are the ones of [lesson 01](../phase-1-advanced-language/01-compile-time-programming.md#before-you-start). **New in this lesson: `cmake --install` and CPack with the ZIP generator.** Both ship inside CMake; nothing else is installed.

| Tool | Version this lesson uses | Why | Install if missing | Check | Expected result |
|---|---|---|---|---|---|
| C++20 compiler | Course machine: MSVC 19.52. Minimum: Visual Studio 2022, GCC 11, Clang 14 | Builds `ledger` and the consumer | See lesson 01 | Windows: **Developer PowerShell for VS**, then `cl`; Linux: `g++ --version`; macOS: `clang++ --version` | Windows: `Microsoft (R) C/C++ Optimizing Compiler Version 19.xx` (typical); Linux: GCC major version 11 or higher |
| CMake | Course machine: 4.3.1. Minimum: 3.28 | Configures, builds, installs and exports | See lesson 01 | `cmake --version` | `cmake version 3.28.x` or higher |
| CPack (ZIP generator) | comes with CMake, same version | Makes the ZIP package | Installed with CMake | `cpack --version` | `cpack version 3.28.x` or higher |

  Optional tools that "How it works" names but no step uses (install only when you need them; none was run by the author): Graphviz `dot` (draws `cmake --graphviz` output; Windows `winget install --id Graphviz.Graphviz -e`, macOS `brew install graphviz`, Linux `sudo apt install graphviz`; check `dot -V`), `ccache` (compiler cache; macOS `brew install ccache`, Linux `sudo apt install ccache`, Windows: https://ccache.dev/download.html; check `ccache --version`), Include What You Use (macOS `brew install include-what-you-use`, Linux `sudo apt install iwyu`; check `include-what-you-use --version`) and C++ Build Insights `vcperf` (Windows: https://github.com/microsoft/vcperf; check `vcperf /?`). Installer generators (NSIS, WiX, DEB, RPM) are only named, not used. The hash commands `Get-FileHash` (PowerShell) and `sha256sum` (Linux) are built in. Linux and macOS commands are shown and marked "not run on this OS".
- **Source pack (optional):** every file is shown in full in this lesson. The finished code, the exercise starter and the solution are in the course repository https://github.com/Uee03/Code101 under `source/cpp/301-super-hero-to-legendary/phase-3-interop-and-production/09-packaging-and-the-production-review/` (on that page choose **Code, Download ZIP**, or run `git clone https://github.com/Uee03/Code101.git`).

## Steps

### Step 1. Create the folders
**File: terminal (not a saved file), Windows PowerShell**
```powershell
New-Item -ItemType Directory -Force -Path "$HOME/code101/cpp301/lesson09/include/ledger", "$HOME/code101/cpp301/lesson09/src", "$HOME/code101/cpp301/lesson09/cmake", "$HOME/code101/cpp301/lesson09/consumer" | Out-Null
Set-Location "$HOME/code101/cpp301/lesson09"
```

**File: terminal (not a saved file), macOS/Linux**
```bash
mkdir -p "$HOME/code101/cpp301/lesson09/include/ledger" "$HOME/code101/cpp301/lesson09/src" "$HOME/code101/cpp301/lesson09/cmake" "$HOME/code101/cpp301/lesson09/consumer"
cd "$HOME/code101/cpp301/lesson09"
```
Open only the `lesson09` folder in VS Code (**File > Open Folder...**). What you see: no output; `Get-Location` (PowerShell) or `pwd` prints a path ending in `cpp301/lesson09`.

### Step 2. The version template
The version number lives in **one** place, the `project()` line of `CMakeLists.txt`. This template turns it into a header. Create the file `cmake/version.hpp.in` (the `cmake` folder of Step 1), paste the content below and save it.

**File: `cmake/version.hpp.in`**
```text
#pragma once

#define LEDGER_VERSION_MAJOR @PROJECT_VERSION_MAJOR@
#define LEDGER_VERSION_MINOR @PROJECT_VERSION_MINOR@
#define LEDGER_VERSION_PATCH @PROJECT_VERSION_PATCH@
#define LEDGER_VERSION_STRING "@PROJECT_VERSION@"
```
`configure_file` replaces every `@NAME@` with the value of the CMake variable `NAME` and writes the result as `version.hpp`.

### Step 3. The public header and the source
Create the two files `include/ledger/ledger.hpp` and `src/ledger.cpp` (in the folders of Step 1), pasting the contents below.

**Predict before you run:** the consumer adds `-120000`, `250000` and `-450` cents. What does it print for the total, and what would a `double` have changed in the design?

**File: `include/ledger/ledger.hpp`**
```cpp
#pragma once

#include <cstdint>
#include <map>
#include <string>
#include <string_view>

#include "ledger/version.hpp"

namespace ledger {

// Amounts are whole cents, so no floating-point rounding can change a balance.
// The members are visible to every caller: with a static library every program is rebuilt anyway,
// but a shared library would have to hide them (a pointer to an implementation, or the C interface of lesson 07).
class Ledger {
public:
    void add(std::string account, std::int64_t cents);
    [[nodiscard]] std::int64_t balance_of(const std::string& account) const;
    [[nodiscard]] std::int64_t total() const;

private:
    std::map<std::string, std::int64_t> balances_;
};

// 125000 becomes "1250.00", -450 becomes "-4.50".
[[nodiscard]] std::string format_cents(std::int64_t cents);

// The version of the library the program was linked with, for example "1.2.0".
[[nodiscard]] std::string_view version();

}  // namespace ledger
```

**File: `src/ledger.cpp`**
```cpp
#include "ledger/ledger.hpp"

#include <cstdint>
#include <string>
#include <string_view>
#include <utility>

namespace ledger {

void Ledger::add(std::string account, std::int64_t cents) {
    balances_[std::move(account)] += cents;
}

std::int64_t Ledger::balance_of(const std::string& account) const {
    const auto found = balances_.find(account);
    return found == balances_.end() ? std::int64_t{0} : found->second;
}

std::int64_t Ledger::total() const {
    std::int64_t sum = 0;
    for (const auto& entry : balances_) {
        sum += entry.second;
    }
    return sum;
}

std::string format_cents(std::int64_t cents) {
    const bool negative = cents < 0;
    // An unsigned magnitude, so that the most negative number does not overflow when its sign is removed.
    const std::uint64_t raw = static_cast<std::uint64_t>(cents);
    const std::uint64_t magnitude = negative ? std::uint64_t{0} - raw : raw;
    const std::uint64_t units = magnitude / 100;
    const std::uint64_t rest = magnitude % 100;

    std::string text = negative ? "-" : "";
    text += std::to_string(units);
    text += '.';
    if (rest < 10) {
        text += '0';
    }
    text += std::to_string(rest);
    return text;
}

std::string_view version() {
    return LEDGER_VERSION_STRING;
}

}  // namespace ledger
```
Design notes: money is an integer number of cents; `[[nodiscard]]` makes ignoring a result a warning; `format_cents` works on an unsigned magnitude because `-INT64_MIN` is signed overflow (undefined behaviour); the account name is taken by value and moved into the map (C++ 201 lesson 05).

### Step 4. The package configuration template
Create the file `cmake/LedgerConfig.cmake.in`, paste the content below and save it.

**File: `cmake/LedgerConfig.cmake.in`**
```text
@PACKAGE_INIT@

include("${CMAKE_CURRENT_LIST_DIR}/LedgerTargets.cmake")

check_required_components(Ledger)
```
This is what `find_package(Ledger)` runs in the other project. `@PACKAGE_INIT@` is replaced by helper code that computes paths relative to the file's own location (so that the package can be moved); the second line loads the exported targets; `check_required_components` reports a requested component that does not exist (there are none here).

### Step 5. The build recipe with install, export and CPack
Create the file `CMakeLists.txt` directly in `lesson09`, paste the content below and save it.

**File: `CMakeLists.txt`**
```cmake
cmake_minimum_required(VERSION 3.28)
project(ledger VERSION 1.2.0 LANGUAGES CXX)

include(GNUInstallDirs)
include(CMakePackageConfigHelpers)

set(CMAKE_CXX_EXTENSIONS OFF)

# One source of truth for the version: the project() line above. This writes include/ledger/version.hpp.
configure_file(cmake/version.hpp.in "${CMAKE_CURRENT_BINARY_DIR}/generated/ledger/version.hpp" @ONLY)

add_library(ledger STATIC src/ledger.cpp)
add_library(Ledger::ledger ALIAS ledger)
target_compile_features(ledger PUBLIC cxx_std_20)
target_include_directories(ledger PUBLIC
    "$<BUILD_INTERFACE:${CMAKE_CURRENT_SOURCE_DIR}/include>"
    "$<BUILD_INTERFACE:${CMAKE_CURRENT_BINARY_DIR}/generated>"
    "$<INSTALL_INTERFACE:${CMAKE_INSTALL_INCLUDEDIR}>")
if(MSVC)
  target_compile_options(ledger PRIVATE /W4 /permissive-)
else()
  target_compile_options(ledger PRIVATE -Wall -Wextra -Wpedantic)
endif()

# Install: the library, the headers and the generated version header.
install(TARGETS ledger
    EXPORT LedgerTargets
    ARCHIVE DESTINATION ${CMAKE_INSTALL_LIBDIR}
    LIBRARY DESTINATION ${CMAKE_INSTALL_LIBDIR}
    RUNTIME DESTINATION ${CMAKE_INSTALL_BINDIR})
install(DIRECTORY include/ledger DESTINATION ${CMAKE_INSTALL_INCLUDEDIR})
install(FILES "${CMAKE_CURRENT_BINARY_DIR}/generated/ledger/version.hpp"
    DESTINATION ${CMAKE_INSTALL_INCLUDEDIR}/ledger)

# Export: the files that make find_package(Ledger) work for other projects.
install(EXPORT LedgerTargets
    FILE LedgerTargets.cmake
    NAMESPACE Ledger::
    DESTINATION ${CMAKE_INSTALL_LIBDIR}/cmake/Ledger)

configure_package_config_file(cmake/LedgerConfig.cmake.in
    "${CMAKE_CURRENT_BINARY_DIR}/LedgerConfig.cmake"
    INSTALL_DESTINATION ${CMAKE_INSTALL_LIBDIR}/cmake/Ledger)
write_basic_package_version_file(
    "${CMAKE_CURRENT_BINARY_DIR}/LedgerConfigVersion.cmake"
    VERSION ${PROJECT_VERSION}
    COMPATIBILITY SameMajorVersion)
install(FILES
    "${CMAKE_CURRENT_BINARY_DIR}/LedgerConfig.cmake"
    "${CMAKE_CURRENT_BINARY_DIR}/LedgerConfigVersion.cmake"
    DESTINATION ${CMAKE_INSTALL_LIBDIR}/cmake/Ledger)

# Package: `cpack` makes ledger-<version>-<system>.zip from the install rules.
set(CPACK_PACKAGE_NAME "ledger")
set(CPACK_PACKAGE_VERSION "${PROJECT_VERSION}")
set(CPACK_PACKAGE_FILE_NAME "ledger-${PROJECT_VERSION}-${CMAKE_SYSTEM_NAME}")
set(CPACK_GENERATOR "ZIP")
include(CPack)
```
Line by line:
- `project(ledger VERSION 1.2.0 ...)` sets `PROJECT_VERSION` and its parts. `GNUInstallDirs` defines `CMAKE_INSTALL_INCLUDEDIR`, `CMAKE_INSTALL_LIBDIR` and the other standard folder names (`include`, `lib` or `lib64`, `bin`). `CMakePackageConfigHelpers` provides the two package helpers used below.
- `configure_file(... @ONLY)` fills the template; only `@VAR@` is replaced (not `${VAR}`).
- `STATIC` is explicit: a shared library needs export macros (lesson 07). `ALIAS Ledger::ledger` gives the build-tree target the same name that users of the installed package will see, so project code reads the same either way.
- `target_include_directories(... PUBLIC ...)` uses two generator expressions: `BUILD_INTERFACE` paths are used while building this project (source and generated folders); `INSTALL_INTERFACE` is the path in the installed tree, relative to the install prefix. This is the rule that makes the exported target relocatable.
- `install(TARGETS ... EXPORT LedgerTargets)` installs the library file and records the target in an export set. `install(DIRECTORY include/ledger ...)` copies the headers (the folder `ledger`, so users write `#include <ledger/ledger.hpp>`); the generated header is installed next to them.
- `install(EXPORT ...)` writes `LedgerTargets.cmake`, which defines the imported target `Ledger::ledger` for other projects (and one `LedgerTargets-<config>.cmake` per installed configuration).
- `configure_package_config_file` makes `LedgerConfig.cmake` from the template; `write_basic_package_version_file ... SameMajorVersion` writes `LedgerConfigVersion.cmake`, which `find_package(Ledger 1.2)` consults: version 1.2.0 satisfies a request for 1.2 or 1.0, **not** for 1.3 and **not** for 2.0. Other policies are `AnyNewerVersion`, `SameMinorVersion` and `ExactVersion`.
- The `CPACK_*` variables name the package; `include(CPack)` must come after them and after the install rules, and creates the `cpack` configuration. `ZIP` is the simplest generator and needs no extra tool.

### Step 6. The consumer project
A separate project, in its own folder, that uses the installed package exactly as a customer would. Create the files `consumer/CMakeLists.txt` and `consumer/main.cpp` (the `consumer` folder of Step 1) and the file `.gitignore` directly in `lesson09`, pasting the contents below.

**File: `consumer/CMakeLists.txt`**
```cmake
cmake_minimum_required(VERSION 3.28)
project(ledger_consumer LANGUAGES CXX)

# Put the finished program in build/out on every system.
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")

# Needs the installed package: pass -DCMAKE_PREFIX_PATH=<the folder given to cmake --install --prefix>.
find_package(Ledger 1.2 CONFIG REQUIRED)

add_executable(consumer main.cpp)
target_link_libraries(consumer PRIVATE Ledger::ledger)
```

**File: `consumer/main.cpp`**
```cpp
#include <iostream>

#include <ledger/ledger.hpp>

int main() {
    ledger::Ledger book;
    book.add("rent", -120000);
    book.add("salary", 250000);
    book.add("coffee", -450);

    std::cout << "ledger " << ledger::version() << '\n';
    std::cout << "salary: " << ledger::format_cents(book.balance_of("salary")) << '\n';
    std::cout << "coffee: " << ledger::format_cents(book.balance_of("coffee")) << '\n';
    std::cout << "total: " << ledger::format_cents(book.total()) << '\n';
    return 0;
}
```
`find_package(Ledger 1.2 CONFIG REQUIRED)` looks for `LedgerConfig.cmake` in the folders of `CMAKE_PREFIX_PATH`; the imported target carries the include folder, the library file and the C++20 requirement, so the consumer lists nothing else.

**File: `.gitignore`**
```text
build/
build-consumer/
stage/
```

## Run it
Run these commands in the lesson folder (Step 1). The first three build and install the library into a folder `stage`; the last three build the consumer against that folder.

**File: terminal (not a saved file), Windows PowerShell, in `$HOME/code101/cpp301/lesson09`**
```powershell
cmake -S . -B build
cmake --build build --config Release
cmake --install build --config Release --prefix "$PWD\stage"
cmake -S consumer -B build-consumer "-DCMAKE_PREFIX_PATH=$PWD\stage"
cmake --build build-consumer --config Release
.\build-consumer\out\consumer.exe
```
**macOS/Linux** (not run on this OS):
```bash
cmake -S . -B build -DCMAKE_BUILD_TYPE=Release
cmake --build build
cmake --install build --prefix "$PWD/stage"
cmake -S consumer -B build-consumer -DCMAKE_BUILD_TYPE=Release "-DCMAKE_PREFIX_PATH=$PWD/stage"
cmake --build build-consumer
./build-consumer/out/consumer
```
What you see: `cmake --install` prints one line per installed file, each starting `-- Installing: ` and naming a path under `stage` (typical); the consumer configure finds the package silently (a failure prints the "Could not find a package configuration file" message of "Common mistakes"). Expected output of the consumer (typical):
```text
ledger 1.2.0
salary: 2500.00
coffee: -4.50
total: 1295.50
```
The total is -120000 + 250000 - 450 = 129550 cents. Note the **Release** configuration in every step: only the configuration given to `--install` is installed, and a consumer built in Debug would not match it (see Common mistakes).

Now the installed tree and the package. Expected listing of `stage` (typical; `lib` may be `lib64` on some Linux distributions; the library file is `ledger.lib` on Windows and `libledger.a` elsewhere):
```text
stage/include/ledger/ledger.hpp
stage/include/ledger/version.hpp
stage/lib/ledger.lib
stage/lib/cmake/Ledger/LedgerConfig.cmake
stage/lib/cmake/Ledger/LedgerConfigVersion.cmake
stage/lib/cmake/Ledger/LedgerTargets.cmake
stage/lib/cmake/Ledger/LedgerTargets-release.cmake
```
List it with `Get-ChildItem -Recurse -File stage` (PowerShell) or `find stage -type f` (not run on this OS). Then make the ZIP:

**File: terminal (not a saved file), Windows PowerShell, in the same folder**
```powershell
cpack --config build\CPackConfig.cmake -C Release -B build
```
`-C Release` selects the configuration to package and `-B build` the folder for the result. Expected: a line of the form `CPack: - package: <your path>/build/ledger-1.2.0-Windows.zip generated.` (typical, the form that the desktop-cpp capstone printed for its own package; on Linux the file is `ledger-1.2.0-Linux.zip`, on macOS `ledger-1.2.0-Darwin.zip`). Unzip the file to see the same tree as `stage`:

**File: terminal (not a saved file), Windows PowerShell, in the same folder**
```powershell
Expand-Archive -Path build\ledger-1.2.0-Windows.zip -DestinationPath build\unzipped
Get-ChildItem -Recurse -File build\unzipped | Select-Object -ExpandProperty FullName
```
**macOS/Linux** (not run on this OS): `unzip build/ledger-1.2.0-Linux.zip -d build/unzipped` and `find build/unzipped -type f`. What you see: the files of the listing above, below a folder named like the package.

When you are done, delete what the lesson created: `Remove-Item -Recurse -Force build, build-consumer, stage` (macOS/Linux: `rm -rf build build-consumer stage`). Nothing was installed outside the lesson folder.

Break here if you like.

## How it works
**Install and export in three layers.** (1) `install(TARGETS/DIRECTORY/FILES)` says *what goes where* under the prefix. (2) `install(EXPORT)` writes a CMake file that recreates your targets on the user's machine as *imported targets* with the right include folders, libraries and compile features (the **usage requirements**). (3) The `Config` and `ConfigVersion` files are the entry point and the compatibility test of `find_package`. The result is that consumers write `target_link_libraries(app PRIVATE Ledger::ledger)` and nothing else: no include paths, no library names. The `::` in the name also makes CMake report a **configure-time error** when the target does not exist, instead of silently linking a library file called `Ledger::ledger`.

**Semantic versioning and what "breaking" means in C++.** A version `MAJOR.MINOR.PATCH` promises: PATCH fixes bugs, MINOR adds without breaking, MAJOR may break. For a C++ library there are two kinds of break: an **API break** (a source change is needed: a removed function, a changed signature, a new pure virtual) and an **ABI break** (a rebuild is needed: a changed class layout, a reordered virtual function, a changed template instantiation, a compiler or standard library change). A static library such as `ledger` has an ABI problem only at link time; a shared library has it at every run. `SameMajorVersion` in the version file expresses "same MAJOR is compatible"; it is the library author's promise, not something CMake can check.

**Evolving an API without breaking callers.** Rules that work: add, do not change; mark old functions `[[deprecated("use format_cents")]]` for one or two minor versions before removing them in the next major; put the public API in a namespace and, for libraries that keep several versions available at once, an `inline namespace v1 { ... }`; keep implementation details out of public headers (a pointer to an implementation, or the C boundary of lesson 07); write a change log and a deprecation policy; remember *Hyrum's law*: every observable behaviour will be depended on by somebody.

**CPack and installers.** `cpack` builds a package from the install rules. `ZIP` (and `TGZ`) just archive the tree. Real installers use other generators, each with its own tool and metadata: Windows `NSIS` or `WIX` (an `.exe` or an `.msi`), Linux `DEB` and `RPM`, macOS `DragNDrop` (a disk image) or `productbuild`; see the CPack generator list. An installer adds: shortcuts and file associations, a place in the "Programs" list, an uninstaller, a prerequisite check (for example the Visual C++ runtime) and (for Windows and macOS) a **signature** that SmartScreen and Gatekeeper expect. None of these was run here; choose by the platform's native format rather than by what is easiest to produce.

**A vcpkg port for the same library.** Teams that use vcpkg publish libraries as *ports* in an *overlay* folder or a registry. Illustration only (**not part of the pack, not run**; replace the placeholder values): a port is a folder `ports/ledger` with two files.
```json
{
  "name": "ledger",
  "version": "1.2.0",
  "description": "Cent-accurate account ledger",
  "license": "MIT",
  "dependencies": [
    { "name": "vcpkg-cmake", "host": true },
    { "name": "vcpkg-cmake-config", "host": true }
  ]
}
```
```cmake
vcpkg_from_github(
    OUT_SOURCE_PATH SOURCE_PATH
    REPO example-org/ledger
    REF v1.2.0
    SHA512 <the SHA-512 hash of the release archive>
    HEAD_REF main)
vcpkg_cmake_configure(SOURCE_PATH "${SOURCE_PATH}")
vcpkg_cmake_install()
vcpkg_cmake_config_fixup(PACKAGE_NAME Ledger CONFIG_PATH lib/cmake/Ledger)
file(REMOVE_RECURSE "${CURRENT_PACKAGES_DIR}/debug/include")
vcpkg_install_copyright(FILE_LIST "${SOURCE_PATH}/LICENSE")
```
`vcpkg_from_github` downloads the source archive and **verifies its SHA-512**: that is a supply-chain control, a changed archive makes the build fail. A project then uses the overlay with `vcpkg install --overlay-ports=./ports` or through `"overlay-ports"` in `vcpkg-configuration.json` (see the vcpkg documentation).

**Reproducible builds.** A build is *reproducible* when the same source, tools and settings give a byte-identical result. It matters because anyone can then rebuild a release and compare hashes, which exposes a compromised build machine. Sources of difference to remove: embedded timestamps (`__DATE__`, `__TIME__`, linker timestamps), absolute build paths in debug info and in `__FILE__`, unordered file lists, random numbers in names. Tools: set `SOURCE_DATE_EPOCH` (the reproducible-builds.org convention) and use `-ffile-prefix-map=<old>=<new>` on GCC and Clang; MSVC has the linker option `/Brepro` and the compiler option `/pathmap`. A test: build the same commit twice, in two different folders, and compare file hashes (`Get-FileHash` in PowerShell, `sha256sum` on Linux); if they differ, find out why before you promise reproducibility. (Not run here.)

**Supply-chain controls for a release.**

| Control | What it protects against | How, in this course's stack |
|---|---|---|
| Pin dependencies | a surprise upgrade | vcpkg `builtin-baseline` and, when needed, `overrides`; pin tool and compiler versions in CI |
| Verify what you download | a tampered archive | vcpkg checks the SHA-512 of every source it downloads |
| Minimise dependencies | attack surface, build time | review every `dependencies` entry; prefer the standard library |
| Licence review | legal risk | vcpkg copies each port's `copyright` file into `share/<port>/` |
| SBOM (software bill of materials) | not knowing what is inside | vcpkg can write an SPDX file per port; ship it with the release |
| Vulnerability monitoring | known holes in dependencies | watch advisories for every dependency; rebuild when the baseline is updated |
| Signing | a fake or modified download | Authenticode on Windows, a signing key on other systems, published checksums |
| Provenance | "where did this come from?" | build in CI from a tagged commit; record commit, compiler and flags (the SLSA framework describes levels) |
| Secrets out of the repository | leaks | none in source, `.env.example` only |

Each row is a decision with a cost; pick the ones your users and your threat model need, write them in the release checklist, and automate them.

### Large-codebase design: the rules that keep it buildable
A code base of a million lines is not a bigger small one; it needs structure that tools can enforce.

```mermaid
flowchart TD
    A["app: main and wiring"] --> F["features: use cases"]
    F --> D["domain: rules and types, no I/O"]
    F --> P["platform: files, network, threads"]
    P --> T["third-party libraries"]
    D --> S["standard library only"]
```
- **Layers.** Dependencies point **down**. The domain layer has no I/O and no framework (as the `NoteStore` and `Result` types of C++ 201 and the `core` library of the capstone). In CMake each layer is a library target and `target_link_libraries(... PRIVATE ...)` is the only way in; `cmake --graphviz=graph.dot .` draws the real graph so a review can compare it with the diagram.
- **Include hygiene.** Every header must compile on its own (include what you use; test it by compiling each header alone, for example with a one-line source file, or with CMake's `VERIFY_INTERFACE_HEADER_SETS`); forward-declare when a name is only used as a pointer or reference; no `using namespace` in headers; public headers in `include/<project>/`, private ones next to the source; the check `misc-include-cleaner` of clang-tidy and the Include What You Use tool find unused and missing includes.
- **Build time.** Measure first (lesson 06's method): Clang `-ftime-trace`, MSVC `/Bt+` and C++ Build Insights (`vcperf`), GCC `-ftime-report`. Then: fewer includes and forward declarations; **precompiled headers** (`target_precompile_headers(app PRIVATE <vector> <string>)`) for stable, widely used headers; **unity builds** (`set_target_properties(app PROPERTIES UNITY_BUILD ON)`) which combine source files and need care with anonymous-namespace name clashes; a compiler cache (`ccache`, set through `CMAKE_CXX_COMPILER_LAUNCHER`); the Ninja generator for parallelism. Templates in headers cost every includer; explicit instantiation or moving code into `.cpp` files helps.
- **C++20 modules, honestly.** Modules (`export module`, `import`) promise faster builds and no macro leakage. Status when this lesson was written: CMake 3.28 supports them (`FILE_SET CXX_MODULES`) with the Ninja and Visual Studio generators; GCC, Clang and MSVC all implement them with differing completeness; importing the standard library as a module (`import std;`) needed experimental CMake support. Tooling (analysers, IDEs, build caches, packaging of the module files) is the weak spot, and module files are not portable between compilers. Recommendation: keep headers for libraries you ship to others; consider modules inside an application with one pinned toolchain, after a measurement of the gain; re-check the cppreference compiler support table and the CMake manual (`cmake-cxxmodules(7)`) before deciding.
- **Ownership and lifetime conventions** written down and checked in review: values and `std::unique_ptr` own; references, `std::span` and `std::string_view` borrow for the duration of a call; a raw pointer is non-owning and may be null; `std::shared_ptr` only for genuinely shared ownership; no `new` or `delete` in application code; resources are RAII types; a function that stores a view documents who keeps the owner alive.
- **API and ABI evolution** (above), plus a rule for every public header: *the header is a promise*.

### The production review checklist (the whole level in one page)
Use it on a pull request, a module, or a release. Each line names the lesson that taught it. Copy it into your review template.

**Language and design**
- [ ] Compile-time work is justified by a measurement (build time, size); `static_assert` proves tables and constants (lesson 01).
- [ ] Hash `switch` statements re-check the text; no undefined behaviour hidden behind `constexpr` (01).
- [ ] Templates are constrained by named concepts; CRTP only where a base must inject members (02).
- [ ] Coroutine parameters are by value or documented long-lived; no capturing coroutine lambdas; no lock held across `co_await` (03).
- [ ] Ownership is visible in the types; no owning raw pointers; rule of zero (C++ 201 lesson 05).
- [ ] Errors are values or exceptions by a stated policy; no exception crosses a C boundary or leaves a thread (C++ 201 lesson 06; lessons 04 and 07).

**Concurrency and performance**
- [ ] Every thread has an owner (`std::jthread`); shutdown is cooperative; queues are bounded (04).
- [ ] Locks are RAII; several mutexes are taken with `std::scoped_lock`; no callbacks under a lock; waits have predicates (04).
- [ ] Every atomic memory order has a comment; no `volatile` for threads; false sharing considered for per-thread data (05).
- [ ] Concurrent code runs under ThreadSanitizer in CI (Linux or macOS) and under stress tests (05).
- [ ] A performance change comes with a benchmark, an environment record and a correctness test; Release builds only (06).

**Interfaces and security**
- [ ] Binary boundaries are C: opaque handles, status codes, caller buffers, a version function, only intended symbols exported (07).
- [ ] Plugins load by absolute path from a protected folder; untrusted code runs in another process (07).
- [ ] Every input from outside is validated; parsers of untrusted input have a fuzz target with an oracle (08).
- [ ] clang-tidy (or the MSVC analyser) runs in CI on new code with a pinned version; suppressions have reasons (08).
- [ ] Hardening flags are on for every non-Debug build and verified in the binary (08).
- [ ] Sanitizers (address, undefined; thread) run on the test suite (C++ 201 lesson 08; 05).

**Build, release and operations**
- [ ] One command configures and builds (a preset); dependencies are pinned (vcpkg baseline); no lockfile or `.env` with secrets in the repository (C++ 201 lesson 07).
- [ ] The version is defined once; the package installs, exports and is found by a clean consumer project (09).
- [ ] The release is built in CI from a tagged commit, rebuilt twice with equal hashes, signed, accompanied by an SBOM and checksums (09).
- [ ] Layers are enforced by the build graph; headers are self-contained; build time is measured and trended (09).
- [ ] The public API has a deprecation policy; ABI-sensitive types are hidden or versioned (07, 09).
- [ ] Logging contains no secrets; crash dumps are handled as sensitive data (capstone phase 5).

### Decision record (ADR-09): ship an installable, versioned, signed package built from a tag
- **Context:** the library is used by three teams and by customers; each wants `find_package` and a ZIP or installer.
- **Decision:** install and export rules in CMake; `SameMajorVersion`; the version defined once in `project()`; CI builds Release from a signed tag, runs the consumer test, packages with CPack, signs, writes checksums and an SBOM; a vcpkg overlay port for internal users; the production checklist is part of the pull request template.
- **Consequences:** a consumer project is a required CI job; releases are slower to cut but repeatable; every API change needs a changelog line and a version decision.

### When not to use these tools
- Do not build installers and signing for a program only your team runs from source; a ZIP or no package is enough.
- Do not promise reproducible builds you have not tested (build twice, compare).
- Do not export every internal target: export only what customers should link.
- Do not adopt C++20 modules in a public library to gain build time you have not measured.
- Do not write an SBOM by hand; generate it from the tool that knows the dependencies.

### Failure modes to review
- The consumer builds in Debug while only Release was installed (runtime library mismatch).
- Headers not installed, or the generated header missing from the install rules.
- Include paths written with absolute build-tree paths in the export (the `BUILD_INTERFACE` and `INSTALL_INTERFACE` split exists to prevent this).
- A version promised in the version file that the code does not keep (API break in a minor release).
- Packaging from a dirty working tree; unpinned tool versions; "works on my machine" releases.
- A signing key on a developer laptop; unsigned downloads; checksums on the same web page as the file.
- Dependencies updated by a baseline bump with no test run; licence obligations unnoticed.

### Measurements to take
- **Reproducibility:** two builds of the same tag in two folders: compare hashes of every shipped file; the number of differing files must be 0.
- **Package size and content:** the file list of the ZIP against an expected list (no tests, no private headers, no secrets).
- **Consumer test time** and **clean-build time** per layer (to see what the include structure costs).
- **Vulnerability exposure:** the number of dependencies with known advisories, and the time to ship a fix after one is published.

## Try it
All three rungs use a second folder, `try09`, next to `lesson09`. Create it and save the two files of Rung 1 in it (type them from this page; the same files are in the course repository under `exercise/starter/`).

**File: terminal (not a saved file), Windows PowerShell**
```powershell
New-Item -ItemType Directory -Force -Path "$HOME/code101/cpp301/try09" | Out-Null
Set-Location "$HOME/code101/cpp301/try09"
```

**File: terminal (not a saved file), macOS/Linux**
```bash
mkdir -p "$HOME/code101/cpp301/try09"
cd "$HOME/code101/cpp301/try09"
```
The folder must directly contain `CMakeLists.txt`.

### Rung 1. Guided practice
Review the program as you would review a pull request. Every line marked `REVIEW` breaks a rule of this level. Rewrite the program with a `Report` class that owns its data and protects its values with its own mutex.

**File: `try09/CMakeLists.txt`**
```cmake
cmake_minimum_required(VERSION 3.28)
project(review LANGUAGES CXX)

# Put the finished program in build/out on every system.
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")

find_package(Threads REQUIRED)

add_executable(review main.cpp)
target_compile_features(review PRIVATE cxx_std_20)
set_target_properties(review PROPERTIES CXX_EXTENSIONS OFF)
target_link_libraries(review PRIVATE Threads::Threads)

if(MSVC)
  target_compile_options(review PRIVATE /W4 /permissive-)
else()
  target_compile_options(review PRIVATE -Wall -Wextra -Wpedantic)
endif()
```

**File: `try09/main.cpp` (starter)**
```cpp
#include <iostream>
#include <mutex>
#include <string>
#include <vector>

using namespace std;  // REVIEW 1: a using-directive that pulls the whole standard library into scope

// Goal: review this program as you would review a pull request. It compiles and prints a result, but every
// line marked REVIEW breaks a guideline of this level. Fix them all; the printed answer may change where
// the old answer was wrong (the TODO at the end tells you which one).

mutex m;
int counter = 0;  // REVIEW 2: a mutable global

struct Report {
    string* title;  // REVIEW 3: an owning raw pointer
    vector<int> values;
};

Report* make_report(const string& title) {  // REVIEW 4: returns an owning raw pointer
    Report* report = new Report;
    report->title = new string(title);
    return report;
}

void add_value(Report* report, int value) {
    m.lock();  // REVIEW 5: manual lock and unlock
    report->values.push_back(value);
    counter++;
    m.unlock();
}

int average(vector<int> values) {  // REVIEW 6: copies the vector; integer division drops the fraction
    int sum = 0;
    for (int i = 0; i < (int)values.size(); i++) {  // REVIEW 7: C-style cast and a signed index
        sum += values[i];
    }
    return values.size() == 0 ? 0 : sum / (int)values.size();
}

int main() {
    Report* report = make_report("totals");
    add_value(report, 10);
    add_value(report, 20);
    add_value(report, 31);
    cout << *report->title << ": " << average(report->values) << " (" << counter << " values)" << endl;  // REVIEW 8: endl flushes every time
    delete report->title;
    delete report;
    // TODO: after your fixes the average should be printed as a floating-point number (20.3333).
    return 0;
}
```
The untouched starter prints `totals: 20 (3 values)`. Target output after the fixes:
```text
totals: 20.3333 (3 values)
```
Build and run in `try09` (first with the untouched starter, then after your rewrite):

**File: terminal (not a saved file), Windows PowerShell, in `$HOME/code101/cpp301/try09`**
```powershell
cmake -S . -B build
cmake --build build
.\build\out\review.exe
```
**macOS/Linux** (not run on this OS): the same two `cmake` lines, then `./build/out/review`.

### Rung 2. Change the behaviour
Run the production checklist of this lesson on one file of the desktop-cpp capstone, for example `src/core/Concurrency.hpp` (in the course repository: `capstones/desktop-cpp/source/phase-4-screens/04-screens-threading-state/code/src/core/Concurrency.hpp`, taught in [phase 4](../../../../capstones/desktop-cpp/tutorials/phase-4-screens/04-screens-threading-state.md)) or `src/auth/Pkce.cpp` (`capstones/desktop-cpp/source/phase-3-auth/03-auth-pkce/code/src/auth/Pkce.cpp`). Write down five findings with the line numbers and the checklist item each breaks, and for each one say whether it is a defect, a deliberate trade-off or a missing document. Do not change the capstone.

### Rung 3. Stretch (optional)
Write the release pipeline of `ledger` as a list of CI jobs: build and test on three systems, consumer test, sanitizers and clang-tidy, fuzz job, package, reproducibility check, sign, publish checksums and SBOM. For each job name the failure that would stop the release, and who may override it.

<details><summary>Solution for Rung 1</summary>

**File: `exercise/solution/main.cpp`**
```cpp
#include <cstddef>
#include <iostream>
#include <mutex>
#include <string>
#include <utility>
#include <vector>

// A report owns its title and values, and protects its values with its own mutex.
class Report {
public:
    explicit Report(std::string title) : title_{std::move(title)} {}

    void add(int value) {
        const std::scoped_lock lock{mutex_};
        values_.push_back(value);
    }

    [[nodiscard]] const std::string& title() const noexcept { return title_; }

    [[nodiscard]] std::size_t count() const {
        const std::scoped_lock lock{mutex_};
        return values_.size();
    }

    // The average as a floating-point number; 0 for an empty report.
    [[nodiscard]] double average() const {
        const std::scoped_lock lock{mutex_};
        if (values_.empty()) {
            return 0.0;
        }
        long long sum = 0;
        for (const int value : values_) {
            sum += value;
        }
        return static_cast<double>(sum) / static_cast<double>(values_.size());
    }

private:
    std::string title_;
    mutable std::mutex mutex_;
    std::vector<int> values_;
};

int main() {
    Report report{"totals"};
    report.add(10);
    report.add(20);
    report.add(31);
    std::cout << report.title() << ": " << report.average() << " (" << report.count() << " values)\n";
    return 0;
}
```
`CMakeLists.txt` is identical to the starter's. The findings and their fixes: 1 `using namespace std` removed (names are qualified); 2 the global counter became `count()`, state of the object that owns the values (no hidden shared state); 3 and 4 the raw owning pointers became a `std::string` member and an object on the stack, so no `new`, `delete` or leak path; 5 `std::scoped_lock` replaces manual `lock` and `unlock`, which would deadlock the mutex if `push_back` threw; 6 the vector is no longer copied and the average is a `double` (the fraction was silently dropped); 7 the loop is a range-for, with no cast; 8 `'\n'` replaces `std::endl`. The mutex is `mutable` because `count()` and `average()` are `const` and still lock.
</details>

## Check yourself
1. Why does the export use `BUILD_INTERFACE` and `INSTALL_INTERFACE` for include folders?
   <details><summary>Answer</summary>Inside the build the headers are in the source and build folders; after installation they are under the install prefix. The two expressions give each situation its own path, so the exported target has no absolute build-tree paths.</details>
2. Predict: what does `find_package(Ledger 2.0 CONFIG REQUIRED)` do with the installed version 1.2.0 and `SameMajorVersion`?
   <details><summary>Answer</summary>It fails: the requested major version (2) differs from the package's (1), so the version file reports the package as incompatible (typical message: "Could not find a configuration file for package "Ledger" that is compatible with requested version "2.0"").</details>
3. Which two kinds of break does a C++ library have, and which one does a static library avoid at run time?
   <details><summary>Answer</summary>API break (source must change) and ABI break (a rebuild is needed). A static library has no ABI problem at run time because the consumer links its code at build time, but still needs a rebuild after an ABI change.</details>
4. Name three supply-chain controls and what each protects against.
   <details><summary>Answer</summary>For example: a pinned baseline against surprise upgrades; checksum verification against tampered sources; signing against fake or modified downloads; an SBOM against not knowing what is inside.</details>
5. What would you check to claim a build is reproducible?
   <details><summary>Answer</summary>Build the same commit twice in different folders (and ideally on different machines) and compare the hashes of the shipped files; all must be equal.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| Typical message: "Could not find a package configuration file provided by "Ledger" with any of the following names: LedgerConfig.cmake ledger-config.cmake" | `CMAKE_PREFIX_PATH` does not point at the install prefix | Pass `-DCMAKE_PREFIX_PATH=<the folder you gave to --prefix>` and delete the consumer build folder to refresh its cache |
| Typical message: "Could not find a configuration file for package "Ledger" that is compatible with requested version "2.0"" | The requested major version differs from the installed one | Request a version the package provides, or install the other major version |
| Typical message from the MSVC linker: "error LNK2038: mismatch detected for '_ITERATOR_DEBUG_LEVEL'" or for 'RuntimeLibrary' | The consumer was built in Debug against a Release-only install | Build both in the same configuration (`--config Release` as in this lesson) or install Debug too |
| The `cpack` step reports no files or an empty ZIP | The install rules were not run for that configuration, or `-C Release` is missing | Build Release first and pass `-C Release` |
| `error: ledger/version.hpp: No such file` (typical) in the library build | `configure_file` was not run or the generated folder is not in the include path | Keep the `BUILD_INTERFACE` generated path and run the configure step again |
| `LedgerTargets.cmake` mentions an absolute path of your build folder | An include path was added without the generator expressions | Use `$<BUILD_INTERFACE:...>` and `$<INSTALL_INTERFACE:...>` |
| Output `totals: 20 (3 values)` in the exercise | You ran the unfinished starter | Complete the fixes |
| `cmake` cannot find `CMakeLists.txt` | The terminal is in the wrong folder | `Set-Location "$HOME/code101/cpp301/lesson09"` (or `cd`) |

## Best practice
Make the package the contract: one version source, an install tree that a clean consumer project proves, a version policy you can state in a sentence, and a release built from a tag with checksums you can reproduce. Source: [CMake: Importing and Exporting Targets and cmake-packages(7)](https://cmake.org/cmake/help/latest/manual/cmake-packages.7.html), [CMakePackageConfigHelpers](https://cmake.org/cmake/help/latest/module/CMakePackageConfigHelpers.html), [CPack](https://cmake.org/cmake/help/latest/module/CPack.html); versioning: [Semantic Versioning 2.0.0](https://semver.org/); builds: [Reproducible Builds](https://reproducible-builds.org/docs/) and [SLSA](https://slsa.dev/); vcpkg: [packaging with vcpkg](https://learn.microsoft.com/en-us/vcpkg/get_started/get-started-packaging); C++ Core Guidelines: [SF (source files) and NL rules](https://isocpp.github.io/CppCoreGuidelines/CppCoreGuidelines#sf-source-files).

## Going further
- The desktop capstone already packages with CPack (a ZIP per platform) and lists what a real release adds (signing, notarisation, updates, licences): [desktop-cpp phase 5](../../../../capstones/desktop-cpp/tutorials/phase-5-ship/05-hardening-and-packaging.md). Use this lesson's checklist as a review of it.
- The same release topics in Rust: [Rust 301 lesson 08, supply chain and security](../../../rust/301-super-hero-to-legendary/phase-3-production/08-supply-chain-and-security.md).
- CMake manuals: [`cmake-cxxmodules(7)`](https://cmake.org/cmake/help/latest/manual/cmake-cxxmodules.7.html), [`target_precompile_headers`](https://cmake.org/cmake/help/latest/command/target_precompile_headers.html), [`UNITY_BUILD`](https://cmake.org/cmake/help/latest/prop_tgt/UNITY_BUILD.html).

## Summary
- You installed and exported a library, versioned it from one place and consumed it with `find_package`.
- You made a ZIP with CPack and named the real installer options and what they add.
- You listed the controls of a trustworthy release: pinning, checksums, SBOM, signing, reproducibility.
- You reviewed a flawed program with the checklist of the whole level and fixed it.

## Next lesson
This is the last lesson of C++ 301 (Super Hero to Legendary). Continue by applying the checklist to the [desktop-cpp capstone](../../../../capstones/desktop-cpp/README.md), or by reading the next track's 301 level; the lessons of this level are listed in the [C++ README](../../README.md).

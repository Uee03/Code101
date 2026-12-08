---
track: cpp
level: 201
phase: 3
phase_name: desktop-and-data
lesson: "11"
title: "Project: Pocket Notes"
time: 120 min
prerequisites: [cpp-201-03, cpp-201-05, cpp-201-06, cpp-201-07, cpp-201-08, cpp-201-09, cpp-201-10]
versions: { cmake: "3.28 or newer", cxx: "C++20", vcpkg-baseline: "9eec002df1cd109f8f104cd966a763daf9751489 (release 2026.10.16)", imgui: "1.92.9 (at the baseline)", sdl3: "3.4.18 (at the baseline)", sqlite3: "3.53.4 (at the baseline)", catch2: "3.16.0 (at the baseline)" }
verified: 2026-12-06 on Windows 11, MSVC 19.52, CMake 4.3.1
source: source/cpp/201-hero-to-super-hero/phase-3-desktop-and-data/11-project-pocket-notes/
assets: []
---

# 11. Project: Pocket Notes


## What you will be able to do
By the end of this lesson you will be able to:
- assemble a small desktop application from a tested core library, a SQLite store and a Dear ImGui front end;
- keep the layers apart (UI, notes logic, database) and explain what each may know about the others;
- test the core with Catch2, run the tests under the sanitizers, and write a test first for a new rule;
- review an app against a short checklist for security, accessibility and error handling.

## Recap
1. In lesson 09, which object guarantees an all-or-nothing batch of inserts?
   <details><summary>Answer</summary>A <code>Transaction</code>: its destructor rolls back unless <code>commit()</code> ran.</details>
2. In lesson 10, why does the UI change the list only after the drawing loop?
   <details><summary>Answer</summary>The loop reads the items; changing them while iterating would invalidate what the loop is looking at.</details>
3. In lesson 08, what does a sanitizer find that a passing test does not?
   <details><summary>Answer</summary>Memory errors and undefined behaviour on the paths the tests run, such as out-of-bounds writes or leaks.</details>

## Why it matters
A building needs foundations, walls and a roof, and each can be inspected on its own. A program that mixes drawing, database calls and rules in one file can only be inspected as a whole, and every change risks all of it. This project joins the pieces of the level (views, ranges, ownership, errors, vcpkg, tests, SQLite and a window) into one application with a **layered** structure, which is how real C++ applications stay maintainable: the core has no idea that a window exists, so it can be tested in milliseconds, and the window has no idea that SQL exists, so a redesign of the screen cannot corrupt data.

## What you will build
**Pocket Notes**: a desktop app that keeps notes in a SQLite file in your user folder. You add notes (title and body), pin and delete them, and search them live. A library `notes_core` (store, validation, filter) is covered by 14 Catch2 test cases (18 after the exercise); the executable `pocket_notes` is the window. Two sittings: the **break is after Step 5**, when the core and its tests are written (nothing is built yet, because CMake needs every source file of every target).

**Diagram 1: the layers of Pocket Notes.** Open [201-11-pocket-notes-layers.drawio](../../diagrams/201-11-pocket-notes-layers.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it:
- The two large containers are the two CMake targets: `pocket_notes` (blue, the executable: `main.cpp`, `NotesApp`, the `platform` classes of `Platform.hpp`) and `notes_core` (green, the static library: `NoteFilter`, `Validation`, `NoteStore`, and the SQLite wrappers `Database`, `Statement`, `Transaction`). Grey boxes are outside the program: the database file `notes.db` and the test program `notes_tests`.
- An arrow means "may use": `main` starts `NotesApp`; `NotesApp` draws with `platform`, filters with `NoteFilter` and reads and writes through `NoteStore`; `NoteStore` validates and uses the SQLite wrappers, which read and write the file; `notes_tests` links the whole core.
- The rule: the executable may use the core; the core never includes anything from the executable.

## Before you start
- Recommended: lessons 01 to 10 (this project uses almost everything).
- Tools: nothing new. You need what lessons 07, 08 and 10 installed: compiler, CMake 3.28 or newer, Git, vcpkg, (Linux, macOS) Ninja, on Linux the SDL3 development packages, and for Part C the sanitizer setup (Linux, macOS or WSL). Quick check in a new terminal: `cmake --version`, `git --version`, and `echo $env:VCPKG_ROOT` (Windows PowerShell) or `echo "$VCPKG_ROOT"` (macOS/Linux) must print your vcpkg folder; if something fails, see [lesson 07, Step 1](../phase-2-tools-and-quality/07-vcpkg-and-cmake-presets.md#step-1-check-your-tools-then-install-vcpkg-once), [lesson 08](../phase-2-tools-and-quality/08-unit-tests-and-sanitizers.md#before-you-start) and [lesson 10](10-desktop-window-imgui.md#before-you-start).
- Libraries built by vcpkg during the first configure (nothing to install by hand): SDL3 3.4.18, Dear ImGui 1.92.9, SQLite 3.53.4, `tl-expected` 1.3.1 and Catch2 3.16.0. Look for these names in the configure output.
- Time: 120 minutes in **two sittings**, break after Step 5. The first configure builds SDL3, Dear ImGui, SQLite and Catch2: 10 to 30 minutes, so start it early.
- Versions: baseline `9eec002df1cd109f8f104cd966a763daf9751489` (vcpkg release 2026.10.16, same as the capstone and lessons 07 to 10). Read from the baseline commit's port files: imgui 1.92.9, sdl3 3.4.18, sqlite3 3.53.4, catch2 3.16.0; vcpkg prints the versions it really installs.
- Source pack (optional): every new or changed file is shown in full in this lesson. Seven files are copied unchanged from earlier lessons (Step 1 lists them), and the pack contains all of them. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/cpp/201-hero-to-super-hero/phase-3-desktop-and-data/11-project-pocket-notes/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).

## Steps

### Step 1. Create the folder and copy seven unchanged files
**File: terminal (not a saved file), Windows PowerShell**
```powershell
New-Item -ItemType Directory -Force -Path "$HOME/code101/cpp201/lesson11/src/app", "$HOME/code101/cpp201/lesson11/src/core", "$HOME/code101/cpp201/lesson11/src/db", "$HOME/code101/cpp201/lesson11/src/notes", "$HOME/code101/cpp201/lesson11/tests" | Out-Null
Set-Location "$HOME/code101/cpp201/lesson11"
Copy-Item "$HOME/code101/cpp201/lesson09/src/core/Result.hpp" src/core/
Copy-Item "$HOME/code101/cpp201/lesson09/src/db/Sqlite.hpp", "$HOME/code101/cpp201/lesson09/src/db/Sqlite.cpp" src/db/
Copy-Item "$HOME/code101/cpp201/lesson09/src/notes/Validation.hpp", "$HOME/code101/cpp201/lesson09/src/notes/NoteStore.hpp", "$HOME/code101/cpp201/lesson09/src/notes/NoteStore.cpp" src/notes/
Copy-Item "$HOME/code101/cpp201/lesson10/src/app/Platform.hpp" src/app/
```

**File: terminal (not a saved file), macOS/Linux**
```bash
mkdir -p "$HOME/code101/cpp201/lesson11"/{src/app,src/core,src/db,src/notes,tests}
cd "$HOME/code101/cpp201/lesson11"
cp "$HOME/code101/cpp201/lesson09/src/core/Result.hpp" src/core/
cp "$HOME/code101/cpp201/lesson09/src/db/Sqlite.hpp" "$HOME/code101/cpp201/lesson09/src/db/Sqlite.cpp" src/db/
cp "$HOME/code101/cpp201/lesson09/src/notes/Validation.hpp" "$HOME/code101/cpp201/lesson09/src/notes/NoteStore.hpp" "$HOME/code101/cpp201/lesson09/src/notes/NoteStore.cpp" src/notes/
cp "$HOME/code101/cpp201/lesson10/src/app/Platform.hpp" src/app/
```
What you see: no output. Check with `Get-ChildItem -Recurse src` (PowerShell) or `find src -type f` (macOS/Linux): seven files in `src`. Open only `lesson11` in VS Code (**File > Open Folder**, choose `lesson11`, then **Terminal > New Terminal**). Create every other file below in that folder (hover over a folder name in the Explorer and choose **New File**), paste its text and save it. The seven files are these (they are genuinely identical; the lessons show them line by line):

| Copy this file | From |
|---|---|
| `src/core/Result.hpp` | [lesson 09, Step 3](09-sqlite-from-cpp.md) |
| `src/db/Sqlite.hpp` and `src/db/Sqlite.cpp` | lesson 09, Step 4 |
| `src/notes/Validation.hpp` | lesson 09, Step 5 |
| `src/notes/NoteStore.hpp` and `src/notes/NoteStore.cpp` | lesson 09, Step 6 |
| `src/app/Platform.hpp` | [lesson 10, Step 3](10-desktop-window-imgui.md) |

If you did not keep the folders `lesson09` and `lesson10`, open those lessons and type the files from there first; nothing else in this project works without them.

### Step 2. The manifest, the build recipe, the presets and `.gitignore`
**File: `vcpkg.json`**
```json
{
  "$schema": "https://raw.githubusercontent.com/microsoft/vcpkg-tool/main/docs/vcpkg.schema.json",
  "name": "pocket-notes",
  "version": "0.1.0",
  "builtin-baseline": "9eec002df1cd109f8f104cd966a763daf9751489",
  "dependencies": [
    "sdl3",
    { "name": "imgui", "features": ["sdl3-binding", "sdl3-renderer-binding"] },
    "sqlite3",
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
Everything from lessons 07 to 10 in one manifest: window, UI, database, `tl::expected`, and Catch2 as an optional feature.

**File: `CMakeLists.txt`**
```cmake
cmake_minimum_required(VERSION 3.28)
project(pocket_notes VERSION 0.1.0 LANGUAGES CXX)

set(CMAKE_CXX_STANDARD 20)
set(CMAKE_CXX_STANDARD_REQUIRED ON)
set(CMAKE_CXX_EXTENSIONS OFF)
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")

option(NOTES_BUILD_TESTS "Build the Catch2 unit tests (needs the vcpkg feature 'tests')" ON)
option(NOTES_SANITIZE "Build with AddressSanitizer and UndefinedBehaviorSanitizer (GCC or Clang)" OFF)

if(NOTES_SANITIZE)
  if(MSVC)
    message(FATAL_ERROR "NOTES_SANITIZE is for GCC and Clang. On Windows use WSL (see lesson 08).")
  endif()
  add_compile_options(-fsanitize=address,undefined -fno-omit-frame-pointer)
  add_link_options(-fsanitize=address,undefined)
endif()

find_package(SDL3 CONFIG REQUIRED)
find_package(imgui CONFIG REQUIRED)
find_package(unofficial-sqlite3 CONFIG REQUIRED)
find_package(tl-expected CONFIG REQUIRED)

add_library(warnings INTERFACE)
target_compile_options(warnings INTERFACE
    "$<$<CXX_COMPILER_ID:MSVC>:/W4;/permissive-;/utf-8>"
    "$<$<NOT:$<CXX_COMPILER_ID:MSVC>>:-Wall;-Wextra;-Wpedantic>")

# Everything that needs neither a window nor Dear ImGui: the unit tests link this library.
add_library(notes_core STATIC src/db/Sqlite.cpp src/notes/NoteStore.cpp)
target_include_directories(notes_core PUBLIC src)
target_link_libraries(notes_core PUBLIC warnings tl::expected unofficial::sqlite3::sqlite3)

add_executable(pocket_notes src/main.cpp src/app/NotesApp.cpp)
target_link_libraries(pocket_notes PRIVATE notes_core SDL3::SDL3 imgui::imgui)

if(NOTES_BUILD_TESTS)
  enable_testing()
  add_subdirectory(tests)
endif()
```
The two targets are the layer rule in CMake form: `notes_core` links only SQLite and `tl::expected` (no SDL, no Dear ImGui), so the tests never need a display. `pocket_notes` links the core plus the UI libraries.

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
      "displayName": "Linux with AddressSanitizer and UndefinedBehaviorSanitizer",
      "inherits": "linux",
      "cacheVariables": { "NOTES_SANITIZE": "ON" }
    },
    {
      "name": "macos-asan",
      "displayName": "macOS with AddressSanitizer and UndefinedBehaviorSanitizer",
      "inherits": "macos",
      "cacheVariables": { "NOTES_SANITIZE": "ON" }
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
The same presets as lesson 08, with the option renamed to `NOTES_SANITIZE` and no demo.

**File: `.gitignore`**
```text
build/
vcpkg_installed/
CMakeUserPresets.json
*.log
*.db
.vs/
.idea/
.cache/
```

### Step 3. The filter (ranges, views and `string_view` at work)
**File: `src/notes/NoteFilter.hpp`**
```cpp
#pragma once

#include "notes/NoteStore.hpp"

#include <algorithm>
#include <cctype>
#include <ranges>
#include <span>
#include <string_view>
#include <vector>

namespace notes {

// Case-insensitive "text contains needle" for ASCII letters. An empty needle matches everything.
[[nodiscard]] inline bool containsIgnoreCase(std::string_view text, std::string_view needle) {
    if (needle.empty()) {
        return true;
    }
    const auto same = [](char left, char right) {
        return std::tolower(static_cast<unsigned char>(left)) == std::tolower(static_cast<unsigned char>(right));
    };
    return !std::ranges::search(text, needle, same).empty();
}

// Pointers into `all`: they stay valid only until `all` changes.
[[nodiscard]] inline std::vector<const Note*> visibleNotes(std::span<const Note> all, std::string_view needle) {
    std::vector<const Note*> result;
    const auto matches = [needle](const Note& note) {
        return containsIgnoreCase(note.title, needle) || containsIgnoreCase(note.body, needle);
    };
    for (const Note& note : all | std::views::filter(matches)) {
        result.push_back(&note);
    }
    return result;
}

}  // namespace notes
```
Lessons 02 and 03 in one file: the parameters are views (`string_view`, `span`), `std::ranges::search` looks for the needle with a custom comparison, and `views::filter` selects the matching notes lazily. `static_cast<unsigned char>` before `std::tolower` is required: passing a negative `char` to `tolower` is undefined behaviour. The function only handles ASCII letters; the comment says so (full Unicode case folding needs a library such as ICU). The result holds *pointers* into `all` (not copies), which is cheap; the comment documents the lifetime rule, the same one as for any view.

### Step 4. The tests
**File: `tests/CMakeLists.txt`**
```cmake
find_package(Catch2 3 CONFIG REQUIRED)
include(Catch)

# Every tests/test_*.cpp file is picked up. After adding a file, configure again.
file(GLOB TEST_SOURCES CONFIGURE_DEPENDS ${CMAKE_CURRENT_SOURCE_DIR}/test_*.cpp)

add_executable(notes_tests ${TEST_SOURCES})
target_link_libraries(notes_tests PRIVATE notes_core Catch2::Catch2WithMain)
catch_discover_tests(notes_tests)
```

**File: `tests/test_validation.cpp`**
```cpp
#include "notes/Validation.hpp"

#include <catch2/catch_test_macros.hpp>

#include <string>

TEST_CASE("a normal note is valid", "[validation]") {
    CHECK(notes::validateNote("Shopping", "milk").has_value());
}

TEST_CASE("an empty title is refused", "[validation]") {
    const auto result = notes::validateNote("", "text");
    REQUIRE_FALSE(result.has_value());
    CHECK(result.error().kind == notes::ErrorKind::Invalid);
}

TEST_CASE("the title length limit is exact", "[validation]") {
    CHECK(notes::validateNote(std::string(notes::kMaxTitleBytes, 'a'), "").has_value());
    CHECK_FALSE(notes::validateNote(std::string(notes::kMaxTitleBytes + 1, 'a'), "").has_value());
}

TEST_CASE("the body length limit is exact", "[validation]") {
    CHECK(notes::validateNote("t", std::string(notes::kMaxBodyBytes, 'b')).has_value());
    CHECK_FALSE(notes::validateNote("t", std::string(notes::kMaxBodyBytes + 1, 'b')).has_value());
}
```

**File: `tests/test_store.cpp`**
```cpp
#include "notes/NoteStore.hpp"

#include <catch2/catch_test_macros.hpp>

#include <string>
#include <utility>
#include <vector>

namespace {

notes::NoteStore openMemory() {
    auto store = notes::NoteStore::open(":memory:");
    REQUIRE(store.has_value());
    return std::move(*store);
}

}  // namespace

TEST_CASE("a new store is empty", "[store]") {
    auto store = openMemory();
    const auto all = store.list();
    REQUIRE(all.has_value());
    CHECK(all->empty());
}

TEST_CASE("added notes are listed in order", "[store]") {
    auto store = openMemory();
    const auto first = store.add("Shopping", "milk");
    const auto second = store.add("Ideas", "learn SQLite");
    REQUIRE(first.has_value());
    REQUIRE(second.has_value());
    CHECK(first->id == 1);
    CHECK(second->id == 2);

    const auto all = store.list();
    REQUIRE(all.has_value());
    REQUIRE(all->size() == 2U);
    CHECK((*all)[0].title == "Shopping");
    CHECK((*all)[1].body == "learn SQLite");
}

TEST_CASE("pinned notes come first", "[store]") {
    auto store = openMemory();
    REQUIRE(store.add("one", "").has_value());
    REQUIRE(store.add("two", "").has_value());
    REQUIRE(store.setPinned(2, true).has_value());

    const auto all = store.list();
    REQUIRE(all.has_value());
    REQUIRE(all->size() == 2U);
    CHECK((*all)[0].title == "two");
    CHECK((*all)[0].pinned);
    CHECK_FALSE((*all)[1].pinned);
}

TEST_CASE("a batch with one bad note stores nothing", "[store]") {
    auto store = openMemory();
    const std::vector<notes::NewNote> batch{{"good", "x"}, {"", "bad"}};
    const auto result = store.addAll(batch);
    REQUIRE_FALSE(result.has_value());
    CHECK(result.error().kind == notes::ErrorKind::Invalid);

    const auto all = store.list();
    REQUIRE(all.has_value());
    CHECK(all->empty());
}

TEST_CASE("unknown ids are reported as not found", "[store]") {
    auto store = openMemory();
    const auto pinned = store.setPinned(42, true);
    REQUIRE_FALSE(pinned.has_value());
    CHECK(pinned.error().kind == notes::ErrorKind::NotFound);

    const auto removed = store.remove(42);
    REQUIRE_FALSE(removed.has_value());
    CHECK(removed.error().kind == notes::ErrorKind::NotFound);
}

TEST_CASE("text that looks like SQL is stored as text", "[store][security]") {
    auto store = openMemory();
    const std::string attack = "x'); DROP TABLE notes; --";
    REQUIRE(store.add(attack, attack).has_value());

    const auto all = store.list();
    REQUIRE(all.has_value());
    REQUIRE(all->size() == 1U);
    CHECK((*all)[0].title == attack);
    CHECK((*all)[0].body == attack);
}

TEST_CASE("a deleted note is gone", "[store]") {
    auto store = openMemory();
    REQUIRE(store.add("keep", "").has_value());
    REQUIRE(store.add("drop", "").has_value());
    REQUIRE(store.remove(2).has_value());

    const auto all = store.list();
    REQUIRE(all.has_value());
    REQUIRE(all->size() == 1U);
    CHECK((*all)[0].title == "keep");
}
```
Every test opens its own private `":memory:"` database, so tests never share state or touch the disk, and they can run in any order. `openMemory` puts a `REQUIRE` in a helper: Catch2 allows assertions in functions called from a test case.

**File: `tests/test_filter.cpp`**
```cpp
#include "notes/NoteFilter.hpp"

#include <catch2/catch_test_macros.hpp>

#include <vector>

TEST_CASE("an empty needle matches everything", "[filter]") {
    CHECK(notes::containsIgnoreCase("anything", ""));
    CHECK(notes::containsIgnoreCase("", ""));
}

TEST_CASE("matching ignores ASCII case", "[filter]") {
    CHECK(notes::containsIgnoreCase("Shopping List", "shop"));
    CHECK(notes::containsIgnoreCase("Shopping List", "LIST"));
    CHECK_FALSE(notes::containsIgnoreCase("Shopping List", "lists"));
}

TEST_CASE("visibleNotes keeps the order and looks at title and body", "[filter]") {
    const std::vector<notes::Note> all{
        {1, "Shopping", "milk", false},
        {2, "Ideas", "buy a lamp", false},
        {3, "Hello", "wave", true},
    };
    const auto shown = notes::visibleNotes(all, "BUY");
    REQUIRE(shown.size() == 1U);
    CHECK(shown[0]->id == 2);
    CHECK(notes::visibleNotes(all, "").size() == 3U);
    CHECK(notes::visibleNotes(all, "zzz").empty());
}
```

### Step 5. Take your break
You have written the core (store, validation, filter) and its tests. Do not build yet: `CMakeLists.txt` lists `src/main.cpp` and `src/app/NotesApp.cpp`, and CMake stops at configure time when a listed source file does not exist. Save everything and rest. The first configure (next sitting) is slow anyway; if you want to use the break well, you can start it after Step 7 and let it run.

**Predict first** (for the next sitting): how many test cases do the three test files hold (count the `TEST_CASE` lines: 4 + 7 + 3), and what will `ctest` say?

### Step 6. The application class
**File: `src/app/NotesApp.hpp`**
```cpp
#pragma once

#include "app/Platform.hpp"
#include "notes/NoteStore.hpp"

#include <array>
#include <string>
#include <string_view>
#include <vector>

namespace notes {

class NotesApp {
public:
    explicit NotesApp(NoteStore store);

    // Runs until the window is closed. Returns the process exit code.
    int run();

private:
    void drawFrame();
    void drawAddForm();
    void drawNotes();
    void reload();
    void remember(const Result<void>& result, std::string_view success);

    platform::SdlRuntime sdl_;
    platform::Window window_;
    platform::ImGuiLayer imgui_;
    NoteStore store_;
    std::vector<Note> notes_;
    std::array<char, 128> title_{};
    std::array<char, 2048> body_{};
    std::array<char, 64> filter_{};
    std::string status_;
    bool quit_{false};
};

}  // namespace notes
```
`NotesApp` receives an already opened `NoteStore` (dependency passed in, not created inside), so `main` decides where the file lives and a test could pass an in-memory store. `notes_` is the in-memory copy of the table that the frame draws; `reload()` refreshes it after every change. The three `std::array<char, N>` are the text buffers of the three input fields, with fixed sizes (128 for titles, 2048 for body text, 64 for the search text).

**File: `src/app/NotesApp.cpp`**
```cpp
#include "app/NotesApp.hpp"

#include "notes/NoteFilter.hpp"

#include <iostream>
#include <optional>
#include <utility>

namespace notes {
namespace {

// People see the reason for a refused note; database details go to the console only.
std::string userMessage(const Error& error) {
    if (error.kind == ErrorKind::Database) {
        std::cerr << "database error: " << error.message << '\n';
        return "The notes database reported a problem. Details are in the console.";
    }
    return error.message;
}

}  // namespace

NotesApp::NotesApp(NoteStore store)
    : window_{"Pocket Notes", 900, 640}, imgui_{window_, window_.displayScale()}, store_{std::move(store)} {
    reload();
}

int NotesApp::run() {
    while (!quit_) {
        SDL_Event event;
        while (SDL_PollEvent(&event)) {
            imgui_.processEvent(event);
            const bool closeRequested = event.type == SDL_EVENT_QUIT ||
                                        (event.type == SDL_EVENT_WINDOW_CLOSE_REQUESTED &&
                                         event.window.windowID == SDL_GetWindowID(window_.window()));
            if (closeRequested) {
                quit_ = true;
            }
        }
        if ((SDL_GetWindowFlags(window_.window()) & SDL_WINDOW_MINIMIZED) != 0) {
            SDL_Delay(50);
            continue;
        }
        imgui_.beginFrame();
        drawFrame();
        imgui_.endFrame(window_.renderer());
    }
    return 0;
}

void NotesApp::reload() {
    auto all = store_.list();
    if (all) {
        notes_ = std::move(*all);
    } else {
        status_ = userMessage(all.error());
    }
}

void NotesApp::remember(const Result<void>& result, std::string_view success) {
    if (result) {
        status_ = std::string{success};
    } else {
        status_ = userMessage(result.error());
    }
    reload();
}

void NotesApp::drawFrame() {
    const ImGuiViewport* viewport = ImGui::GetMainViewport();
    ImGui::SetNextWindowPos(viewport->WorkPos);
    ImGui::SetNextWindowSize(viewport->WorkSize);
    constexpr ImGuiWindowFlags kFlags =
        ImGuiWindowFlags_NoDecoration | ImGuiWindowFlags_NoMove | ImGuiWindowFlags_NoSavedSettings;
    if (ImGui::Begin("Pocket Notes", nullptr, kFlags)) {
        ImGui::TextUnformatted("Pocket Notes");
        ImGui::Separator();
        drawAddForm();
        ImGui::Separator();
        ImGui::InputText("Search", filter_.data(), filter_.size());
        drawNotes();
        ImGui::Separator();
        if (!status_.empty()) {
            ImGui::TextUnformatted(status_.c_str());
        }
        if (ImGui::Button("Quit")) {
            quit_ = true;
        }
    }
    ImGui::End();
}

void NotesApp::drawAddForm() {
    ImGui::InputText("Title", title_.data(), title_.size());
    ImGui::InputTextMultiline("Body", body_.data(), body_.size(), ImVec2{0.0F, ImGui::GetTextLineHeight() * 5.0F});
    if (ImGui::Button("Add note")) {
        const auto added = store_.add(std::string_view{title_.data()}, std::string_view{body_.data()});
        if (added) {
            title_.fill('\0');
            body_.fill('\0');
            status_ = "Note added.";
            reload();
        } else {
            status_ = userMessage(added.error());
        }
    }
}

void NotesApp::drawNotes() {
    const auto shown = visibleNotes(notes_, std::string_view{filter_.data()});
    ImGui::Text("%d of %d notes shown", static_cast<int>(shown.size()), static_cast<int>(notes_.size()));

    std::optional<std::pair<long long, bool>> pinChange;
    std::optional<long long> removeId;
    for (const Note* note : shown) {
        ImGui::PushID(static_cast<int>(note->id));
        bool pinned = note->pinned;
        if (ImGui::Checkbox("Pinned", &pinned)) {
            pinChange = std::make_pair(note->id, pinned);
        }
        ImGui::SameLine();
        ImGui::TextUnformatted(note->title.c_str());
        ImGui::SameLine();
        if (ImGui::SmallButton("Delete")) {
            removeId = note->id;
        }
        ImGui::TextWrapped("%s", note->body.c_str());
        ImGui::Separator();
        ImGui::PopID();
    }
    // Change the database only after the loop: the pointers in `shown` point into notes_, which reload() replaces.
    if (pinChange) {
        remember(store_.setPinned(pinChange->first, pinChange->second), "Pin changed.");
    }
    if (removeId) {
        remember(store_.remove(*removeId), "Note deleted.");
    }
}

}  // namespace notes
```

### Step 7. `main`
**File: `src/main.cpp`**
```cpp
#include "app/NotesApp.hpp"

#include <SDL3/SDL.h>

#include <exception>
#include <iostream>
#include <memory>
#include <string>
#include <string_view>
#include <utility>

int main(int argc, char** argv) {
    try {
        std::string databasePath = ":memory:";
        const bool inMemory = argc > 1 && std::string_view{argv[1]} == "--memory";
        if (!inMemory) {
            const std::unique_ptr<char, decltype(&SDL_free)> folder{SDL_GetPrefPath("code101", "pocket-notes"), &SDL_free};
            if (!folder) {
                std::cerr << "cannot find a folder for the notes; run with --memory to try the app without saving\n";
                return 1;
            }
            databasePath = std::string{folder.get()} + "notes.db";
        }

        auto store = notes::NoteStore::open(databasePath);
        if (!store) {
            std::cerr << "cannot open the notes database: " << store.error().message << '\n';
            return 1;
        }
        notes::NotesApp app{std::move(*store)};
        return app.run();
    } catch (const std::exception& error) {
        std::cerr << "fatal: " << error.what() << '\n';
        return 1;
    }
}
```
`SDL_GetPrefPath("code101", "pocket-notes")` returns the per-user "preferences" folder for this app (on Windows under `%APPDATA%`, on Linux under `~/.local/share`, on macOS under `~/Library/Application Support`), creating it if needed, as a string that **you must free with `SDL_free`**: the `unique_ptr` with `decltype(&SDL_free)` as its deleter does it (lesson 05). The argument `--memory` opens a throw-away database instead, which is handy for trying the app without leaving a file.

## Run it

### Part A. The whole build and the tests
Windows PowerShell shown (Linux `linux`, macOS `macos`), in `lesson11`:

**File: terminal (not a saved file)**
```text
cmake --preset windows
cmake --build --preset windows-debug
ctest --preset windows
```
What you see: the configure output lists `sdl3`, `imgui`, `sqlite3`, `tl-expected` and `catch2` and ends with `-- Generating done`; the build ends without a line containing `error`. Expected `ctest` tail (typical; 4 + 7 + 3 test cases):

**File: terminal output (typical, not exact)**
```text
100% tests passed, 0 tests failed out of 14
```
(The exercise adds four more cases, 18 in total.)

### Part B. The app
**File: terminal (not a saved file)**
```text
.\build\windows\out\pocket_notes.exe --memory
```
(Linux `./build/linux/out/pocket_notes --memory`; macOS `./build/macos/out/pocket_notes --memory`.) Without `--memory` the notes are saved in the user folder given by `SDL_GetPrefPath`, in the file `notes.db`. What you should see: a window "Pocket Notes" with a **Title** field, a multi-line **Body** field and an **Add note** button; below it a **Search** field; then "0 of 0 notes shown". Adding a note with title `Shopping` and body `milk` shows "Note added." and one entry: a **Pinned** checkbox, the title, a **Delete** button, and the body wrapped below. Clicking **Add note** with an empty title shows "title must not be empty". Typing `mil` into **Search** keeps the entry (it matches the body, ignoring case); typing `zzz` shows "0 of 1 notes shown". Ticking **Pinned** moves the note to the top; **Delete** removes it.

### Part C. The sanitizers (Linux, macOS, or WSL on Windows)
On Windows, use the Ubuntu of [lesson 08, Part B](../phase-2-tools-and-quality/08-unit-tests-and-sanitizers.md#part-b-the-sanitizers-linux-macos-or-wsl-on-windows) (WSL, build tools and vcpkg installed there). SDL3 needs the Linux packages of lesson 10 in Ubuntu too, because the whole project is configured: `sudo apt install libx11-dev libxft-dev libxext-dev libwayland-dev libxkbcommon-dev libegl1-mesa-dev libibus-1.0-dev`. Copy this project into Ubuntu and go into it:

**File: terminal (Ubuntu, not a saved file)**
```bash
WINHOME="$(wslpath "$(powershell.exe -NoProfile -Command 'Write-Output $HOME' | tr -d '\r')")"
mkdir -p ~/lesson11
cp -r "$WINHOME/code101/cpp201/lesson11/." ~/lesson11/
rm -rf ~/lesson11/build ~/lesson11/vcpkg_installed
cd ~/lesson11
```
Then run the commands below (macOS: replace `linux-asan` by `macos-asan`):

**File: terminal (not a saved file)**
```text
cmake --preset linux-asan
cmake --build --preset linux-asan
ctest --preset linux-asan
```
The tests should pass: the `ctest` tail reads `100% tests passed, 0 tests failed out of 14` with no sanitizer report. Running the app under the sanitizers works too (it needs a desktop session); reports that point into system or graphics libraries are not yours, so look for stack frames inside `src/`.

## How it works
1. **Layers and the dependency rule.** `main` → `NotesApp` → `NoteStore` → `Database`. Each layer calls only downward. `notes_core` has no SDL or ImGui include; you can check this by reading its sources. That is why `notes_tests` builds and runs on a machine without a screen.
2. **Errors cross layers as values.** The database returns `Result`, the store passes failures up with `propagate`, and only the outermost function that talks to the person (`userMessage`) decides what to show: validation reasons go to the screen, database details go to the console. A person never needs to see SQL error text, and an attacker never learns table names from the UI.
3. **Ownership.** `main` owns the folder string (`unique_ptr` + `SDL_free`); `NotesApp` owns its `NoteStore` (moved in), which owns the `Database`, which owns the connection. Nothing is shared, nothing is raw, and the destruction order is the reverse of the construction order.
4. **Data flow of one click.** The frame loop runs `drawNotes`, which draws from `notes_` (a copy of the table). A click only records an *intention* (`pinChange`, `removeId`). After the loop, `remember` runs the store call, shows the outcome in `status_` and calls `reload()`, which replaces `notes_`. The next frame draws the new state. The UI never edits `notes_` directly, so the screen cannot show something the database does not have.
5. **Cost.** `reload()` reads the whole table after every change. For a few thousand notes that is fine; for hundreds of thousands you would page the query or update the copy in place. Say so in the code review; measure before optimising.
6. **Bounded input everywhere.** Field buffers are fixed (128, 2048, 64 bytes), `validateNote` caps title and body, the database has `CHECK` rules, and the filter works on views. There is no code path in which user input grows without a limit.

**Security checklist for this app** (what is done, and what is not):
- Done: bound parameters only (lesson 09); user text is never a format string or label (lesson 10); inputs and sizes bounded; database file in a per-user folder; no secrets, no network.
- Not done, and said honestly: the file is **not encrypted** (anyone who can read the user's folder can read the notes); the folder permissions are whatever the operating system gives a new folder in the user's profile; there is no backup or migration (`PRAGMA user_version`) yet; no code signing or installer ([capstone chapter 05](../../../../capstones/desktop-cpp/tutorials/phase-5-ship/05-hardening-and-packaging.md) shows CPack and the limits of a ZIP).

**Accessibility notes (honest version).** The app can be driven by keyboard alone (Tab, Space, Enter), follows the display scale, and shows every state as words (the "Pinned" checkbox has a visible label; counts and status are text). Dear ImGui does **not** expose an accessibility tree, so screen readers cannot read it. If Pocket Notes were a product for the public, the view layer (`NotesApp` and `Platform.hpp`) would be rewritten in Qt or a native toolkit; the core and its tests stay as they are, which is the purpose of the layers.

**Why this, not that**

| Decision | Chosen | Alternative | Reason |
|---|---|---|---|
| Where tests run | `notes_core` library, in-memory SQLite | Tests that open the window | Fast, no display needed, no files left behind |
| UI state | Copy of the table in `notes_` | Query the database inside the draw loop | One predictable read per change; the UI cannot hit the database 60 times a second |
| Search | Filter in memory with a range view | `WHERE title LIKE ...` in SQL | Simple, no wildcard escaping; fine for small data. Use SQL for large tables |
| Error display | Reason for refusals, generic text for database errors | Show every message | Avoids leaking internals; details still reach the console |
| Ownership of the store | Passed into `NotesApp` | A global `NoteStore` | No hidden dependency; testable; destroyed in order |

## Try it

**Rung 1, guided (test first).** The exercise is an overlay: one new test file and one changed header. Make your working copy `try11` of the finished project (without the build output). **Windows PowerShell:**

**File: terminal (not a saved file)**
```powershell
Set-Location "$HOME/code101/cpp201"
Copy-Item -Recurse lesson11 try11
Remove-Item -Recurse -Force try11/build, try11/vcpkg_installed -ErrorAction SilentlyContinue
Set-Location try11
```
**macOS/Linux:**

**File: terminal (not a saved file)**
```bash
cd "$HOME/code101/cpp201"
cp -r lesson11 try11
rm -rf try11/build try11/vcpkg_installed
cd try11
```
Add the test file below as `try11/tests/test_validation_control.cpp`, configure again, build, and run `ctest`. **Two of its four tests fail**: that is the starting point ("red"). Then change `validateNote` in `src/notes/Validation.hpp` so that a title containing a control character (any byte below 0x20 or the byte 0x7F) is refused with `ErrorKind::Invalid`, until everything passes. Why this rule? A title with a line break or a NUL byte can break layouts, logs and exports. (The body may keep line breaks.)

**File: `try11/tests/test_validation_control.cpp (starter)`**
```cpp
#include "notes/Validation.hpp"

#include <catch2/catch_test_macros.hpp>

#include <string_view>

TEST_CASE("a title with a line break is refused", "[validation][control]") {
    const auto result = notes::validateNote("two\nlines", "");
    REQUIRE_FALSE(result.has_value());
    CHECK(result.error().kind == notes::ErrorKind::Invalid);
}

TEST_CASE("a title with a tab or a NUL byte is refused", "[validation][control]") {
    CHECK_FALSE(notes::validateNote("a\tb", "").has_value());
    CHECK_FALSE(notes::validateNote(std::string_view{"a\0b", 3}, "").has_value());
}

TEST_CASE("a title with ordinary punctuation is accepted", "[validation][control]") {
    CHECK(notes::validateNote("Buy: milk, eggs (2) - today!", "").has_value());
}

TEST_CASE("a body may contain line breaks", "[validation][control]") {
    CHECK(notes::validateNote("list", "milk\neggs\n").has_value());
}
```
Expected `ctest` result before your change (typical): a summary such as `89% tests passed, 2 tests failed out of 18`. After your change: `100% tests passed, 0 tests failed out of 18`.

**Rung 2, change.** Add a "Clear search" button next to the **Search** field that empties `filter_`. Which layer changes? Which tests change? (Answer for yourself before you start.)

**Rung 3, stretch (optional).** Add a note **edit** feature: a store method `update(id, title, body)` (with its tests first, including "unknown id" and "invalid title leaves the old note unchanged"), then a small **Edit** button in the UI. Decide how the UI shows which note is being edited, and write down what you would do for keyboard users.

<details><summary>Solution (Rung 1)</summary>

The test file is the starter above. The finished `src/notes/Validation.hpp`:

**File: `try11/src/notes/Validation.hpp (solution)`**
```cpp
#pragma once

#include "core/Result.hpp"

#include <algorithm>
#include <cstddef>
#include <string_view>

namespace notes {

constexpr std::size_t kMaxTitleBytes = 100;
constexpr std::size_t kMaxBodyBytes = 10'000;

[[nodiscard]] inline bool hasControlCharacter(std::string_view text) {
    return std::ranges::any_of(text, [](char character) {
        const auto byte = static_cast<unsigned char>(character);
        return byte < 0x20 || byte == 0x7F;
    });
}

[[nodiscard]] inline Result<void> validateNote(std::string_view title, std::string_view body) {
    if (title.empty()) {
        return fail(ErrorKind::Invalid, "title must not be empty");
    }
    if (title.size() > kMaxTitleBytes) {
        return fail(ErrorKind::Invalid, "title is longer than 100 bytes");
    }
    if (hasControlCharacter(title)) {
        return fail(ErrorKind::Invalid, "title must not contain control characters");
    }
    if (body.size() > kMaxBodyBytes) {
        return fail(ErrorKind::Invalid, "body is longer than 10000 bytes");
    }
    return {};
}

}  // namespace notes
```
The check goes after the length checks so that a very long title is refused before it is scanned. Because the rule lives in the core, `NotesApp` needed no change at all: that is the layered design paying off. The finished overlay (this header and the test file) is in `exercise/solution`.

</details>

## Check yourself
1. Why is `notes_core` a separate library from the executable?
   <details><summary>Answer</summary>So that the tests can link it without SDL, Dear ImGui or a window, and so the layers cannot depend on each other by accident.</details>
2. Why does `NotesApp` store `const Note*` only inside one frame and not in a member?
   <details><summary>Answer</summary>The pointers point into <code>notes_</code>, which <code>reload()</code> replaces; a stored pointer would dangle.</details>
3. Predict: what does the user see if `store_.add` fails with a database error?
   <details><summary>Answer</summary>The generic sentence "The notes database reported a problem. Details are in the console."; the real message goes to <code>std::cerr</code>.</details>
4. Name two limits of the app that you would fix before giving it to many users.
   <details><summary>Answer</summary>Any two of: no screen-reader support, an unencrypted database file, no schema migration, no installer or signing.</details>

## Phase review (lessons 09 to 11)
1. Which two techniques together stop SQL injection in this app? <details><summary>Answer</summary>Bound parameters for values, and a fixed SQL text in the program.</details>
2. Why is `Statement` not allowed to outlive `Database`? <details><summary>Answer</summary>It keeps a non-owning pointer to the connection; closing the connection first would leave it dangling.</details>
3. What does `std::unique_ptr<char, decltype(&SDL_free)>` do in `main`? <details><summary>Answer</summary>It owns the folder string from `SDL_GetPrefPath` and calls `SDL_free` when the scope ends.</details>

## Level review (lessons 01 to 11)
1. Which lesson's tool would you use to return "a value or nothing", "one of three types", "a value or a reason"? <details><summary>Answer</summary>Lesson 01 (<code>optional</code>, <code>variant</code>) and lesson 06 (<code>expected</code>).</details>
2. Name two places in this project where a view or span replaces a copy. <details><summary>Answer</summary>The `string_view` parameters of `validateNote`, `add` and `containsIgnoreCase`, and the `std::span<const Note>` of `visibleNotes` and `NewNote` of `addAll`.</details>
3. Where do ownership types appear, and what rule do they enforce? <details><summary>Answer</summary>`unique_ptr` with custom deleters around SQLite and SDL handles, and move-only classes (`Database`, `Statement`, `Transaction`): every resource has exactly one owner.</details>

## Common mistakes
The messages are typical; exact wording depends on your tools.

| Symptom or error text | Cause | Fix |
|---|---|---|
| `fatal error: app/Platform.hpp: No such file or directory` | Step 1 files were not copied into `src/app` | Copy `Platform.hpp` from lesson 10 |
| `undefined reference` / `LNK2019` for `NoteStore::open` or `Database::open` | `src/db/Sqlite.cpp` or `src/notes/NoteStore.cpp` is missing from `notes_core` | Copy both files from lesson 09 |
| Build fails because `NotesApp.cpp` or `main.cpp` is missing | Steps 6 and 7 were skipped | Create both files (CMake needs every listed source file even to configure) |
| `ctest` reports `No tests were found!!!` | Tests not built, or Catch2 feature off | Build first; keep `default-features` and the `tests` feature |
| The app starts and immediately prints `SDL_Init failed` | No display (remote session, WSL without a graphical session) | Run in a desktop session |
| Notes disappear on every start | You used `--memory` | Start without the argument |
| `cannot open the notes database: open: ...` | The preference folder is read-only or the file is locked by another copy of the app | Close the other copy; check folder permissions |
| A new test file is not run | CMake did not re-run | Run the configure preset again |

## Best practice
Separate the code that decides (rules, storage) from the code that shows (window), test the first without the second, and let only the outermost layer turn errors into words for people. Source: C++ Core Guidelines, I.1 "Make interfaces explicit" and P.1 "Express ideas directly in code" https://isocpp.github.io/CppCoreGuidelines/CppCoreGuidelines#i1-make-interfaces-explicit; and the SQLite documentation on bound parameters https://www.sqlite.org/c3ref/bind_blob.html

## Going further
- The full capstone with an authenticated HTTP client, worker threads and packaging: [desktop-cpp](../../../../capstones/desktop-cpp/README.md) (chapters 04 and 05 are the natural next step).
- Packaging with CPack: https://cmake.org/cmake/help/latest/module/CPack.html
- Level 301 (concurrency and the memory model, coroutines, performance, plugin and ABI design, clang-tidy with the Core Guidelines): [C++ 301 lesson 01](../../301-super-hero-to-legendary/phase-1-advanced-language/01-compile-time-programming.md).

## Summary
- You assembled Pocket Notes from a tested core library, a SQLite store and a Dear ImGui front end.
- You kept the layers apart, with errors travelling as values and being translated only at the outermost layer.
- You ran 14 (later 18) Catch2 tests and wrote a failing test before the rule that fixes it.
- You reviewed the app for security and accessibility, including what it cannot do.
- You finished C++ 201: modern language features, tools and quality, and a desktop application with data.

## Next lesson
You have finished C++ 201. Continue with [C++ 301, lesson 01: compile-time programming](../../301-super-hero-to-legendary/phase-1-advanced-language/01-compile-time-programming.md), or work through the [desktop-cpp capstone](../../../../capstones/desktop-cpp/README.md): it adds HTTP, sign-in with PKCE and worker threads to the same ideas.

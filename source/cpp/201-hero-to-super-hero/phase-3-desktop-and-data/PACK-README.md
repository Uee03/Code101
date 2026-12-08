# C++ 201, Phase 3: Desktop and Data

Source pack for lessons 09 to 11 of **C++ 201 (Hero to Super Hero)**: SQLite from C++; a desktop window with SDL3 and Dear ImGui; and the project Pocket Notes that joins them with tests.
The optional source is also available at https://github.com/Uee03/Code101 under `source/cpp/201-hero-to-super-hero/phase-3-desktop-and-data/` (**Code > Download ZIP**, then extract the repository). Every new or changed file is shown in the lessons; lesson 11 reuses seven files unchanged from lessons 09 and 10 and says so.

| Folder | Lesson | You build / exercise | Program name |
|---|---|---|---|
| `09-sqlite-from-cpp` | SQLite from C++ | RAII wrappers over the SQLite C API, `NoteStore`, transactions, bound parameters / `pinMatching` | `notes_db` |
| `10-desktop-window-imgui` | A desktop window with Dear ImGui | to-do list window, model and view split / duplicate rule | `todo_desktop` |
| `11-project-pocket-notes` | Project: Pocket Notes | notes app: SQLite store, search, pin, delete, 14 Catch2 tests / control-character rule (tests first) | `pocket_notes`, `notes_tests` |

## Inside each lesson folder

| Folder or file | What it is |
|---|---|
| `code/` | Finished vcpkg project (`vcpkg.json`, `CMakePresets.json`, `CMakeLists.txt`, `src/`, and for lesson 11 `tests/`). |
| `exercise/starter/` | An **overlay**: only the files that change (its `README.md` says where to put them). |
| `exercise/solution/` | The answer, in the same form. Try first. |
| `verify.json` | Maintainer steps for a later check run. Learners can ignore this file. |

## How to build and run

1. Install vcpkg once (C++ 201 lesson 07, Step 1) and set `VCPKG_ROOT`; open a new terminal. On Linux (Ubuntu or Debian) install the SDL3 development packages first: `sudo apt install libx11-dev libxft-dev libxext-dev libwayland-dev libxkbcommon-dev libegl1-mesa-dev libibus-1.0-dev`; if the first configure still names a missing package, install that too.
2. From the `code` folder run the preset for your system, for example on Windows PowerShell:

```text
cmake --preset windows
cmake --build --preset windows-debug
.\build\windows\out\notes_db.exe
```

Use `todo_desktop.exe` for lesson 10 and `pocket_notes.exe` for lesson 11 (`pocket_notes.exe --memory` runs without saving). Linux uses the presets `linux` and `linux-debug`, macOS `macos` and `macos-debug`; the programs are in `build/<preset>/out`. Lesson 11 tests: `ctest --preset windows`; sanitizer presets `linux-asan` and `macos-asan` need GCC or Clang (WSL on Windows).
3. The first configure of lessons 10 and 11 builds SDL3 and Dear ImGui: 10 to 30 minutes. Lessons 10 and 11 open a window, so they need a desktop session.

The vcpkg baseline is `9eec002df1cd109f8f104cd966a763daf9751489` (release 2026.10.16), shared with the desktop capstone. The program `pocket_notes` saves notes in `notes.db` inside the folder returned by `SDL_GetPrefPath("code101", "pocket-notes")`: on Windows `%APPDATA%\code101\pocket-notes\`, on Linux `~/.local/share/code101/pocket-notes/`, on macOS `~/Library/Application Support/code101/pocket-notes/`. Delete that folder to remove the notes. The database file is not encrypted.

For an overlay exercise: copy the finished `code` folder (without `build` and `vcpkg_installed`), rename the copy `try09`, `try10` or `try11`, and copy the exercise files over it as the exercise `README.md` says.

## Needs

A C++20 compiler, CMake 3.28 or newer, Git, vcpkg, Ninja on Linux/macOS, a desktop session for lessons 10 and 11, and network access for the first configure. No accounts, no art. Dear ImGui has no screen-reader support (lesson 10 explains the choice and the alternative, Qt).
Complete Phases 1 and 2 first; terms continue in lesson order.
Lesson text: `tutorials/cpp/201-hero-to-super-hero/phase-3-desktop-and-data/` in the repository.

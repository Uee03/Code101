# C 201, Phase 3: Desktop

**Written (not run).** Nothing in this pack has been compiled or executed, and no window has been opened. The expected outputs in the lessons were derived by reading the code; the appearance of the windows is described, not captured.

Source pack for lessons 09 to 11 of **C 201 (Hero to Super Hero)**. The lessons are in `tutorials/c/201-hero-to-super-hero/phase-3-desktop/` of https://github.com/Uee03/Code101 (**Code > Download ZIP**, or `git clone`). Every file is shown in full in its lesson, so the pack is optional. It continues in the capstone `capstones/desktop-c` (SDL3, Nuklear, libcurl, cJSON).

## Prerequisites and extraction
C 101 finished and phases 1 and 2 of C 201 recommended. Lesson 09 needs only a C17 compiler. Lessons 10 and 11 also need **CMake 3.21 or newer, Git, vcpkg** (manifest mode, `VCPKG_ROOT` set) and, on Windows, the Microsoft compiler route (Build Tools for Visual Studio, "Desktop development with C++"). On Linux, vcpkg may ask for system packages for SDL3 (X11, Wayland, audio, `pkg-config` development packages). The first configure builds SDL3 from source, which takes minutes. Windows: right-click the ZIP, **Extract All**. macOS: double-click. Linux: `unzip`.

| Folder | Lesson | You build / exercise | Build and run (in `code/`) |
|---|---|---|---|
| `09-file-formats` | File formats: binary and text, byte order, versions | `scorefile` with a version 1 and 2 binary format and a text format, damaged-file tests / big-endian helpers | `gcc -std=c17 -Wall -Wextra -Wpedantic -o app main.c scorefile.c` |
| `10-window-and-event-loop-sdl3` | A window and an event loop with SDL3 | dot board window with keyboard and mouse / scripted event loop (console) | `cmake --preset default`, `cmake --build --preset default`, then run `build/default/dotboard` (Windows: `build\default\Debug\dotboard.exe`) |
| `11-project-dot-pad` | Project: Dot Pad | opaque `DotPad` model, binary save and load, 50-check test suite, `asan` preset / bounding box | tests alone: `gcc -std=c17 -Wall -Wextra -Wpedantic -Isrc -o test_dotpad tests/test_dotpad.c src/dotpad.c`; program: `cmake --preset default`, `cmake --build --preset default` |

Lesson 11 also: `ctest --test-dir build/default -C Debug --output-on-failure`, and the sanitizer build `cmake --preset asan`, `cmake --build --preset asan`.

## Inside each lesson folder
| Folder or file | What it is |
|---|---|
| `code/` | the finished source of the lesson (lessons 10 and 11 are CMake projects with `src/`, and lesson 11 also `tests/`) |
| `exercise/starter/` | starting point with TODO comments; copy the whole folder and rename it `tryNN` |
| `exercise/solution/` | the answer; try first |
| `verify.json` | maintainer checks for a later authorised run; the CMake steps need `VCPKG_ROOT` and a long first build; learners can ignore it |

The exercises are standard-library-only C files that need no SDL and no vcpkg. Lessons 09 and 11 create small files (`scores*.bin`, `scores.txt`, `bad_*.bin`, `dotpad.dpad`, `test_*.dpad`) in the folder where you run them; lessons 10 and 11 create `build/` and `vcpkg_installed/` inside the lesson folder, which `.gitignore` excludes.

## Accessibility
The windows can be used with the keyboard alone and offer a high-contrast palette, but they are drawn as pixels, so a screen reader cannot read them. The lessons say so; the capstone says the same.

## Verification and limits
Not compiled or run. Static check and pack building were not run either (author rule of this authoring block). SDL3 function names were read from the SDL3 wiki; vcpkg, SDL3 build times and first-run messages are unverified. No art, no secrets.

# C++ 201, Phase 2: Tools and Quality

Source pack for lessons 06 to 08 of **C++ 201 (Hero to Super Hero)**: errors with exceptions and `std::expected`; dependencies and CMake presets with vcpkg; unit tests with Catch2 and the sanitizers.
The optional source is also available at https://github.com/Uee03/Code101 under `source/cpp/201-hero-to-super-hero/phase-2-tools-and-quality/` (**Code > Download ZIP**, then extract the repository). Every file needed is shown in the lessons (lesson 08 lists four files it reuses unchanged from lesson 07).

| Folder | Lesson | You build / exercise | Program name |
|---|---|---|---|
| `06-errors-exceptions-and-expected` | Errors: exceptions and std::expected | percent parser with `std::expected` (C++23) and a throwing `Volume` / `parse_port` | `errors` |
| `07-vcpkg-and-cmake-presets` | Dependencies and CMake presets with vcpkg | JSON config reader with `nlohmann-json` and `tl::expected` / `describe` | `config_reader` |
| `08-unit-tests-and-sanitizers` | Unit tests and sanitizers | the same project plus Catch2 tests, sanitizer presets and a buggy demo / name rules (tests first) | `config_reader`, `config_tests`, `sanitizer_demo` |

## Inside each lesson folder

| Folder or file | What it is |
|---|---|
| `code/` | Finished project. Lesson 06 is `CMakeLists.txt` and `main.cpp`; lessons 07 and 08 are vcpkg projects (`vcpkg.json`, `CMakePresets.json`, `CMakeLists.txt`, `src/`, and for 08 `tests/` and `demo/`). |
| `exercise/starter/` | Lesson 06: a complete project to copy. Lessons 07 and 08: an **overlay** (only the files that change; its `README.md` says where to put them). |
| `exercise/solution/` | The answer, in the same form as the starter. Try first. |
| `verify.json` | Maintainer steps for a later check run. Learners can ignore this file. |

## How to build and run

**Lesson 06** (no libraries): from `code` run `cmake -S . -B build`, `cmake --build build`, then `.\build\out\errors.exe` (Windows PowerShell) or `./build/out/errors`. It needs a compiler with C++23 `std::expected` including the monadic functions (GCC 13, libc++ 17 or Visual Studio 2022 17.6, or newer); the program stops the build with a message if yours lacks it.

**Lessons 07 and 08** use vcpkg:

1. Install vcpkg once (lesson 07, Step 1) and set `VCPKG_ROOT`; open a new terminal.
2. From the `code` folder run the preset for your system, for example on Windows PowerShell:

```text
cmake --preset windows
cmake --build --preset windows-debug
.\build\windows\out\config_reader.exe
```

Linux uses `linux` and `linux-debug`, macOS `macos` and `macos-debug` (and `./build/<preset>/out/config_reader`). For the tests (lesson 08): `ctest --preset windows`. Sanitizer presets (`linux-asan`, `macos-asan`) need GCC or Clang; on Windows use WSL (lesson 08).

The first configure downloads and builds the libraries (nlohmann-json, tl-expected, Catch2): a few minutes. The vcpkg baseline is `9eec002df1cd109f8f104cd966a763daf9751489` (release 2026.10.16), shared with the desktop capstone.

For an overlay exercise: copy the finished `code` folder (without `build` and `vcpkg_installed`), rename the copy `try07` or `try08`, and copy the exercise files over it as the exercise `README.md` says.

## Needs

A C++20 compiler (C++23 for lesson 06 only), CMake 3.28 or newer, Git, vcpkg, and on Linux/macOS Ninja. Network access for the first configure. No accounts, no art.
Complete Phase 1 first; terms continue in lesson order.
Lesson text: `tutorials/cpp/201-hero-to-super-hero/phase-2-tools-and-quality/` in the repository.
Status: written, not yet run.

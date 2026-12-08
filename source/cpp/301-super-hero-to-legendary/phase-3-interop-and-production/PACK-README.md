# C++ 301, Phase 3: Interop and Production

**Verification.** The Windows steps of every lab of this phase (plain builds, the host, the Python script, the install and CPack steps) were run on Windows 11 (MSVC 19.52, CMake 4.3.1) on 2026-12-06; the live record is `docs/VERIFY-STATUS.md` in the repository. The MSVC `/analyze` recipe is the one of the desktop-cpp capstone. clang-tidy, libFuzzer, the hardening-flag checks on Linux and all Linux and macOS commands were not run. If a result differs on your machine, trust your tool's real output.

Source pack for lessons 07 to 09 of **C++ 301 (Super Hero to Legendary)**: the C ABI, shared libraries and plugins; enforcement, hardening and fuzzing; packaging and the production review.
The optional source is also available at https://github.com/Uee03/Code101 under `source/cpp/301-super-hero-to-legendary/phase-3-interop-and-production/` (**Code > Download ZIP**, then extract the repository). Every file needed is shown in the lessons.

| Folder | Lesson | You build / exercise | Programs |
|---|---|---|---|
| `07-c-abi-shared-libraries-and-plugins` | The C ABI, shared libraries and plugins | `wordstat` shared library with a C header, `host` that loads it at run time, a Python `ctypes` script / Python `most_common` call | `wordstat` (library), `host` |
| `08-enforcement-hardening-and-fuzzing` | Enforcement, hardening and fuzzing | weak `legacy_parse` and safe `parse_record`, `.clang-tidy`, hardening flags, libFuzzer targets / round-trip check | `guarded`, `fuzz_record`, `fuzz_legacy` (Linux, Clang), `roundtrip` |
| `09-packaging-and-the-production-review` | Packaging and the production review | `ledger` library with install/export/CPack, a `consumer` project, the level checklist / review of a flawed program | `consumer`, `review` |

## Inside each lesson folder

| Folder or file | What it is |
|---|---|
| `code/` | Finished project. |
| `exercise/starter/` | Buildable (or runnable, for the Python exercise) starting point with TODO markers; copy the whole folder. |
| `exercise/solution/` | Complete answer. Try first. |
| `verify.json` | Maintainer steps for a later check run (Windows commands). Learners can ignore this file. |

In lesson 08 the file `record.hpp` is the same in `code/src`, `starter` and `solution` (the lesson says so).

## How to build and run

Every project here is a plain CMake project (no vcpkg): `cmake -S . -B build`, then `cmake --build build --config Release` (on Linux and macOS add `-DCMAKE_BUILD_TYPE=Release` to the first command and omit `--config`). The folder, commands and the program names are in each lesson.

- **Lesson 07:** `.\build\out\host.exe .\build\out\wordstat.dll` on Windows (`./build/out/host ./build/out/libwordstat.so` on Linux). Python 3.8 or newer, 64-bit, for `python\use_wordstat.py`.
- **Lesson 08:** the plain build and `guarded` run on Windows. clang-tidy (Ninja generator) and the libFuzzer targets need Clang and are **not run on Windows**; the MSVC `/analyze` recipe is the one used in the desktop-cpp capstone.
- **Lesson 09:** build, `cmake --install build --config Release --prefix <folder>`, then configure `consumer` with `-DCMAKE_PREFIX_PATH=<folder>`; `cpack --config build\CPackConfig.cmake -C Release -B build` makes the ZIP.

To do an exercise, copy the `starter` folder and rename it `try07`, `try08` or `try09` next to your lesson folders (the try folder must directly contain its files).

## Needs

- A C++20 compiler (Visual Studio 2022 or newer, GCC 11+, Clang 14+) and CMake 3.28 or newer, both from C++ 101 lesson 01.
- Lesson 07: Python 3.8 or newer, 64-bit (`python --version`). Lesson 08: clang-tidy 18 or newer, Clang with libFuzzer and Ninja on Linux, macOS or Ubuntu in WSL 2 (install and check commands in the lesson's "Before you start"). Lesson 09: nothing besides CMake (`cmake --install` and `cpack` come with it).
- Complete C++ 201 first, and lesson 04 to 06 of this level for context; the glossary is `tutorials/cpp/GLOSSARY.md`.

## Limits

Loading code at run time, installing, signing and fuzzing have security consequences: the lessons explain them, and only the commands marked as run on Windows have a chance to run there. Nothing in this pack starts a server or a container.

Lesson text: `tutorials/cpp/301-super-hero-to-legendary/phase-3-interop-and-production/` in the repository.

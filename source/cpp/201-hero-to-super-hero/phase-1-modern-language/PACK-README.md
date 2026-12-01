# C++ 201, Phase 1: Modern Language

Source pack for lessons 01 to 05 of **C++ 201 (Hero to Super Hero)**: optional, variant and structured bindings; `string_view` and `span`; STL algorithms and ranges; templates and concepts; move semantics and smart pointers.
The optional source is also available at https://github.com/Uee03/Code101 under `source/cpp/201-hero-to-super-hero/phase-1-modern-language/` (**Code > Download ZIP**, then extract the repository). Every file needed is shown in the lessons.

| Folder | Lesson | You build / exercise | Program name |
|---|---|---|---|
| `01-optional-variant-bindings` | Optional, variant and structured bindings | settings reader / `find_int` | `values` |
| `02-views-string-view-span` | Views: string_view and span | views-based settings parser / `first_word`, `tail` | `views` |
| `03-algorithms-and-ranges` | STL algorithms and ranges | leaderboard with projections and a view pipeline / sort by name, `middle_names` | `players` |
| `04-templates-and-concepts` | Templates and concepts | `average`, `show`, `describe`, `BoundedStack<T>` / constrained `largest` | `generics` |
| `05-move-semantics-and-smart-pointers` | Move semantics and smart pointers | copy and move trace, `unique_ptr` deleter, `shared_ptr` and `weak_ptr` / `Meter` move constructor | `ownership` |

## Inside each lesson folder

| Folder or file | What it is |
|---|---|
| `code/` | Finished project: `CMakeLists.txt` and `main.cpp`. |
| `exercise/starter/` | Runnable starting point with TODO markers; copy the whole folder. |
| `exercise/solution/` | Complete answer, also independently buildable. Try first. |
| `verify.json` | Maintainer steps for a later check run. Learners can ignore this file. |

## How to build and run any project

1. You need a C++20 compiler (GCC 11+, Clang 14+ with libstdc++ 11+ or libc++ 16+, Visual Studio 2022) and CMake 3.28 or newer (C++ 101 lesson 01).
2. Extract the downloaded repository ZIP: Windows right-click > **Extract All** > **Extract**; macOS double-click; Linux **Extract Here** or `unzip`.
3. Open one `code` folder in VS Code (**File > Open Folder**) and select **Terminal > New Terminal**. Confirm the folder with `Get-Location` (PowerShell) or `pwd` (macOS/Linux).
4. Run the two commands in that folder (MSYS2 users add `-G Ninja` to the first):

```text
cmake -S . -B build
cmake --build build
```

5. Run the program. Windows PowerShell: `.\build\out\NAME.exe`; macOS/Linux: `./build/out/NAME` (`NAME` from the table above).

To do an exercise, copy the `starter` folder and rename it `try01` for lesson 01 (use `try02` ... `try05` for the others), next to your lesson folders. The try folder must directly contain `CMakeLists.txt`. Open the try folder alone in VS Code, edit, save, build and run there.

## Needs

- Lessons 01 to 05 use only the standard library, no downloads at run time, no art, no accounts.
- Lesson 04 uses concepts (GCC 10+, Clang 14+, MSVC 2019 16.3+); lesson 03 uses `<ranges>` (a complete C++20 standard library: libc++ 16+ on Clang).
- Complete C++ 101 first; terms continue in lesson order. The glossary is `tutorials/cpp/GLOSSARY.md`.

Lesson text: `tutorials/cpp/201-hero-to-super-hero/phase-1-modern-language/` in the repository.
Status: written, not yet run.

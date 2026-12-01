# C: 101 Zero to Hero and 201 Hero to Super Hero

Two levels of the C track, both desktop-focused and written for C17. Pick the level that fits you.

| Level | For | Lessons | Plan and status |
|---|---|---|---|
| [C 101: Zero to Hero](#c-101-zero-to-hero) | complete beginners from any field | 12, console programs, standard library only | [_BRIEF-101.md](_BRIEF-101.md), [_STATE-101.md](_STATE-101.md) |
| [C 201: Hero to Super Hero](#c-201-hero-to-super-hero) | finished 101 (or 1 to 2 years of C) | 11, data structures, safety and tools, a desktop program with SDL3 | [_BRIEF-201.md](_BRIEF-201.md), [_STATE-201.md](_STATE-201.md) |

The glossary for both levels is [GLOSSARY.md](GLOSSARY.md).

## C 101: Zero to Hero

For complete beginners from any field. Start at 01 and work in order (each lesson links its recommended earlier lessons, but you may pick any order).
Language standard: **C17**. Console programs only, portable across Windows, macOS and Linux. Standard library only.

> **Draft: written but not yet run.** Every lesson in this track was prepared by reading the code and the official documentation. Nothing has been compiled or executed yet. If your tool prints something different, trust your tool and report it.

| Lesson | Read | Phase |
|---|---|---|
| 01 | [Hello, C: install and first program](101-zero-to-hero/phase-1-foundations/01-hello-c.md) | foundations |
| 02 | [Types, printf and scanf](101-zero-to-hero/phase-1-foundations/02-types-printf-scanf.md) | foundations |
| 03 | [Making decisions](101-zero-to-hero/phase-1-foundations/03-making-decisions.md) | foundations |
| 04 | [Loops](101-zero-to-hero/phase-1-foundations/04-loops.md) | foundations |
| 05 | [Functions](101-zero-to-hero/phase-2-building-blocks/05-functions.md) | building-blocks |
| 06 | [Arrays and strings](101-zero-to-hero/phase-2-building-blocks/06-arrays-and-strings.md) | building-blocks |
| 07 | [Pointers](101-zero-to-hero/phase-2-building-blocks/07-pointers.md) | building-blocks |
| 08 | [Structs](101-zero-to-hero/phase-2-building-blocks/08-structs.md) | building-blocks |
| 09 | [Headers and multiple files](101-zero-to-hero/phase-2-building-blocks/09-headers-and-multiple-files.md) | building-blocks |
| 10 | [Memory and common bugs](101-zero-to-hero/phase-3-real-programs/10-memory-and-bugs.md) | real-programs |
| 11 | [Files](101-zero-to-hero/phase-3-real-programs/11-files.md) | real-programs |
| 12 | [Project: expense tracker](101-zero-to-hero/phase-3-real-programs/12-expense-tracker.md) | real-programs |

## How every lesson works

The source is optional: each lesson shows every file in full, plus the exercise starter and the changed regions of the solution. Start with lesson 01 to install a C compiler and CMake.

### Get the optional source

Open https://github.com/Uee03/Code101 and choose **Code > Download ZIP**. Or, if you already use Git, run `git clone https://github.com/Uee03/Code101.git` in a folder where you keep projects. Git is not needed for this course.

Extract the downloaded ZIP: **Windows**, right-click > **Extract All** > **Extract**; **macOS**, double-click; **Linux**, right-click > **Extract Here**, or run `unzip Code101-main.zip` in Downloads (use the real downloaded filename if it differs). The lessons' source is in `source/c/101-zero-to-hero/phase-1-foundations`, `phase-2-building-blocks` and `phase-3-real-programs`. Each lesson's **Before you start** gives its full source path.

### Working folder

Type your own examples in a fresh folder outside the source download. These are exactly lesson 01's folder steps. Later lessons repeat them with `lesson01` replaced by the folder name that lesson lists.

From any folder, **Windows PowerShell**:

**File: terminal (not a saved file)**
```powershell
New-Item -ItemType Directory -Force -Path "$HOME/code101/c/lesson01" | Out-Null
Set-Location "$HOME/code101/c/lesson01"
```

**macOS/Linux**:

**File: terminal (not a saved file)**
```bash
mkdir -p "$HOME/code101/c/lesson01"
cd "$HOME/code101/c/lesson01"
```

These commands create and select the folder and print nothing when they work. `$HOME` means your personal folder. `Set-Location` is PowerShell's `cd`; `New-Item` creates the folder, `-Force` accepts an existing one, `-Path` gives its location and `| Out-Null` hides the creation summary. `mkdir -p` creates a folder and any missing parent folders on macOS/Linux.

Open that single folder in your editor (in VS Code: **File > Open Folder**, then **Terminal > New Terminal**). The Explorer is the file list on the left; hover over the folder name for **New File** (page with a plus) and **New Folder** (folder with a plus). Create each file with its shown name and save with **Ctrl+S** (Windows/Linux) or **Cmd+S** (macOS); a dot on the editor tab means "not saved". On Windows turn on **File Explorer > View > Show > File name extensions** so a file named `main.c` is not really `main.c.txt`.

Check where you are with `Get-Location` (PowerShell) or `pwd` (macOS/Linux). The prompt usually shows the current folder before `>` or `$` (sometimes `%` on macOS). If you are elsewhere, use the lesson's recovery command, for example `cd "$HOME/code101/c/lesson02"`.

### Build and run

A **compiler** turns your `.c` text files into a program the computer can run. Pick the row that matches the tool you installed in lesson 01. Every lesson says `FILES` or names the files; `app` is the name of the finished program.

| Your tool | Build (run in the folder that holds the `.c` files) | Run |
|---|---|---|
| gcc or clang: Linux, macOS, Windows with MSYS2 | `gcc -std=c17 -Wall -Wextra -o app main.c` | macOS/Linux `./app`; Windows PowerShell `.\app` |
| Microsoft C compiler `cl` (Windows, "Developer PowerShell for VS") | `cl /nologo /std:c17 /W4 /D_CRT_SECURE_NO_WARNINGS /Fe:app.exe main.c` | `.\app` |

What the flags mean:

- `-std=c17` / `/std:c17`: use the 2017 version of the C language.
- `-Wall -Wextra` / `/W4`: show helpful **warnings**, messages about code that compiles but is probably a mistake. Read them: they find many beginner bugs.
- `-o app` / `/Fe:app.exe`: name the finished program `app` (on Windows it becomes `app.exe`; typing `.\app` runs it).
- `/D_CRT_SECURE_NO_WARNINGS` (Microsoft only): hide Microsoft's extra notices about `scanf`, `fopen` and `strcpy`, which are standard C. It is not a security setting; later lessons explain how to use those functions safely.

When a lesson has several files, list them all: `gcc -std=c17 -Wall -Wextra -o app main.c extra.c`. `cl` also leaves `.obj` files in the folder; they are harmless intermediate files.

If the compiler prints **nothing** and returns to the prompt, the build worked. A message containing `error` means no program was made; read the first error first and fix it, then build again.

### Exercise folders

The lesson shows the full starter files, so no download is necessary. To type them yourself, create the folder named in the lesson (for example `try02`) next to `lesson02`, open it alone in your editor, and create the files shown.

If you have the source, **copy the `starter` folder and rename it `try02`** (use the name the lesson gives). In your file manager select `exercise/starter`, copy it, go to `$HOME/code101/c`, paste it, then rename the pasted folder. Do not create `try02` and paste `starter` inside it: the `.c` files must sit directly in `try02`.

Open only the try folder, edit, save, build and run with the commands in the lesson. Try before opening the solution. Never put the starter and solution in the same folder: two `main` functions conflict.

### Safety habits used in every lesson

- Every `scanf` result is checked; every size is limited (`%19s`, `fgets` with a size); every `malloc` result is checked.
- Programs only create files in their own folder and never ask for passwords, accounts or the network.

## C 201: Hero to Super Hero

For developers who finished C 101 (or have one to two years of C): you know functions, pointers, structs, `malloc`/`free`, files, headers, a Makefile and CMake. Language standard: **C17**. The lessons explain the *why*, compare alternatives ("Why this, not that"), draw the structure with Mermaid diagrams, and end with a project, a small SDL3 desktop program called Dot Pad. The real application that grows from these skills is the capstone [desktop-c](../../capstones/desktop-c/README.md) (SDL3, Nuklear, libcurl, cJSON).

> **Draft: written but not yet run.** Every lesson in this level was prepared by reading the code and the official documentation. Nothing has been compiled or executed yet, and no window has been opened. If your tool prints something different, trust your tool and report it. Reports from sanitizers, Valgrind, analysers and CTest are marked "typical" because their exact text depends on your tool version.

| Lesson | Read | Phase | Time (first reading, typing and the exercise) | Extra tools |
|---|---|---|---|---|
| 01 | [Dynamic arrays and linked lists](201-hero-to-super-hero/phase-1-data-and-errors/01-dynamic-arrays-and-lists.md) | data-and-errors | 55-70 min | none |
| 02 | [Hash tables](201-hero-to-super-hero/phase-1-data-and-errors/02-hash-tables.md) | data-and-errors | 60-75 min | none |
| 03 | [Error-handling patterns: return codes, errno and goto cleanup](201-hero-to-super-hero/phase-1-data-and-errors/03-error-handling-patterns.md) | data-and-errors | 60-75 min | none |
| 04 | [Modules and opaque types](201-hero-to-super-hero/phase-2-safety-and-tools/04-modules-and-opaque-types.md) | safety-and-tools | 55-70 min | none |
| 05 | [Undefined behavior](201-hero-to-super-hero/phase-2-safety-and-tools/05-undefined-behavior.md) | safety-and-tools | 50-65 min | none |
| 06 | [Sanitizers and Valgrind](201-hero-to-super-hero/phase-2-safety-and-tools/06-sanitizers-and-valgrind.md) | safety-and-tools | 65-85 min | ASan/UBSan (gcc, clang), Valgrind (Linux, WSL), MSVC ASan |
| 07 | [Unit testing with a tiny harness](201-hero-to-super-hero/phase-2-safety-and-tools/07-unit-testing-with-a-tiny-harness.md) | safety-and-tools | 60-75 min | CMake (CTest) |
| 08 | [Static analysis and warnings](201-hero-to-super-hero/phase-2-safety-and-tools/08-static-analysis-and-warnings.md) | safety-and-tools | 55-75 min | clang-tidy, cppcheck, `gcc -fanalyzer`, MSVC `/analyze` (all optional) |
| 09 | [File formats: binary and text, byte order, versions](201-hero-to-super-hero/phase-3-desktop/09-file-formats.md) | desktop | 70-90 min | none |
| 10 | [A window and an event loop with SDL3](201-hero-to-super-hero/phase-3-desktop/10-window-and-event-loop-sdl3.md) | desktop | 90-120 min, two sittings | CMake, Git, vcpkg, SDL3 |
| 11 | [Project: Dot Pad, a desktop drawing program](201-hero-to-super-hero/phase-3-desktop/11-project-dot-pad.md) | desktop | 100-130 min, two sittings | CMake, Git, vcpkg, SDL3 |

Plan about 12 to 16 hours of study for the whole level, plus time for installing the extra tools; the first SDL3 build with vcpkg compiles the library from source and takes noticeably longer than a normal build. Lessons 01 to 05 and 09 need only a C compiler. Work in order the first time: 03 gives the error vocabulary that every later lesson uses, and lesson 11 reuses the ideas of 01, 03, 04, 05, 07, 09 and 10.

### Prerequisites

- C 101 finished (at least lessons 01 and 05 to 12): compiler, CMake, functions, strings, pointers, structs, headers, memory, files.
- A C17 compiler (gcc 11 or newer, clang, or Microsoft `cl` from Visual Studio 2019 16.8 or newer) and CMake 3.21 or newer, as installed in C 101 lesson 01.
- Lessons 10 and 11 also need Git and **vcpkg** (a C library manager; lesson 10, Step 1 installs it).

### Get the optional source for 201

Every file is shown in full in its lesson, so the source is optional. Open https://github.com/Uee03/Code101 and choose **Code > Download ZIP** (or run `git clone https://github.com/Uee03/Code101.git`), then extract it as described under "Get the optional source" in the 101 part above. The 201 source is in `source/c/201-hero-to-super-hero/phase-1-data-and-errors`, `phase-2-safety-and-tools` and `phase-3-desktop`. Each lesson folder has `code/` (the finished program), `exercise/starter/`, `exercise/solution/` and `verify.json` (for maintainers); each phase folder has a `PACK-README.md`. Exercises are single standard-library files (lessons 04, 07 and 11 have a few more files) and never need SDL.

### Working folders and building

- Lessons use `$HOME/code101/c201/lessonNN` (lesson 11 uses `$HOME/code101/c201/dotpad`) with the same terminal and editor habits as the 101 section "Working folder". Copy a starter folder and rename it `tryNN` next to the lesson folder, as in 101.
- Build flags: 201 adds `-Wpedantic` to the 101 row for gcc and clang (`gcc -std=c17 -Wall -Wextra -Wpedantic -o app main.c other.c`), and uses `cl /nologo /std:c17 /W4 /D_CRT_SECURE_NO_WARNINGS /Fe:app.exe main.c other.c` for Microsoft's compiler. Each lesson lists the exact command.

### Toolchain notes

- **Lesson 06 (sanitizers, Valgrind).** The smoothest route on Windows is WSL with Ubuntu (`wsl --install`, then `sudo apt install build-essential valgrind`). Without WSL you can still use Microsoft's AddressSanitizer (`cl /fsanitize=address`, Visual Studio 2019 16.9 or newer, in the Developer PowerShell for VS); it has no UBSan and no leak report. On macOS use Apple's clang with ASan and UBSan; Valgrind does not support current macOS.
- **Lesson 08 (static analysis).** Install the analysers you like: `clang-tidy` (LLVM), `cppcheck`, GCC 10 or newer for `-fanalyzer`, or MSVC `/analyze`. The compiler warnings alone are the most useful part and need nothing extra.
- **Lessons 10 and 11 (SDL3).** On Windows use the Microsoft compiler route (Build Tools for Visual Studio, "Desktop development with C++"); vcpkg with MinGW is untested here. On Linux vcpkg may list system packages (X11, Wayland, audio, `pkg-config` development packages) to install first. The windows are drawn as pixels, so a screen reader cannot read them; keyboard operation and a high-contrast palette are provided.
- **MSYS2 (Windows) for lessons 01 to 09:** the same `gcc` commands as Linux and macOS.

### Where to go next

The capstone [desktop-c](../../capstones/desktop-c/README.md) puts these skills to work with HTTP, JSON, OAuth sign-in in the system browser, a worker thread and packaging. C 301 (memory models, allocators, concurrency, portability, secure coding) is planned and not yet written.

### Safety habits used in every 201 lesson

- Every allocation, `fopen`, `fread` and `fwrite` result is checked; size computations are checked before they can wrap; every file read validates what the file claims before using it.
- Errors are returned as status values and shown in words; no secrets, no passwords, no network access.
- Programs only create files in their own working folder.

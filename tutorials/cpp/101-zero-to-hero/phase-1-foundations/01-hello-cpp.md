---
track: cpp
level: 101
phase: 1
phase_name: foundations
lesson: 01
title: "Hello, C++"
time: 90 min
prerequisites: [none]
versions: { cmake: "3.28 or newer", cxx: "C++20 (GCC 11+, Clang 14+, MSVC from Visual Studio 2022)" }
verified: 2026-12-06 on Windows 11, MSVC 19.52, CMake 4.3.1
source: source/cpp/101-zero-to-hero/phase-1-foundations/01-hello-cpp/
assets: []
---

# 01. Hello, C++


## What you will be able to do
By the end of this lesson you will be able to:
- install a C++ compiler and CMake on your own computer and check that both work;
- create a two-file project (`main.cpp` and `CMakeLists.txt`) and build it with two commands;
- run your first program and explain each line of it;
- change the text it prints, rebuild and see the new result.

## Recap
None, this is the start. You need no earlier lesson and no programming experience.

## Why it matters
Think of a recipe written in your own language and a chef who only understands a very different one. A **compiler** is the translator: it turns the text you write into instructions the processor can follow. C++ is used where speed and control matter (games, desktop applications, tools, embedded devices), and every C++ program starts with this same translate-and-run cycle. Once the cycle works on your machine, every later lesson is "write, build, run".

## What you will build
A tiny program that prints one line of text, built the way real C++ projects are built (with CMake). Its output:

```text
Hello, C++!
```

## Before you start
- A computer running Windows 10 or 11, macOS, or Linux, an internet connection and administrator rights (to install programs). The Windows compiler download is several gigabytes.
- Time: about 90 minutes for a first-timer. Most of it is downloading and installing; the program itself takes 15 minutes. You may stop after Step 6 and continue later.
- Folder you work in: `lesson01` inside `code101/cpp` in your home folder (you create it in Step 5).
- Source (optional): every file is shown in full in this lesson, so you can follow without downloading anything. To get the finished code, the exercise starter and the solution, follow [Get the optional source](../../README.md#get-the-optional-source); this lesson is in `source/cpp/101-zero-to-hero/phase-1-foundations/01-hello-cpp/`.
- [How every lesson works](../../README.md#how-every-lesson-works) explains saving, building and running.
- No art and no libraries: only the C++ standard library that comes with the compiler.

### What to install (every lesson of C++ 101 uses only these)
| Tool | Version | Why you need it | Windows (PowerShell) | macOS (Terminal) | Linux (Debian/Ubuntu) | Check | Download |
|---|---|---|---|---|---|---|---|
| C++ compiler | C++20 capable: MSVC from Visual Studio 2022 or 2026 Build Tools, or GCC 11+, or Clang 14+ | Translates your `.cpp` text into a program | `winget install --id Microsoft.VisualStudio.BuildTools -e --override "--passive --wait --add Microsoft.VisualStudio.Workload.VCTools --includeRecommended"` | `xcode-select --install` | `sudo apt install build-essential` | Windows: the `vswhere` command in Step 3; macOS: `clang++ --version`; Linux: `g++ --version` | Windows: https://visualstudio.microsoft.com/downloads/ (Build Tools); macOS: installed by the command, no download page; Linux: your package manager |
| CMake | 3.28 or newer (Windows with Visual Studio 2026 Build Tools: 4.2 or newer) | Reads `CMakeLists.txt` and runs the compiler | `winget install --id Kitware.CMake -e` | `brew install cmake` | `sudo apt install cmake` | `cmake --version` | https://cmake.org/download/ |
| Visual Studio Code (editor) | current release | Writing and saving the files | `winget install --id Microsoft.VisualStudioCode -e` | `brew install --cask visual-studio-code` | `sudo snap install code --classic` | `code --version` | https://code.visualstudio.com/download |

Step 2 gives the full steps per system and Step 3 the check commands with their expected output.

## Steps

### Step 1. Open a terminal
A **terminal** is a window where you type a command and press Enter; the computer prints the answer as text. The text just before your cursor (for example `PS C:\Users\you>` or `you@computer:~$`) is the **prompt**. It shows where you are and is not part of the command.

- **Windows:** press the Windows key, type `PowerShell`, press Enter.
- **macOS:** press Cmd+Space, type `Terminal`, press Enter.
- **Linux:** press Ctrl+Alt+T, or find **Terminal** in the application menu.

Type this and press Enter to see your **current folder** (the folder a command works in):

**File: terminal (not a saved file)**
```text
Get-Location
```
On macOS and Linux type `pwd` instead. Expected result: one line with a folder path such as your user folder.

### Step 2. Install a compiler and CMake
**CMake** is a build tool: it reads a recipe file called `CMakeLists.txt`, works out which files to compile, and calls your compiler with the right options. It works the same on every operating system, which is why this course uses it.

You need a **C++20 compiler** and **CMake 3.28 or newer**. Pick your system. After any install, **close the terminal and open a new one** so it sees the new programs.

#### Windows (recommended route: Microsoft C++ Build Tools)
Do these in a normal **PowerShell** window (Step 1; no need to "Run as administrator").

1. Install CMake:

   **File: terminal (not a saved file)**
   ```powershell
   winget install --id Kitware.CMake -e
   ```
   What you see: winget finds the package (`Found CMake [Kitware.CMake] Version ...`), downloads it, and ends with `Successfully installed`. Windows may ask "Do you want to allow this app to make changes?": choose **Yes**.
2. Install the C++ compiler (the Visual Studio **Build Tools**: the compiler and linker without the Visual Studio editor). The download is several gigabytes and takes 10 to 30 minutes:

   **File: terminal (not a saved file)**
   ```powershell
   winget install --id Microsoft.VisualStudio.BuildTools -e --override "--passive --wait --add Microsoft.VisualStudio.Workload.VCTools --includeRecommended"
   ```
   What you see: a "Do you want to allow..." question (choose **Yes**), then a Visual Studio Installer window with a progress bar, and at the end `Successfully installed` in PowerShell. `winget` is Windows' package installer; `-e` means "exact match of the id"; `--override` passes options to the Visual Studio installer: `--passive` shows progress without questions, `--wait` keeps the command running until it is done, and `--add Microsoft.VisualStudio.Workload.VCTools --includeRecommended` chooses the "Desktop development with C++" tools. This id installs the current Build Tools (Visual Studio 2026, "version 18"; folder `C:\Program Files\Microsoft Visual Studio\18\BuildTools`). Visual Studio 2022 Build Tools work too; CMake 3.28 or newer knows them, whereas Visual Studio 2026 needs CMake 4.2 or newer (step 1 installs the newest CMake, so the pair works).
3. **Close PowerShell and open a new one** so it sees CMake.

If you already have Visual Studio 2022 or 2026 (any edition), you do not need the Build Tools, but it must contain the workload **Desktop development with C++**: open the **Visual Studio Installer** from the Start menu, choose **Modify**, tick that workload, choose **Modify** again.

If `winget` is not available (it comes with the Windows "App Installer"; it may be missing on older Windows 10), install both by hand: download CMake from https://cmake.org/download/ (choose the Windows x64 installer and tick **Add CMake to the system PATH**), and **Build Tools for Visual Studio** from https://visualstudio.microsoft.com/downloads/ (expand **Tools for Visual Studio**; in the installer tick **Desktop development with C++**, then **Install**). Microsoft's page: https://learn.microsoft.com/en-us/cpp/overview/acquire-msvc

**You do not need a special "developer" prompt to build in this course.** CMake's Visual Studio generator (its default on Windows when Visual Studio or Build Tools is installed) sets up the compiler by itself, so a normal PowerShell, and the terminal inside VS Code, work. The Start-menu shortcut **Developer PowerShell for VS** (it appears in the Visual Studio folder of the Start menu) is only needed for the optional `cl` check in Step 3.

#### Windows (alternative route: MSYS2 with GCC)
Use this instead of the Build Tools if you prefer GCC. Do not also run the Build Tools commands above (this route installs its own CMake).

1. Download the installer from https://www.msys2.org/, run it with the default choices (install folder `C:\msys64`) and choose **Finish**.
2. A black MSYS2 window opens (or open **MSYS2 UCRT64** from the Start menu; not the other MSYS2 icons). Install the compiler, CMake and Ninja (Ninja is the build program used instead of Visual Studio's):

   **File: terminal (not a saved file)**
   ```bash
   pacman -S --needed mingw-w64-ucrt-x86_64-gcc mingw-w64-ucrt-x86_64-cmake mingw-w64-ucrt-x86_64-ninja
   ```
   Answer `Y` when asked. What you see: a list of packages, download progress and no line starting with `error`.
3. Let normal PowerShell and VS Code find these programs: press the Windows key, type `Edit environment variables for your account`, press Enter; in **User variables** select `Path`, choose **Edit**, **New**, type `C:\msys64\ucrt64\bin`, then **OK** twice. Close all terminals and open a new PowerShell. (Source: https://code.visualstudio.com/docs/cpp/config-mingw)
4. From now on you work in the normal PowerShell like everyone else, with two differences, used in every lesson: add `-G Ninja` to the first build command (`cmake -S . -B build -G Ninja`), and the program is still run as `.\build\out\NAME.exe`.

#### macOS
In Terminal run:

**File: terminal (not a saved file)**
```bash
xcode-select --install
```
What you see: a window asks you to install the command line developer tools: choose **Install**, accept the licence and wait a few minutes. (If the command says the tools are already installed, that is fine.) Then install CMake. With Homebrew (https://brew.sh) run `brew install cmake`. Without Homebrew, download the macOS `.dmg` from https://cmake.org/download/, drag **CMake** to Applications, open it once, and use its menu **Tools > How to Install For Command Line Use**. Open a new Terminal afterwards.

#### Linux
In a terminal on Debian or Ubuntu (Ubuntu 24.04 ships CMake 3.28):

**File: terminal (not a saved file)**
```bash
sudo apt update
sudo apt install build-essential cmake
```
`sudo` runs one command as the administrator and asks for your password (nothing appears while you type it). What you see: package lists, then `Setting up cmake ...` or similar and no line starting with `E:`. On Fedora use `sudo dnf install gcc-c++ make cmake`; on Arch use `sudo pacman -S base-devel cmake`. If your distribution has a CMake older than 3.28 (Debian 12 and Ubuntu 22.04 do), install a newer one from https://cmake.org/download/ or with `sudo snap install cmake --classic`. Open a new terminal afterwards.

### Step 3. Check the tools
Open a **new** terminal (Step 1) and check CMake:

**File: terminal (not a saved file)**
```text
cmake --version
```
Expected result: a first line like `cmake version 3.28.3` or a higher number (Windows with Visual Studio 2026 Build Tools: 4.2 or higher). The exact number on your machine will differ. If you see `The term 'cmake' is not recognized` (PowerShell) or `cmake: command not found`, close the terminal, open a new one and try again; if it still fails, repeat Step 2.

Now check the compiler:
- **Windows with Build Tools or Visual Studio** (normal PowerShell). This command asks the Visual Studio installer which installation contains the C++ compiler; `vswhere.exe` is installed together with it:

  **File: terminal (not a saved file)**
  ```powershell
  & "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property displayName
  ```
  Expected result: one line such as `Visual Studio Build Tools 2026` (typical; yours may say `2022`, or `Visual Studio Community 2022`). An empty result means the C++ workload is missing: repeat the second winget command of Step 2, or use the Visual Studio Installer **Modify** button as described there.
  Optional second check: press the Windows key, type `developer powershell`, open **Developer PowerShell for VS** (followed by your Visual Studio version), type `cl` and press Enter. Typical first line: `Microsoft (R) C/C++ Optimizing Compiler Version 19.xx.xxxxx for x64`. Close that window afterwards; builds use your normal PowerShell.
- **Linux and Windows MSYS2:** run `g++ --version`. Typical first line: `g++ (Ubuntu 13.2.0-23ubuntu4) 13.2.0` (MSYS2: `g++.exe (Rev..., Built by MSYS2 project) 15.x.x`). You need major version 11 or higher.
- **macOS:** run `clang++ --version`. Typical first line: `Apple clang version 15.0.0 (clang-1500.3.9.4)`; a newer number is fine.

### Step 4. Install an editor (recommended)
An **editor** is a program for writing and saving text files. Any plain-text editor works; this course uses Visual Studio Code (VS Code), which is free.

1. Install it with the command from the table above, or from https://code.visualstudio.com/download. Open **Visual Studio Code** from the Start menu or Applications.
2. Press **Ctrl+Shift+X** (macOS: **Cmd+Shift+X**) to open **Extensions**, type `C/C++`, choose the one named **C/C++** by **Microsoft** (extension id `ms-vscode.cpptools`) and click **Install**. It colours your code and shows hints.
3. If VS Code asks "Do you trust the authors of the files in this folder?", choose **Yes, I trust the authors** for your own folders only. More: https://code.visualstudio.com/docs/languages/cpp

### Step 5. Create the lesson folder
In the terminal from Step 1 (any folder), run the commands for your system.

**Windows PowerShell:**

**File: terminal (not a saved file)**
```powershell
New-Item -ItemType Directory -Force -Path "$HOME/code101/cpp/lesson01" | Out-Null
Set-Location "$HOME/code101/cpp/lesson01"
Get-Location
```

**macOS and Linux:**

**File: terminal (not a saved file)**
```bash
mkdir -p "$HOME/code101/cpp/lesson01"
cd "$HOME/code101/cpp/lesson01"
pwd
```
Expected result: only the last command prints, one line ending in `code101\cpp\lesson01` (macOS/Linux: `code101/cpp/lesson01`). The commands create the folder (and any missing parent) and move into it; [Working folder](../../README.md#working-folder) explains each word.

Then open that folder in VS Code: in the same terminal type `code .` and press Enter (the **dot** means "this folder"; on macOS this works only after VS Code's Command Palette entry **Shell Command: Install 'code' command in PATH**), or in VS Code choose **File > Open Folder**, select `lesson01` and **Select Folder**. Then choose **Terminal > New Terminal**: the new terminal at the bottom of the window starts in `lesson01`. All commands below run in that terminal.

To recover if you are in the wrong folder: PowerShell `Set-Location "$HOME/code101/cpp/lesson01"`; macOS/Linux `cd "$HOME/code101/cpp/lesson01"`. Confirm with `Get-Location` or `pwd`.

### Step 6. Write the program
In the Explorer (the file list on the left), click the **New File** icon beside the folder name, type `main.cpp` and press Enter. Paste or type this complete file:

**File: `main.cpp`**
```cpp
#include <iostream>

int main() {
    std::cout << "Hello, C++!\n";
    return 0;
}
```
Save with **Ctrl+S** (Windows/Linux) or **Cmd+S** (macOS). A dot on the editor tab means "not saved yet". Make sure the name really is `main.cpp` and not `main.cpp.txt`.

### Step 7. Write the build recipe
Create a second new file named exactly `CMakeLists.txt` (capital C, M, L) in the same folder and paste:

**File: `CMakeLists.txt`**
```cmake
cmake_minimum_required(VERSION 3.28)
project(hello LANGUAGES CXX)

# Put the finished program in build/out on every system.
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")

add_executable(hello main.cpp)
target_compile_features(hello PRIVATE cxx_std_20)
set_target_properties(hello PROPERTIES CXX_EXTENSIONS OFF)

if(MSVC)
  target_compile_options(hello PRIVATE /W4 /permissive-)
else()
  target_compile_options(hello PRIVATE -Wall -Wextra -Wpedantic)
endif()
```
Save it. Later lessons use the same file with only the program name (`hello`) and the list of `.cpp` files changed.

### Step 8. Predict, then build and run
**Predict first:** how many lines will the program print, and what will they say? Write your guess down, then continue.

Build with the two commands from [Build and run](../../README.md#build-and-run). In the `lesson01` terminal (MSYS2 users add `-G Ninja` to the first command: `cmake -S . -B build -G Ninja`):

**File: terminal (not a saved file)**
```text
cmake -S . -B build
cmake --build build
```
Expected result of the first command (configure, 5 to 30 seconds): several lines starting with `--`, ending with `-- Build files have been written to: <your folder>/build`. Typical lines in the middle name your tools: Windows `-- Building for: Visual Studio 18 2026` (or `Visual Studio 17 2022`) and `-- The CXX compiler identification is MSVC 19.xx.xxxxx`; Linux `-- The CXX compiler identification is GNU 13.2.0`; macOS `-- The CXX compiler identification is AppleClang 15.0.0.15000309`. Expected result of the second command (build): compiler progress lines, ending with a line that names the program (typical: `hello.vcxproj -> ...\build\out\hello.exe` on Windows, `[100%] Built target hello` on Linux and macOS) and no line containing the word `error`. If the first command stops with `CMake Error`, read the Common mistakes table below.

## Run it
Windows PowerShell (Build Tools and MSYS2 routes), in `lesson01`:

**File: terminal (not a saved file)**
```text
.\build\out\hello.exe
```
macOS and Linux, in `lesson01`:

**File: terminal (not a saved file)**
```text
./build/out/hello
```
Expected output (typical):

**File: terminal output (not a saved file)**
```text
Hello, C++!
```
Was your prediction right? One line, as the program contains one `\n`.

## How it works
1. **Source file.** `main.cpp` is a plain text file of instructions. C++ source files usually end in `.cpp`.
2. `#include <iostream>` tells the compiler to bring in the standard library's input and output tools. A line starting with `#` is an instruction to the compiler's first stage, not to the running program. `<iostream>` is a **header**: a file of ready-made descriptions you can use.
3. `int main() { ... }` is a **function**: a named block of instructions. Every C++ program starts running at `main`. `int` says it hands back a whole number when it ends; the braces `{ }` mark where its body begins and ends.
4. `std::cout` is the **standard output stream**, usually your terminal window. `std::` is a **namespace** (a family name) that says "this belongs to the standard library". `<<` means "send what follows into the stream".
5. `"Hello, C++!\n"` is a **string literal**: text between double quotes. `\n` is the special code for "new line". Each instruction ends with a semicolon `;`. An instruction ending in a semicolon is a **statement**.
6. `return 0;` ends `main` and reports success (0) to the operating system. C++ also accepts a `main` without it, but writing it makes the intention visible while you learn.
7. **CMake file, line by line.** `cmake_minimum_required` names the oldest CMake that understands the file. `project(hello LANGUAGES CXX)` names the project and says it uses C++ (`CXX`). The `set(CMAKE_RUNTIME_OUTPUT_DIRECTORY ...)` line puts the finished program in `build/out`, whichever compiler you use; without it Visual Studio would put it in `build/Debug`. The odd-looking `$<1:out>` is a CMake expression that means `out`; writing it this way stops Visual Studio from adding its own `Debug` folder. `add_executable(hello main.cpp)` says "build a program called hello from main.cpp". `target_compile_features(... cxx_std_20)` asks for the C++20 language rules. `CXX_EXTENSIONS OFF` keeps to the standard language without compiler-specific extras. The `if(MSVC)` block turns on warnings: `/W4` for the Microsoft compiler, `-Wall -Wextra -Wpedantic` for GCC and Clang.
8. **Two commands, two jobs.** *Configure* (`cmake -S . -B build`) reads the recipe and prepares the `build` folder. *Build* (`cmake --build build`) runs the compiler and the **linker** (the step that joins compiled pieces into one program). Your own files stay in the project folder; `build` can be deleted and recreated at any time.

A common misconception: "the compiler runs my program". It does not. The compiler produces a separate program file; you then run that file yourself.

## Try it
**Rung 1, guided.** Make the exercise folder `try01` next to `lesson01`. With the source, copy `exercise/starter` and rename the copy `try01` ([Exercise folders](../../README.md#exercise-folders)). Without it, create the folder and type the two files below:

**Windows PowerShell:**

**File: terminal (not a saved file)**
```powershell
New-Item -ItemType Directory -Force -Path "$HOME/code101/cpp/try01" | Out-Null
Set-Location "$HOME/code101/cpp/try01"
code .
```

**macOS and Linux:**

**File: terminal (not a saved file)**
```bash
mkdir -p "$HOME/code101/cpp/try01"
cd "$HOME/code101/cpp/try01"
code .
```
`code .` opens `try01` in a new VS Code window; open **Terminal > New Terminal** there and create the two files in it.

**File: `CMakeLists.txt (starter)`**
```cmake
cmake_minimum_required(VERSION 3.28)
project(hello LANGUAGES CXX)

# Put the finished program in build/out on every system.
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")

add_executable(hello main.cpp)
target_compile_features(hello PRIVATE cxx_std_20)
set_target_properties(hello PROPERTIES CXX_EXTENSIONS OFF)

if(MSVC)
  target_compile_options(hello PRIVATE /W4 /permissive-)
else()
  target_compile_options(hello PRIVATE -Wall -Wextra -Wpedantic)
endif()
```

**File: `main.cpp (starter)`**
```cpp
#include <iostream>

int main() {
    std::cout << "=== My card ===\n";
    // TODO: print the line  Name: Ada Lovelace
    // TODO: print the line  Goal: write C++
    std::cout << "===============\n";
    return 0;
}
```
Replace each TODO comment with a statement, save, then in `try01` run the two build commands and the program. Expected output after your change:

**File: terminal output (not a saved file)**
```text
=== My card ===
Name: Ada Lovelace
Goal: write C++
===============
```

**Rung 2, change.** Replace Ada Lovelace by your own name and add a third line of your choice. Rebuild with only `cmake --build build` and run again.

**Rung 3, stretch (optional).** Print a small picture or a four-line poem. Then predict, and test, what happens if you remove one `\n`.

<details><summary>Solution</summary>

Only `main.cpp` changes; `CMakeLists.txt` stays as in the starter.

**File: `main.cpp (solution)`**
```cpp
#include <iostream>

int main() {
    std::cout << "=== My card ===\n";
    std::cout << "Name: Ada Lovelace\n";
    std::cout << "Goal: write C++\n";
    std::cout << "===============\n";
    return 0;
}
```

</details>

## Check yourself
1. What does the compiler do?
   <details><summary>Answer</summary>It translates your source text into a program the processor can run.</details>
2. What is the job of `CMakeLists.txt`?
   <details><summary>Answer</summary>It is the build recipe: it names the project, the program and its source files and the language level, and CMake uses it to drive the compiler.</details>
3. Predict: what is printed by `std::cout << "A" << "B\n";`?
   <details><summary>Answer</summary>`AB` followed by a new line, because both pieces go to the same stream one after the other.</details>
4. After you edit `main.cpp`, which command must you run before running the program again?
   <details><summary>Answer</summary>`cmake --build build` (configure is needed only once).</details>

## Common mistakes
The messages below are typical; exact wording and numbers depend on your compiler and system.

| Symptom or error text | Cause | Fix |
|---|---|---|
| PowerShell: `The term 'cmake' is not recognized as the name of a cmdlet, function, script file, or operable program.` or macOS/Linux: `cmake: command not found` | CMake is not installed, or the terminal was opened before the install | Install CMake (Step 2), close the terminal and open a new one |
| `CMake Error: The source directory "..." does not appear to contain CMakeLists.txt.` | The terminal is in the wrong folder, or the file name is wrong | Use the recovery command in Step 5; check the file is named `CMakeLists.txt` |
| Windows, typical: `CMake Error at CMakeLists.txt:2 (project): Generator Visual Studio 18 2026 could not find any instance of Visual Studio.` or `No CMAKE_CXX_COMPILER could be found.` | The C++ workload is missing, or CMake is too old to know your Visual Studio (2026 needs CMake 4.2 or newer) | Run the `vswhere` check in Step 3; repeat Step 2 (workload, newest CMake); delete the `build` folder and configure again |
| Linux, typical: `No CMAKE_CXX_COMPILER could be found.` | `g++` is not installed | `sudo apt install build-essential`, then delete the `build` folder and configure again |
| `CMake Error: Error: generator : Ninja` ... `Does not match the generator used previously` | You changed the first command (for example added `-G Ninja`) after a first configure | Delete the `build` folder (`Remove-Item -Recurse -Force build` or `rm -rf build`) and configure again |
| `CMake Error at CMakeLists.txt:... (add_executable): Cannot find source file: main.cpp` | The file is missing, in another folder, or saved as `main.cpp.txt` | Show file extensions, rename to `main.cpp`, keep it beside `CMakeLists.txt` |
| GCC/Clang: `error: expected ';' before ...`; MSVC: `error C2143: syntax error: missing ';' before ...` | A statement is missing its semicolon (the error often points at the next line) | Add the `;` at the end of the previous statement |
| GCC: `error: 'cout' was not declared in this scope`; MSVC: `error C2065: 'cout': undeclared identifier` | `std::` was left off | Write `std::cout` |
| `fatal error: iostrem: No such file or directory` (misspelt header) | Typo in `#include` | Fix the spelling to `<iostream>` |
| PowerShell: `The term '.\build\out\hello.exe' is not recognized ...` or bash: `No such file or directory` | The build failed, or you are in the wrong folder | Scroll up for the first line containing `error`, fix it, rebuild |

## Best practice
Compile with warnings on and read them: let the compiler find mistakes before the program runs. Source: C++ Core Guidelines, P.5 "Prefer compile-time checking to run-time checking" https://isocpp.github.io/CppCoreGuidelines/CppCoreGuidelines

## Going further
- CMake's own beginner tutorial: https://cmake.org/cmake/help/latest/guide/tutorial/index.html
- Every library name used here is listed on https://en.cppreference.com/w/cpp/io/cout

## Summary
- You installed a compiler and CMake and checked their versions.
- You created `main.cpp` and `CMakeLists.txt` and built them with two commands.
- You ran the program and explained each line, including `#include`, `main`, `std::cout`, `\n` and `return 0;`.
- You changed the printed text, rebuilt and saw the new result.

## Next lesson
**[02. Types and output](02-types-and-output.md):** store numbers and text in variables and format what you print.

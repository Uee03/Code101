---
track: c
level: 101
phase: 1
phase_name: foundations
lesson: 01
title: "Hello, C: install and first program"
time: 75 min
prerequisites: [none]
versions: { c_standard: "C17", gcc: "any recent version (11 or newer)", cmake: "3.21 or newer" }
verified: 2026-12-06 on Windows 11, gcc 16.2.0, CMake 4.3.1
source: source/c/101-zero-to-hero/phase-1-foundations/01-hello-c/
assets: []
---

# 01. Hello, C: install and first program


## What you will be able to do
By the end of this lesson you will be able to:
- install a C compiler and CMake on your computer and check that they work;
- open a terminal and tell which folder it is in;
- write, compile and run a C program that prints two lines;
- read the first line of a compiler error and fix a missing semicolon.

## Recap
None, this is the start.

## Why it matters
A recipe written in English is useless until a cook reads it. A C program is a recipe written in a strict language; the **compiler** is the translator who turns the recipe into steps the computer itself can follow. Before you can cook anything you need the translator installed, and you need to know the one routine you will repeat in every lesson: write, translate, run.

## What you will build
A two-line program. When you run it the terminal shows:

```text
Hello, C!
My first program runs.
```

## Before you start
- A computer with 64-bit Windows 10 (version 1809 or newer) or Windows 11, macOS, or Linux, and permission to install software (an administrator password on macOS and Linux, an administrator account on Windows).
- Time: 75 minutes for a first-timer, mostly downloading and installing. Take a break after Step 3.
- Nothing is installed yet. This lesson installs everything the whole C 101 level needs:

| Tool | Version the lessons use | Why you need it | Used from |
|---|---|---|---|
| C compiler | gcc 11 or newer, or any recent clang, or Microsoft `cl` (Visual Studio 2019 16.8 or newer) | translates your `.c` files into a program | lesson 01 |
| GNU Make | 3.81 or newer (not on the Microsoft route) | rebuilds only what changed | lesson 09 |
| CMake | 3.21 or newer | the project build tool | lesson 12 |
| Visual Studio Code (editor) | any recent version | writing and saving the files | lesson 01 |

- Source pack (optional): [Get the optional source](../../README.md#get-the-optional-source). Every file is shown in full in each lesson, so you can follow without it. No libraries or accounts.

## Steps

### Step 1. Open a terminal
A **terminal** is a window where you type commands and press Enter; the computer answers with text. The text shown before your typing area is the **prompt**; it often ends in `>` (Windows) or `$` or `%` (macOS/Linux) and is not part of the command.

- **Windows:** press the Windows key, type `PowerShell`, and open **Windows PowerShell** (or **Terminal**).
- **macOS:** press Cmd+Space, type `Terminal`, press Enter.
- **Linux:** press Ctrl+Alt+T, or open **Terminal** from your applications menu.

Expected result: a window with a blinking cursor after a prompt. Keep it open.

### Step 2. Install a C compiler and CMake
Choose **one** route for your computer and follow only its numbered steps. On Windows, **route A (MSYS2 with gcc) is the one the lessons were run with, and it uses the same commands as macOS and Linux; choose route B only if you want Microsoft's compiler or already have Visual Studio.** If a button name differs from the text, follow the official page named in the step.

**Windows, route A (recommended): MSYS2 with gcc.** MSYS2 is a free collection of developer tools; its `gcc` is the GNU C compiler.
1. Install MSYS2. Pick one way:
   - Download the installer from https://www.msys2.org/ (a file named like `msys2-x86_64-<date>.exe`), double-click it, keep the default folder `C:\msys64`, select **Next** through the pages, leave **Run MSYS2 now** ticked and select **Finish**. A terminal window opens.
   - Or, in PowerShell, run `winget install --id MSYS2.MSYS2 -e`. Winget prints download progress and ends with `Successfully installed`. No window opens, so press the Windows key, type `MSYS2 UCRT64` and open **MSYS2 UCRT64**.

   The window you need has `UCRT64` in its prompt line. If the prompt says `MSYS`, `MINGW64` or `CLANG64` instead, close the window and open **MSYS2 UCRT64** from the Start menu. This window is only for installing packages; you will not type lesson commands in it.
2. In the MSYS2 UCRT64 window, type this command and press Enter. At `Enter a selection (default=all):` press Enter; at `Proceed with installation? [Y/n]` type `Y` and press Enter:

**File: terminal (not a saved file)**
```bash
pacman -S --needed base-devel mingw-w64-ucrt-x86_64-toolchain mingw-w64-ucrt-x86_64-cmake mingw-w64-ucrt-x86_64-make
```
   The window lists the packages, downloads them and returns to the prompt when done. A line starting `error:` means it failed: run the command again.
3. Add the tools to your **PATH**, the list of folders where Windows looks for commands: press the Windows key, type `Edit environment variables for your account` and open it. Under **User variables for ...** select the row `Path`, choose **Edit**, choose **New**, type `C:\msys64\ucrt64\bin` (the `ucrt64` folder holds `gcc.exe`), press Enter, and select **OK** in each open window until all are closed.
4. **Close every PowerShell window and every VS Code window, then open a new PowerShell.** Old windows do not see the new PATH.

**Windows, route B (alternative): Microsoft C compiler (Build Tools for Visual Studio, workload "Desktop development with C++").**
1. Install the build tools. Pick one way:
   - Open https://visualstudio.microsoft.com/downloads/ , scroll to **All Downloads**, open **Tools for Visual Studio**, and next to **Build Tools for Visual Studio** select **Download**. Run the downloaded `vs_BuildTools.exe`. In the installer, on the **Workloads** tab tick **Desktop development with C++**, then select **Install** at the bottom right. This downloads several gigabytes; wait until the installer says it is finished, then close it.
   - Or, in PowerShell, run (one line):

**File: terminal (not a saved file)**
```powershell
winget install --id Microsoft.VisualStudio.2022.BuildTools -e --override "--passive --wait --add Microsoft.VisualStudio.Workload.VCTools --includeRecommended"
```
   The same workload is installed; a progress window appears and closes when it is done. A newer Build Tools edition works the same way (workload **Desktop development with C++**).
2. Open the **developer prompt**. A normal PowerShell does not know the `cl` compiler; the Visual Studio shortcut sets it up. Press the Windows key, type `developer powershell` and open **Developer PowerShell for VS 2022** (the year in the name is your Visual Studio version). A PowerShell window opens whose first lines start with `**` and mention Visual Studio. **This is the window where you type every lesson command on route B.** If the Start menu offers only **Developer Command Prompt for VS**, open it and type `powershell` followed by Enter: the new PowerShell inside it knows `cl`.
3. Install CMake (the Build Tools may include a copy, but it is not guaranteed to be 3.21 or newer): in PowerShell run `winget install --id Kitware.CMake -e`, or download the Windows x64 installer (`.msi`) from https://cmake.org/download/ , run it and choose **Add CMake to the system PATH for the current user**.
4. Close the Developer PowerShell and open it again (step 2) so it sees the new CMake.

Route B has no GNU Make; lesson 09 and lesson 12 mark the Makefile parts you skip.

**macOS:** in Terminal run:

**File: terminal (not a saved file)**
```bash
xcode-select --install
```
A dialog offers the **Command Line Tools**; choose **Install**, agree to the license and wait until it says the software was installed (several minutes). They provide `clang` (the `gcc` command on macOS is `clang` under another name) and `make`. If the tools are already installed the command prints `xcode-select: error: command line tools are already installed, use "Software Update" to install updates`; that is fine. For CMake, install Homebrew from https://brew.sh (copy the one-line install command from that page into Terminal), then run `brew install cmake`; or download the macOS `.dmg` from https://cmake.org/download/ .

**Linux (Debian or Ubuntu):**

**File: terminal (not a saved file)**
```bash
sudo apt update
sudo apt install build-essential cmake
```
`sudo` asks for your password (nothing appears while you type it). Answer `Y` if apt asks to continue. On Fedora use `sudo dnf install gcc make cmake`; on Arch use `sudo pacman -S base-devel cmake`.

Expected result: the installers finish without an error message.

### Step 3. Check the tools
Open a **new** terminal: **Windows route A:** a new Windows PowerShell; **Windows route B:** a new **Developer PowerShell for VS** (Step 2, route B, item 2); macOS and Linux: a new Terminal. Run the check for your route.

gcc or clang (Windows route A, macOS, Linux):

**File: terminal (not a saved file)**
```text
gcc --version
cmake --version
```

Make (Windows route A runs the first line, macOS and Linux run the second):

**File: terminal (not a saved file)**
```text
mingw32-make --version
make --version
```

Microsoft route B (no Make):

**File: terminal (not a saved file)**
```text
cl
cmake --version
```

Expected result: a version line for each command. Your numbers will differ. For `gcc` the first line looks like `gcc (...) 14.2.0` (any version 11 or newer is fine; on MSYS2 it starts with `gcc.exe`; on macOS the text mentions `Apple clang`). `cmake --version` starts with `cmake version 3.` or higher, for example `cmake version 4.3.1`, and `3.21` is the oldest that works. `mingw32-make --version` and `make --version` start with `GNU Make`. For route B, `cl` prints a banner starting with `Microsoft (R) C/C++ Optimizing Compiler Version 19` and a usage hint; that is normal.

If a command says it is not found, jump to **Common mistakes**. **Break point: you can stop here and continue later.**

### Step 4. Create your working folder and an editor
Make a folder for this lesson and move into it. Windows PowerShell (Developer PowerShell on route B):

**File: terminal (not a saved file)**
```powershell
New-Item -ItemType Directory -Force -Path "$HOME/code101/c/lesson01" | Out-Null
Set-Location "$HOME/code101/c/lesson01"
```

macOS/Linux:

**File: terminal (not a saved file)**
```bash
mkdir -p "$HOME/code101/c/lesson01"
cd "$HOME/code101/c/lesson01"
```

Nothing is printed when it works. Confirm with `Get-Location` (PowerShell) or `pwd` (macOS/Linux): the path must end in `lesson01`. To return here later use the same `Set-Location` or `cd` line.

An **editor** is an application for writing and saving text files. Any plain text editor works; this course assumes **Visual Studio Code** (free, https://code.visualstudio.com/). Install it if you do not have it: Windows `winget install --id Microsoft.VisualStudioCode -e`; macOS `brew install --cask visual-studio-code`; Linux download the `.deb` or `.rpm` from the website. Open it, choose **File > Open Folder**, select `lesson01`, and accept the trust prompt only for your own folders. In the Extensions view (Ctrl+Shift+X; Cmd+Shift+X on macOS) you may install **C/C++** (id `ms-vscode.cpptools`); it colours the code and is optional. Use **Terminal > New Terminal** inside VS Code for the commands below on Windows route A, macOS and Linux. On route B type the commands in your Developer PowerShell window and use VS Code only to edit.

### Step 5. Write the program
In the Explorer (the file list on the left) hover over `lesson01` and choose **New File** (the page with a plus). Type `main.c` and press Enter. On Windows make sure the name is not `main.c.txt` (in File Explorer turn on **View > Show > File name extensions**). Type or paste the complete file:

**File: `main.c`**
```c
#include <stdio.h>

int main(void) {
    printf("Hello, C!\n");
    printf("My first program runs.\n");
    return 0;
}
```

Save with **Ctrl+S** (Windows/Linux) or **Cmd+S** (macOS). A dot on the tab means "not saved".

### Step 6. Predict, then build and run
**Predict first:** how many lines will the program print, and what does `\n` do? Write down your guess, then continue.

Build with the compiler in `lesson01`, the folder that holds `main.c`. gcc or clang (Windows route A in PowerShell, macOS, Linux):

**File: terminal (not a saved file)**
```text
gcc -std=c17 -Wall -Wextra -o app main.c
```

Microsoft route B (in Developer PowerShell for VS):

**File: terminal (not a saved file)**
```text
cl /nologo /std:c17 /W4 /D_CRT_SECURE_NO_WARNINGS /Fe:app.exe main.c
```

What the options mean: `-std=c17` or `/std:c17` selects the 2017 version of the C language; `-Wall -Wextra` or `/W4` turn on helpful **warnings** (messages about code that compiles but is probably a mistake); `-o app` or `/Fe:app.exe` names the finished program `app` (on Windows `app.exe`); `/D_CRT_SECURE_NO_WARNINGS` hides Microsoft-only notices about standard functions such as `scanf`; `/nologo` hides the banner.

Expected result: gcc prints nothing and returns to the prompt. `cl` prints `main.c` and then returns to the prompt (it also leaves `main.obj`, a harmless intermediate file). A new file `app` (Windows: `app.exe`) appears in the folder; check with `Get-ChildItem` (PowerShell) or `ls` (macOS/Linux).

## Run it
macOS and Linux:

**File: terminal (not a saved file)**
```text
./app
```

Windows PowerShell (both routes; `.\` means "in this folder"):

**File: terminal (not a saved file)**
```text
.\app
```

Expected output:
```text
Hello, C!
My first program runs.
```

## How it works
The compiler reads `main.c` top to bottom.

1. `#include <stdio.h>` asks the compiler to bring in the description of the **standard input/output library**: ready-made tools such as `printf`. Lines starting with `#` are instructions for the compiler's first step, not part of the program's behaviour.
2. `int main(void) { ... }` defines the **function** called `main`. A function is a named block of steps. Every C program starts running at `main`. `int` says it hands back a whole number when it finishes; `(void)` says it needs nothing to start.
3. `printf("Hello, C!\n");` calls the `printf` function to print the **string** (text in double quotes) inside the brackets. `\n` is an **escape sequence** meaning "start a new line". Each statement ends with a semicolon `;`, like a full stop.
4. `return 0;` hands the number 0 back to the operating system; 0 means "everything went well". Any other number means a problem.
5. Braces `{ }` group the statements that belong to `main`.

**Compiling** is the translation step; **running** starts the translated program. Misconception: running `gcc` does not run your program. It only makes the file `app`; you run that file in a second command. If you change `main.c`, you must build again before the change shows up.

## Try it
Write a **recipe card**. In a new folder `try01` next to `lesson01` create `main.c` with the starter below (or copy `exercise/starter`, see [exercise folders](../../README.md#exercise-folders)). To create the folder: PowerShell `New-Item -ItemType Directory -Force -Path "$HOME/code101/c/try01" | Out-Null; Set-Location "$HOME/code101/c/try01"`; macOS/Linux `mkdir -p "$HOME/code101/c/try01" && cd "$HOME/code101/c/try01"`. Open only `try01` in your editor (**File > Open Folder**).

**File: `main.c` (starter)**
```c
#include <stdio.h>

int main(void) {
    printf("Recipe: Tea\n");
    /* TODO: print the line "Ingredients:" and then three ingredient lines. */
    /* TODO: print a final line that lists the steps. */
    return 0;
}
```

Build and run in `try01` with the same two commands as in Step 6 and **Run it** (this exercise also uses `main.c` and `app`). Aim for this output (your own ingredients may differ if you prefer, but check the format):

```text
Recipe: Tea
Ingredients:
- 1 cup water
- 1 tea bag
- 1 spoon sugar
Steps: boil, steep, sip.
```

Then change it: add a line with a cooking time. Stretch (optional): print a blank line between the ingredients and the steps; decide for yourself how.

<details><summary>Solution</summary>

Replace the two TODO comment lines in `main.c`; every other line stays as in the starter. Build and run again.

**File: `main.c` (solution)**
```c
#include <stdio.h>

int main(void) {
    printf("Recipe: Tea\n");
    printf("Ingredients:\n");
    printf("- 1 cup water\n");
    printf("- 1 tea bag\n");
    printf("- 1 spoon sugar\n");
    printf("Steps: boil, steep, sip.\n");
    return 0;
}
```

</details>

## Check yourself
1. What does the compiler do, and what is the difference between building and running?
   <details><summary>Answer</summary>It translates your `.c` file into a program file; building makes the file, running starts it.</details>
2. What happens if you remove `\n` from the end of the first `printf`?
   <details><summary>Answer</summary>Both messages appear on the same line, because nothing starts a new line.</details>
3. Which function does every C program start in?
   <details><summary>Answer</summary>`main`.</details>
4. A line in your terminal starts with `error:` after a build. Has `app` been updated?
   <details><summary>Answer</summary>No. Fix the first error, save and build again.</details>

## Common mistakes
Messages below marked "typical message" are the usual wording; your compiler version may word them differently. The first error in the list is the one to fix.

| Symptom or error text | Cause | Fix |
|---|---|---|
| PowerShell: `The term 'gcc' is not recognized as the name of a cmdlet, function, script file, or operable program.` | The compiler is not on the PATH, or the terminal was opened before installing | Route A: redo the PATH step (check the folder exists with `Test-Path C:\msys64\ucrt64\bin\gcc.exe`, which must print `True`), then close all terminals and VS Code and open a new PowerShell. |
| PowerShell: `The term 'cl' is not recognized ...` | You are in a normal PowerShell, not the developer prompt | Open **Developer PowerShell for VS 2022** from the Start menu (Step 2, route B, item 2). |
| `gcc --version` works in the MSYS2 window but not in PowerShell | Only the MSYS2 window knows its own tools; the PATH entry is missing | Do Step 2, route A, item 3, then open a new PowerShell. |
| VS Code's terminal still says `gcc` is not recognized after the PATH step | VS Code was open during the change | Close every VS Code window and start it again. |
| `winget` is not recognized | An old Windows 10 without the App Installer | Use the download links in Step 2 instead of the `winget` lines. |
| macOS: `xcode-select: note: no developer tools were found` (typical message) | The Command Line Tools are not installed | Run `xcode-select --install` and wait for it to finish. |
| Linux: `E: Unable to locate package build-essential` (typical message) | The package list is out of date | Run `sudo apt update` first. |
| `cmake --version` says `cmake version 3.18...` or older | The system package is too old for lesson 12 | Install a newer CMake from https://cmake.org/download/ and open a new terminal. |
| `gcc: fatal error: no input files` (typical message) | Ran `gcc` without the file name | Add `main.c` at the end of the build command. |
| `error: expected ';' before 'return'` (typical message, line number varies) | A semicolon is missing at the end of the line above | Add `;` after the closing bracket of the previous `printf`. |
| `warning: implicit declaration of function 'printf'` or an error with similar words (typical message) | The line `#include <stdio.h>` is missing or misspelled | Add `#include <stdio.h>` as the first line. |
| `.\app` or `./app` says it cannot be found, or an old output appears | The build failed so no new program exists, or you are in the wrong folder | Scroll up for the first `error`, fix it, build again; check the folder with `Get-Location` or `pwd`. |
| Nothing changes after editing | The file is not saved (dot on the tab) or you did not build again | Save with Ctrl+S or Cmd+S, then build, then run. |
| `main.c.txt` exists instead of `main.c` | Windows hid the real extension | Show file name extensions and rename the file. |

## Best practice
Always compile with warnings on (`-Wall -Wextra`) and read them; many mistakes are caught before you ever run the program. Source: GCC manual, Warning Options https://gcc.gnu.org/onlinedocs/gcc/Warning-Options.html

## Going further
- The C language reference on cppreference: https://en.cppreference.com/w/c
- Microsoft's guide to the C standard options for `cl`: https://learn.microsoft.com/en-us/cpp/build/reference/std-specify-language-standard-version

## Summary
- You installed a C compiler and CMake and checked their versions.
- You opened a terminal and made a working folder.
- You wrote, built and ran a program that prints two lines.
- You fixed a missing semicolon by reading the first error.

## Next lesson
**[02. Types, printf and scanf](02-types-printf-scanf.md):** store numbers and text in variables, print them neatly and read what the user types.

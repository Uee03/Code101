# C 201, Phase 1: Data and errors

Source pack for lessons 01 to 03 of **C 201 (Hero to Super Hero)**. The lessons are in `tutorials/c/201-hero-to-super-hero/phase-1-data-and-errors/` of https://github.com/Uee03/Code101 (**Code > Download ZIP**, or `git clone https://github.com/Uee03/Code101.git`). Every file is shown in full in its lesson, so the pack is optional.

## Prerequisites and extraction
C 101 finished, with a C17 compiler installed as in C 101 lesson 01, Step 2: gcc 11 or newer, or clang, or Microsoft `cl` (Visual Studio 2019 16.8 or newer). Check with `gcc --version` (macOS `clang --version`; Windows route B, in Developer PowerShell for VS 2022, `cl`). Nothing else is needed. Windows: right-click `packs/c.zip` (this pack is the folder `c/201-hero-to-super-hero/phase-1-data-and-errors/` inside it, or the same folder in the repository), **Extract All**. macOS: double-click. Linux: `unzip`. Each lesson folder stands alone; no earlier phase is needed.

| Folder | Lesson | You build / exercise | Build command (in `code/`) |
|---|---|---|---|
| `01-dynamic-arrays-and-lists` | Dynamic arrays and linked lists | growable `IntVec`, singly linked `IntList` / `remove_all` with a `Node **link` | `gcc -std=c17 -Wall -Wextra -Wpedantic -o app main.c ivec.c ilist.c` |
| `02-hash-tables` | Hash tables | `StrMap` with chaining and growth, word count / open-addressing int set | `gcc -std=c17 -Wall -Wextra -Wpedantic -o app main.c strmap.c` |
| `03-error-handling-patterns` | Return codes, errno, goto cleanup | `num_read_file` with status enum and detail struct / `copy_file` with one cleanup exit | `gcc -std=c17 -Wall -Wextra -Wpedantic -o app main.c numfile.c` |

Microsoft compiler: replace the command by `cl /nologo /std:c17 /W4 /D_CRT_SECURE_NO_WARNINGS /Fe:app.exe <the .c files>`. Run the program with `./app` (macOS/Linux) or `.\app` (Windows PowerShell).

## Inside each lesson folder
| Folder or file | What it is |
|---|---|
| `code/` | the finished source of the lesson |
| `exercise/starter/` | compiling starting point with TODO comments; copy the whole folder and rename it `tryNN` |
| `exercise/solution/` | the answer (also compiles); try first |
| `verify.json` | maintainer checks for a later authorised run; learners can ignore it |

Lesson 03 writes small text files (`numbers_good.txt`, `numbers_bad.txt`, `sample.txt`, `sample_copy.txt`) in the folder where you run it; copy the lesson folder first if you want the pack to stay clean.

# Software Design 201, Phase 1: Creational patterns

Source pack for lessons 01 to 03 of **Software Design 201 (Hero to Super Hero)**. Every example is written twice, in **Python** and in **C#**; follow the language you know and use the other one to compare. The lessons also show a short TypeScript sketch in the text only. The optional originals are at https://github.com/Uee03/Code101 under `source/design/201-hero-to-super-hero/phase-1-creational/` (Code > Download ZIP, or git clone). Lessons can be followed without downloading anything. No third-party packages or art assets.

**Prerequisite:** Software Design 101 phases 3 and 4 (lessons 10, 13 and 15 are used) and Python 101 and/or C# 101.

| Folder | Lesson | You build |
|---|---|---|
| `01-factory-method-and-abstract-factory` | Factory Method and Abstract Factory | A delivery planner whose subclasses choose the transport, and a themed form whose factory creates a matching button and checkbox. |
| `02-builder-and-prototype` | Builder and Prototype | A `ComputerBuilder` with a validating `build()` and a `Director`, and a `Unit` registry with `clone()` that shows a shallow-copy bug. |
| `03-singleton-and-dependency-injection` | Singleton and why dependency injection is usually better | A Singleton `Settings`, the hidden-state problem it causes, and the same job done with constructor injection. |

## Inside each lesson folder
| Folder or file | What it is |
|---|---|
| `code/python/` | The finished Python program: one module per pattern and `main.py` that runs them. |
| `code/csharp/` | The same program in C#: one `.cs` file per pattern, `Program.cs` and `Lesson.csproj`. |
| `exercise/starter/python/`, `exercise/starter/csharp/` | The starting point of the Try it exercise, with TODO markers. |
| `exercise/solution/python/`, `exercise/solution/csharp/` | The complete answers; try before you look. |
| `verify.json` | Machine-readable run commands and expected output. You do not need it. |

## How to run any program
1. Install Python 3.10 or newer and/or the .NET SDK 11; you only need the language you are following. Check: `python --version` (macOS and Linux: `python3 --version`) prints `Python 3.x.y` with x of 10 or more; `dotnet --version` prints `11.0.x`. Install commands per operating system are in the "What to install" table of [lesson 01](https://github.com/Uee03/Code101/blob/main/tutorials/design/201-hero-to-super-hero/phase-1-creational/01-factory-method-and-abstract-factory.md#what-to-install).
2. Unzip: Windows, right-click the zip, **Extract All**, **Extract**. macOS: double-click the zip. Linux: **Extract Here** in the file manager, or run `unzip` in the download folder. The extracted root has the zip's name without `.zip`. In the all-phases zip, open the `design-201-phase-1-creational` folder first.
3. Open a terminal in the folder shown below. On Windows use PowerShell; on macOS or Linux use Terminal. Put paths with spaces in quotes.
4. Python: run `python main.py` (macOS and Linux: `python3 main.py`). C#: run `dotnet run --project . --nologo` in the folder that contains `Lesson.csproj`.
5. For an exercise, create your own empty folder (for example `~/code101/design201/try01`) and copy the **files** of `exercise/starter/python` (or `exercise/starter/csharp`, including `Lesson.csproj`) into it. Edit `main.py` or `Program.cs`, save, and run the same command from that folder.
6. Never copy `bin` or `obj` folders; they are build output.

## Exact starting folders
Choose **one** example. Commands work in PowerShell and Bash.

**Folder: extracted phase-pack root (contains `01-factory-method-and-abstract-factory` and PACK-README.md)**
```text
cd 01-factory-method-and-abstract-factory/code/python
python main.py
```

**Folder: extracted or cloned repository root `Code101` (contains `source` and `tutorials`), C# example**
```text
cd source/design/201-hero-to-super-hero/phase-1-creational/01-factory-method-and-abstract-factory/code/csharp
dotnet run --project . --nologo
```
See each lesson's Run it section for the exact output. All `Lesson.csproj` files are identical; only the `.cs` files change.

## First-timer time
Lesson 01: 60 minutes for one language; 02: 55; 03: 50 (plus about half as much again if you follow both languages).

## Needs
Python 3.10 or newer and/or .NET SDK 11 (`net11.0`); no package references, test frameworks, databases or servers. Source files use UTF-8 without BOM. `bin/` and `obj/` are build output and are excluded from packs.

Next: Phase 2, Structural patterns (lessons 04 to 07).

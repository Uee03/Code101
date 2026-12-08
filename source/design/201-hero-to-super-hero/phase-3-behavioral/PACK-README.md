# Software Design 201, Phase 3: Behavioral patterns

Source pack for lessons 08 to 11 of **Software Design 201 (Hero to Super Hero)**. Every example is written twice, in **Python** and in **C#**; follow the language you know and use the other one to compare. The lessons also show a short TypeScript sketch in the text only. The optional originals are at https://github.com/Uee03/Code101 under `source/design/201-hero-to-super-hero/phase-3-behavioral/` (Code > Download ZIP, or git clone). Lessons can be followed without downloading anything. No third-party packages or art assets.

**Prerequisite:** Phases 1 and 2 of this level (lessons 01 to 07) and Software Design 101 phases 3 and 4 (SOLID and everyday principles).

| Folder | Lesson | You build |
|---|---|---|
| `08-strategy-and-state` | Strategy and State | Shipping strategies swapped at run time, and a document workflow (draft, review, published) made of state classes. |
| `09-observer-and-mediator` | Observer and Mediator | A price feed with subscribers, and a signup form whose mediator decides when the register button is enabled. |
| `10-command-and-memento` | Command and Memento | A text editor with undoable commands and a history stack, and game-state snapshots restored in reverse order. |
| `11-iterator-template-method-visitor-chain` | Iterator, Template Method, Visitor and Chain of Responsibility | A playlist iterator, a two-format report template, area and description visitors, and an expense approval chain. |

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
2. Unzip: Windows, right-click the zip, **Extract All**, **Extract**. macOS: double-click the zip. Linux: **Extract Here** in the file manager, or run `unzip` in the download folder. The extracted root has the zip's name without `.zip`. In the all-phases zip, open the `design-201-phase-3-behavioral` folder first.
3. Open a terminal in the folder shown below. On Windows use PowerShell; on macOS or Linux use Terminal. Put paths with spaces in quotes.
4. Python: run `python main.py` (macOS and Linux: `python3 main.py`). C#: run `dotnet run --project . --nologo` in the folder that contains `Lesson.csproj`.
5. For an exercise, create your own empty folder (for example `~/code101/design201/try08`) and copy the **files** of `exercise/starter/python` (or `exercise/starter/csharp`, including `Lesson.csproj`) into it. Edit `main.py` or `Program.cs`, save, and run the same command from that folder.
6. Never copy `bin` or `obj` folders; they are build output.

## Exact starting folders
Choose **one** example. Commands work in PowerShell and Bash.

**Folder: extracted phase-pack root (contains `08-strategy-and-state` and PACK-README.md)**
```text
cd 08-strategy-and-state/code/python
python main.py
```

**Folder: extracted or cloned repository root `Code101` (contains `source` and `tutorials`), C# example**
```text
cd source/design/201-hero-to-super-hero/phase-3-behavioral/08-strategy-and-state/code/csharp
dotnet run --project . --nologo
```
See each lesson's Run it section for the exact output. All `Lesson.csproj` files are identical; only the `.cs` files change.

## First-timer time
Lesson 08: 55 minutes for one language; 09: 55; 10: 55; 11: 80, in two sittings (plus about half as much again if you follow both languages).

## Needs
Python 3.10 or newer and/or .NET SDK 11 (`net11.0`); no package references, test frameworks, databases or servers. Source files use UTF-8 without BOM. `bin/` and `obj/` are build output and are excluded from packs.

Next: Phase 4, Choosing patterns (lesson 12).

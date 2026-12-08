# Software Design 101, Phase 3: SOLID

Source pack for lessons 08 to 13 of **Software Design 101 (Zero to Hero)**. Every example is written twice, in **Python** and in **C#**; follow the language you know and use the other one to compare. The optional originals are at https://github.com/Uee03/Code101 under `source/design/101-zero-to-hero/phase-3-solid/` (Code > Download ZIP, or git clone). Lessons can be followed without downloading anything. No third-party packages or art assets.

| Folder | Lesson | You build |
|---|---|---|
| `08-why-design-matters` | Why design matters | One long invoice function and the same program split into small functions; coupling, cohesion and three code smells. |
| `09-single-responsibility` | Single Responsibility | An `Invoice` class with four jobs split into `Invoice`, a formatter, a store and an email sender. |
| `10-open-closed` | Open/Closed | A discount `if` chain replaced by rule classes; a new employee discount added in a new file. |
| `11-liskov-substitution` | Liskov Substitution | A gift card that cannot refund, fixed by splitting `Payable` and `Refundable`. |
| `12-interface-segregation` | Interface Segregation | A fat notifier interface with empty stubs split into email, SMS and push roles. |
| `13-dependency-inversion` | Dependency Inversion and injection by hand | An `OrderService` that builds its own sender, rebuilt with constructor injection and a fake; ends with a SOLID mixed review. |

## Inside each lesson folder
| Folder or file | What it is |
|---|---|
| `code/python/` | The finished Python program: `before.py` (the problem), `after.py` (the fix) and `main.py` (runs both). |
| `code/csharp/` | The same program in C#: `Before.cs`, `After.cs`, `Program.cs` and `Lesson.csproj`. |
| `exercise/starter/python/`, `exercise/starter/csharp/` | The starting point of the Try it exercise, with TODO markers. |
| `exercise/solution/python/`, `exercise/solution/csharp/` | The complete answers; try before you look. |
| `verify.json` | The commands and expected output used to check the lesson. |

## How to run any program
1. Install the language you follow: Python 3.10 or newer, or the .NET SDK 11.0.100 or later 11.0.1xx. The commands, checks and downloads are in the [lesson 08 Before you start](https://github.com/Uee03/Code101/blob/main/tutorials/design/101-zero-to-hero/phase-3-solid/08-why-design-matters.md#before-you-start) and the [track README](https://github.com/Uee03/Code101/blob/main/tutorials/design/README.md#what-to-install). Check with `python --version` (macOS and Linux `python3 --version`) or `dotnet --version`.
2. Unzip: Windows, right-click the zip and choose **Extract All**. macOS: double-click the zip. Linux: **Extract Here** in the file manager, or run `unzip` in the download folder. The extracted root has the zip's name without `.zip`. In the all-phases zip, open the `design-101-phase-3-solid` folder first.
3. Open a terminal in the folder shown below. On Windows use PowerShell; on macOS or Linux use Terminal. Put paths with spaces in quotes.
4. Python: run `python main.py` (macOS and Linux: `python3 main.py`). C#: run `dotnet run --project . --nologo` in the folder that contains `Lesson.csproj`.
5. For an exercise, copy the `starter/python` or `starter/csharp` folder into your own lesson folder (for example `~/code101/design101/lesson09/try02`, the name the lesson gives) and rename the copy; do not put the starter inside a folder that already holds your lesson files. Edit `main.py` or `Program.cs` and run the same command there. Save before running.
6. Never copy `bin` or `obj` folders; they are build output.

## Exact starting folders
Choose **one** example. Commands work in PowerShell and Bash.

**Folder: extracted phase-pack root (contains `08-why-design-matters` and PACK-README.md)**
```text
cd 08-why-design-matters/code/python
python main.py
```

**Folder: extracted or cloned repository root `Code101` (contains `source` and `tutorials`), C# example**
```text
cd source/design/101-zero-to-hero/phase-3-solid/08-why-design-matters/code/csharp
dotnet run --project . --nologo
```
See each lesson's Run it section for the exact output. All `Lesson.csproj` files are identical; only the `.cs` files change.

## First-timer time
Lesson 08: 35 minutes for one language; 09: 35; 10: 40; 11: 40; 12: 40; 13: 45 (plus the same again if you follow both languages).

## Needs
Python 3.10 or newer and/or .NET SDK 11 (`net11.0`); no package references, test frameworks, databases or servers. Source files use UTF-8 without BOM. `bin/` and `obj/` are build output and are excluded from packs.

Next: Phase 4, Everyday principles (lessons 14 to 16).

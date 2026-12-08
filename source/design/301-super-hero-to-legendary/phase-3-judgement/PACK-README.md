# Software Design 301, Phase 3: Judgement

Source pack for lessons 09 and 10 of **Software Design 301 (Super Hero to Legendary)**. Every example is written twice, in **Python** and in **C#**; follow the language you know and use the other one to compare. The optional originals are at https://github.com/Uee03/Code101 under `source/design/301-super-hero-to-legendary/phase-3-judgement/` (Code > Download ZIP, or git clone). Lessons can be followed without downloading anything.

| Folder | Lesson | You build |
|---|---|---|
| `09-choosing-patterns-in-one-service` | Choosing patterns: a decision framework and one realistic service | The "complete task" use case of Tasks and Teams with exactly the patterns it needs, and a count of the types the design uses. |
| `10-architecture-level-patterns-and-design-review` | Architecture-level patterns and a design review | A small hexagonal application, a fitness function that checks the dependency rule, and a design review exercise with an answer key. |

## Inside each lesson folder
| Folder or file | What it is |
|---|---|
| `code/python/` | The finished Python program (lesson 10 has `domain`, `application` and `adapters` folders inside). |
| `code/csharp/` | The same program in C#: `Program.cs`, more `.cs` files (lesson 10 has `Domain`, `Application` and `Adapters` folders) and `Lesson.csproj`. |
| `exercise/starter/python/`, `exercise/starter/csharp/` | The starting point of the Try it exercise, with TODO markers. |
| `exercise/solution/python/`, `exercise/solution/csharp/` | The complete answers; try before you look. |
| `verify.json` | The commands and expected output of the programs (used by the repository's check script; you can ignore it). |

## How to run any program
1. Install the tools for the language you follow (only one is needed). Check them in a **new** terminal:

   | Tool | Version | Install | Check (expected output) |
   |---|---|---|---|
   | Python | 3.10 or newer | Windows (PowerShell): `winget install --id Python.PythonInstallManager -e`; macOS: installer from https://www.python.org/downloads/; Debian/Ubuntu: `sudo apt update` then `sudo apt install python3 python3-venv` | Windows `python --version`, macOS/Linux `python3 --version`: prints `Python 3.10.0` or higher |
   | .NET SDK | 11.0.100 or a later 11.0.1xx | Windows: `winget install Microsoft.DotNet.SDK.11`; macOS: `.pkg` from https://dotnet.microsoft.com/en-us/download/dotnet/11.0; Linux: the install script on https://learn.microsoft.com/dotnet/core/install/linux-scripted-manual | `dotnet --version` prints `11.0.100` or a later `11.0.1xx` |
   | VS Code with `hediet.vscode-drawio` (optional) | current | https://code.visualstudio.com/download, then `code --install-extension hediet.vscode-drawio` | `code --list-extensions` lists `hediet.vscode-drawio`; it opens the lesson diagrams |
2. Unzip: Windows, right-click the zip, **Extract All**, **Extract**. macOS: double-click the zip. Linux: **Extract Here** in the file manager, or run `unzip` in the download folder. In the all-phases zip, open the `design-301-phase-3-judgement` folder first.
3. Open a terminal in the folder shown below. Put paths with spaces in quotes.
4. Python: run `python main.py` (macOS and Linux: `python3 main.py`). C#: run `dotnet run --project . --nologo` in the folder that contains `Lesson.csproj`.
5. Lesson 10's checker reads the layer folders next to the program: run it from the `python` folder or the `csharp` folder that contains them.
6. For an exercise, copy the `starter/python` or `starter/csharp` folder into your own folder (for example `~/code101/design301/try09/python`; the lesson text names the exact folder) and edit `main.py` or `Program.cs` there; for C# the copy must contain `Lesson.csproj`. Save, then run the same command in that folder.
7. Never copy `bin` or `obj` folders; they are build output.

## Exact starting folders
**Folder: extracted phase-pack root (contains `09-choosing-patterns-in-one-service` and PACK-README.md)**
```text
cd 09-choosing-patterns-in-one-service/code/python
python main.py
```

**Folder: extracted or cloned repository root `Code101` (contains `source` and `tutorials`), C# example**
```text
cd source/design/301-super-hero-to-legendary/phase-3-judgement/09-choosing-patterns-in-one-service/code/csharp
dotnet run --project . --nologo
```
See each lesson's Run it section for the exact output.

## First-timer time
Lesson 09: 75 minutes for one language; 10: 90 (plus about 30 more minutes if you follow both languages).

## Needs
Nothing besides the tools above: no packages, databases, servers, Docker or open ports, so there is nothing to clean up. Source files use UTF-8 without BOM. `bin/` and `obj/` are build output and are excluded from packs. The diagrams of this level are `.drawio` files in `tutorials/design/diagrams/` of the repository.

Next: Phase 4, Scale (lessons 11 to 13). After the last phase of this level (lesson 19), continue with the capstones (`capstones/platform` and a backend of your choice).

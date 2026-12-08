# Software Design 101, Phase 4: Everyday principles

Source pack for lessons 14 to 16 of **Software Design 101 (Zero to Hero)**. Every example is written twice, in **Python** and in **C#**; follow the language you know and use the other one to compare. The same files are in the course repository https://github.com/Uee03/Code101 under `source/design/101-zero-to-hero/phase-4-everyday-principles/` (Code > Download ZIP, or `git clone https://github.com/Uee03/Code101.git`). Each lesson shows every file in full, so the pack is optional. No third-party packages or art assets.

| Folder | Lesson | You build |
|---|---|---|
| `14-dry-kiss-yagni` | DRY, KISS and YAGNI | A totals module with a duplicated rule, a needless one-liner and unused extras, cleaned up; plus a case where lookalike code must stay separate. |
| `15-composition-over-inheritance` | Composition over inheritance | A notifier class tree replaced by interchangeable channel and tone parts; Slack added with one class. |
| `16-class-diagrams-and-review` | Reading and drawing class diagrams, and a mixed review | A messy `OrderProcessor` refactored with SRP, OCP, DIP and composition, plus Mermaid class diagrams you read and draw. |

## Inside each lesson folder
| Folder or file | What it is |
|---|---|
| `code/python/` | The finished Python program: `before.py`, `after.py` and `main.py` (lesson 14 also has `lookalikes.py`). |
| `code/csharp/` | The same program in C#: `Before.cs`, `After.cs`, `Program.cs` and `Lesson.csproj` (lesson 14 also has `Lookalikes.cs`). |
| `exercise/starter/python/`, `exercise/starter/csharp/` | The starting point of the Try it exercise, with TODO markers. |
| `exercise/solution/python/`, `exercise/solution/csharp/` | The complete answers; try before you look. |
| `verify.json` | The run commands and expected output for the automated check; you can ignore it. |

## What to install
You only need the language you follow, plus VS Code. Install steps: [Python 101 lesson 01](https://github.com/Uee03/Code101/blob/main/tutorials/python/101-zero-to-hero/phase-1-foundations/01-hello-python.md) and [C# 101 lesson 01](https://github.com/Uee03/Code101/blob/main/tutorials/csharp/101-zero-to-hero/phase-1-foundations/01-hello-csharp.md).

| Tool | Version | Check | Expected output |
|---|---|---|---|
| Python | 3.10 or newer | Windows `python --version`; macOS/Linux `python3 --version` | `Python 3.10.x` or higher |
| .NET SDK | 11.0 | `dotnet --version` | `11.0.100` or a later `11.0.x` |
| VS Code | any current release | `code --version` | a version number on the first line |

## How to run any program
1. Unzip: Windows, right-click the zip, **Extract All**, **Extract**. macOS: double-click the zip. Linux: **Extract Here** in the file manager, or run `unzip` in the download folder. The extracted root has the zip's name without `.zip`. In the all-phases zip, open the `design-101-phase-4-everyday-principles` folder first.
2. Open a terminal in the folder shown below. On Windows use PowerShell; on macOS or Linux use Terminal. Put paths with spaces in quotes.
3. Python: run `python main.py` (macOS and Linux: `python3 main.py`). C#: run `dotnet run --project . --nologo` in the folder that contains `Lesson.csproj`. The first C# run builds the project and takes a few seconds.
4. For an exercise, make a new folder of your own (for example `~/code101/design101/lesson15/try`), copy the contents of `starter/python` or `starter/csharp` into it, edit `main.py` or `Program.cs` and run the same command there. Save before running. Do not copy the whole `starter` folder into a folder you already made.
5. Never copy `bin` or `obj` folders; they are build output.
6. Lesson 16 also uses Markdown files with Mermaid diagrams. Current VS Code draws them in its built-in Markdown preview: open the `.md` file and press **Ctrl+Shift+V** (macOS: **Cmd+Shift+V**). The lessons' draw.io diagrams (`101-15-notifier-parts.drawio`, `101-16-order-processor.drawio`) are in `tutorials/design/diagrams/` of the repository; open them with the VS Code extension **Draw.io Integration** (`hediet.vscode-drawio`) or drag them onto https://app.diagrams.net.

## Exact starting folders
Choose **one** example. Commands work in PowerShell and Bash.

**Folder: extracted phase-pack root (contains `14-dry-kiss-yagni` and PACK-README.md)**
```text
cd 14-dry-kiss-yagni/code/python
python main.py
```

**Folder: extracted or cloned repository root `Code101` (contains `source` and `tutorials`), C# example**
```text
cd source/design/101-zero-to-hero/phase-4-everyday-principles/14-dry-kiss-yagni/code/csharp
dotnet run --project . --nologo
```
See each lesson's Run it section for the exact output. All `Lesson.csproj` files are identical; only the `.cs` files change.

## First-timer time
Lesson 14: 40 minutes for one language; 15: 40; 16: 60 in **two sittings**, with the break after Run it (plus the same again if you follow both languages).

## Needs
No package references, test frameworks, databases or servers. Source files use UTF-8 without BOM. `bin/` and `obj/` are build output and are excluded from packs.

Next: Phase 5, Documenting decisions (lessons 17 to 19). Level 201 of this track covers the catalogue of named design patterns.

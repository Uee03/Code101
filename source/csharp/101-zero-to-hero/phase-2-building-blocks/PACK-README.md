# C# 101, Phase 2: Building Blocks

Source pack for lessons 05 to 08 of **C# 101 (Zero to Hero)**. The optional originals are at https://github.com/Uee03/Code101 under `source/csharp/101-zero-to-hero/phase-2-building-blocks/` (Code > Download ZIP, or git clone). Lessons can be followed without downloading anything. No third-party packages or art assets.

| Folder | Lesson | You build |
|---|---|---|
| `05-loops` | Loops | A packing checklist that counts boxes, visits letters in a label, counts down checks and demonstrates skipping and stopping. |
| `06-methods` | Methods | A paint estimate: one method calculates a rectangular area and another prints the litres needed for a named room. |
| `07-arrays-lists-and-dictionaries` | Arrays, lists and dictionaries | A pantry inventory with two fixed shelves, an editable shopping list and a lookup from item names to stock counts. |
| `08-files` | Files | A tiny pantry file, read back and totalled. CSV means comma-separated values: one row per line and one cell per comma-separated field. |

## Inside each lesson folder
| Folder or file | What it is |
|---|---|
| code/ | The finished project from Steps. Type it yourself first; use this to compare. |
| exercise/starter/ | Starting project with TODO markers. |
| exercise/solution/ | Complete answer project; try before you look. |

## How to run any program
1. Install .NET SDK 11.0.100 (or a later 11.0.1xx servicing patch) and an editor using lesson 01. The SDK includes the runtime. These projects target net11.0; global.json pins the SDK feature band with latestPatch roll-forward. Official support decision checked 2026-11-23: https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core . Keep servicing updates installed.
2. Windows: right-click `packs/csharp.zip`, Extract All, Extract. macOS: double-click the zip. Linux: use Extract Here in the file manager, or unzip it in its download folder. The extracted root is `csharp`; this pack is the folder `csharp/101-zero-to-hero/phase-2-building-blocks/` inside it (or the same folder in the repository).
3. Open a terminal in a lesson's code folder (the folder containing Lesson.csproj). On Windows use PowerShell; on macOS/Linux use Terminal. Paths with spaces need quotes. The same dotnet command works on each OS.
4. Run dotnet run --project . --nologo. For interactive examples type answers and press Enter after each. Follow the lesson's Run it section for exact small input and captured output.
5. For an exercise, create a new folder `~/code101/csharp/exerciseNN` (use the lesson number), copy every file from the lesson's `exercise/starter/` folder into it (including `global.json` and `Lesson.csproj`), open that folder, edit the C# files and run the same command there. All .cs files beneath one project are compiled together, so do not mix exercise and main files. Save before running. Never copy bin or obj.

## Exact starting folders
Choose **one** example, not all three. Commands work in PowerShell and Bash.

**Folder: extracted phase-pack root (contains `05-loops` and PACK-README.md)**
```text
cd 05-loops/code
dotnet run --project . --nologo
```

**Folder: extracted `packs/csharp.zip` root (the folder `csharp`)**
```text
cd 101-zero-to-hero/phase-2-building-blocks/05-loops/code
dotnet run --project . --nologo
```

**Folder: extracted or cloned repository root `Code101` (contains source and tutorials)**
```text
cd source/csharp/101-zero-to-hero/phase-2-building-blocks/05-loops/code
dotnet run --project . --nologo
```
See that lesson's Run it section for input and exact output. The project files are identical across lessons; only C# files change. Source files still ship in full even where the text references an identical earlier file.

## First-timer time
Lessons 05-06: 35-40 minutes; 07: 40-50; 08: 30-40.

## Needs
.NET SDK 11.0.100 / net11.0; no package references, test frameworks, databases or servers. Windows 11 with SDK 11.0.100 produced the captured outputs; the macOS and Linux install routes follow the official documentation. Source files use UTF-8 without BOM. bin/ and obj/ are build output excluded from packs; programs create their own practice CSV files where applicable.

Next: Phase 3, Real programs (errors, objects, null safety and the project).

---
track: csharp
level: 101
phase: 3
phase_name: real-programs
lesson: 11
title: "Null safety and records"
time: 40-50 min
prerequisites: [101.3.10]
versions: { dotnet_sdk: "11.0.100 (latestPatch in 11.0.1xx)", target_framework: "net11.0" }
verified: 2026-11-23 on Windows 11, .NET SDK 11.0.100
source: source/csharp/101-zero-to-hero/phase-3-real-programs/11-null-safety-and-records/
assets: []
---

# 11. Null safety and records

## Why it matters
A receipt may have an empty notes box without the receipt itself being missing. Null safety makes missing information explicit; records describe bundles of values such as receipts.

## What you will build
An optional note, two equal receipt records and a revised copy. The example uses only text and a number.

## Before you start
- Prerequisite: lessons 01 to 10 ([lesson 01](../phase-1-foundations/01-hello-csharp.md) installs everything and creates `~/code101/csharp/lesson01`, whose `global.json` and `Lesson.csproj` you copy below).
- Tools: .NET SDK **11.0.100** (or a later 11.0.1xx patch) and VS Code, from lesson 01. Check: run `dotnet --version`; it prints `11.0.100` or a later `11.0.1xx`. Windows execution was verified; macOS and Linux follow the official documentation.
- Time: 40-50 min, including typing, running and the exercise. Work folder: `~/code101/csharp/lesson11` (created in Step 1).
- Optional comparison copy: `csharp/101-zero-to-hero/phase-3-real-programs/11-null-safety-and-records/` in `packs/csharp.zip`, or `source/csharp/101-zero-to-hero/phase-3-real-programs/11-null-safety-and-records/` in https://github.com/Uee03/Code101. Type the Steps in your own folder.

## Steps
### Step 1. Make your lesson folder and copy the project files
Run one of these from any folder. They create `~/code101/csharp/lesson11` and copy the two project files from lesson 01 (`global.json` pins the SDK, `Lesson.csproj` holds the build settings; both are explained in lesson 01, Steps 6-8).

**Folder: any (Windows PowerShell)**
```powershell
New-Item -ItemType Directory -Force "$HOME/code101/csharp/lesson11" | Out-Null
Set-Location "$HOME/code101/csharp/lesson11"
Copy-Item "$HOME/code101/csharp/lesson01/global.json", "$HOME/code101/csharp/lesson01/Lesson.csproj" .
Get-ChildItem
```
**Folder: any (macOS/Linux Bash)**
```bash
mkdir -p "$HOME/code101/csharp/lesson11"
cd "$HOME/code101/csharp/lesson11"
cp "$HOME/code101/csharp/lesson01/global.json" "$HOME/code101/csharp/lesson01/Lesson.csproj" .
ls
```
You see exactly two files: `global.json` and `Lesson.csproj`. If the copy reports that a file does not exist, finish lesson 01 first. Do not copy `Program.cs`, `bin` or `obj`.

### Step 2. Open the folder in VS Code
Choose **File > Open Folder**, select `~/code101/csharp/lesson11` and click **Select Folder** / **Open**. If VS Code asks whether you trust the authors, trust this folder you created yourself. **Terminal > New Terminal** opens a terminal that starts in this folder.

### Step 3. Keep the identical project settings
The two copied files are identical to lesson 01: no SDK, target-framework or other setting changes, and no `dotnet new` command. Only the folder name (`lesson11`) and the C# files below differ. Save every file with Ctrl+S (Windows/Linux) or Command+S (macOS); a dot on the tab means unsaved changes.

### Step 4. Plan the instructions
Focus on five connected ideas: a possibly absent value, safe access, a record, a changed copy, and comparing record values.

A **reference type** holds a reference (a way to reach a stored value); classes and record classes are examples. A **nullable reference type** permits null: `string?` says text may be absent, while `string` says it should be present. Nullable checking produces compiler warnings, not automatic runtime protection. The `??` fallback was introduced in lesson 03. The **null-conditional operator** `?.` reads a property only when the value is present; otherwise it gives null.

A **record** describes related data. `Receipt(string Description, decimal Amount)` supplies a constructor and readable properties named Description and Amount: the type comes first, then its name. `with` makes a **non-destructive copy**, keeping the original unchanged. `==` compares the data values (**value equality**), so separately created receipts can compare equal. Our record contains only text and a number; mutable nested data and record implementation details are outside this lesson.

### Step 5. Create Receipt.cs
In the VS Code Explorer, point at the folder name and click the **New File** icon. Name it `Receipt.cs` and put it directly beside Lesson.csproj, not inside bin or obj. Type all the following, then save. This defines a type used by the main program.

**File: `Receipt.cs`**
```csharp
public record Receipt(string Description, decimal Amount);
```

### Step 6. Write the complete program
Create Program.cs beside Lesson.csproj. Enter the full file below, including its punctuation. Save it before running. The numbered explanation in How it works follows its execution.

**File: `Program.cs`**
```csharp
using System.Globalization;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
string? note = null;
Console.WriteLine($"Note: {note ?? "(none)"}");
Console.WriteLine($"Note length: {note?.Length ?? 0}");
Receipt original = new Receipt("Lunch", 12.50m);
Receipt same = new Receipt("Lunch", 12.50m);
Receipt revised = original with { Amount = 13.00m };
Console.WriteLine($"Same values: {original == same}");
Console.WriteLine($"Original: {original.Amount:F2}; revised: {revised.Amount:F2}");
```

## Run it
Use any terminal (open a new one if you closed it) or VS Code **Terminal > New Terminal**. Check the current folder is `~/code101/csharp/lesson11` (or `source/csharp/101-zero-to-hero/phase-3-real-programs/11-null-safety-and-records/code` inside the optional repository copy). If you are lost, recover with Set-Location on Windows or cd on macOS/Linux:

**Folder: `any folder` (terminal)**
```powershell
Set-Location "$HOME/code101/csharp/lesson11"
```
**Folder: `any folder` (terminal)**
```bash
cd "$HOME/code101/csharp/lesson11"
```
Run this identical command on all three operating systems from the folder containing Lesson.csproj:

**Folder: `~/code101/csharp/lesson11` (terminal)**
```powershell
dotnet run --project . --nologo
```
No keyboard input is needed after starting this program.

Expected output, captured from a real run (program output only; your terminal also echoes the answers you type):

**Captured output**
```text
Note: (none)
Note length: 0
Same values: True
Original: 12.50; revised: 13.00
```


## How it works
1. `string? note = null` states that the note is absent, not an empty string. `??` gives the display fallback `(none)`.
2. `note?.Length` does not read Length on a missing note. Its null result becomes 0 through `?? 0`.
3. Receipt.cs supplies the data shape. The two constructor arguments fill Description and Amount in that order.
4. original and same hold matching values, so `==` returns true. `original with { Amount = 13.00m }` creates a revised receipt, copying Description and replacing Amount; original still holds 12.50.
5. A compiler warning is advice, not a runtime fix. Keep safe access or a fallback instead of ignoring a warning about null.

## Try it
Print an optional contact email using (no email) as fallback. Then create an updated record with ada@example.test and print the updated contact. Leave the original contact unchanged.

1. Create the exercise folder and copy the two project files into it (prints only the final listing: `global.json` and `Lesson.csproj`).

**Folder: any (Windows PowerShell)**
```powershell
New-Item -ItemType Directory -Force "$HOME/code101/csharp/exercise11" | Out-Null
Set-Location "$HOME/code101/csharp/exercise11"
Copy-Item "$HOME/code101/csharp/lesson01/global.json", "$HOME/code101/csharp/lesson01/Lesson.csproj" .
Get-ChildItem
```
**Folder: any (macOS/Linux Bash)**
```bash
mkdir -p "$HOME/code101/csharp/exercise11"
cd "$HOME/code101/csharp/exercise11"
cp "$HOME/code101/csharp/lesson01/global.json" "$HOME/code101/csharp/lesson01/Lesson.csproj" .
ls
```
2. In VS Code choose **File > Open Folder**, select `~/code101/csharp/exercise11`, create the two files shown below (`Contact.cs` and `Program.cs`) and save them. Work only in this folder, not in `lesson11`. (The same starter is in the optional comparison copy under `exercise/starter/`.)

**File: `~/code101/csharp/exercise11/Contact.cs` (starter)**
```csharp
public record Contact(string Name, string? Email);
```

**File: `~/code101/csharp/exercise11/Program.cs` (starter)**
```csharp
string? email = null;
Contact person = new Contact("Ada", email);
// TODO: print Ada: (no email), then copy person with Email = "ada@example.test".
Console.WriteLine("TODO");
```

3. In the terminal enter the exercise folder: PowerShell `Set-Location "$HOME/code101/csharp/exercise11"`; macOS/Linux `cd "$HOME/code101/csharp/exercise11"`. Then run (all operating systems):

**Folder: `~/code101/csharp/exercise11` (terminal)**
```powershell
dotnet run --project . --nologo
```
Unchanged starter output (before your work):

**Captured starter output**
```text
TODO
```

<details><summary>Solution</summary>

Keep `global.json` and `Lesson.csproj` unchanged from lesson 01. Replace only the C# files shown below to compare.

Keep `Contact.cs` identical to the starter above; only Program.cs changes.

**File: `~/code101/csharp/exercise11/Program.cs` (solution)**
```csharp
string? email = null;
Contact person = new Contact("Ada", email);
Console.WriteLine($"{person.Name}: {person.Email ?? "(no email)"}");
Contact updated = person with { Email = "ada@example.test" };
Console.WriteLine($"{updated.Name}: {updated.Email}");
```

Run the same command in the exercise folder. Captured solution output:

**Captured output**
```text
Ada: (no email)
Ada: ada@example.test
```

The solution follows the task directly: compare each changed instruction with the rule in the task and trace its values from top to bottom. The unchanged setup is shared with the main example.

</details>

## Check yourself
1. After the with copy changes Amount to 13.00, predict the Original and revised amounts.
   <details><summary>Answer</summary>Original: 12.50; revised: 13.00. The copy leaves original unchanged.</details>
2. What does ?. do for null?
   <details><summary>Answer</summary>It skips member access and yields null.</details>
3. Why do separately constructed receipts compare equal?
   <details><summary>Answer</summary>Record equality compares data values.</details>
4. Does with modify original?
   <details><summary>Answer</summary>No. It creates a copy with the requested changes; here its values are text and a number.</details>

## Common mistakes
These messages and symptoms were triggered using this lesson's project. Compiler paths and positions are omitted; `<project>` replaces a local path. **Errors** stop the build; **warnings** allow it to run. Read the first useful message before follow-on errors. Lines starting `at` after an exception form a **stack trace**, the chain of calls that led to the problem; start with the first exception line.

| Symptom or error text | Cause | Fix |
|---|---|---|
| `warning CS8602: Dereference of a possibly null reference.` | note?.Length ?? 0 was replaced with note.Length while note is null. | Keep ?. with a fallback. The warning allows the build, but the unsafe program will crash. |
| `Unhandled exception. System.NullReferenceException: Object reference not set to an instance of an object.` | The same unsafe note.Length read executed after Note: (none). | Use safe access; a warning does not supply a missing value. |
| `error CS1002: ; expected` | The final WriteLine lost its semicolon. | Restore the semicolon and save. |
| `Couldn't find a project to run. Ensure a project exists in ., or pass the path to the project using --project.` | dotnet run was started outside the folder containing Lesson.csproj. | Use the Set-Location / cd recovery command in Run it, then run again. |

If output still looks like an older version, look for a dot on the editor tab: it means **unsaved changes**. Save with Ctrl+S (Windows/Linux) or Command+S (macOS), then run again. If dotnet reports no project, use Set-Location / cd to the folder containing Lesson.csproj; do not run from the parent folder.

The CS8602 row is a **warning**: the build succeeds, prints `Note: (none)`, then the unsafe read crashes with NullReferenceException. Fix the warning before running again.

## Best practice
Enable nullable analysis and fix warnings by modelling missing values honestly and checking before access. Suppressing a warning does not prevent a null-reference exception.
Source: Microsoft Learn, Nullable reference types https://learn.microsoft.com/dotnet/csharp/nullable-references

## Next lesson
**[12. Project: expense tracker](12-expense-tracker.md)**: combine the building blocks into a saved expense tracker.

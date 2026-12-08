---
track: csharp
level: 101
phase: 3
phase_name: real-programs
lesson: 10
title: "Classes and objects"
time: 45-55 min
prerequisites: [101.3.09]
versions: { dotnet_sdk: "11.0.100 (latestPatch in 11.0.1xx)", target_framework: "net11.0" }
verified: 2026-11-23 on Windows 11, .NET SDK 11.0.100
source: source/csharp/101-zero-to-hero/phase-3-real-programs/10-classes-and-objects/
assets: []
---

# 10. Classes and objects

## Why it matters
A mechanical counter keeps its own count and offers a button that changes it. A class can bundle stored information with the operations allowed to change it.

## What you will build
Two independent counters, one for tickets and one for drinks. Only the ticket counter increases.

## Before you start
- Prerequisite: lessons 01 to 09 ([lesson 01](../phase-1-foundations/01-hello-csharp.md) installs everything and creates `~/code101/csharp/lesson01`, whose `global.json` and `Lesson.csproj` you copy below).
- Tools: .NET SDK **11.0.100** (or a later 11.0.1xx patch) and VS Code, from lesson 01. Check: run `dotnet --version`; it prints `11.0.100` or a later `11.0.1xx`. Windows execution was verified; macOS and Linux follow the official documentation.
- Time: 45-55 min, including typing, running and the exercise. Work folder: `~/code101/csharp/lesson10` (created in Step 1).
- Optional comparison copy: `csharp/101-zero-to-hero/phase-3-real-programs/10-classes-and-objects/` in `packs/csharp.zip`, or `source/csharp/101-zero-to-hero/phase-3-real-programs/10-classes-and-objects/` in https://github.com/Uee03/Code101. Type the Steps in your own folder.

## Steps
### Step 1. Make your lesson folder and copy the project files
Run one of these from any folder. They create `~/code101/csharp/lesson10` and copy the two project files from lesson 01 (`global.json` pins the SDK, `Lesson.csproj` holds the build settings; both are explained in lesson 01, Steps 6-8).

**Folder: any (Windows PowerShell)**
```powershell
New-Item -ItemType Directory -Force "$HOME/code101/csharp/lesson10" | Out-Null
Set-Location "$HOME/code101/csharp/lesson10"
Copy-Item "$HOME/code101/csharp/lesson01/global.json", "$HOME/code101/csharp/lesson01/Lesson.csproj" .
Get-ChildItem
```
**Folder: any (macOS/Linux Bash)**
```bash
mkdir -p "$HOME/code101/csharp/lesson10"
cd "$HOME/code101/csharp/lesson10"
cp "$HOME/code101/csharp/lesson01/global.json" "$HOME/code101/csharp/lesson01/Lesson.csproj" .
ls
```
You see exactly two files: `global.json` and `Lesson.csproj`. If the copy reports that a file does not exist, finish lesson 01 first. Do not copy `Program.cs`, `bin` or `obj`.

### Step 2. Open the folder in VS Code
Choose **File > Open Folder**, select `~/code101/csharp/lesson10` and click **Select Folder** / **Open**. If VS Code asks whether you trust the authors, trust this folder you created yourself. **Terminal > New Terminal** opens a terminal that starts in this folder.

### Step 3. Keep the identical project settings
The two copied files are identical to lesson 01: no SDK, target-framework or other setting changes, and no `dotnet new` command. Only the folder name (`lesson10`) and the C# files below differ. Save every file with Ctrl+S (Windows/Linux) or Command+S (macOS); a dot on the tab means unsaved changes.

### Step 4. Plan the instructions
Think of this lesson as four parts: the blueprint and its stored values, construction, controlled reading, and controlled updates.

A **class** is a blueprint; an **object**, also called an **instance**, is one particular value made from it. Its **state** is its current stored information. A **field** stores one part of that information. A **constructor** sets up a new instance; `new` creates space for it and runs that constructor.

**public** permits access from other code; **private** limits access to the declaring class. A **property** controls reading or changing information. A **getter** is the part that reads a property. `Name { get; }` is read-only to callers, with storage supplied by C# (an **auto-property**). `Count => count` is a **computed property**: its getter returns the expression on the right, here the field. That shorthand is an **expression-bodied getter**. Notice lowercase `count` is the private field; uppercase `Count` is the public property. C# treats them as different names.

An **instance method** acts on one particular object. **Encapsulation** keeps stored values and their update rules together; outside code will use Add instead of directly changing count. These ideas work as one small model, not eight separate exercises.

Put the blueprint in Counter.cs and top-level instructions in Program.cs, both beside Lesson.csproj. The project automatically includes C# files in its folder; no import of Counter.cs or explicit file list is needed. Avoid extra copies of Program.cs here: they would also be compiled.

### Step 5. Create Counter.cs
In the VS Code Explorer, point at the folder name and click the **New File** icon. Name it `Counter.cs` and put it directly beside Lesson.csproj, not inside bin or obj. Type all the following, then save. This defines a type used by the main program.

**File: `Counter.cs`**
```csharp
public class Counter
{
    private int count;
    public string Name { get; }
    public int Count => count;

    public Counter(string name, int startingCount)
    {
        Name = name;
        count = startingCount;
    }

    public void Add(int amount)
    {
        if (amount > 0)
        {
            count = count + amount;
        }
    }
}
```

### Step 6. Write the complete program
Create Program.cs beside Lesson.csproj. Enter the full file below, including its punctuation. Save it before running. The numbered explanation in How it works follows its execution.

**File: `Program.cs`**
```csharp
Counter first = new Counter("Tickets", 2);
Counter second = new Counter("Drinks", 0);
first.Add(3);
Console.WriteLine($"{first.Name}: {first.Count}");
Console.WriteLine($"{second.Name}: {second.Count}");
```

## Run it
Use any terminal (open a new one if you closed it) or VS Code **Terminal > New Terminal**. Check the current folder is `~/code101/csharp/lesson10` (or `source/csharp/101-zero-to-hero/phase-3-real-programs/10-classes-and-objects/code` inside the optional repository copy). If you are lost, recover with Set-Location on Windows or cd on macOS/Linux:

**Folder: `any folder` (terminal)**
```powershell
Set-Location "$HOME/code101/csharp/lesson10"
```
**Folder: `any folder` (terminal)**
```bash
cd "$HOME/code101/csharp/lesson10"
```
Run this identical command on all three operating systems from the folder containing Lesson.csproj:

**Folder: `~/code101/csharp/lesson10` (terminal)**
```powershell
dotnet run --project . --nologo
```
No keyboard input is needed after starting this program.

Expected output, captured from a real run (program output only; your terminal also echoes the answers you type):

**Captured output**
```text
Tickets: 5
Drinks: 0
```


## How it works
1. public class Counter defines a type other files in this project can use. private int count is a field accessible only inside Counter. Each object gets its own count; it is not shared.
2. public string Name { get; } is a read-only auto-property. C# supplies its storage; the constructor assigns its value. Callers can read it but cannot set it afterward.
3. public int Count => count is a computed read-only property. Here => means its getter returns the expression on the right, not a switch arm. Each read exposes the current field without permitting direct changes.
4. The constructor has the same name as the class and no return type, not even void. new Counter creates space for an object and calls its constructor with initial values. We accept the shown starting counts as valid for this small example.
5. Add is an **instance method**: it runs on a particular object. Unlike lesson 06's static helpers, Add belongs to one Counter object and is called through first or second. It accepts only positive increments. first.Add(3) changes first from 2 to 5; second remains at zero. **Encapsulation** keeps state and rules together instead of letting unrelated code alter fields freely.
6. Program.cs contains entry instructions; Counter.cs contains a type definition, not another top-level program. A property read has no parentheses, unlike a method call. **public** permits access from other code; **private** restricts it to the declaring type.

## Try it
The starter includes a complete SavingsJar class with a private balance, Name and Balance properties, constructor and Deposit method. In Program.cs deposit five units into the Trip jar and print Trip: 5. Keep the class file unchanged; practise using an object. Its int balance field starts at zero automatically even though no initial value is written. Local variables, unlike fields, must be assigned before reading.

1. Create the exercise folder and copy the two project files into it (prints only the final listing: `global.json` and `Lesson.csproj`).

**Folder: any (Windows PowerShell)**
```powershell
New-Item -ItemType Directory -Force "$HOME/code101/csharp/exercise10" | Out-Null
Set-Location "$HOME/code101/csharp/exercise10"
Copy-Item "$HOME/code101/csharp/lesson01/global.json", "$HOME/code101/csharp/lesson01/Lesson.csproj" .
Get-ChildItem
```
**Folder: any (macOS/Linux Bash)**
```bash
mkdir -p "$HOME/code101/csharp/exercise10"
cd "$HOME/code101/csharp/exercise10"
cp "$HOME/code101/csharp/lesson01/global.json" "$HOME/code101/csharp/lesson01/Lesson.csproj" .
ls
```
2. In VS Code choose **File > Open Folder**, select `~/code101/csharp/exercise10`, create the two files shown below (`SavingsJar.cs` and `Program.cs`) and save them. Work only in this folder, not in `lesson10`. (The same starter is in the optional comparison copy under `exercise/starter/`.)

**File: `~/code101/csharp/exercise10/SavingsJar.cs` (starter)**
```csharp
public class SavingsJar
{
    private int balance;
    public string Name { get; }
    public int Balance => balance;

    public SavingsJar(string name)
    {
        Name = name;
    }

    public void Deposit(int amount)
    {
        if (amount > 0)
        {
            balance = balance + amount;
        }
    }
}
```

**File: `~/code101/csharp/exercise10/Program.cs` (starter)**
```csharp
SavingsJar jar = new SavingsJar("Trip");
// TODO: deposit 5 and print Trip: 5.
Console.WriteLine("TODO");
```

3. In the terminal enter the exercise folder: PowerShell `Set-Location "$HOME/code101/csharp/exercise10"`; macOS/Linux `cd "$HOME/code101/csharp/exercise10"`. Then run (all operating systems):

**Folder: `~/code101/csharp/exercise10` (terminal)**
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

Keep `SavingsJar.cs` identical to the starter above; only Program.cs changes.

**File: `~/code101/csharp/exercise10/Program.cs` (solution)**
```csharp
SavingsJar jar = new SavingsJar("Trip");
jar.Deposit(5);
Console.WriteLine($"{jar.Name}: {jar.Balance}");
```

Run the same command in the exercise folder. Captured solution output:

**Captured output**
```text
Trip: 5
```

The solution follows the task directly: compare each changed instruction with the rule in the task and trace its values from top to bottom. The unchanged setup is shared with the main example.

</details>

## Check yourself
1. first.Add(3) runs. Predict the Drinks line: does second change too?
   <details><summary>Answer</summary>Drinks: 0. Each object has its own count.</details>
2. Why is count private?
   <details><summary>Answer</summary>Only Counter can change it directly, keeping updates behind its rules.</details>
3. What is special about a constructor?
   <details><summary>Answer</summary>Its name matches the class and it has no return type.</details>
4. Why can callers read Count but not assign it?
   <details><summary>Answer</summary>It has only a getter, an expression-bodied getter here.</details>

## Common mistakes
These messages and symptoms were triggered using this lesson's project. Compiler paths and positions are omitted; `<project>` replaces a local path. **Errors** stop the build; **warnings** allow it to run. Read the first useful message before follow-on errors. Lines starting `at` after an exception form a **stack trace**, the chain of calls that led to the problem; start with the first exception line.

| Symptom or error text | Cause | Fix |
|---|---|---|
| `error CS0122: 'Counter.count' is inaccessible due to its protection level` | Program.cs tried to read first.count instead of first.Name. | Read first.Count for the count; use first.Add(...) to change it. |
| `error CS0103: The name 'console' does not exist in the current context` | console was typed with a lowercase c. | Use Console with capital C. |
| `Couldn't find a project to run. Ensure a project exists in ., or pass the path to the project using --project.` | dotnet run was started outside the folder containing Lesson.csproj. | Use the Set-Location / cd recovery command in Run it, then run again. |

If output still looks like an older version, look for a dot on the editor tab: it means **unsaved changes**. Save with Ctrl+S (Windows/Linux) or Command+S (macOS), then run again. If dotnet reports no project, use Set-Location / cd to the folder containing Lesson.csproj; do not run from the parent folder.

## Best practice
Expose behaviour and properties rather than public mutable fields, so the object can keep its own update rules consistent.
Source: Microsoft Learn, Classes https://learn.microsoft.com/dotnet/csharp/fundamentals/types/classes

## Next lesson
**[11. Null safety and records](11-null-safety-and-records.md)**: make missing values explicit and model data with records.

---
track: design
level: 101
phase: 1
phase_name: thinking-in-systems
lesson: 03
title: "Layers and responsibilities"
time: 35 min
prerequisites: [design-101-02]
versions: { format: "Markdown and conservative Mermaid syntax; renderer-dependent" }
verified: 2026-12-06 on Windows 11 (run by the maintainer)
source: source/design/101-zero-to-hero/phase-1-thinking-in-systems/03-layers-and-responsibilities/
assets: []
---

# 03. Layers and responsibilities


## What you will be able to do
By the end of this lesson you will be able to:
- Assign presentation, application and data responsibilities.
- Read the call direction in a layered flowchart.
- Distinguish a logical layer from a separate computer.

## Recap
1. What order does a sequence diagram show?
   <details><summary>Answer</summary>Message order from top to bottom.</details>

2. Why label relationships?
   <details><summary>Answer</summary>So a reader can explain the purpose of each connection without guessing.</details>

## Why it matters
In a restaurant, the counter receives orders, the kitchen applies recipes and the stockroom tracks supplies. Moving every job to the counter would make mistakes hard to isolate. Layers give software similarly clear jobs without requiring a separate building for each one.

## What you will build
A top-to-bottom borrowing map with three responsibilities. The arrows mean calls from one layer to the next, not a timeline or a deployment plan.

## Before you start
- Complete lessons 01 and 02. Use your existing text editor and browser. No programming tools are needed.
- Time: 35 minutes including reading, saving the files and the exercise.
- Source pack (optional): every file is shown in full. The finished files, the exercise starter and the solution are in https://github.com/Uee03/Code101 under `source/design/101-zero-to-hero/phase-1-thinking-in-systems/03-layers-and-responsibilities/`. Download and extract as in [lesson 01](01-what-architecture-is.md#before-you-start); open the extracted folder, not the ZIP.
- Nothing is run: no command, server or database.

## Steps
### Step 1. Prepare a separate work folder
Same procedure as [lesson 01, Step 1](01-what-architecture-is.md#step-1-prepare-a-separate-work-folder); only the folder name changes.
1. Open your home folder, then `code101/design101` (created in lesson 01).
2. Create a folder named `lesson03` there. Windows: **right-click an empty area > New > Folder**. macOS: **File > New Folder**. Linux: the file manager's **New Folder** action.
3. Open your plain-text editor. Save each file below with **File > Save As** into `code101/design101/lesson03`, typing the exact filename. Windows Notepad: set **Save as type** to **All files** and **Encoding** to **UTF-8**. macOS: decline appending `.txt`. VS Code: **Ctrl+S** (macOS **Command+S**).

Expected result: `code101/design101/lesson03` exists and holds only this lesson's files as you add them.

### Step 2. Learn the words
A **layer** groups related responsibilities at a chosen level of detail. The **presentation layer** accepts user input and displays results. The **application layer** coordinates work and applies the use-case rules. The **data layer** reads and saves records.

For this simple layered design, a borrowing request moves from presentation to application to data. A real borrowing rule might limit active loans. We are drawing responsibilities, not implementing or proving that rule.

### Step 3. Give three layers distinct jobs
In `code101/design101/lesson03`, create `layers.mmd`. The question is: which part accepts the borrowing request, which decides, and which saves?

**File: `lesson03/layers.mmd`**
```text
flowchart TD
  presentation["Presentation layer: accept and display"]
  application["Application layer: apply borrowing rules"]
  data["Data layer: read and save records"]
  presentation -->|"Ask to borrow"| application
  application -->|"Load and save loan"| data
```

`TD` means top to bottom. Each quoted label combines a layer name with its responsibility. The two labelled edges show calls downward. Replies travel back to callers but are omitted to avoid drawing every relationship twice.

Check: `lesson03/layers.mmd` contains exactly the listing above.

### Step 4. Save the readable companion
In `code101/design101/lesson03`, create `diagram-sources.md` with the content below, copying only what is inside the outer four-backtick wrapper (including the inner three-backtick lines), as in [lesson 01, Step 4](01-what-architecture-is.md#step-4-save-the-readable-companion). Keep it in step with `layers.mmd` if you edit that file.

<details><summary>Complete companion document</summary>

**File: `lesson03/diagram-sources.md`**
````markdown
# Diagram source listings

These listings reproduce the editable diagram sources in this folder.

## layers.mmd

```mermaid
flowchart TD
  presentation["Presentation layer: accept and display"]
  application["Application layer: apply borrowing rules"]
  data["Data layer: read and save records"]
  presentation -->|"Ask to borrow"| application
  application -->|"Load and save loan"| data
```
````

</details>

### Step 5. Predict, then inspect
Predict the path of a borrowing request. If the loan limit changes, which layer owns the decision?

## Run it
Preview `layers.mmd` exactly as in [lesson 01, Run it](01-what-architecture-is.md#run-it): open the file, select all and copy; open https://mermaid.live/; click the **Code** panel, select all, paste the raw file text without backticks; read the preview on the right. Use only invented examples in a hosted tool.

**Expected output (typical):** Three boxes stack from Presentation to Application to Data. The first arrow reads Ask to borrow; the second reads Load and save loan.

## How it works
The presentation part collects the action and later displays confirmation. The application part decides whether borrowing is allowed and asks the data part to save the resulting loan. The data part handles stored records.

A **logical view** groups ideas by responsibility, regardless of where they run. A **deployment view** shows where programs run. This is a logical view: all three layers may be in one program on one computer.

**Misconception:** three layers require three servers. **Correction:** responsibility boundaries and machine boundaries answer different questions. This is a simple layered call structure, not a claim that every architecture must use it or that it is the same as inward-dependency designs.

## Try it
### 1. Guided practice
Fill the TODO labels with these jobs in their appropriate layers: display a loan confirmation; decide borrowing eligibility; save the loan record. Keep the labelled call directions.

1. In your file manager open `code101/design101` and create the folder `lesson03-try`.
2. Save the starter below as `lesson03-try/layers.mmd` (same saving procedure as Step 1). A `TODO` is a placeholder to replace, not Mermaid syntax. With the source pack you can instead copy its `exercise/starter` folder beside `lesson03` and rename the **copy** to `lesson03-try`.
3. Replace the three TODO labels, save, and preview the file as in Run it.

<details><summary>Complete starter files</summary>

**File: `lesson03-try/layers.mmd` (starter)**
```text
flowchart TD
  presentation["TODO show the result"]
  application["TODO decide eligibility"]
  data["TODO store the fact"]
  presentation -->|"Ask to borrow"| application
  application -->|"Load and save loan"| data
```

</details>

Save every changed file and preview it as in Run it, using the exercise file, not the original. Do not open the solution before trying.

### 2. Change practice
Add a due-date calculation to the responsibility description of the layer that decides the borrowing outcome. Explain why the display-only part should not be its only owner.

### 3. Stretch (optional)
Imagine a second interface used by a librarian. Describe which rules should be shared rather than copied into both interfaces.

<details><summary>Solution to guided practice</summary>

**File: `lesson03-try/layers.mmd` (solution)**
```text
flowchart TD
  presentation["Presentation: display loan confirmation"]
  application["Application: decide borrowing eligibility"]
  data["Data: save the loan record"]
  presentation -->|"Ask to borrow"| application
  application -->|"Load and save loan"| data
```

Compare your saved file with this one: same three layers and two labelled calls. Your change and stretch answers may differ.

</details>

## Check yourself
1. Which layer should decide whether a member may borrow another book?
   <details><summary>Answer</summary>The application layer in this simplified design. The presentation displays the decision and the data layer stores records.</details>

2. Predict the call path if presentation bypasses application and saves a loan directly.
   <details><summary>Answer</summary>The map would bypass the part assigned to borrowing rules. That risks saving a loan without the intended decision.</details>

3. Must the three boxes be deployed to three computers?
   <details><summary>Answer</summary>No. These are logical responsibility groups, not machines.</details>

## Common mistakes
These are likely symptoms to inspect, not captured error messages.

| Symptom | Cause | Fix |
|---|---|---|
| Two boxes both claim sole ownership of a rule | Responsibilities overlap without explanation | Choose the rule owner and label other parts as callers. |
| The arrows are described as seconds passing | A structure view was read as a sequence | Use lesson 02 notation for message order. |
| A database brand replaces the entire data responsibility | A tool name was substituted for a job | State what records are read or saved; add technology only when relevant. |

## Best practice
Judge an architecture against its responsibilities and constraints, not its number of layers. Source: ByteByteGo, [Software Architecture](https://bytebytego.com/guides/software-architecture/) (Tier 2).

## Going further
Lesson 04 opens the storage question; [lesson 06](../phase-2-diagram-toolkit/06-c4-context-and-containers.md) groups running applications rather than logical layers.

## Summary
- You practised how to assign presentation, application and data responsibilities.
- You practised how to read the call direction in a layered flowchart.
- You practised how to distinguish a logical layer from a separate computer.

## Next lesson
[04. Data and storage](04-data-and-storage.md): separate authoritative records from temporary copies.

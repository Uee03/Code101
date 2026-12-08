---
track: design
level: 101
phase: 1
phase_name: thinking-in-systems
lesson: 01
title: "What architecture is and why diagrams"
time: 40 min
prerequisites: [none]
versions: { format: "Markdown and conservative Mermaid syntax; renderer-dependent" }
verified: 2026-12-06 on Windows 11 (run by the maintainer)
source: source/design/101-zero-to-hero/phase-1-thinking-in-systems/01-what-architecture-is/
assets: []
---

# 01. What architecture is and why diagrams


## What you will be able to do
By the end of this lesson you will be able to:
- Explain architecture as choices about parts, responsibilities and relationships.
- Match a diagram to its reader and question.
- Draw a small system with a labelled relationship.

## Recap
None, this is the start.

## Why it matters
A city map helps a visitor find a museum; a water-pipe map helps a repair crew fix a leak. Neither map is the whole city. A useful system diagram makes the same choice: show the details this reader needs and leave the rest out.

## What you will build
A two-box map of a library visitor using a catalogue. You will also decide who the map helps and what it cannot answer. No application programming or terminal is needed.

## Before you start
- Prerequisite lessons: none.
- Time: 40 minutes including reading, saving the files and the exercise.
- Folder to work in: `code101/design101/lesson01` inside your home folder. Step 1 creates it.
- What to install: nothing new. You need the two tools below, which a normal computer already has. A browser displays websites; an editor changes saved text. No programming language, terminal, server or database is used in lessons 01 to 04. The list of every tool for the whole track is in the [track README](../../README.md#what-to-install).

| Tool | Why | Check it works | If missing |
|---|---|---|---|
| Plain-text editor: Notepad (Windows), TextEdit (macOS), the desktop's text editor such as gedit (Linux). VS Code also works | create and save the files in this lesson | open it and choose **File > Save As**: a save dialog opens | built in on every system; VS Code: https://code.visualstudio.com/download |
| Web browser: a current Edge, Firefox or Chrome | show each picture at https://mermaid.live/ | open https://mermaid.live/: a page with a code panel and a diagram opens | built in; Firefox: https://www.mozilla.org/firefox/new/ |

- Source pack (optional): every file is shown in full, so you can follow without it. The finished files, the exercise starter and the solution are in https://github.com/Uee03/Code101 under `source/design/101-zero-to-hero/phase-1-thinking-in-systems/01-what-architecture-is/`. On that page choose **Code > Download ZIP**, then extract it (Windows: right-click the ZIP and choose **Extract All**; macOS: double-click it; Linux: right-click it and choose **Extract Here**) and open the extracted folder, not the ZIP.
- “Source code” here means diagram text and short documents, not an application. Nothing is run.

## Steps
### Step 1. Prepare a separate work folder
A **folder** groups files; a **file** stores saved content. Do this once; every later lesson adds one more folder beside this one.
1. Open your home folder. Windows: press **Win+E**, click the address bar, type `%USERPROFILE%` and press Enter. macOS: in Finder choose **Go > Home**. Linux: open the file manager and choose **Home**.
2. Create a folder named `code101` if it is absent. Windows: **right-click an empty area > New > Folder**, type the name, press Enter. macOS: **File > New Folder**. Linux: the file manager's **New Folder** action.
3. Open `code101`, create `design101`, open it, then create `lesson01`. You now have `code101/design101/lesson01`. Do not put this work inside the optional source pack.
4. Open a plain-text editor. Windows: press Start, type **Notepad**, press Enter. macOS: press **Command+Space**, type **TextEdit**, press Return, then choose **Format > Make Plain Text**. Linux: open the desktop's text editor. VS Code is also suitable. Use plain text, not a word processor's rich-text format.
5. To save each file in this lesson: paste the complete listing into a new empty document, choose **File > Save As**, go to `code101/design101/lesson01`, type the exact filename shown and save. Windows Notepad: set **Save as type** to **All files** and **Encoding** to **UTF-8**, so `.txt` is not appended. macOS: if offered, decline appending `.txt`. VS Code: save with **Ctrl+S** (macOS **Command+S**); a dot on the tab means unsaved.
6. Windows only: in File Explorer choose **View > Show > File name extensions** (Windows 10: **View > File name extensions**) so you can read the real file names. On every system, check each final name in the file manager.

Expected result: `code101/design101/lesson01` exists and holds only this lesson's files as you add them.

### Step 2. Name the reader and question
An **architecture** is the important arrangement of a system: its parts, their responsibilities, their relationships and the decisions behind them. A **responsibility** is a part's job; a **relationship** explains how two parts interact. A **system** is a set of cooperating parts considered together. A **diagram** is a selective picture, not the system itself.

Write this purpose on paper: **Reader:** a new library volunteer. **Question:** who uses the catalogue, and why? **Scope:** finding books, not borrowing or payments. **Scope** means what the picture includes and excludes.

### Step 3. Map one person and one system
In `code101/design101/lesson01`, create `system.mmd`. A **flowchart** connects shapes to show structure or steps. A **node** is a named shape. An **edge** is a connecting line; its label explains the relationship. **Mermaid** turns small text descriptions into diagrams. A `.mmd` file holds only that description. Copy the full listing, but not the surrounding backticks.

**File: `lesson01/system.mmd`**
```text
flowchart LR
  reader["Library visitor"]
  system["Library catalogue"]
  reader -->|"Find a book"| system
```

`flowchart LR` chooses a left-to-right map. `reader` and `system` are identifiers, or internal names. The quoted text is the visible label. `-->` points from the user to the system; the text between vertical bars explains why. No colour is needed to understand it.

Check: `lesson01/system.mmd` contains exactly the listing above.

### Step 4. Save the readable companion
In `code101/design101/lesson01`, create `diagram-sources.md` with the content below. **Markdown** is plain text with lightweight formatting markers; `.md` is its usual extension. A **fence** is a line of backticks marking a block. This companion repeats each diagram file inside a fence so a Markdown **preview** (a formatted view of the source) can draw it. Copy only the content inside the outer four-backtick wrapper, including the inner three-backtick lines; the wrapper is this page's display frame. If you later change a diagram file, change its copy here too: the two files do not update each other.

<details><summary>Complete companion document</summary>

**File: `lesson01/diagram-sources.md`**
````markdown
# Diagram source listings

These listings reproduce the editable diagram sources in this folder.

## system.mmd

```mermaid
flowchart LR
  reader["Library visitor"]
  system["Library catalogue"]
  reader -->|"Find a book"| system
```
````

</details>

### Step 5. Predict, then inspect
Before opening the preview, predict: how many boxes and arrows will appear? Which way will the arrow point?

## Run it
No application command is needed; you preview the diagram in a browser.
1. In your editor open `code101/design101/lesson01/system.mmd`, press **Ctrl+A** (macOS **Command+A**) to select everything, then **Ctrl+C** (macOS **Command+C**) to copy.
2. In a browser open [Mermaid Live Editor](https://mermaid.live/).
3. Click inside its **Code** panel (the text area on the left), press **Ctrl+A** (macOS **Command+A**) to select the sample text, then **Ctrl+V** (macOS **Command+V**) to paste over it. Paste the raw file content, without Markdown backticks.
4. Read the preview panel on the right; it redraws as you paste.

Use only the invented examples here; do not paste confidential architecture into a hosted tool. Preview one file at a time; never paste two diagram types together. Local preview in VS Code is optional and is set up in lesson 05.

**Expected output (typical):** Two boxes, Library visitor and Library catalogue, with one arrow from the visitor to the catalogue labelled Find a book. Position, font and colour may differ between renderers.
## How it works
Read the picture as a sentence: a library visitor uses the catalogue to find a book. The catalogue's responsibility is finding books, while the visitor chooses what to seek. The labelled relationship records how they interact.

Different readers need different questions answered. A volunteer needs purpose and users. An implementer needs internal parts. A support colleague needs failure points. Architecture includes choices and reasons that one picture cannot hold.

**Misconception:** more boxes mean better architecture. **Correction:** extra detail can hide the answer. This picture deliberately cannot say where records are stored; lesson 04 adds that view.

## Try it
### 1. Guided practice
Fill the three TODO labels to show a museum visitor buying admission from a ticket desk. Keep two nodes and one edge. The picture should answer a visitor-service question, not show card-payment internals.

1. In your file manager open `code101/design101` and create the folder `lesson01-try`.
2. Save the starter below as `lesson01-try/system.mmd` (same saving procedure as Step 1, item 5). A `TODO` is a placeholder to replace, not Mermaid syntax. With the source pack you can instead copy its `exercise/starter` folder beside `lesson01` and rename the **copy** to `lesson01-try`.
3. Replace the three TODO labels, save, and preview the file as in Run it.

<details><summary>Complete starter files</summary>

**File: `lesson01-try/system.mmd` (starter)**
```text
flowchart LR
  reader["TODO reader"]
  system["TODO system"]
  reader -->|"TODO purpose"| system
```

</details>

Save every changed file and preview it as in Run it, using the exercise file, not the original. Do not open the solution before trying.

### 2. Change practice
Change the relationship to asking about opening hours. Keep the same two parts and explain what the new picture now answers.

### 3. Stretch (optional)
Choose a map for a nurse, a bookkeeper or a musician. State its reader and one question before drawing.

<details><summary>Solution to guided practice</summary>

**File: `lesson01-try/system.mmd` (solution)**
```text
flowchart LR
  reader["Museum visitor"]
  system["Ticket desk"]
  reader -->|"Buys admission"| system
```

Compare your saved file with this one: the same two nodes and one edge, with labels that answer the guided goal. Your change and stretch answers may differ.

</details>

## Check yourself
1. What three things does architecture arrange?
   <details><summary>Answer</summary>Parts, responsibilities and relationships; decisions explain why they are arranged that way.</details>

2. Would this volunteer map answer which database to back up?
   <details><summary>Answer</summary>No. The reader and question require another view, such as the storage view in lesson 04.</details>

3. Predict the number of arrows if only the catalogue label changes.
   <details><summary>Answer</summary>Still one. A node label changes the name, not the relationships.</details>

## Common mistakes
These are likely symptoms to inspect, not captured error messages.

| Symptom | Cause | Fix |
|---|---|---|
| A saved file has .mmd.txt at the end | The editor appended its text-file extension | Use Save As with All files on Windows and check file extensions. |
| The arrow tells the reader nothing | Its purpose label was deleted | Restore a short verb phrase describing the relationship. |
| The picture mixes book searches with every department | Scope was not chosen | Write one question and remove unrelated boxes. |

## Best practice
Choose the audience and question before choosing symbols. Source: freeCodeCamp, [System Architecture Documentation Best Practices and Tools](https://www.freecodecamp.org/news/system-architecture-documentation-best-practices-and-tools/) (Tier 2).

## Going further
The [C4 context guide](https://c4model.com/diagrams/system-context) shows why people and neighbouring systems make a useful first view. Lesson 06 applies it to the real platform.

## Summary
- You practised how to explain architecture as choices about parts, responsibilities and relationships.
- You practised how to match a diagram to its reader and question.
- You practised how to draw a small system with a labelled relationship.

## Next lesson
[02. Client, server and the request journey](02-client-server-request-journey.md): follow one web request in order.

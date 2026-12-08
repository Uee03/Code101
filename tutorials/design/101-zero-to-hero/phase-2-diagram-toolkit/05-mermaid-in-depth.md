---
track: design
level: 101
phase: 2
phase_name: diagram-toolkit
lesson: 05
title: "Mermaid in depth"
time: 70 min
prerequisites: [design-101-04]
versions: { format: "Markdown and conservative Mermaid syntax; renderer-dependent" }
verified: 2026-12-06 on Windows 11 (run by the maintainer)
source: source/design/101-zero-to-hero/phase-2-diagram-toolkit/05-mermaid-in-depth/
assets: []
---

# 05. Mermaid in depth


## What you will be able to do
By the end of this lesson you will be able to:
- Choose flowchart, sequence, class, ER or state notation for a question.
- Edit simple Mermaid identifiers, labels and relationships safely.
- Prepare Mermaid Markdown for GitHub and VS Code preview.

## Recap
1. What distinguishes a cache from a source of truth?
   <details><summary>Answer</summary>A cache is replaceable; authoritative records settle the fact.</details>

2. What do the two ends of MEMBER ||--o{ LOAN mean?
   <details><summary>Answer</summary>Each loan has exactly one member; each member can have zero or many loans.</details>

3. When is a sequence diagram better than a flowchart?
   <details><summary>Answer</summary>When the question is what happens in order for one scenario.</details>

## Why it matters
A city has street maps, train timetables and building floor plans. Trying to use a timetable as a street map creates confusion. Mermaid also has several notations; choosing the right one matters more than decorating it.

## What you will build
Five tiny views of Tasks and Teams: structure, one request, concepts, stored relationships and a sample task lifecycle. Each is a separate file answering one question. Take two sittings: pause after the sequence diagram.

## Before you start
- Prerequisite lessons: phase 1 (lessons 01 to 04). Keep the text editor and browser. VS Code is optional: the "Preview choices" section below installs it and shows how to preview Mermaid locally; the browser route in Run it needs nothing new. No backend, account or database is used.
- Time: 70 minutes including reading, saving the files and the exercise. You can take two sittings: pause after the sequence diagram (Step 4).
- Source pack (optional): every file is shown in full. The finished files, the exercise starter and the solution are in https://github.com/Uee03/Code101 under `source/design/101-zero-to-hero/phase-2-diagram-toolkit/05-mermaid-in-depth/`. Download and extract as in [lesson 01](../phase-1-thinking-in-systems/01-what-architecture-is.md#before-you-start); open the extracted folder, not the ZIP.
- Nothing is run: no command, server or database.

## Steps
### Step 1. Prepare a separate work folder
Same procedure as [lesson 01, Step 1](../phase-1-thinking-in-systems/01-what-architecture-is.md#step-1-prepare-a-separate-work-folder); only the folder name changes.
1. Open your home folder, then `code101/design101` (created in lesson 01).
2. Create a folder named `lesson05` there. Windows: **right-click an empty area > New > Folder**. macOS: **File > New Folder**. Linux: the file manager's **New Folder** action.
3. Open your plain-text editor. Save each file below with **File > Save As** into `code101/design101/lesson05`, typing the exact filename. Windows Notepad: set **Save as type** to **All files** and **Encoding** to **UTF-8**. macOS: decline appending `.txt`. VS Code: **Ctrl+S** (macOS **Command+S**).

Expected result: `code101/design101/lesson05` exists and will hold six files: `flow.mmd`, `sequence.mmd`, `class.mmd`, `er.mmd`, `state.mmd` and `diagram-sources.md`.

### Step 2. Meet the running example
From now on our real example is [Tasks and Teams](../../../../capstones/platform/README.md), a shared platform for teams, projects and tasks. Its [technical design document (TDD)](../../../../capstones/platform/TDD.md), a written account of the platform design, is the evidence for the names here. A **contract** is an agreed description of interactions between programs. The platform supplies that shared contract; clients and alternative backends implement it.

An **API**, application programming interface, is an agreed way for programs to request work. The **web client** presents work in a browser. The **backend** handles requests and work rules behind that interface. A **token** is a credential presented to a service; never put a real token in a diagram. These sequences assume the member is already signed in.

### Step 3. Answer who connects to what
In `code101/design101/lesson05`, create `flow.mmd`. Use a flowchart for the main relationship: a member views tasks through the web client and backend API.

**File: `lesson05/flow.mmd`**
```text
flowchart LR
  member["Team member"]
  web["Tasks and Teams web client"]
  api["Backend API"]
  member -->|"Views tasks"| web
  web -->|"Requests allowed tasks"| api
```

Keep identifiers short and unchanged when only renaming visible labels. Quoted labels can contain spaces or punctuation safely. Edge labels use quoted text between vertical bars. Use spaces, not tabs, and one statement per line.

Check: `lesson05/flow.mmd` contains exactly the listing above.

### Step 4. Answer what happens in order
In `code101/design101/lesson05`, create `sequence.mmd`. This sequence shows only a successful read of a task the member is allowed to see. Access is checked before work data is returned.

**File: `lesson05/sequence.mmd`**
```text
sequenceDiagram
  actor Member
  participant Web
  participant API
  participant Database
  Member->>Web: Open a task
  Web->>API: Read task with access token
  API->>API: Validate token and check team access
  API->>Database: Read allowed task
  Database-->>API: Task row
  API-->>Web: Task data
  Web-->>Member: Show task
```

The API self-message is an internal check, not another machine. It summarises token validation and team-access checks; detailed checks can require their own stored-data reads, omitted here. The token is validated, not merely accepted because it exists. **Break here** if taking two sittings.

Check: `lesson05/sequence.mmd` contains exactly the listing above.

### Step 5. Answer which concepts are related
In `code101/design101/lesson05`, create `class.mmd`. A **class diagram** shows types of things, their properties and relationships. **UML**, Unified Modeling Language, is a family of modelling notations that includes class and sequence diagrams. This is a conceptual view using platform field names, not a claim about a particular backend's source classes.

**File: `lesson05/class.mmd`**
```text
classDiagram
  class Project {
    string name
  }
  class Task {
    string title
    string status
  }
  Project "1" --> "0..*" Task : groups
```

Project has a name; Task has a title and status. Quoted multiplicities `1` and `0..*` mean one and zero-or-many. This is an association, a stated relationship, not inheritance. No methods or programming-language syntax are needed.

Check: `lesson05/class.mmd` contains exactly the listing above.

### Step 6. Answer which stored records refer to which
In `code101/design101/lesson05`, create `er.mmd`. Use ER notation when keys and stored references are the question. `uuid` denotes a universally unique identifier, a kind of identifier used by the platform; `string` denotes text.

**File: `lesson05/er.mmd`**
```text
erDiagram
  PROJECTS ||--o{ TASKS : contains
  PROJECTS {
    uuid id PK
    string name
  }
  TASKS {
    uuid id PK
    uuid project_id FK
    string title
    string status
  }
```

A task has one project, recorded by project_id. The actual platform has more fields and tables. This deliberate subset is neither a complete database schema nor a migration script.

Check: `lesson05/er.mmd` contains exactly the listing above.

### Step 7. Answer how one task changes state
In `code101/design101/lesson05`, create `state.mmd`. A **state** is a named condition. A **transition** is a move in the illustrated workflow. A **state diagram** follows one thing over time, not messages between several programs.

**File: `lesson05/state.mmd`**
```text
stateDiagram-v2
  [*] --> todo
  todo --> in_progress : start
  in_progress --> blocked : report obstacle
  blocked --> in_progress : remove obstacle
  in_progress --> done : complete
```

`[*]` marks the start here. The labels after colons name events. The sample follows todo, in_progress, blocked and done. It omits cancelled and other possible changes in the platform; it is a teaching workflow, not an exhaustive rule enforced by the API.

Check: `lesson05/state.mmd` contains exactly the listing above.

### Step 8. Save the readable companion
In `code101/design101/lesson05`, create `diagram-sources.md` with the content below, copying only what is inside the outer four-backtick wrapper (including the inner three-backtick lines), as in [lesson 01, Step 4](../phase-1-thinking-in-systems/01-what-architecture-is.md#step-4-save-the-readable-companion). Keep it in step with the five `.mmd` files if you edit them.

<details><summary>Complete companion document</summary>

**File: `lesson05/diagram-sources.md`**
````markdown
# Diagram source listings

These listings reproduce the editable diagram sources in this folder.

## class.mmd

```mermaid
classDiagram
  class Project {
    string name
  }
  class Task {
    string title
    string status
  }
  Project "1" --> "0..*" Task : groups
```

## er.mmd

```mermaid
erDiagram
  PROJECTS ||--o{ TASKS : contains
  PROJECTS {
    uuid id PK
    string name
  }
  TASKS {
    uuid id PK
    uuid project_id FK
    string title
    string status
  }
```

## flow.mmd

```mermaid
flowchart LR
  member["Team member"]
  web["Tasks and Teams web client"]
  api["Backend API"]
  member -->|"Views tasks"| web
  web -->|"Requests allowed tasks"| api
```

## sequence.mmd

```mermaid
sequenceDiagram
  actor Member
  participant Web
  participant API
  participant Database
  Member->>Web: Open a task
  Web->>API: Read task with access token
  API->>API: Validate token and check team access
  API->>Database: Read allowed task
  Database-->>API: Task row
  API-->>Web: Task data
  Web-->>Member: Show task
```

## state.mmd

```mermaid
stateDiagram-v2
  [*] --> todo
  todo --> in_progress : start
  in_progress --> blocked : report obstacle
  blocked --> in_progress : remove obstacle
  in_progress --> done : complete
```
````

</details>

### Step 9. Predict, then inspect
Predict which file answers: what can happen after blocked? Then predict whether renaming the visible web-client label changes the number of flowchart arrows.

### Preview choices: local editor or GitHub
The companion document puts `mermaid` after each three-backtick opening fence. The `.mmd` files themselves must not contain those fences.

**Option A: VS Code local preview (recommended).**
1. Install VS Code if `code --version` does not print a version (open a new terminal first). Windows (PowerShell): `winget install --id Microsoft.VisualStudioCode -e`; if `winget` is not found, download the **User Installer** from https://code.visualstudio.com/download, run it and accept the defaults (**Next** until **Install**, then **Finish**). macOS: download the macOS build from the same page, unzip it if needed and drag **Visual Studio Code** into **Applications**, or run `brew install --cask visual-studio-code`. Debian/Ubuntu: download the `.deb` from the same page and run `sudo apt install ./<the-file-name>.deb`, or run `sudo snap install --classic code`. Other Linux: follow the [official Linux setup](https://code.visualstudio.com/docs/setup/linux). Do not install anything on a managed device without approval.
2. Check: in a new terminal run `code --version`. Expected: three lines, a version number such as `1.xx.x`, a commit id and an architecture. macOS: if `code` is not found, open VS Code, press **Command+Shift+P**, type `Shell Command: Install 'code' command in PATH` and press Enter.
3. Start VS Code (Windows: Start menu **Visual Studio Code**; macOS: Applications; Linux: applications menu). Choose **File > Open Folder** (macOS **File > Open Folder...**), select `code101/design101/lesson05` and click **Select Folder**. If a trust prompt appears, choose **Yes, I trust the authors**: this is your own folder.
4. In the **Explorer** list on the left click `diagram-sources.md`.
5. Open the preview: press **Ctrl+Shift+V** (macOS **Command+Shift+V**), or right-click the editor tab and choose **Open Preview**. To see source and preview side by side press **Ctrl+K** then **V** (macOS **Command+K** then **V**).
6. Expected: five drawn diagrams, one under each `##` heading. VS Code's built-in Markdown preview draws Mermaid in `mermaid` fenced blocks ([VS Code Markdown documentation](https://code.visualstudio.com/docs/languages/markdown#_mermaid-diagram-rendering)). If you see the text instead of pictures, your VS Code is old: choose **Help > Check for Updates** (macOS **Code > Check for Updates**), restart, and repeat step 5. If updating is not permitted, use the browser route in Run it.
**Option B: GitHub (read only, no install).** In a browser open https://github.com/Uee03/Code101, go to `source/design/101-zero-to-hero/phase-2-diagram-toolkit/05-mermaid-in-depth/code/diagram-sources.md` and, if GitHub shows the source, choose **Preview**. GitHub draws Mermaid fences in `.md` files; a raw `.mmd` file is shown as text. No account is needed to read it. Do not upload private diagrams just to preview them.

## Run it
Preview each `.mmd` file in a browser, one at a time, as in [lesson 01, Run it](../phase-1-thinking-in-systems/01-what-architecture-is.md#run-it): open the file in your editor, select all and copy; open https://mermaid.live/; click the **Code** panel, select all, paste the raw file text without backticks; read the preview on the right. The five files are `flow.mmd`, `sequence.mmd`, `class.mmd`, `er.mmd` and `state.mmd`. Use only invented examples in a hosted tool. The local alternative is Option A above.

**Expected output (typical):** Five separate pictures: a three-node flow; an ordered task-read interaction; Project linked to Task; PROJECTS linked to TASKS with keys; and a lifecycle with a route from blocked back to in_progress. Layout is renderer-dependent.

## How it works
The first line selects the grammar. Flowcharts explain connections. Sequences explain message order. Classes explain concepts and their properties. ER views explain stored keys and cardinality. States explain one item's lifecycle.

**Rendering** means turning source text into a picture. GitHub and VS Code may bundle different Mermaid versions. These files deliberately use long-established syntax, not experimental C4 commands or new styling features. The Markdown companion can show all five in one document.

**Misconception:** an ER diagram and a class diagram are interchangeable. **Correction:** they can describe related ideas, but foreign keys answer a storage question and class properties answer a concept/type question. Neither proves code follows the drawing.

## Try it
### 1. Guided practice
Replace the two TODO transition labels in the starter. Make a task become blocked while awaiting review, then resume after review is received. Keep the same states and transitions; do not add a direct blocked-to-done move.

1. In your file manager open `code101/design101` and create the folder `lesson05-try`.
2. Save the starter below as `lesson05-try/state.mmd` (same saving procedure as Step 1). A `TODO` is a placeholder to replace, not Mermaid syntax. With the source pack you can instead copy its `exercise/starter` folder beside `lesson05` and rename the **copy** to `lesson05-try`.
3. Replace the two TODO texts, save, and preview the file as in Run it.

<details><summary>Complete starter files</summary>

**File: `lesson05-try/state.mmd` (starter)**
```text
stateDiagram-v2
  [*] --> todo
  todo --> in_progress : start
  in_progress --> blocked : TODO cause
  blocked --> in_progress : TODO recovery
  in_progress --> done : complete
```

</details>

Save every changed file and preview it as in Run it, using the exercise file, not the original. Do not open the solution before trying.

### 2. Change practice
In your file manager, open `code101/design101/lesson05`, select `flow.mmd` and copy it (**Ctrl+C**, macOS **Command+C**). Open `code101/design101/lesson05-try` and paste it (**Ctrl+V**, macOS **Command+V**) beside `state.mmd`. Open the copied `flow.mmd` in your editor and rename only the quoted visible web-client label (`Tasks and Teams web client`); keep its identifier (`web`) and both relationships unchanged. Save, then preview that copied file as in Run it. Explain why the structure (three nodes, two arrows) stays the same.

### 3. Stretch (optional)
Pick one question a non-technical teammate asked. Choose just one of these five diagram types and explain your choice.

<details><summary>Solution to guided practice</summary>

**File: `lesson05-try/state.mmd` (solution)**
```text
stateDiagram-v2
  [*] --> todo
  todo --> in_progress : start
  in_progress --> blocked : awaiting review
  blocked --> in_progress : review received
  in_progress --> done : complete
```

Compare your saved file with this one: same states, with the two labelled transitions filled in. Your change and stretch answers may differ.

</details>

## Check yourself
1. Which view answers what can happen after blocked?
   <details><summary>Answer</summary>The state diagram. This teaching workflow has a transition back to in_progress; it is not the complete platform state contract.</details>

2. Predict the arrow count after only a quoted flowchart label is renamed.
   <details><summary>Answer</summary>It stays two. The identifiers and edge statements did not change.</details>

3. Why might a .mmd file show text while diagram-sources.md shows pictures?
   <details><summary>Answer</summary>Markdown previews and GitHub render mermaid fenced blocks in .md documents. A raw .mmd file is diagram source and may require a dedicated editor.</details>

## Common mistakes
These are likely symptoms to inspect, not captured error messages.

| Symptom | Cause | Fix |
|---|---|---|
| Backticks appear inside a .mmd file | Markdown wrapper was copied into raw source | Keep fences only in the Markdown companion, not in .mmd files. |
| A class view is expected to define database foreign keys | The diagram type does not match the question | Use the ER file for stored keys and references. |
| A local preview shows literal text | An older editor or wrong file/view is open | Open the .md companion and its Markdown preview; check editor support before adding extensions. |

## Best practice
Choose the diagram type by the question and use documented, simple syntax. Sources: Mermaid [Introduction](https://mermaid.js.org/intro/), [Class diagrams](https://mermaid.js.org/syntax/classDiagram.html) and [State diagrams](https://mermaid.js.org/syntax/stateDiagram.html).

## Going further
Rendering sources: [GitHub diagrams](https://docs.github.com/en/get-started/writing-on-github/working-with-advanced-formatting/creating-diagrams) and [VS Code Markdown preview](https://code.visualstudio.com/docs/languages/markdown). Lesson 06 applies a consistent zoom level to the platform.

## Summary
- You practised how to choose flowchart, sequence, class, ER or state notation for a question.
- You practised how to edit simple Mermaid identifiers, labels and relationships safely.
- You practised how to prepare Mermaid Markdown for GitHub and VS Code preview.

## Next lesson
[06. The C4 model: context and containers](06-c4-context-and-containers.md): keep context and container views at consistent zoom levels.

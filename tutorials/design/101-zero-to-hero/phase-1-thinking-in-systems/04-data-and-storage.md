---
track: design
level: 101
phase: 1
phase_name: thinking-in-systems
lesson: 04
title: "Data and storage"
time: 45 min
prerequisites: [design-101-03]
versions: { format: "Markdown and conservative Mermaid syntax; renderer-dependent" }
verified: 2026-12-06 on Windows 11 (run by the maintainer)
source: source/design/101-zero-to-hero/phase-1-thinking-in-systems/04-data-and-storage/
assets: []
---

# 04. Data and storage


## What you will be able to do
By the end of this lesson you will be able to:
- Choose between a database, cache and file store for a stated need.
- Read one-to-many relationships in an entity relationship diagram.
- Identify primary and foreign keys in a small loan model.

## Recap
1. Which layer saves a loan record?
   <details><summary>Answer</summary>The data layer in lesson 03's simplified design.</details>

2. Does a map of layers tell you what order messages occur?
   <details><summary>Answer</summary>No. Use a sequence diagram for message order.</details>

## Why it matters
A post office keeps an official delivery register, a convenient copy of today's route and parcels on shelves. Losing the temporary route copy should not erase the official register. Software storage also needs an explicit distinction between authoritative records and replaceable copies.

## What you will build
A storage-choice map plus a small loan data model. For this teaching library, each BOOK record means one physical copy. The model includes historical loans; it does not yet enforce a one-active-loan rule.

## Before you start
- Complete lessons 01 to 03. Use the same editor and browser. You will draw a database, not install one.
- Time: 45 minutes including reading, saving the files and the exercise.
- Source pack (optional): every file is shown in full. The finished files, the exercise starter and the solution are in https://github.com/Uee03/Code101 under `source/design/101-zero-to-hero/phase-1-thinking-in-systems/04-data-and-storage/`. Download and extract as in [lesson 01](01-what-architecture-is.md#before-you-start); open the extracted folder, not the ZIP.
- Nothing is run: no command, server or database. You draw a database; you do not install one.

## Steps
### Step 1. Prepare a separate work folder
Same procedure as [lesson 01, Step 1](01-what-architecture-is.md#step-1-prepare-a-separate-work-folder); only the folder name changes.
1. Open your home folder, then `code101/design101` (created in lesson 01).
2. Create a folder named `lesson04` there. Windows: **right-click an empty area > New > Folder**. macOS: **File > New Folder**. Linux: the file manager's **New Folder** action.
3. Open your plain-text editor. Save each file below with **File > Save As** into `code101/design101/lesson04`, typing the exact filename. Windows Notepad: set **Save as type** to **All files** and **Encoding** to **UTF-8**. macOS: decline appending `.txt`. VS Code: **Ctrl+S** (macOS **Command+S**).

Expected result: `code101/design101/lesson04` exists and holds only this lesson's files as you add them.

### Step 2. Learn the words
A **database** organises records and can enforce relationships between them. A **cache** keeps a reusable copy that may be discarded and rebuilt. A **file** stores a named block of data, such as a cover image. A **source of truth** is the authoritative place to resolve conflicting copies.

Our source of truth for loans is the database. A cached catalogue can be briefly old, so it must not decide whether a copy is available to borrow. Cover images are files; their location could be recorded in the database without storing the image there.

### Step 3. Choose storage by purpose
In `code101/design101/lesson04`, create `storage.mmd`. This is a conceptual storage sketch. A box represents a storage role, not necessarily a separate server.

**File: `lesson04/storage.mmd`**
```text
flowchart LR
  app["Library service"]
  db["Database: loan records"]
  cache["Cache: temporary catalogue copies"]
  files["Files: cover images"]
  app -->|"Read and save truth"| db
  app -->|"Reuse recent results"| cache
  app -->|"Read cover image"| files
```

All arrows begin at the library service. Database stores authoritative loans, cache reuses temporary catalogue results, and files hold cover images. Nothing says the cache is required in every app.

Check: `lesson04/storage.mmd` contains exactly the listing above.

### Step 4. Connect members, books and loans
In `code101/design101/lesson04`, create `data.mmd`. An **entity** is a kind of thing represented by records. An **entity relationship diagram**, or **ER diagram**, shows these things and how their records relate. A **primary key** (`PK`) uniquely identifies a record. A **foreign key** (`FK`) refers to another record's key. **Cardinality** means how many records may participate in a relationship.

**File: `lesson04/data.mmd`**
```text
erDiagram
  MEMBER ||--o{ LOAN : borrows
  BOOK ||--o{ LOAN : appears_in
  MEMBER {
    int id PK
    string name
  }
  BOOK {
    int id PK
    string title
  }
  LOAN {
    int id PK
    int member_id FK
    int book_id FK
  }
```

`||` means exactly one, while `o{` means zero or many. One member can have zero or many loan records; every loan belongs to exactly one member. The same applies to a physical book copy across its loan history. `int` means whole number; `string` means text. The LOAN foreign keys connect each loan to its member and book.

Check: `lesson04/data.mmd` contains exactly the listing above.

### Step 5. Save the readable companion
In `code101/design101/lesson04`, create `diagram-sources.md` with the content below, copying only what is inside the outer four-backtick wrapper (including the inner three-backtick lines), as in [lesson 01, Step 4](01-what-architecture-is.md#step-4-save-the-readable-companion). Keep it in step with `data.mmd` and `storage.mmd` if you edit them.

<details><summary>Complete companion document</summary>

**File: `lesson04/diagram-sources.md`**
````markdown
# Diagram source listings

These listings reproduce the editable diagram sources in this folder.

## data.mmd

```mermaid
erDiagram
  MEMBER ||--o{ LOAN : borrows
  BOOK ||--o{ LOAN : appears_in
  MEMBER {
    int id PK
    string name
  }
  BOOK {
    int id PK
    string title
  }
  LOAN {
    int id PK
    int member_id FK
    int book_id FK
  }
```

## storage.mmd

```mermaid
flowchart LR
  app["Library service"]
  db["Database: loan records"]
  cache["Cache: temporary catalogue copies"]
  files["Files: cover images"]
  app -->|"Read and save truth"| db
  app -->|"Reuse recent results"| cache
  app -->|"Read cover image"| files
```
````

</details>

### Step 6. Predict, then inspect
Predict whether a new member with no loans fits the diagram. What information must survive if the cache is emptied?

## Run it
Preview `storage.mmd`, then `data.mmd`, one at a time, exactly as in [lesson 01, Run it](01-what-architecture-is.md#run-it): open the file, select all and copy; open https://mermaid.live/; click the **Code** panel, select all, paste the raw file text without backticks; read the preview on the right. Use only invented examples in a hosted tool.

**Expected output (typical):** The storage view has four boxes and three labelled arrows. The ER view has MEMBER, BOOK and LOAN, with two one-to-zero-or-many relationships. Each LOAN lists its own id and two foreign keys.

## How it works
The storage diagram answers where different kinds of data belong. The ER diagram answers how stored facts relate; it does not show requests. Reading the symbols from the loan end prevents a common mistake: the many marker belongs by LOAN, not by MEMBER.

A **record** is one stored instance, such as one member. Primary keys distinguish records even when names match. Foreign keys express references; the diagram is documentation, not a working database constraint.

**Misconception:** a cache is a faster replacement for all permanent storage. **Correction:** a cache must be safe to rebuild or lose under its stated design. A stale copy must not override authoritative loan decisions. Never place private borrowing histories in a public cache or public file folder.

## Try it
### 1. Guided practice
Replace the TODO field with a text field named return_note on LOAN. Keep the two foreign keys and both relationships. The result should attach the note to one borrowing event, not to the member forever.

1. In your file manager open `code101/design101` and create the folder `lesson04-try`.
2. Save the starter below as `lesson04-try/data.mmd` (same saving procedure as Step 1). A `TODO` is a placeholder to replace, not Mermaid syntax. With the source pack you can instead copy its `exercise/starter` folder beside `lesson04` and rename the **copy** to `lesson04-try`.
3. Replace `TODO_field` with the field line `string return_note`, save, and preview the file as in Run it.

<details><summary>Complete starter files</summary>

**File: `lesson04-try/data.mmd` (starter)**
```text
erDiagram
  MEMBER ||--o{ LOAN : borrows
  BOOK ||--o{ LOAN : appears_in
  LOAN {
    int id PK
    int member_id FK
    int book_id FK
    string TODO_field
  }
```

</details>

Save every changed file and preview it as in Run it, using the exercise file, not the original. Do not open the solution before trying.

### 2. Change practice
Describe, in one sentence, what could go wrong if the cache alone decided whether a copy is available. You do not need to build a cache.

### 3. Stretch (optional)
Draw the difference between a book title and several physical copies. State which entity a loan should refer to.

<details><summary>Solution to guided practice</summary>

**File: `lesson04-try/data.mmd` (solution)**
```text
erDiagram
  MEMBER ||--o{ LOAN : borrows
  BOOK ||--o{ LOAN : appears_in
  LOAN {
    int id PK
    int member_id FK
    int book_id FK
    string return_note
  }
```

Compare your saved file with this one: the two foreign keys, both relationships and the new field on LOAN. Your change and stretch answers may differ.

</details>

## Check yourself
1. Which store can be discarded without losing authoritative loans?
   <details><summary>Answer</summary>The cache, because it contains replaceable copies. Loan records belong in the authoritative database.</details>

2. Predict whether one member with zero loans violates MEMBER ||--o{ LOAN.
   <details><summary>Answer</summary>It does not. Zero loans is allowed; each loan still refers to exactly one member.</details>

3. Why does LOAN need member_id when MEMBER already has id?
   <details><summary>Answer</summary>LOAN.id identifies the loan. LOAN.member_id is the foreign key identifying the member for that loan.</details>

## Common mistakes
These are likely symptoms to inspect, not captured error messages.

| Symptom | Cause | Fix |
|---|---|---|
| The many end is beside MEMBER | Cardinality was reversed | Read aloud: one member has many loans; each loan has one member. |
| A return note is placed on MEMBER | A per-event fact was stored on a person | Place the field on LOAN. |
| Cached results decide whether a loan is allowed | Temporary copies became accidental truth | Read and update authoritative loan facts for that decision. |

## Best practice
Choose a small logical or physical ER scope and state which one it is. This example shows a small table-oriented subset with keys. Source: Mermaid, [Entity Relationship Diagrams](https://mermaid.js.org/syntax/entityRelationshipDiagram.html).

## Going further
Phase 1 mixed review: explain the reader for the catalogue map, trace the four sequence messages, assign the borrowing decision to a layer, then read both ER relationships aloud. Answers: volunteer; visitor to browser to server and back; application; one member and one book per loan, each with zero or many loans. Lesson 05 reuses these views on the real platform.

## Summary
- You practised how to choose between a database, cache and file store for a stated need.
- You practised how to read one-to-many relationships in an entity relationship diagram.
- You practised how to identify primary and foreign keys in a small loan model.

## Next lesson
[05. Mermaid in depth](../phase-2-diagram-toolkit/05-mermaid-in-depth.md): choose and edit five diagram types on the real platform.

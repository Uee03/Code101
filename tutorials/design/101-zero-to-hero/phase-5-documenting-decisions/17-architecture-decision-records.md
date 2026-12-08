---
track: design
level: 101
phase: 5
phase_name: documenting-decisions
lesson: 17
title: "Architecture decision records"
time: 70 min
prerequisites: [design-101-07]
versions: { format: "Markdown and conservative Mermaid syntax; renderer-dependent" }
verified: 2026-12-06 on Windows 11 (run by the maintainer)
source: source/design/101-zero-to-hero/phase-5-documenting-decisions/17-architecture-decision-records/
assets: []
---

# 17. Architecture decision records


## What you will be able to do
By the end of this lesson you will be able to:
- Write an ADR with context, options, a decision and consequences.
- Explain the platform choices of PostgreSQL, Keycloak and OpenAPI-first.
- Record a review trigger without pretending a decision has no cost.

## Recap
1. What is lost when only an ordinary screenshot is retained?
   <details><summary>Answer</summary>Shape-level editability and structured source connections.</details>

2. What boundary did our Tasks and Teams views choose?
   <details><summary>Answer</summary>Work planning, with identity shown as a neighbouring capability.</details>

## Why it matters
A restaurant might record why it chose one supplier: reliable deliveries, higher prices and a plan to review after shortages. A list saying only Supplier A would lose that reasoning. Architecture decisions need the same short memory aid.

## What you will build
An ADR template and three short example decisions for Tasks and Teams. They paraphrase choices already present in the platform design; they are teaching records, not newly approved historical governance documents. Take two sittings, pausing after the first example.

## Before you start
- Prerequisite lessons: [05](../phase-2-diagram-toolkit/05-mermaid-in-depth.md) to [07](../phase-2-diagram-toolkit/07-drawio-editable-diagrams.md) of this track. Work folder: `code101/design101/lesson17` in your home folder (Step 1 creates it).
- Tools: nothing to install. You need a plain-text editor (Notepad on Windows, TextEdit on macOS, your desktop's text editor on Linux, or VS Code if you already have it). No terminal, server, database or running platform is needed, and Markdown preview is optional.
- Time: 70 minutes including reading, saving the files and the exercise. Take two sittings and pause after Step 4.
- Optional: the finished files, the exercise starter and the solution are in the course repository https://github.com/Uee03/Code101 under `source/design/101-zero-to-hero/phase-5-documenting-decisions/17-architecture-decision-records/` (on that page choose **Code, Download ZIP**). Every file is also shown in full below.

## Steps
### Step 1. Make the lesson folder and choose an editor
1. Make the folder `lesson17` inside `code101/design101` in your home folder (lessons 01 to 16 use the same place; create `code101` and `design101` only if they are missing). Use your file manager, or one command:
   - Windows file manager: press **Win+E**, type `%USERPROFILE%` in the address bar, press Enter, then for each missing folder right-click an empty area and choose **New > Folder**.
   - macOS: **Finder > Go > Home**, then **File > New Folder** for each missing folder.
   - Linux: open **Home** in the file manager and use its **New Folder** action.
   - Or PowerShell, starting folder: anywhere: `New-Item -ItemType Directory -Path "$HOME/code101/design101/lesson17" -Force | Out-Null`. Or macOS/Linux terminal: `mkdir -p ~/code101/design101/lesson17`.

   You should now see an empty folder `lesson17`. Do not work inside the optional source pack.
2. Open your editor. Windows: **Notepad** from Start. macOS: **TextEdit**, then choose **Format > Make Plain Text**. Linux: your desktop's text editor. VS Code also works.
3. To create each file below: choose **File > New**, paste the complete listing, choose **File > Save As**, open `lesson17`, type the exact file name shown and save as UTF-8 plain text (UTF-8 is the usual text encoding; choose it if the dialog asks). On Windows set **Save as type** to **All files** so `.txt` is not added. On macOS, if asked whether to use `.txt`, keep the name you typed. In VS Code save with **Ctrl+S** (macOS: **Cmd+S**).
4. Windows only: turn on file name extensions (**File Explorer > View > Show > File name extensions**; Windows 10: **View > File name extensions**). On every system, check in the file manager that each final name is exactly the one shown, for example `adr-template.md`, not `adr-template.md.txt`.

### Step 2. Learn the terms
An **ADR**, architecture decision record, preserves one important choice and its reasons. **Context** describes the problem and constraints. **Options** are the alternatives considered. **Consequences** include benefits and costs. **Status** distinguishes a proposal from an accepted or replaced decision. An **owner** is responsible for revisiting it; a **review trigger** is an observable change that makes review useful.

A **transaction** groups changes so they succeed together or not at all. A **constraint** is an enforced data rule, such as a required reference. A **migration** is a controlled change to stored structure. These terms explain the PostgreSQL choice; they are not commands to configure it.

**OpenAPI** is a format for describing an HTTP API. A **contract** is an agreed description of interactions. **OpenAPI-first** means reviewing that shared description before implementing changes, rather than allowing every backend to define its own incompatible interface.

### Step 3. Save a reusable decision template
In `code101/design101/lesson17`, create `adr-template.md`. Keep this template unchanged. `NNN` is a placeholder for a numbered record; `YYYY-MM-DD` marks the date format. Each actual decision goes in its own new file.

**File: `lesson17/adr-template.md`**
````markdown
# ADR NNN: Decision title

Status: Proposed
Date: YYYY-MM-DD
Owner: Named team

## Context
What problem and constraints require a decision?

## Options
- Option A and its cost.
- Option B and its cost.

## Decision
Choose one option and explain why it fits the context.

## Consequences
- Benefit:
- Cost or risk:

## Revisit when
Name an observable trigger and the person who reviews it.
````

The template deliberately asks for a cost and a review trigger. A proposed record is not silently accepted just because somebody saved it.

Check: `lesson17/adr-template.md` exists and its first line is `# ADR NNN: Decision title`.

### Step 4. Document the shared data choice
In `code101/design101/lesson17`, create `001-postgres.md`. The platform already chooses PostgreSQL and shared stored functions. A **stored function** is named work carried out in the database; it can keep a shared atomic rule in one place.

**File: `lesson17/001-postgres.md`**
````markdown
# ADR 001: Keep shared work records in PostgreSQL

Status: Accepted for the teaching platform
Date: 2026-11-23
Owner: Tasks and Teams maintainers

## Context
Four alternative backends must share teams, projects and tasks.
Related changes must be saved together or not at all.

## Options
- PostgreSQL with relationships and transactions.
- Separate JSON files with application-managed consistency.

## Decision
Use PostgreSQL as the source of truth for work records.
Keep shared atomic work rules in the platform stored functions.

## Consequences
- Benefit: constraints and atomic changes are shared by all backends.
- Cost or risk: schema changes need migrations and database skills.

## Revisit when
Maintainers review if a required client cannot use the shared schema.
````

This record compares real database responsibilities against a simpler file approach. It does not claim PostgreSQL is always better. **Break here** if taking two sittings.

Check: `lesson17/001-postgres.md` exists and its first line is `# ADR 001: Keep shared work records in PostgreSQL`.

### Step 5. Document the identity boundary
In `code101/design101/lesson17`, create `002-keycloak.md`. The platform delegates interactive sign-in to Keycloak. The client follows the sign-in flow; work backends do not collect user passwords.

**File: `lesson17/002-keycloak.md`**
````markdown
# ADR 002: Delegate sign-in to Keycloak

Status: Accepted for the teaching platform
Date: 2026-11-23
Owner: Tasks and Teams maintainers

## Context
Web and mobile clients need one identity service.
Backends must not collect or store user passwords.

## Options
- Keycloak as a separate identity service.
- A custom password and sign-in implementation per backend.

## Decision
Use Keycloak with OpenID Connect and PKCE for interactive clients.
Backends validate access tokens and still check team permissions.

## Consequences
- Benefit: clients share sign-in rather than duplicating passwords.
- Cost or risk: sign-in depends on another service and its configuration.

## Revisit when
Maintainers review if identity operations exceed the support budget.
````

**Authentication** establishes identity; **authorization** decides what that identity may do. Keycloak handles sign-in, but the API must still check team permissions. Delegation adds an operational dependency rather than removing all security work.

Check: `lesson17/002-keycloak.md` exists and its first line is `# ADR 002: Delegate sign-in to Keycloak`.

### Step 6. Document the shared interface choice
In `code101/design101/lesson17`, create `003-openapi-first.md`. The platform contract lives in `capstones/platform` as `openapi.yaml`. It is the one description used across interchangeable backend implementations and their clients.

**File: `lesson17/003-openapi-first.md`**
````markdown
# ADR 003: Agree the OpenAPI contract first

Status: Accepted for the teaching platform
Date: 2026-11-23
Owner: Tasks and Teams maintainers

## Context
Different client and backend teams must agree on request shapes.
A client should not change when a conforming backend is swapped.

## Options
- Agree one OpenAPI description before implementation.
- Let each backend publish an independently generated description.

## Decision
Use the platform openapi.yaml as the shared contract first.
Review contract changes with client and backend maintainers.

## Consequences
- Benefit: teams can work against one agreed interface.
- Cost or risk: the description and implementations can drift apart.

## Revisit when
Maintainers review when a breaking client change is proposed.
````

An agreed description helps coordination, but it does not guarantee implementations conform. A review trigger gives a named owner a reason to check the decision again. This lesson does not execute contract checks or modify the platform.

Check: `lesson17/003-openapi-first.md` exists and its first line is `# ADR 003: Agree the OpenAPI contract first`.

### Step 7. Predict, then inspect
Predict what is lost if the Consequences section is deleted. Then find which ADR mentions the risk of implementation drift. <details><summary>Answer</summary>Without Consequences the reader no longer sees what the choice costs, so it looks free. The drift risk ("the description and implementations can drift apart") is in ADR 003, in its Consequences section.</details>

## Run it
No command is needed. Open each saved file from `code101/design101/lesson17` in your editor and read its sections. In VS Code you can also right-click the file's tab and choose **Open Preview**; plain text is enough.

Expected result: four readable Markdown files in `lesson17`: `adr-template.md`, `001-postgres.md`, `002-keycloak.md` and `003-openapi-first.md`. Each decision record contains Context, Options, Decision, Consequences and Revisit when, plus a status, a date and an owner. No program output is produced.

## How it works
Read an ADR as a chain: because of this situation, we considered these options, chose this one, accepted these costs and will review when this condition changes. The date records when the teaching record was written; it is not evidence of when the platform was first designed.

**Misconception:** an ADR is a permanent rule or a product advertisement. **Correction:** its purpose is a reviewable reason under stated constraints. If circumstances change, write a new record that says which old one it replaces rather than rewriting the old reasoning invisibly. A **superseded** record is one replaced by a later decision, not a decision that never existed.

Diagrams explain arrangement, while ADRs explain choice. Use both. Keep secrets and personal information out of examples; an ADR needs the reason for a credential policy, not the credential.

## Try it
### 1. Guided practice
Complete a proposed ADR about who reviews platform diagram changes. It is a proposal, not a change to actual platform policy.

1. Create the folder `lesson17-try` next to `lesson17`, inside `code101/design101` (same method as Step 1).
2. In it create `004-review-ownership.md` with the starter below and save it.
3. Replace every `TODO` and save: **Owner** (a named team); the two **Options** (one central reviewer, and any client reviewer, each with its cost); the **Decision** (who reviews a changed diagram); the **Benefit** and **Cost or risk**; and **Revisit when** (an observable trigger, not "later"). Keep Status as Proposed.
4. Check: no line of your file contains the word `TODO`.

<details><summary>Starter file</summary>

**File: `lesson17-try/004-review-ownership.md` (starter)**
````markdown
# ADR 004: Assign documentation review ownership

Status: Proposed
Date: 2026-11-23
Owner: TODO team

## Context
The platform has several clients and interchangeable backends.
Diagram changes can become inconsistent with the shared contract.

## Options
- TODO first owner option and cost.
- TODO second owner option and cost.

## Decision
TODO choose who reviews a changed diagram.

## Consequences
- Benefit: TODO
- Cost or risk: TODO

## Revisit when
TODO observable review trigger.
````

</details>

### 2. Change practice
Choose one consequence in your proposal and describe what evidence would make you revisit it. Keep the original three accepted examples unchanged. <details><summary>Possible answer</summary>Consequence: "two reviewers need time to coordinate". Evidence: three consecutive changes wait more than five working days for review.</details>

### 3. Stretch (optional)
Imagine a future identity-provider replacement. In a new file `lesson17-try/005-replace-keycloak.md` outline an ADR whose Context quotes why ADR 002 was written, and whose first line after the title is `Status: Proposed, supersedes ADR 002`. Keep `002-keycloak.md` unchanged; a superseded record keeps its original reasoning.

<details><summary>Solution to guided practice</summary>

**File: `lesson17-try/004-review-ownership.md` (solution)**
````markdown
# ADR 004: Assign documentation review ownership

Status: Proposed
Date: 2026-11-23
Owner: Tasks and Teams maintainers

## Context
The platform has several clients and interchangeable backends.
Diagram changes can become inconsistent with the shared contract.

## Options
- One platform reviewer: consistent but can delay changes.
- Any client reviewer: faster but can miss backend effects.

## Decision
Ask one platform maintainer and one affected client maintainer to review.

## Consequences
- Benefit: both ends of a contract change are represented.
- Cost or risk: two reviewers need time to coordinate.

## Revisit when
Maintainers review if three consecutive changes wait over five working days.
````

Compare your file with the solution; your wording may differ as long as every section is filled and the trade-off is honest.

</details>

## Check yourself
1. What must an ADR preserve beyond the selected product name?
   <details><summary>Answer</summary>The situation, alternatives, reason for the choice, consequences and a way to revisit it, with status and ownership.</details>

2. Which example explains how interchangeable implementations agree on request shapes?
   <details><summary>Answer</summary>ADR 003, OpenAPI-first. PostgreSQL addresses shared records, and Keycloak addresses shared identity.</details>

3. Predict the weakness of an ADR whose only consequence is Faster.
   <details><summary>Answer</summary>It omits costs, conditions and evidence. A reviewable decision must admit trade-offs and name a useful review trigger.</details>

## Common mistakes
Likely symptoms and fixes.

| Symptom | Cause | Fix |
|---|---|---|
| The document lists only a chosen tool | The reasoning was omitted | Add context, compared options and at least one cost. |
| A proposed exercise record is labelled Accepted | Status was copied without an actual decision | Keep Proposed until the responsible people accept it. |
| Three unrelated choices fill one record | Decision scope is too broad | Keep one important decision per record and link related records. |

## Best practice
Keep reasons and trade-offs near architecture views so a new reader can understand both arrangement and intent. Source: freeCodeCamp, [System Architecture Documentation Best Practices and Tools](https://www.freecodecamp.org/news/system-architecture-documentation-best-practices-and-tools/) (Tier 2). The specific decisions above come from [platform TDD section 4](../../../../capstones/platform/TDD.md#4-architecture).

## Going further
Read the [platform design](../../../../capstones/platform/TDD.md) without running its setup commands. Lesson 18 makes quality trade-offs explicit rather than hiding them behind a tool name.

## Summary
- You practised how to write an ADR with context, options, a decision and consequences.
- You practised how to explain the platform choices of PostgreSQL, Keycloak and OpenAPI-first.
- You practised how to record a review trigger without pretending a decision has no cost.

## Next lesson
[18. Quality attributes and trade-offs](18-quality-attributes-and-trade-offs.md): compare measurable quality needs without hiding hard limits.

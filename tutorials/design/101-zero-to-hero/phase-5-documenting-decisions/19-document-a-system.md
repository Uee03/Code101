---
track: design
level: 101
phase: 5
phase_name: documenting-decisions
lesson: 19
title: "Project: document a system end to end"
time: 120 min
prerequisites: [design-101-18]
versions: { format: "Markdown and conservative Mermaid syntax; renderer-dependent" }
verified: 2026-12-06 on Windows 11 (run by the maintainer)
source: source/design/101-zero-to-hero/phase-5-documenting-decisions/19-document-a-system/
assets: []
---

# 19. Project: document a system end to end


## What you will be able to do
By the end of this lesson you will be able to:
- Produce consistent context, container, sequence and ER views for a small app.
- Write two ADRs with alternatives, consequences and review triggers.
- Review another reader's understanding using a traceable checklist.

## Recap
1. Which C4 view contains applications and stores?
   <details><summary>Answer</summary>The container view; context keeps the system as one box.</details>

2. Why can a weighted winner still be rejected?
   <details><summary>Answer</summary>It may fail a hard gate, and scores are not measured evidence.</details>

3. What does an ADR add that a diagram cannot?
   <details><summary>Answer</summary>The alternatives, constraints and reasons behind a choice, including costs and review triggers.</details>

## Why it matters
A city visitor needs a map, a timetable and a reason a bridge is closed. Separate accurate pages can still be confusing if they use different place names. An architecture handover succeeds when its pictures and decisions tell one consistent story.

## What you will build
A complete documentation bundle for the Tasks and Teams project-board slice, then a bundle for a small app you choose. The worked example has context and container diagrams, a task-read sequence, an ER subset, two ADRs and a review checklist. Plan three sittings: views, decisions, then your own app and review.

## Before you start
- Prerequisite lessons: [01](../phase-1-thinking-in-systems/01-what-architecture-is.md) to [07](../phase-2-diagram-toolkit/07-drawio-editable-diagrams.md) and [17](17-architecture-decision-records.md) to [18](18-quality-attributes-and-trade-offs.md) of this track. Work folder: `code101/design101/lesson19` in your home folder (Step 1 creates it).
- Tools: nothing to install. You need a plain-text editor (Notepad on Windows, TextEdit on macOS, your desktop's text editor on Linux, or VS Code if you already have it). To see the diagrams as pictures you need either current VS Code (its built-in Markdown preview draws Mermaid; see [lesson 05](../phase-2-diagram-toolkit/05-mermaid-in-depth.md)) or a web browser for https://mermaid.live/. You document an app; you do not implement or deploy it.
- Time: 120 minutes including reading, saving the files and the exercise. Plan three sittings: views (Steps 1 to 6), decisions (Steps 7 to 10), your own app and review (Try it).
- Optional: the finished files, the exercise starter and the solution are in the course repository https://github.com/Uee03/Code101 under `source/design/101-zero-to-hero/phase-5-documenting-decisions/19-document-a-system/` (on that page choose **Code, Download ZIP**). Every file is also shown in full below.

## Steps
### Step 1. Make the lesson folder and choose an editor
1. Make the folder `lesson19` inside `code101/design101` in your home folder (lessons 01 to 18 use the same place; create `code101` and `design101` only if they are missing). Use your file manager, or one command:
   - Windows file manager: press **Win+E**, type `%USERPROFILE%` in the address bar, press Enter, then for each missing folder right-click an empty area and choose **New > Folder**.
   - macOS: **Finder > Go > Home**, then **File > New Folder** for each missing folder.
   - Linux: open **Home** in the file manager and use its **New Folder** action.
   - Or PowerShell, starting folder: anywhere: `New-Item -ItemType Directory -Path "$HOME/code101/design101/lesson19" -Force | Out-Null`. Or macOS/Linux terminal: `mkdir -p ~/code101/design101/lesson19`.

   You should now see an empty folder `lesson19`. Do not work inside the optional source pack.
2. Open your editor. Windows: **Notepad** from Start. macOS: **TextEdit**, then choose **Format > Make Plain Text**. Linux: your desktop's text editor. VS Code also works.
3. To create each file below: choose **File > New**, paste the complete listing, choose **File > Save As**, open `lesson19`, type the exact file name shown and save as UTF-8 plain text (choose UTF-8 if the dialog asks). On Windows set **Save as type** to **All files** so `.txt` is not added. On macOS, if asked whether to use `.txt`, keep the name you typed. In VS Code save with **Ctrl+S** (macOS: **Cmd+S**).
4. Windows only: turn on file name extensions (**File Explorer > View > Show > File name extensions**; Windows 10: **View > File name extensions**). On every system, check in the file manager that each final name is exactly the one shown, for example `context.mmd`, not `context.mmd.txt`.

### Step 2. Choose the scope
First complete the worked example below: the Tasks and Teams project-board slice, using the same platform evidence as lessons 05 to 07 and 17 to 18. Scope it to an already-signed-in member reading an allowed task. Exclude mobile clients, comments and full field lists. In "Try it" you then repeat the bundle for a **Community Library** (default), or for another small app of your own (a club booking board, a household inventory) if you prefer; limit it to one reader, one main scenario and a few stored entities.

A **review checklist** is a list of concrete consistency questions, not a certificate that the system is safe or implemented.

### Step 3. State the outside story
In `code101/design101/lesson19`, create `context.mmd`. Reader: a new team member. Keep one work-planning system, its person and the external identity service. This file is identical to lesson 06's context source; its full listing is included so this project stands alone.

**File: `lesson19/context.mmd`**
```text
flowchart LR
  person["Person: team member or admin"]
  platform["System: Tasks and Teams - plan shared work"]
  identity["External system: Keycloak - sign in"]
  person -->|"Plans work"| platform
  platform -->|"Uses identity services"| identity
```

The question stays who uses it and which neighbour it relies on. Do not introduce the database at this zoom level.

Check: `lesson19/context.mmd` exists and its first line is `flowchart LR`.

### Step 4. State the inside story
In `code101/design101/lesson19`, create `containers.mmd`. Use the same work-planning boundary. This file repeats lesson 06's web slice exactly; only its new location is different.

**File: `lesson19/containers.mmd`**
```text
flowchart LR
  person["Person: team member or admin"]
  identity["External system: Keycloak - identity"]
  subgraph platform["Tasks and Teams boundary"]
    web["Web client: Angular or React - display work"]
    api["Backend API: one implementation - enforce access and work rules"]
    db["Database: PostgreSQL - store work records"]
  end
  person -->|"Uses"| web
  web -->|"Sign in using OIDC with PKCE"| identity
  web -->|"JSON over HTTPS with access token"| api
  api -->|"SQL as tasks_app"| db
  api -->|"Fetch public signing keys over HTTPS"| identity
```

Every program in the request sequence must be accounted for here. HTTPS describes intended production protection, not the local teaching setup.

Check: `lesson19/containers.mmd` exists and its first line is `flowchart LR`.

### Step 5. Trace one allowed read
In `code101/design101/lesson19`, create `sequence.mmd`. This is the same already-signed-in success scenario as lesson 05, shown in full in its new project location. It is not a sign-in sequence or an exhaustive access algorithm.

**File: `lesson19/sequence.mmd`**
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

The API validates identity and checks team access before returning the task. Database reads needed by access checks are deliberately abstracted into that check; never infer that a token alone authorizes all records.

Check: `lesson19/sequence.mmd` exists and its first line is `sequenceDiagram`.

### Step 6. State the stored relationships
In `code101/design101/lesson19`, create `data.mmd`. This subset connects TEAMS to PROJECTS and PROJECTS to TASKS. It uses actual platform names and selected fields. Other platform tables and fields are intentionally omitted.

**File: `lesson19/data.mmd`**
```text
erDiagram
  TEAMS ||--o{ PROJECTS : owns
  PROJECTS ||--o{ TASKS : contains
  TEAMS {
    uuid id PK
    string name
  }
  PROJECTS {
    uuid id PK
    uuid team_id FK
    string name
  }
  TASKS {
    uuid id PK
    uuid project_id FK
    string title
    string status
  }
```

Each project belongs to one team; each task belongs to one project. This supports explaining what team access means without pretending the subset is the complete database schema. **First break:** finish the four views before recording decisions.

Check: `lesson19/data.mmd` exists and its first line is `erDiagram`.

### Step 7. Record the data decision
In `code101/design101/lesson19`, create `001-postgres.md`. Copy the established teaching ADR into this self-contained bundle. It is identical to lesson 17's source, including its scope and costs.

**File: `lesson19/001-postgres.md`**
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

The choice supports related work records and shared atomic rules. It does not mean every learner app must use PostgreSQL.

Check: `lesson19/001-postgres.md` exists and its first line is `# ADR 001: Keep shared work records in PostgreSQL`.

### Step 8. Record the identity decision
In `code101/design101/lesson19`, create `002-keycloak.md`. Copy the established identity ADR unchanged. It is the second important choice in this bundle, not a new identity implementation.

**File: `lesson19/002-keycloak.md`**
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

The API still owns authorization. Finish the review document before the second break.

Check: `lesson19/002-keycloak.md` exists and its first line is `# ADR 002: Delegate sign-in to Keycloak`.

### Step 9. Make the bundle reviewable
In `code101/design101/lesson19`, create `review.md`. A **trace** follows one named idea across views. Trace task from the context purpose through the API interaction to TASKS in the data view. Then trace the database and identity choices to their ADRs.

**File: `lesson19/review.md`**
````markdown
# Tasks and Teams: project-board documentation review

Audience: a new team member and a maintainer.
Question: how does an allowed member read a task?
Scope: web client, one backend, work database and external identity.
Omitted: mobile clients, comments, audit records and full field lists.
Evidence: capstones/platform/README.md and capstones/platform/TDD.md.
Identity is external to this work-planning boundary even if locally operated.
HTTPS labels describe intended production communication, not local setup.

## Files
- context.mmd: people and neighbouring systems.
- containers.mmd: applications, data store and responsibilities.
- sequence.mmd: one already-signed-in member reads an allowed task.
- data.mmd: the teams, projects and tasks subset of stored relationships.
- 001-postgres.md: why work records use PostgreSQL.
- 002-keycloak.md: why sign-in is delegated.

## Review checklist
- [ ] Title, audience, question, scope and omissions are explicit.
- [ ] Context has no database or internal client boxes.
- [ ] Container boundary matches the context boundary.
- [ ] Every relationship has a direction and a readable meaning.
- [ ] Sequence participants exist in the container view.
- [ ] Token validation and team access happen before the task is returned.
- [ ] Stored record names agree with the sequence and the platform.
- [ ] Each task belongs to one project; each project belongs to one team.
- [ ] Both ADRs contain options, reasons, a cost, an owner and a review trigger.
- [ ] No secrets, real personal data or colour-only meanings appear.
- [ ] A second reader can describe the request journey without guessing.
- [ ] Diagram sources remain editable and the Markdown listings match them.

## Known limits
These are documentation sources, not a running system or proof of its security.
The simplified state and entity views elsewhere are not the complete platform contract.
````

Ask a second reader to use this checklist. Tick a box only after checking its claim against the actual saved sources. A diagram that renders is not automatically a diagram that explains the system correctly. **Second break:** start your own app in a separate folder after saving the companion.

Check: `lesson19/review.md` exists and its first line is `# Tasks and Teams: project-board documentation review`.

### Step 10. Save the readable companion
In `code101/design101/lesson19`, create `diagram-sources.md` with the complete content below. The four diagram sources are raw Mermaid text. A Markdown preview only draws a diagram that sits inside a fence (a line of three backticks, the word `mermaid`, the diagram, and a closing line of three backticks), so this companion repeats each `.mmd` file inside such a fence. The outer four-backtick lines are only this lesson's display wrapper: copy what is between them, including the inner three-backtick lines. If you change a `.mmd` file later, change its fenced copy here too; nothing synchronises them.

<details><summary>Complete companion document</summary>

**File: `lesson19/diagram-sources.md`**
````markdown
# Diagram source listings

These listings reproduce the editable diagram sources in this folder.

## containers.mmd

```mermaid
flowchart LR
  person["Person: team member or admin"]
  identity["External system: Keycloak - identity"]
  subgraph platform["Tasks and Teams boundary"]
    web["Web client: Angular or React - display work"]
    api["Backend API: one implementation - enforce access and work rules"]
    db["Database: PostgreSQL - store work records"]
  end
  person -->|"Uses"| web
  web -->|"Sign in using OIDC with PKCE"| identity
  web -->|"JSON over HTTPS with access token"| api
  api -->|"SQL as tasks_app"| db
  api -->|"Fetch public signing keys over HTTPS"| identity
```

## context.mmd

```mermaid
flowchart LR
  person["Person: team member or admin"]
  platform["System: Tasks and Teams - plan shared work"]
  identity["External system: Keycloak - sign in"]
  person -->|"Plans work"| platform
  platform -->|"Uses identity services"| identity
```

## data.mmd

```mermaid
erDiagram
  TEAMS ||--o{ PROJECTS : owns
  PROJECTS ||--o{ TASKS : contains
  TEAMS {
    uuid id PK
    string name
  }
  PROJECTS {
    uuid id PK
    uuid team_id FK
    string name
  }
  TASKS {
    uuid id PK
    uuid project_id FK
    string title
    string status
  }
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
````

</details>

Check: `lesson19/diagram-sources.md` exists and its first line is `# Diagram source listings`.

### Step 11. Predict, then inspect
Predict two contradictions a reviewer could spot without running the app: what if the sequence adds a new service, or the ER view gives each task several projects? <details><summary>Answer</summary>A new service in the sequence that is missing from the container view breaks the rule "sequence participants exist in the container view". Several projects per task contradicts the checklist line "each task belongs to one project" and the `||--o{` relationship in `data.mmd`, where a task has exactly one project.</details>

## Run it
No application command is needed. Pick one way to look at the diagrams.

1. **VS Code (all four diagrams at once).** Open the folder `lesson19` with **File > Open Folder**, click `diagram-sources.md`, and press **Ctrl+Shift+V** (macOS: **Cmd+Shift+V**). You should see four pictures. If you only see text, update VS Code (**Help > Check for Updates**) or use way 2.
2. **Browser, one diagram at a time.** Open one `.mmd` file in your editor, select all and copy. In a browser open https://mermaid.live/, select all existing text in its **Code** panel and paste the raw `.mmd` text, without backticks. Repeat for `context.mmd`, `containers.mmd`, `sequence.mmd` and `data.mmd`, one file at a time; do not paste two diagram types together. Use only these invented examples; never paste confidential architecture into a hosted tool.

Expected result: `lesson19` holds eight files: `context.mmd`, `containers.mmd`, `sequence.mmd`, `data.mmd`, `001-postgres.md`, `002-keycloak.md`, `review.md` and `diagram-sources.md`. The names, boundaries and the allowed-task journey agree across the four pictures. No backend, database or identity service is executed.

## How it works
The context view gives purpose and neighbours. The container view assigns work to applications and storage. The sequence traces a single scenario using those applications. The ER view explains the task's project and team relationships. The ADRs explain data and identity choices. The checklist ties them together.

**Misconception:** a complete handover means drawing every detail. **Correction:** completeness is relative to the stated reader, question and scope. A narrow, consistent bundle with explicit omissions is more useful than an unreadable diagram pretending to answer everything. Add a separate failure scenario later rather than silently changing the meaning of the success view.

This project documents a design. It does not establish that an implementation enforces the design, that performance targets are met or that a deployment is production-ready.

## Try it
### 1. Guided practice
Build a **Community Library** bundle: members borrow physical book copies, and a signed-in member sees only their own loans. (To document another small app instead, replace every library name and relationship consistently, including the ER view.) Deliver the same four diagram roles, two ADRs and a review checklist.

1. Create the folder `lesson19-try` next to `lesson19`, inside `code101/design101` (same method as Step 1).
2. In it create the seven starter files listed below, each with the exact content shown, and save them.
3. Replace every `TODO` and the placeholders `NNN`, `YYYY-MM-DD`, `Named team` and the template questions, in these files: `context.mmd` (reader, system purpose, neighbour), `containers.mmd` (the three responsibilities), `sequence.mmd` (the user action and the authorised read), both ADR files (full decisions with options, a cost and a review trigger; give `001-storage.md` the title "ADR 001: ..." and `002-identity.md` "ADR 002: ..."), and `review.md` (audience, scope and omissions). `data.mmd` is already complete for members, books and loans.
4. Check: no file contains the word `TODO`; preview each diagram as in Run it, pasting the files from `lesson19-try`; tick the `review.md` checklist only after checking each claim against your files.

<details><summary>Starter files</summary>

**File: `lesson19-try/001-storage.md` (starter)**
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

**File: `lesson19-try/002-identity.md` (starter)**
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

**File: `lesson19-try/containers.mmd` (starter)**
```text
flowchart LR
  person["Person: library member"]
  identity["External system: identity provider"]
  subgraph library["Community Library boundary"]
    web["Web client: TODO client responsibility"]
    api["Library API: TODO server responsibility"]
    db["Database: PostgreSQL - TODO stored records"]
  end
  person -->|"Uses"| web
  web -->|"Sign in over HTTPS"| identity
  web -->|"Read own loans over HTTPS"| api
  api -->|"Read loan records using SQL"| db
  api -->|"Fetch public signing keys over HTTPS"| identity
```

**File: `lesson19-try/context.mmd` (starter)**
```text
flowchart LR
  person["Person: TODO reader"]
  app["System: TODO system purpose"]
  identity["External system: TODO neighbour"]
  person -->|"Checks own loans"| app
  app -->|"Uses sign in"| identity
```

**File: `lesson19-try/data.mmd` (starter)**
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

**File: `lesson19-try/review.md` (starter)**
````markdown
# Community Library review

Audience: TODO audience.
Question: how does a signed-in member view only their own loans?
Scope: TODO scope and omissions.
Assumption: the library maintains member-to-identity mappings.
This is a learner design, not an existing Tasks and Teams feature.

## Review checklist
- [ ] Context and container boundaries both describe Community Library.
- [ ] Sequence participants match the container view.
- [ ] Every loan refers to one member and one book.
- [ ] The API identifies the member before reading loans.
- [ ] Both ADRs show alternatives and costs.
- [ ] A second reader can explain the journey and one failure case.
- [ ] Sources contain no secrets or real borrowing histories.
````

**File: `lesson19-try/sequence.mmd` (starter)**
```text
sequenceDiagram
  actor Member
  participant Web
  participant API
  participant Database
  Member->>Web: TODO user action
  Web->>API: Read own loans with access token
  API->>API: Validate token and identify member
  API->>Database: TODO authorised read
  Database-->>API: Matching loan rows
  API-->>Web: Loan data
  Web-->>Member: Show own loans
```

</details>

Save every changed file and preview the diagrams again as in Run it. Do not open the solution before trying.

### 2. Change practice
Ask a reader to explain your main scenario using only the documents. Record one misunderstood label, revise it in every affected view, and write down which files changed. Then discuss one denied-access or dependency-failure case (for example, an identity outage) without pretending it was executed.

### 3. Stretch (optional)
Copy lesson 18's `quality.md` into `lesson19-try`, adapt its scenarios to your app with one hard gate (for example, a member never sees another member's loans) and a "Revisit when" line that names one of your two ADRs.

<details><summary>Solution to guided practice</summary>

This is one possible Community Library design, not the only correct one. It keeps loan access member-only and states its assumptions. Another app needs equally consistent views and decisions.

**File: `lesson19-try/001-storage.md` (solution)**
````markdown
# ADR 001: Store loans in PostgreSQL

Status: Proposed
Date: 2026-11-23
Owner: Community Library team

## Context
Each loan must refer to an existing member and book.

## Options
- PostgreSQL: relationships but database administration.
- JSON files: simple files but manual consistency rules.

## Decision
Use PostgreSQL for member, book and loan records.

## Consequences
- Benefit: the database can enforce references.
- Cost or risk: the team must manage schema changes and backups.

## Revisit when
The library team reviews when its support budget changes.
````

**File: `lesson19-try/002-identity.md` (solution)**
````markdown
# ADR 002: Use an external identity provider

Status: Proposed
Date: 2026-11-23
Owner: Community Library team

## Context
Members must see only their own loans; the library cannot maintain passwords.

## Options
- External identity provider: shared expertise but an extra dependency.
- Build sign-in: local control but ongoing password security work.

## Decision
Delegate sign-in and validate access tokens in the Library API.
The API derives member identity from the validated token, not a requested member id.

## Consequences
- Benefit: the library does not collect passwords.
- Cost or risk: identity outages can prevent new sign-ins.

## Revisit when
The library team reviews when provider terms or availability needs change.
````

**File: `lesson19-try/containers.mmd` (solution)**
```text
flowchart LR
  person["Person: library member"]
  identity["External system: identity provider"]
  subgraph library["Community Library boundary"]
    web["Web client: display loans"]
    api["Library API: enforce member access"]
    db["Database: PostgreSQL - store loans"]
  end
  person -->|"Uses"| web
  web -->|"Sign in over HTTPS"| identity
  web -->|"Read own loans over HTTPS"| api
  api -->|"Read loan records using SQL"| db
  api -->|"Fetch public signing keys over HTTPS"| identity
```

**File: `lesson19-try/context.mmd` (solution)**
```text
flowchart LR
  person["Person: library member"]
  app["System: Community Library - track loans"]
  identity["External system: identity provider"]
  person -->|"Checks own loans"| app
  app -->|"Uses sign in"| identity
```

**File: `lesson19-try/data.mmd` (solution)**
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

**File: `lesson19-try/review.md` (solution)**
````markdown
# Community Library review

Audience: library staff and a new maintainer.
Question: how does a signed-in member view only their own loans?
Scope: read-only loan view; no reservations, payments or notifications.
Assumption: the library maintains member-to-identity mappings.
This is a learner design, not an existing Tasks and Teams feature.

## Review checklist
- [ ] Context and container boundaries both describe Community Library.
- [ ] Sequence participants match the container view.
- [ ] Every loan refers to one member and one book.
- [ ] The API identifies the member before reading loans.
- [ ] Both ADRs show alternatives and costs.
- [ ] A second reader can explain the journey and one failure case.
- [ ] Sources contain no secrets or real borrowing histories.
````

**File: `lesson19-try/sequence.mmd` (solution)**
```text
sequenceDiagram
  actor Member
  participant Web
  participant API
  participant Database
  Member->>Web: Open my loans
  Web->>API: Read own loans with access token
  API->>API: Validate token and identify member
  API->>Database: Read loans for this member only
  Database-->>API: Matching loan rows
  API-->>Web: Loan data
  Web-->>Member: Show own loans
```

Compare your files with the solution; wording may differ as long as the names, boundaries and relationships agree across the views.

</details>

## Check yourself
1. Predict the review finding if a sequence participant appears nowhere in the container view.
   <details><summary>Answer</summary>Either a component is missing from the stated scope or the sequence has introduced an unexplained service. Reconcile the views or state and justify the different scope.</details>

2. What makes the two ADRs more than a technology list?
   <details><summary>Answer</summary>They explain the context, alternatives, reasons, consequences, ownership and when the choices should be reviewed.</details>

3. Does checking every review box prove that a deployed system is secure?
   <details><summary>Answer</summary>No. It checks documentation consistency and reader understanding, not implementation behaviour or operational evidence.</details>

## Common mistakes
Likely symptoms and fixes.

| Symptom | Cause | Fix |
|---|---|---|
| The app has different names in different views | An exercise rename was only partly applied | Trace the same person, app and record names across all seven documents. |
| A checklist is ticked from memory | The saved sources were not inspected | Reopen each file and point to the exact supporting label or section. |
| The project grows into implementation and hosting | Scope expanded beyond a documentation handover | Keep one scenario and explicit omissions; implementation is a separate project. |

## Best practice
Keep each view at a consistent zoom level and connect it to the reader's question. Sources: C4 [System context](https://c4model.com/diagrams/system-context) and [Container diagram](https://c4model.com/diagrams/container); freeCodeCamp [architecture documentation](https://www.freecodecamp.org/news/system-architecture-documentation-best-practices-and-tools/) (Tier 2).

## Going further
Mixed review of the whole phase, using your own bundle (answers depend on your app; a reviewer should find explicit text supporting each one):
1. Find the cost written in one of your ADRs and the event that would make you revisit it.
2. Recalculate a lesson 18 score with a different weight and say whether the ranking changes.
3. Point to where your design distinguishes sign-in (authentication) from permission (authorization).
4. Trace one stored record name across the four views.

The [platform README](../../../../capstones/platform/README.md) shows where this documentation skill is used in the implementation capstones; you do not need to run anything from it for this track.

## Summary
- You practised how to produce consistent context, container, sequence and ER views for a small app.
- You practised how to write two ADRs with alternatives, consequences and review triggers.
- You practised how to review another reader's understanding using a traceable checklist.

## Next lesson
None; this completes Design 101. Keep your editable sources and review them when the design changes. The platform capstones are an optional next application of these documentation skills.

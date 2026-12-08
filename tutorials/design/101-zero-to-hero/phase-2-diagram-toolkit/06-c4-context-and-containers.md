---
track: design
level: 101
phase: 2
phase_name: diagram-toolkit
lesson: 06
title: "The C4 model: context and containers"
time: 50 min
prerequisites: [design-101-05]
versions: { format: "Markdown and conservative Mermaid syntax; renderer-dependent" }
verified: 2026-12-06 on Windows 11 (run by the maintainer)
source: source/design/101-zero-to-hero/phase-2-diagram-toolkit/06-c4-context-and-containers/
assets: []
---

# 06. The C4 model: context and containers


## What you will be able to do
By the end of this lesson you will be able to:
- Draw a context view for a named audience and system boundary.
- Draw a container view of applications and a data store.
- Explain C4 containers without confusing them with Docker or logical layers.

## Recap
1. Which diagram shows a successful task read in order?
   <details><summary>Answer</summary>The sequence diagram in lesson 05.</details>

2. Why is a conceptual Task class not automatically a database table?
   <details><summary>Answer</summary>Conceptual types and stored records answer different questions, even when their names are similar.</details>

## Why it matters
A city map shows a hospital and its neighbours. A hospital floor plan then shows departments inside the same boundary. Both are useful, but mixing ward beds into the city map would confuse its reader. The C4 model uses a similar change of zoom.

## What you will build
A system context view and a container view for the web project-board slice of Tasks and Teams. We use ordinary Mermaid flowcharts with C4 meaning, not Mermaid's experimental C4 syntax.

## Before you start
- Prerequisite: lesson 05. Use the same text editor and browser, or the VS Code preview set up in lesson 05. No Docker, backend or database is started.
- Time: 50 minutes including reading, saving the files and the exercise.
- Source pack (optional): every file is shown in full. The finished files, the exercise starter and the solution are in https://github.com/Uee03/Code101 under `source/design/101-zero-to-hero/phase-2-diagram-toolkit/06-c4-context-and-containers/`. Download and extract as in [lesson 01](../phase-1-thinking-in-systems/01-what-architecture-is.md#before-you-start); open the extracted folder, not the ZIP.
- Nothing is run: no command, server or database.

## Steps
### Step 1. Prepare a separate work folder
Same procedure as [lesson 01, Step 1](../phase-1-thinking-in-systems/01-what-architecture-is.md#step-1-prepare-a-separate-work-folder); only the folder name changes.
1. Open your home folder, then `code101/design101` (created in lesson 01).
2. Create a folder named `lesson06` there. Windows: **right-click an empty area > New > Folder**. macOS: **File > New Folder**. Linux: the file manager's **New Folder** action.
3. Open your plain-text editor. Save each file below with **File > Save As** into `code101/design101/lesson06`, typing the exact filename. Windows Notepad: set **Save as type** to **All files** and **Encoding** to **UTF-8**. macOS: decline appending `.txt`. VS Code: **Ctrl+S** (macOS **Command+S**).

Expected result: `code101/design101/lesson06` exists and will hold `context.mmd`, `containers.mmd` and `diagram-sources.md`.

### Step 2. Learn the C4 words
**C4** names four zoom levels: Context, Containers, Components and Code. This lesson uses only the first two. A **context diagram** shows one system, its people and neighbouring systems. Its audience includes non-technical colleagues. A **container diagram** zooms into that system's main applications and data stores; its readers include implementers and support staff. A **system boundary** says which responsibilities are inside the system being described.

Our boundary is **work planning**: clients, work API and work records. **Keycloak** is the platform's identity service: it signs people in and issues tokens. We treat that identity responsibility as external to work planning, even if the same team operates it locally. The platform TDD groups it inside the operational stack in another view. Different scopes are valid when explicitly named; do not silently change a boundary between views.

### Read the technology labels without starting anything
**PostgreSQL**, also called Postgres, is the platform's relational database. **SQL**, Structured Query Language, is a language for reading and changing relational data. `tasks_app` names the limited database role used by backends. **JSON**, JavaScript Object Notation, is a text format for exchanged data. **OIDC**, OpenID Connect, is a sign-in standard. **PKCE**, Proof Key for Code Exchange, binds the interactive sign-in exchange to the client that began it. These names document responsibilities; you do not need to implement them here.

The API fetches **public signing keys** to validate token signatures. Public keys are not passwords or private signing keys. The diagram does not show the sign-in exchange in full, and access still requires the API's team-permission checks.

HTTPS labels show intended production protection. The platform's local teaching setup uses HTTP on local ports; this diagram is not a command to reconfigure it. An implementation choice means one backend alternative, not all four on a single request. The platform supports Angular or React web clients and Python, ASP.NET, Go or Rust backends; our boxes deliberately avoid selecting a programming stack.

### Step 3. Draw the outside view
In `code101/design101/lesson06`, create `context.mmd`. Reader: a new team member. Question: who uses Tasks and Teams and which neighbouring capability does it rely on? Do not add a web-client box or database here.

**File: `lesson06/context.mmd`**
```text
flowchart LR
  person["Person: team member or admin"]
  platform["System: Tasks and Teams - plan shared work"]
  identity["External system: Keycloak - sign in"]
  person -->|"Plans work"| platform
  platform -->|"Uses identity services"| identity
```

Person, system and external-system labels make the roles clear without colour. The arrow to Keycloak means uses identity services, not that passwords pass through the work API.

Check: `lesson06/context.mmd` contains exactly the listing above.

### Step 4. Zoom into the same work-planning boundary
In `code101/design101/lesson06`, create `containers.mmd`. Reader: an implementer. Question: which applications store or move work data? Scope: one web client and one backend, not every supported alternative at once. Mobile clients are intentionally omitted from this web slice.

**File: `lesson06/containers.mmd`**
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

`subgraph` begins a labelled boundary and `end` closes it; lowercase end is a keyword, never a node identifier here. The three inside boxes are the web client, backend API and PostgreSQL database. The person and Keycloak remain outside. Every relationship has a direction and purpose.

Check: `lesson06/containers.mmd` contains exactly the listing above.

### Step 5. Save the readable companion
In `code101/design101/lesson06`, create `diagram-sources.md` with the content below, copying only what is inside the outer four-backtick wrapper (including the inner three-backtick lines), as in [lesson 01, Step 4](../phase-1-thinking-in-systems/01-what-architecture-is.md#step-4-save-the-readable-companion). Keep it in step with `context.mmd` and `containers.mmd` if you edit them.

<details><summary>Complete companion document</summary>

**File: `lesson06/diagram-sources.md`**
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
````

</details>

### Step 6. Predict, then inspect
Predict which view should contain PostgreSQL. If it appears outside the work-planning boundary in only one picture, what question must you ask?

## Run it
Preview `context.mmd`, then `containers.mmd`, one at a time, as in [lesson 01, Run it](../phase-1-thinking-in-systems/01-what-architecture-is.md#run-it): open the file, select all and copy; open https://mermaid.live/; click the **Code** panel, select all, paste the raw file text without backticks; read the preview on the right. Local alternative: the VS Code preview of `diagram-sources.md` from lesson 05, Option A. Use only invented examples in a hosted tool.

**Expected output (typical):** The context view has a person, the whole Tasks and Teams system and external Keycloak. The container view replaces the single work-system box with a boundary containing web client, API and database, with the same external identity capability.

## How it works
The context view hides implementation detail to explain purpose and surroundings. The container view distributes responsibilities across applications and storage. Relationship labels distinguish sign-in, API calls, database work and key retrieval.

A **C4 container** is an application or data store at this zoom level. A **Docker container** is a runtime packaging mechanism; the two meanings are not equivalent. A browser application can be a C4 container even though it runs in the user's browser. A logical layer from lesson 03 can live inside one of these applications.

**Misconception:** every C4 view must display every platform part. **Correction:** state the slice and omissions. Keep that slice consistent across your views. A separate mobile view could add clients without claiming they all use every backend.

## Try it
### 1. Guided practice
Fill the starter's three TODO node labels to identify the person, the work-planning system and the external identity capability. Keep it a context view with no internal database box.

1. In your file manager open `code101/design101` and create the folder `lesson06-try`.
2. Save the starter below as `lesson06-try/context.mmd` (same saving procedure as Step 1). A `TODO` is a placeholder to replace, not Mermaid syntax. With the source pack you can instead copy its `exercise/starter` folder beside `lesson06` and rename the **copy** to `lesson06-try`.
3. Replace the three TODO labels, save, and preview the file as in Run it.

<details><summary>Complete starter files</summary>

**File: `lesson06-try/context.mmd` (starter)**
```text
flowchart LR
  person["TODO person"]
  platform["TODO system"]
  identity["TODO external system"]
  person -->|"Plans work"| platform
  platform -->|"Uses identity services"| identity
```

</details>

Save every changed file and preview it as in Run it, using the exercise file, not the original. Do not open the solution before trying.

### 2. Change practice
In your file manager, open `code101/design101/lesson06`, select `containers.mmd` and copy it (**Ctrl+C**, macOS **Command+C**). Open `code101/design101/lesson06-try` and paste it (**Ctrl+V**, macOS **Command+V**) beside `context.mmd`. Open the copied file in your editor. In the quoted web-client label (`Web client: Angular or React - display work`) keep just `Angular` or just `React`; keep the identifier (`web`), the responsibility text, the boundary and all relationships unchanged. Save and preview this copied file as in Run it. A framework name is not a person.

### 3. Stretch (optional)
Describe a second valid boundary in which your operations team includes identity. List the changes both views would need so they remain consistent.

<details><summary>Solution to guided practice</summary>

**File: `lesson06-try/context.mmd` (solution)**
```text
flowchart LR
  person["Person: team member or admin"]
  platform["System: Tasks and Teams - plan shared work"]
  identity["External system: Keycloak - sign in"]
  person -->|"Plans work"| platform
  platform -->|"Uses identity services"| identity
```

Compare your saved file with this one: a person, the work-planning system and the external identity capability, with the same two labelled arrows. Your change and stretch answers may differ.

</details>

## Check yourself
1. Should a non-technical context view include a database schema?
   <details><summary>Answer</summary>No. It should show the system, people and directly connected neighbouring systems.</details>

2. Predict where PostgreSQL belongs in this lesson's two views.
   <details><summary>Answer</summary>It is hidden inside the whole system in context and shown inside the work-planning boundary in the container view.</details>

3. Is a C4 web-client container necessarily a Docker container?
   <details><summary>Answer</summary>No. C4 uses container to mean an application or data store; runtime packaging is a different question.</details>

## Common mistakes
These are likely symptoms to inspect, not captured error messages.

| Symptom | Cause | Fix |
|---|---|---|
| The context view contains every table | Zoom levels were mixed | Keep one whole-system box; move internal stores to the container view. |
| Keycloak silently moves inside the boundary | Ownership and deployment were confused | Keep the stated work-planning boundary, or explicitly redraw both views for a new scope. |
| One call appears to pass through all backend alternatives | Options were mistaken for simultaneous services | Show one implementation box and state the alternatives in prose. |

## Best practice
Keep context technology-light, then add application and store responsibilities at container level. Sources: C4 [System context](https://c4model.com/diagrams/system-context) and [Container diagram](https://c4model.com/diagrams/container).

## Going further
Compare the stated scope with [platform TDD section 4](../../../../capstones/platform/TDD.md#4-architecture). Lesson 07 makes a small editable canvas view, not a replacement for the scope statement.

## Summary
- You practised how to draw a context view for a named audience and system boundary.
- You practised how to draw a container view of applications and a data store.
- You practised how to explain C4 containers without confusing them with Docker or logical layers.

## Next lesson
[07. draw.io: editable diagrams](07-drawio-editable-diagrams.md): preserve a small editable canvas diagram.

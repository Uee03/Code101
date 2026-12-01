# Mermaid and UML cheat sheet

> **Written for:** Mermaid as rendered by GitHub and VS Code's built-in Markdown preview. No Mermaid version is pinned: the lessons use long-established syntax only, because different tools bundle different versions. Official docs: [Mermaid syntax](https://mermaid.js.org/intro/), [flowchart](https://mermaid.js.org/syntax/flowchart.html), [sequence](https://mermaid.js.org/syntax/sequenceDiagram.html), [class](https://mermaid.js.org/syntax/classDiagram.html), [ER](https://mermaid.js.org/syntax/entityRelationshipDiagram.html), [state](https://mermaid.js.org/syntax/stateDiagram.html), [C4](https://mermaid.js.org/syntax/c4.html), [C4 model](https://c4model.com/), [UML](https://www.omg.org/spec/UML/). Try diagrams live at [mermaid.live](https://mermaid.live/).

## Which diagram answers which question

| Question | Diagram | First line |
|----------|---------|------------|
| Who connects to what? | Flowchart (also C4 context/container) | `flowchart LR` |
| What happens in order between programs? | Sequence | `sequenceDiagram` |
| Which concepts or types relate? | Class | `classDiagram` |
| Which stored records refer to which? | ER | `erDiagram` |
| How does one thing change over time? | State | `stateDiagram-v2` |

In a Markdown file, put the source in a fenced block that starts with three backticks and `mermaid`. In a `.mmd` file, write the source only (no fences). Use spaces, not tabs; one statement per line; short ids, quoted labels.

## Flowchart

```text
flowchart LR
  member["Team member"]
  web["Web client"]
  api["Backend API"]
  db[("PostgreSQL")]
  member -->|"Views tasks"| web
  web -->|"Requests allowed tasks"| api
  api -.->|"SQL"| db
  subgraph platform["Tasks and Teams boundary"]
    web
    api
  end
```

`LR` left to right, `TD` top down. `A --> B` arrow, `A -.-> B` dotted, `A ==> B` thick, `-->|"label"|`. Shapes: `[box]`, `(round)`, `([stadium])`, `[(database)]`, `{decision}`.

## Sequence

```text
sequenceDiagram
  autonumber
  actor Member
  participant Web
  participant API
  Member->>Web: Open a task
  Web->>API: Read task with access token
  API->>API: Validate token and check team access
  alt allowed
    API-->>Web: Task data
  else not a member
    API-->>Web: 404
  end
  Note over Web,API: HTTPS
```

`->>` request (solid), `-->>` reply (dashed), `->` open arrow. Blocks: `alt/else/end`, `opt/end`, `loop/end`, `par/and/end`. A self-message (`API->>API`) is an internal step.

## Class, ER, state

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
  %% inheritance
  Shape <|-- Circle
  %% composition
  Car *-- Engine
  %% aggregation
  Team o-- Member
  %% dependency
  Service ..> Repository
```

```text
erDiagram
  PROJECTS ||--o{ TASKS : contains
  TASKS {
    uuid id PK
    uuid project_id FK
    string title
  }
```

Crow's foot: `||` exactly one, `o|` zero or one, `}o` zero or many, `}|` one or many. Read `MEMBER ||--o{ LOAN` as "one member has many loans; each loan has one member".

```text
stateDiagram-v2
  [*] --> todo
  todo --> in_progress : start
  in_progress --> blocked : report obstacle
  blocked --> in_progress : remove obstacle
  in_progress --> done : complete
```

## C4 (context, container, component)

| Level | Shows | Audience |
|-------|-------|----------|
| 1 Context | The system as one box, people and external systems | Everyone |
| 2 Container | Deployable parts: web client, API, database | Developers, operators |
| 3 Component | Parts inside one container | Developers of it |
| 4 Code | Classes (usually skipped) | |

The lessons draw C4 with an ordinary flowchart and a `subgraph` for the system boundary, labelling nodes like `"Person: team member"` or `"External system: Keycloak"`. Mermaid's own C4 syntax is marked experimental in its docs; the platform TDD uses it:

```text
C4Context
  Person(user, "Team member", "Plans work")
  System(platform, "Tasks and Teams", "Shared task platform")
  System_Ext(kc, "Keycloak", "Identity")
  Rel(user, platform, "Uses", "HTTPS")
  Rel(platform, kc, "Validates tokens", "OIDC")
```

`C4Container` adds `System_Boundary(id, "Name") { Container(id, "Name", "Technology", "Description") ContainerDb(...) }`.

## Common mistakes

> - **File saved as `.mmd.txt`**: show file extensions and save with the exact name.
> - **Backticks inside a `.mmd` file**: fences belong only in the Markdown companion.
> - **A person "sends HTTP" directly**: keep the visitor's action separate from the browser's request.
> - **The context view lists every table**: one whole-system box; move stores to the container view.
> - **Same thing, different names in different views**: use one name for each person, app and record everywhere.

**Learn it:** [Mermaid in depth](../../tutorials/architecture/101-zero-to-hero/phase-2-diagram-toolkit/05-mermaid-in-depth.md), [C4 context and containers](../../tutorials/architecture/101-zero-to-hero/phase-2-diagram-toolkit/06-c4-context-and-containers.md), [draw.io editable diagrams](../../tutorials/architecture/101-zero-to-hero/phase-2-diagram-toolkit/07-drawio-editable-diagrams.md), [Sequence diagrams of real flows](../../tutorials/architecture/201-hero-to-super-hero/phase-1-diagram-depth/01-sequence-diagrams-real-flows.md), [ER and data-flow diagrams](../../tutorials/architecture/201-hero-to-super-hero/phase-1-diagram-depth/02-er-and-data-flow-diagrams.md), [Class diagrams and review (patterns)](../../tutorials/patterns/101-zero-to-hero/phase-2-everyday-principles/09-class-diagrams-and-review.md). Terms: [Architecture glossary](../../tutorials/architecture/GLOSSARY.md).

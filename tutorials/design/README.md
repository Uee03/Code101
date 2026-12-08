# Software Design: patterns and architecture. Zero to Hero, Hero to Super Hero, Super Hero to Legendary

How to design software, from the code in one class to the diagrams of a whole system, in three levels. The code half uses **Python and C#** side by side with identical output (follow one language): SOLID, everyday principles, the 22 classic design patterns, application patterns, smells and refactoring. The architecture half needs no programming: client and server, layers, data, Mermaid, C4 and draw.io diagrams, decision records, design choices, scaling, resilience and security architecture. Pick the level that fits you; the order inside a level is a suggestion, not a gate. Every lesson shows all files, so you can type everything yourself; the source is optional.

<!-- requirements-link -->
**What to install:** every tool, SDK, package and Docker image this track needs is listed in [REQUIREMENTS.md](REQUIREMENTS.md).

<!-- verify-status:start -->
> **Verification (generated from the verify record):** 101: 19 of 19 labs pass; 201: 22 of 22 labs pass; 301: 19 of 19 labs pass. Last run 2026-12-06, Windows 11. A lab counts as verified when its code ran in a clean folder and printed what the lesson shows. Live state: [VERIFY-STATUS](../../docs/VERIFY-STATUS.md).
<!-- verify-status:end -->

## What you learn
- **101:** what architecture is, the request journey, layers, data and storage, Mermaid, the C4 model, editable draw.io diagrams (lessons 01 to 07); why design matters, the five SOLID principles, DRY, KISS, YAGNI, composition over inheritance, class diagrams (08 to 16); architecture decision records, quality attributes and a documented system (17 to 19).
- **201:** Factory, Abstract Factory, Builder, Prototype, Singleton versus dependency injection, Adapter, Facade, Decorator, Proxy, Composite, Flyweight, Bridge, Strategy, State, Observer, Mediator, Command, Memento, Iterator, Template Method, Visitor, Chain of Responsibility, and when to choose or combine them (01 to 12); sequence, ER and deployment diagrams, REST versus events versus gRPC, caching, queues, authentication and authorisation, arc42, quality scenarios and an architecture package (13 to 22).
- **301:** DI containers, Repository and Unit of Work, Specification, CQRS, domain events, outbox and saga, a code smells catalog, refactoring moves, anti-patterns, choosing patterns and an architecture-level design review (01 to 10); scaling, CAP and PACELC, events and sagas at design level, resilience, observability and SLOs, security architecture, monolith versus microservices, cost and capacity, and a capstone review (11 to 19).

## Prerequisites (recommendations, not gates)
| Level | It helps if you can already |
|---|---|
| 101 | Nothing for lessons 01 to 07 and 17 to 19 (any field, no coding). Lessons 08 to 16 read short programs with functions and classes in Python or C# ([Python 101](../python/README.md) or [C# 101](../csharp/README.md)) |
| 201 | Know the five SOLID principles and write classes with interfaces; read and write Mermaid diagrams and a short decision record (everything in 101); 1 to 2 years around software for the architecture lessons |
| 301 | Know the classic patterns, sequence/ER/deployment diagrams, arc42 and the main design choices (everything in 201), and have worked on a layered or API-style application; reading the platform capstone helps for lesson 19 |

## Levels and lessons
Times for code lessons are "one language / both languages" in minutes; diagram lessons are plain minutes. Phases are the folders in `tutorials/design/<level>/` and `source/design/<level>/`.

### 101 Zero to Hero (19 lessons, about 15.5 h for one language)
| Phase | Lesson | Time |
|---|---|---|
| 1 Thinking in systems | [01. What architecture is and why diagrams](101-zero-to-hero/phase-1-thinking-in-systems/01-what-architecture-is.md) | 40 min |
| 1 | [02. Client, server and the request journey](101-zero-to-hero/phase-1-thinking-in-systems/02-client-server-request-journey.md) | 35 min |
| 1 | [03. Layers and responsibilities](101-zero-to-hero/phase-1-thinking-in-systems/03-layers-and-responsibilities.md) | 35 min |
| 1 | [04. Data and storage](101-zero-to-hero/phase-1-thinking-in-systems/04-data-and-storage.md) | 45 min |
| 2 Diagram toolkit | [05. Mermaid in depth](101-zero-to-hero/phase-2-diagram-toolkit/05-mermaid-in-depth.md) | 70 min |
| 2 | [06. The C4 model: context and containers](101-zero-to-hero/phase-2-diagram-toolkit/06-c4-context-and-containers.md) | 50 min |
| 2 | [07. draw.io: editable diagrams](101-zero-to-hero/phase-2-diagram-toolkit/07-drawio-editable-diagrams.md) | 60 min |
| 3 SOLID | [08. Why design matters](101-zero-to-hero/phase-3-solid/08-why-design-matters.md) | 35 / 55 |
| 3 | [09. Single Responsibility](101-zero-to-hero/phase-3-solid/09-single-responsibility.md) | 35 / 55 |
| 3 | [10. Open/Closed](101-zero-to-hero/phase-3-solid/10-open-closed.md) | 40 / 60 |
| 3 | [11. Liskov Substitution](101-zero-to-hero/phase-3-solid/11-liskov-substitution.md) | 40 / 60 |
| 3 | [12. Interface Segregation](101-zero-to-hero/phase-3-solid/12-interface-segregation.md) | 40 / 60 |
| 3 | [13. Dependency Inversion and injection by hand](101-zero-to-hero/phase-3-solid/13-dependency-inversion.md) | 45 / 70 |
| 4 Everyday principles | [14. DRY, KISS and YAGNI](101-zero-to-hero/phase-4-everyday-principles/14-dry-kiss-yagni.md) | 40 / 60 |
| 4 | [15. Composition over inheritance](101-zero-to-hero/phase-4-everyday-principles/15-composition-over-inheritance.md) | 40 / 60 |
| 4 | [16. Reading and drawing class diagrams, and a mixed review](101-zero-to-hero/phase-4-everyday-principles/16-class-diagrams-and-review.md) | 60 / 80 (two sittings) |
| 5 Documenting decisions | [17. Architecture decision records](101-zero-to-hero/phase-5-documenting-decisions/17-architecture-decision-records.md) | 70 min |
| 5 | [18. Quality attributes and trade-offs](101-zero-to-hero/phase-5-documenting-decisions/18-quality-attributes-and-trade-offs.md) | 45 min |
| 5 | [19. Project: document a system end to end](101-zero-to-hero/phase-5-documenting-decisions/19-document-a-system.md) | 120 min |

### 201 Hero to Super Hero (22 lessons, about 24 h for one language)
| Phase | Lesson | Time |
|---|---|---|
| 1 Creational | [01. Factory Method and Abstract Factory](201-hero-to-super-hero/phase-1-creational/01-factory-method-and-abstract-factory.md) | 60 / 90 |
| 1 | [02. Builder and Prototype](201-hero-to-super-hero/phase-1-creational/02-builder-and-prototype.md) | 55 / 85 |
| 1 | [03. Singleton and why dependency injection is usually better](201-hero-to-super-hero/phase-1-creational/03-singleton-and-dependency-injection.md) | 50 / 75 |
| 2 Structural | [04. Adapter and Facade](201-hero-to-super-hero/phase-2-structural/04-adapter-and-facade.md) | 55 / 80 |
| 2 | [05. Decorator and Proxy](201-hero-to-super-hero/phase-2-structural/05-decorator-and-proxy.md) | 55 / 80 |
| 2 | [06. Composite and Flyweight](201-hero-to-super-hero/phase-2-structural/06-composite-and-flyweight.md) | 55 / 80 |
| 2 | [07. Bridge](201-hero-to-super-hero/phase-2-structural/07-bridge.md) | 45 / 65 |
| 3 Behavioral | [08. Strategy and State](201-hero-to-super-hero/phase-3-behavioral/08-strategy-and-state.md) | 55 / 80 |
| 3 | [09. Observer and Mediator](201-hero-to-super-hero/phase-3-behavioral/09-observer-and-mediator.md) | 55 / 80 |
| 3 | [10. Command and Memento](201-hero-to-super-hero/phase-3-behavioral/10-command-and-memento.md) | 55 / 80 |
| 3 | [11. Iterator, Template Method, Visitor and Chain of Responsibility](201-hero-to-super-hero/phase-3-behavioral/11-iterator-template-method-visitor-chain.md) | 80 / 120 (two sittings) |
| 4 Choosing patterns | [12. Choosing, combining and refactoring toward patterns](201-hero-to-super-hero/phase-4-choosing-patterns/12-choosing-combining-refactoring.md) | 80 / 120 (two sittings) |
| 5 Diagram depth | [13. Sequence diagrams for real flows](201-hero-to-super-hero/phase-5-diagram-depth/13-sequence-diagrams-real-flows.md) | 60 min |
| 5 | [14. ER and data-flow diagrams](201-hero-to-super-hero/phase-5-diagram-depth/14-er-and-data-flow-diagrams.md) | 60 min |
| 5 | [15. Deployment and network diagrams in draw.io](201-hero-to-super-hero/phase-5-diagram-depth/15-deployment-and-network-diagrams.md) | 70 min |
| 6 Design choices | [16. REST, events or gRPC: when each](201-hero-to-super-hero/phase-6-design-choices/16-rest-events-grpc.md) | 60 min |
| 6 | [17. Caching and CDNs](201-hero-to-super-hero/phase-6-design-choices/17-caching-and-cdns.md) | 60 min |
| 6 | [18. Queues, streams and async work](201-hero-to-super-hero/phase-6-design-choices/18-queues-streams-async-work.md) | 65 min |
| 6 | [19. Authentication and authorisation architecture](201-hero-to-super-hero/phase-6-design-choices/19-authn-authz-architecture.md) | 70 min |
| 7 Documenting and reviewing | [20. arc42 and architecture documentation as code](201-hero-to-super-hero/phase-7-documenting-and-reviewing/20-arc42-docs-as-code.md) | 70 min |
| 7 | [21. Quality scenarios and risk analysis (ATAM-lite)](201-hero-to-super-hero/phase-7-documenting-and-reviewing/21-quality-scenarios-and-risks.md) | 75 min |
| 7 | [22. Project: an architecture package for a system](201-hero-to-super-hero/phase-7-documenting-and-reviewing/22-project-architecture-package.md) | 150 min (two sittings) |

### 301 Super Hero to Legendary (19 lessons, about 24.5 h for one language)
| Phase | Lesson | Time |
|---|---|---|
| 1 Application patterns | [01. Dependency injection containers and composition roots](301-super-hero-to-legendary/phase-1-application-patterns/01-di-containers-and-composition-roots.md) | 60 / 90 |
| 1 | [02. Repository and Unit of Work](301-super-hero-to-legendary/phase-1-application-patterns/02-repository-and-unit-of-work.md) | 60 / 90 |
| 1 | [03. Specification and Query Object](301-super-hero-to-legendary/phase-1-application-patterns/03-specification-and-query-object.md) | 60 / 90 |
| 1 | [04. CQRS and the mediator in practice](301-super-hero-to-legendary/phase-1-application-patterns/04-cqrs-and-the-mediator.md) | 60 / 90 |
| 1 | [05. Domain events, outbox and saga](301-super-hero-to-legendary/phase-1-application-patterns/05-domain-events-outbox-and-saga.md) | 75 / 110 |
| 2 Smells and refactoring | [06. Code smells catalog](301-super-hero-to-legendary/phase-2-smells-and-refactoring/06-code-smells-catalog.md) | 70 / 100 |
| 2 | [07. Refactoring moves with tests as a safety net](301-super-hero-to-legendary/phase-2-smells-and-refactoring/07-refactoring-moves-with-tests.md) | 75 / 110 |
| 2 | [08. Anti-patterns with before and after](301-super-hero-to-legendary/phase-2-smells-and-refactoring/08-anti-patterns-before-and-after.md) | 60 / 90 |
| 3 Judgement | [09. Choosing patterns: a decision framework and one realistic service](301-super-hero-to-legendary/phase-3-judgement/09-choosing-patterns-in-one-service.md) | 75 / 110 |
| 3 | [10. Architecture-level patterns and a design review](301-super-hero-to-legendary/phase-3-judgement/10-architecture-level-patterns-and-design-review.md) | 90 / 120 |
| 4 Scale | [11. Scaling from one server to millions](301-super-hero-to-legendary/phase-4-scale/11-scaling-to-millions.md) | 80 min |
| 4 | [12. Consistency, availability and the CAP and PACELC trade-offs](301-super-hero-to-legendary/phase-4-scale/12-consistency-cap-pacelc.md) | 75 min |
| 4 | [13. Event-driven architecture, outbox and saga at design level](301-super-hero-to-legendary/phase-4-scale/13-events-outbox-saga.md) | 90 min |
| 5 Resilience and operations | [14. Failure modes, timeouts, retries, bulkheads and graceful degradation](301-super-hero-to-legendary/phase-5-resilience-and-operations/14-failure-modes-resilience.md) | 85 min |
| 5 | [15. Observability and SLOs: golden signals and error budgets](301-super-hero-to-legendary/phase-5-resilience-and-operations/15-observability-slos.md) | 85 min |
| 5 | [16. Security architecture: zero trust, STRIDE, secrets and tenant isolation](301-super-hero-to-legendary/phase-5-resilience-and-operations/16-security-architecture.md) | 90 min |
| 6 Evolution | [17. Monolith, modular monolith and microservices: decision and migration](301-super-hero-to-legendary/phase-6-evolution/17-monolith-to-microservices.md) | 90 min |
| 6 | [18. Cost, capacity and performance modelling](301-super-hero-to-legendary/phase-6-evolution/18-cost-capacity-performance.md) | 80 min |
| 6 | [19. Capstone review: critique the platform and P07 designs](301-super-hero-to-legendary/phase-6-evolution/19-capstone-review.md) | 120 min (two sittings) |

Lesson 301/19 reviews the designs in [capstones/platform](../../capstones/platform/README.md). Lessons 301/05 (code: outbox and saga with a relay and an idempotent consumer) and 301/13 (design: the same ideas as diagrams, an event contract and an ADR) cover related ground on purpose; they use different artifacts and can be read in either order. Times are first-timer estimates from the lesson front matter.

## Get the source (optional)
Ready-made ZIPs are in the repository folder [`packs/`](../../packs/): one per phase, named `design-<level>-phase-<n>-<slug>.zip` (for example `design-101-phase-3-solid.zip`), and one per level: `design-101-all.zip`, `design-201-all.zip`, `design-301-all.zip`. Or open https://github.com/Uee03/Code101, choose **Code > Download ZIP**, and use `source/design/<level-folder>/...`. Code lessons have their code (Python and C#), exercise starters and solutions; diagram lessons hold Mermaid and draw.io files, Markdown documents, starters and solutions. Nothing needs the source: you can type each file from the page.

## What to install
Install only what the lessons you plan to read need. Nothing here needs an account, a server, a database or Docker. After any install, close the terminal and open a new one so it sees the new program.

| Tool | Version | Why | Needed for | Check (expected output) | Download |
|---|---|---|---|---|---|
| Plain-text editor | any (Notepad, TextEdit, gedit) | type and save the lesson files | 101 lessons 01 to 04 | it opens and saves a `.txt` file | already on your computer |
| Web browser | current Edge, Firefox or Chrome | open [mermaid.live](https://mermaid.live/) and [app.diagrams.net](https://app.diagrams.net/) | all diagram lessons | the two sites open | already on your computer |
| Visual Studio Code | any current release | edits files, renders Mermaid in its built-in Markdown preview, hosts the draw.io extension | 101 lesson 05 onward | `code --version` prints three lines: a version number such as `1.xx.x`, a commit id and an architecture | https://code.visualstudio.com/download |
| draw.io: VS Code extension `hediet.vscode-drawio` (first choice) or the draw.io Desktop app | current release | opens and edits `.drawio` files | 101 lesson 07, 201 lesson 15 | `code --list-extensions` lists `hediet.vscode-drawio` (extension); the app opens a draw.io window (desktop) | https://marketplace.visualstudio.com/items?itemName=hediet.vscode-drawio and https://github.com/jgraph/drawio-desktop/releases |
| Python | 3.10 or newer (Python 101 installs 3.12 or newer, which also works) | runs the Python half of the code lessons (standard library only) | 101 lessons 08 to 16, 201 lessons 01 to 12, 301 lessons 01 to 10 | Windows `python --version`; macOS and Linux `python3 --version`; prints `Python 3.10.0` or higher | https://www.python.org/downloads/ |
| .NET SDK | 11.0.100 or a later 11.0.1xx patch | builds and runs the C# half (`net11.0`) | the same code lessons | `dotnet --version` prints `11.0.100` or a later 11.0.1xx | https://dotnet.microsoft.com/en-us/download/dotnet/11.0 |

For the code lessons one language is enough: Python or C#. Money is whole cents, so both print identical output. 301 lesson 01 adds one NuGet package (`Microsoft.Extensions.DependencyInjection` 11.0.0); that lesson shows the command.

| Install command | Windows (PowerShell) | macOS (Terminal) | Linux (Debian, Ubuntu) |
|---|---|---|---|
| VS Code | `winget install --id Microsoft.VisualStudioCode -e` | `brew install --cask visual-studio-code`, or the download page | `.deb` from the download page, then `sudo apt install ./<file>.deb`; or `sudo snap install --classic code` |
| draw.io extension | in VS Code: `code --install-extension hediet.vscode-drawio` (or the **Extensions** view, see [101 lesson 07](101-zero-to-hero/phase-2-diagram-toolkit/07-drawio-editable-diagrams.md)) | same command | same command |
| draw.io Desktop (alternative) | `winget install --id JGraph.Draw -e` | `brew install --cask drawio` | `.deb` or AppImage from the releases page; steps in 101 lesson 07 |
| Python | `winget install --id Python.PythonInstallManager -e` | installer from python.org, or `brew install python` | `sudo apt update` then `sudo apt install python3 python3-venv` |
| .NET SDK 11 | `winget install Microsoft.DotNet.SDK.11` | `.pkg` installer from the download page | install script, see [C# 101 lesson 01](../csharp/101-zero-to-hero/phase-1-foundations/01-hello-csharp.md) |

Step-by-step installs with every click: Python in [Python 101 lesson 01](../python/101-zero-to-hero/phase-1-foundations/01-hello-python.md), .NET in [C# 101 lesson 01](../csharp/101-zero-to-hero/phase-1-foundations/01-hello-csharp.md), draw.io in [101 lesson 07](101-zero-to-hero/phase-2-diagram-toolkit/07-drawio-editable-diagrams.md), VS Code and its Mermaid preview in [101 lesson 05](101-zero-to-hero/phase-2-diagram-toolkit/05-mermaid-in-depth.md). If `winget` is not recognised, use the download pages.

**Where your files go:** every lesson saves its files under `code101/design101/lessonNN` in your home folder (`C:\Users\<you>\code101\design101\lesson07` on Windows, `~/code101/design101/lesson07` on macOS and Linux). Each lesson names its exercise folder. You never edit the repository.

## Glossary
Plain-language definitions per level: [101](GLOSSARY.md), [201](GLOSSARY-201.md), [301](GLOSSARY-301.md).

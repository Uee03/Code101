# System Architecture (diagrams): Zero to Hero, Hero to Super Hero, Super Hero to Legendary

How to think about, draw and document software systems, in three levels. 101 needs no programming: client and server, layers, data, Mermaid, C4 and draw.io diagrams, decision records and quality trade-offs. 201 goes deeper with sequence, ER and deployment diagrams, REST versus events versus gRPC, caching, queues, authentication and arc42. 301 covers scaling, consistency, failure modes, observability, security architecture and evolving a system. Pick the level that fits you; the order is your choice. Every lesson shows all files, so you can type everything yourself; the source is optional.

> **Draft: written but not yet run.** All 29 lessons (10 in 101, 10 in 201, 9 in 301) say `verified: not yet run`. They were written from the official documentation; no Mermaid renderer, draw.io or other tool was run on the diagram files yet. If your tool renders something different, trust your tool and report it. Details: [docs/VERIFIED.md](../../docs/VERIFIED.md).

## What you learn
- **101:** what architecture is, the request journey, layers, data and storage, Mermaid, the C4 model (context and containers), editable draw.io diagrams, architecture decision records, quality attributes, and a documented system.
- **201:** sequence diagrams for real flows, ER and data-flow diagrams, deployment and network diagrams, REST, events or gRPC, caching and CDNs, queues and streams, authentication and authorisation architecture, arc42, quality scenarios and risks, an architecture package.
- **301:** scaling to millions, CAP and PACELC, events, outbox and saga at design level, resilience, observability and SLOs, security architecture (zero trust, STRIDE), monolith versus microservices, cost and capacity, and a capstone design review.

## Prerequisites (recommendations, not gates)
| Level | It helps if you can already |
|---|---|
| 101 | Nothing. Any field. No coding, installs, database, terminal or Docker needed |
| 201 | Read and write Mermaid diagrams and a short decision record (everything in 101) and have 1 to 2 years around software |
| 301 | Know sequence, ER and deployment diagrams, arc42 and the main design choices (everything in 201); reading the platform capstone helps for lesson 09 |

## Levels and lessons

### 101 Zero to Hero (10 lessons, about 9.5 h)
| Phase | Lesson | Time |
|---|---|---|
| 1 | [01. What architecture is and why diagrams](101-zero-to-hero/phase-1-thinking-in-systems/01-what-architecture-is.md) | 40 min |
| 1 | [02. Client, server and the request journey](101-zero-to-hero/phase-1-thinking-in-systems/02-client-server-request-journey.md) | 35 min |
| 1 | [03. Layers and responsibilities](101-zero-to-hero/phase-1-thinking-in-systems/03-layers-and-responsibilities.md) | 35 min |
| 1 | [04. Data and storage](101-zero-to-hero/phase-1-thinking-in-systems/04-data-and-storage.md) | 45 min |
| 2 | [05. Mermaid in depth](101-zero-to-hero/phase-2-diagram-toolkit/05-mermaid-in-depth.md) | 70 min |
| 2 | [06. The C4 model: context and containers](101-zero-to-hero/phase-2-diagram-toolkit/06-c4-context-and-containers.md) | 50 min |
| 2 | [07. draw.io: editable diagrams](101-zero-to-hero/phase-2-diagram-toolkit/07-drawio-editable-diagrams.md) | 60 min |
| 3 | [08. Architecture decision records](101-zero-to-hero/phase-3-documenting-decisions/08-architecture-decision-records.md) | 70 min |
| 3 | [09. Quality attributes and trade-offs](101-zero-to-hero/phase-3-documenting-decisions/09-quality-attributes-and-trade-offs.md) | 45 min |
| 3 | [10. Project: document a system end to end](101-zero-to-hero/phase-3-documenting-decisions/10-document-a-system.md) | 120 min |

### 201 Hero to Super Hero (10 lessons, about 12 h)
| Phase | Lesson | Time |
|---|---|---|
| 1 | [01. Sequence diagrams for real flows](201-hero-to-super-hero/phase-1-diagram-depth/01-sequence-diagrams-real-flows.md) | 60 min |
| 1 | [02. ER and data-flow diagrams](201-hero-to-super-hero/phase-1-diagram-depth/02-er-and-data-flow-diagrams.md) | 60 min |
| 1 | [03. Deployment and network diagrams in draw.io](201-hero-to-super-hero/phase-1-diagram-depth/03-deployment-and-network-diagrams.md) | 70 min |
| 2 | [04. REST, events or gRPC: when each](201-hero-to-super-hero/phase-2-design-choices/04-rest-events-grpc.md) | 60 min |
| 2 | [05. Caching and CDNs](201-hero-to-super-hero/phase-2-design-choices/05-caching-and-cdns.md) | 60 min |
| 2 | [06. Queues, streams and async work](201-hero-to-super-hero/phase-2-design-choices/06-queues-streams-async-work.md) | 65 min |
| 2 | [07. Authentication and authorisation architecture](201-hero-to-super-hero/phase-2-design-choices/07-authn-authz-architecture.md) | 70 min |
| 3 | [08. arc42 and architecture documentation as code](201-hero-to-super-hero/phase-3-documenting-and-reviewing/08-arc42-docs-as-code.md) | 70 min |
| 3 | [09. Quality scenarios and risk analysis (ATAM-lite)](201-hero-to-super-hero/phase-3-documenting-and-reviewing/09-quality-scenarios-and-risks.md) | 75 min |
| 3 | [10. Project: an architecture package for a system](201-hero-to-super-hero/phase-3-documenting-and-reviewing/10-project-architecture-package.md) | 150 min (two sittings) |

### 301 Super Hero to Legendary (9 lessons, about 13 h)
| Phase | Lesson | Time |
|---|---|---|
| 1 | [01. Scaling from one server to millions](301-super-hero-to-legendary/phase-1-scale/01-scaling-to-millions.md) | 80 min |
| 1 | [02. Consistency, availability and the CAP and PACELC trade-offs](301-super-hero-to-legendary/phase-1-scale/02-consistency-cap-pacelc.md) | 75 min |
| 1 | [03. Event-driven architecture, outbox and saga at design level](301-super-hero-to-legendary/phase-1-scale/03-events-outbox-saga.md) | 90 min |
| 2 | [04. Failure modes, timeouts, retries, bulkheads and graceful degradation](301-super-hero-to-legendary/phase-2-resilience-and-operations/04-failure-modes-resilience.md) | 85 min |
| 2 | [05. Observability and SLOs: golden signals and error budgets](301-super-hero-to-legendary/phase-2-resilience-and-operations/05-observability-slos.md) | 85 min |
| 2 | [06. Security architecture: zero trust, STRIDE, secrets and tenant isolation](301-super-hero-to-legendary/phase-2-resilience-and-operations/06-security-architecture.md) | 90 min |
| 3 | [07. Monolith, modular monolith and microservices: decision and migration](301-super-hero-to-legendary/phase-3-evolution/07-monolith-to-microservices.md) | 90 min |
| 3 | [08. Cost, capacity and performance modelling](301-super-hero-to-legendary/phase-3-evolution/08-cost-capacity-performance.md) | 80 min |
| 3 | [09. Capstone review: critique the platform and P07 designs](301-super-hero-to-legendary/phase-3-evolution/09-capstone-review.md) | 120 min (two sittings) |

Lesson 301/09 reviews the designs in [capstones/platform](../../capstones/platform/README.md). Times are first-timer estimates from the lesson front matter.

## Get the source (optional)
Ready-made ZIPs are in the repository folder [`packs/`](../../packs/): one per phase, named `architecture-<level>-phase-<n>-<slug>.zip`, and one per level: `architecture-101-all.zip`, `architecture-201-all.zip`, `architecture-301-all.zip`. Or open https://github.com/Uee03/Code101, choose **Code > Download ZIP**, and use `source/architecture/<level-folder>/...`. The source holds the diagram files (Mermaid and draw.io) and exercise starters and solutions. Nothing needs the source: you can type each file from the page.

## Toolchain note
No programming language or server is needed. You edit text files and view diagrams:
- VS Code with its [Markdown preview](https://code.visualstudio.com/docs/languages/markdown) for Mermaid, and the [draw.io extension](https://marketplace.visualstudio.com/items?itemName=hediet.vscode-drawio) for `.drawio` files.
- Or in a browser: [mermaid.live](https://mermaid.live/) and [app.diagrams.net](https://app.diagrams.net/).

## Tracking files
| Level | Plan | State |
|---|---|---|
| 101 | [_BRIEF-101.md](_BRIEF-101.md) | [_STATE-101.md](_STATE-101.md) |
| 201 | [_BRIEF-201.md](_BRIEF-201.md) | [_STATE-201.md](_STATE-201.md) |
| 301 | [_BRIEF-301.md](_BRIEF-301.md) | [_STATE-301.md](_STATE-301.md) |

Terms are defined in the [glossary](GLOSSARY.md).

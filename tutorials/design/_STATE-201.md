# Software Design 201: authoring state

Merged track (2026-12): this file merges `_STATE-201.md` of the former `patterns` (12 lessons) and `architecture` (10 lessons) tracks. Run and verification status per lesson is kept in `docs/verify-results.json` and `docs/VERIFY-STATUS.md`; this file records scope, decisions and open items only.

## Scope
- Track `design`, level 201 (`201-hero-to-super-hero`), 7 phases, 22 lessons. Phases 1 to 4 (lessons 01 to 12): all 22 catalogue patterns, Python 3.10+ and C# on .NET 11, a TypeScript sketch in the text only. Phases 5 to 7 (lessons 13 to 22): diagrams, design choices and documentation, no code. No packages, no art.
- Old ids: lessons 01 to 12 = patterns 201/01 to 12; 13 to 22 = architecture 201/01 to 10.
- Static check: `python scripts/verify_labs.py --static design/201` (executes nothing).

## Lessons
| Lesson | Phase | Old id | Notes |
|---|---|---|---|
| [01. Factory Method and Abstract Factory](201-hero-to-super-hero/phase-1-creational/01-factory-method-and-abstract-factory.md) | 1 | patterns 201/01 | introduces the three pattern families |
| [02. Builder and Prototype](201-hero-to-super-hero/phase-1-creational/02-builder-and-prototype.md) | 1 | patterns 201/02 | shallow vs deep copy |
| [03. Singleton and why dependency injection is usually better](201-hero-to-super-hero/phase-1-creational/03-singleton-and-dependency-injection.md) | 1 | patterns 201/03 | DI container snippet is reading only |
| [04. Adapter and Facade](201-hero-to-super-hero/phase-2-structural/04-adapter-and-facade.md) | 2 | patterns 201/04 | |
| [05. Decorator and Proxy](201-hero-to-super-hero/phase-2-structural/05-decorator-and-proxy.md) | 2 | patterns 201/05 | order-dependent output |
| [06. Composite and Flyweight](201-hero-to-super-hero/phase-2-structural/06-composite-and-flyweight.md) | 2 | patterns 201/06 | |
| [07. Bridge](201-hero-to-super-hero/phase-2-structural/07-bridge.md) | 2 | patterns 201/07 | structural decision table |
| [08. Strategy and State](201-hero-to-super-hero/phase-3-behavioral/08-strategy-and-state.md) | 3 | patterns 201/08 | Mermaid state diagram |
| [09. Observer and Mediator](201-hero-to-super-hero/phase-3-behavioral/09-observer-and-mediator.md) | 3 | patterns 201/09 | C# `event` snippet reading only |
| [10. Command and Memento](201-hero-to-super-hero/phase-3-behavioral/10-command-and-memento.md) | 3 | patterns 201/10 | |
| [11. Iterator, Template Method, Visitor and Chain of Responsibility](201-hero-to-super-hero/phase-3-behavioral/11-iterator-template-method-visitor-chain.md) | 3 | patterns 201/11 | two sittings |
| [12. Choosing, combining and refactoring toward patterns](201-hero-to-super-hero/phase-4-choosing-patterns/12-choosing-combining-refactoring.md) | 4 | patterns 201/12 | course-wide mixed review; Next points to 13 |
| [13. Sequence diagrams for real flows](201-hero-to-super-hero/phase-5-diagram-depth/13-sequence-diagrams-real-flows.md) | 5 | architecture 201/01 | |
| [14. ER and data-flow diagrams](201-hero-to-super-hero/phase-5-diagram-depth/14-er-and-data-flow-diagrams.md) | 5 | architecture 201/02 | |
| [15. Deployment and network diagrams in draw.io](201-hero-to-super-hero/phase-5-diagram-depth/15-deployment-and-network-diagrams.md) | 5 | architecture 201/03 | `.drawio` needs a first open in diagrams.net |
| [16. REST, events or gRPC: when each](201-hero-to-super-hero/phase-6-design-choices/16-rest-events-grpc.md) | 6 | architecture 201/04 | |
| [17. Caching and CDNs](201-hero-to-super-hero/phase-6-design-choices/17-caching-and-cdns.md) | 6 | architecture 201/05 | |
| [18. Queues, streams and async work](201-hero-to-super-hero/phase-6-design-choices/18-queues-streams-async-work.md) | 6 | architecture 201/06 | |
| [19. Authentication and authorisation architecture](201-hero-to-super-hero/phase-6-design-choices/19-authn-authz-architecture.md) | 6 | architecture 201/07 | |
| [20. arc42 and architecture documentation as code](201-hero-to-super-hero/phase-7-documenting-and-reviewing/20-arc42-docs-as-code.md) | 7 | architecture 201/08 | |
| [21. Quality scenarios and risk analysis (ATAM-lite)](201-hero-to-super-hero/phase-7-documenting-and-reviewing/21-quality-scenarios-and-risks.md) | 7 | architecture 201/09 | |
| [22. Project: an architecture package for a system](201-hero-to-super-hero/phase-7-documenting-and-reviewing/22-project-architecture-package.md) | 7 | architecture 201/10 | Next points to 301/11 |

## Decisions to retain
- Diagrams are shown in fenced blocks with a `**File: ...**` line; `diagram-sources.md` is the companion so the static check covers diagram text. ADRs recorded after the fact say so; ADR numbers 0001 to 0003 in 201 form the platform package. Likelihood and impact in the risk register are judgements for discussion.
- Python and C# outputs are identical by construction (whole numbers, `True` and `False` with capitals).

## Open items
- Run `python scripts/verify_labs.py source/design/201-hero-to-super-hero/phase-1-creational` (and the other code phases) once Python and .NET are available; compare every Expected output and every "typical message" in Common mistakes.
- Render the Mermaid diagrams once (about 30 class, state and flow diagrams in the code half and the sequence/ER/flow diagrams in the architecture half); open the `.drawio` file once.
- C# points to confirm on a first real build: `using System.Collections;` with the explicit `IEnumerator IEnumerable.GetEnumerator()` in lesson 11 `Iterator.cs`; the tuple-array parameter in lesson 11 `TemplateMethod.cs`; the global-namespace `Item` record in lesson 12; `Catalog.Discounts.TryGetValue(..., out IDiscount? discountRule)` nullable flow. Python: module names such as `decorator`, `iterator`, `proxy`, `state`, `strategy` must not clash with installed packages.
- No walk-through by a beginner, intermediate or senior persona has been done; recommended order: lessons 01, 05, 11, 12, then 13 and 22.
- Rung 3 exercises have no single answer by design.
- Source files (`diagram-sources.md`, package README, `arc42.md` TODO text) still say "lesson NN" with the old per-track number; they are mirrored code lines and were left unchanged on purpose.

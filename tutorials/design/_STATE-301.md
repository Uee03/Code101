# Software Design 301: authoring state

Merged track (2026-12): this file merges `_STATE-301.md` of the former `patterns` (10 lessons) and `architecture` (9 lessons) tracks. Run and verification status per lesson is kept in `docs/verify-results.json` and `docs/VERIFY-STATUS.md`; this file records scope, decisions and open items only.

## Scope
- Track `design`, level 301 (`301-super-hero-to-legendary`), 6 phases, 19 lessons. Phases 1 to 3 (lessons 01 to 10): Python 3.10+ and C# on .NET 11, one package (`Microsoft.Extensions.DependencyInjection` 11.0.0, lesson 01). Phases 4 to 6 (lessons 11 to 19): diagrams and Markdown documents, no code. No art.
- Old ids: lessons 01 to 10 = patterns 301/01 to 10; 11 to 19 = architecture 301/01 to 09.
- Static check: `python scripts/verify_labs.py --static design/301` (executes nothing).

## Lessons
| Lesson | Phase | Old id | Notes |
|---|---|---|---|
| [01. DI containers and composition roots](301-super-hero-to-legendary/phase-1-application-patterns/01-di-containers-and-composition-roots.md) | 1 | patterns 301/01 | Python hand-made container, C# real container |
| [02. Repository and Unit of Work](301-super-hero-to-legendary/phase-1-application-patterns/02-repository-and-unit-of-work.md) | 1 | patterns 301/02 | ORM comparison table |
| [03. Specification and Query Object](301-super-hero-to-legendary/phase-1-application-patterns/03-specification-and-query-object.md) | 1 | patterns 301/03 | prints SQL, nothing executed |
| [04. CQRS and the mediator](301-super-hero-to-legendary/phase-1-application-patterns/04-cqrs-and-the-mediator.md) | 1 | patterns 301/04 | no library |
| [05. Domain events, outbox and saga](301-super-hero-to-legendary/phase-1-application-patterns/05-domain-events-outbox-and-saga.md) | 1 | patterns 301/05 | code twin of lesson 13 |
| [06. Code smells catalog](301-super-hero-to-legendary/phase-2-smells-and-refactoring/06-code-smells-catalog.md) | 2 | patterns 301/06 | outputs differ by language (22 vs 44 lines) |
| [07. Refactoring moves with tests](301-super-hero-to-legendary/phase-2-smells-and-refactoring/07-refactoring-moves-with-tests.md) | 2 | patterns 301/07 | 216-case golden master |
| [08. Anti-patterns before and after](301-super-hero-to-legendary/phase-2-smells-and-refactoring/08-anti-patterns-before-and-after.md) | 2 | patterns 301/08 | |
| [09. Choosing patterns in one service](301-super-hero-to-legendary/phase-3-judgement/09-choosing-patterns-in-one-service.md) | 3 | patterns 301/09 | "types in this design: 8" counted by reflection |
| [10. Architecture-level patterns and design review](301-super-hero-to-legendary/phase-3-judgement/10-architecture-level-patterns-and-design-review.md) | 3 | patterns 301/10 | Next points to 11 |
| [11. Scaling from one server to millions](301-super-hero-to-legendary/phase-4-scale/11-scaling-to-millions.md) | 4 | architecture 301/01 | `a & b --> c` Mermaid form |
| [12. Consistency, availability and the CAP and PACELC trade-offs](301-super-hero-to-legendary/phase-4-scale/12-consistency-cap-pacelc.md) | 4 | architecture 301/02 | |
| [13. Event-driven architecture, outbox and saga at design level](301-super-hero-to-legendary/phase-4-scale/13-events-outbox-saga.md) | 4 | architecture 301/03 | design twin of lesson 05 |
| [14. Failure modes, timeouts, retries, bulkheads and graceful degradation](301-super-hero-to-legendary/phase-5-resilience-and-operations/14-failure-modes-resilience.md) | 5 | architecture 301/04 | |
| [15. Observability and SLOs](301-super-hero-to-legendary/phase-5-resilience-and-operations/15-observability-slos.md) | 5 | architecture 301/05 | 99.9 percent and 43.2 minutes are illustrative arithmetic |
| [16. Security architecture](301-super-hero-to-legendary/phase-5-resilience-and-operations/16-security-architecture.md) | 5 | architecture 301/06 | |
| [17. Monolith, modular monolith and microservices](301-super-hero-to-legendary/phase-6-evolution/17-monolith-to-microservices.md) | 6 | architecture 301/07 | |
| [18. Cost, capacity and performance modelling](301-super-hero-to-legendary/phase-6-evolution/18-cost-capacity-performance.md) | 6 | architecture 301/08 | |
| [19. Capstone review](301-super-hero-to-legendary/phase-6-evolution/19-capstone-review.md) | 6 | architecture 301/09 | reviews `capstones/platform` and P07 |

## Decisions to retain
- Diagram convention as in level 201 (`diagram-sources.md` companions). ADR numbers inside lessons are local to each lesson's example. Review severity definitions live in `review-template.md` (lesson 19).
- Merge review: lessons 05 and 13, and lessons 10, 17 and 19, overlap in topic but not in artifacts (code vs diagrams and documents); all were kept.
- P07 citations (updated 2026-12-08 against the rewritten `capstones/_practice/P07-event-driven-order-processing/TDD.md`): lessons 12 to 19 cite its Decisions table, sections 4, 5, 7.3, 7.4, 7.6, 7.8, 7.9, 8, 10 and 12 and requirement, acceptance-test and threat ids. Lesson 18 recomputes 8 events and 11 deliveries per confirmed order (48,000 events and 66,000 deliveries in the N-01 run, 30,000 Orders outbox rows); lesson 19's P07 review (findings P1 to P7) critiques the new TDD. Re-check them whenever P07 changes.

## Open items
- Run `python scripts/verify_labs.py source/design/301-super-hero-to-legendary/phase-1-application-patterns` (and phases 2 and 3) when Python and .NET 11 are available; compare every Expected output.
- C# points to confirm on a first real build: `ServiceProviderOptions` validation throws `AggregateException` (lesson 01); `Statuses: ["todo", ...]` collection expression into `string[]?` (03); collection expression with a method group (`[notifier.Handle]`, 05 and 09); static local functions whose parameters share a name with a top-level local (02, 04, 05, 09); raw string literal in a tuple (06 exercise); `Enumerable.Reverse` and `array.Contains` under the newest C# language version (04, 10); the reflection type count in lesson 09 (8 types in namespace `TasksService`).
- Lesson 06 scanner counts (22 lines Python, 44 lines C#, nesting 3, 6 methods in `OrderManager`) were counted by hand; run once to confirm.
- Render the Mermaid diagrams once (about 20 in the code half; the architecture half uses sequence, state and flow diagrams; if an older renderer rejects `a & b --> c` in lesson 11, write one edge per instance).
- A senior walk-through has not been done; recommended first for lessons 05, 07, 10 and 19.
- Rung 3 exercises have no single answer by design; lesson 10 rung 3 has an answer key.
- Source files (`diagram-sources.md`, review documents, worked examples) still say "lesson NN" or "level 201 lesson 10" with the old per-track number; they are mirrored code lines and were left unchanged on purpose.

# Software Design 201 (Hero to Super Hero): author brief

> **Merged track (2026-12).** This brief merges the former `patterns` 201 brief (12 lessons, the 22-pattern catalogue) and the `architecture` 201 brief (10 lessons, diagrams, design choices and documentation). Lesson content is unchanged; lessons are renumbered 01 to 22 (old ids in the lesson map). Verification state lives in `docs/verify-results.json` and `docs/VERIFY-STATUS.md`.

## Learner and outcome
- Lessons 01 to 12 (patterns half): learners who finished Software Design 101 phases 3 and 4 (SOLID, DRY/KISS/YAGNI, composition over inheritance, class diagrams) plus Python 101 and C# 101. **All 22 patterns of the refactoring.guru catalogue** (5 creational, 7 structural, 10 behavioral), then how to choose, combine and refactor toward them. Every lesson: bad code shown first, the structure as a Mermaid class diagram, the solution in **Python and C#** (plus a TypeScript sketch in the text only), a pattern card per pattern, predict-before-run, three-rung exercise, check-yourself, mixed review, common mistakes. About 45 to 60 minutes per lesson for one language (lessons 11 and 12 about 80 minutes in two sittings).
- Lessons 13 to 22 (architecture half): learners who finished the diagram lessons and ADRs of 101 (lessons 01 to 07 and 17 to 19) and have 1 to 2 years around software. Depth instead of analogies: real flows, design choices with reasons, documentation that survives. No code, compiler, server, database or Docker; sources are `.mmd`, `.drawio` and Markdown documents. The learner finishes with a reviewable architecture package for a small system (lesson 22). Voice: assume 101, explain the why, "Why this, not that" box per lesson, link to the capstone material.
- Time: about 24 h for one language (patterns half about 12 h, architecture half about 11.5 h).

## Order and why
Patterns first (they need only 101 code lessons), then architecture (which needs only the 101 diagram lessons). The two halves are independent; a learner who only wants architecture can start at lesson 13.

## Version decision
- Code half (2026-11-23): Python 3.10 or newer, no packages; .NET SDK 11 `net11.0` with `ImplicitUsings` and `Nullable`, the same minimal `Lesson.csproj` in every lesson; one `.cs` file per pattern with a file-scoped namespace and a `Demo.Run()` entry; one Python module per pattern with `demo()` and a `main.py`; identical output in both languages (cents, grams). The DI-container snippet in lesson 03 needs `Microsoft.Extensions.DependencyInjection` and is reading only. TypeScript appears only as a snippet.
- Architecture half: conservative Mermaid subset (flowchart, sequenceDiagram, erDiagram, stateDiagram-v2, quoted labels, no tabs); one `.drawio` file following the 101 structure (containers use `container=1`, children set `parent`).

## Lesson map
| New | Old id | Phase | Lesson | Main build |
|---|---|---|---|---|
| 01 | patterns 201/01 | 1 creational | Factory Method and Abstract Factory | delivery planner, themed widgets |
| 02 | patterns 201/02 | 1 | Builder and Prototype | computer builder, shallow-copy bug |
| 03 | patterns 201/03 | 1 | Singleton and why dependency injection is usually better | singleton settings vs injection; phase mixed review |
| 04 | patterns 201/04 | 2 structural | Adapter and Facade | sensor adapter, home-theater facade |
| 05 | patterns 201/05 | 2 | Decorator and Proxy | stacked sinks, caching and protection proxy |
| 06 | patterns 201/06 | 2 | Composite and Flyweight | folder tree, shared tree types |
| 07 | patterns 201/07 | 2 | Bridge | messages by channel; structural decision table |
| 08 | patterns 201/08 | 3 behavioral | Strategy and State | shipping strategies, document workflow |
| 09 | patterns 201/09 | 3 | Observer and Mediator | price feed, signup form |
| 10 | patterns 201/10 | 3 | Command and Memento | undoable editor, snapshots |
| 11 | patterns 201/11 | 3 | Iterator, Template Method, Visitor and Chain of Responsibility | four patterns, two sittings |
| 12 | patterns 201/12 | 4 choosing-patterns | Choosing, combining and refactoring toward patterns | decision table for all 22; refactor `checkout` |
| 13 | architecture 201/01 | 5 diagram-depth | Sequence diagrams for real flows | PKCE sign-in, idempotent create |
| 14 | architecture 201/02 | 5 | ER and data-flow diagrams | platform ER view, "complete a task" flow |
| 15 | architecture 201/03 | 5 | Deployment and network diagrams in draw.io | local stack, connection inventory |
| 16 | architecture 201/04 | 6 design-choices | REST, events or gRPC | decision flowchart, ADR |
| 17 | architecture 201/05 | 6 | Caching and CDNs | cache-aside, conditional GET |
| 18 | architecture 201/06 | 6 | Queues, streams and async work | async export flow, job states |
| 19 | architecture 201/07 | 6 | Authentication and authorisation architecture | token validation, access matrix |
| 20 | architecture 201/08 | 7 documenting-and-reviewing | arc42 and architecture documentation as code | layout, arc42 summary |
| 21 | architecture 201/09 | 7 | Quality scenarios and risk analysis (ATAM-lite) | six scenarios, risk register |
| 22 | architecture 201/10 | 7 | Project: an architecture package | C4 L1 to L3, ADR 0003, traceability |

Running examples: patterns half uses small invented domains per lesson; architecture half uses the platform (`capstones/platform`) and P07 (lessons 16 and 18). Every platform or P07 fact is quoted or paraphrased from those documents; everything else (gateway, cache, CDN, export feature, broker, read replica) is marked **proposal**; the Community Library is invented and marked so. No invented performance or availability numbers.

## Sources
- Patterns (Tier 2, paraphrased): https://refactoring.guru/design-patterns/catalog (cross-check https://sourcemaking.com/design_patterns); https://refactoring.guru/refactoring and https://refactoring.guru/refactoring/smells. Tier 1: Mermaid class and state diagrams, Python `abc`, `dataclasses`, `copy`, C# records, events, iterators and dependency injection on learn.microsoft.com.
- Architecture (Tier 1): Mermaid sequence, ER and flowchart syntax; C4 https://c4model.com/diagrams; arc42 https://arc42.org/overview and https://docs.arc42.org/; Azure Architecture Center patterns; AWS Well-Architected; RFC 7636 (PKCE), RFC 9111 (HTTP caching), RFC 9700 (OAuth security BCP), OpenID Connect Core 1.0, OWASP API Security Top 10 2023. Tier 2: https://bytebytego.com/guides/software-architecture/; GitHub Docs on diagrams.
- All prose is original paraphrase; `assets: []`.

## Verification and delivery policy
- Do not run lesson code. Allowed: `python scripts/verify_labs.py --static design/201` and `python scripts/build_packs.py design`.
- The verifier does not read `.mmd` or `.drawio`; diagram lessons carry `code/diagram-sources.md` and show every diagram in a fenced block with a `**File: ...**` line. Diagram-lesson `verify.json` files have empty steps.
- Authored only in `tutorials/design/201-hero-to-super-hero/` and `source/design/201-hero-to-super-hero/` plus this brief, `_STATE-201.md` and `GLOSSARY-201.md`.

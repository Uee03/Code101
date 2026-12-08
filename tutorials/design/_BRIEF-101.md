# Software Design 101 (Zero to Hero): author brief

> **Merged track (2026-12).** This brief merges the former `patterns` 101 brief (Design Patterns + SOLID, 9 lessons) and the `architecture` 101 brief (System Architecture diagrams, 10 lessons). Content of every lesson is unchanged; lessons are renumbered 01 to 19 (old ids are in the lesson map). Verification state lives in `docs/verify-results.json` and `docs/VERIFY-STATUS.md`, not here.

## Learner and outcome
- Lessons 01 to 07 and 17 to 19 (architecture half): any field, no coding, no installs. Analogies first (city map, restaurant, post office), then small editable diagram descriptions (Mermaid, draw.io) and short decisions. The learner finishes with a coherent documentation bundle, not a claim of a production implementation.
- Lessons 08 to 16 (code half): learners who finished Python 101 and/or C# 101. The principles that make code easy to change: coupling and cohesion, the five SOLID principles, DRY/KISS/YAGNI, composition over inheritance, class diagrams. Every example is in **Python and C#** (follow one, compare with the other); bad design first, refactor, Mermaid class diagram, predict-before-run, three-rung exercise, hand-made check instead of a test framework. Level 101 names no design patterns except to say where a technique has a name (Strategy, Bridge, Decorator); the catalogue is level 201.
- Time: about 15.5 h for one language (architecture half 9.5 h, code half about 6 h; add about 20 minutes per code lesson for both languages).

## Order and why
Architecture thinking and diagrams first (01 to 07) so the code half can use Mermaid class diagrams and the vocabulary of layers and responsibilities; SOLID and everyday principles (08 to 16); decisions, quality attributes and the end-to-end project last (17 to 19) because they reuse both halves. The order is a suggestion: each lesson lists its prerequisites.

## Version decision
- Code half (2026-11-23): Python 3.10 or newer, no packages; .NET SDK 11 with `net11.0`, `ImplicitUsings` and `Nullable`, one minimal `Lesson.csproj` shown in full in every lesson; money is whole cents so output is identical in both languages.
- Architecture half: Markdown plus conservative Mermaid syntax; draw.io for one editable `.drawio`; VS Code's built-in Mermaid preview (the old Mermaid preview extension is deprecated, do not require it). No language runtime, server, database or Docker.

## Lesson map
| New | Old id | Phase | Lesson | Main build |
|---|---|---|---|---|
| 01 | architecture 101/01 | 1 thinking-in-systems | What architecture is and why diagrams | reader, question, scope, two-node map |
| 02 | architecture 101/02 | 1 | Client, server and the request journey | web-request sequence |
| 03 | architecture 101/03 | 1 | Layers and responsibilities | layered call flow |
| 04 | architecture 101/04 | 1 | Data and storage | storage-role map, loan ER view |
| 05 | architecture 101/05 | 2 diagram-toolkit | Mermaid in depth | flowchart, sequence, class, ER, state |
| 06 | architecture 101/06 | 2 | The C4 model: context and containers | two consistent zoom levels |
| 07 | architecture 101/07 | 2 | draw.io: editable diagrams | uncompressed editable XML |
| 08 | patterns 101/01 | 3 solid | Why design matters | long function vs small functions; coupling, cohesion, smells |
| 09 | patterns 101/02 | 3 | Single Responsibility | `Invoice` split in four |
| 10 | patterns 101/03 | 3 | Open/Closed | discount `if` chain vs rule classes |
| 11 | patterns 101/04 | 3 | Liskov Substitution | `Payable` and `Refundable` |
| 12 | patterns 101/05 | 3 | Interface Segregation | fat `Notifier` split into roles |
| 13 | patterns 101/06 | 3 | Dependency Inversion and injection by hand | constructor injection, fake; SOLID mixed review |
| 14 | patterns 101/07 | 4 everyday-principles | DRY, KISS and YAGNI | includes "when DRY is wrong" |
| 15 | patterns 101/08 | 4 | Composition over inheritance | channel and tone parts; Strategy named |
| 16 | patterns 101/09 | 4 | Reading and drawing class diagrams, and a mixed review | Mermaid class notation; refactor review |
| 17 | architecture 101/08 | 5 documenting-decisions | Architecture decision records | ADR template and three ADRs |
| 18 | architecture 101/09 | 5 | Quality attributes and trade-offs | measurable scenarios, weighted comparison |
| 19 | architecture 101/10 | 5 | Project: document a system end to end | four views, two ADRs, review checklist |

Running examples: lessons 01 to 04 a small library (BOOK is one physical copy); 05 to 07 and 17 to 19 Tasks and Teams from `capstones/platform` (web work-planning slice; Keycloak external to that boundary; HTTPS arrows are intended production transport; proposals such as a cache or quality targets are labelled); 08 to 16 the shop domain (orders, invoices, notifications; items are `(name, price in cents, quantity)`).

## Sources
- Code half (Tier 2, paraphrased): https://refactoring.guru/design-patterns/catalog and https://refactoring.guru/refactoring/smells (cross-check https://sourcemaking.com/design_patterns); SOLID: https://www.digitalocean.com/community/conceptual-articles/s-o-l-i-d-the-first-five-principles-of-object-oriented-design; YAGNI: https://martinfowler.com/bliki/Yagni.html. Tier 1: https://mermaid.js.org/syntax/classDiagram.html, https://docs.python.org/3/library/abc.html, https://docs.python.org/3/library/typing.html, https://learn.microsoft.com/dotnet/csharp/fundamentals/types/interfaces.
- Architecture half (Tier 1): Mermaid https://mermaid.js.org/intro/ and its flowchart, sequence, class, ER and state pages; C4 https://c4model.com/diagrams/system-context and https://c4model.com/diagrams/container; GitHub diagram rendering https://docs.github.com/en/get-started/writing-on-github/working-with-advanced-formatting/creating-diagrams; VS Code Markdown https://code.visualstudio.com/docs/languages/markdown; draw.io https://marketplace.visualstudio.com/items?itemName=hediet.vscode-drawio and https://app.diagrams.net/. Tier 2: https://bytebytego.com/guides/software-architecture/.
- All prose is original paraphrase; `assets: []`.

## Verification and delivery policy
- Do not run lesson code. Allowed: `python scripts/verify_labs.py --static design/101` and `python scripts/build_packs.py design`.
- The verifier does not read `.mmd` or `.drawio`: diagram lessons carry `code/diagram-sources.md` (the same text in fences) and show every diagram in the lesson. Diagram-lesson `verify.json` files have empty steps; code-lesson `verify.json` files hold the run commands and expected output.
- Authored only in `tutorials/design/101-zero-to-hero/` and `source/design/101-zero-to-hero/` plus this brief, `_STATE-101.md` and `GLOSSARY.md`.

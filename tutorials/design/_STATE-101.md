# Software Design 101: authoring state

Merged track (2026-12): this file merges `_STATE-101.md` of the former `patterns` (9 lessons) and `architecture` (10 lessons) tracks. Run and verification status per lesson is kept in `docs/verify-results.json` and `docs/VERIFY-STATUS.md`; this file records scope, decisions and open items only.

## Scope
- Track `design`, level 101 (`101-zero-to-hero`), 5 phases, 19 lessons: phases 1 to 2 and 5 are the architecture half (no code), phases 3 to 4 the code half (Python 3.10+ and C# on .NET 11). No packages, no art.
- Old ids: lessons 01 to 07 = architecture 101/01 to 07; 08 to 16 = patterns 101/01 to 09; 17 to 19 = architecture 101/08 to 10.
- Static check: `python scripts/verify_labs.py --static design/101` (executes nothing).

## Lessons
| Lesson | Phase | Old id | Notes |
|---|---|---|---|
| [01. What architecture is and why diagrams](101-zero-to-hero/phase-1-thinking-in-systems/01-what-architecture-is.md) | 1 | architecture 101/01 | library example |
| [02. Client, server and the request journey](101-zero-to-hero/phase-1-thinking-in-systems/02-client-server-request-journey.md) | 1 | architecture 101/02 | |
| [03. Layers and responsibilities](101-zero-to-hero/phase-1-thinking-in-systems/03-layers-and-responsibilities.md) | 1 | architecture 101/03 | |
| [04. Data and storage](101-zero-to-hero/phase-1-thinking-in-systems/04-data-and-storage.md) | 1 | architecture 101/04 | |
| [05. Mermaid in depth](101-zero-to-hero/phase-2-diagram-toolkit/05-mermaid-in-depth.md) | 2 | architecture 101/05 | five diagram types |
| [06. The C4 model: context and containers](101-zero-to-hero/phase-2-diagram-toolkit/06-c4-context-and-containers.md) | 2 | architecture 101/06 | |
| [07. draw.io: editable diagrams](101-zero-to-hero/phase-2-diagram-toolkit/07-drawio-editable-diagrams.md) | 2 | architecture 101/07 | next lesson points to both 08 and 17 |
| [08. Why design matters](101-zero-to-hero/phase-3-solid/08-why-design-matters.md) | 3 | patterns 101/01 | flowchart instead of class diagram (no classes yet) |
| [09. Single Responsibility](101-zero-to-hero/phase-3-solid/09-single-responsibility.md) | 3 | patterns 101/02 | |
| [10. Open/Closed](101-zero-to-hero/phase-3-solid/10-open-closed.md) | 3 | patterns 101/03 | introduces interface / ABC, polymorphism |
| [11. Liskov Substitution](101-zero-to-hero/phase-3-solid/11-liskov-substitution.md) | 3 | patterns 101/04 | |
| [12. Interface Segregation](101-zero-to-hero/phase-3-solid/12-interface-segregation.md) | 3 | patterns 101/05 | silent stub bug |
| [13. Dependency Inversion and injection by hand](101-zero-to-hero/phase-3-solid/13-dependency-inversion.md) | 3 | patterns 101/06 | SOLID mixed review |
| [14. DRY, KISS and YAGNI](101-zero-to-hero/phase-4-everyday-principles/14-dry-kiss-yagni.md) | 4 | patterns 101/07 | |
| [15. Composition over inheritance](101-zero-to-hero/phase-4-everyday-principles/15-composition-over-inheritance.md) | 4 | patterns 101/08 | |
| [16. Reading and drawing class diagrams, and a mixed review](101-zero-to-hero/phase-4-everyday-principles/16-class-diagrams-and-review.md) | 4 | patterns 101/09 | two sittings |
| [17. Architecture decision records](101-zero-to-hero/phase-5-documenting-decisions/17-architecture-decision-records.md) | 5 | architecture 101/08 | |
| [18. Quality attributes and trade-offs](101-zero-to-hero/phase-5-documenting-decisions/18-quality-attributes-and-trade-offs.md) | 5 | architecture 101/09 | |
| [19. Project: document a system end to end](101-zero-to-hero/phase-5-documenting-decisions/19-document-a-system.md) | 5 | architecture 101/10 | |

## Decisions to retain
- Sources of the architecture half are diagrams and Markdown decisions, not programs; the C4 work-planning scope treats Keycloak as external; plain labels carry meaning without colour.
- The verifier skips `.mmd` and `.drawio`; each diagram lesson has a `diagram-sources.md` companion that shows the diagram text to the line check. It is not Mermaid/XML validation.
- Code in the code half is Python and C# with identical output; money in whole cents.
- Merge note: the boundary lessons (07, 08, 16, 19) were adjusted so that Recap and Next text matches the new order; all other lesson prose is unchanged apart from renumbering.

## Open items
- Render the Mermaid diagrams (architecture half and about 20 class diagrams in the code half) once with VS Code preview or `mermaid-cli`; open the `.drawio` file once in diagrams.net.
- Code half: confirm on a real build the C# points noted at authoring (tuple alias `using Item = (...)`, `string.Join("", IEnumerable<char>)` in the lesson 14 starter, the unused-local-function warning there); compare every "typical message" in Common mistakes with real tool output.
- A beginner walk-through is still recommended, first for lessons 10 and 13 (densest new vocabulary) and for 05 and 07 (tools).
- Rung 3 exercises have no single answer by design.
- Some source files (`diagram-sources.md`, code README, review documents) still say "lesson NN" with the old per-track number; they are code lines mirrored in the lessons and were left unchanged on purpose.

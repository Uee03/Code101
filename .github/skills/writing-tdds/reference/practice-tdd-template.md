# TDD template: practice capstone (no source code)

The learner builds this alone, in a **1 to 3 month sprint**, in weekly phases. The TDD is the whole brief and must be **complete and unambiguous**: the learner writes
the code but never has to guess a design decision, a number, a version, a file name or a command. No solution code ships.

Quality bar (check before finishing): no "TBD", "etc.", "appropriate", "reasonable", "as needed", "consider", "design your own"; no open questions; every id, port,
name and number is identical everywhere it appears; every requirement has a story, an operation or screen, data, an acceptance test and a sprint week (traceability matrix).

````markdown
# Practice capstone: <Name>

| Field | Value |
|-------|-------|
| Id | P<NN>-<slug> |
| Level | 201 or 301 |
| Sprint length | <weeks> (about <h> hours per week, sum stated) |
| Prerequisites | <101/201 tracks and lesson ids that exist> |
| Stacks | <2 to 3 fully specified stacks, each with pinned versions> |
| Last updated | <date> |

## 1. The brief
Client story, who uses it, what is demoable at the end.

## 2. Goals and non-goals
## 3. Decisions
Table: decision, choice, why (one sentence). Every design choice that could otherwise be open.
## 4. Users, stories, glossary
Personas, 5 to 8 stories ("As a ..., I want ..., so that ..."), glossary of domain terms and acronyms.
## 5. Requirements
Table: id, requirement, priority (MoSCoW), acceptance criteria (Given/When/Then with real values). Non-functional requirements with numbers, units and how each is measured.
## 6. Setup (install and configure)
Tools table (tool, version, why, install per OS, check command + expected output), accounts needed (none unless unavoidable), environment variables table,
every config file in full with each key explained, ports table with conflict advice, scaffold commands, folder layout, smoke command with expected output, cleanup (Docker is temporary).
## 7. Architecture
draw.io diagrams: context, containers (with ports and protocols), deployment. Component list with responsibilities. Mermaid sequence diagrams for key flows.
## 8. Data model
draw.io ERD plus a table per entity: column, type, null, default, key, constraint, index (and the query each index serves), ON DELETE rule, seed data.
## 9. Interfaces
Every API operation (method, path, role, request fields with type and limits, response fields, every status code, error body, pagination, idempotency, rate limit)
or, for desktop/CLI apps, every screen/command/flag/exit code/file format.
## 10. Rules and state machines
Every lifecycle (states, transitions, trigger, side effects, forbidden transitions), every business rule and calculation with a worked numeric example, validation rules, time zone/currency/rounding rules, error and retry rules.
## 11. Security and identity
Roles x operations matrix, token or session details, secret handling, input limits, threat list with one mitigation each (OWASP mapping).
## 12. Sprint plan
Week, phase, exact deliverables, requirement ids, exit criteria as runnable checks, hours (sum equals the stated total). Week 1 is a walking skeleton with every step to reach it.
## 13. Verification
Demo script (numbered steps, exact inputs, expected results), how to measure each NFR (tool, command, data size, threshold), test-data spec (counts, distributions, seed).
## 14. Traceability matrix
Requirement -> story -> operation/screen -> entities -> acceptance test id -> sprint week.
## 15. Grading rubric
Criterion, weight (sum 100), observable level descriptors (1, 3, 5).
## 16. Stretch goals
5 to 8 challenges ranked by difficulty, each with its acceptance check.
## 17. References
Existing Code101 lessons (verify the paths) and official documentation only.
````

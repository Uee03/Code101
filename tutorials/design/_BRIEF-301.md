# Software Design 301 (Super Hero to Legendary): author brief

> **Merged track (2026-12).** This brief merges the former `patterns` 301 brief (10 lessons: application patterns, smells and refactoring, judgement) and the `architecture` 301 brief (9 lessons: scale, resilience and operations, evolution). Lesson content is unchanged; lessons are renumbered 01 to 19 (old ids in the lesson map). Verification state lives in `docs/verify-results.json` and `docs/VERIFY-STATUS.md`.

## Learner and outcome
- Lessons 01 to 10 (patterns half): learners who finished 101 and the 22-pattern catalogue of 201. **Judgement**: application patterns (container and composition root, repository and unit of work, specification and query object, CQRS and mediator, domain events with outbox and saga), smells and refactoring (smell catalogue with measurements, refactoring with a golden-master safety net, anti-patterns), and judgement (a decision framework on a realistic Tasks and Teams service, then architecture styles with a fitness function and a design review). Every example in **Python and C#**. About 60 to 90 minutes per lesson for one language.
- Lessons 11 to 19 (architecture half): engineers who finished 201 and make or review real design decisions: scale, consistency, events at design level, failure modes, observability and SLOs, security architecture, monolith versus microservices, cost and capacity, and a written capstone review. No code, compiler, server or Docker; sources are `.mmd` and Markdown documents.
- Voice 301 (both halves): trade-offs, failure modes, "when not to use", measurements to take (never invented numbers), an ADR with a revisit trigger.
- Time: about 24.5 h for one language (patterns half about 11.5 h, architecture half about 13 h).

## Order and why
Code-level judgement first (01 to 10, ending with architecture-level styles and a design review), then system-level architecture (11 to 19, ending with the capstone review). Lessons 05 (code: outbox, relay, idempotent consumer, saga) and 13 (design: the same ideas as sequence and state diagrams, an event contract and an ADR) cover related ground on purpose with different artifacts; lessons 10 (architecture styles table, fitness function, review of a flawed design) and 17 and 19 (migration decision, review of real designs) likewise differ in artifact. Reviewed for overlap on merge: nothing was dropped.

## Version decision
- Code half (2026-11-23): Python 3.10+, standard library only (`ast`, `dataclasses`, `copy`, `abc`, `inspect`). .NET SDK 11 `net11.0`, `ImplicitUsings` and `Nullable`, one `Lesson.csproj` per lesson, C# 12+ features, top-level statements first. One NuGet package: `Microsoft.Extensions.DependencyInjection` **11.0.0** (lesson 01). The domain type is `TaskItem`, never `Task`. Money in whole cents; outputs that differ by language are called out (lesson 06 line counts).
- Architecture half: conservative Mermaid subset (flowchart including `a & b --> c` in lesson 11, sequenceDiagram with nested alt, stateDiagram-v2, quoted labels).

## Lesson map
| New | Old id | Phase | Lesson | Main build |
|---|---|---|---|---|
| 01 | patterns 301/01 | 1 application-patterns | DI containers and composition roots | 30-line container with lifetimes; `Microsoft.Extensions.DependencyInjection` |
| 02 | patterns 301/02 | 1 | Repository and Unit of Work | pending-change repository, rollback |
| 03 | patterns 301/03 | 1 | Specification and Query Object | composable specs, in-memory and SQL interpreters |
| 04 | patterns 301/04 | 1 | CQRS and the mediator in practice | hand-written mediator with behaviours |
| 05 | patterns 301/05 | 1 | Domain events, outbox and saga | outbox, crashing relay, idempotent consumers, saga |
| 06 | patterns 301/06 | 2 smells-and-refactoring | Code smells catalog | smelly module plus scanner |
| 07 | patterns 301/07 | 2 | Refactoring moves with tests | 216-case golden master, four moves |
| 08 | patterns 301/08 | 2 | Anti-patterns before and after | god object, anemic model, golden hammer, service locator, singleton abuse |
| 09 | patterns 301/09 | 3 judgement | Choosing patterns in one service | five-question framework; Tasks and Teams "complete task" |
| 10 | patterns 301/10 | 3 | Architecture-level patterns and a design review | hexagonal app, fitness function, trade-offs table |
| 11 | architecture 301/01 | 4 scale | Scaling from one server to millions | ladder, scaled platform (proposal), read-replica ADR |
| 12 | architecture 301/02 | 4 | Consistency, availability, CAP and PACELC | partition sequence, per-operation menu |
| 13 | architecture 301/03 | 4 | Event-driven architecture, outbox and saga at design level | outbox, saga and state machine, event contract |
| 14 | architecture 301/04 | 5 resilience-and-operations | Failure modes, timeouts, retries, bulkheads, degradation | failure-mode table, retry rules |
| 15 | architecture 301/05 | 5 | Observability and SLOs | golden signals, SLO template, error budget |
| 16 | architecture 301/06 | 5 | Security architecture | trust boundaries, STRIDE, tenant isolation |
| 17 | architecture 301/07 | 6 evolution | Monolith, modular monolith and microservices | decision framework, strangler steps |
| 18 | architecture 301/08 | 6 | Cost, capacity and performance modelling | worksheet, worked examples from the TDDs |
| 19 | architecture 301/09 | 6 | Capstone review | review template; reviews of the platform and P07 |

The platform (`capstones/platform`) and P07 (`capstones/_practice/P07-event-driven-order-processing/TDD.md`) are the running examples of the architecture half; larger designs (load balancer, replica, shards, gateway, secret store, row-level security, modules) are proposals and labelled. The reviews in lesson 19 are course examples from the documents' text, not audits; arithmetic in lessons 15 and 18 uses only numbers stated in the TDDs or is labelled illustrative.

## Sources
- Patterns half (Tier 1/2, paraphrased): https://refactoring.guru/refactoring/smells and https://refactoring.guru/refactoring/catalog; https://martinfowler.com/eaaCatalog/, https://martinfowler.com/bliki/CQRS.html, https://martinfowler.com/bliki/AnemicDomainModel.html, https://martinfowler.com/bliki/MonolithFirst.html, https://martinfowler.com/articles/injection.html; Microsoft Learn DI guidelines, CQRS, Saga, architecture styles; https://microservices.io/patterns/data/transactional-outbox.html; https://alistair.cockburn.us/hexagonal-architecture/; OWASP query parameterization.
- Architecture half (Tier 1): Google SRE book and workbook (monitoring, SLOs, cascading failures, overload, implementing and alerting on SLOs); Azure Architecture Center (saga, compensating transaction, publisher-subscriber, retry, circuit breaker, bulkhead, strangler fig, cache-aside); AWS and Azure Well-Architected; NIST SP 800-207; Microsoft STRIDE reference; OWASP API Security Top 10 2023; arc42 sections 9 to 11. Tier 2: https://bytebytego.com/guides/software-architecture/.
- All prose is original paraphrase; `assets: []`.

## Verification and delivery policy
- Do not run lesson code. Allowed: `python scripts/verify_labs.py --static design/301` and `python scripts/build_packs.py design`.
- Diagram lessons carry `code/diagram-sources.md`; their `verify.json` files have empty steps.
- Authored only in `tutorials/design/301-super-hero-to-legendary/` and `source/design/301-super-hero-to-legendary/` plus this brief, `_STATE-301.md` and `GLOSSARY-301.md`.

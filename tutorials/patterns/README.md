# Design Patterns and SOLID: Zero to Hero, Hero to Super Hero, Super Hero to Legendary

Good object design in three levels, with every example in **Python and C#**, side by side with identical output. You only need to follow one language. 101 teaches the five SOLID principles and everyday rules such as DRY, KISS and YAGNI. 201 covers the classic creational, structural and behavioral patterns and how to choose between them. 301 covers application patterns (repository, CQRS, outbox), code smells, refactoring with tests, and design judgement. Pick the level that fits you; the order is your choice. Every lesson shows all files, so you can type everything yourself; the source is optional.

> **Draft: written but not yet run.** All 31 lessons (9 in 101, 12 in 201, 10 in 301) say `verified: not yet run`. They were prepared by reading the code and the documentation; nothing was executed yet (no Python, no .NET). Output shown in lessons was derived by reading the code. If your tool prints something different, trust your tool and report it. Details: [docs/VERIFIED.md](../../docs/VERIFIED.md).

## What you learn
- **101:** why design matters, Single Responsibility, Open/Closed, Liskov Substitution, Interface Segregation, Dependency Inversion, DRY, KISS, YAGNI, composition over inheritance, class diagrams.
- **201:** Factory, Abstract Factory, Builder, Prototype, Singleton versus dependency injection, Adapter, Facade, Decorator, Proxy, Composite, Flyweight, Bridge, Strategy, State, Observer, Mediator, Command, Memento, Iterator, Template Method, Visitor, Chain of Responsibility, and when to choose or combine them.
- **301:** DI containers and composition roots, Repository and Unit of Work, Specification, CQRS and the mediator, domain events, outbox and saga, a code smells catalog, refactoring moves, anti-patterns, architecture-level patterns and a design review.

## Prerequisites (recommendations, not gates)
Some programming in Python or C# helps (for example [Python 101](../python/README.md) or [C# 101](../csharp/README.md)), but you can learn patterns in any order.
| Level | It helps if you can already |
|---|---|
| 101 | Read short programs with functions and classes in Python or C# |
| 201 | Know the five SOLID principles and write classes with interfaces (everything in 101) |
| 301 | Know the classic patterns and have 1 to 2 years of experience with a layered or API-style application (everything in 201) |

## Levels and lessons
Times are "one language / both languages" in minutes.

### 101 Zero to Hero (9 lessons, about 6 h for one language, 9 h for both)
| Phase | Lesson | Time |
|---|---|---|
| 1 | [01. Why design matters](101-zero-to-hero/phase-1-solid/01-why-design-matters.md) | 35 / 55 |
| 1 | [02. Single Responsibility](101-zero-to-hero/phase-1-solid/02-single-responsibility.md) | 35 / 55 |
| 1 | [03. Open/Closed](101-zero-to-hero/phase-1-solid/03-open-closed.md) | 40 / 60 |
| 1 | [04. Liskov Substitution](101-zero-to-hero/phase-1-solid/04-liskov-substitution.md) | 40 / 60 |
| 1 | [05. Interface Segregation](101-zero-to-hero/phase-1-solid/05-interface-segregation.md) | 40 / 60 |
| 1 | [06. Dependency Inversion and injection by hand](101-zero-to-hero/phase-1-solid/06-dependency-inversion.md) | 45 / 70 |
| 2 | [07. DRY, KISS and YAGNI](101-zero-to-hero/phase-2-everyday-principles/07-dry-kiss-yagni.md) | 40 / 60 |
| 2 | [08. Composition over inheritance](101-zero-to-hero/phase-2-everyday-principles/08-composition-over-inheritance.md) | 40 / 60 |
| 2 | [09. Reading and drawing class diagrams, and a mixed review](101-zero-to-hero/phase-2-everyday-principles/09-class-diagrams-and-review.md) | 60 / 80 (two sittings) |

### 201 Hero to Super Hero (12 lessons, about 12 h for one language, 17 h for both)
| Phase | Lesson | Time |
|---|---|---|
| 1 | [01. Factory Method and Abstract Factory](201-hero-to-super-hero/phase-1-creational/01-factory-method-and-abstract-factory.md) | 60 / 90 |
| 1 | [02. Builder and Prototype](201-hero-to-super-hero/phase-1-creational/02-builder-and-prototype.md) | 55 / 85 |
| 1 | [03. Singleton and why dependency injection is usually better](201-hero-to-super-hero/phase-1-creational/03-singleton-and-dependency-injection.md) | 50 / 75 |
| 2 | [04. Adapter and Facade](201-hero-to-super-hero/phase-2-structural/04-adapter-and-facade.md) | 55 / 80 |
| 2 | [05. Decorator and Proxy](201-hero-to-super-hero/phase-2-structural/05-decorator-and-proxy.md) | 55 / 80 |
| 2 | [06. Composite and Flyweight](201-hero-to-super-hero/phase-2-structural/06-composite-and-flyweight.md) | 55 / 80 |
| 2 | [07. Bridge](201-hero-to-super-hero/phase-2-structural/07-bridge.md) | 45 / 65 |
| 3 | [08. Strategy and State](201-hero-to-super-hero/phase-3-behavioral/08-strategy-and-state.md) | 55 / 80 |
| 3 | [09. Observer and Mediator](201-hero-to-super-hero/phase-3-behavioral/09-observer-and-mediator.md) | 55 / 80 |
| 3 | [10. Command and Memento](201-hero-to-super-hero/phase-3-behavioral/10-command-and-memento.md) | 55 / 80 |
| 3 | [11. Iterator, Template Method, Visitor and Chain of Responsibility](201-hero-to-super-hero/phase-3-behavioral/11-iterator-template-method-visitor-chain.md) | 80 / 120 (two sittings) |
| 4 | [12. Choosing, combining and refactoring toward patterns](201-hero-to-super-hero/phase-4-choosing-patterns/12-choosing-combining-refactoring.md) | 80 / 120 (two sittings) |

### 301 Super Hero to Legendary (10 lessons, about 11.5 h for one language, 17 h for both)
| Phase | Lesson | Time |
|---|---|---|
| 1 | [01. Dependency injection containers and composition roots](301-super-hero-to-legendary/phase-1-application-patterns/01-di-containers-and-composition-roots.md) | 60 / 90 |
| 1 | [02. Repository and Unit of Work](301-super-hero-to-legendary/phase-1-application-patterns/02-repository-and-unit-of-work.md) | 60 / 90 |
| 1 | [03. Specification and Query Object](301-super-hero-to-legendary/phase-1-application-patterns/03-specification-and-query-object.md) | 60 / 90 |
| 1 | [04. CQRS and the mediator in practice](301-super-hero-to-legendary/phase-1-application-patterns/04-cqrs-and-the-mediator.md) | 60 / 90 |
| 1 | [05. Domain events, outbox and saga](301-super-hero-to-legendary/phase-1-application-patterns/05-domain-events-outbox-and-saga.md) | 75 / 110 |
| 2 | [06. Code smells catalog](301-super-hero-to-legendary/phase-2-smells-and-refactoring/06-code-smells-catalog.md) | 70 / 100 |
| 2 | [07. Refactoring moves with tests as a safety net](301-super-hero-to-legendary/phase-2-smells-and-refactoring/07-refactoring-moves-with-tests.md) | 75 / 110 |
| 2 | [08. Anti-patterns with before and after](301-super-hero-to-legendary/phase-2-smells-and-refactoring/08-anti-patterns-before-and-after.md) | 60 / 90 |
| 3 | [09. Choosing patterns: a decision framework and one realistic service](301-super-hero-to-legendary/phase-3-judgement/09-choosing-patterns-in-one-service.md) | 75 / 110 |
| 3 | [10. Architecture-level patterns and a design review](301-super-hero-to-legendary/phase-3-judgement/10-architecture-level-patterns-and-design-review.md) | 90 / 120 |

There is no capstone for this track. Times are first-timer estimates from the lesson front matter.

## Get the source (optional)
Ready-made ZIPs are in the repository folder [`packs/`](../../packs/): one per phase, named `patterns-<level>-phase-<n>-<slug>.zip` (for example `patterns-101-phase-1-solid.zip`), and one per level: `patterns-101-all.zip`, `patterns-201-all.zip`, `patterns-301-all.zip`. Or open https://github.com/Uee03/Code101, choose **Code > Download ZIP**, and use `source/patterns/<level-folder>/...`. Each lesson has its code (Python and C#), exercise starters and solutions. Type your own work in a fresh folder outside the download.

## Toolchain note
- **Python 3.10 or newer** (standard library only) and/or the **.NET SDK 11** (`net11.0`, implicit usings and nullable on). Follow one language or both.
- 301 lesson 01 adds one NuGet package, `Microsoft.Extensions.DependencyInjection` 11.0.0. Money is whole cents so both languages print the same output.

## Tracking files
| Level | Plan | State | Glossary |
|---|---|---|---|
| 101 | [_BRIEF-101.md](_BRIEF-101.md) | [_STATE-101.md](_STATE-101.md) | [GLOSSARY.md](GLOSSARY.md) |
| 201 | [_BRIEF-201.md](_BRIEF-201.md) | [_STATE-201.md](_STATE-201.md) | [GLOSSARY-201.md](GLOSSARY-201.md) |
| 301 | [_BRIEF-301.md](_BRIEF-301.md) | [_STATE-301.md](_STATE-301.md) | [GLOSSARY-301.md](GLOSSARY-301.md) |

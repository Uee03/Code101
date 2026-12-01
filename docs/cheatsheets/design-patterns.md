# Design patterns and SOLID cheat sheet

> **Written for:** language-independent ideas; lesson code is Python 3.10 or newer and .NET SDK 11 (`net11.0`), no packages. Source of the catalogue: *Design Patterns* by Gamma, Helm, Johnson and Vlissides (the "Gang of Four", GoF, 23 patterns). Official-style references: [Refactoring.Guru patterns](https://refactoring.guru/design-patterns/catalog), [Microsoft design patterns](https://learn.microsoft.com/azure/architecture/patterns/) (cloud patterns). A pattern is a named starting point, not a law: use it when its problem is real.

## SOLID, one line each

| Letter | Principle | One line | Smell it fixes |
|--------|-----------|----------|----------------|
| S | Single Responsibility | A class has one reason to change | A class that formats, saves and emails |
| O | Open/Closed | Add behaviour by adding code, not by editing working code | A growing `if/elif` chain on a type |
| L | Liskov Substitution | Any child must work wherever its parent is accepted | A subclass that throws "not supported" |
| I | Interface Segregation | Prefer several small interfaces to one fat one | Empty methods only to satisfy an interface |
| D | Dependency Inversion | High-level code depends on abstractions; details are passed in | `new SmtpSender()` inside business code |

Everyday companions: **DRY** (one home for each piece of knowledge), **KISS** (plainest code that works), **YAGNI** (do not build it before you need it), **composition over inheritance** (hold collaborators, don't extend them).

## The 23 GoF patterns

**Creational (5): how objects are made**

| Pattern | Intent |
|---------|--------|
| Factory Method | A method creates the object; subclasses choose which class |
| Abstract Factory | Create a whole family of matching objects |
| Builder | Assemble a complex object step by step, validate in `build()` |
| Prototype | Make new objects by copying an existing one |
| Singleton | Exactly one instance; usually better replaced by dependency injection |

**Structural (7): how objects fit together**

| Pattern | Intent |
|---------|--------|
| Adapter | Make one interface look like another the caller expects |
| Bridge | Split an abstraction from its implementation so each varies alone |
| Composite | Treat one object and a tree of objects the same way |
| Decorator | Add behaviour by wrapping an object with the same interface |
| Facade | One simple entry point in front of a messy subsystem |
| Flyweight | Share common state between many small objects to save memory |
| Proxy | A stand-in that controls access (lazy, remote, cached, checked) |

**Behavioral (11): how objects cooperate**

| Pattern | Intent |
|---------|--------|
| Chain of Responsibility | Pass a request along handlers until one handles it |
| Command | Turn a request into an object (queue, log, undo) |
| Interpreter | Define a small grammar and evaluate sentences of it (not taught in 201, which covers 22 patterns) |
| Iterator | Walk a collection without exposing its inside |
| Mediator | One object coordinates a group so they don't know each other |
| Memento | Save and restore an object's state without exposing it |
| Observer | Tell subscribers when something changes |
| State | Behaviour changes with the object's state, one class per state |
| Strategy | Swap an algorithm behind one interface |
| Template Method | Fix the steps of an algorithm; let subclasses fill in some |
| Visitor | Add operations to a class family without editing the classes |

## Application-level patterns (301)

| Pattern | Intent |
|---------|--------|
| Dependency injection, composition root | Create and connect objects in one place near startup |
| Repository, Unit of Work | Hide storage behind a collection-like interface; commit several changes together |
| Specification, Query Object | Name a reusable rule or query as an object |
| CQRS, Mediator | Separate commands (change) from queries (read), dispatch through one entry |
| Domain events, Outbox, Saga | Announce what happened; publish reliably from the database; coordinate a long process with compensations |

## Common mistakes

> - **Pattern first, problem second**: name the pain (a growing `if` chain, a hard-to-test dependency), then pick a pattern.
> - **Singleton as global state**: pass the one instance in (dependency injection) so tests can replace it.
> - **A subclass that removes a parent's ability** (`GiftCardPayment` with no `refund`): it breaks Liskov; split the interface instead.
> - **A fat interface** (`PhoneNotifier` forced to have `send_email`): apply interface segregation.
> - **`TypeError: ... missing 1 required positional argument: 'sender'`**: dependencies are passed in, so give the class its sender: `OrderService(SmsSender())`.

**Learn it:** [Why design matters](../../tutorials/patterns/101-zero-to-hero/phase-1-solid/01-why-design-matters.md), [Single responsibility](../../tutorials/patterns/101-zero-to-hero/phase-1-solid/02-single-responsibility.md), [Dependency inversion](../../tutorials/patterns/101-zero-to-hero/phase-1-solid/06-dependency-inversion.md), [Composition over inheritance](../../tutorials/patterns/101-zero-to-hero/phase-2-everyday-principles/08-composition-over-inheritance.md), [Factory method and abstract factory](../../tutorials/patterns/201-hero-to-super-hero/phase-1-creational/01-factory-method-and-abstract-factory.md), [Strategy and state](../../tutorials/patterns/201-hero-to-super-hero/phase-3-behavioral/08-strategy-and-state.md), [Choosing, combining, refactoring](../../tutorials/patterns/201-hero-to-super-hero/phase-4-choosing-patterns/12-choosing-combining-refactoring.md), [Repository and unit of work](../../tutorials/patterns/301-super-hero-to-legendary/phase-1-application-patterns/02-repository-and-unit-of-work.md). Terms: [Patterns glossary](../../tutorials/patterns/GLOSSARY.md), [201](../../tutorials/patterns/GLOSSARY-201.md), [301](../../tutorials/patterns/GLOSSARY-301.md).

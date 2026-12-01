# Learning path: Design (Patterns and System Architecture)

Goal: learn to design software well, at two scales. **Design Patterns and SOLID** is about the inside of a program: classes, responsibilities and dependencies. **System Architecture** is about the whole system: boxes, arrows, data, decisions and trade-offs. Take them in the alternating order below, or read one track alone. Tick each box as you finish.

Time (first-timer estimate, summed from the front-matter times of the lessons): 60 lessons, about 64 hours. Design Patterns: 31 lessons, about 29 hours (101: 6 h 15 min, 201: 11 h 40 min, 301: 11 h 25 min). These times are for **one** language; following both Python and C# takes roughly 50 to 60 percent longer. System Architecture: 29 lessons, about 35 hours (101: 9 h 30 min, 201: 12 h 20 min, 301: 13 h 15 min). The practice capstones are separate sprints.

Lessons carry a draft notice (written, not yet run); see [START-HERE](../START-HERE.md#how-to-read-the-draft-notice) and [VERIFIED](../VERIFIED.md). System Architecture needs no programming language and no install except a browser and a text editor. Design Patterns needs a little Python or C# (you choose one): see [SETUP](../SETUP.md).

## Step 1: System Architecture 101

- [ ] [01 What architecture is and why diagrams](../../tutorials/architecture/101-zero-to-hero/phase-1-thinking-in-systems/01-what-architecture-is.md)
- [ ] [02 Client, server and the request journey](../../tutorials/architecture/101-zero-to-hero/phase-1-thinking-in-systems/02-client-server-request-journey.md)
- [ ] [03 Layers and responsibilities](../../tutorials/architecture/101-zero-to-hero/phase-1-thinking-in-systems/03-layers-and-responsibilities.md)
- [ ] [04 Data and storage](../../tutorials/architecture/101-zero-to-hero/phase-1-thinking-in-systems/04-data-and-storage.md)
- [ ] [05 Mermaid in depth](../../tutorials/architecture/101-zero-to-hero/phase-2-diagram-toolkit/05-mermaid-in-depth.md)
- [ ] [06 The C4 model: context and containers](../../tutorials/architecture/101-zero-to-hero/phase-2-diagram-toolkit/06-c4-context-and-containers.md)
- [ ] [07 draw.io: editable diagrams](../../tutorials/architecture/101-zero-to-hero/phase-2-diagram-toolkit/07-drawio-editable-diagrams.md)
- [ ] [08 Architecture decision records](../../tutorials/architecture/101-zero-to-hero/phase-3-documenting-decisions/08-architecture-decision-records.md)
- [ ] [09 Quality attributes and trade-offs](../../tutorials/architecture/101-zero-to-hero/phase-3-documenting-decisions/09-quality-attributes-and-trade-offs.md)
- [ ] [10 Project: document a system end to end](../../tutorials/architecture/101-zero-to-hero/phase-3-documenting-decisions/10-document-a-system.md)

## Step 2: Design Patterns and SOLID 101 (Python or C#)

Every lesson shows both languages. You only need one. Recommended before: Python 101 lessons 06 to 11 or C# 101 lessons 06 to 10 (see the [backend path](backend.md)).

- [ ] [01 Why design matters](../../tutorials/patterns/101-zero-to-hero/phase-1-solid/01-why-design-matters.md)
- [ ] [02 Single Responsibility](../../tutorials/patterns/101-zero-to-hero/phase-1-solid/02-single-responsibility.md)
- [ ] [03 Open/Closed](../../tutorials/patterns/101-zero-to-hero/phase-1-solid/03-open-closed.md)
- [ ] [04 Liskov Substitution](../../tutorials/patterns/101-zero-to-hero/phase-1-solid/04-liskov-substitution.md)
- [ ] [05 Interface Segregation](../../tutorials/patterns/101-zero-to-hero/phase-1-solid/05-interface-segregation.md)
- [ ] [06 Dependency Inversion and injection by hand](../../tutorials/patterns/101-zero-to-hero/phase-1-solid/06-dependency-inversion.md)
- [ ] [07 DRY, KISS and YAGNI](../../tutorials/patterns/101-zero-to-hero/phase-2-everyday-principles/07-dry-kiss-yagni.md)
- [ ] [08 Composition over inheritance](../../tutorials/patterns/101-zero-to-hero/phase-2-everyday-principles/08-composition-over-inheritance.md)
- [ ] [09 Reading and drawing class diagrams, and a mixed review](../../tutorials/patterns/101-zero-to-hero/phase-2-everyday-principles/09-class-diagrams-and-review.md)

## Step 3: System Architecture 201

- [ ] [01 Sequence diagrams for real flows](../../tutorials/architecture/201-hero-to-super-hero/phase-1-diagram-depth/01-sequence-diagrams-real-flows.md)
- [ ] [02 ER and data-flow diagrams](../../tutorials/architecture/201-hero-to-super-hero/phase-1-diagram-depth/02-er-and-data-flow-diagrams.md)
- [ ] [03 Deployment and network diagrams in draw.io](../../tutorials/architecture/201-hero-to-super-hero/phase-1-diagram-depth/03-deployment-and-network-diagrams.md)
- [ ] [04 REST, events or gRPC: when each](../../tutorials/architecture/201-hero-to-super-hero/phase-2-design-choices/04-rest-events-grpc.md)
- [ ] [05 Caching and CDNs](../../tutorials/architecture/201-hero-to-super-hero/phase-2-design-choices/05-caching-and-cdns.md)
- [ ] [06 Queues, streams and async work](../../tutorials/architecture/201-hero-to-super-hero/phase-2-design-choices/06-queues-streams-async-work.md)
- [ ] [07 Authentication and authorisation architecture](../../tutorials/architecture/201-hero-to-super-hero/phase-2-design-choices/07-authn-authz-architecture.md)
- [ ] [08 arc42 and architecture documentation as code](../../tutorials/architecture/201-hero-to-super-hero/phase-3-documenting-and-reviewing/08-arc42-docs-as-code.md)
- [ ] [09 Quality scenarios and risk analysis (ATAM-lite)](../../tutorials/architecture/201-hero-to-super-hero/phase-3-documenting-and-reviewing/09-quality-scenarios-and-risks.md)
- [ ] [10 Project: an architecture package for a system](../../tutorials/architecture/201-hero-to-super-hero/phase-3-documenting-and-reviewing/10-project-architecture-package.md)

## Step 4: Design Patterns 201

- [ ] [01 Factory Method and Abstract Factory](../../tutorials/patterns/201-hero-to-super-hero/phase-1-creational/01-factory-method-and-abstract-factory.md)
- [ ] [02 Builder and Prototype](../../tutorials/patterns/201-hero-to-super-hero/phase-1-creational/02-builder-and-prototype.md)
- [ ] [03 Singleton and why dependency injection is usually better](../../tutorials/patterns/201-hero-to-super-hero/phase-1-creational/03-singleton-and-dependency-injection.md)
- [ ] [04 Adapter and Facade](../../tutorials/patterns/201-hero-to-super-hero/phase-2-structural/04-adapter-and-facade.md)
- [ ] [05 Decorator and Proxy](../../tutorials/patterns/201-hero-to-super-hero/phase-2-structural/05-decorator-and-proxy.md)
- [ ] [06 Composite and Flyweight](../../tutorials/patterns/201-hero-to-super-hero/phase-2-structural/06-composite-and-flyweight.md)
- [ ] [07 Bridge](../../tutorials/patterns/201-hero-to-super-hero/phase-2-structural/07-bridge.md)
- [ ] [08 Strategy and State](../../tutorials/patterns/201-hero-to-super-hero/phase-3-behavioral/08-strategy-and-state.md)
- [ ] [09 Observer and Mediator](../../tutorials/patterns/201-hero-to-super-hero/phase-3-behavioral/09-observer-and-mediator.md)
- [ ] [10 Command and Memento](../../tutorials/patterns/201-hero-to-super-hero/phase-3-behavioral/10-command-and-memento.md)
- [ ] [11 Iterator, Template Method, Visitor and Chain of Responsibility](../../tutorials/patterns/201-hero-to-super-hero/phase-3-behavioral/11-iterator-template-method-visitor-chain.md)
- [ ] [12 Choosing, combining and refactoring toward patterns](../../tutorials/patterns/201-hero-to-super-hero/phase-4-choosing-patterns/12-choosing-combining-refactoring.md)

## Step 5: System Architecture 301

- [ ] [01 Scaling from one server to millions](../../tutorials/architecture/301-super-hero-to-legendary/phase-1-scale/01-scaling-to-millions.md)
- [ ] [02 Consistency, availability and the CAP and PACELC trade-offs](../../tutorials/architecture/301-super-hero-to-legendary/phase-1-scale/02-consistency-cap-pacelc.md)
- [ ] [03 Event-driven architecture, outbox and saga at design level](../../tutorials/architecture/301-super-hero-to-legendary/phase-1-scale/03-events-outbox-saga.md)
- [ ] [04 Failure modes, timeouts, retries, bulkheads and graceful degradation](../../tutorials/architecture/301-super-hero-to-legendary/phase-2-resilience-and-operations/04-failure-modes-resilience.md)
- [ ] [05 Observability and SLOs: golden signals and error budgets](../../tutorials/architecture/301-super-hero-to-legendary/phase-2-resilience-and-operations/05-observability-slos.md)
- [ ] [06 Security architecture: zero trust, STRIDE, secrets and tenant isolation](../../tutorials/architecture/301-super-hero-to-legendary/phase-2-resilience-and-operations/06-security-architecture.md)
- [ ] [07 Monolith, modular monolith and microservices: decision and migration](../../tutorials/architecture/301-super-hero-to-legendary/phase-3-evolution/07-monolith-to-microservices.md)
- [ ] [08 Cost, capacity and performance modelling](../../tutorials/architecture/301-super-hero-to-legendary/phase-3-evolution/08-cost-capacity-performance.md)
- [ ] [09 Capstone review: critique the platform and P07 designs](../../tutorials/architecture/301-super-hero-to-legendary/phase-3-evolution/09-capstone-review.md)

## Step 6: Design Patterns 301

- [ ] [01 Dependency injection containers and composition roots](../../tutorials/patterns/301-super-hero-to-legendary/phase-1-application-patterns/01-di-containers-and-composition-roots.md)
- [ ] [02 Repository and Unit of Work (and when an ORM already is one)](../../tutorials/patterns/301-super-hero-to-legendary/phase-1-application-patterns/02-repository-and-unit-of-work.md)
- [ ] [03 Specification and Query Object](../../tutorials/patterns/301-super-hero-to-legendary/phase-1-application-patterns/03-specification-and-query-object.md)
- [ ] [04 CQRS and the mediator in practice](../../tutorials/patterns/301-super-hero-to-legendary/phase-1-application-patterns/04-cqrs-and-the-mediator.md)
- [ ] [05 Domain events, outbox and saga (orchestration vs choreography)](../../tutorials/patterns/301-super-hero-to-legendary/phase-1-application-patterns/05-domain-events-outbox-and-saga.md)
- [ ] [06 Code smells catalog (bloaters, couplers, change preventers, dispensables)](../../tutorials/patterns/301-super-hero-to-legendary/phase-2-smells-and-refactoring/06-code-smells-catalog.md)
- [ ] [07 Refactoring moves with tests as a safety net](../../tutorials/patterns/301-super-hero-to-legendary/phase-2-smells-and-refactoring/07-refactoring-moves-with-tests.md)
- [ ] [08 Anti-patterns with before and after](../../tutorials/patterns/301-super-hero-to-legendary/phase-2-smells-and-refactoring/08-anti-patterns-before-and-after.md)
- [ ] [09 Choosing patterns: a decision framework and one realistic service](../../tutorials/patterns/301-super-hero-to-legendary/phase-3-judgement/09-choosing-patterns-in-one-service.md)
- [ ] [10 Architecture-level patterns and a design review](../../tutorials/patterns/301-super-hero-to-legendary/phase-3-judgement/10-architecture-level-patterns-and-design-review.md)

## Step 7: Practice capstones (design documents, no source code)

Each is a design document with a sprint plan, a rubric and stretch goals. You design and build it in your own stack. See the [practice capstones README](../../capstones/_practice/README.md) for how to use one. First read the [platform TDD](../../capstones/platform/TDD.md) as an example of a finished design document.

- [ ] [P01: Inventory and orders back office](../../capstones/_practice/P01-inventory-and-orders/TDD.md) (4 weeks, level 201): relational design and order lifecycle.
- [ ] [P05: Multi-tenant SaaS billing](../../capstones/_practice/P05-multi-tenant-saas-billing/TDD.md) (8 weeks, level 301): tenant isolation and idempotency.
- [ ] [P07: Event-driven order processing (microservices)](../../capstones/_practice/P07-event-driven-order-processing/TDD.md) (12 weeks, level 301): broker, outbox, saga and observability. System Architecture 301 lesson 09 critiques this design.

## Where to go next

- A capstone applies design in code: [capstones](../../capstones/README.md). Monolith and microservice capstones are planned for later.
- Data side: [data and DevOps path](data-and-devops.md).
- Identity side: [identity path](identity.md).

## Step (optional): see the trade-offs in running code

The same Tasks and Teams API, built two ways in C#. Do the monolith first, then the microservices version, and compare using the measurement plans in each README.

- [ ] [backend-monolith: a modular monolith](../../capstones/backend-monolith/README.md)
- [ ] [backend-microservices: gateway, broker, outbox and saga](../../capstones/backend-microservices/README.md)

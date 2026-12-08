# Learning path: Software Design (patterns and architecture)

Goal: learn to design software well, at two scales. The **code scale** is the inside of a program: classes, responsibilities and dependencies (SOLID, design patterns, smells and refactoring). The **system scale** is the whole system: boxes, arrows, data, decisions and trade-offs (diagrams, design choices, scale and resilience). Both are one track, [Software Design](../../tutorials/design/README.md), and the path below alternates between them. Tick each box as you finish.

Time (first-timer estimate, summed from the front-matter times of the lessons): 60 lessons, about 64 hours (101: 19 lessons, about 15.5 hours; 201: 22 lessons, about 24 hours; 301: 19 lessons, about 24.5 hours). These times are for **one** language in the code lessons; following both Python and C# takes roughly 50 to 60 percent longer. The practice capstones are separate sprints.

Lessons carry a draft notice (written, not yet run); see [START-HERE](../START-HERE.md#how-to-read-the-draft-notice) and [VERIFIED](../VERIFIED.md). The system-scale lessons need no programming language and no install except a browser and a text editor. The code-scale lessons need a little Python or C# (you choose one): see [SETUP](../SETUP.md).

## Step 1: Design 101, thinking in systems and diagrams (no coding)

- [ ] [01 What architecture is and why diagrams](../../tutorials/design/101-zero-to-hero/phase-1-thinking-in-systems/01-what-architecture-is.md)
- [ ] [02 Client, server and the request journey](../../tutorials/design/101-zero-to-hero/phase-1-thinking-in-systems/02-client-server-request-journey.md)
- [ ] [03 Layers and responsibilities](../../tutorials/design/101-zero-to-hero/phase-1-thinking-in-systems/03-layers-and-responsibilities.md)
- [ ] [04 Data and storage](../../tutorials/design/101-zero-to-hero/phase-1-thinking-in-systems/04-data-and-storage.md)
- [ ] [05 Mermaid in depth](../../tutorials/design/101-zero-to-hero/phase-2-diagram-toolkit/05-mermaid-in-depth.md)
- [ ] [06 The C4 model: context and containers](../../tutorials/design/101-zero-to-hero/phase-2-diagram-toolkit/06-c4-context-and-containers.md)
- [ ] [07 draw.io: editable diagrams](../../tutorials/design/101-zero-to-hero/phase-2-diagram-toolkit/07-drawio-editable-diagrams.md)

## Step 2: Design 101, SOLID and everyday principles (Python or C#)

Every code lesson shows both languages. You only need one. Recommended before: Python 101 lessons 06 to 11 or C# 101 lessons 06 to 10 (see the [backend path](backend.md)).

- [ ] [08 Why design matters](../../tutorials/design/101-zero-to-hero/phase-3-solid/08-why-design-matters.md)
- [ ] [09 Single Responsibility](../../tutorials/design/101-zero-to-hero/phase-3-solid/09-single-responsibility.md)
- [ ] [10 Open/Closed](../../tutorials/design/101-zero-to-hero/phase-3-solid/10-open-closed.md)
- [ ] [11 Liskov Substitution](../../tutorials/design/101-zero-to-hero/phase-3-solid/11-liskov-substitution.md)
- [ ] [12 Interface Segregation](../../tutorials/design/101-zero-to-hero/phase-3-solid/12-interface-segregation.md)
- [ ] [13 Dependency Inversion and injection by hand](../../tutorials/design/101-zero-to-hero/phase-3-solid/13-dependency-inversion.md)
- [ ] [14 DRY, KISS and YAGNI](../../tutorials/design/101-zero-to-hero/phase-4-everyday-principles/14-dry-kiss-yagni.md)
- [ ] [15 Composition over inheritance](../../tutorials/design/101-zero-to-hero/phase-4-everyday-principles/15-composition-over-inheritance.md)
- [ ] [16 Reading and drawing class diagrams, and a mixed review](../../tutorials/design/101-zero-to-hero/phase-4-everyday-principles/16-class-diagrams-and-review.md)

## Step 3: Design 101, documenting decisions (no coding)

- [ ] [17 Architecture decision records](../../tutorials/design/101-zero-to-hero/phase-5-documenting-decisions/17-architecture-decision-records.md)
- [ ] [18 Quality attributes and trade-offs](../../tutorials/design/101-zero-to-hero/phase-5-documenting-decisions/18-quality-attributes-and-trade-offs.md)
- [ ] [19 Project: document a system end to end](../../tutorials/design/101-zero-to-hero/phase-5-documenting-decisions/19-document-a-system.md)

## Step 4: Design 201, design patterns (Python or C#)

- [ ] [01 Factory Method and Abstract Factory](../../tutorials/design/201-hero-to-super-hero/phase-1-creational/01-factory-method-and-abstract-factory.md)
- [ ] [02 Builder and Prototype](../../tutorials/design/201-hero-to-super-hero/phase-1-creational/02-builder-and-prototype.md)
- [ ] [03 Singleton and why dependency injection is usually better](../../tutorials/design/201-hero-to-super-hero/phase-1-creational/03-singleton-and-dependency-injection.md)
- [ ] [04 Adapter and Facade](../../tutorials/design/201-hero-to-super-hero/phase-2-structural/04-adapter-and-facade.md)
- [ ] [05 Decorator and Proxy](../../tutorials/design/201-hero-to-super-hero/phase-2-structural/05-decorator-and-proxy.md)
- [ ] [06 Composite and Flyweight](../../tutorials/design/201-hero-to-super-hero/phase-2-structural/06-composite-and-flyweight.md)
- [ ] [07 Bridge](../../tutorials/design/201-hero-to-super-hero/phase-2-structural/07-bridge.md)
- [ ] [08 Strategy and State](../../tutorials/design/201-hero-to-super-hero/phase-3-behavioral/08-strategy-and-state.md)
- [ ] [09 Observer and Mediator](../../tutorials/design/201-hero-to-super-hero/phase-3-behavioral/09-observer-and-mediator.md)
- [ ] [10 Command and Memento](../../tutorials/design/201-hero-to-super-hero/phase-3-behavioral/10-command-and-memento.md)
- [ ] [11 Iterator, Template Method, Visitor and Chain of Responsibility](../../tutorials/design/201-hero-to-super-hero/phase-3-behavioral/11-iterator-template-method-visitor-chain.md)
- [ ] [12 Choosing, combining and refactoring toward patterns](../../tutorials/design/201-hero-to-super-hero/phase-4-choosing-patterns/12-choosing-combining-refactoring.md)

## Step 5: Design 201, diagrams, design choices and documentation (no coding)

- [ ] [13 Sequence diagrams for real flows](../../tutorials/design/201-hero-to-super-hero/phase-5-diagram-depth/13-sequence-diagrams-real-flows.md)
- [ ] [14 ER and data-flow diagrams](../../tutorials/design/201-hero-to-super-hero/phase-5-diagram-depth/14-er-and-data-flow-diagrams.md)
- [ ] [15 Deployment and network diagrams in draw.io](../../tutorials/design/201-hero-to-super-hero/phase-5-diagram-depth/15-deployment-and-network-diagrams.md)
- [ ] [16 REST, events or gRPC: when each](../../tutorials/design/201-hero-to-super-hero/phase-6-design-choices/16-rest-events-grpc.md)
- [ ] [17 Caching and CDNs](../../tutorials/design/201-hero-to-super-hero/phase-6-design-choices/17-caching-and-cdns.md)
- [ ] [18 Queues, streams and async work](../../tutorials/design/201-hero-to-super-hero/phase-6-design-choices/18-queues-streams-async-work.md)
- [ ] [19 Authentication and authorisation architecture](../../tutorials/design/201-hero-to-super-hero/phase-6-design-choices/19-authn-authz-architecture.md)
- [ ] [20 arc42 and architecture documentation as code](../../tutorials/design/201-hero-to-super-hero/phase-7-documenting-and-reviewing/20-arc42-docs-as-code.md)
- [ ] [21 Quality scenarios and risk analysis (ATAM-lite)](../../tutorials/design/201-hero-to-super-hero/phase-7-documenting-and-reviewing/21-quality-scenarios-and-risks.md)
- [ ] [22 Project: an architecture package for a system](../../tutorials/design/201-hero-to-super-hero/phase-7-documenting-and-reviewing/22-project-architecture-package.md)

## Step 6: Design 301, application patterns, smells and judgement (Python or C#)

- [ ] [01 Dependency injection containers and composition roots](../../tutorials/design/301-super-hero-to-legendary/phase-1-application-patterns/01-di-containers-and-composition-roots.md)
- [ ] [02 Repository and Unit of Work (and when an ORM already is one)](../../tutorials/design/301-super-hero-to-legendary/phase-1-application-patterns/02-repository-and-unit-of-work.md)
- [ ] [03 Specification and Query Object](../../tutorials/design/301-super-hero-to-legendary/phase-1-application-patterns/03-specification-and-query-object.md)
- [ ] [04 CQRS and the mediator in practice](../../tutorials/design/301-super-hero-to-legendary/phase-1-application-patterns/04-cqrs-and-the-mediator.md)
- [ ] [05 Domain events, outbox and saga (orchestration vs choreography)](../../tutorials/design/301-super-hero-to-legendary/phase-1-application-patterns/05-domain-events-outbox-and-saga.md)
- [ ] [06 Code smells catalog (bloaters, couplers, change preventers, dispensables)](../../tutorials/design/301-super-hero-to-legendary/phase-2-smells-and-refactoring/06-code-smells-catalog.md)
- [ ] [07 Refactoring moves with tests as a safety net](../../tutorials/design/301-super-hero-to-legendary/phase-2-smells-and-refactoring/07-refactoring-moves-with-tests.md)
- [ ] [08 Anti-patterns with before and after](../../tutorials/design/301-super-hero-to-legendary/phase-2-smells-and-refactoring/08-anti-patterns-before-and-after.md)
- [ ] [09 Choosing patterns: a decision framework and one realistic service](../../tutorials/design/301-super-hero-to-legendary/phase-3-judgement/09-choosing-patterns-in-one-service.md)
- [ ] [10 Architecture-level patterns and a design review](../../tutorials/design/301-super-hero-to-legendary/phase-3-judgement/10-architecture-level-patterns-and-design-review.md)

## Step 7: Design 301, scale, resilience and evolution (no coding)

- [ ] [11 Scaling from one server to millions](../../tutorials/design/301-super-hero-to-legendary/phase-4-scale/11-scaling-to-millions.md)
- [ ] [12 Consistency, availability and the CAP and PACELC trade-offs](../../tutorials/design/301-super-hero-to-legendary/phase-4-scale/12-consistency-cap-pacelc.md)
- [ ] [13 Event-driven architecture, outbox and saga at design level](../../tutorials/design/301-super-hero-to-legendary/phase-4-scale/13-events-outbox-saga.md)
- [ ] [14 Failure modes, timeouts, retries, bulkheads and graceful degradation](../../tutorials/design/301-super-hero-to-legendary/phase-5-resilience-and-operations/14-failure-modes-resilience.md)
- [ ] [15 Observability and SLOs: golden signals and error budgets](../../tutorials/design/301-super-hero-to-legendary/phase-5-resilience-and-operations/15-observability-slos.md)
- [ ] [16 Security architecture: zero trust, STRIDE, secrets and tenant isolation](../../tutorials/design/301-super-hero-to-legendary/phase-5-resilience-and-operations/16-security-architecture.md)
- [ ] [17 Monolith, modular monolith and microservices: decision and migration](../../tutorials/design/301-super-hero-to-legendary/phase-6-evolution/17-monolith-to-microservices.md)
- [ ] [18 Cost, capacity and performance modelling](../../tutorials/design/301-super-hero-to-legendary/phase-6-evolution/18-cost-capacity-performance.md)
- [ ] [19 Capstone review: critique the platform and P07 designs](../../tutorials/design/301-super-hero-to-legendary/phase-6-evolution/19-capstone-review.md)

## Step 8: Practice capstones (design documents, no source code)

Each is a design document with a sprint plan, a rubric and stretch goals. You design and build it in your own stack. See the [practice capstones README](../../capstones/_practice/README.md) for how to use one. First read the [platform TDD](../../capstones/platform/TDD.md) as an example of a finished design document.

- [ ] [P01: Inventory and orders back office](../../capstones/_practice/P01-inventory-and-orders/TDD.md) (4 weeks, level 201): relational design and order lifecycle.
- [ ] [P05: Multi-tenant SaaS billing](../../capstones/_practice/P05-multi-tenant-saas-billing/TDD.md) (8 weeks, level 301): tenant isolation and idempotency.
- [ ] [P07: Event-driven order processing (microservices)](../../capstones/_practice/P07-event-driven-order-processing/TDD.md) (12 weeks, level 301): broker, outbox, saga and observability. Design 301 lesson 19 critiques this design.

## Where to go next

- A capstone applies design in code: [capstones](../../capstones/README.md). The optional step below compares the monolith and microservice capstones.
- Data side: [data and DevOps path](data-and-devops.md).
- Identity side: [identity path](identity.md).

## Step 9 (optional): see the trade-offs in running code

The same Tasks and Teams API, built two ways in C#. Do the monolith first, then the microservices version, and compare using the measurement plans in each README.

- [ ] [backend-monolith: a modular monolith](../../capstones/backend-monolith/README.md)
- [ ] [backend-microservices: gateway, broker, outbox and saga](../../capstones/backend-microservices/README.md)

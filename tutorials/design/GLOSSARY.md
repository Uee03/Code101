# Software Design glossary (level 101)

Plain-language definitions for Software Design 101. Lesson links point to the first introduction. Code and principles terms come first (lessons 08 to 16, with the Mermaid and class-diagram terms in the architecture table below); architecture terms follow (lessons 01 to 07 and 17 to 19).

| Term | Meaning | Lesson |
|---|---|---|
| Design | Arranging code so that changing one thing does not break others. | [08](101-zero-to-hero/phase-3-solid/08-why-design-matters.md) |
| Cohesion | How closely the parts inside one unit (function or class) belong together. High is good. | [08](101-zero-to-hero/phase-3-solid/08-why-design-matters.md) |
| Coupling | How much one unit depends on the details of another. Low is good. | [08](101-zero-to-hero/phase-3-solid/08-why-design-matters.md) |
| Code smell | A pattern in code that is not a bug but hints at a design problem. | [08](101-zero-to-hero/phase-3-solid/08-why-design-matters.md) |
| Long function | A smell: one function that does several jobs. | [08](101-zero-to-hero/phase-3-solid/08-why-design-matters.md) |
| Magic number | A bare number in code whose meaning is not named. | [08](101-zero-to-hero/phase-3-solid/08-why-design-matters.md) |
| Duplicated code | A smell: the same knowledge written in more than one place. | [08](101-zero-to-hero/phase-3-solid/08-why-design-matters.md) |
| Refactoring | Changing the structure of code without changing what it does; unchanged output is the proof. | [08](101-zero-to-hero/phase-3-solid/08-why-design-matters.md) |
| Terminal / prompt / command | A window for typing commands / the text before your cursor (do not type it) / an instruction you submit with Enter. | [08](101-zero-to-hero/phase-3-solid/08-why-design-matters.md) |
| Tuple | A small fixed group of values, such as `(name, price in cents, quantity)`. | [08](101-zero-to-hero/phase-3-solid/08-why-design-matters.md) |
| Alias (C# `using Item = ...`) | A short nickname for a longer type. | [08](101-zero-to-hero/phase-3-solid/08-why-design-matters.md) |
| Namespace (C#) | A named group of types; `Before` and `After` keep two designs apart in one project. | [08](101-zero-to-hero/phase-3-solid/08-why-design-matters.md) |
| SOLID | Five principles: Single responsibility, Open/closed, Liskov substitution, Interface segregation, Dependency inversion. | [09](101-zero-to-hero/phase-3-solid/09-single-responsibility.md) |
| Single Responsibility Principle (SRP) | A class should have only one reason to change. | [09](101-zero-to-hero/phase-3-solid/09-single-responsibility.md) |
| Reason to change | A person or need that could ask for a change to a class (finance, design, storage, support). | [09](101-zero-to-hero/phase-3-solid/09-single-responsibility.md) |
| Attribute | A value stored on an object. | [09](101-zero-to-hero/phase-3-solid/09-single-responsibility.md) |
| Method | A function that belongs to a class. | [09](101-zero-to-hero/phase-3-solid/09-single-responsibility.md) |
| Property (C#) | An attribute that can be read from outside but is set only inside the class, such as `{ get; }`. | [09](101-zero-to-hero/phase-3-solid/09-single-responsibility.md) |
| Open/Closed Principle (OCP) | Code should be open for extension and closed for modification: add behaviour without editing code that works. | [10](101-zero-to-hero/phase-3-solid/10-open-closed.md) |
| Interface | A list of methods a class promises to have; it says what, not how. | [10](101-zero-to-hero/phase-3-solid/10-open-closed.md) |
| Implement | To keep an interface's promise by providing every listed method. | [10](101-zero-to-hero/phase-3-solid/10-open-closed.md) |
| Abstract base class (Python `ABC`) | A class that cannot be used directly and marks methods every subclass must provide. | [10](101-zero-to-hero/phase-3-solid/10-open-closed.md) |
| Polymorphism | Calling the same method on different objects, each doing its own thing. | [10](101-zero-to-hero/phase-3-solid/10-open-closed.md) |
| Dictionary | A collection that maps a key to a value; used here to replace an `if / elif` chain. | [10](101-zero-to-hero/phase-3-solid/10-open-closed.md) |
| Liskov Substitution Principle (LSP) | Wherever code accepts a parent type it must keep working with any child type. | [11](101-zero-to-hero/phase-3-solid/11-liskov-substitution.md) |
| Parent type / child type | A type another type is built from / a type that inherits from it. | [11](101-zero-to-hero/phase-3-solid/11-liskov-substitution.md) |
| Exception | The way a language stops normal flow when something goes wrong (`raise` / `throw`, `try` with `except` / `catch`). | [11](101-zero-to-hero/phase-3-solid/11-liskov-substitution.md) |
| Type hint | A note about the type a value should have, such as `payment: Refundable`; ignored by Python at run time, used by editors and checkers. | [11](101-zero-to-hero/phase-3-solid/11-liskov-substitution.md) |
| Interface Segregation Principle (ISP) | No class should be forced to depend on methods it does not use; prefer several small interfaces. | [12](101-zero-to-hero/phase-3-solid/12-interface-segregation.md) |
| Fat interface | An interface that lists many unrelated methods. | [12](101-zero-to-hero/phase-3-solid/12-interface-segregation.md) |
| Client (of an interface) | The code that uses the interface. | [12](101-zero-to-hero/phase-3-solid/12-interface-segregation.md) |
| Stub | A method that exists only to satisfy an interface and does nothing real. | [12](101-zero-to-hero/phase-3-solid/12-interface-segregation.md) |
| Role | One thing a class can do for a client; one small interface per role. | [12](101-zero-to-hero/phase-3-solid/12-interface-segregation.md) |
| Dependency | Anything a class needs to do its job: another class, a clock, a file, a network connection. | [13](101-zero-to-hero/phase-3-solid/13-dependency-inversion.md) |
| Dependency Inversion Principle (DIP) | High-level code should not depend on low-level details; both depend on abstractions. | [13](101-zero-to-hero/phase-3-solid/13-dependency-inversion.md) |
| Dependency injection (DI) | Passing a class its dependencies from outside instead of letting it create them. | [13](101-zero-to-hero/phase-3-solid/13-dependency-inversion.md) |
| Constructor | The method that runs when an object is created (`__init__` in Python). | [13](101-zero-to-hero/phase-3-solid/13-dependency-inversion.md) |
| Constructor injection | Handing dependencies to the constructor. | [13](101-zero-to-hero/phase-3-solid/13-dependency-inversion.md) |
| Fake | A simple stand-in object used in a check instead of the real thing; it records what it received. | [13](101-zero-to-hero/phase-3-solid/13-dependency-inversion.md) |
| Composition root | The one place near the start of the program that creates objects and connects them. | [13](101-zero-to-hero/phase-3-solid/13-dependency-inversion.md) |
| DI container | A tool that does the wiring of dependencies automatically; not used at this level. | [13](101-zero-to-hero/phase-3-solid/13-dependency-inversion.md) |
| DRY | Don't Repeat Yourself: every piece of knowledge has one home. | [14](101-zero-to-hero/phase-4-everyday-principles/14-dry-kiss-yagni.md) |
| KISS | Keep It Simple: choose the plainest code that does the job. | [14](101-zero-to-hero/phase-4-everyday-principles/14-dry-kiss-yagni.md) |
| YAGNI | You Aren't Gonna Need It: do not build features before you need them. | [14](101-zero-to-hero/phase-4-everyday-principles/14-dry-kiss-yagni.md) |
| Accidental duplication | Two pieces of code that look alike today but change for different reasons; do not merge them. | [14](101-zero-to-hero/phase-4-everyday-principles/14-dry-kiss-yagni.md) |
| Rule of three | Write it, copy it once, extract it the third time. | [14](101-zero-to-hero/phase-4-everyday-principles/14-dry-kiss-yagni.md) |
| Lambda | A tiny nameless function written inline. | [14](101-zero-to-hero/phase-4-everyday-principles/14-dry-kiss-yagni.md) |
| Inheritance (is a) | A class gets behaviour by being a kind of another class. | [15](101-zero-to-hero/phase-4-everyday-principles/15-composition-over-inheritance.md) |
| Composition (has a) | A class gets behaviour by holding other objects and asking them to do the work. | [15](101-zero-to-hero/phase-4-everyday-principles/15-composition-over-inheritance.md) |
| Strategy pattern | Swapping an interchangeable part at run time; named here, taught in level 201. | [15](101-zero-to-hero/phase-4-everyday-principles/15-composition-over-inheritance.md) |
| Association / dependency / aggregation / composition / realization arrows | `-->` uses, `..>` uses briefly, `o--` has (can live apart), `*--` owns, `<\|..` implements. | [16](101-zero-to-hero/phase-4-everyday-principles/16-class-diagrams-and-review.md) |

## Architecture terms
Terms from the architecture lessons. The lesson column is the lesson number in this level.

| Term | Plain meaning | First lesson |
|---|---|---|
| Architecture | Important arrangement of parts, responsibilities, relationships and the decisions behind them. | 01 |
| System | Cooperating parts considered together for a stated purpose. | 01 |
| Diagram | Selective picture answering a stated question. | 01 |
| Reader or audience | The people whose question the document should answer. | 01 |
| Scope | What a view includes and excludes. | 01 |
| Responsibility | A part's job. | 01 |
| Relationship | How two parts interact. | 01 |
| Flowchart | Shapes and connections showing structure or steps. | 01 |
| Node | A named shape in a flowchart. | 01 |
| Edge | A line or arrow connecting nodes. | 01 |
| Identifier | A source name used to refer to a node or other element. | 01 |
| Label | Visible text naming a shape or relationship. | 01 |
| Mermaid | A diagram notation that turns small text descriptions into pictures. | 01 |
| .mmd | File extension used here for raw Mermaid source, without Markdown fences. | 01 |
| File / folder | A saved unit of content / a grouping of files. | 01 |
| Editor / browser | A tool for changing saved text / an app for viewing websites. | 01 |
| UTF-8 | A text encoding that represents international characters. | 01 |
| Markdown / .md | Plain text with lightweight formatting markers / its usual file extension. | 01 |
| Fence | Opening or closing line of backticks around a Markdown block. | 01 |
| Preview | The displayed picture or formatted view derived from source. | 01 |
| Client | Program making a request to another program. | 02 |
| Server | Program answering requests. | 02 |
| Request / response | Message asking for work / its reply. | 02 |
| Sequence diagram | Participants across the top and messages in order down the page. | 02 |
| Participant / actor | A role or program in an interaction / the notation used for the human here. | 02 |
| HTTP | Hypertext Transfer Protocol, web request-and-response rules. | 02 |
| HTTPS | HTTP protected by encryption in transit; not a substitute for access checks. | 02 |
| GET / 200 OK | A request to retrieve a resource / an HTTP success status. | 02 |
| Scenario / happy path | One concrete interaction / a successful scenario. | 02 |
| Layer | A logical grouping of related responsibilities. | 03 |
| Presentation layer | Accepts user input and displays results. | 03 |
| Application layer | Coordinates work and applies use-case rules. | 03 |
| Data layer | Reads and saves records. | 03 |
| Logical view | Groups parts by responsibility, regardless of machines. | 03 |
| Deployment view | Shows where programs run. | 03 |
| Database | Organised records with facilities for stored relationships and rules. | 04 |
| Cache | Replaceable stored copy used to reuse earlier results. | 04 |
| Source of truth | Authoritative place to resolve conflicting copies. | 04 |
| Record / entity | One stored instance / a kind of thing represented by records. | 04 |
| ER diagram | Entity relationship diagram, showing related kinds of stored facts. | 04 |
| Primary key (PK) | Value uniquely identifying a record. | 04 |
| Foreign key (FK) | Reference to another record's key. | 04 |
| Cardinality / multiplicity | How many instances can take part in a relationship. | 04 / 05 |
| int / string | A whole-number type / a text type. | 04 |
| API | Application programming interface: an agreed way for programs to request work. | 05 |
| Web client / backend | Browser-facing presentation app / request-handling program behind its interface. | 05 |
| Token | Credential a client presents to a service; never put real ones in diagrams. | 05 |
| Technical design document (TDD) | Written account of a system design; here the platform's TDD.md. | 05 |
| Contract | Agreed description of interactions between programs. | 05 |
| Class diagram | Types of things, their properties and relationships. | 05 |
| Association | A relationship between concepts; not automatically inheritance. | 05 |
| UML | Unified Modeling Language, a family of modelling notations. | 05 |
| UUID | Universally unique identifier, used for platform record ids. | 05 |
| State / transition | Named condition / move between conditions in a stated workflow. | 05 |
| State diagram | View of one item's states and transitions over time. | 05 |
| Rendering | Turning diagram source into a picture. | 05 |
| C4 | Context, Containers, Components, Code: architecture zoom levels. | 06 |
| System boundary | Which responsibilities are inside the system being described. | 06 |
| Context diagram | One system, its people and directly connected neighbouring systems. | 06 |
| Container diagram | Main applications and data stores inside a system boundary. | 06 |
| C4 container | An application or data store, not necessarily a Docker container. | 06 |
| Docker container | A runtime packaging mechanism, different from C4 terminology. | 06 |
| Keycloak | The platform identity service, handling sign-in and token issuance. | 06 |
| PostgreSQL / Postgres | Relational database used by the platform. | 06 |
| SQL | Structured Query Language, used to read and change relational data. | 06 |
| JSON | JavaScript Object Notation, a text format for exchanged data. | 06 |
| OIDC | OpenID Connect, a sign-in standard. | 06 |
| PKCE | Proof Key for Code Exchange, binding an interactive sign-in exchange to its initiating client. | 06 |
| Public signing key | Public key used to verify a signature, not a private signing credential. | 06 |
| draw.io / diagrams.net | Diagram editor supporting editable .drawio files; available as a VS Code extension, a desktop app and a web editor. | 07 |
| VS Code extension | An add-on that gives VS Code a feature; `hediet.vscode-drawio` opens `.drawio` files. | 07 |
| Canvas / shape / connector | The drawing area / a box or figure on it / a line or arrow joined to two shapes. | 07 |
| Format panel | The side panel of draw.io showing options for the selected shape or connector. | 07 |
| Compressed (draw.io) | A save option that stores the diagram as an unreadable block; keep it off so the XML stays readable. | 07 |
| XML | Extensible Markup Language, structured text with elements and attributes. | 07 |
| Element / attribute | A named XML part / a named value attached to an element. | 07 |
| PNG | A common image-file format; an ordinary screenshot does not retain editable diagram shapes. | 07 |
| Cell / vertex / geometry | A drawing element / a shape / its position and size information. | 07 |
| ADR | Architecture decision record: one choice and its reasons, alternatives and consequences. | 17 |
| Context / options / consequences | Situation / alternatives / benefits and costs of a decision. | 17 |
| Status | Whether a decision is proposed, accepted or replaced. | 17 |
| Owner / review trigger | Responsible reviewer / observable reason to reconsider a decision. | 17 |
| Transaction | Changes grouped so they succeed together or not at all. | 17 |
| Constraint | Enforced data rule. | 17 |
| Migration | Controlled change to stored structure. | 17 |
| Stored function | Named work carried out in the database. | 17 |
| Authentication / authorization | Establishing identity / deciding what that identity may do. | 17 |
| OpenAPI | Format describing an HTTP API. | 17 |
| OpenAPI-first | Reviewing the agreed API description before implementing changes. | 17 |
| Superseded | Replaced by a later decision while preserving the original reasoning. | 17 |
| Quality attribute | Property describing how well a system serves a need. | 18 |
| Performance | How quickly work completes under stated load. | 18 |
| Security | Includes allowing access only to permitted people. | 18 |
| Availability | Successful service when needed under a stated measurement method. | 18 |
| Quality scenario | Situation with a checkable result. | 18 |
| Trade-off | Benefit accepted together with a cost elsewhere. | 18 |
| Weight / weighted total | Relative importance / sum of score-times-weight products. | 18 |
| Hard gate | Must-pass condition that a higher total cannot outweigh. | 18 |
| Millisecond (ms) / concurrent users | Thousandth of a second / users active at the same time. | 18 |
| Cache key | Identifier used to retrieve a cached result. | 18 |
| Invalidation / fallback | Removing or updating an obsolete copy / a safe alternative path on failure. | 18 |
| Review checklist | Concrete questions for checking agreement and reader understanding. | 19 |
| Trace | Following the same named idea across several views and decisions. | 19 |

## Small notation key
- Flowchart `LR`: left to right; `TD`: top to bottom; `-->`: directed relationship.
- Sequence `->>` and `-->>`: this track uses solid for actions/requests and dashed for replies; line appearance alone is not success or failure.
- ER `||`: exactly one; `o{`: zero or many, placed beside the many-side entity.
- Class `1` and `0..*`: one and zero-or-many.
- State `[*]`: initial marker in these examples.

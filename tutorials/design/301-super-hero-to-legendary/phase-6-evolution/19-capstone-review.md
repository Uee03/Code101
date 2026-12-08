---
track: design
level: 301
phase: 6
phase_name: evolution
lesson: 19
title: "Capstone review: critique the platform and P07 designs"
time: 120 min (two sittings, break after Step 5)
prerequisites: [design-301-11, design-301-12, design-301-13, design-301-14, design-301-15, design-301-16, design-301-17, design-301-18]
versions: { format: "Markdown review documents and a Mermaid flowchart; renderer-dependent" }
verified: 2026-12-06 on Windows 11 (run by the maintainer)
source: source/design/301-super-hero-to-legendary/phase-6-evolution/19-capstone-review/
assets: []
---

# 19. Capstone review: critique the platform and P07 designs


## What you will be able to do
By the end of this lesson you will be able to:
- Review a written design with a fixed template: scope, strengths, findings with evidence and severity, trade-off points and a verdict.
- Apply eight lenses (scale, consistency, events, failure, observability, security, evolution, cost) to a real design document.
- Write findings that are fair to the authors: tied to a document and a section, or turned into a question when the evidence is missing.

## Recap
1. From lesson 18: what is the first thing to check about a number in a design?
   <details><summary>Answer</summary>Whether it was measured, derived or assumed, and under which conditions.</details>
2. From lesson 17: what is the default structure when there is no evidence for splitting?
   <details><summary>Answer</summary>A modular monolith: one deployable, with modules that own their data.</details>
3. From lesson 15: why do labels with unbounded values break a metrics system?
   <details><summary>Answer</summary>Each distinct value creates a new time series, so storage and query cost grow without bound.</details>

## Why it matters
Writing a design is half the work; the other half is having it reviewed by someone who did not write it. A good review finds the failure a team could not see, records what is sound so it is not "improved" away, and leaves the authors with a clear list of what to do. A poor one is a list of opinions. A design review is also the most efficient place to use everything in this track: each earlier lesson is a lens.

## What you will build
Six files: 1. `review-template.md`; 2. `review-platform.md`, a complete review of the Tasks and Teams platform design; 3. `review-p07.md`, a complete review of the P07 practice capstone brief; 4. `review-flow.mmd`, the review process; 5. `diagram-sources.md`, a Markdown file that shows the process as a picture in the VS Code preview; 6. your own review in the exercise.

## Before you start
- **Prerequisites:** Design 301 lessons [11, scaling to millions](../phase-4-scale/11-scaling-to-millions.md) to [18, cost, capacity and performance](18-cost-capacity-performance.md).
- **Read beside the lesson** (in your clone or download of the course repository), because every finding cites them: sections 2 to 7 of [capstones/platform/TDD.md](../../../../capstones/platform/TDD.md) and the Decisions table and sections 1 to 8, 10 and 12 of [capstones/_practice/P07-event-driven-order-processing/TDD.md](../../../../capstones/_practice/P07-event-driven-order-processing/TDD.md).
- Time: 120 minutes in two sittings: about 60 minutes for Steps 1 to 5 (break after Step 5), then 60 minutes for Step 6 and the exercise. The reviews critique *designs written in documents*; none of the implementations was run or tested for this lesson.
- **Tools:** VS Code with its Markdown preview, installed in [lesson 11, Before you start](../phase-4-scale/11-scaling-to-millions.md#before-you-start). Check: `code --version` prints a version number on its first line. No compiler, server or Docker.
- **Work in:** `~/code101/design301/lesson19`. Create it and open it in VS Code:

**PowerShell, starting folder: anywhere**
```powershell
New-Item -ItemType Directory -Path "$HOME/code101/design301/lesson19" -Force | Out-Null
Set-Location "$HOME/code101/design301/lesson19"
code .
```
**macOS/Linux terminal, starting folder: anywhere**
```bash
mkdir -p ~/code101/design301/lesson19
cd ~/code101/design301/lesson19
code .
```
Expected result: VS Code opens with an empty `lesson19` folder.
- **How to create each file below:** in the VS Code Explorer, click the **New File** icon, type the exact file name, press Enter, paste the lines shown, and save with Ctrl+S (macOS Cmd+S). For a `.mmd` or `.md` file paste only the lines **between** the opening fence line (` ```mermaid ` or ` ````markdown `) and the closing fence line; the fence lines themselves are formatting, not file content.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the course repository https://github.com/Uee03/Code101 under `source/design/301-super-hero-to-legendary/phase-6-evolution/19-capstone-review/` (on that page choose **Code, Download ZIP**, or run `git clone https://github.com/Uee03/Code101.git`).

## Steps
### Step 1. The eight lenses and the finding types
Each earlier lesson becomes a question:
- **Scale** (lesson 11): what is stateless, what is cached, what must read from the primary, and where is the next bottleneck?
- **Consistency** (lesson 12): which operations are strong, which eventual, and what happens when the deciding node is unreachable?
- **Events and sagas** (lesson 13): are duplicates, ordering, compensation and final states handled?
- **Failure and resilience** (lesson 14): timeouts, retries, breakers, bulkheads, degradation.
- **Observability and SLOs** (lesson 15): can you see it, and is there a target?
- **Security** (lesson 16): boundaries, STRIDE, secrets, isolation.
- **Evolution** (lesson 17): is the structure justified by evidence, and can it change safely?
- **Cost and capacity** (lesson 18): are the estimates labelled, and is there a measurement plan?

Finding types from lesson 21 of level 201: a **risk** (a decision that may make a scenario fail), a **non-risk** (a sound decision, and why), a **sensitivity point** (a small change has a large effect) and a **trade-off point** (one decision improves one quality and worsens another).

### Step 2. Save the review template
In `lesson19`, create `review-template.md`. The angle brackets are placeholders to replace.

**File: `review-template.md`**

````markdown
# Design review: <system name>

Reviewer: <name>. Date: <date>. Documents reviewed: <list with section numbers>.

## Scope and boundary
What this review covers, what it does not cover, and which assumptions about the system boundary it makes.

## What works well
Decisions that are sound for the stated scenarios, and why (non-risks).

## Findings
| Id | Lens | Finding | Evidence (document and section) | Severity | Recommendation | Question for the authors |
|---|---|---|---|---|---|---|
| F1 | <lens> | <what you found> | <where you saw it> | <high, medium or low> | <what to do> | <what you could not tell from the documents> |

Lenses: scale, consistency, events and sagas, failure and resilience, observability and SLOs, security, evolution, cost and capacity.

Severity:
- High: could cause data loss, a security breach or a long outage, with no mitigation in the design.
- Medium: a likely problem, or a gap in the design that the authors should close before building.
- Low: an improvement, a clarification or a missing record of a decision.

## Trade-off and sensitivity points
Decisions that improve one quality and worsen another, and settings where a small change has a large effect.

## Quality scenario check
For each important quality scenario: does the design show how it is met, and is there a way to test it?

## Verdict
One of: accept, accept with conditions (list them), or rework (say what must change). Then the next steps, with owners.
````

### Step 3. Save the process diagram
In `lesson19`, create `review-flow.mmd`.

**File: `review-flow.mmd`**

```mermaid
flowchart TD
    A["1 Read the documents and write down the scope and the boundary"]
    B["2 Restate the design in your own words"]
    C["3 Check each important quality scenario"]
    D["4 Walk the failure paths and the data paths"]
    E["5 Apply the lenses: scale, consistency, events, failure, observability, security, evolution, cost"]
    F["6 Record each finding with its evidence and a severity"]
    G{"7 Is the evidence missing?"}
    H["Turn the finding into a question for the authors"]
    I["8 Write what works well, the trade-off points and a verdict"]
    A --> B
    B --> C
    C --> D
    D --> E
    E --> F
    F --> G
    G -->|"yes"| H
    G -->|"no"| I
    H --> I
```

In `lesson19`, create `diagram-sources.md` so that the process appears as a picture in the preview. Its content, in this order:
1. Line 1 and the two lines after it (exactly as shown in the block below).
2. The line `**File: `review-flow.mmd`**`, a blank line, then the whole ` ```mermaid ` block above **including** its fence lines.

```text
# Diagram sources, lesson 19

Each fenced block is the content of the .mmd file named above it.
```

### Step 4. Read and save the platform review
In `lesson19`, create `review-platform.md`. Read the review below *with the TDD open*: for each row, find the cited section and decide whether you agree. The reviewer does not claim to know more than the documents say: F1, F2, F3 and F6 ask questions.

**File: `review-platform.md`**

````markdown
# Design review: Tasks and Teams platform

Reviewer: course example. Date: 2026-11-23. Documents reviewed: capstones/platform/README.md and capstones/platform/TDD.md sections 2 to 7. Everything below comes from those sections; where they are silent the review asks a question instead of assuming.

## Scope and boundary
The review covers the platform contract and its local stack: the API contract, the database, the identity realm and the conformance checks. Production hosting is out of scope in the TDD, so findings about it are conditional on a later production use.

## What works well
- Atomic rules in database functions with row locking and a version check give strong consistency where lost updates would hurt.
- Object-level authorisation by team membership, with 404 for objects the caller cannot see, together with a limited database role and an audit trigger, gives defence in depth.
- Strong ETags with If-Match and idempotency keys protect clients from lost updates and duplicate creates.
- Contract first with a black-box conformance script makes the four backends interchangeable and testable.

## Findings
| Id | Lens | Finding | Evidence | Severity | Recommendation | Question for the authors |
|---|---|---|---|---|---|---|
| F1 | Scale | The place where rate-limit counters are kept is not stated, so with several backend instances the limit could be applied per instance | TDD section 6, rate limits | Medium | Choose a shared counter store and record fail-open or fail-closed behaviour in an ADR | Where do the counters live, and what happens if that store is unreachable? |
| F2 | Failure and resilience | The TDD describes one PostgreSQL database and no backup, restore or recovery objective | TDD sections 2 and 5 | Medium for any production use | Write a runbook with a tested restore and agree a recovery objective | Is a recovery objective expected before production use? |
| F3 | Observability and SLOs | The sections reviewed define a trace id in error responses but no metrics, service level objectives or alerts | TDD section 6, problem details | Medium | Define SLIs for the main journeys and an error budget policy | Where will the golden signals be measured? |
| F4 | Security | A revoked or leaked token stays valid until it expires, five minutes in the realm settings | TDD section 4 decisions and section 3 token lifetime | Low, accepted trade-off | Keep the trigger in the risk register and protect any operation that needs instant revocation with an extra check | Which operations, if any, need instant revocation? |
| F5 | Evolution | The conformance script runs 14 API checks while the contract has 27 operations, so some operations rely on the backend's own tests | README, status and the conformance row | Low | Track which operations are unchecked and add checks over time | How is drift in an unchecked operation detected? |
| F6 | Scale | A read replica is not described; if one is added later, reads that precede an If-Match update need a rule | TDD sections 4 and 6 | Low | Record the read-after-write rule in an ADR before adding a replica | Is a replica planned? |
| F7 | Security | The realm file is imported once, so later console changes could drift from the file in the repository | TDD section 4, Keycloak realm file decision | Low | Export and review realm changes, as the TDD already suggests for real systems | Who owns realm changes? |

## Trade-off and sensitivity points
- The five-minute access token life trades outage tolerance and fewer network calls against a longer window for a leaked token.
- Rules in database functions trade one shared implementation against harder unit testing and migrations for every change.

## Quality scenario check
- Concurrent edit, repeated create and probing another team's task: the design shows how each is met and the conformance script or backend tests can check them.
- Short identity outage: met by cached keys, but only as long as tokens are valid; no test is described.
- Listing speed: a target exists for local seed data only, which cannot predict production behaviour.

## Verdict
Accept with conditions for use as a teaching contract and local stack. Before any production use: close F1 and F2, define SLIs for F3, and record decisions F6 and F7 as ADRs.
````

### Step 5. Read the P07 review
In `lesson19`, create `review-p07.md`. **Break here if you need one.**

**File: `review-p07.md`**

````markdown
# Design review: P07 event-driven order processing

Reviewer: course example. Date: 2026-12-08. Documents reviewed: capstones/_practice/P07-event-driven-order-processing/TDD.md, the Decisions table and sections 1 to 8, 10 and 12 (last updated 2026-12-08). Everything below comes from those sections. P07 is a practice brief that learners build, so some findings are questions the learner must answer in their own ADRs.

## Scope and boundary
The review covers the stated requirements, the architecture, the data and interface rules, the security section, the verification plan and the decisions. It does not review any learner's implementation, and it does not repeat what the design already answers: the broker choice, the saga rules, the broker permissions and the metric attributes are decided in the TDD and are listed under what works well.

## What works well
- Every design choice is made in the Decisions table with a reason (broker, saga style, outbox, inbox, schema versions, resilience numbers), so learners spend their ADRs on evidence and not on reopening choices.
- The brief says what it will not claim: no exactly-once delivery, but at-least-once delivery with an inbox and natural keys (D5).
- Every order must end in a final state. Orders alone decides it (D3), a flag rule makes the status independent of the order in which events arrive (section 7.6.1), and `check_consistency.py` proves it after each of nine failure cases and six drills.
- Every outbound call has fixed numbers (section 7.8: timeouts, retries with full jitter, breakers, at most 8 calls in flight), and AT-16 counts the requests that the failing fake receives.
- Stock is reserved with a conditional update inside Inventory's own database, and AT-06 sends 200 orders at 50 units: strong consistency exactly where overselling hurts.
- Metric attributes come from an allowed list and ids belong in spans and logs (section 7.9); each service has its own broker user limited to its own routing keys (T-11) and validates the user's token again; no card data exists anywhere in the system.

## Findings
| Id | Lens | Finding | Evidence | Severity | Recommendation | Question for the authors |
|---|---|---|---|---|---|---|
| P1 | Events and sagas | A compensation such as a refund is retried without a limit, and the deadline applies only to `pending`, `reserved` and `paid`, so an order whose refund keeps failing stays `cancelling` for ever; no age limit or alert is defined for that state | Sections 7.6.1 (deadline row), 7.6.3 (refund worker), 7.8 (Payments row, retries "unbounded by count") and 12 (alert rules are only stretch goal 3) | Medium | Define the age after which a `cancelling` order is flagged for a person, read from the gauge `orders_by_status`, and record the number you measure in the drills | What should Sana see and do for an order that has been `cancelling` for an hour? |
| P2 | Events and sagas | Decision D7 says the stream "keeps every event, so a rebuild needs no special export", but the stream queue has `x-max-age` of 7 days and sent outbox rows are deleted after 1 hour, so a rebuild after 7 days would silently drop older orders from the read model | D7, section 7.4 (queue arguments), section 7.11 (cleanup), AT-11 | Medium | State the retention in D7 and in ADR-7 and choose: a longer retention, a rebuild of old orders from the Orders database, or an accepted 7-day limit | How old may an order be for the read model to be rebuilt from the stream alone? |
| P3 | Failure and resilience | One RabbitMQ container with one volume holds the only copy of the queued messages; the drills restart, kill or pause services but none destroys the broker's storage, and no step says how orders in the lost queues are recovered | Section 2 (non-goals: Compose only), section 5 (components), section 10.6 (D1 to D6), section 7.11 (sent outbox rows removed after 1 hour) | Low for a learning stack | State the accepted limit in ADR-2 and check whether the saga deadline alone repairs the orders that stall | Is loss of broker storage an expected drill, and which orders can the system still repair by itself? |
| P4 | Security | Broker users are separated and limited by routing key (T-11), but dead letters are replayed with the shared `admin` login (`inject.py dlq-replay`) and nothing records who replayed what; a replay page with an audit log is only stretch goal 9 | Section 8 (service identities, T-11), section 10.4 (procedure 3), section 10.1 (`inject.py`), section 12 | Low on a laptop, Medium before real use | Record each replay (who, which queue, how many, why) in a log kept with the runbook, and name who may hold the `admin` login | Who may replay payment events, and where is the replay written down? |
| P5 | Observability and SLOs | Traces, metrics and logs are specified in detail, but no service level objective ties them to a user journey and no alert rule is required; N-02 and AT-12 are pass marks for one laptop run | N-02, AT-12, section 7.9, section 12 (alert rules are stretch goal 3) | Medium | Define an SLI and an SLO for orders reaching a final state, with an error budget policy and at least one alert rule such as outbox backlog or `cancelling` age | Which latency target becomes the SLO and who agrees it? |
| P6 | Evolution | The split into services is the learning goal; the brief itself describes problems, a slow courier call and a non-atomic stock reservation, that a modular monolith might also fix; ADR-1 asks for one rejected alternative but the TDD does not say it must be the modular monolith | Sections 1 and 2, section 5 (ADR table, row 1), D1 | Low | Make the rejected alternative of ADR-1 the modular monolith and record what evidence would have justified staying modular | What measurement would have justified the split? |
| P7 | Cost and capacity | With a courier that takes 10 seconds and at most 8 calls at a time, Fulfilment books 8 / 10 = 0.8 shipments per second, so in the 120 second deadline about 0.8 x 120 = 96 bookings fit; beyond that paid orders time out, are refunded and cancelled. AT-10 (50 orders) and D4 (60 orders) stay below that edge, and the TDD does not say in which order due shipments are booked | Sections 7.6.4 (booking worker), 7.6.5 (deadline) and 7.8 (courier row), AT-10, D4 | Medium | Add the ceiling to the capacity notes, state the booking order (oldest first) and give the expected outcome above the ceiling in AT-10 or a drill | Which shipment is booked first when more than 8 are due, and is cancelling after 120 seconds the intended outcome above 0.8 orders per second? |

## Trade-off and sensitivity points
- Choreography on the forward path with Orders as the single decider (D3) keeps services independent; the flag rule and end-to-end traces are what keep the flow readable.
- The 120 second saga deadline is a sensitivity point: a short one cancels and refunds slow but healthy orders (P7), a long one holds stock and money longer.
- Retry counts and breaker thresholds (the payment breaker opens after 5 failures and stays open 15 seconds; AT-16 allows at most 12 requests in 30 seconds) decide whether an outage stays small or turns into a retry storm.
- Prefetch 20 and 4 handlers per consumer trade throughput for stable memory (AT-17).

## Quality scenario check
- No double stock reservation, one charge per order and a final state for every order: AT-06, AT-07 and AT-08 give each a measurable pass mark, and the checks C2, C3 and C1 of `check_consistency.py` prove them after every case and drill.
- Slow courier: AT-10 and D4 require `POST /orders` p95 of at most 150 ms and every order confirmed with a ten-second courier; P7 shows where that stops holding.
- Rebuild of the read model: AT-11 compares two hashes before and after; P2 shows the limit that the stream's retention puts on it.

## Verdict
Accept with conditions as a practice brief: restate D7 with the stream's retention (P2), decide the limit for a `cancelling` order (P1), add the courier ceiling to the capacity notes (P7), define the SLO and one alert in P5, record who may replay dead letters (P4), and name the alternative in ADR-1 (P6) so the choice of services is a decision and not a reflex. P3 is accepted as the stated limit of a Compose stack.
````

### Step 6. Predict, then preview
Predict before opening: (1) which findings in the two reviews are questions rather than claims, and what do they have in common? (2) which severity does a finding get when the design has a mitigation that the authors have *accepted* as a trade-off?

## Run it
1. In VS Code, double-click `diagram-sources.md` in the Explorer and press **Ctrl+Shift+V** (macOS **Cmd+Shift+V**). A preview tab opens.
2. Do the same for `review-platform.md` and `review-p07.md`.

Expected result: the process flowchart has nine shapes (one diamond) and nine arrows, with two paths that join before the last step. The platform review has seven findings (F1 to F7) and the P07 review has seven (P1 to P7).

If you see the diagram text instead of a picture, update VS Code (**Help, Check for Updates**; macOS **Code, Check for Updates**), restart and repeat; or copy the lines of `review-flow.mmd` into https://mermaid.live/ (**Code** panel, select all, paste without backticks).

Your predictions: (1) the "question for the authors" column carries them; findings F1, F2, F3 and F6 in the platform review and P1, P4 and P7 in the P07 review rest on something the documents *do not say*, so they are phrased as gaps with a question, while P2 is different: two statements of the TDD disagree and the review quotes both; (2) low, as F4 shows: it is kept visible but not treated as a defect.

## How it works
**Evidence first.** Every finding has a document and a section. A reviewer who writes "the design is not scalable" has an opinion. A reviewer who writes "the place where rate-limit counters are kept is not stated (TDD section 6)" has a finding the authors can check in a minute and answer.

**Questions are findings too.** When the documents are silent, the honest finding is a *gap*, phrased with a question. This keeps the review fair: the authors may have an answer you did not see, or the gap may be real. The right-hand column of the template exists to make this habit visible.

**Severity is about consequence, not about discomfort.** F2 (one database and no recovery objective) is medium *for production use* and irrelevant for a local teaching stack; the review says so rather than inflating it. F4 is low because the TDD records the trade-off knowingly. The same rule makes P6 low: the choice of services is legitimate when the goal is learning, but the TDD names no alternative to record the choice against.

**What works well matters.** The strengths list is not politeness. It protects good decisions from "improvements" later, and it shows the authors which of their choices to keep. Many findings in the reviews are *non-risks* stated this way.

**The lenses find different things.** Scale found F1 and F6, failure found F2 and P3, observability found F3 and P5, events found P1 and P2, security found F4, F7 and P4, evolution found F5 and P6, cost found P7. Consistency appears as a strength (strong where lost updates matter). A review that uses only one lens misses the others; that is why the process diagram has the lens step.

**Verdicts.** "Accept with conditions" is the common honest verdict: it lists what must be closed before building or before production, and it turns the review into work with owners.

**Failure modes of reviews.** Reviewing the people, not the design; vague findings; findings without evidence; severity inflation; hindsight ("obviously they should have used X"); reviewing what you would have built instead of what was written; no follow-up, so the findings are never closed.

**When not to hold a heavy review.** A small, reversible change needs a short checklist, not a document. Save the template for decisions that are expensive to change.

**Measurements to take.** How many findings were closed and how fast; how many were later proved real by an incident or a test; how many were questions answered with "already handled" (a sign the documents were unclear). These tell you whether your review practice is worth its time.

**Security and operations.** Reviews may contain sensitive information: keep them with the documents they discuss and apply the same access rules. Follow-up needs an owner and a date; record the closing of each finding.

> **Why this, not that.** A fixed template with lenses, not a free-form discussion: it makes reviews comparable, prevents the loudest concern from crowding out the others and leaves a record. And a written review, not only a meeting: writing forces evidence, and the authors can answer item by item.

**Misconceptions.** "A review's job is to find faults." It is to improve the decision quality, which includes confirming what is sound. "The reviewer must be a senior expert." The method (evidence, lenses, questions) works for anyone who reads carefully.

## Try it
### 1. Guided practice
Review the Community Library package from level 201 lesson 22 (the solution files `context.mmd`, `containers.mmd`, `components.mmd`, `adr-0001.md` and `quality.md` of [201 lesson 22](../../201-hero-to-super-hero/phase-7-documenting-and-reviewing/22-project-architecture-package.md)); open them beside this lesson. In `lesson19`, create the folder `try`, then the file below, and replace each `TODO`. For each finding cite a file; if a file is silent, write a question.

**File: `~/code101/design301/lesson19/try/review-library.md` (starter)**
```markdown
# Design review: Community Library architecture package

Reviewer: TODO. Date: TODO. Documents reviewed: the Community Library files from level 201 lesson 22 (context, containers, components, ADR 0001, quality scenarios and risks).

## Scope and boundary
TODO

## What works well
TODO

## Findings
| Id | Lens | Finding | Evidence | Severity | Recommendation | Question for the authors |
|---|---|---|---|---|---|---|
| F1 | Failure and resilience | TODO | TODO | TODO | TODO | TODO |
| F2 | Security | TODO | TODO | TODO | TODO | TODO |
| F3 | Observability and SLOs | TODO | TODO | TODO | TODO | TODO |

## Verdict
TODO
```

### 2. Change practice
Add two findings from lenses not yet used (consistency and cost, for example) to the platform review, each with evidence from the TDD or a question.

### 3. Stretch (optional)
Write the one-paragraph "response from the authors" to finding F1 of the platform review: accept, decline or defer, with a reason and an owner. How does a good response differ from a defensive one?

<details><summary>Solution to guided practice</summary>

**File: `~/code101/design301/lesson19/try/review-library.md` (solution)**
```markdown
# Design review: Community Library architecture package

Reviewer: course example. Date: 2026-11-23. Documents reviewed: the Community Library files from level 201 lesson 22 (context, containers, components, ADR 0001, quality scenarios and risks).

## Scope and boundary
The review covers the documents only. The system is invented, so the facts in it are assumptions, not measurements.

## What works well
- The loan rule is owned by one place and one database step, which prevents a double loan, and an ADR records the cost.
- The e-mail service is drawn as external in every view.

## Findings
| Id | Lens | Finding | Evidence | Severity | Recommendation | Question for the authors |
|---|---|---|---|---|---|---|
| F1 | Failure and resilience | The Library API calls the e-mail service with no timeout, retry or fallback described, so a slow e-mail service could slow loans | containers.mmd and components.mmd | Medium | Send reminders through a queue and a separate worker, with a bounded number of tries | Do reminders run inside the loan request? |
| F2 | Security | Scenario Q2 protects member history, but no diagram shows how a member is identified or where the check lives | quality.md scenario Q2 and components.mmd | Medium | Add an identity provider to the context and a token or session check component | How do members sign in? |
| F3 | Observability and SLOs | There is no measure of whether loans succeed, only scenarios | quality.md | Low | Define an SLI such as the share of loan requests that succeed, with an owner | Who watches it? |

## Verdict
Accept with conditions: close F1 and F2 before building; define the SLI in F3 when the first version runs.
```

For change practice two sound examples: *consistency*: the platform's list reads, if served from a replica later, are eventual while updates are strong, and the TDD has no statement of that rule (question: which reads may be stale?); *cost*: the TDD's targets are local and no model links request rate to resources (question: what are the measured inputs?). For the stretch: a good response states what will change and who owns it ("accept: ADR for the counter store, owner: platform maintainers, before production"), or declines with a reason and a revisit trigger; a defensive one argues about the reviewer instead of the finding.

</details>

## Check yourself
1. Why does every finding cite a document and a section? <details><summary>Answer</summary>So the authors can check it quickly, and so the review is about the design on paper and not about opinions.</details>
2. Predict: you cannot find where a design says what happens when a partner call fails. What do you write? <details><summary>Answer</summary>A finding that names the gap and a question to the authors, not a claim that the design has no handling.</details>
3. Why does the template have a "What works well" section? <details><summary>Answer</summary>It records sound decisions so they are kept, and it shows the authors what to preserve.</details>
4. Find the flaw: "Severity high: I would have used microservices." <details><summary>Answer</summary>It is a preference, not a consequence; a high rating needs a described consequence such as data loss or an outage with no mitigation.</details>

## Common mistakes
| Symptom | Cause | Fix |
|---|---|---|
| A review that sounds like criticism of people | Findings written about the authors | Write about the document and the decision |
| Every finding rated high | No definition of severity | Use the severity table and justify each rating |
| The authors answer "we already do that" | The reviewer missed it, or the documents hid it | Record both: fix the documents so the answer is visible |
| Findings never closed | No owner or date | Add owners and review the list at the next meeting |

## Best practice
Review with a fixed template, tie every finding to evidence, turn gaps into questions and always list what works well. Source: arc42, [Risks and technical debt](https://docs.arc42.org/section-11/) and [Architecture decisions](https://docs.arc42.org/section-9/); AWS, [Well-Architected Framework](https://aws.amazon.com/architecture/well-architected/) for review lenses.

## Going further
Take the architecture package you built in level 201 lesson 22 for a system of your own and run this review on it, ideally swapping packages with a colleague.

## Summary
- You used a fixed review template with eight lenses, evidence, severity and a verdict.
- You read complete reviews of the platform and P07 designs and checked their evidence.
- You wrote a review of an architecture package that is fair to its authors.

## Next lesson
This is the last lesson of the Design 301 level. Next, take on a practice capstone and use these documents on a real design.

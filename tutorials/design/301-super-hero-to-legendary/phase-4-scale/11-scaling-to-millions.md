---
track: design
level: 301
phase: 4
phase_name: scale
lesson: 11
title: "Scaling from one server to millions"
time: 80 min
prerequisites: [design-201-17, design-201-18, design-201-22]
versions: { format: "Mermaid flowchart; Markdown worksheet and ADR; renderer-dependent" }
verified: 2026-12-06 on Windows 11 (run by the maintainer)
source: source/design/301-super-hero-to-legendary/phase-4-scale/11-scaling-to-millions/
assets: []
---

# 11. Scaling from one server to millions


## What you will be able to do
By the end of this lesson you will be able to:
- Describe the usual scaling path in stages and the measured bottleneck that justifies each step.
- Decide what must be stateless, what may be cached and what must read from the primary database.
- Choose a shard key and list what sharding costs, and state when not to shard.

## Recap
1. From 201 lesson 17: what does a cache-aside read do on a miss?
   <details><summary>Answer</summary>It reads the database, stores a copy with a lifetime, and returns the data; a write removes the copy.</details>
2. From 201 lesson 19: why does a backend validate tokens itself even behind a gateway?
   <details><summary>Answer</summary>Only the backend knows the objects, and the network path might one day bypass the gateway.</details>

## Why it matters
Most systems never need "millions". The danger runs both ways: building for a scale you do not have makes the system slow to change, and waiting until it breaks makes the fix an emergency. The skill is to know the ladder, to climb one rung at a time, and to climb only when a **measurement** says so. This lesson uses Tasks and Teams to show what each rung asks of the design and what it costs.

## What you will build
For Tasks and Teams (all scaled designs are proposals; the platform is a contract and a local stack):
1. `scaling-stages.mmd`: the six-stage ladder with the trigger for each step.
2. **Diagram 1** (`301-11-scaled-platform.drawio`, provided: you open and read it, you do not type it): a larger design with a load balancer, stateless instances, a cache and a read replica.
3. `sharding-by-team.mmd`: a shard map chosen by team id.
4. `scaling-worksheet.md`: what to measure at each stage.
5. `0001-read-replica.md`: an ADR about which reads may go to a replica.
6. `diagram-sources.md`: one Markdown file that shows both Mermaid diagrams as pictures in the VS Code preview.

## Before you start
- **Prerequisites:** Design 201 lessons [17, caching and CDNs](../../201-hero-to-super-hero/phase-6-design-choices/17-caching-and-cdns.md), [18, queues, streams and async work](../../201-hero-to-super-hero/phase-6-design-choices/18-queues-streams-async-work.md) and [22, project architecture package](../../201-hero-to-super-hero/phase-7-documenting-and-reviewing/22-project-architecture-package.md).
- Time: 80 minutes (reading 25, typing 25, exercise 30). This lesson contains no performance numbers: a capacity number without your own measurement is a guess.
- **Tools.** This lesson needs no compiler, server or Docker, only an editor that previews Markdown and opens `.drawio` files. Install once; the other lessons of this level (12 to 19) point back here.

| Tool | Version | Why | Install | Check command | You should see |
|---|---|---|---|---|---|
| VS Code | current stable | creates the files; its built-in Markdown preview draws Mermaid (`Ctrl+Shift+V`, macOS `Cmd+Shift+V`) | Windows `winget install --id Microsoft.VisualStudioCode -e`; macOS `brew install --cask visual-studio-code`; Linux and other: https://code.visualstudio.com/download | `code --version` | a version number on the first line, then a commit hash and `x64` or `arm64` |
| Draw.io Integration extension (`hediet.vscode-drawio`) | any | opens the `.drawio` diagrams of this level | `code --install-extension hediet.vscode-drawio` | `code --list-extensions` | a list that contains `hediet.vscode-drawio` |

  If `code` is not found on macOS, open VS Code, press **Cmd+Shift+P**, type `Shell Command: Install 'code' command in PATH`, press Enter and open a new terminal. Without the extension you can drag a `.drawio` file onto https://app.diagrams.net instead, and drag a raw `.mmd` text onto https://mermaid.live/ (use only the invented examples of these lessons in a hosted tool). More on Mermaid previews: [Design 101 lesson 05](../../101-zero-to-hero/phase-2-diagram-toolkit/05-mermaid-in-depth.md#preview-choices-local-editor-or-github); all tools: [SETUP](../../../../docs/SETUP.md).
- **Work in:** `~/code101/design301/lesson11`. Create it and open it in VS Code:

**PowerShell, starting folder: anywhere**
```powershell
New-Item -ItemType Directory -Path "$HOME/code101/design301/lesson11" -Force | Out-Null
Set-Location "$HOME/code101/design301/lesson11"
code .
```
**macOS/Linux terminal, starting folder: anywhere**
```bash
mkdir -p ~/code101/design301/lesson11
cd ~/code101/design301/lesson11
code .
```
Expected result: VS Code opens with an empty `lesson11` folder.
- **How to create each file below:** in the VS Code Explorer, click the **New File** icon (or right-click the folder, **New File**), type the exact file name, press Enter, paste the lines shown, and save with Ctrl+S (macOS Cmd+S). For a `.mmd` or `.md` file paste only the lines **between** the opening fence line (` ```mermaid ` or ` ````markdown `) and the closing fence line; the fence lines themselves are formatting, not file content.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the course repository https://github.com/Uee03/Code101 under `source/design/301-super-hero-to-legendary/phase-4-scale/11-scaling-to-millions/` (on that page choose **Code, Download ZIP**, or run `git clone https://github.com/Uee03/Code101.git`).

## Steps
### Step 1. Save the ladder
In `lesson11`, create `scaling-stages.mmd`. Each arrow carries the *trigger* that justifies the move.

**File: `scaling-stages.mmd`**

```mermaid
flowchart TD
    S1["Stage 1: one server runs the app and the database"]
    S2["Stage 2: the database moves to its own server"]
    S3["Stage 3: several stateless app servers behind a load balancer"]
    S4["Stage 4: caches and read replicas take the read load"]
    S5["Stage 5: queues take slow work and a CDN takes static files"]
    S6["Stage 6: data is partitioned across shards"]
    S1 -->|"app and database compete for CPU or memory"| S2
    S2 -->|"one app server is the limit or a single point of failure"| S3
    S3 -->|"database reads dominate"| S4
    S4 -->|"slow or bursty work hurts request time"| S5
    S5 -->|"writes or data size exceed one primary"| S6
```

### Step 2. Open the scaled platform diagram
This design is a proposal: the platform capstone ships one backend on one Postgres. The picture is provided; you read it, you do not type it.

**Diagram 1: the platform scaled out (proposal).** Open [301-11-scaled-platform.drawio](../../diagrams/301-11-scaled-platform.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net). In VS Code choose **File, Open File** and pick `tutorials/design/diagrams/301-11-scaled-platform.drawio` inside your clone or download of the course repository (see "Source pack" above).

How to read it:
- Left: `Users` (grey, external). One arrow "static files" goes to the `CDN` (files that are the same for everyone), one arrow "API calls" (with a bearer token) goes to the `Load balancer`.
- Centre: the group "Stateless backend API instances" holds `API instance 1`, `API instance 2` and `API instance N`. The load balancer "routes" to the group, so any instance can serve any request.
- Right: each instance sends "writes" (and reads that follow a write) to the `PostgreSQL primary`, "list reads" (list and report reads that tolerate lag) to the `Read replica`, and "cached copies" to the optional `Shared cache`. The primary feeds the replica by "async replication" (the replica is slightly behind).
- Bottom: a dashed arrow "signing keys" from the instances to `Keycloak` (external): each instance caches the signing keys it needs to validate tokens.
- Colours: dashed outline and yellow fill is a proposal that is not in the platform capstone; solid outline is something the platform already has (`PostgreSQL primary`, `Keycloak`).

### Step 3. Save the shard map
In `lesson11`, create `sharding-by-team.mmd`.

**File: `sharding-by-team.mmd`**

```mermaid
flowchart LR
    api["Backend API with a shard map"]
    s1[("Shard 1: some teams")]
    s2[("Shard 2: other teams")]
    s3[("Shard 3: other teams")]
    adm["Admin audit query across all teams"]
    api -->|"team id picks the shard"| s1
    api -->|"team id picks the shard"| s2
    api -->|"team id picks the shard"| s3
    adm -.->|"must ask every shard and merge the answers"| api
```

### Step 4. Save the preview file
In `lesson11`, create `diagram-sources.md` so that both Mermaid diagrams appear as pictures in one preview. Its content, in this order:
1. Line 1 and the two lines after it (exactly as shown in the block below).
2. The line `**File: `scaling-stages.mmd`**` (as in Step 1), a blank line, then the whole ` ```mermaid ` block of Step 1 **including** its fence lines.
3. A blank line, the line `**File: `sharding-by-team.mmd`**`, a blank line, then the whole ` ```mermaid ` block of Step 3 including its fence lines.

```text
# Diagram sources, lesson 11

Each fenced block is the content of the .mmd file named above it.
```

### Step 5. Save the worksheet
In `lesson11`, create `scaling-worksheet.md`.

**File: `scaling-worksheet.md`**

````markdown
# Scaling worksheet

Fill the measurement column before you change anything. A stage is added only when a measured bottleneck points to it.

| Stage | Question to answer with a measurement | Signal to read | What the stage adds | How hard it is to undo |
|---|---|---|---|---|
| 2 Separate database | Do the app and the database compete for the same machine? | CPU, memory and disk use of each process | A network hop and a second machine to run | Easy |
| 3 Stateless instances and load balancer | Is one app instance saturated or a single point of failure? | CPU and request queue per instance, error rate during a restart | A load balancer, health checks, shared state moved out of the app | Easy to medium |
| 4 Cache and read replica | Which reads repeat, and do they dominate the database load? | Slow query list, cache hit ratio, replica lag | Stale reads, invalidation, read-after-write rules | Medium |
| 5 Queue and CDN | Which work is slow or bursty, and which files are the same for everyone? | Request time by endpoint, backlog, share of bytes that are static | A broker, duplicates, a backlog to watch | Medium |
| 6 Shards | Does one primary reach its write or size limit even after tuning? | Write rate, storage growth, vacuum and index build time | Cross-shard queries, a shard map, resharding work | Hard |

Measure these at every stage: request rate, p95 latency per endpoint, error rate, CPU, memory, database connections in use, slow queries, cache hit ratio, replica lag.
````

### Step 6. Save the ADR
In `lesson11`, create `0001-read-replica.md`.

**File: `0001-read-replica.md`**

````markdown
# ADR 0001: Send only tolerant reads to a read replica

Status: Proposed
Date: 2026-11-23
Owner: Platform maintainers

## Context
If measurement shows that reads dominate the primary database, a read replica can take some of them. Replication is asynchronous, so a replica can lag behind the primary. The platform uses ETag and If-Match: a client that reads an old version from a lagging replica and then sends an update with that version receives a 412.

## Options
- Send every read to the replica. Cost: read-after-write surprises and avoidable 412 responses.
- Send only list and report reads to the replica, and read a single object from the primary when the client is about to change it. Cost: two routes to configure and test.
- Do not add a replica yet. Cost: the primary stays the bottleneck.

## Decision
Adopt the second option only after a measurement shows that reads dominate the primary.

## Consequences
- Benefit: the primary has fewer reads and the update protocol keeps working.
- Cost or risk: lists can be briefly out of date, and the lag must be monitored.

## Revisit when
Measured replica lag makes lists too stale for users, or reads on the primary are no longer the bottleneck. Reviewer: the platform maintainers.
````

### Step 7. Predict, then preview
Predict: (1) how many arrows leave the group "Stateless backend API instances" in Diagram 1 (do not count the arrow that enters it)? (2) which single arrow in the shard diagram is dashed, and what does it warn about?

## Run it
1. In VS Code, double-click `diagram-sources.md` in the Explorer to open it.
2. Press **Ctrl+Shift+V** (macOS **Cmd+Shift+V**). A preview tab opens.
3. Scroll through it.

Expected result: a vertical chain of six boxes joined by five labelled arrows (the ladder), then a small diagram with one API box, three cylinders and a dashed arrow from the admin query (the shard map).

If you see the diagram text instead of pictures, your VS Code is old: choose **Help, Check for Updates** (macOS **Code, Check for Updates**), restart, and repeat steps 1 and 2. If updating is not allowed, copy the lines of one `.mmd` file into https://mermaid.live/ (click the **Code** panel, select all, paste without backticks) and read the picture on the right.

Predictions: (1) 4 arrows leave the group: "writes", "list reads", "cached copies" and the dashed "signing keys" (Diagram 1 has 8 arrows in total); (2) the dashed arrow from the admin audit query: it warns that a query across all teams must visit every shard.

## How it works
**Stage by stage, with the cost.**
- *Separate the database (2).* Cheap and reversible. The new cost is a network hop and a connection limit: every API instance opens connections, so the database's **connection limit** becomes the next wall (a connection pool in front of it is the usual answer).
- *Stateless instances behind a load balancer (3).* **Stateless** means an instance keeps nothing between requests that another instance would need; any instance can answer any request. The platform is already close: identity is in a signed token, and the validator keeps only a key cache that can be refetched. Two things are *not* settled by the TDD and need a decision before stage 3: where the **rate-limit counters** live (per-instance counters multiply the allowed rate by the number of instances), and where **idempotency keys** are stored (the TDD puts them in a database table, which works across instances). The load balancer needs **health checks** that remove a failing instance; avoid **sticky sessions** (pinning a user to one instance) because they undo the benefit.
- *Cache and read replica (4).* Lesson 17 of 201 explained caches. A **read replica** is a copy of the database that follows the primary and serves reads. Replication is usually asynchronous, so the replica is slightly behind (**replica lag**). The ADR shows the real trap in this platform: ETag plus `If-Match` is a read-modify-write protocol; reading a stale version from a replica and then writing causes avoidable `412` responses. Rule: a read that precedes a write goes to the primary.
- *Queue and CDN (5).* Move slow or bursty work behind a queue (201 lesson 18) and let a CDN serve files that are identical for everyone.
- *Shards (6).* **Sharding** splits data across several databases by a **shard key**. Choose the key that almost every query already carries. In Tasks and Teams that is the team: every project, task and comment belongs to one team, and visibility is by team membership. The shard key `team_id` keeps one team's data together, so a normal request touches one shard. The costs: queries that span teams (the admin audit log, user search) must ask every shard; a team that grows large becomes a **hot shard**; **resharding** (moving teams between shards) is a project in itself; foreign keys and transactions do not span shards; and the idempotency and audit tables need a shard-aware design.

**When not to scale (and what to try first).** Before sharding: add indexes and fix slow queries, archive old rows, use table partitioning inside one database, buy a bigger machine (vertical scaling). Each is cheaper to undo. Before a cache: measure whether the database is really the bottleneck. A system that serves its users well on one primary and one replica is not "unscalable".

**Failure modes of scaling.**
- A cache stampede when a popular entry expires and many instances reload it at once.
- A replica that lags far behind and serves old lists.
- A load balancer that keeps sending traffic to an unhealthy instance because the health check only tests that the process is alive.
- Connection exhaustion on the database when the instance count grows.
- A hot shard that holds one very large team.

**Security and operations.** More instances mean more places for secrets: use a secret store, not copied files. A replica holds all the data and needs the same access controls and encryption as the primary. Every added part needs monitoring, an owner and a restore or rollback plan (lesson 15 of this level).

> **Why this, not that.** Stateless instances first, shards last: horizontal app scaling is cheap to build and cheap to undo, while sharding reshapes every query and every report. And stage-by-stage, not "design for the final stage now": the unneeded complexity costs speed of change every day, and you may never need it. Measure, then move one rung.

**Misconceptions.** "Microservices scale better than a monolith." Scale is mostly about state and data access, not the number of deployable units (lesson 17). "A cache fixes a slow database." It hides the slow query and adds staleness; fix the query first.

## Try it
### 1. Guided practice
Complete a bottleneck ladder for four symptoms. In `lesson11`, create the folder `try`, then the file below, and replace each `TODO` with the stage, the first measurement and the main cost. Use the worksheet from Step 5.

**File: `~/code101/design301/lesson11/try/ladder.md` (starter)**
```markdown
# Bottleneck ladder

| Symptom | Likely stage | First measurement | Main cost of the stage |
|---|---|---|---|
| App server CPU is saturated while database CPU is low | TODO | TODO | TODO |
| The database spends most of its time on the same few list queries | TODO | TODO | TODO |
| A monthly export makes normal requests slow | TODO | TODO | TODO |
| One table has outgrown the largest affordable machine | TODO | TODO | TODO |
```

### 2. Change practice
The platform has a per-user rate limit. Decide where the counters should live when there are three API instances, and write the consequences (what happens if the counter store is down?) in three lines.

### 3. Stretch (optional)
Pick a different shard key for Tasks and Teams (for example `user_id` or `project_id`) and list which common queries would then cross shards. Why is the team still the better key?

<details><summary>Solution to guided practice</summary>

**File: `~/code101/design301/lesson11/try/ladder.md` (solution)**
```markdown
# Bottleneck ladder

| Symptom | Likely stage | First measurement | Main cost of the stage |
|---|---|---|---|
| App server CPU is saturated while database CPU is low | Stage 3, more stateless instances behind a load balancer | CPU and request queue per instance | State must live outside the instances, and a load balancer with health checks is needed |
| The database spends most of its time on the same few list queries | Stage 4, cache or read replica | The slow query list and the repeat rate of those queries | Stale reads and invalidation rules |
| A monthly export makes normal requests slow | Stage 5, move the export to a queue and a worker | Request time by endpoint during the export | A backlog to watch and duplicate handling |
| One table has outgrown the largest affordable machine | Stage 6, partitioning or shards, after tuning and archiving | Storage growth and the time of maintenance jobs | Cross-shard queries and resharding work |
```

For change practice a defensible answer: counters in a shared fast store, so the limit is per user across all instances; if that store fails, decide explicitly between failing open (allow requests, risk abuse) and failing closed (refuse requests, risk an outage), and write it down. For the stretch: with `user_id` a team's tasks would span shards, so every team page becomes a cross-shard query; `team_id` matches the access rule and keeps a team's reads together.

</details>

## Check yourself
1. What makes an instance stateless? <details><summary>Answer</summary>It keeps nothing between requests that another instance would need, so any instance can serve any request.</details>
2. Predict: a client reads a task from a lagging replica (version 3), then sends `PATCH` with `If-Match` 3, but the primary is at version 4. What happens? <details><summary>Answer</summary>The API refuses with 412, an avoidable error caused by reading from the replica before a write.</details>
3. Why is `team_id` a good shard key for the platform, and what does it make hard? <details><summary>Answer</summary>Almost every query is within one team, so it stays on one shard; queries across teams, such as the admin audit log, must visit every shard.</details>
4. Find the flaw: "We will shard now so we never have to think about scale." <details><summary>Answer</summary>No measured bottleneck justifies the cost. Sharding is the hardest step to undo and should come after tuning, caching, replicas and partitioning.</details>

## Common mistakes
| Symptom | Cause | Fix |
|---|---|---|
| Design adds every stage at once | Designing for an imagined load | Add a stage only for a measured bottleneck |
| Sticky sessions in a "stateless" design | State was left in the instance | Move state to a token or a shared store |
| Replica reads before writes cause 412 | Read-after-write was not considered | Read from the primary when a write follows |
| Preview shows the diagram text, not pictures | The file is a raw `.mmd`, or VS Code is old | Open `diagram-sources.md` (fenced blocks), or update VS Code |
| Capacity numbers with no source | Guessed | Replace with a measurement plan |

## Best practice
Measure the bottleneck, climb one stage, measure again, and record the move as an ADR. Source: Microsoft Azure Architecture Center, [Cloud design patterns](https://learn.microsoft.com/azure/architecture/patterns/) and the [Cache-Aside pattern](https://learn.microsoft.com/azure/architecture/patterns/cache-aside); AWS, [Well-Architected Framework](https://aws.amazon.com/architecture/well-architected/); ByteByteGo, [Software architecture guides](https://bytebytego.com/guides/software-architecture/).

## Going further
- Production checklist before adding an instance, a cache or a replica: an owner; a metric and an alert for it; a rollback; a test that failure of the new part degrades the system as designed; updated diagrams and ADR.

## Summary
- You described the scaling ladder and the measured trigger for each rung.
- You separated what must be stateless, what may be cached and what must read from the primary.
- You chose a shard key and listed the costs and the cases in which not to shard.

## Next lesson
12. Consistency, availability and the CAP and PACELC trade-offs in plain language.

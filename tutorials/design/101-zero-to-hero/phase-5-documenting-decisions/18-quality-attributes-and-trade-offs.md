---
track: design
level: 101
phase: 5
phase_name: documenting-decisions
lesson: 18
title: "Quality attributes and trade-offs"
time: 45 min
prerequisites: [design-101-17]
versions: { format: "Markdown and conservative Mermaid syntax; renderer-dependent" }
verified: 2026-12-06 on Windows 11 (run by the maintainer)
source: source/design/101-zero-to-hero/phase-5-documenting-decisions/18-quality-attributes-and-trade-offs/
assets: []
---

# 18. Quality attributes and trade-offs


## What you will be able to do
By the end of this lesson you will be able to:
- Turn performance, security and availability into concrete quality scenarios.
- Calculate a weighted comparison and explain its assumptions.
- Apply a non-negotiable security gate before choosing an option.

## Recap
1. Why put a cost in an ADR?
   <details><summary>Answer</summary>To preserve the trade-off rather than presenting a choice as free.</details>

2. Who still checks team access after Keycloak signs someone in?
   <details><summary>Answer</summary>The backend API. Authentication is not authorization.</details>

3. Why must a cache not become accidental truth?
   <details><summary>Answer</summary>Its replaceable or stale copies may not reflect authoritative records.</details>

## Why it matters
A restaurant can serve food quickly, protect allergy information and remain open when a delivery is late. Buying speed by ignoring allergies would not be an acceptable trade. Architecture quality choices also have both negotiable preferences and non-negotiable limits.

## What you will build
A short worksheet comparing direct database reads with a possible team-scoped cache for Tasks and Teams. It has measurable scenarios, a scoring table and a reasoned starting choice. The platform does not currently have this response cache.

## Before you start
- Prerequisite lessons: [17](17-architecture-decision-records.md); recall storage from [lesson 04](../phase-1-thinking-in-systems/04-data-and-storage.md). Work folder: `code101/design101/lesson18` in your home folder (Step 1 creates it).
- Tools: nothing to install. You need a plain-text editor (Notepad on Windows, TextEdit on macOS, your desktop's text editor on Linux, or VS Code if you already have it) and paper or a calculator. No measurements, benchmark tools or running platform are needed.
- Time: 45 minutes including reading, saving the files and the exercise.
- Optional: the finished files, the exercise starter and the solution are in the course repository https://github.com/Uee03/Code101 under `source/design/101-zero-to-hero/phase-5-documenting-decisions/18-quality-attributes-and-trade-offs/` (on that page choose **Code, Download ZIP**). Every file is also shown in full below.

## Steps
### Step 1. Make the lesson folder and choose an editor
1. Make the folder `lesson18` inside `code101/design101` in your home folder (lessons 01 to 17 use the same place; create `code101` and `design101` only if they are missing). Use your file manager, or one command:
   - Windows file manager: press **Win+E**, type `%USERPROFILE%` in the address bar, press Enter, then for each missing folder right-click an empty area and choose **New > Folder**.
   - macOS: **Finder > Go > Home**, then **File > New Folder** for each missing folder.
   - Linux: open **Home** in the file manager and use its **New Folder** action.
   - Or PowerShell, starting folder: anywhere: `New-Item -ItemType Directory -Path "$HOME/code101/design101/lesson18" -Force | Out-Null`. Or macOS/Linux terminal: `mkdir -p ~/code101/design101/lesson18`.

   You should now see an empty folder `lesson18`. Do not work inside the optional source pack.
2. Open your editor. Windows: **Notepad** from Start. macOS: **TextEdit**, then choose **Format > Make Plain Text**. Linux: your desktop's text editor. VS Code also works.
3. To create each file below: choose **File > New**, paste the complete listing, choose **File > Save As**, open `lesson18`, type the exact file name shown and save as UTF-8 plain text (choose UTF-8 if the dialog asks). On Windows set **Save as type** to **All files** so `.txt` is not added. On macOS, if asked whether to use `.txt`, keep the name you typed. In VS Code save with **Ctrl+S** (macOS: **Cmd+S**).
4. Windows only: turn on file name extensions (**File Explorer > View > Show > File name extensions**; Windows 10: **View > File name extensions**). On every system, check in the file manager that the final name is exactly `quality.md`, not `quality.md.txt`.

### Step 2. Learn the terms
A **quality attribute** is a property of how well a system serves a need, not just which feature it has. **Performance** concerns how quickly work completes under stated load. **Security** includes keeping data accessible only to permitted people. **Availability** concerns successful service when needed, under a stated way of measuring it.

A **quality scenario** names the situation and a checkable result. A **trade-off** is a benefit gained while accepting a cost elsewhere. A **weight** expresses how important a scored criterion is in this decision. A **hard gate** is a must-pass condition: other scores cannot compensate for failing it.

### Step 3. Write and compare explicit scenarios
In `code101/design101/lesson18`, create `quality.md`. The targets below are illustrative production-planning goals for discussion, not measured platform results or promises. They are separate from the platform TDD's local teaching target. Milliseconds (`ms`) are thousandths of a second; 20 concurrent users means 20 using the system at the same time.

**File: `lesson18/quality.md`**
````markdown
# Tasks and Teams: quality decision worksheet

Audience: product, support and implementation teams.
Scope: choosing the first production task-list read design.
Scores below are discussion estimates, not measured evidence.
The platform does not currently have a response cache.

## Scenarios and hard gates
- Performance: 95 of 100 task-list reads finish within 500 ms at 20 concurrent users.
- Security: a signed-in non-member never receives another team's task data.
- Availability: 99.5 percent of task-list reads succeed over a calendar month.
- Hard gate: reject a design that cannot enforce team access on every read.

## Comparison
Scale: 1 poor fit, 2 partial fit, 3 good fit for these scenarios.
Weights: performance 2, security 3, availability 2.

| Option | Performance | Security | Availability | Weighted total |
|---|---:|---:|---:|---:|
| A: API reads PostgreSQL | 2 | 3 | 2 | 17 |
| B: API checks access then reads a team-scoped cache | 3 | 2 | 2 | 16 |

A total: 2 x 2 + 3 x 3 + 2 x 2 = 17.
B total: 3 x 2 + 2 x 3 + 2 x 2 = 16.
B's security score reflects extra risks to manage, not permission to leak data.
B needs permission-aware cache keys, invalidation and a safe database fallback.

## Decision and uncertainty
Start with A because it has fewer moving parts and no cache invalidation burden.
Neither option proves the security gate or the availability target by scoring well.
Measure read durations and denied cross-team reads before accepting production readiness.
Review failed reads over a month; plan backups and test recovery separately.
Revisit caching if the performance scenario fails after query review.
Owner: Tasks and Teams maintainers.
````

The performance scenario counts response durations; the availability scenario counts successful reads over a calendar month. Neither says that a fast but unauthorized reply is acceptable. Each weighted total multiplies the score by its weight, then adds the three products.

Check: `lesson18/quality.md` exists and its first line is `# Tasks and Teams: quality decision worksheet`.

### Step 4. Predict, then inspect
Before reading the totals, predict whether B must win because its performance score is higher. Which condition can reject B even if its weighted total wins? <details><summary>Answer</summary>No: B scores 16 against A's 17, because its lower security score (weight 3) costs more than its higher performance score (weight 2) gains. The hard gate (team access enforced on every read) can reject either option whatever its total.</details>

## Run it
No command is needed. Open `quality.md` from `code101/design101/lesson18` in your editor and read each section. In VS Code you can also right-click the file's tab and choose **Open Preview**; plain text is enough.

Expected result: option A totals 17 and option B totals 16 under the initial weights, so the worksheet chooses A as a starting hypothesis, not as measured proof. Team-access enforcement is a gate for both options.

## How it works
A gets a good security-fit score because the proposed read path has fewer permission-sensitive copies to maintain. B may improve repeated reads, but a permission-aware **cache key**, the identifier used to retrieve a cached result, must distinguish the right access context. **Invalidation** means removing or updating a cached copy when relevant facts or permissions change. A **fallback** is a safe alternative path if a dependency fails. B needs all three concerns addressed.

The scores are ordinal discussion estimates: 3 is a better fit than 2 under these assumptions, not a claim of 50 percent improvement. Combining them is a decision aid. Changing weights can change the ranking without changing either design.

**Misconception:** the largest total proves a system is secure or available. **Correction:** hard gates still apply and claims need evidence. The present exercise calculates and reviews assumptions; it does not perform load tests, security tests or recovery drills. Record the chosen approach and uncertainty in an ADR like lesson 17's examples.

## Try it
### 1. Guided practice
Recalculate the two totals with a new performance weight of 4 (security stays 3, availability stays 2) and decide which option ranks first. Do not weaken the team-access hard gate.

1. Create the folder `lesson18-try` next to `lesson18`, inside `code101/design101` (same method as Step 1).
2. In it create `quality.md` with the starter below and save it.
3. Replace the two weighted totals: for each option multiply every score by its weight and add the three products (the formula is in Step 3). Replace the last line `Decision: TODO ...` with one sentence that names the higher-ranked option under these weights and states what evidence is still required.
4. Check: no line of your file contains the word `TODO`, and your two totals match the Check yourself answer 2 below.

<details><summary>Starter file</summary>

**File: `lesson18-try/quality.md` (starter)**
````markdown
# Reweight the Tasks and Teams options

These are hypothetical estimates, not measurements.
Scale: 1 poor fit, 2 partial fit, 3 good fit.
Keep the team-access security gate unchanged.
New weights: performance 4, security 3, availability 2.

| Option | Performance | Security | Availability | Weighted total |
|---|---:|---:|---:|---:|
| A: API reads PostgreSQL | 2 | 3 | 2 | TODO |
| B: API checks access then reads a team-scoped cache | 3 | 2 | 2 | TODO |

Decision: TODO use the totals and state what still needs evidence.
````

</details>

Save every changed file. For a diagram, use the same raw-source preview procedure from Run it with the exercise file, not the original. For Markdown, reopen the saved exercise document and check its headings and claims. Do not edit the solution before trying.

### 2. Change practice
In your `lesson18-try/quality.md` add one new security scenario about a membership being revoked, and explain which cached data would have to stop being returned. Do not invent a measured result. <details><summary>Possible answer</summary>"Within 60 seconds of a member being removed from a team, that member receives no task data of that team." Option B would have to remove or stop serving that team's cached task lists for that member within the same time; option A reads the current membership on every request.</details>

### 3. Stretch (optional)
Add a fourth column, "Support cost", to your table with its own weight, and score both options. Explain why adding it could change the decision. There is no single correct weight.

<details><summary>Solution to guided practice</summary>

**File: `lesson18-try/quality.md` (solution)**
````markdown
# Reweight the Tasks and Teams options

These are hypothetical estimates, not measurements.
Scale: 1 poor fit, 2 partial fit, 3 good fit.
Keep the team-access security gate unchanged.
New weights: performance 4, security 3, availability 2.

| Option | Performance | Security | Availability | Weighted total |
|---|---:|---:|---:|---:|
| A: API reads PostgreSQL | 2 | 3 | 2 | 21 |
| B: API checks access then reads a team-scoped cache | 3 | 2 | 2 | 22 |

A total: 4 x 2 + 3 x 3 + 2 x 2 = 21.
B total: 4 x 3 + 3 x 2 + 2 x 2 = 22.
Decision: B ranks first under these new weights, not as a universal winner.
Do not adopt B until team-access checks and cache invalidation are evidenced.
The security gate can reject B regardless of its total.
````

Compare your file with the solution; your wording may differ as long as the totals and the gate are the same.

</details>

## Check yourself
1. Which is a better performance goal: Fast or 95 of 100 reads within 500 ms at 20 concurrent users?
   <details><summary>Answer</summary>The second: it states a load and a checkable result. It remains a target until evidence is collected.</details>

2. Predict whether increasing performance weight can change the winner without new measurements.
   <details><summary>Answer</summary>Yes. The priorities change the weighted totals. In the exercise A becomes 21 and B becomes 22, but the evidence is unchanged.</details>

3. Can a score of 22 excuse leaking another team's task data?
   <details><summary>Answer</summary>No. Team access is a hard gate, not a preference that can be outweighed.</details>

## Common mistakes
Likely symptoms and fixes.

| Symptom | Cause | Fix |
|---|---|---|
| A total is called a benchmark | Discussion estimates were mistaken for measurements | Label scores hypothetical and collect evidence separately. |
| A fast design is accepted despite cross-team exposure | A hard gate was treated as a preference | Reject or repair the design before comparing its remaining scores. |
| Availability is described as fast responses | Different quality attributes were conflated | Specify successful reads separately from response duration. |

## Best practice
Tie a quality choice to user needs and explicit trade-offs, not a universal best architecture. Source: ByteByteGo, [Software Architecture](https://bytebytego.com/guides/software-architecture/) (Tier 2).

## Going further
The [platform TDD](../../../../capstones/platform/TDD.md) contains existing requirements; do not silently replace them with these illustrative goals. Lesson 19 assembles views and decisions with a review checklist.

## Summary
- You practised how to turn performance, security and availability into concrete quality scenarios.
- You practised how to calculate a weighted comparison and explain its assumptions.
- You practised how to apply a non-negotiable security gate before choosing an option.

## Next lesson
[19. Project: document a system end to end](19-document-a-system.md): assemble and review a complete documentation bundle.

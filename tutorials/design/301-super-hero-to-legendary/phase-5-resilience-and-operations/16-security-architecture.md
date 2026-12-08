---
track: design
level: 301
phase: 5
phase_name: resilience-and-operations
lesson: 16
title: "Security architecture: zero trust, STRIDE, secrets and tenant isolation"
time: 90 min
prerequisites: [design-301-14, design-201-19]
versions: { format: "Mermaid flowchart; Markdown tables; renderer-dependent", concepts: "STRIDE, zero trust (NIST SP 800-207)" }
verified: 2026-12-06 on Windows 11 (run by the maintainer)
source: source/design/301-super-hero-to-legendary/phase-5-resilience-and-operations/16-security-architecture/
assets: []
---

# 16. Security architecture: zero trust, STRIDE, secrets and tenant isolation


## What you will be able to do
By the end of this lesson you will be able to:
- Draw trust boundaries on an architecture diagram and apply the zero trust idea to each crossing.
- Run a STRIDE threat model on the main flows of a system and record mitigations and open questions.
- Compare tenant isolation options and write a secrets policy with owners and rotation triggers.

## Recap
1. From 201 lesson 19: what is the order of checks the platform applies to a request?
   <details><summary>Answer</summary>Token validity, scope, role, then team membership; the failures are 401, 403 and 404.</details>
2. From lesson 14: what must a fallback never do when authentication cannot be verified?
   <details><summary>Answer</summary>Fail open: allow the request. It must refuse what it cannot verify.</details>

## Why it matters
Security added at the end is expensive and incomplete; security designed at the start is mostly a set of decisions about *boundaries*: who is trusted to do what, and what is checked when something crosses a line. A threat model is a structured way to find the weak crossings before an attacker does. The platform TDD already contains a threat summary and an OWASP API Top 10 mapping (section 7); this lesson shows the method that produces such tables.

## What you will build
1. **Diagram 1** (`301-16-trust-boundaries.drawio`, provided: you open and read it, you do not type it): zones and the crossings between them. 2. `stride-table.md`: a threat model of seven flows of the platform. 3. `tenant-isolation.md`: four isolation options compared. 4. `secrets-policy.md`: rules plus an owner table.

## Before you start
- **Prerequisites:** [Design 301 lesson 14, failure modes and resilience](14-failure-modes-resilience.md) and [Design 201 lesson 19, authn and authz architecture](../../201-hero-to-super-hero/phase-6-design-choices/19-authn-authz-architecture.md).
- **Read first:** the platform TDD section 7 (identity and security design), [capstones/platform/TDD.md](../../../../capstones/platform/TDD.md) (in your clone or download of the course repository).
- Time: 90 minutes (reading 30, typing 25, exercise 35). This lesson teaches design; it does not certify any system as secure. Use only fake credentials in practice.
- **Tools:** VS Code with the Draw.io Integration extension (`hediet.vscode-drawio`), installed in [lesson 11, Before you start](../phase-4-scale/11-scaling-to-millions.md#before-you-start). Check: `code --version` prints a version number on its first line; `code --list-extensions` lists `hediet.vscode-drawio`. No compiler, server or Docker.
- **Work in:** `~/code101/design301/lesson16`. Create it and open it in VS Code:

**PowerShell, starting folder: anywhere**
```powershell
New-Item -ItemType Directory -Path "$HOME/code101/design301/lesson16" -Force | Out-Null
Set-Location "$HOME/code101/design301/lesson16"
code .
```
**macOS/Linux terminal, starting folder: anywhere**
```bash
mkdir -p ~/code101/design301/lesson16
cd ~/code101/design301/lesson16
code .
```
Expected result: VS Code opens with an empty `lesson16` folder.
- **How to create each file below:** in the VS Code Explorer, click the **New File** icon, type the exact file name, press Enter, paste the lines shown, and save with Ctrl+S (macOS Cmd+S). Paste only the lines **between** the opening fence line (` ````markdown `) and the closing fence line; the fence lines themselves are formatting, not file content.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the course repository https://github.com/Uee03/Code101 under `source/design/301-super-hero-to-legendary/phase-5-resilience-and-operations/16-security-architecture/` (on that page choose **Code, Download ZIP**, or run `git clone https://github.com/Uee03/Code101.git`).

## Steps
### Step 1. Vocabulary
- **Trust boundary**: a line where the level of trust changes (internet to your network, your service to a third party, one tenant to another). Threats concentrate where data crosses one.
- **Zero trust**: a design stance, described in NIST SP 800-207, that no request is trusted because of *where it comes from* (such as "inside our network"). Every request is authenticated and authorised on its own merits, access is the least needed, and everything is monitored. It is an approach, not a product.
- **Least privilege**: every person and service gets only the rights it needs.
- **Defence in depth**: several independent layers, so one failure is not fatal.
- **Threat model**: a structured description of what could go wrong, for which assets, from which attackers, and what you do about it. **STRIDE** is a checklist of six threat categories: Spoofing, Tampering, Repudiation, Information disclosure, Denial of service, Elevation of privilege.
- **Tenant**: a customer or group whose data must be kept apart from other tenants' data.

### Step 2. Open the trust-boundary diagram
**Diagram 1: zones and crossings.** Open [301-16-trust-boundaries.drawio](../../diagrams/301-16-trust-boundaries.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net). In VS Code choose **File, Open File** and pick `tutorials/design/diagrams/301-16-trust-boundaries.drawio` inside your clone or download of the course repository (see "Source pack" above). The edge zone and the secret store are proposals; the platform README describes local ports, not a production network.

How to read it:
- Four titled boxes are zones of equal trust, left to right: red `Zone: public internet (untrusted)` with `Browser or mobile app`; yellow dashed `Zone: edge (proposal)` with the `Gateway` (TLS and rate limits); blue `Zone: internal network` with `Keycloak` and `Backend API`; green `Zone: data` with the `Secret store` (proposal) and `PostgreSQL`.
- Six arrows: the browser reaches the gateway ("HTTPS, token") and Keycloak ("HTTPS sign-in"); the gateway reaches the API ("private network"); the API reaches PostgreSQL ("TLS, DB role") and the secret store ("reads secrets"); the dashed arrow "signing keys" goes from the API to Keycloak and stays inside the internal zone.
- Dashed outline with yellow fill means proposal, not part of the platform.

### Step 3. Save the STRIDE table
In `lesson16`, create `stride-table.md`. The rows come from the platform TDD sections 7 and 11. The last column holds questions the TDD does not answer; leaving them open is more honest than guessing.

**File: `stride-table.md`**

````markdown
# STRIDE for Tasks and Teams

STRIDE names six kinds of threat: Spoofing (pretending to be someone), Tampering (changing data), Repudiation (denying an action), Information disclosure (leaking data), Denial of service (making the system unavailable) and Elevation of privilege (gaining rights not granted).

| Flow or element | Category | Threat | Mitigation in the design | Open question |
|---|---|---|---|---|
| Browser sends the access token to the API | Spoofing | A stolen token is used by someone else | Short token life, refresh token rotation, tokens kept in memory by production web apps, TLS in production | How quickly must a stolen token stop working? |
| Sign-in redirect and code exchange | Spoofing and tampering | A stolen authorization code is redeemed | PKCE with S256, exact redirect addresses, a short code life | Are all redirect addresses reviewed on every change? |
| API sends SQL to PostgreSQL | Tampering and elevation of privilege | An injected statement changes data or the schema | Parameterised queries, stored functions with typed arguments, a limited database role | Is the limited role used in every environment? |
| Audit log | Repudiation | A user or process denies a change, or removes the evidence | A database trigger records the actor; the application role has no update or delete right | Who may read and archive the log? |
| API responses | Information disclosure | Probing ids reveals which objects exist; errors leak internals | 404 for objects the caller cannot see, problem details without stack traces | Are logs scrubbed of personal data? |
| API endpoints | Denial of service | A client or attacker floods the API | Rate limits with 429, a maximum page size, a body size limit | Where do the counters live when there are several instances? |
| Realm file and environment file in Git | Information disclosure and tampering | Real secrets are committed or the realm is changed unnoticed | Only fake local values in the repository; production secrets from a secret store; reviews of the realm file | Is secret scanning running on every push? |
````

### Step 4. Save the tenant isolation options
In `lesson16`, create `tenant-isolation.md`.

**File: `tenant-isolation.md`**

````markdown
# Tenant isolation options

In Tasks and Teams the access boundary is the team. A product with paying customers would add a tenant above it, such as a company that owns several teams.

| Option | How data is separated | Isolation strength | Cost and operations | Main risk |
|---|---|---|---|---|
| Shared tables, checks in application code | Every query filters by team and the code checks membership | Depends on every code path | Cheapest, one schema to migrate | One missed check exposes another team's data |
| Shared tables plus database row-level security | The database itself filters rows by the caller's team | Stronger, the database refuses a missed check | One schema, extra policies to design and test | Policies and the application's idea of the caller can disagree |
| Schema per tenant | Each tenant has its own schema in one database | Strong between tenants | Many schemas to migrate and monitor | Migration time and connection handling grow with tenants |
| Database per tenant | Each tenant has its own database | Strongest, including backup and restore per tenant | Highest cost and most operations | Fleet management and cross-tenant reporting |

What the platform does today: shared tables, with team membership checked in the application, a 404 for objects the caller cannot see, and a limited database role. Row-level security is a proposal worth evaluating, not a feature of the platform.

Questions to answer before choosing: how strong must the guarantee be, who audits it, what happens to one tenant's data on deletion, and how are cross-tenant administrator queries controlled and logged?
````

### Step 5. Save the secrets policy
In `lesson16`, create `secrets-policy.md`.

**File: `secrets-policy.md`**

````markdown
# Secrets policy

A secret is anything that proves identity or unlocks data: passwords, tokens, signing keys, database credentials.

Rules:
- No real secret is committed to Git. The repository holds example files with fake values, and the real file is ignored by Git.
- Each environment has its own secrets. A secret from one environment is never reused in another.
- Production secrets come from a secret store at start-up, not from files baked into an image.
- Each service has its own identity and the smallest rights that work, for example a database role that cannot change the schema.
- Secrets never appear in logs, traces, error messages, events or diagrams.
- Every secret has an owner and a way to rotate it without an outage.
- Secret scanning runs on every push, and a leaked secret is treated as compromised and rotated at once.

| Secret | Owner | Where kept | Rotation trigger |
|---|---|---|---|
| Database password for the application role | Platform maintainers | Secret store | Staff change, suspected leak, or a regular schedule the team sets |
| Keycloak administrator credential | Identity owner | Secret store | Staff change or suspected leak |
| Client secrets of confidential clients | Identity owner | Secret store | Staff change or suspected leak |
| Public signing keys | Keycloak | Published by Keycloak | Rotated by Keycloak; the API refetches on an unknown key id |
````

### Step 6. Predict, then check
Predict: (1) how many arrows does Diagram 1 show, and which one stays inside a single zone? (2) which row of the STRIDE table has an open question that lesson 11 of this level also raised?

## Run it
Open Diagram 1 again (Step 2) and compare it with your predictions.

Expected result: four titled zones (internet, edge, internal network, data) holding one, one, two and two shapes; six arrows, one dashed.

Predictions: (1) six arrows; the dashed arrow from the API to Keycloak stays inside the internal zone, but it is still verified by design: in zero trust, being in the same zone is not a reason to skip verification; (2) the denial-of-service row: where the rate-limit counters live when there are several instances.

## How it works
**Method: four questions.** Threat modelling is often summarised as: what are we building (the diagram with boundaries), what can go wrong (STRIDE per flow and element), what are we going to do about it (mitigate, remove, transfer or accept), and did we do a good enough job (review and test). This lesson's files are the first three answers; the fourth is a review and, later, tests and drills.

**Applying STRIDE.** Walk each arrow and each store in the diagram and ask the six questions. Not every cell has a threat; empty cells are fine. The value is in the *rows you would not have thought of*. For instance, row 4 (audit log, repudiation) shows a design choice that is pure threat modelling: the application role has no update or delete right, so even a compromised backend cannot erase the evidence.

**Zero trust, applied.** For each arrow in the diagram, answer: how is the caller authenticated, what is it authorised to do, and what is logged? The API validates every token itself even behind a gateway (201 lesson 19); the database role is limited even though only the API reaches it; Keycloak's keys are fetched, not assumed. "Inside our network" is never the answer. The cost is real: more certificates, more identities, more configuration, more logging. Apply it first at the highest-value crossings (tokens, data stores, administrative access).

**Tenant isolation.** The four options sit on a line from cheap and weakly isolated to expensive and strongly isolated. The platform's choice (shared tables, checks in code) is common and fine *if* every query path is tested; its failure mode is one forgotten check. Row-level security adds a second layer inside the database, which is defence in depth, at the cost of policies you must design, test and keep in step with the application's notion of "the caller". Choose by the strength you must prove to an auditor, not by taste. Whatever you choose, test isolation directly: a test that signs in as a member of team A and tries every endpoint with team B's ids.

**Secrets.** The policy turns "do not commit secrets" into habits: separate per environment, from a store, owned, rotated, scanned. The platform repository already follows its first rule: only fake values, with `.env.example` committed and `.env` ignored (TDD section 7).

**Failure modes.** A threat model written once and never updated; mitigations listed but never tested; a gateway treated as the only checkpoint; shared service accounts nobody owns; "temporary" admin access that becomes permanent; logs that capture tokens; a break-glass account that no one monitors.

**When not to go heavy.** A small internal tool needs a short threat model and the basics (authentication, least privilege, TLS, patching), not schema-per-tenant isolation. Match the effort to the value of the assets and the likelihood of attack, and write down what you chose not to do.

**Measurements to take.** Time to rotate a secret (from decision to complete); number of services with shared credentials (target zero); percentage of data-store accesses by a limited role; findings from isolation tests; time from a vulnerability report to a fix in production.

**Security and operations.** Add security events (failed sign-ins, denied requests, permission changes) to the observability design of lesson 15 and alert on patterns, not on single events. Plan for incident response: who is called, how credentials are revoked, how the audit log is preserved.

> **Why this, not that.** A lightweight STRIDE pass on every significant design change, not a heavyweight review once a year: the cheap method gets used, and the table stays close to the design. And defence in depth, not a single perfect gate: any single control will eventually fail.

**Misconceptions.** "We are behind a firewall, so internal traffic is safe": zero trust assumes a breach somewhere and limits what it can do. "HTTPS makes it secure": it protects the connection, not the authorisation logic. "Security is the security team's job": design decisions made by architects set the ceiling.

## Try it
### 1. Guided practice
Threat-model three flows of P07. In `lesson16`, create the folder `try`, then the file below, and replace each `TODO`. Use P07's brief: no card data exists anywhere in the system, and operators can replay dead-lettered messages. Its section 8 (security and identity) is the document to compare with afterwards.

**File: `~/code101/design301/lesson16/try/stride-p07.md` (starter)**
```markdown
# STRIDE for P07

| Flow or element | Category | Threat | Mitigation in the design | Open question |
|---|---|---|---|---|
| A service publishes events to the broker | TODO | TODO | TODO | TODO |
| Payments calls the payment fake | TODO | TODO | TODO | TODO |
| An operator replays dead-lettered messages | TODO | TODO | TODO | TODO |
```

### 2. Change practice
Choose a tenant isolation option for a version of Tasks and Teams sold to many companies, each with its own teams. State the strength you need to prove, the option, and the test you would write to demonstrate it.

### 3. Stretch (optional)
Write the three-line "incident response" for a leaked database password: who is told, what is rotated and in what order, and how you check that the old password no longer works.

<details><summary>Solution to guided practice</summary>

**File: `~/code101/design301/lesson16/try/stride-p07.md` (solution)**
```markdown
# STRIDE for P07

| Flow or element | Category | Threat | Mitigation in the design | Open question |
|---|---|---|---|---|
| A service publishes events to the broker | Spoofing and tampering | A rogue process publishes a forged PaymentCaptured event | Each service has its own broker user whose topic permissions allow only its own routing keys, and consumers validate every message against its schema | A leaked broker password still allows false content under that service's own keys: how would you detect it? |
| Payments calls the payment fake | Information disclosure | Card data or tokens leak through logs, events or traces | No card data in the system at all, as P07 requires; events and logs carry identifiers and amounts only; tokens are never logged; the fake accepts only a service token with its own audience | Is plain HTTP between services acceptable outside a laptop? |
| An operator replays dead-lettered messages | Repudiation and elevation of privilege | A replay changes orders and nobody can say who did it | Dead letters are read and replayed only through the broker's `admin` login, following the runbook; nothing replays automatically; a replayed message passes the inbox and natural keys, so it cannot apply twice | The `admin` login is shared and no replay record is kept: who may replay payment events, and where is it written down? |
```

For change practice a defensible answer: when customers must be able to prove isolation to an auditor, use shared tables with row-level security (or schema per tenant for stronger separation), and write a test that signs in as a member of company A and requests every endpoint with company B's ids, expecting not-found. For the stretch: tell the owner and the on-call engineer; create the new password in the secret store, deploy it, then revoke the old one; verify by trying the old password and expecting a refusal, then review the audit and database logs for its use.

</details>

## Check yourself
1. What does zero trust replace as a reason to allow a request? <details><summary>Answer</summary>Location ("it came from inside our network"). Each request is authenticated and authorised on its own.</details>
2. Predict: the application role in the database gains update rights on the audit log. Which STRIDE category in the table weakens? <details><summary>Answer</summary>Repudiation: a compromised service could alter or delete the evidence.</details>
3. Why does the platform return 404 and not 403 for another team's task? <details><summary>Answer</summary>To avoid confirming that the object exists (information disclosure through probing).</details>
4. Find the weakness: "Tenant isolation is guaranteed because every query has a WHERE team_id clause." <details><summary>Answer</summary>It depends on every code path doing so. Without an independent layer or a test over all endpoints, one missed filter breaks isolation.</details>

## Common mistakes
| Symptom | Cause | Fix |
|---|---|---|
| Threat model lists only external attackers | Insider and misconfiguration threats were left out | Add a row for each privileged role and each configuration file |
| Mitigations without evidence | Not tested | Link each mitigation to a test, a review or a drill |
| "TLS" is the only mitigation in every row | Treated as a universal answer | Say what TLS does (protects the connection) and what still needs a control |
| A real secret in an example | Convenience | Use fake values and mark them |

## Best practice
Model threats on the diagram you already have, per crossing, and write each mitigation with an owner and a test. Source: Microsoft Learn, [Threat modeling tool threats (STRIDE)](https://learn.microsoft.com/azure/security/develop/threat-modeling-tool-threats); NIST, [SP 800-207 Zero Trust Architecture](https://csrc.nist.gov/pubs/sp/800/207/final); OWASP, [API Security Top 10 2023](https://owasp.org/API-Security/editions/2023/en/0x11-t10/).

## Going further
Platform TDD section 7 contains its own threat summary and OWASP mapping: compare it with your STRIDE table and list what each caught that the other missed.

## Summary
- You drew trust boundaries and applied zero trust to each crossing.
- You ran a STRIDE pass on seven platform flows and three P07 flows, with open questions kept honest.
- You compared tenant isolation options and wrote a secrets policy with owners.

## Next lesson
17. Monolith, modular monolith and microservices: a decision framework and a migration path.

---
track: design
level: 201
phase: 6
phase_name: design-choices
lesson: 19
title: "Authentication and authorisation architecture"
time: 70 min
prerequisites: [design-201-13, design-201-16]
versions: { format: "Mermaid sequenceDiagram and flowchart; Markdown tables and ADR; renderer-dependent", standards: "OAuth 2.0, OpenID Connect Core 1.0, JWT (RFC 7519)" }
verified: 2026-12-06 on Windows 11 (run by the maintainer)
source: source/design/201-hero-to-super-hero/phase-6-design-choices/19-authn-authz-architecture/
assets: []
---

# 19. Authentication and authorisation architecture


## What you will be able to do
By the end of this lesson you will be able to:
- Explain where sign-in, token issue, token validation and permission decisions happen in a system, without writing code.
- Draw token validation as ordered checks with the status each failure returns (401, 403, 404).
- Compare "validate at a gateway" with "validate in every service" and state what must still be checked in the service.

## Recap
1. From lesson 13: what does PKCE protect?
   <details><summary>Answer</summary>The authorization code: only the client that holds the original `code_verifier` can redeem it.</details>
2. From lesson 17: why must a shared cache never keep `GET /v1/me`?
   <details><summary>Answer</summary>The response is per user; a shared copy could be served to someone else.</details>

## Why it matters
Access control mistakes are the most common serious flaw in web APIs. They rarely come from weak cryptography; they come from an unclear architecture: nobody knows which part checks what, so each part assumes another part did. This lesson is about *where* each decision lives. The implementation (Keycloak realm, token libraries) is taught inside the platform capstone and the backend capstones; no code is written here.

## What you will build
Four documents for the platform: 1. `token-validation.mmd` (sequence), 2. `gateway-variant.mmd` (sequence, a proposal), 3. `authz-layers.mmd` (flowchart), 4. `access-matrix.md` (table), plus `0002-local-token-validation.md` (an ADR).

## Before you start
- **Prerequisites:** Design 201 lessons [13, sequence diagrams for real flows](../phase-5-diagram-depth/13-sequence-diagrams-real-flows.md) and [16, REST, events and gRPC](16-rest-events-grpc.md).
- Time: 70 minutes (reading 25, typing 20, exercise 25).
- **Tools:** VS Code with its built-in Markdown preview, installed and checked in [lesson 13, "What to install"](../phase-5-diagram-depth/13-sequence-diagrams-real-flows.md#before-you-start) (`code --version` prints a version number). Nothing else is needed: no Keycloak, token or server is run. Use only fake users (the platform's alice, bob and carol) in any diagram.
- **Work folder.** Create it and open it in VS Code:

  **PowerShell, starting folder: anywhere**
  ```powershell
  New-Item -ItemType Directory -Path "$HOME/code101/design201/lesson19" -Force | Out-Null
  Set-Location "$HOME/code101/design201/lesson19"
  code .
  ```
  **macOS/Linux terminal, starting folder: anywhere**
  ```bash
  mkdir -p ~/code101/design201/lesson19
  cd ~/code101/design201/lesson19
  code .
  ```
  Expected result: VS Code opens with an empty **Explorer** list titled `LESSON19`. Create each file as in lesson 13: hover over the folder name, click **New File**, type the exact name, press Enter, paste the lines between the fences (for `access-matrix.md` and `0002-local-token-validation.md`: only what is inside the four-backtick wrapper), press **Ctrl+S** (macOS **Command+S**).
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the course repository https://github.com/Uee03/Code101 under `source/design/201-hero-to-super-hero/phase-6-design-choices/19-authn-authz-architecture/` (on that page choose **Code, Download ZIP**, or run `git clone https://github.com/Uee03/Code101.git`).

## Steps
### Step 1. Vocabulary
- **Authentication** (who are you?) proves identity. **Authorisation** (what may you do?) decides permissions for that identity. Mixing them up is the root of many bugs.
- **OAuth 2.0** is a framework for letting a client obtain limited access to an API. **OpenID Connect (OIDC)** adds a standard way to sign a user in on top of it.
- **Identity provider (IdP)**: the service that signs users in and issues tokens. In the platform: Keycloak.
- **Access token**: what the client sends to the API in the `Authorization: Bearer` header. Treat it as a key: whoever holds it can use it until it expires. **ID token**: tells the *client* who signed in; it is not meant for the API. **Refresh token**: lets the client get a new access token without a new sign-in; protect it more than the access token.
- **JWT** (JSON Web Token): a token with three parts, header, claims and signature. The claims are *readable by anyone* (they are encoded, not secret); the signature proves they were not changed. Never put secrets in claims.
- **Claims** used here: `iss` (who issued it), `sub` (the user's id), `aud` (who it is for), `exp` (expiry), `scope` (what the client was allowed to ask for).
- **Scope** limits what a *client application's token* may do; a **role** says what a *user* is. Both must allow an action.
- **API gateway**: one entry point in front of the APIs that can handle shared concerns (rate limits, token checks, request ids).

### Step 2. Save the token validation sequence
Create `token-validation.mmd` in `lesson19`. It follows the platform TDD, section 7, in paraphrase.

**File: `token-validation.mmd`**

```mermaid
sequenceDiagram
    autonumber
    participant C as Client
    participant A as Backend API
    participant K as Keycloak
    C->>A: request with Authorization Bearer token
    A->>K: fetch the signing keys, only when the key id is not cached
    A->>A: verify signature, issuer, audience and expiry
    alt token missing, malformed, expired or wrongly signed
        A-->>C: 401 problem details
    else token is valid
        A->>A: check the scope the operation needs and the role
        alt scope or role missing
            A-->>C: 403 problem details
        else caller is not a member of the team
            A-->>C: 404 problem details
        else allowed
            A-->>C: handler result, the user is the sub claim
        end
    end
```

### Step 3. Save the gateway variant
Add `gateway-variant.mmd` to `lesson19`. The platform has **no gateway**; this is a proposal for discussion, and P07 does have one.

**File: `gateway-variant.mmd`**

```mermaid
sequenceDiagram
    autonumber
    participant C as Client
    participant G as API gateway
    participant A as Backend API
    participant K as Identity provider
    C->>G: request with bearer token
    G->>K: fetch the signing keys, cached
    G->>G: validate the token, apply a rate limit, add a request id
    alt token is invalid
        G-->>C: 401
    else token is valid
        G->>A: forward the request with the token and the request id
        A->>A: validate the token again, check scope, role and team membership
        A-->>G: response
        G-->>C: response
    end
    Note over G,A: Proposal. The gateway does coarse checks, the API still owns object-level rules.
```

### Step 4. Save the layered checks
**File: `authz-layers.mmd`**

```mermaid
flowchart TD
    R["Request arrives"]
    D1{"1 Is the token valid?"}
    D2{"2 Does the token carry the scope the operation needs?"}
    D3{"3 Does the caller hold the role the operation needs?"}
    D4{"4 Is the caller a member of the team that owns the object?"}
    OK["5 Run the operation as the limited database role"]
    E401["401 Unauthorized"]
    E403["403 Forbidden"]
    E404["404 Not Found, the object stays hidden"]
    R --> D1
    D1 -->|"no"| E401
    D1 -->|"yes"| D2
    D2 -->|"no"| E403
    D2 -->|"yes"| D3
    D3 -->|"no"| E403
    D3 -->|"yes"| D4
    D4 -->|"no"| E404
    D4 -->|"yes"| OK
```

### Step 5. Save the preview file
Build `diagram-sources.md` in `lesson19` exactly as in [lesson 13, Step 4](../phase-5-diagram-depth/13-sequence-diagrams-real-flows.md#step-4-save-the-markdown-preview-file): the heading below, a blank line, the sentence, then one block per `.mmd` file (the **File** line, a blank line, a `mermaid` fence around the pasted file text), in this order: `token-validation.mmd`, `gateway-variant.mmd`, `authz-layers.mmd`.

```text
# Diagram sources, lesson 19

Each fenced block is the content of the .mmd file named above it.
```

### Step 6. Save the access matrix
**File: `access-matrix.md`**

````markdown
# Access matrix: selected Tasks and Teams operations

Source: platform TDD section 6. Effective permission is the intersection of scope and role, then the team check.

| Operation | Access value | Scope needed | Object-level check |
|---|---|---|---|
| GET /health | public | none | none |
| GET /v1/me | any signed-in user | tasks:read | none, the caller is the subject |
| POST /v1/teams | admin | tasks:write | none |
| DELETE /v1/teams/{teamId} | admin | tasks:admin | none |
| PATCH /v1/teams/{teamId} | team lead or admin | tasks:write | caller leads this team |
| POST /v1/projects/{projectId}/tasks | member or admin | tasks:write | caller belongs to the project's team |
| DELETE /v1/comments/{commentId} | author, team lead or admin | tasks:write | caller wrote it or leads the team |
| GET /v1/audit-log | admin | tasks:admin | none |
````

### Step 7. Save the ADR
**File: `0002-local-token-validation.md`**

````markdown
# ADR 0002: Validate access tokens locally in each backend

Status: Accepted (recorded after the fact from the platform TDD, section 4)
Date: 2026-11-23
Owner: Platform maintainers

## Context
Every request carries a short-lived access token issued by Keycloak. Four backends must check it, and a network call to the identity service on every request would add a delay and a dependency.

## Options
- Check the signature, issuer, audience and expiry locally with cached public keys. Cost: a revoked token stays usable until it expires.
- Ask the identity service about every token (introspection). Cost: one extra network call per request and a hard dependency on the identity service.

## Decision
Validate locally with cached keys. Keep token lifetimes short so the revocation delay stays small.

## Consequences
- Benefit: no per-request hop to Keycloak; a short Keycloak outage does not stop requests that carry valid tokens.
- Cost or risk: revocation takes effect only when the token expires; a leaked token works until then.

## Revisit when
Security review requires immediate revocation for some operations. Reviewer: the platform maintainers. Then protect only those operations with an introspection check.
````

### Step 8. Predict, then preview
Predict: (1) how many numbered messages does `token-validation.mmd` have? (2) in the flowchart, which two failures both return 403?

## Run it
Open the preview: click `diagram-sources.md` in the Explorer and press **Ctrl+Shift+V** (macOS **Command+Shift+V**); if you see text instead of pictures follow step 3 of lesson 13, Step 5. Open `access-matrix.md` and `0002-local-token-validation.md` the same way.

Expected result: a sequence with three lifelines and eight numbered messages in nested boxes (an inner `alt` with three compartments inside the second compartment of the outer `alt`); a sequence with four lifelines and eight numbered messages plus a note; a flowchart with nine shapes (four diamonds) and nine arrows.

Predictions: (1) eight; (2) a missing scope (check 2) and a missing role (check 3).

## How it works
**Order of checks.** Cheap, general checks come first and object-specific checks last: valid token, then scope, then role, then membership. Each failure has its own status. `401` means "I do not know who you are" and tells a client to sign in again. `403` means "I know who you are and you may not do this". `404` for a non-member is a deliberate choice: answering `403` would confirm that the team exists, so ids could be probed; the TDD calls this the visibility rule.

**Scope and role together.** Bob's token may carry `tasks:admin`, but his *role* is member, so check 3 refuses. This protects against a client that was granted more scopes than its user deserves, and against a user with a powerful role using a client that was never allowed that scope.

**Object-level authorisation** (check 4) is the one most often forgotten. A valid token and the right role say nothing about *which team's* task you may read. This is the number one risk in the OWASP API Security Top 10 (Broken Object Level Authorization), and it can only be decided where the data is known: in the API, using stored membership. A gateway cannot do it.

**Gateway or every service?** In the gateway variant the gateway handles token validity, rate limits and request ids once for all APIs. The API still validates and still checks scope, role and membership. Reasons: a network path might one day reach the API without the gateway (a mistake, another internal client), and only the API knows the objects. This is **defence in depth**: more than one layer, each assuming the other might fail. The cost is double validation work and two places to configure.

**Where each thing lives in the platform:** passwords only in Keycloak (the backends never see one); tokens issued by Keycloak; signature, audience and expiry checks plus scope, role and team checks in each backend; the limited database role as the last line (it cannot alter the schema or the audit log).

**Service-to-service calls** (not in the platform, but in P07, requirement R-20 and section 8): a service should call another with *its own* client identity, not with the end user's token, unless you deliberately forward or exchange tokens and document why. Otherwise a service gains the user's powers everywhere. P07 does both on purpose (decision D9): Payments and Fulfilment call the fakes with their own client credentials, while the gateway forwards the user's token unchanged and each service validates it again.

> **Why this, not that.** Local validation (the ADR), not asking Keycloak per request: no extra network call and no hard dependency, at the price that revocation waits for expiry. If your threat model needs instant revocation for a few operations, add an introspection check just there rather than everywhere.

**Misconceptions.** "A JWT is encrypted": its claims are readable by anyone who has it. "HTTPS means the user is authenticated": HTTPS protects the connection; it says nothing about who is calling. "Roles are enough": without the object check, any member can read any team's data.

## Try it
### 1. Guided practice
For each scenario, write the expected status and which check decides it. Use the flowchart and the access matrix.
1. In the Explorer right-click `lesson19`, choose **New Folder**, type `201-lesson19-try` and press Enter.
2. Right-click that folder, choose **New File**, type `authz-scenarios.md`, press Enter, paste the starter below and save.
3. Replace every `TODO` and save. To read it as a table press **Ctrl+Shift+V** (macOS **Command+Shift+V**).

**File: `201-lesson19-try/authz-scenarios.md` (starter)**
```markdown
# Authorisation scenarios

| Scenario | Expected status | Which check decides it |
|---|---|---|
| A request has no Authorization header | TODO | TODO |
| Bob (a member, not an admin) holds the scope tasks:admin and calls DELETE on a team | TODO | TODO |
| Bob is not a member of the Mobile Team and asks for that team | TODO | TODO |
| A token expired several minutes ago | TODO | TODO |
| Alice (admin) deletes a comment written by Bob | TODO | TODO |
```

### 2. Change practice
Add a row for a user who is a member of the team but not its lead, calling `PATCH` on the team. What is the status and which check decides?

### 3. Stretch (optional)
Draw the mobile sign-in in your own words as a sequence (the system browser, the app, Keycloak). Why does the TDD insist that the password is typed in the browser and never in the app?

<details><summary>Solution to guided practice</summary>

**File: `201-lesson19-try/authz-scenarios.md` (solution)**
```markdown
# Authorisation scenarios

| Scenario | Expected status | Which check decides it |
|---|---|---|
| A request has no Authorization header | 401 | Check 1, the token is missing |
| Bob (a member, not an admin) holds the scope tasks:admin and calls DELETE on a team | 403 | Check 3, the role admin is missing; the scope alone is not enough |
| Bob is not a member of the Mobile Team and asks for that team | 404 | Check 4, non-members get 404 so ids cannot be probed |
| A token expired several minutes ago | 401 | Check 1, the expiry has passed beyond the allowed clock skew |
| Alice (admin) deletes a comment written by Bob | 204 | Checks 1 to 3 pass; the role admin is allowed to delete any comment |
```

For change practice: a plain member calling `PATCH` on the team is a known team the caller may not change, so `403`; the decision is the role/team-role check (the operation needs team lead or admin). For the stretch: with the sign-in in the system browser the app never handles the password, so a compromised or malicious app cannot capture it, and the identity provider's own protections (for example brute-force limits) apply.

</details>

## Check yourself
1. Why does a non-member get `404` and not `403`? <details><summary>Answer</summary>`403` would confirm that the object exists; `404` keeps ids unprobeable.</details>
2. Predict: a gateway validates the token and forwards. The API skips validation "because the gateway did it". What new risk appears? <details><summary>Answer</summary>Anything that reaches the API without the gateway is unauthenticated, and the API cannot make object-level decisions without its own identity check.</details>
3. Is the content of a JWT secret? <details><summary>Answer</summary>No. It is signed, not encrypted; do not put secrets in claims.</details>
4. Find the gap: "Only admins can delete teams, so the endpoint is secure." <details><summary>Answer</summary>The statement mentions the role but not the scope, the token validity, or whether the audit trail records the action.</details>

## Common mistakes
| Symptom | Cause | Fix |
|---|---|---|
| A diagram shows "check permissions" as one box | The checks are not named | Split into token, scope, role and object checks with statuses |
| `401` and `403` used interchangeably in a design | The meanings were not defined | `401` unknown caller, `403` known caller, not allowed |
| The gateway diagram has no checks in the API | Assumed trust in the network | Add API-side validation and the object check |
| A real token pasted into a diagram or ADR | Convenience | Use the word "token" only; never record real credentials |

## Best practice
Decide each permission at the place that has the information to decide it, and let no layer trust another blindly. Source: OpenID Foundation, [OpenID Connect Core 1.0](https://openid.net/specs/openid-connect-core-1_0.html); OWASP, [API Security Top 10 2023](https://owasp.org/API-Security/editions/2023/en/0x11-t10/); RFC 9700, [OAuth 2.0 Security Best Current Practice](https://www.rfc-editor.org/rfc/rfc9700).

## Going further
Level 301 lesson 16 builds on this with zero trust, STRIDE threat modelling and tenant isolation. The platform capstone chapter 03 (Identity with Keycloak) shows the realm configuration behind these diagrams.

## Summary
- You placed sign-in, token issue, validation and permission decisions in a system without code.
- You drew the ordered checks and the statuses 401, 403 and 404.
- You compared a gateway with per-service validation and kept the object check in the API.

## Next lesson
20. arc42 and documentation as code: keep this material together, in the repository, reviewed like code.

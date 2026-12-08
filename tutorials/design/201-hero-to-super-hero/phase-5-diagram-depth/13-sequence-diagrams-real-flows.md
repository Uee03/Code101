---
track: design
level: 201
phase: 5
phase_name: diagram-depth
lesson: 13
title: "Sequence diagrams for real flows"
time: 60 min
prerequisites: [design-101-05, design-101-06]
versions: { format: "Mermaid sequenceDiagram; renderer-dependent", preview: "VS Code built-in Markdown preview or mermaid.live" }
verified: 2026-12-06 on Windows 11 (run by the maintainer)
source: source/design/201-hero-to-super-hero/phase-5-diagram-depth/13-sequence-diagrams-real-flows/
assets: []
---

# 13. Sequence diagrams for real flows


## What you will be able to do
By the end of this lesson you will be able to:
- Draw a real sign-in flow (authorization code with PKCE) as a Mermaid sequence diagram and explain each message.
- Show every branch of an idempotent create with `alt` and `else` blocks, naming the HTTP status of each branch.
- Review a sequence diagram for missing failure paths, missing actors and unreadable length.

## Recap
1. In 101 you wrote a sequence diagram of one web request. What did the vertical axis mean?
   <details><summary>Answer</summary>Time, running downwards: the first message is at the top, later messages are lower.</details>
2. What question does a C4 container view answer that a sequence diagram does not?
   <details><summary>Answer</summary>Which applications and data stores exist and who talks to whom. A sequence diagram shows the order of messages in one scenario, not the whole structure.</details>

## Why it matters
A sequence diagram is the cheapest way to find a design bug before any code exists: wrong order, a missing check, an unanswered request. At 201 level the interesting flows are not the happy path. They are the flows where something is retried, replayed or refused. Sign-in and "create something safely twice" are two of the most error-prone flows in any web system, and both are part of the Tasks and Teams platform (`capstones/platform/TDD.md`, sections 6 and 7).

## What you will build
Two Mermaid sequence diagrams of the platform, saved as `.mmd` files and as one Markdown preview file:
1. `signin-pkce.mmd`: the browser sign-in with the authorization code flow and PKCE (Proof Key for Code Exchange).
2. `idempotent-create.mmd`: `POST` creating a task with an `Idempotency-Key`, with four outcomes.

You then draw a third diagram yourself: a stale update that the API refuses with 412.

## Before you start
- **Prerequisites:** Design 101 lessons [05, Mermaid in depth](../../101-zero-to-hero/phase-2-diagram-toolkit/05-mermaid-in-depth.md) and [06, C4 context and containers](../../101-zero-to-hero/phase-2-diagram-toolkit/06-c4-context-and-containers.md).
- Time: 60 minutes for a first run (reading 15, typing 20, predicting and checking 10, exercise 15).
- **What to install (once, for every lesson from 13 to 22).** These lessons write diagrams and documents as text. You need only an editor with a Markdown preview: no compiler, server, database or Docker.

| Tool | Version | Why | Install | Check | Download |
|---|---|---|---|---|---|
| Visual Studio Code | any current release (its built-in Markdown preview draws Mermaid) | edits the `.mmd`, `.md` and `.drawio` files and previews Mermaid | Windows (PowerShell): `winget install --id Microsoft.VisualStudioCode -e`. macOS: `brew install --cask visual-studio-code`. Debian/Ubuntu: `sudo snap install --classic code`. Without `winget`, `brew` or `snap`, use the installer from the download page | open a **new** terminal and run `code --version`: three lines, a version such as `1.xx.x`, a commit id and an architecture | https://code.visualstudio.com/download |
| Draw.io Integration extension, id `hediet.vscode-drawio` (needed from lesson 15; install it now or then) | any current release | opens and edits `.drawio` files inside VS Code | `code --install-extension hediet.vscode-drawio` | `code --list-extensions` prints a list that contains `hediet.vscode-drawio` | https://marketplace.visualstudio.com/items?itemName=hediet.vscode-drawio |

  macOS: if `code` is not found, open VS Code, press **Command+Shift+P**, type `Shell Command: Install 'code' command in PATH` and press Enter, then open a new terminal. The longer VS Code install and preview walk-through is in [101 lesson 05, Preview choices](../../101-zero-to-hero/phase-2-diagram-toolkit/05-mermaid-in-depth.md#preview-choices-local-editor-or-github). A browser works as a fallback: https://mermaid.live/ shows one raw `.mmd` file at a time and https://app.diagrams.net/ opens `.drawio` files. Do not paste confidential diagrams into a hosted editor.
- **Work folder.** Create it now and open it in VS Code. Lessons 14 to 22 repeat these three commands with their own folder name.

  **PowerShell, starting folder: anywhere**
  ```powershell
  New-Item -ItemType Directory -Path "$HOME/code101/design201/lesson13" -Force | Out-Null
  Set-Location "$HOME/code101/design201/lesson13"
  code .
  ```
  **macOS/Linux terminal, starting folder: anywhere**
  ```bash
  mkdir -p ~/code101/design201/lesson13
  cd ~/code101/design201/lesson13
  code .
  ```
  Expected result: VS Code opens with an empty **Explorer** list titled `LESSON13`. If it asks whether you trust the authors, choose **Yes, I trust the authors**: it is your own folder. If `code` is not found, start VS Code from the Start menu, Applications or the applications menu and choose **File > Open Folder...**, select the folder and click **Select Folder** (macOS: **Open**).
- **How to create a file (used in every step below).** In the Explorer, hover over the folder name and click the **New File** icon (a page with a plus), or right-click the folder and choose **New File**. Type the exact file name, press Enter, paste or type the content, then press **Ctrl+S** (macOS **Command+S**). A dot on the editor tab means the file is not saved. A `.mmd` file holds raw Mermaid only: never the lines with three backticks.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the course repository https://github.com/Uee03/Code101 under `source/design/201-hero-to-super-hero/phase-5-diagram-depth/13-sequence-diagrams-real-flows/` (on that page choose **Code, Download ZIP**, or run `git clone https://github.com/Uee03/Code101.git`).
- "Source code" here means diagram text and short documents.

## Steps
### Step 1. Choose the question before the notation
Write one sentence in your notes for each diagram: the reader and the question.
- Sign-in: "A developer joining the web client team asks: which messages carry which secret, and what does the API trust at the end?"
- Idempotent create: "A client developer asks: what happens if my create request times out and I send it again?"

A sequence diagram with no question grows until nobody reads it.

> **Why this, not that.** A sequence diagram, not a flowchart, because both questions are about *who sends what to whom, in which order*. A flowchart hides the participants. Choose a flowchart when the question is "what are the steps of one process" and a sequence diagram when the question is "which parties talk, and in which order".

### Step 2. Save the sign-in diagram
In the Explorer, right-click `lesson13`, choose **New File**, type `signin-pkce.mmd` and press Enter. A `.mmd` file holds only raw Mermaid text, with no code fences. Copy only the lines between the fence lines below into it and save.

**File: `signin-pkce.mmd`**

```mermaid
sequenceDiagram
    autonumber
    actor U as User
    participant W as Web client
    participant K as Keycloak
    participant A as Backend API
    W->>W: create code_verifier, derive code_challenge (S256), create state
    W->>K: redirect to authorization endpoint with client_id, redirect_uri, scope, state, code_challenge
    K->>U: show the login page
    U->>K: submit credentials
    K->>W: redirect to redirect_uri with code and state
    W->>W: check that the returned state equals the stored state
    W->>K: token request with code, code_verifier, client_id
    K->>K: hash code_verifier and compare with the stored code_challenge
    K-->>W: access token and refresh token
    W->>A: API call with Authorization Bearer access token
    A-->>W: 200 OK or problem details
```

Only the lines between the fence lines go into the `.mmd` file. Expected result: `signin-pkce.mmd` is saved in `lesson13`, a 17-line text file whose first line is `sequenceDiagram`.

### Step 3. Save the idempotent-create diagram
In the Explorer create `idempotent-create.mmd` in `lesson13` the same way (New File, name, Enter, paste the lines between the fences, **Ctrl+S**).

**File: `idempotent-create.mmd`**

```mermaid
sequenceDiagram
    autonumber
    participant C as Client
    participant A as Backend API
    participant D as Database
    C->>A: POST create task with Idempotency-Key K1
    A->>D: look up key K1 for this user
    alt key not found
        A->>D: record K1 as in progress with the request hash
        A->>D: create the task
        A->>D: save status and response body under K1
        A-->>C: 201 Created
    else key found, same request hash, response saved
        A-->>C: saved response with header Idempotent-Replayed true
    else key found, different request hash
        A-->>C: 422 problem details
    else key found, first request still running
        A-->>C: 409 problem details
    end
    Note over C,A: Retrying with the same key and the same body is safe after a timeout
```

The statuses follow the platform TDD (section 6, "Idempotency"): same key and body replays the stored response, same key with another body is 422, a first request still running is 409. The internal order of the database steps is a teaching view of that rule, not a copy of any backend's code.

### Step 4. Save the Markdown preview file
Most previews render Mermaid only inside Markdown. `diagram-sources.md` repeats each `.mmd` file inside a `mermaid` fence. The same procedure builds the `diagram-sources.md` of every later lesson; only the heading number and the file names change.
1. In the Explorer create `diagram-sources.md` in `lesson13`.
2. Type the first three lines (a heading, a blank line, one sentence), then one block per `.mmd` file, in this order: `signin-pkce.mmd`, then `idempotent-create.mmd`. Each block is a blank line, the **File** line, a blank line, an opening fence line (three backticks then the word `mermaid`), the complete content of that `.mmd` file, and a closing fence line (three backticks).
3. To fill a block quickly, open the `.mmd` file, press **Ctrl+A** then **Ctrl+C** (macOS **Command+A**, **Command+C**), return to `diagram-sources.md`, put the cursor on the empty line inside the fence and press **Ctrl+V** (macOS **Command+V**).
4. Save. The file has this shape (the lines in parentheses stand for the pasted diagram):

````text
# Diagram sources, lesson 13

Each fenced block is the content of the .mmd file named above it.

**File: `signin-pkce.mmd`**

```mermaid
(the 17 lines of signin-pkce.mmd)
```

**File: `idempotent-create.mmd`**

```mermaid
(the lines of idempotent-create.mmd)
```
````

The two copies do not synchronise automatically: when you change one, change the other.

### Step 5. Predict, then preview
Before you open the preview, predict:
1. How many numbered arrows does the sign-in diagram have? (Count the message lines.)
2. In the create diagram, which messages are inside the `alt`, and how many `else` lines are there?

Now open the preview:
1. In the Explorer click `diagram-sources.md`.
2. Press **Ctrl+Shift+V** (macOS **Command+Shift+V**), or right-click the editor tab and choose **Open Preview**. To see the source and the preview side by side press **Ctrl+K** and then **V** (macOS **Command+K**, then **V**).
3. If you see the diagram text instead of pictures, your VS Code is old: choose **Help > Check for Updates** (macOS **Code > Check for Updates**), restart, and repeat step 2. If updating is not allowed, copy one raw `.mmd` file into https://mermaid.live/: click the **Code** panel, select all, paste the file text without backticks, and read the picture on the right.

## Run it
There is no program to run. Open the preview as in Step 5.

Expected result: the first diagram shows four lifelines (User, Web client, Keycloak, Backend API) with 11 numbered arrows, three of them self-arrows (two on Web client, one on Keycloak). The second shows three lifelines, a labelled box with four compartments separated by dashed lines, and a note across the Client and Backend API lifelines.

Your predictions: the sign-in diagram has 11 message lines (the `sequenceDiagram`, `autonumber`, `actor` and `participant` lines are not messages); the create diagram has one `alt` and three `else` lines.

## How it works
Read `signin-pkce.mmd` from top to bottom.
- `participant` and `actor` declare lifelines. `as` gives a short identifier (`W`) and a readable label ("Web client"). `actor` draws a person symbol.
- `->>` is a solid arrow with a head (a request or action); `-->>` is a dashed arrow (a reply). `A->>A` is a self message: the participant does something internally.
- `autonumber` numbers the messages, so a review can say "message 9 needs a timeout".

**PKCE**, Proof Key for Code Exchange, protects the authorization code. The client creates a random `code_verifier` and sends only its hash, the `code_challenge`, in the first redirect. When it later redeems the `code` at the token endpoint it sends the original verifier. Keycloak hashes it and compares. Someone who steals only the code (for example from a redirect) cannot redeem it without the verifier. `state` is a different protection: a random value the client checks when the browser returns, so it ignores a response it did not ask for. Message 9 (Keycloak returning tokens) is the end of sign-in; message 10 is the first call the API sees, and the API validates the token itself (lesson 19 covers this in detail).

Read `idempotent-create.mmd` next. `alt` ... `else` ... `end` draws mutually exclusive branches; exactly one runs. `Note over C,A:` puts a note across two lifelines. The branches show what the platform promises a retrying client: the same key and the same body gives the stored answer, not a second task.

**Misconception:** "idempotent means the server ignores the second request." It does not ignore it. It answers it, with the same result as the first, and creates nothing new.

**Reviewing a sequence diagram.** Check four things: every request has a reply or an explicit "no reply" note; every failure the reader will meet has a branch; no lifeline is unused; and the whole diagram fits one screen (about 15 to 20 messages). If it is longer, split it into several diagrams: a diagram nobody finishes reading does not document anything.

## Try it
### 1. Guided practice
Draw the stale update. The platform requires `If-Match` on `PATCH`; if the version does not match, the answer is 412 (`precondition-failed`). Replace both `TODO` messages and add an `alt` with two branches.
1. In the Explorer right-click `lesson13`, choose **New Folder**, type `201-lesson13-try` and press Enter.
2. Right-click `201-lesson13-try`, choose **New File**, type `stale-update.mmd` and press Enter.
3. Paste the starter below (only the lines between the fences) and save.
4. Edit the file until it matches the goal. To preview it, create `201-lesson13-try/try-preview.md` containing a line with three backticks and the word `mermaid`, your diagram text, and a line with three backticks; open it with **Ctrl+Shift+V** (macOS **Command+Shift+V**). Or paste the diagram text into https://mermaid.live/ as in Step 5.

**File: `201-lesson13-try/stale-update.mmd` (starter)**
```mermaid
sequenceDiagram
    autonumber
    participant C as Client
    participant A as Backend API
    participant D as Database
    C->>A: PATCH task with If-Match 3
    A->>D: TODO what does the API ask the database?
    D-->>A: current version number
    A-->>C: TODO which status and problem type?
```

Goal: the finished diagram shows both outcomes, success with a new ETag and refusal with 412.

### 2. Change practice
Add a second failure branch for a `PATCH` with no `If-Match` header at all. Check the platform TDD, section 6 ("Concurrency"), for the status.

### 3. Stretch (optional)
The platform's `Idempotency-Key` applies to `POST` creates, while `PATCH` uses `If-Match`. Write two sentences on why one mechanism does not replace the other.

<details><summary>Solution to guided practice</summary>

**File: `201-lesson13-try/stale-update.mmd` (solution)**
```mermaid
sequenceDiagram
    autonumber
    participant C as Client
    participant A as Backend API
    participant D as Database
    C->>A: PATCH task with If-Match 3
    A->>D: read the current version of the task
    D-->>A: current version number
    alt versions are equal
        A->>D: apply the change, version increases
        A-->>C: 200 OK with the new ETag
    else versions differ
        A-->>C: 412 precondition-failed problem details
    end
```

For change practice the missing header is answered with 428 (`precondition-required`); add a third branch before the comparison. For the stretch: `If-Match` protects against a *lost update* (two writers overwriting each other) on a record that already exists, whereas an idempotency key protects against a *duplicate create* when no record exists yet to carry a version.

</details>

## Check yourself
1. What does the `code_challenge` protect, and what must the client send later to prove it started the flow? <details><summary>Answer</summary>It protects the authorization code. The client later sends the original `code_verifier`, which the server hashes and compares.</details>
2. Predict: a client sends the same `Idempotency-Key` with a different body. Which status does the diagram show? <details><summary>Answer</summary>422 problem details.</details>
3. Find the bug: a diagram has `alt` and two branches but no `end`. What happens? <details><summary>Answer</summary>Mermaid reports a parse error (the exact text depends on the version) and shows no picture. Every `alt`, `opt`, `loop` needs a matching `end`.</details>
4. Why is the sign-in diagram split from the create diagram? <details><summary>Answer</summary>Each answers one question. Combining them would make a long diagram that answers neither.</details>

## Common mistakes
These are typical symptoms, not captured messages: the exact text differs by Mermaid version.

| Symptom | Cause | Fix |
|---|---|---|
| Preview shows a parse error or the diagram source as text | A missing `end`, or a `;` in a message (Mermaid treats it as a line break) | Close every `alt`; remove semicolons from message text |
| An arrow draws to a new, unwanted lifeline | The identifier in the message differs from the declared one (`Api` instead of `A`) | Use the declared identifier exactly |
| The preview of the `.mmd` file shows nothing in VS Code | Many previews render only Markdown fences | Open `diagram-sources.md`, or paste the raw file into mermaid.live |
| The numbers skip or the diagram is unreadable | Too many messages in one diagram | Split by question; keep to about 20 messages |

## Best practice
Give each sequence diagram one scenario and one question, show the failure branches readers will actually meet, and keep it on one screen. Source: Mermaid, [Sequence diagrams](https://mermaid.js.org/syntax/sequenceDiagram.html); RFC 7636, [PKCE](https://www.rfc-editor.org/rfc/rfc7636).

## Going further
- Platform TDD, section 7: the full sign-in, mobile sign-in and token-validation diagrams. Compare yours with them and note what you left out.
- The IETF draft [The Idempotency-Key HTTP Header Field](https://datatracker.ietf.org/doc/draft-ietf-httpapi-idempotency-key-header/) describes the same idea in general terms; it is a draft, so treat details as subject to change.

## Summary
- You drew the code-plus-PKCE sign-in and explained why the verifier, the challenge and the state exist.
- You drew four branches of an idempotent create and named their statuses.
- You reviewed a sequence diagram for failure paths, unused lifelines and length.

## Next lesson
14. ER and data-flow diagrams: show what the platform stores and how data moves through it.
